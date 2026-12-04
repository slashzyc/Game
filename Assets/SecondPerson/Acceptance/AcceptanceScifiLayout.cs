// Standalone supplement to the existing Quality run. No new host or device.
// All changes use AcceptanceInputDriver and the ordinary player/settings UI.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using SecondPerson.UnityRuntime;

internal static class AcceptanceScifiLayout
{
    static LabSession session;
    static ReportWorkbench report;
    static string folder;
    static readonly List<object> operations=new List<object>();
    static readonly List<object> captures=new List<object>();
    static int captureIndex, warningCount;
    static void Need(bool okay,string message){if(!okay)throw new InvalidOperationException(message);}
    static string Domain(){return JsonConvert.SerializeObject(session.Model.State);}
    static readonly string[] SafeFields={"SafeRoom","SafeX","SafeY","SafeZ","SafeYaw"};
    static JObject Facts(string serialized)
    {
        var value=JObject.Parse(serialized);
        foreach(string field in SafeFields)value.Remove(field);
        return value;
    }
    static object[] Differences(string before,string after)
    {
        var a=JObject.Parse(before);var b=JObject.Parse(after);
        return a.Properties().Select(p=>p.Name).Union(b.Properties().Select(p=>p.Name)).Where(name=>!JToken.DeepEquals(a[name],b[name]))
            .Select(name=>(object)new{field=name,before=a[name],after=b[name],savePoseMetadata=SafeFields.Contains(name)}).ToArray();
    }
    static void SameFacts(string before,string context)
    {
        string after=Domain();var a=Facts(before);var b=Facts(after);
        string[] changed=a.Properties().Select(p=>p.Name).Union(b.Properties().Select(p=>p.Name)).Where(name=>!JToken.DeepEquals(a[name],b[name])).ToArray();
        operations.Add(new{assertion="all chapter facts unchanged; saved pose checked separately",context,changedProtectedFields=changed,rawDifferences=Differences(before,after)});
        Need(changed.Length==0,context+" changed protected chapter facts: "+string.Join(", ",changed));
    }
    static void SavedPoseMatchesPlayer(string before)
    {
        var state=session.Model.State;Vector3 expected=session.player.SafePosition;
        float yaw=session.player.visual?session.player.visual.eulerAngles.y:session.player.transform.eulerAngles.y;
        var room=session.chapter.RoomAt(expected);Need(room!=null,"No actual room for the report-close save.");
        Vector3 saved=new Vector3(state.SafeX,state.SafeY,state.SafeZ);
        float positionError=Vector3.Distance(saved,expected),yawError=Mathf.Abs(Mathf.DeltaAngle(state.SafeYaw,yaw));
        operations.Add(new{assertion="normal ReportClosed Save(false) records the actual safe pose",rawDifferences=Differences(before,Domain()),
            saved=new{state.SafeRoom,state.SafeX,state.SafeY,state.SafeZ,state.SafeYaw},expected=new{room=room.id,x=expected.x,y=expected.y,z=expected.z,yaw},positionError,yawError});
        Need(state.SafeRoom==room.id && positionError<=.0001f && yawError<=.0001f,"Report-close save metadata differs from actual safe player pose.");
    }
    static string Label(Button button){var text=button.GetComponentInChildren<TMP_Text>(true);return text?text.text:button.name;}
    static object RectValue(Rect r){return new{x=r.x,y=r.y,width=r.width,height=r.height};}
    static string NodePath(Transform t){return t.parent?NodePath(t.parent)+"/"+t.name:t.name;}
    static Rect Box(RectTransform r)
    {
        var points=new Vector3[4];r.GetWorldCorners(points);var canvas=r.GetComponentInParent<Canvas>();
        Camera camera=canvas && canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
        Vector2 min=new Vector2(float.PositiveInfinity,float.PositiveInfinity),max=new Vector2(float.NegativeInfinity,float.NegativeInfinity);
        foreach(var p in points){Vector2 q=RectTransformUtility.WorldToScreenPoint(camera,p);min=Vector2.Min(min,q);max=Vector2.Max(max,q);}
        return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
    }
    static bool Contains(Rect a,Rect b,float margin=2){return b.xMin>=a.xMin-margin && b.yMin>=a.yMin-margin && b.xMax<=a.xMax+margin && b.yMax<=a.yMax+margin;}
    static object State(){return new{frame=Time.frameCount,phase=session.Phase.ToString(),focused=Application.isFocused,width=Screen.width,height=Screen.height,
        largeText=GamePreferences.LargeText,worldDetail=GamePreferences.WorldDetail,mission=session.CurrentMission.Index,taskOn=session.TaskOn,taskCamera=session.orbit.InTaskView,
        position=new{x=session.player.transform.position.x,y=session.player.transform.position.y,z=session.player.transform.position.z}};}
    static string BuildHash()
    {
        string path=Path.Combine(Application.dataPath,"Managed","Assembly-CSharp.dll");
        if(!File.Exists(path))return "unavailable";
        using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path))).Replace("-","");
    }
    public static async Task<object> Run()
    {
        AcceptanceRun.RequireEnabled();Need(!Application.isEditor && Application.isPlaying,"Standalone Quality supplement only.");
        session=UnityEngine.Object.FindFirstObjectByType<LabSession>();Need(session && session.chapter && session.chapter.workbench,"Full chapter UI required.");
        Need(GamePreferences.IsIsolatedProfile && GamePreferences.Profile.StartsWith("acceptance-",StringComparison.Ordinal) && CheckpointStore.ActiveProfile.StartsWith("acceptance-",StringComparison.Ordinal),"Explicit isolated profiles required.");
        Need(session.Phase==InputPhase.Explore && session.CurrentMission.Index==1,"Quality must leave the unfinished first task in Explore.");
        report=session.chapter.workbench;folder=Path.Combine(AcceptanceRun.RunDirectory,"ScifiLayout");Directory.CreateDirectory(folder);
        operations.Clear();captures.Clear();captureIndex=warningCount=0;
        int originalWidth=Screen.width,originalHeight=Screen.height;bool originalLarge=GamePreferences.LargeText,originalBorderless=GamePreferences.Borderless;
        Need(originalBorderless || (originalWidth==1280 && originalHeight==720) || (originalWidth==1920 && originalHeight==1080),"Original display has no ordinary UI choice for restoration.");
        string originalDomain=Domain(),failure=null,restoreFailure=null;var started=DateTime.UtcNow;
        try
        {
            var target=session.objects.Single(o=>o && o.stableId=="handwritten_derivation");Need(target.standPoint,"Manuscript stand point unavailable.");
            await Input("navigate-point",new{x=target.standPoint.position.x,z=target.standPoint.position.z,seconds=60,tolerance=.18f},"Explore");
            Vector3 delta=target.Focus-session.player.transform.position;float yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg,gain=session.orbit.sensitivity*GamePreferences.LookSensitivity;
            await Input("mouse-delta",new{dx=Mathf.DeltaAngle(session.orbit.yaw,yaw)/gain,dy=(20-session.orbit.pitch)/(gain*(GamePreferences.InvertLookY?1:-1))},"Explore");await Wait(.6f);
            foreach(int width in new[]{1280,1920})foreach(bool large in new[]{false,true})
            {
                string tag=width+"x"+(width==1280?720:1080)+"-"+(large?"large":"standard");
                await SetDisplayAndText(width,width==1280?720:1080,large);
                await Capture(tag+"-settings-home");Footer("返回");
                await Click("视角与操作","Settings");await Capture(tag+"-settings-controls");Footer("返回设置");await Home();
                await Click("返回","Pause");await Capture(tag+"-pause");Footer("返回标题");await Click("继续","Explore");await Wait(.6f);
                Need(Screen.width==width && Screen.height==(width==1280?720:1080) && GamePreferences.LargeText==large,"Actual UI dimensions/text differ from the capture label.");
                await Capture(tag+"-mission-hud");
                await Manuscript(tag,target);
                await Report(tag);
                SameFacts(originalDomain,"Layout-only task/report interactions");
                Need(session.Phase==InputPhase.Explore && !session.TaskOn && !report.IsOpen,"UI did not return to normal exploration.");
                operations.Add(new{assertion="matrix combination returned through real controls",tag,state=State()});
            }
        }
        catch(Exception e){failure=e.ToString();try{await Capture("FAILED-layout-current-state");}catch(Exception c){operations.Add(new{captureFailure=c.Message});}}
        finally
        {
            try
            {
                await ReturnToExplore();await SetDisplayAndText(originalWidth,originalHeight,originalLarge,originalBorderless);
                await Home();await Click("返回","Pause");await Click("继续","Explore");await Wait(.5f);
                Need(Screen.width==originalWidth && Screen.height==originalHeight && GamePreferences.LargeText==originalLarge && GamePreferences.Borderless==originalBorderless,"Original display/text settings did not restore through UI.");
                SameFacts(originalDomain,"Completed layout supplement");
            }
            catch(Exception e){restoreFailure=e.ToString();}
        }
        string evidence=Path.Combine(folder,"layout-matrix-result.json");
        string status=failure==null && restoreFailure==null?(warningCount==0?"passed_engine_virtual_input_matrix":"passed_engine_virtual_input_matrix_with_layout_warnings"):"failed";
        File.WriteAllText(evidence,JsonConvert.SerializeObject(new{status,failure,restoreFailure,startedUtc=started.ToString("O"),completedUtc=DateTime.UtcNow.ToString("O"),
            buildAssemblySha256=BuildHash(),scope="Same standalone Quality host. All clicks, drags, keys and wheel events use AcceptanceInputDriver. No direct preference/phase/model/transform writes or UI event invocation.",
            limitations="Engine virtual input, not physical keyboard acceptance. Geometry warnings require visual review. Scrollable content outside its viewport is informational, not a failure. The report is the unfinished first-task workspace, not the fully populated final report.",
            restore=new{originalWidth,originalHeight,originalLarge,originalBorderless,success=restoreFailure==null},originalState=JObject.Parse(originalDomain),finalState=JObject.Parse(Domain()),rawStateDifferences=Differences(originalDomain,Domain()),warningCount,operations,captures},Formatting.Indented),new UTF8Encoding(false));
        if(status=="failed")throw new InvalidOperationException("Standalone UI layout supplement failed: "+evidence+"\n"+failure+"\n"+restoreFailure);
        return new{status,evidence,warningCount,captureCount=captures.Count};
    }
    static async Task Input(string operation,object args,string phase=null)
    {
        var result=JObject.FromObject(await AcceptanceInputDriver.Run(operation,JsonConvert.SerializeObject(args)));
        string outcome=(string)result["outcome"];
        operations.Add(new{operation,args,outcome,before=result.SelectToken("before.sample"),after=result.SelectToken("after.sample"),performedActions=result["performedActions"]});
        Need(outcome=="completed" || outcome=="arrived","Input failed: "+operation+" / "+outcome);
        if(phase!=null)Need(session.Phase.ToString()==phase,"Expected "+phase+", observed "+session.Phase);
    }
    static Task Wait(float seconds=.15f){return Input("wait",new{seconds});}
    static Task Key(string key,string phase=null){return Input("key",new{key,frames=3,settleFrames=8},phase);}
    static Button FindButton(string label)
    {
        var found=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(b=>b.isActiveAndEnabled && b.interactable && Label(b)==label).ToArray();
        Need(found.Length==1,"Expected one enabled button: "+label+", observed "+found.Length);return found[0];
    }
    static async Task<Vector2> Visible(RectTransform target)
    {
        float wheel=1;int previous=0;
        for(int i=0;i<40;i++)
        {
            Need(target && target.gameObject.activeInHierarchy,"UI target disappeared.");Rect box=Box(target),screen=new Rect(0,0,Screen.width,Screen.height);
            var scroll=target.GetComponentInParent<ScrollRect>();Rect viewport=scroll && scroll.viewport?Box(scroll.viewport):screen;
            if(screen.Contains(box.center) && viewport.Contains(box.center))return box.center;
            Need(scroll && scroll.viewport,"Offscreen target has no player scroll area: "+target.name);
            Need(box.center.x>=viewport.xMin && box.center.x<=viewport.xMax,"Horizontal overflow prevents clicking "+target.name);
            int direction=box.center.y<viewport.yMin?-1:1;if(previous!=0 && previous!=direction)wheel=Mathf.Max(.015625f,wheel*.5f);previous=direction;
            await Input("scroll",new{x=viewport.center.x,y=viewport.center.y,dx=0,dy=direction*wheel});await Wait(.12f);
        }
        throw new InvalidOperationException("Real wheel input did not reveal "+target.name);
    }
    static async Task Click(string label,string phase=null)
    {var b=FindButton(label);Vector2 point=await Visible((RectTransform)b.transform);await Input("click-point",new{x=point.x,y=point.y},phase);await Wait(.12f);}
    static void Footer(string label)
    {
        var button=FindButton(label);Need(!button.GetComponentInParent<ScrollRect>(),"Expected a fixed return control: "+label);
        Need(Contains(new Rect(0,0,Screen.width,Screen.height),Box((RectTransform)button.transform)),"Fixed return control clipped: "+label);
    }
    static async Task Home(){Need(session.Phase==InputPhase.Settings,"Settings expected.");if(session.view.eyebrow.text!="操作与设置")await Click("返回设置","Settings");}
    static async Task SetDisplayAndText(int width,int height,bool large,bool borderless=false)
    {
        Need(session.Phase==InputPhase.Explore,"Open settings from ordinary exploration.");await Key("Escape","Pause");await Click("操作与设置","Settings");
        await Click("窗口与显示","Settings");await Click(borderless?"无边框全屏 · 桌面分辨率":"窗口 · "+width+" × "+height,"Settings");await Wait(.7f);
        Need(Screen.width==width && Screen.height==height,"Display choice did not apply.");await Home();await Click("阅读与动作","Settings");
        if(GamePreferences.LargeText!=large)await Click("文字："+(GamePreferences.LargeText?"大号":"标准"),"Settings");
        Need(GamePreferences.LargeText==large,"Text-size choice did not apply.");await Home();await Wait(.25f);
    }
    static RectTransform Control(string name)
    {
        var found=UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None).Where(r=>r.gameObject.activeInHierarchy && r.name==name && r.GetComponentInParent<Canvas>() && r.GetComponentInParent<Canvas>().name=="FieldTaskCanvas").ToArray();
        Need(found.Length==1,"Expected one task control: "+name+", observed "+found.Length);return found[0];
    }
    static async Task Manuscript(string tag,Interactable target)
    {
        string before=Domain();Need(target.AvailableFrom(session.player.transform,session.outputCamera.transform) && session.view.IsInteractionFocusNear(target.Focus,.04f),"Visible E target is not the manuscript.");
        await Key("E","Action");await Wait(.7f);var task=session.GetComponent<FirstPersonTask>();
        Need(session.TaskOn && task && task.Kind==FieldTaskKind.Manuscript && session.orbit.InTaskView,"First-person manuscript did not open through E.");
        await Capture(tag+"-manuscript-open");
        Rect surface=Box(Control("TaskSurface"));Vector2 from=Box(Control("DragPiece")).center;Vector2 to=new Vector2(surface.center.x,surface.yMax-surface.height*.12f);
        await Input("drag",new{fromX=from.x,fromY=from.y,toX=to.x,toY=to.y,frames=16});await Wait(.2f);
        Need(session.TaskOn && Domain()==before,"Invalid drop unexpectedly completed the manuscript.");await Capture(tag+"-manuscript-error-feedback");
        Vector2 cancel=Box(Control("CancelButton")).center;Need(new Rect(0,0,Screen.width,Screen.height).Contains(cancel),"Task cancel is off screen.");
        await Input("click-point",new{x=cancel.x,y=cancel.y},"Explore");await Wait(.6f);
        Need(!session.TaskOn && !session.orbit.InTaskView && Domain()==before,"Task cancellation did not restore unchanged exploration.");
    }
    static async Task Report(string tag)
    {
        string before=Domain();await Key("Tab","Journal");await Click("整理报告与证据","Report");await Wait(.3f);
        Need(report.IsOpen && !report.modal.activeSelf,"Report did not open through journal.");await Capture(tag+"-report-workspace");Footer("关闭工作台");
        await Click("检查具体缺口","Report");Need(report.modal.activeSelf,"Report gap check did not open a visible response.");await Capture(tag+"-report-gap-response");
        await Click("返回整理","Report");Need(!report.modal.activeSelf,"Report response could not return to editing.");
        await Click("关闭工作台","Journal");await Click("返回","Explore");await Wait(.3f);
        Need(!report.IsOpen && session.Phase==InputPhase.Explore,"Report inspection failed to return to exploration.");
        SameFacts(before,"Report inspection");SavedPoseMatchesPlayer(before);
    }
    static async Task ReturnToExplore()
    {
        for(int i=0;i<8 && session.Phase!=InputPhase.Explore;i++)
        {
            switch(session.Phase)
            {
                case InputPhase.Action:
                    Need(session.TaskOn,"Cannot automatically interrupt an unrelated action.");Vector2 cancel=Box(Control("CancelButton")).center;
                    await Input("click-point",new{x=cancel.x,y=cancel.y},"Explore");await Wait(.5f);break;
                case InputPhase.Report:
                    if(report.modal.activeSelf)await Key("Escape","Report");else await Click("关闭工作台","Journal");break;
                case InputPhase.Journal:await Click("返回","Explore");break;
                case InputPhase.Settings:await Home();await Click("返回","Pause");break;
                case InputPhase.Pause:await Click("继续","Explore");break;
                default:throw new InvalidOperationException("No ordinary return plan for "+session.Phase);
            }
        }
        Need(session.Phase==InputPhase.Explore,"Could not return to exploration with actual input.");
    }
    static async Task Capture(string tag)
    {
        await Wait(.25f);Canvas.ForceUpdateCanvases();var geometry=Geometry();string name=(++captureIndex).ToString("000")+"-"+tag;
        string json=Path.Combine(folder,name+".json"),png=Path.Combine(folder,name+".png");
        File.WriteAllText(json,JsonConvert.SerializeObject(geometry,Formatting.Indented),new UTF8Encoding(false));
        AcceptanceRun.CapturePendingUntilFrame=Time.frameCount+18;ScreenCapture.CaptureScreenshot(png);await Wait(.1f);
        var deadline=DateTime.UtcNow.AddSeconds(10);while((!File.Exists(png) || new FileInfo(png).Length==0) && DateTime.UtcNow<deadline)await Wait(.06f);
        Need(File.Exists(png) && new FileInfo(png).Length>0,"Screenshot missing: "+png);
        captures.Add(new{tag,png,json,state=State(),source="Actual standalone composited frame; geometry measured immediately before capture"});
    }
    static object Geometry()
    {
        var texts=new List<object>();var buttons=new List<object>();var blocks=new List<object>();var warnings=new List<string>();
        Rect screen=new Rect(0,0,Screen.width,Screen.height);
        foreach(var t in UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsSortMode.None))
        {
            if(!(t is TextMeshProUGUI) || !t.isActiveAndEnabled || string.IsNullOrWhiteSpace(t.text))continue;
            t.ForceMeshUpdate();var r=t.rectTransform;var scroll=t.GetComponentInParent<ScrollRect>();bool scrollContent=scroll && scroll.content && t.transform.IsChildOf(scroll.content);
            Vector2 need=t.GetPreferredValues(t.text,Mathf.Max(1,r.rect.width),float.PositiveInfinity);Rect box=Box(r);
            bool horizontal=need.x>r.rect.width+3,vertical=need.y>r.rect.height+3,truncated=t.isTextTruncated,offscreen=!Contains(screen,box);
            if(horizontal)warnings.Add("TEXT_WIDTH: "+NodePath(t.transform));if(vertical)warnings.Add("TEXT_HEIGHT: "+NodePath(t.transform));if(truncated)warnings.Add("TEXT_TRUNCATED: "+NodePath(t.transform));
            if(offscreen && !scrollContent)warnings.Add("NONSCROLL_TEXT_OFF_SCREEN: "+NodePath(t.transform));
            texts.Add(new{path=NodePath(t.transform),text=t.text,fontSize=t.fontSize,localBounds=RectValue(r.rect),screenBounds=RectValue(box),preferredWidth=need.x,preferredHeight=need.y,horizontal,vertical,truncated,offscreen,scrollContent});
        }
        foreach(var b in UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
        {
            if(!b.isActiveAndEnabled)continue;Rect box=Box((RectTransform)b.transform);var scroll=b.GetComponentInParent<ScrollRect>();bool content=scroll && scroll.content && b.transform.IsChildOf(scroll.content);
            bool offscreen=!Contains(screen,box),clipped=content && scroll.viewport && !Contains(Box(scroll.viewport),box);
            if(offscreen && !content)warnings.Add("NONSCROLL_BUTTON_OFF_SCREEN: "+Label(b));
            buttons.Add(new{label=Label(b),b.interactable,screenBounds=RectValue(box),scrollContent=content,clipped,offscreen});
        }
        var reserve=new List<RectTransform>();
        if(session.view.hudRoot)
        {
            foreach(string name in new[]{"当前行动","当前位置","可用资源","探索操作","任务目的地","第一人称操作提示"})
            {var t=session.view.hudRoot.transform.Find(name) as RectTransform;if(t && t.gameObject.activeInHierarchy)reserve.Add(t);}
            var group=session.view.hudRoot.GetComponent<CanvasGroup>();if(!group || group.blocksRaycasts || group.interactable)warnings.Add("HUD_INTERCEPTS_POINTER");
        }
        foreach(var root in new[]{session.view.promptRoot,session.view.toastRoot})if(root && root.activeInHierarchy)reserve.Add((RectTransform)root.transform);
        for(int i=0;i<reserve.Count;i++)
        {
            Rect box=Box(reserve[i]);blocks.Add(new{name=reserve[i].name,screenBounds=RectValue(box)});
            if(!Contains(screen,box))warnings.Add("HUD_OFF_SCREEN: "+reserve[i].name);
            for(int j=i+1;j<reserve.Count;j++)if(box.Overlaps(Box(reserve[j])))warnings.Add("HUD_OVERLAP: "+reserve[i].name+" / "+reserve[j].name);
        }
        var instrument=new List<object>();
        if(session.TaskOn)
        {
            var surface=Control("TaskSurface");var hud=session.view.GetComponent<SciFiHud>();Rect taskStrip=hud && hud.ActionPanel && hud.ActionPanel.gameObject.activeInHierarchy?Box(hud.ActionPanel):new Rect();
            foreach(string name in new[]{"DragPiece","DropSocket","CancelButton","DialTrack","DialHandle","LatchPad","SensorGrip","CapturePad","PowerSwitch1","PowerSwitch2","PowerSwitch3","SignatureLine"})
            {
                var r=surface.Find(name) as RectTransform;if(!r || !r.gameObject.activeInHierarchy)continue;Rect box=Box(r);
                if(!Contains(screen,box))warnings.Add("TASK_CONTROL_OFF_SCREEN: "+name);
                if(taskStrip.Overlaps(box))warnings.Add("TASK_STRIP_OVERLAPS_CONTROL: "+name);
                instrument.Add(new{name,screenBounds=RectValue(box)});
            }
            if(!surface.Find("InstrumentHousing"))warnings.Add("INSTRUMENT_ART_MISSING");
        }
        warningCount+=warnings.Count;
        return new{utc=DateTime.UtcNow.ToString("O"),state=State(),warnings,texts,buttons,blocks,instrument,
            interpretation="Warnings are observations, not automatic visual failure. Scroll content may intentionally lie beyond its viewport. Real click/return assertions are recorded separately."};
    }
}
