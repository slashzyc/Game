// Current-frame instrumentation for the first-person control surface.
// No clicks, input, scene edits, settings writes or chapter-state mutation.
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SecondPerson.UnityRuntime;

public static class InstrumentUiReadOnlyProbe
{
    static object Box(Rect r){return new {x=r.x,y=r.y,width=r.width,height=r.height};}
    static string Path(Transform t){return t.parent?Path(t.parent)+"/"+t.name:t.name;}
    static Rect Bounds(RectTransform t)
    {
        var corners=new Vector3[4];t.GetWorldCorners(corners);var canvas=t.GetComponentInParent<Canvas>();
        Camera camera=canvas && canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
        Vector2 min=new Vector2(float.PositiveInfinity,float.PositiveInfinity),max=new Vector2(float.NegativeInfinity,float.NegativeInfinity);
        foreach(var c in corners){var p=RectTransformUtility.WorldToScreenPoint(camera,c);min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
        return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
    }
    static bool Contains(Rect a,Rect b,float t=2){return b.xMin>=a.xMin-t && b.xMax<=a.xMax+t && b.yMin>=a.yMin-t && b.yMax<=a.yMax+t;}
    public static object Run()
    {
        if(!Application.isPlaying)throw new InvalidOperationException("Requires an already-running game.");
        var task=UnityEngine.Object.FindFirstObjectByType<FirstPersonTask>();
        if(!task || !task.Active)throw new InvalidOperationException("A normal first-person task must already be open.");
        var canvas=UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude,FindObjectsSortMode.None).FirstOrDefault(c=>c.name=="FieldTaskCanvas");
        if(!canvas)throw new InvalidOperationException("FieldTaskCanvas is unavailable.");
        var panel=canvas.transform.Find("TaskSurface") as RectTransform;
        if(!panel)throw new InvalidOperationException("TaskSurface is unavailable.");
        Canvas.ForceUpdateCanvases();
        var issues=new List<string>();var controls=new List<object>();var texts=new List<object>();
        Rect screen=new Rect(0,0,Screen.width,Screen.height),surface=Bounds(panel);
        if(!Contains(screen,surface))issues.Add("TASK_SURFACE_OFF_SCREEN");
        if(!panel.Find("InstrumentHousing"))issues.Add("INSTRUMENT_ART_MISSING");
        string[] ids={"LatchPad","SensorGrip","DragPiece","DropSocket","DialTrack","DialHandle","CapturePad","CancelButton","DisclosePad","PowerSwitch1","PowerSwitch2","PowerSwitch3","SignatureLine"};
        var view=UnityEngine.Object.FindFirstObjectByType<ChapterView>();var hud=view?view.GetComponent<SciFiHud>():null;
        bool strip=hud && hud.ActionPanel && hud.ActionPanel.gameObject.activeInHierarchy;
        Rect hudBounds=strip?Bounds(hud.ActionPanel):new Rect();
        foreach(string id in ids)
        {
            var r=panel.Find(id) as RectTransform;if(!r || !r.gameObject.activeInHierarchy)continue;
            Rect box=Bounds(r);
            if(!Contains(screen,box))issues.Add("CONTROL_OFF_SCREEN: "+id);
            if(!Contains(surface,box))issues.Add("CONTROL_OUTSIDE_SURFACE: "+id);
            if(strip && box.Overlaps(hudBounds))issues.Add("ACTION_STRIP_OVERLAPS_CONTROL: "+id);
            controls.Add(new {id,screenBounds=Box(box),centerX=box.center.x,centerY=box.center.y,area=box.width*box.height});
        }
        foreach(var t in panel.GetComponentsInChildren<TMP_Text>(false))
        {
            if(!t.enabled || string.IsNullOrWhiteSpace(t.text))continue;
            t.ForceMeshUpdate();Rect r=t.rectTransform.rect;var needed=t.GetPreferredValues(t.text,Mathf.Max(1,r.width),float.PositiveInfinity);
            bool width=needed.x>r.width+3,height=needed.y>r.height+3;
            if(width)issues.Add("TEXT_WIDTH: "+t.name);
            if(height)issues.Add("TEXT_HEIGHT: "+t.name);
            if(t.isTextTruncated)issues.Add("TEXT_TRUNCATED: "+t.name);
            texts.Add(new {path=Path(t.transform),text=t.text,fontSize=t.fontSize,screenBounds=Box(Bounds(t.rectTransform)),localBounds=Box(r),preferredWidth=needed.x,preferredHeight=needed.y,truncated=t.isTextTruncated,horizontalOverflow=width,verticalOverflow=height});
        }
        foreach(var graphic in panel.GetComponentsInChildren<Graphic>(false))
            if(graphic.raycastTarget)issues.Add("UNEXPECTED_RAYCAST_TARGET: "+Path(graphic.transform));
        return new {utc=DateTime.UtcNow.ToString("o"),scope="Read-only instrument geometry; not action-completion or visual acceptance",task=task.Kind.ToString(),task.Progress,task.Instruction,
            screenWidth=Screen.width,screenHeight=Screen.height,canvasMode=canvas.renderMode.ToString(),surface=Box(surface),actionStrip=strip?Box(hudBounds):null,issues,controls,texts};
    }
}
