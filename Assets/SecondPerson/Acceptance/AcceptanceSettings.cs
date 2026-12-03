// Opt-in Windows acceptance. Mutations enter only through normal virtual input and the product UI.
using System;
using System.Collections.Generic;
using System.Diagnostics;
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
using SecondPerson;
using SecondPerson.UnityRuntime;

internal static class AcceptanceSettings
{
    static LabSession session;
    static readonly List<object> actions=new List<object>();
    static string folder;
    static string Primary { get { return Path.Combine(CheckpointStore.DirectoryPath,"chapter1-checkpoint.json"); } }
    static string ResumeFile(string name) { return Path.Combine(AcceptanceRun.ResumeDirectory,name); }
    static void Need(bool condition,string message) { if(!condition)throw new InvalidOperationException(message); }
    static string Hash(string path)
    {
        if(!File.Exists(path))return "absent";
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","");
    }
    static string BuildHash { get { return Hash(Path.Combine(Application.dataPath,"Managed","Assembly-CSharp.dll")); } }
    static int Pid { get { using(var p=Process.GetCurrentProcess())return p.Id; } }
    static string ProcessStart { get { using(var p=Process.GetCurrentProcess())return p.StartTime.ToUniversalTime().ToString("O"); } }
    static void Write(string path,object value) { File.WriteAllText(path,JsonConvert.SerializeObject(value,Formatting.Indented),new UTF8Encoding(false)); }
    static JObject Read(string path) { Need(File.Exists(path),"Required prior-process evidence missing: "+path);return JObject.Parse(File.ReadAllText(path)); }
    static JObject Saved() { return Read(GamePreferences.StoragePath); }
    static bool Below(string path,string root) { return Path.GetFullPath(path).StartsWith(Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase); }
    static void RequireIsolation()
    {
        AcceptanceRun.RequireEnabled();Need(!Application.isEditor&&Application.isPlaying,"Actual standalone Player required.");
        Need(CheckpointStore.ActiveProfile.StartsWith("acceptance-",StringComparison.Ordinal)&&GamePreferences.Profile.StartsWith("acceptance-",StringComparison.Ordinal),"Both profiles must begin with acceptance-.");
        Need(Below(CheckpointStore.DirectoryPath,@"D:\UNITY")&&Below(GamePreferences.StoragePath,@"D:\UNITY")&&Below(AcceptanceRun.RunDirectory,@"D:\UNITY"),"All acceptance files must remain under D:/UNITY.");
        Need(Path.GetFileName(CheckpointStore.DirectoryPath)==CheckpointStore.ActiveProfile&&Path.GetFileNameWithoutExtension(GamePreferences.StoragePath)==GamePreferences.Profile,"Profile path mismatch.");
    }
    public static async Task<object> Run(string operation)
    {
        RequireIsolation();session=UnityEngine.Object.FindFirstObjectByType<LabSession>();Need(session&&session.chapter,"Full first chapter required.");
        folder=AcceptanceRun.RunDirectory;actions.Clear();Directory.CreateDirectory(AcceptanceRun.ResumeDirectory);
        DateTime started=DateTime.UtcNow;object before=Snapshot();string failure=null;
        try
        {
            switch(operation)
            {
                case "SettingsPrepare":await PrepareSettings();break;
                case "SettingsFault":await SettingsFault();break;
                case "SettingsFinish":await FinishSettings(false);break;
                case "SettingsVerifyOn":await FinishSettings(true);break;
                case "RecoveryPrepare":await PrepareRecovery();break;
                case "RecoveryFinish":await FinishRecovery();break;
                default:throw new ArgumentException("Unknown settings/recovery mode: "+operation);
            }
        }
        catch(Exception e){failure=e.ToString();try{await Capture("FAILED-settings-recovery");}catch(Exception capture){actions.Add(new{captureFailure=capture.Message});}}
        string result=Path.Combine(folder,"settings-recovery-result.json");
        Write(result,new{operation,status=failure==null?"passed_engine_virtual_input_segment":"failed",failure,startedUtc=started.ToString("O"),completedUtc=DateTime.UtcNow.ToString("O"),before,after=Snapshot(),actions,
            scope="Windows Player virtual Keyboard/Mouse via normal Input System/UI raycasts. No callbacks, preference setters, Model/Phase/transform writes. Isolated recovery corruption is a file fixture, never route-completion evidence."});
        if(failure!=null)throw new InvalidOperationException("Settings/recovery failed: "+result+"\n"+failure);
        return new{operation,result,status="passed_engine_virtual_input_segment",actionCount=actions.Count};
    }
    static object Snapshot()
    {
        var q=session.outputCamera.GetComponent<LowResolutionWorld>();
        return new{frame=Time.frameCount,processId=Pid,processStartedUtc=ProcessStart,buildAssemblySha256=BuildHash,phase=session.Phase.ToString(),title=session.view.heading.text,eyebrow=session.view.eyebrow.text,body=session.view.body.text,
            saveProfile=CheckpointStore.ActiveProfile,settingsProfile=GamePreferences.Profile,settingsPath=GamePreferences.StoragePath,settingsSha256=Hash(GamePreferences.StoragePath),checkpointSha256=Hash(Primary),
            preferences=new{worldDetail=GamePreferences.WorldDetail,shadows=GamePreferences.ShadowsEnabled,lookSensitivity=GamePreferences.LookSensitivity,invertLookY=GamePreferences.InvertLookY,masterVolume=GamePreferences.MasterVolume,ambienceVolume=GamePreferences.AmbienceVolume,largeText=GamePreferences.LargeText,automaticContact=GamePreferences.AutomaticContact,hasDisplayPreference=GamePreferences.HasDisplayPreference,borderless=GamePreferences.Borderless,windowWidth=GamePreferences.WindowWidth,windowHeight=GamePreferences.WindowHeight},
            actual=new{width=Screen.width,height=Screen.height,displayMode=Screen.fullScreenMode.ToString(),renderScale=q?q.CurrentRenderScale:0,shadowDistance=q?q.CurrentShadowDistance:-1,mainLightShadowSupport=q&&q.MainLightShadowSupport,additionalLightShadowSupport=q&&q.AdditionalLightShadowSupport,masterVolume=session.sound.MasterVolume,ambienceVolume=session.sound.AmbienceVolume,cameraYaw=session.orbit.yaw,cameraPitch=session.orbit.pitch},
            controls=UnityEngine.Object.FindObjectsByType<Selectable>(FindObjectsSortMode.None).Where(c=>c.gameObject.activeInHierarchy).Select(c=>new{name=c.name,kind=c.GetType().Name,interactable=c.IsInteractable(),label=c is Button?Label((Button)c):SliderTitle(c as Slider),rect=RectValues(Box((RectTransform)c.transform))}).ToArray()};
    }
    static float[] RectValues(Rect r) { return new[]{r.x,r.y,r.width,r.height}; }
    static string Label(Button b) { var t=b.GetComponentInChildren<TMP_Text>(true);return t?t.text:b.name; }
    static string SliderTitle(Slider s) { return s&&s.transform.parent?s.transform.parent.name:""; }
    static Rect Box(RectTransform r)
    {
        var c=new Vector3[4];r.GetWorldCorners(c);var cv=r.GetComponentInParent<Canvas>();Camera camera=cv&&cv.renderMode!=RenderMode.ScreenSpaceOverlay?cv.worldCamera:null;
        Vector2 a=RectTransformUtility.WorldToScreenPoint(camera,c[0]),b=RectTransformUtility.WorldToScreenPoint(camera,c[2]);return Rect.MinMaxRect(a.x,a.y,b.x,b.y);
    }
    static async Task Input(string op,object args,string phase=null)
    {
        JObject r=JObject.FromObject(await AcceptanceInputDriver.Run(op,JsonConvert.SerializeObject(args)));
        actions.Add(new{operation=op,arguments=args,outcome=(string)r["outcome"],inputPath=(string)r["inputPath"],before=r.SelectToken("before.sample"),after=r.SelectToken("after.sample"),performedActions=r["performedActions"]});
        Need((string)r["outcome"]=="completed","Input did not complete: "+op);
        if(phase!=null)Need(session.Phase.ToString()==phase,"Expected "+phase+" after "+op+", found "+session.Phase);
    }
    static Task Wait(int frames=8) { return Input("wait",new{frames}); }
    static Task Key(string key,string phase=null) { return Input("key",new{key,frames=3,settleFrames=10},phase); }
    static async Task<Vector2> Visible(RectTransform r)
    {
        float amount=120;int last=0;
        for(int i=0;i<40;i++)
        {
            Need(r&&r.gameObject.activeInHierarchy,"UI target disappeared.");Rect box=Box(r),screen=new Rect(0,0,Screen.width,Screen.height);
            var scroll=r.GetComponentInParent<ScrollRect>();Rect viewport=scroll&&scroll.viewport?Box(scroll.viewport):screen;
            if(screen.Contains(box.center)&&viewport.Contains(box.center))return box.center;
            Need(scroll&&scroll.viewport,"Offscreen control has no scroll area: "+r.name);Need(box.center.x>=viewport.xMin&&box.center.x<=viewport.xMax,"Horizontal UI overflow: "+r.name);
            int direction=box.center.y<viewport.yMin?-1:1;if(last!=0&&last!=direction)amount=Mathf.Max(4,amount/2);last=direction;
            await Input("scroll",new{x=viewport.center.x,y=viewport.center.y,dx=0,dy=direction*amount});await Wait(2);
        }
        throw new InvalidOperationException("Mouse wheel did not reveal "+r.name);
    }
    static Button Button(string label,bool prefix=false)
    {
        var a=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(b=>b.gameObject.activeInHierarchy&&b.interactable&&(prefix?Label(b).StartsWith(label,StringComparison.Ordinal):Label(b)==label)).ToArray();
        Need(a.Length==1,"Expected one enabled button '"+label+"', found "+a.Length);return a[0];
    }
    static async Task ClickButton(Button button,string phase=null)
    {
        Need(button&&button.isActiveAndEnabled&&button.interactable,"Required button unavailable.");Vector2 p=await Visible((RectTransform)button.transform);
        await Input("click-point",new{x=p.x,y=p.y},phase);await Wait(4);
    }
    static Task Click(string label,string phase=null,bool prefix=false) { return ClickButton(Button(label,prefix),phase); }
    static void Footer(string label)
    {
        var b=Button(label);Rect r=Box((RectTransform)b.transform);Need(r.xMin>=-1&&r.yMin>=-1&&r.xMax<=Screen.width+1&&r.yMax<=Screen.height+1,"Fixed return button clipped: "+label);
        Need(!b.GetComponentInParent<ScrollRect>(),"Return button must remain outside scrolling content.");
        actions.Add(new{assertion="fixed return fully visible",label,width=Screen.width,height=Screen.height,largeText=GamePreferences.LargeText,rect=RectValues(r)});
    }
    static async Task Capture(string name)
    {
        // Wait for the product's 0.15 -> 1 panel fade in real time, including high-refresh Players.
        double stableAt=Time.realtimeSinceStartupAsDouble+.22;
        while(Time.realtimeSinceStartupAsDouble<stableAt)await Wait(8);
        string file=Path.Combine(folder,actions.Count.ToString("0000")+"-"+name+".png");AcceptanceRun.CapturePendingUntilFrame=Time.frameCount+18;ScreenCapture.CaptureScreenshot(file);await Wait(6);
        DateTime end=DateTime.UtcNow.AddSeconds(8);while((!File.Exists(file)||new FileInfo(file).Length==0)&&DateTime.UtcNow<end)await Wait(3);
        Need(File.Exists(file)&&new FileInfo(file).Length>0,"Screenshot did not finish: "+file);actions.Add(new{screenshot=file,state=Snapshot(),source="actual Windows Player composited frame"});
    }
    static async Task Fresh()
    {
        Need(session.Phase==InputPhase.Title,"Prepare must start at the newly launched title menu.");
        await Click("开始新的记录","Opening");await Click("继续","Opening");await Click("继续","Opening");await Click("开始调查","Explore");
        Need(session.Model.State.Outcome==ChapterOutcome.None,"Fresh chapter unexpectedly has an ending.");
    }
    static async Task OpenSettings()
    {
        if(session.Phase==InputPhase.Explore)await Key("Escape","Pause");
        Need(session.Phase==InputPhase.Pause||session.Phase==InputPhase.Title,"Open settings through the ordinary menu.");await Click("操作与设置","Settings");
    }
    static async Task Home()
    {
        Need(session.Phase==InputPhase.Settings,"Not in settings.");if(session.view.eyebrow.text!="操作与设置")await Click("返回设置","Settings");
        Need(session.view.eyebrow.text=="操作与设置","Settings overview did not open.");
    }
    static async Task Page(string label,bool prefix=false) { await Home();await Click(label,"Settings",prefix); }
    static async Task Large(bool value)
    {
        await Page("阅读与动作");if(GamePreferences.LargeText!=value)await Click("文字："+(GamePreferences.LargeText?"大号":"标准"),"Settings");
        Need(GamePreferences.LargeText==value,"Text toggle did not apply.");await Home();
    }
    static async Task Display(int width,int height)
    {
        await Page("窗口与显示");await Click("窗口 · "+width+" × "+height,"Settings");await Wait(18);
        Need(Screen.width==width&&Screen.height==height&&Screen.fullScreenMode==FullScreenMode.Windowed,"Window size did not apply: "+Screen.width+"x"+Screen.height);await Home();
    }
    static async Task Tour(string tag)
    {
        Footer("返回");await Capture(tag+"-home");
        foreach(string page in new[]{"画面质感 · ","窗口与显示","视角与操作","声音","阅读与动作"})
        {
            await Page(page,page.StartsWith("画面",StringComparison.Ordinal));Footer("返回设置");await Capture(tag+"-"+session.view.eyebrow.text.Split('/').Last().Trim());
            var controls=session.view.choices.GetComponentsInChildren<Selectable>().Where(c=>c.isActiveAndEnabled&&c.IsInteractable()).ToArray();
            foreach(var c in controls){await Visible((RectTransform)c.transform);Footer("返回设置");}
            actions.Add(new{assertion="all page controls reached by mouse scrolling",page=session.view.eyebrow.text,count=controls.Length,width=Screen.width,height=Screen.height,largeText=GamePreferences.LargeText});await Home();
        }
    }
    static async Task Shadow(bool enabled)
    {
        await Page("画面质感 · ",true);if(GamePreferences.ShadowsEnabled!=enabled)await Click("动态阴影："+(GamePreferences.ShadowsEnabled?"开启":"关闭"),"Settings");
        AssertShadow(enabled);await Home();
    }
    static void AssertShadow(bool enabled)
    {
        var q=session.outputCamera.GetComponent<LowResolutionWorld>();Need(q,"Runtime quality controller missing.");Need(GamePreferences.ShadowsEnabled==enabled,"Shadow preference mismatch.");
        Need(enabled?q.CurrentShadowDistance>0:q.CurrentShadowDistance==0,"Actual URP shadow distance disagrees with the switch.");Need(q.MainLightShadowSupport,"Authored pipeline lacks main-light shadows.");
        if(File.Exists(GamePreferences.StoragePath))Need((bool)Saved()["shadows"]==enabled,"Saved shadow value mismatch.");
    }
    static async Task Quality(bool shadows,string tag)
    {
        await Page("画面质感 · ",true);
        foreach(int mode in new[]{1,0,2})
        {
            await Click((GamePreferences.WorldDetail==mode?"当前 · ":"")+LowResolutionWorld.QualityName(mode)+"  "+LowResolutionWorld.QualityScale(mode),"Settings");
            Need(GamePreferences.WorldDetail==mode,"Quality selection failed.");float expected=mode==1?.5f:mode==0?.75f:1;
            Need(Mathf.Abs(session.outputCamera.GetComponent<LowResolutionWorld>().CurrentRenderScale-expected)<.001f,"Actual URP scale mismatch.");AssertShadow(shadows);await Capture(tag+"-quality-"+mode);
        }
        await Home();
    }
    static async Task DragSlider(string title,float fraction)
    {
        var found=session.view.choices.GetComponentsInChildren<Slider>().Where(s=>s.isActiveAndEnabled&&SliderTitle(s)=="设置 · "+title).ToArray();Need(found.Length==1,"Expected one slider: "+title);
        var slider=found[0];await Visible((RectTransform)slider.transform);Rect handle=Box(slider.handleRect),area=Box((RectTransform)slider.handleRect.parent);
        Vector2 from=handle.center,to=new Vector2(Mathf.Lerp(area.xMin,area.xMax,fraction),area.center.y);float before=slider.value;
        await Input("drag",new{fromX=from.x,fromY=from.y,toX=to.x,toY=to.y,frames=18});await Wait(5);
        Need(Mathf.Abs(slider.normalizedValue-fraction)<.04f,"Pointer drag did not reach slider target: "+title);Need(Mathf.Abs(slider.value-before)>.01f,"Slider value did not change: "+title);
        var text=slider.transform.parent.Find("数值").GetComponent<TMP_Text>();Need(!string.IsNullOrWhiteSpace(text.text),"Slider lacks a readable value.");
        actions.Add(new{assertion="drag updated displayed value",title,before,after=slider.value,displayed=text.text,normalized=slider.normalizedValue});
        float beforeArrow=slider.value;await Key("RightArrow","Settings");
        Need(slider.value>beforeArrow,"Selected slider did not respond to the right-arrow key: "+title);
        actions.Add(new{assertion="selected slider responded to normal keyboard navigation",title,before=beforeArrow,after=slider.value,displayed=text.text});
    }

