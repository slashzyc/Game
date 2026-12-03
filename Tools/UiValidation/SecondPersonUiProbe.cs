// Ephemeral Editor-only validation: loaded by Pipeline script run, never imported into Assets.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using SecondPerson.UnityRuntime;

public static class SecondPersonUiProbe
{
    static LabSession Session()
    {
        if (!Application.isPlaying || EditorApplication.isPaused)
            throw new InvalidOperationException("Requires the already-running, unpaused root-owned Play session.");
        var s=UnityEngine.Object.FindFirstObjectByType<LabSession>();
        if (!s || !s.view) throw new InvalidOperationException("LabSession / ChapterView missing.");
        return s;
    }
    static async Task Settle()
    {
        int frame=Time.frameCount;
        var timer=Stopwatch.StartNew();
        while (Time.frameCount<frame+3 || timer.ElapsedMilliseconds<500)
        {
            if(timer.ElapsedMilliseconds>8000) throw new TimeoutException("Player loop did not advance three frames.");
            await Task.Delay(35);
        }
        Canvas.ForceUpdateCanvases();
    }
    static string Label(Button button)
    {
        var t=button.GetComponentInChildren<TMP_Text>(true);
        if(t) return t.text;
        var old=button.GetComponentInChildren<Text>(true);
        return old?old.text:button.name;
    }
    static Rect ScreenRect(RectTransform r)
    {
        var corners=new Vector3[4]; r.GetWorldCorners(corners);
        var canvas=r.GetComponentInParent<Canvas>();
        Camera camera=canvas && canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
        var a=RectTransformUtility.WorldToScreenPoint(camera,corners[0]);
        var b=RectTransformUtility.WorldToScreenPoint(camera,corners[2]);
        return Rect.MinMaxRect(Mathf.Min(a.x,b.x),Mathf.Min(a.y,b.y),Mathf.Max(a.x,b.x),Mathf.Max(a.y,b.y));
    }
    static object Box(Rect r) { return new { x=r.x,y=r.y,width=r.width,height=r.height }; }
    static bool Contains(Rect outside,Rect inside,float tolerance=2)
    { return inside.xMin>=outside.xMin-tolerance && inside.xMax<=outside.xMax+tolerance && inside.yMin>=outside.yMin-tolerance && inside.yMax<=outside.yMax+tolerance; }
    static string Path(Transform t)
    { return t.parent?Path(t.parent)+"/"+t.name:t.name; }
    static Bounds OrientedBounds(Renderer renderer,Transform page)
    {
        Bounds box=renderer.localBounds, result=new Bounds(); bool first=true;
        Vector3 right=page.right.normalized, up=page.up.normalized, forward=page.forward.normalized;
        for(int i=0;i<8;i++)
        {
            Vector3 corner=box.center+Vector3.Scale(box.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
            Vector3 world=renderer.transform.TransformPoint(corner)-page.position;
            Vector3 point=new Vector3(Vector3.Dot(world,right),Vector3.Dot(world,up),Vector3.Dot(world,forward));
            if(first){result=new Bounds(point,Vector3.zero);first=false;}else result.Encapsulate(point);
        }
        return result;
    }
    static object Paper(GameObject page)
    {
        if(!page) return null;
        var surface=page.GetComponent<Renderer>();
        var text=page.GetComponentsInChildren<TextMesh>(true).FirstOrDefault(t=>t.name=="笔记");
        if(!surface || !text) return new {name=page.name,missing=true};
        Bounds p=OrientedBounds(surface,page.transform), t=OrientedBounds(text.GetComponent<Renderer>(),page.transform);
        float safeWidth=p.size.x-.048f,safeDepth=p.size.z-.060f;
        return new {name=page.name,active=page.activeInHierarchy,pageWidth=p.size.x,pageDepth=p.size.z,pageThickness=p.size.y,
            textWidth=t.size.x,textDepth=t.size.z,safeWidth,safeDepth,clearance=t.min.y-p.max.y,
            boundsAvailable=t.size.x>.00001f && t.size.z>.00001f,insideSafeWidth=t.size.x>.00001f && Mathf.Abs(t.center.x-p.center.x)+t.extents.x<=safeWidth*.5f+.0005f,
            insideSafeDepth=t.size.z>.00001f && Mathf.Abs(t.center.z-p.center.z)+t.extents.z<=safeDepth*.5f+.0005f,
            noPenetration=t.min.y-p.max.y>=-.0001f,
            text=text.text,shader=text.GetComponent<Renderer>().sharedMaterial.shader.name};
    }
    static object Snapshot(LabSession s)
    {
        Canvas.ForceUpdateCanvases();
        PlayModeWindow.GetRenderingResolution(out uint width,out uint height);
        var texts=new List<object>(); var buttons=new List<object>(); var scrolls=new List<object>();
        var issues=new List<string>(); var screen=new Rect(0,0,Screen.width,Screen.height);
        foreach(var t in s.view.GetComponentsInChildren<TMP_Text>(false))
        {
            if(!t.enabled || string.IsNullOrWhiteSpace(t.text)) continue;
            t.ForceMeshUpdate();
            Rect rect=t.rectTransform.rect, bounds=ScreenRect(t.rectTransform);
            Vector2 needed=t.GetPreferredValues(t.text,Mathf.Max(1,rect.width),float.PositiveInfinity);
            var scroll=t.GetComponentInParent<ScrollRect>();
            bool scrollContent=scroll && scroll.content && t.transform.IsChildOf(scroll.content);
            bool h=needed.x>rect.width+3;
            bool v=needed.y>rect.height+3;
            bool outside=!Contains(screen,bounds);
            string path=Path(t.transform);
            if(h) issues.Add("TEXT_WIDTH: "+path);
            if(v) issues.Add("TEXT_HEIGHT: "+path);
            if(t.isTextTruncated) issues.Add("TRUNCATED: "+path);
            if(outside && !scrollContent) issues.Add("OFF_SCREEN: "+path);
            texts.Add(new {path,text=t.text,font=t.font?t.font.name:"",fontSize=t.fontSize,
                rect=Box(rect),screenBounds=Box(bounds),preferredWidth=needed.x,preferredHeight=needed.y,
                overflowing=t.isTextOverflowing,firstOverflowCharacterIndex=t.firstOverflowCharacterIndex,
                truncated=t.isTextTruncated,overflowMode=t.overflowMode.ToString(),horizontalOverflow=h,
                verticalOverflow=v,insideScrollableContent=scrollContent,offScreen=outside});
        }
        foreach(var b in s.view.GetComponentsInChildren<Button>(false))
        {
            Rect bounds=ScreenRect((RectTransform)b.transform);
            var scroll=b.GetComponentInParent<ScrollRect>();
            bool scrollContent=scroll && scroll.content && b.transform.IsChildOf(scroll.content);
            bool clipped=scrollContent && scroll.viewport && !Contains(ScreenRect(scroll.viewport),bounds);
            bool outside=!Contains(screen,bounds);
            if(outside && !scrollContent) issues.Add("BUTTON_OFF_SCREEN: "+Label(b));
            if(clipped && UnityEngine.EventSystems.EventSystem.current && UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject==b.gameObject) issues.Add("SELECTED_BUTTON_CLIPPED: "+Label(b));
            buttons.Add(new {label=Label(b),interactable=b.interactable,screenBounds=Box(bounds),
                offScreen=outside,clippedByScroll=clipped,insideScrollableContent=scrollContent,
                scrollable=scrollContent && scroll.vertical && scroll.content.rect.height>scroll.viewport.rect.height+2,
                selected=UnityEngine.EventSystems.EventSystem.current && UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject==b.gameObject});
        }
        if(s.view.toastRoot.activeInHierarchy)
        {
            Rect toastBox=ScreenRect((RectTransform)s.view.toastRoot.transform);
            foreach(var b in s.view.GetComponentsInChildren<Button>(false))
                if(toastBox.Overlaps(ScreenRect((RectTransform)b.transform))) issues.Add("TOAST_OVERLAPS_BUTTON: "+Label(b));
        }
        foreach(var scroll in s.view.GetComponentsInChildren<ScrollRect>(false))
        {
            if(!scroll.content || !scroll.viewport) continue;
            scrolls.Add(new {path=Path(scroll.transform),viewport=Box(ScreenRect(scroll.viewport)),
                viewportLocalHeight=scroll.viewport.rect.height,contentHeight=scroll.content.rect.height,
                position=scroll.verticalNormalizedPosition,vertical=scroll.vertical,
                remainingHeight=Mathf.Max(0,scroll.content.rect.height-scroll.viewport.rect.height)});
        }
        return new {utc=DateTime.UtcNow.ToString("o"),phase=s.Phase.ToString(),frame=Time.frameCount,
            gameViewWidth=width,gameViewHeight=height,screenWidth=Screen.width,screenHeight=Screen.height,
            checkpointExists=CheckpointStore.Exists,largeText=PlayerPrefs.GetInt("accessibility.largeText",0),
            panelAlpha=s.view.panelGroup?s.view.panelGroup.alpha:1,texts,buttons,scrolls,issues,
            toastState=new {active=s.view.toastRoot.activeInHierarchy,text=s.view.toast.text,bounds=Box(ScreenRect((RectTransform)s.view.toastRoot.transform)),
                overlappingButtons=s.view.toastRoot.activeInHierarchy?s.view.GetComponentsInChildren<Button>(false).Where(b=>ScreenRect((RectTransform)s.view.toastRoot.transform).Overlaps(ScreenRect((RectTransform)b.transform))).Select(Label).ToArray():new string[0]},
            surfaceAlpha=new {panel=s.view.panelBackground.color.a,
                hud=s.view.hudRoot.GetComponent<Image>()?s.view.hudRoot.GetComponent<Image>().color.a:-1,
                preview=s.view.inspectionRoot.GetComponent<Image>()?s.view.inspectionRoot.GetComponent<Image>().color.a:-1},
            manuscript=new {original=Paper(s.visuals.originalPage),corrected=Paper(s.visuals.correctedPage)},
            preview=new {active=s.view.inspectionImage.gameObject.activeInHierarchy,cameraEnabled=s.inspection.inspectionCamera.enabled,
                width=s.view.inspectionImage.texture?s.view.inspectionImage.texture.width:0,height=s.view.inspectionImage.texture?s.view.inspectionImage.texture.height:0,
                renderTextureCreated=s.view.inspectionImage.texture is RenderTexture rt && rt.IsCreated(),
                renderers=s.inspection.pivot.GetComponentsInChildren<Renderer>().Length,
                paper=s.inspection.pivot.GetComponentsInChildren<TextMesh>().Where(t=>t.name=="笔记").Select(t=>Paper(t.transform.parent.gameObject)).ToArray(),
                resetDelegateBound=s.view.ResetInspection!=null,
                resetPersistentListeners=s.view.GetComponentsInChildren<Button>(true).Where(b=>Label(b)=="重置视角").Select(b=>b.onClick.GetPersistentEventCount()).ToArray()},
            playerPosition=new {x=s.player.transform.position.x,y=s.player.transform.position.y,z=s.player.transform.position.z},
            availableInteractions=s.objects.Where(i=>i && i.isActiveAndEnabled && i.AvailableFrom(s.player.transform,s.outputCamera.transform)).Select(i=>new {id=i.stableId,title=i.title,distance=Vector3.Distance(i.Focus,s.player.transform.position)}).ToArray()};
    }
    public static async Task<object> Run(string operation,string value,int width,int height)
    {
        var s=Session(); string before=s.Phase.ToString(); int firstFrame=Time.frameCount;
        switch(operation)
        {
            case "snapshot": break;
            case "resize":
                if(!((width==1920 && height==1080)||(width==1280 && height==720))) throw new ArgumentException("Only the requested two resolutions are permitted.");
                PlayModeWindow.SetCustomRenderingResolution((uint)width,(uint)height,"Second Person UI Validation"); break;
            case "click":
            case "click-prefix":
                var matches=s.view.GetComponentsInChildren<Button>(false).Where(b=>b.interactable && (operation=="click"?Label(b)==value:Label(b).StartsWith(value,StringComparison.Ordinal))).ToArray();
                if(matches.Length!=1) throw new InvalidOperationException("Expected one enabled button '"+value+"'; found "+matches.Length);
                if(value=="退出" || value=="开始新的记录" || value=="保存检查点") throw new InvalidOperationException("This UI suite does not overwrite saves or quit the app.");
                matches[0].onClick.Invoke(); break;
            case "scroll-body-bottom": s.view.scroll.verticalNormalizedPosition=0; break;
            case "scroll-body-top": s.view.scroll.verticalNormalizedPosition=1; break;
            case "scroll-actions-bottom": s.view.actionsScroll.verticalNormalizedPosition=0; break;
            case "scroll-actions-top": s.view.actionsScroll.verticalNormalizedPosition=1; break;
            case "assert-no-toast":
                if(s.view.toastRoot.activeInHierarchy || !string.IsNullOrEmpty(s.view.toast.text)) throw new InvalidOperationException("Previous-page toast was not cleared by Present."); break;
            case "notify-ui-test": s.view.Notify("UI 通知位置验证"); break;
            case "resume-setup": s.Resume(); break;
            case "pause-setup":
                if(s.Phase!=InputPhase.Explore) throw new InvalidOperationException("Pause setup requires Explore.");
                // Optional diagnosed fallback only: state setup is not evidence of keyboard input.
                typeof(LabSession).GetMethod("Pause",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(s,null); break;
            case "journal-setup":
                typeof(LabSession).GetMethod("OpenJournal",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(s,null); break;
            case "dialogue-setup":
                if(s.Phase!=InputPhase.Explore) throw new InvalidOperationException("Dialogue setup requires Explore.");
                // Root-authorized UI state setup; not evidence of walking/NPC interaction.
                typeof(LabSession).GetMethod("Dialogue",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(s,null); break;
            case "inspection-setup":
                if(s.Phase!=InputPhase.Explore) throw new InvalidOperationException("Inspection setup requires Explore.");
                if(value!="sensor_rack" && value!="calibration_station" && value!="handwritten_derivation") throw new InvalidOperationException("Only the requested existing inspection objects are permitted.");
                var item=s.objects.Single(i=>i && i.stableId==value);
                typeof(LabSession).GetMethod("OpenObject",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(s,new object[]{item}); break;
            case "rotate-preview-setup":
                if(s.Phase!=InputPhase.Inspect || !s.inspection.inspectionCamera.enabled) throw new InvalidOperationException("No active inspection preview.");
                SessionState.SetString("SecondPerson.UiProbe.ResetRotation",JsonUtility.ToJson(s.inspection.pivot.localRotation));
                s.inspection.pivot.localRotation=Quaternion.Euler(40,70,10); break;
            case "assert-preview-reset":
                string expected=SessionState.GetString("SecondPerson.UiProbe.ResetRotation","");
                if(string.IsNullOrEmpty(expected)) throw new InvalidOperationException("Reset baseline was not captured before rotating the preview.");
                float angle=Quaternion.Angle(s.inspection.pivot.localRotation,JsonUtility.FromJson<Quaternion>(expected));
                if(angle>.1f || !s.inspection.inspectionCamera.enabled || !s.view.inspectionImage.texture) throw new InvalidOperationException("Preview reset or live texture assertion failed.");
                break;
            case "measure-corrected-page":
                var corrected=s.visuals.correctedPage; bool wasActive=corrected.activeSelf;
                try { corrected.SetActive(true); await Settle(); return new {operation,scope="Temporarily activated inactive mesh for geometric measurement only; restored in finally",corrected=Paper(corrected)}; }
                finally { corrected.SetActive(wasActive); }
            case "assert-phase":
                if(s.Phase.ToString()!=value) throw new InvalidOperationException("Expected "+value+", observed "+s.Phase); break;
            default: throw new ArgumentException("Unknown validation operation: "+operation);
        }
        await Settle();
        PlayModeWindow.GetRenderingResolution(out uint rw,out uint rh);
        if(operation=="resize" && (rw!=width || rh!=height || Screen.width!=width || Screen.height!=height))
            throw new InvalidOperationException("Actual layout resolution does not match requested pixels.");
        return new {operation,value,before,after=s.Phase.ToString(),firstFrame,lastFrame=Time.frameCount,snapshot=Snapshot(s)};
    }
}








