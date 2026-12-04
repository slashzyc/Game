// Read-only Editor probe. Loaded by Unity CLI script/run, never imported as a game asset.
// It observes the current screen without changing resolution, settings, phase or chapter state.
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;
using UnityEngine.UI;
using SecondPerson.UnityRuntime;

public static class SciFiUiReadOnlyProbe
{
    static string Path(Transform t) { return t.parent?Path(t.parent)+"/"+t.name:t.name; }
    static object Box(Rect r) { return new {x=r.x,y=r.y,width=r.width,height=r.height}; }
    static Rect ScreenBox(RectTransform r,Camera fallback)
    {
        Canvas canvas=r.GetComponentInParent<Canvas>();
        Camera camera=canvas && canvas.renderMode!=RenderMode.ScreenSpaceOverlay?(canvas.worldCamera?canvas.worldCamera:fallback):null;
        var corners=new Vector3[4]; r.GetWorldCorners(corners);
        Vector2 min=new Vector2(float.PositiveInfinity,float.PositiveInfinity),max=new Vector2(float.NegativeInfinity,float.NegativeInfinity);
        foreach(Vector3 corner in corners)
        {
            Vector2 point=RectTransformUtility.WorldToScreenPoint(camera,corner);
            min=Vector2.Min(min,point); max=Vector2.Max(max,point);
        }
        return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
    }
    static bool Contains(Rect outer,Rect inner,float tolerance=2)
    { return inner.xMin>=outer.xMin-tolerance && inner.xMax<=outer.xMax+tolerance && inner.yMin>=outer.yMin-tolerance && inner.yMax<=outer.yMax+tolerance; }
    static bool World(Transform t)
    { var c=t.GetComponentInParent<Canvas>(); return c && c.renderMode==RenderMode.WorldSpace; }
    static bool ScrollContent(Transform t)
    { var s=t.GetComponentInParent<ScrollRect>(); return s && s.content && t.IsChildOf(s.content); }
    static bool FacingCamera(Transform t,Camera camera)
    { return !World(t) || !camera || Vector3.Dot(camera.transform.forward,t.position-camera.transform.position)>0; }
    public static object Run()
    {
        if(!Application.isPlaying) throw new InvalidOperationException("Observe an already-running root-owned session.");
#if UNITY_EDITOR
        if(EditorApplication.isPaused) throw new InvalidOperationException("The root-owned Play session must be unpaused.");
#endif
        var session=UnityEngine.Object.FindFirstObjectByType<LabSession>();
        if(!session || !session.view) throw new InvalidOperationException("Chapter view is unavailable.");
        Canvas.ForceUpdateCanvases();
        var view=session.view; Camera camera=session.outputCamera;
        var screen=new Rect(0,0,Screen.width,Screen.height);
        var issues=new List<string>(); var texts=new List<object>(); var buttons=new List<object>(); var panels=new List<object>();
        var allTexts=UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Exclude,FindObjectsSortMode.None);
        foreach(var t in allTexts)
        {
            if(!t.enabled || !(t is TextMeshProUGUI) || string.IsNullOrWhiteSpace(t.text) || !FacingCamera(t.transform,camera)) continue;
            t.ForceMeshUpdate();
            var r=t.rectTransform; Rect bounds=ScreenBox(r,camera);
            Vector2 needed=t.GetPreferredValues(t.text,Mathf.Max(1,r.rect.width),float.PositiveInfinity);
            bool scroll=ScrollContent(t.transform),world=World(t.transform);
            bool width=needed.x>r.rect.width+3, height=needed.y>r.rect.height+3;
            string path=Path(t.transform);
            if(width) issues.Add("TEXT_WIDTH: "+path);
            if(height) issues.Add("TEXT_HEIGHT: "+path);
            if(t.isTextTruncated) issues.Add("TRUNCATED: "+path);
            if(!scroll && !Contains(screen,bounds)) issues.Add("OFF_SCREEN: "+path);
            texts.Add(new {path,text=t.text,worldSpace=world,fontSize=t.fontSize,screenBounds=Box(bounds),localBounds=Box(r.rect),
                preferredWidth=needed.x,preferredHeight=needed.y,truncated=t.isTextTruncated,horizontalOverflow=width,verticalOverflow=height,scrollContent=scroll});
        }
        var allButtons=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).Where(b=>b.enabled && FacingCamera(b.transform,camera)).ToArray();
        foreach(var b in allButtons)
        {
            var t=b.GetComponentInChildren<TMP_Text>(); string label=t?t.text:b.name;
            Rect bounds=ScreenBox((RectTransform)b.transform,camera);
            bool scroll=ScrollContent(b.transform),selected=UnityEngine.EventSystems.EventSystem.current && UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject==b.gameObject;
            bool clipped=false;
            if(scroll) { var sr=b.GetComponentInParent<ScrollRect>(); if(sr.viewport) clipped=!Contains(ScreenBox(sr.viewport,camera),bounds); }
            if(!scroll && !Contains(screen,bounds)) issues.Add("BUTTON_OFF_SCREEN: "+label);
            if(selected && clipped) issues.Add("SELECTED_BUTTON_CLIPPED: "+label);
            buttons.Add(new {path=Path(b.transform),label,interactable=b.interactable,worldSpace=World(b.transform),screenBounds=Box(bounds),scrollContent=scroll,selected,clipped});
        }
        var hud=view.GetComponent<SciFiHud>();
        var reserved=new List<RectTransform>();
        if(view.hudRoot)
        {
            foreach(string name in new[]{"当前行动","当前位置","可用资源","探索操作","任务目的地","第一人称操作提示"})
            {
                var t=view.hudRoot.transform.Find(name) as RectTransform;
                if(t && t.gameObject.activeInHierarchy) reserved.Add(t);
            }
            var group=view.hudRoot.GetComponent<CanvasGroup>();
            if(!group || group.blocksRaycasts || group.interactable) issues.Add("HUD_INTERCEPTS_INPUT");
            foreach(var g in view.hudRoot.GetComponentsInChildren<Graphic>(false)) if(g.raycastTarget) issues.Add("HUD_RAYCAST_TARGET: "+Path(g.transform));
        }
        foreach(var o in new[]{view.promptRoot,view.toastRoot}) if(o && o.activeInHierarchy) reserved.Add((RectTransform)o.transform);
        for(int i=0;i<reserved.Count;i++)
        {
            Rect box=ScreenBox(reserved[i],camera);
            if(!Contains(screen,box)) issues.Add("PANEL_OFF_SCREEN: "+reserved[i].name);
            panels.Add(new {name=reserved[i].name,screenBounds=Box(box)});
            for(int j=i+1;j<reserved.Count;j++)
                if(box.Overlaps(ScreenBox(reserved[j],camera))) issues.Add("HUD_OVERLAP: "+reserved[i].name+" / "+reserved[j].name);
        }
        if(hud && hud.ActionPanel && hud.ActionPanel.gameObject.activeInHierarchy)
        {
            Rect task=ScreenBox(hud.ActionPanel,camera);
            foreach(var b in allButtons.Where(b=>b.interactable && World(b.transform)))
                if(task.Overlaps(ScreenBox((RectTransform)b.transform,camera))) issues.Add("TASK_STRIP_OVERLAPS_WORLD_BUTTON: "+Path(b.transform));
        }
        if(view.panel.activeInHierarchy && view.footerChoices.gameObject.activeInHierarchy && !Contains(screen,ScreenBox(view.footerChoices,camera))) issues.Add("FIXED_RETURN_OFF_SCREEN");
        uint gameWidth=(uint)Screen.width,gameHeight=(uint)Screen.height;
#if UNITY_EDITOR
        PlayModeWindow.GetRenderingResolution(out gameWidth,out gameHeight);
#endif
        return new {utc=DateTime.UtcNow.ToString("o"),scope="Read-only current-screen geometry, not normal-input route or visual acceptance",phase=session.Phase.ToString(),
            screenWidth=Screen.width,screenHeight=Screen.height,gameViewWidth=gameWidth,gameViewHeight=gameHeight,
            largeText=PlayerPrefs.GetInt("accessibility.largeText",0),issues,texts,buttons,panels};
    }
}