    static void BeginSupplement(string label)
    {
        RequireIsolation();Need(!string.IsNullOrWhiteSpace(label)&&label.All(c=>char.IsLetterOrDigit(c)||c=='-'||c=='_'),"Use a plain evidence label.");
        session=UnityEngine.Object.FindFirstObjectByType<LabSession>();Need(session&&session.chapter&&session.Phase==InputPhase.Explore,"World capture starts in normal exploration.");
        folder=AcceptanceRun.RunDirectory;actions.Clear();
    }
    static async Task SelectQuality(int mode)
    {
        await Page("画面质感 · ",true);
        await Click((GamePreferences.WorldDetail==mode?"当前 · ":"")+LowResolutionWorld.QualityName(mode)+"  "+LowResolutionWorld.QualityScale(mode),"Settings");
        Need(GamePreferences.WorldDetail==mode,"World capture quality choice did not apply.");await Home();
    }
    static async Task ReturnToWorld()
    {
        await Home();await Click("返回","Pause");await Click("继续","Explore");await Wait(10);
    }
    internal static async Task<object> CaptureWorldMatrix(string label)
    {
        BeginSupplement(label);int originalWidth=Screen.width,originalHeight=Screen.height,originalQuality=GamePreferences.WorldDetail;
        bool originalBorderless=Screen.fullScreenMode==FullScreenMode.FullScreenWindow,hadDisplayPreference=GamePreferences.HasDisplayPreference;
        Need(originalBorderless||(originalWidth==1280&&originalHeight==720)||(originalWidth==1920&&originalHeight==1080),"Original window size has no ordinary settings choice for restoration.");
        if(hadDisplayPreference)Need(GamePreferences.Borderless==originalBorderless&&(originalBorderless||(GamePreferences.WindowWidth==originalWidth&&GamePreferences.WindowHeight==originalHeight)),"Launch display overrides conflict with saved settings; cannot restore both through normal UI.");
        float yaw=session.orbit.yaw,pitch=session.orbit.pitch;string modelBefore=JsonUtility.ToJson(session.Model.State);object before=Snapshot();string failure=null;
        try
        {
            foreach(int width in new[]{1280,1920})foreach(int mode in new[]{1,2})
            {
                await OpenSettings();await Display(width,width==1280?720:1080);await SelectQuality(mode);await ReturnToWorld();
                Need(Mathf.Abs(Mathf.DeltaAngle(yaw,session.orbit.yaw))<.05f&&Mathf.Abs(pitch-session.orbit.pitch)<.05f,"Settings return changed the chosen normal camera angle.");
                Need(JsonUtility.ToJson(session.Model.State)==modelBefore,"World readability comparison changed narrative state.");
                await Capture(label+"-"+width+"-"+(mode==1?"low":"native"));
            }
        }
        catch(Exception e){failure=e.ToString();}
        try
        {
            if(session.Phase!=InputPhase.Settings)await OpenSettings();
            if(originalBorderless){await Page("窗口与显示");await Click("无边框全屏 · 桌面分辨率","Settings");await Wait(18);await Home();}
            else await Display(originalWidth,originalHeight);
            await SelectQuality(originalQuality);await ReturnToWorld();
            Need(GamePreferences.WorldDetail==originalQuality&&Screen.width==originalWidth&&Screen.height==originalHeight&&GamePreferences.Borderless==originalBorderless,"Original quality/display was not restored.");
            Need(JsonUtility.ToJson(session.Model.State)==modelBefore,"Returning from the world matrix changed narrative state.");
        }
        catch(Exception restoration){failure=(failure??"")+"\nRestore original display: "+restoration;}
        string evidence=Path.Combine(folder,label+"-world-matrix.json");Write(evidence,new{label,status=failure==null?"passed_engine_virtual_input_segment":"failed",failure,before,after=Snapshot(),actions,
            displayPreferenceCreatedThroughUI=!hadDisplayPreference&&GamePreferences.HasDisplayPreference,scope="720/1080 by low/native actual Player screenshots at the unchanged normal exploration angle; all settings changes and restoration use ordinary input."});
        if(failure!=null)throw new InvalidOperationException("World matrix failed; evidence="+evidence+"\n"+failure);
        return new{evidence,status="passed_engine_virtual_input_segment",restored=true,width=originalWidth,height=originalHeight,quality=originalQuality};
    }
    internal static async Task<object> SetCaptureQuality1080Native()
    {
        BeginSupplement("contact-1080-native");object before=Snapshot();await OpenSettings();await Display(1920,1080);await SelectQuality(2);await ReturnToWorld();
        Need(Screen.width==1920&&Screen.height==1080&&GamePreferences.WorldDetail==2,"Contact capture display did not apply.");
        await Capture("contact-1080-native-normal-view");string evidence=Path.Combine(folder,"contact-1080-native-settings.json");
        Write(evidence,new{status="passed_engine_virtual_input_segment",before,after=Snapshot(),actions,scope="Ordinary settings UI switched this isolated profile to 1080p/native before the normal signature flow."});
        return new{evidence,status="passed_engine_virtual_input_segment",width=Screen.width,height=Screen.height,quality=GamePreferences.WorldDetail};
    }
    static void AssertUnsavedSetting(string savedHash,string backupHash,string checkpointHash,string detail)
    {
        Need(Hash(GamePreferences.StoragePath)==savedHash&&Hash(GamePreferences.StoragePath+".backup")==backupHash,"Failed preference save replaced original bytes: "+detail);
        Need(Hash(Primary)==checkpointHash,"Settings failure altered the narrative checkpoint: "+detail);
        Need(session.view.toastRoot.activeInHierarchy&&session.view.toast.text.Contains("设置暂未保存"),"Unsaved setting warning was not visible: "+detail);
        actions.Add(new{assertion="write failure preserved saved bytes and displayed unsaved notice",detail,savedSha256=savedHash,backupSha256=backupHash,notice=session.view.toast.text});
    }
    static async Task ClickSliderTrack(string title,float fraction)
    {
        var slider=session.view.choices.GetComponentsInChildren<Slider>().Single(s=>s.isActiveAndEnabled&&SliderTitle(s)=="设置 · "+title);
        await Visible((RectTransform)slider.transform);Rect area=Box((RectTransform)slider.handleRect.parent);
        await Input("click-point",new{x=Mathf.Lerp(area.xMin,area.xMax,fraction),y=area.center.y},"Settings");await Wait(6);
    }
    static async Task SettingsFault()
    {
        await Fresh();await OpenSettings();await Display(1280,720);await Large(false);await SelectQuality(GamePreferences.WorldDetail);
        string savedHash=Hash(GamePreferences.StoragePath),backupHash=Hash(GamePreferences.StoragePath+".backup"),checkpointHash=Hash(Primary);
        string blocked=GamePreferences.StoragePath+".pending";
        Need(GamePreferences.Profile.StartsWith("acceptance-",StringComparison.Ordinal)&&Below(blocked,@"D:\UNITY")&&!File.Exists(blocked)&&!Directory.Exists(blocked),"Unsafe or occupied preference failure fixture path.");
        Directory.CreateDirectory(blocked);bool created=true;
        try
        {
            await Page("阅读与动作");await Click("文字：标准","Settings");
            Need(GamePreferences.LargeText&&session.view.heading.fontSize>=44,"Large-text runtime layout did not follow the unsaved value.");Button("文字：大号");AssertUnsavedSetting(savedHash,backupHash,checkpointHash,"large text");await Capture("fault-large-text-visible");
            await Page("画面质感 · ",true);int detail=GamePreferences.WorldDetail==2?0:2;
            await Click(LowResolutionWorld.QualityName(detail)+"  "+LowResolutionWorld.QualityScale(detail),"Settings");
            Need(session.outputCamera.GetComponent<LowResolutionWorld>().Mode==detail,"Unsaved quality was not applied to runtime.");Button("当前 · "+LowResolutionWorld.QualityName(detail)+"  "+LowResolutionWorld.QualityScale(detail));AssertUnsavedSetting(savedHash,backupHash,checkpointHash,"quality");
            bool shadows=!GamePreferences.ShadowsEnabled;await Click("动态阴影："+(GamePreferences.ShadowsEnabled?"开启":"关闭"),"Settings");
            Need(GamePreferences.ShadowsEnabled==shadows&&(shadows?session.outputCamera.GetComponent<LowResolutionWorld>().CurrentShadowDistance>0:session.outputCamera.GetComponent<LowResolutionWorld>().CurrentShadowDistance==0),"Unsaved shadow value/runtime mismatch.");
            Button("动态阴影："+(shadows?"开启":"关闭"));AssertUnsavedSetting(savedHash,backupHash,checkpointHash,"shadows");await Capture("fault-quality-shadow-visible");
            await Page("视角与操作");await ClickSliderTrack("鼠标灵敏度",.70f);
            Need(GamePreferences.LookSensitivity>1.5f,"Unsaved sensitivity did not change.");AssertUnsavedSetting(savedHash,backupHash,checkpointHash,"look slider");
            bool inverted=!GamePreferences.InvertLookY;await Click("Y 轴反转："+(GamePreferences.InvertLookY?"开启":"关闭"),"Settings");Need(GamePreferences.InvertLookY==inverted,"Unsaved invert value mismatch.");Button("Y 轴反转："+(inverted?"开启":"关闭"));AssertUnsavedSetting(savedHash,backupHash,checkpointHash,"invert Y");
            await Page("声音");await ClickSliderTrack("总音量",.34f);
            Need(Mathf.Abs(GamePreferences.MasterVolume-session.sound.MasterVolume)<.001f&&GamePreferences.MasterVolume<.5f,"Unsaved audio value/runtime mismatch.");AssertUnsavedSetting(savedHash,backupHash,checkpointHash,"audio slider");await Capture("fault-audio-visible");
            await Page("窗口与显示");await Click("窗口 · 1920 × 1080","Settings");await Wait(18);
            Need(Screen.width==1920&&Screen.height==1080&&GamePreferences.WindowWidth==1920&&GamePreferences.WindowHeight==1080,"Unsaved display value/runtime mismatch.");
            Need(session.view.body.text.Contains("1920 × 1080"),"Display page did not refresh after unsaved resize.");AssertUnsavedSetting(savedHash,backupHash,checkpointHash,"display and delayed refresh");await Capture("fault-display-warning-survives-resize");
        }
        finally
        {
            // This is our empty directory in the explicit test profile, never a user file or recursive delete.
            if(created&&Directory.Exists(blocked)){Need(Directory.GetFileSystemEntries(blocked).Length==0,"Unexpected content in fault fixture; preserving it.");Directory.Delete(blocked);}
        }
        await Home();await SelectQuality(GamePreferences.WorldDetail);
        Need(Hash(GamePreferences.StoragePath)!=savedHash,"Normal settings save did not recover after removing the isolated blocker.");
        JObject saved=Saved();Need((bool)saved["largeText"]==GamePreferences.LargeText&&(bool)saved["shadows"]==GamePreferences.ShadowsEnabled&&(int)saved["windowWidth"]==Screen.width&&Math.Abs((double)saved["masterVolume"]-GamePreferences.MasterVolume)<.001,"Recovered normal save did not persist current runtime settings.");
        Need(Hash(Primary)==checkpointHash,"Preference fault acceptance changed the narrative checkpoint.");await Capture("fault-cleared-normal-save-recovered");
        actions.Add(new{assertion="controlled isolated save failure and normal retry passed",blockedPath=blocked,blockerRemoved=!Directory.Exists(blocked),originalPreferencesSha256=savedHash,currentPreferencesSha256=Hash(GamePreferences.StoragePath)});
    }
    static async Task PrepareSettings()
    {
        await Fresh();await Key("Escape","Pause");await Click("保存检查点","Pause");Need(File.Exists(Primary),"Normal save failed.");await OpenSettings();
        foreach(int width in new[]{1280,1920})
        {
            await Display(width,width==1280?720:1080);
            foreach(bool large in new[]{false,true}){await Large(large);await Tour(width+"-"+(large?"large":"standard"));}
        }
        await Page("窗口与显示");await Click("无边框全屏 · 桌面分辨率","Settings");await Wait(18);
        Need(Screen.fullScreenMode==FullScreenMode.FullScreenWindow&&GamePreferences.Borderless,"Borderless display did not apply through its UI choice.");
        await Capture("borderless-display");await Home();await Display(1280,720);
        await Shadow(false);await Quality(false,"shadow-off");await Shadow(true);await Capture("shadows-enabled");await Shadow(false);
        await Page("视角与操作");await DragSlider("鼠标灵敏度",.65f);
        if(!GamePreferences.InvertLookY)await Click("Y 轴反转：关闭","Settings");
        await Click("恢复默认视角操作","Settings");Need(GamePreferences.LookSensitivity==1&&!GamePreferences.InvertLookY,"Restore defaults did not reset both look fields.");
        await DragSlider("鼠标灵敏度",.60f);await Click("Y 轴反转：关闭","Settings");await Capture("look-sensitivity-and-inversion");await Home();
        await Page("声音");await DragSlider("总音量",.38f);await DragSlider("环境音",.27f);
        Need(Mathf.Abs(GamePreferences.MasterVolume-session.sound.MasterVolume)<.001f&&Mathf.Abs(GamePreferences.AmbienceVolume-session.sound.AmbienceVolume)<.001f,"Runtime audio differs from saved preferences.");
        await Capture("audio-readable-values");await Home();await Large(true);await Display(1280,720);await Click("返回","Pause");
        SettingsManifest("settings-shadow-off.json");await Capture("settings-off-before-exit");
        actions.Add(new{requiredNextStep="Let this EXE exit. Launch the same build with SettingsFinish and the same isolated profiles. Do not edit preference files."});
    }
    static void SettingsManifest(string name)
    {
        Need(File.Exists(GamePreferences.StoragePath),"UI did not write preferences.");
        Write(ResumeFile(name),new{processId=Pid,processStartedUtc=ProcessStart,completedUtc=DateTime.UtcNow.ToString("O"),buildAssemblySha256=BuildHash,saveProfile=CheckpointStore.ActiveProfile,settingsProfile=GamePreferences.Profile,
            settingsSha256=Hash(GamePreferences.StoragePath),checkpointSha256=Hash(Primary),diskPreferences=Saved(),runtime=Snapshot()});
    }
    static void VerifyRestart(JObject manifest)
    {
        Need(session.Phase==InputPhase.Title,"Restart must start at the fresh title menu.");Need((int)manifest["processId"]!=Pid,"Expected a new Windows process ID.");
        Need((string)manifest["processStartedUtc"]!=ProcessStart,"Process start time did not change.");Need((string)manifest["buildAssemblySha256"]==BuildHash,"Assembly changed between processes.");
        Need((string)manifest["saveProfile"]==CheckpointStore.ActiveProfile&&(string)manifest["settingsProfile"]==GamePreferences.Profile,"Restart changed isolated profiles.");
        Need((string)manifest["settingsSha256"]==Hash(GamePreferences.StoragePath),"Saved preference bytes changed between processes.");Need(JToken.DeepEquals(manifest["diskPreferences"],Saved()),"Saved JSON differs after restart.");
        JObject expected=(JObject)manifest["diskPreferences"],runtime=(JObject)JObject.FromObject(Snapshot())["preferences"];
        foreach(JProperty p in runtime.Properties())
        {
            JToken value=expected[p.Name];Need(value!=null,"Saved preference missing: "+p.Name);bool number=value.Type==JTokenType.Float||value.Type==JTokenType.Integer;
            Need(number?Math.Abs((double)value-(double)p.Value)<.001:JToken.DeepEquals(value,p.Value),"Runtime failed to reload "+p.Name);
        }
        Need(Screen.width==GamePreferences.WindowWidth&&Screen.height==GamePreferences.WindowHeight&&!GamePreferences.Borderless,"Saved window size did not apply at restart.");
        actions.Add(new{assertion="same build reloaded unchanged preferences in a new Windows process",previousPid=(int)manifest["processId"],currentPid=Pid,sha256=Hash(GamePreferences.StoragePath)});
    }
    static async Task FinishSettings(bool verifyOn)
    {
        JObject manifest=Read(ResumeFile(verifyOn?"settings-shadow-on.json":"settings-shadow-off.json"));VerifyRestart(manifest);AssertShadow(verifyOn);await Capture(verifyOn?"restart-shadow-on-title":"restart-shadow-off-title");
        string settingsHash=Hash(GamePreferences.StoragePath);await Click("继续上次的记录","Explore");Need(Hash(GamePreferences.StoragePath)==settingsHash,"Continue changed preferences.");
        await Key("Escape","Pause");await Click("读取检查点","Explore");Need(Hash(GamePreferences.StoragePath)==settingsHash,"Explicit checkpoint load changed preferences.");AssertShadow(verifyOn);
        await Capture(verifyOn?"loaded-shadow-on":"loaded-shadow-off");
        if(verifyOn){Write(Path.Combine(folder,"settings-restart-complete.json"),new{status="passed",bothDirectionsVerified=true,manifest,actual=Snapshot()});return;}
        float yaw=session.orbit.yaw,pitch=session.orbit.pitch,gain=session.orbit.sensitivity*GamePreferences.LookSensitivity;
        await Input("mouse-delta",new{dx=80,dy=40},"Explore");
        Need(Mathf.Abs(Mathf.DeltaAngle(yaw,session.orbit.yaw)-80*gain)<.2f,"Saved sensitivity did not affect the gameplay camera.");
        Need(Mathf.Abs(session.orbit.pitch-Mathf.Clamp(pitch+40*gain,-18,48))<.2f,"Saved Y inversion did not affect the gameplay camera.");
        await Key("R","Explore");Need(Mathf.Abs(session.orbit.pitch-session.orbit.defaultPitch)<.1f,"R did not restore default viewing pitch.");await Capture("saved-controls-in-exploration");
        await OpenSettings();await Shadow(true);await Quality(true,"shadow-on");await Click("返回","Pause");SettingsManifest("settings-shadow-on.json");
        actions.Add(new{requiredNextStep="Let this second EXE exit. Launch SettingsVerifyOn with the same executable/profiles to verify shadow-on in a third process."});
    }
    static object Workspace()
    {
        var board=session.chapter.workbench;
        return new{claim=board.claimText.text,responsibility=board.responsibilityText.text,reportRevision=session.Model.State.ReportRevision,submittedRevision=session.Model.State.SubmittedReportRevision,
            placements=board.GetComponentsInChildren<EvidenceDragCard>().Where(c=>c.gameObject.activeInHierarchy&&!c.onShelf&&!c.isSlot&&!string.IsNullOrEmpty(c.evidenceId)).Select(c=>new{id=c.evidenceId,slot=c.slot.ToString()}).OrderBy(c=>c.id).ThenBy(c=>c.slot).ToArray()};
    }
    static async Task PrepareRecovery()
    {
        await Fresh();await OpenSettings();await Large(true);await Display(1280,720);await Click("返回","Pause");await Click("继续","Explore");
        await Key("Tab","Journal");await Click("整理报告与证据","Report");var board=session.chapter.workbench;
        await ClickButton(board.claimButton,"Report");await Click(ChapterCatalog.ClaimTitle(ClaimScope.Reservation),"Report");
        var card=board.GetComponentsInChildren<EvidenceDragCard>().Single(c=>c.gameObject.activeInHierarchy&&c.onShelf&&!c.isSlot&&c.evidenceId=="derivation_gap");
        var slot=board.GetComponentsInChildren<EvidenceDragCard>().Single(c=>c.gameObject.activeInHierarchy&&c.isSlot&&c.slot==ReportSlot.Limitations&&c.name==ReportWorkbench.SlotTitle(ReportSlot.Limitations));
        Vector2 from=await Visible((RectTransform)card.transform);Rect box=Box((RectTransform)slot.transform);Vector2 to=new Vector2(box.center.x,box.yMin+box.height*.925f);
        await Input("drag",new{fromX=from.x,fromY=from.y,toX=to.x,toY=to.y,frames=18},"Report");
        Need(board.GetComponentsInChildren<EvidenceDragCard>().Any(c=>c.gameObject.activeInHierarchy&&!c.onShelf&&!c.isSlot&&c.evidenceId=="derivation_gap"&&c.slot==ReportSlot.Limitations),"Partial workspace card was not placed through normal input.");
        object workspace=Workspace();await Capture("recovery-partial-workspace");await Click("关闭工作台","Journal");await Key("Escape","Explore");await Key("Escape","Pause");
        await Click("保存检查点","Pause");await Click("保存检查点","Pause");
        var inspected=CheckpointStore.ReadWithRecoveryInfo();Need(inspected.Primary.IsValid&&inspected.Backup.IsValid,"Two normal saves failed to create valid main and backup.");
        Need(inspected.Backup.Data.Workspace!=null&&inspected.Backup.Data.Workspace.Placements.Count>0,"Backup lost the unfinished workspace.");
        string original=Path.Combine(folder,"preserved-original-primary.json"),backup=Path.Combine(folder,"preserved-original-backup.json"),fixture=Path.Combine(folder,"isolated-corrupt-primary-fixture.bin");
        File.Copy(Primary,original,false);File.Copy(Primary+".backup",backup,false);
        File.WriteAllText(fixture,"{\"FileVersion\":2,\"State\":\"isolated acceptance fixture intentionally truncated",new UTF8Encoding(false));
        Write(ResumeFile("recovery-manifest.json"),new{processId=Pid,processStartedUtc=ProcessStart,preparedUtc=DateTime.UtcNow.ToString("O"),buildAssemblySha256=BuildHash,saveProfile=CheckpointStore.ActiveProfile,settingsProfile=GamePreferences.Profile,
            primaryPath=Primary,backupPath=Primary+".backup",originalPrimaryPath=original,originalPrimarySha256=Hash(original),originalBackupPath=backup,backupSha256=Hash(backup),corruptFixturePath=fixture,corruptFixtureSha256=Hash(fixture),
            settingsSha256=Hash(GamePreferences.StoragePath),workspace,backupCheckpoint=Read(Primary+".backup"),
            nextStep="After this EXE fully exits, verify original hashes and the acceptance- profile path; copy only corruptFixturePath over primaryPath. Launch RecoveryFinish with this same build and profiles. Never alter ordinary user files."});
        await Capture("recovery-originals-before-exit");Need(Hash(Primary)==Hash(original),"Prepare unexpectedly altered the preserved original.");
    }
    static async Task FinishRecovery()
    {
        JObject manifest=Read(ResumeFile("recovery-manifest.json"));Need(session.Phase==InputPhase.Title,"Recovery must start at a fresh title menu.");
        Need((int)manifest["processId"]!=Pid&&(string)manifest["processStartedUtc"]!=ProcessStart,"Recovery did not cross an actual process restart.");
        Need((string)manifest["buildAssemblySha256"]==BuildHash,"Recovery uses a different Windows build.");Need((string)manifest["primaryPath"]==Primary,"Fixture does not name this isolated profile.");
        Need((string)manifest["settingsProfile"]==GamePreferences.Profile&&(string)manifest["saveProfile"]==CheckpointStore.ActiveProfile,"Recovery profiles differ.");
        string corrupt=(string)manifest["corruptFixtureSha256"],backup=(string)manifest["backupSha256"],prefs=Hash(GamePreferences.StoragePath);
        Need(Hash(Primary)==corrupt,"External post-exit step did not install the exact isolated corruption fixture.");
        Need(Hash((string)manifest["originalPrimaryPath"])==(string)manifest["originalPrimarySha256"],"Preserved original primary bytes changed.");
        Need(Hash(Primary+".backup")==backup&&Hash((string)manifest["originalBackupPath"])==backup,"Backup changed before recovery.");
        Need((string)manifest["settingsSha256"]==prefs,"Preferences changed between recovery processes.");Need(GamePreferences.LargeText,"Recovery must be checked with saved large text.");
        JToken unloaded=JToken.Parse(JsonUtility.ToJson(session.Model.State));await Click("继续上次的记录","Pause");RecoveryOffer();Footer("保留现状，返回");await Capture("recovery-large-text-explicit-offer");
        await Key("Escape","Title");Need(JToken.DeepEquals(unloaded,JToken.Parse(JsonUtility.ToJson(session.Model.State))),"Cancel changed unloaded narrative state.");UntouchedRecovery(corrupt,backup,prefs);
        await Click("继续上次的记录","Pause");RecoveryOffer();await Click("保留现状，返回","Title");UntouchedRecovery(corrupt,backup,prefs);await Capture("recovery-cancel-title");
        await Click("继续上次的记录","Pause");RecoveryOffer();await Click("从备份恢复","Explore");
        Need(Hash(Primary)==backup&&Hash(Primary+".backup")==backup,"Exact backup bytes were not restored/preserved.");Need(Hash(GamePreferences.StoragePath)==prefs,"Recovery changed preferences.");
        string retainedDirectory=Path.Combine(CheckpointStore.DirectoryPath,"Recovery");Need(Directory.Exists(retainedDirectory),"Corrupt primary was not retained.");
        string[] retained=Directory.GetFiles(retainedDirectory).Where(p=>Hash(p)==corrupt).ToArray();Need(retained.Length==1,"Expected exactly one byte-identical retained corrupt main.");
        Need(JToken.DeepEquals(manifest["backupCheckpoint"]["State"],JToken.Parse(JsonUtility.ToJson(session.Model.State))),"Restored narrative state differs from the validated backup.");await Capture("recovery-restored-office");
        await Key("Tab","Journal");await Click("整理报告与证据","Report");JToken restored=JToken.FromObject(Workspace());Need(JToken.DeepEquals(manifest["workspace"],restored),"Restored unfinished report UI differs.");await Capture("recovery-restored-partial-workspace");
        await Click("关闭工作台","Journal");await Key("Escape","Explore");await Key("Escape","Pause");await Click("读取检查点","Explore");
        Need(Directory.GetFiles(retainedDirectory).Count(p=>Hash(p)==corrupt)==1,"Normal reload repeated recovery or lost its preserved original.");Need(Hash(GamePreferences.StoragePath)==prefs,"Recovered-main reload changed preferences.");
        actions.Add(new{assertion="explicit recovery and normal subsequent reload passed",retainedCorruptPrimary=retained[0],corruptSha256=corrupt,backupSha256=backup,restoredWorkspace=restored});
    }
    static void RecoveryOffer()
    {
        Need(session.Phase==InputPhase.Pause&&session.view.eyebrow.text=="检查点恢复"&&session.view.heading.text=="找到一份可用备份","Continue did not offer explicit backup recovery.");
        Need(session.view.body.text.Contains("记录时间：")&&session.view.body.text.Contains("位置：")&&session.view.body.text.Contains("报告工作区："),"Recovery offer omitted time, location or workspace information.");
        Button("从备份恢复");Button("保留现状，返回");
    }
    static void UntouchedRecovery(string primary,string backup,string prefs)
    {
        Need(Hash(Primary)==primary&&Hash(Primary+".backup")==backup,"Cancel/return modified recovery files.");Need(Hash(GamePreferences.StoragePath)==prefs,"Cancel/return changed preferences.");
    }
}
