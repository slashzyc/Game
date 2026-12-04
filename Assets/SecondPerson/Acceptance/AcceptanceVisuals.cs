// Explicit isolated Windows acceptance only. All product mutations enter through normal input/UI.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using SecondPerson.UnityRuntime;

internal static class AcceptanceVisuals
{
    static LabSession session;
    static AcceptanceVisualFrameSampler sampler;
    static string folder;
    static readonly List<object> actions=new List<object>();
    static readonly List<object> comparisons=new List<object>();
    static void Need(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
    static void Write(string name,object value){File.WriteAllText(Path.Combine(folder,name),JsonConvert.SerializeObject(value,Formatting.Indented),new UTF8Encoding(false));}
    static float[] Point(Vector3 p){return new[]{p.x,p.y,p.z};}
    public static async Task<object> Run(string mode)
    {
        AcceptanceRun.RequireEnabled();Need(!Application.isEditor&&Application.isPlaying,"Actual Windows Player required.");
        Need(mode=="Quality"||mode=="Motion","Expected Quality or Motion.");
        Need(GamePreferences.IsIsolatedProfile&&GamePreferences.Profile.StartsWith("acceptance-",StringComparison.Ordinal)&&CheckpointStore.ActiveProfile.StartsWith("acceptance-",StringComparison.Ordinal),"Isolated acceptance profiles required.");
        session=UnityEngine.Object.FindFirstObjectByType<LabSession>();Need(session&&session.chapter,"Full chapter required.");
        folder=AcceptanceRun.RunDirectory;Need(Path.GetFullPath(folder).StartsWith(@"D:\UNITY\",StringComparison.OrdinalIgnoreCase),"Evidence must remain under D:/UNITY.");
        Directory.CreateDirectory(folder);actions.Clear();comparisons.Clear();string failure=null;var started=DateTime.UtcNow;
        var host=new GameObject("Explicit visual acceptance frame sampler");sampler=host.AddComponent<AcceptanceVisualFrameSampler>();sampler.Session=session;sampler.Folder=folder;
        try{await Fresh();if(mode=="Quality"){await Quality();actions.Add(new{layout=await AcceptanceScifiLayout.Run()});}else await Motion();}
        catch(Exception e){failure=e.ToString();try{await Capture("FAILED-visual-state");}catch(Exception capture){actions.Add(new{captureFailure=capture.Message});}}
        finally
        {
            sampler.CaptureMotion=false;sampler.Measure=false;
            Write("visual-frame-samples.json",sampler.Frames);Write("motion-frame-sequence.json",sampler.Images);
            Write("motion-pose-samples.json",sampler.Poses);
            UnityEngine.Object.Destroy(host);
        }
        string result=Path.Combine(folder,"visual-result.json");
        Write("visual-result.json",new{mode,status=failure==null?"passed_engine_virtual_input_capture_segment":"failed",failure,startedUtc=started.ToString("O"),completedUtc=DateTime.UtcNow.ToString("O"),actions,comparisons,
            scope="Actual Windows Player, isolated engine virtual Keyboard/Mouse through normal Input System and UI. No Model, Phase, transform or preference writes. Capturing a scene is not a visual quality pass; inspect the images separately.",
            motionEvidence="Full composited frames sampled at most 10 Hz at actual end-of-frame, with timestamps and unaltered game camera. Capture/encoding/disk overhead is included in motion playback, so these images are not performance evidence or a fixed-rate video.",
            performanceEvidence="Stopwatch intervals between actual Update calls. Quality samples exclude UI, warmup and screenshot periods; retain host instrumentation overhead. CPU/GPU timings may be unavailable (zero). No claims about long-session performance from 3.5-second office samples."});
        if(failure!=null)throw new InvalidOperationException("Visual acceptance failed: "+result+"\n"+failure);
        return new{mode,result,status="passed_engine_virtual_input_capture_segment",comparisons=comparisons.Count,motionFrames=sampler.Images.Count};
    }
    static object State()
    {
        var q=session.outputCamera.GetComponent<LowResolutionWorld>();
        return new{frame=Time.frameCount,phase=session.Phase.ToString(),focused=Application.isFocused,width=Screen.width,height=Screen.height,mode=GamePreferences.WorldDetail,renderScale=q?q.CurrentRenderScale:0,
            position=Point(session.player.transform.position),visualYaw=session.player.visual?session.player.visual.eulerAngles.y:0,cameraPosition=Point(session.outputCamera.transform.position),cameraYaw=session.orbit.yaw,cameraPitch=session.orbit.pitch,
            cameraDistance=session.orbit.ResolvedDistance,actorHidden=session.orbit.LocalActorHidden,room=session.chapter.RoomAt(session.player.transform.position)?.id};
    }
    static async Task<JObject> Input(string operation,object arguments,string phase=null)
    {
        JObject result=JObject.FromObject(await AcceptanceInputDriver.Run(operation,JsonConvert.SerializeObject(arguments)));
        actions.Add(new{operation,arguments,outcome=(string)result["outcome"],before=result.SelectToken("before.sample"),after=result.SelectToken("after.sample"),performedActions=result["performedActions"]});
        Need((string)result["outcome"]=="completed"||(string)result["outcome"]=="arrived","Input failed: "+operation+" "+result["outcome"]);
        if(phase!=null)Need(session.Phase.ToString()==phase,"Expected "+phase+", found "+session.Phase);
        return result;
    }
    static async Task Seconds(double seconds,bool requireExplore=false)
    {
        var timer=Stopwatch.StartNew();int start=Time.frameCount;
        while(timer.Elapsed.TotalSeconds<seconds)
        {
            if(requireExplore)Need(session.Phase==InputPhase.Explore&&Application.isFocused,"Exploration lost focus or changed phase during measured input.");
            await Task.Delay(4);
        }
        Need(Time.frameCount>start,"Player did not advance during timed wait.");
    }
    static Task Press(string key,string phase=null){return Input("key",new{key,frames=3,settleFrames=8},phase);}
    static string Label(Button button){var text=button.GetComponentInChildren<TMP_Text>(true);return text?text.text:button.name;}
    static Rect Box(RectTransform rect)
    {
        var corners=new Vector3[4];rect.GetWorldCorners(corners);var canvas=rect.GetComponentInParent<Canvas>();Camera camera=canvas&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
        Vector2 a=RectTransformUtility.WorldToScreenPoint(camera,corners[0]),b=RectTransformUtility.WorldToScreenPoint(camera,corners[2]);return Rect.MinMaxRect(a.x,a.y,b.x,b.y);
    }
    static async Task Click(string label,string phase=null,bool prefix=false)
    {
        float amount=120;int lastDirection=0;
        for(int attempt=0;attempt<40;attempt++)
        {
            var matches=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(b=>b.gameObject.activeInHierarchy&&b.interactable&&(prefix?Label(b).StartsWith(label,StringComparison.Ordinal):Label(b)==label)).ToArray();
            Need(matches.Length==1,"Expected one enabled button: "+label+", found "+matches.Length);
            Rect target=Box((RectTransform)matches[0].transform);var scroll=matches[0].GetComponentInParent<ScrollRect>();Rect viewport=scroll&&scroll.viewport?Box(scroll.viewport):new Rect(0,0,Screen.width,Screen.height);
            if(viewport.Contains(target.center)&&new Rect(0,0,Screen.width,Screen.height).Contains(target.center))
            {await Input("click-point",new{x=target.center.x,y=target.center.y},phase);await Seconds(.10);return;}
            Need(scroll&&scroll.viewport,"Offscreen target lacks scrolling: "+label);
            int direction=target.center.y<viewport.yMin?-1:1;if(lastDirection!=0&&direction!=lastDirection)amount=Mathf.Max(4,amount/2);lastDirection=direction;
            await Input("scroll",new{x=viewport.center.x,y=viewport.center.y,dx=0,dy=direction*amount});
        }
        throw new InvalidOperationException("Could not reveal settings button: "+label);
    }
    static async Task Fresh()
    {
        Need(session.Phase==InputPhase.Title,"Visual acceptance starts from a fresh standalone title menu.");
        await Click("开始新的记录","Opening");await Click("继续","Opening");await Click("继续","Opening");await Click("开始调查","Explore");await Seconds(.8,true);
    }
    static async Task Aim(float yaw,float pitch=20)
    {
        float gain=session.orbit.sensitivity*GamePreferences.LookSensitivity;Need(gain>0,"Invalid mouse sensitivity.");
        await Input("mouse-delta",new{dx=Mathf.DeltaAngle(session.orbit.yaw,yaw)/gain,dy=(pitch-session.orbit.pitch)/(gain*(GamePreferences.InvertLookY?1:-1))},"Explore");await Seconds(.5,true);
    }
    static async Task OpenSettings(){await Press("Escape","Pause");await Click("操作与设置","Settings");}
    static async Task Home(){if(session.view.eyebrow.text!="操作与设置")await Click("返回设置","Settings");}
    static async Task Display(int width,int height)
    {
        await Home();await Click("窗口与显示","Settings");await Click("窗口 · "+width+" × "+height,"Settings");await Seconds(.65);
        Need(Screen.width==width&&Screen.height==height&&Screen.fullScreenMode==FullScreenMode.Windowed,"Requested window size did not apply.");await Home();
    }
    static async Task Preset(int mode)
    {
        await Home();await Click("画面质感 · ","Settings",true);
        await Click((GamePreferences.WorldDetail==mode?"当前 · ":"")+LowResolutionWorld.QualityName(mode)+"  "+LowResolutionWorld.QualityScale(mode),"Settings");
        Need(GamePreferences.WorldDetail==mode,"Preset did not apply through UI.");await Home();
    }
    static async Task Resume(){await Home();await Click("返回","Pause");await Click("继续","Explore");await Seconds(.75,true);}
    static async Task Capture(string name)
    {
        string path=Path.Combine(folder,name+".png");AcceptanceRun.CapturePendingUntilFrame=Time.frameCount+18;ScreenCapture.CaptureScreenshot(path);
        var timer=Stopwatch.StartNew();while((!File.Exists(path)||new FileInfo(path).Length==0)&&timer.Elapsed.TotalSeconds<12)await Task.Delay(25);
        Need(File.Exists(path)&&new FileInfo(path).Length>0,"Screenshot did not finish: "+path);await Seconds(.5);
        actions.Add(new{screenshot=path,state=State(),source="actual Windows Player full composited screenshot"});
    }
    static object Metrics(List<AcceptanceVisualFrameSampler.Frame> frames)
    {
        var values=frames.Select(f=>f.milliseconds).Where(v=>v>0).OrderBy(v=>v).ToArray();Need(values.Length>3,"Insufficient measured Player frames.");
        return new{count=values.Length,elapsedMs=values.Sum(),meanMs=values.Average(),medianMs=values[(values.Length-1)/2],p95Ms=values[(int)((values.Length-1)*.95)],p99Ms=values[(int)((values.Length-1)*.99)],maximumMs=values.Last(),over33ms=values.Count(v=>v>33.333),over50ms=values.Count(v=>v>50),cpuSamplesAvailable=frames.Count(f=>f.cpuMs>0),gpuSamplesAvailable=frames.Count(f=>f.gpuMs>0)};
    }
    static async Task Quality()
    {
        var target=session.objects.Single(o=>o&&o.stableId=="handwritten_derivation");Vector3 direction=target.Focus-session.player.transform.position;
        await Aim(Mathf.Atan2(direction.x,direction.z)*Mathf.Rad2Deg,20);Vector3 origin=session.player.transform.position;float yaw=session.orbit.yaw,pitch=session.orbit.pitch;Vector3? camera720=null,camera1080=null;
        foreach(int width in new[]{1280,1920})foreach(int mode in new[]{1,0,2})
        {
            await OpenSettings();await Display(width,width==1280?720:1080);await Preset(mode);await Resume();
            Need(Vector3.Distance(origin,session.player.transform.position)<.03f,"Office comparison moved the player.");
            Need(Mathf.Abs(Mathf.DeltaAngle(yaw,session.orbit.yaw))<.1f&&Mathf.Abs(pitch-session.orbit.pitch)<.1f,"Returning from settings changed the view.");
            if(width==1280){if(!camera720.HasValue)camera720=session.outputCamera.transform.position;Need(Vector3.Distance(camera720.Value,session.outputCamera.transform.position)<.03f,"720p comparison camera moved.");}
            else{if(!camera1080.HasValue)camera1080=session.outputCamera.transform.position;Need(Vector3.Distance(camera1080.Value,session.outputCamera.transform.position)<.03f,"1080p comparison camera moved.");}
            string tag=width+"x"+Screen.height+"-"+(mode==1?"50":mode==0?"75":"100");
            await Seconds(1,true);while(Time.frameCount<=AcceptanceRun.CapturePendingUntilFrame)await Task.Delay(4);
            sampler.Marker=tag;sampler.ResetClock();int start=sampler.Frames.Count;sampler.Measure=true;await Seconds(3.6,true);sampler.Measure=false;
            var measured=sampler.Frames.Skip(start).Where(f=>f.eligible).ToList();Need(measured.Sum(f=>f.milliseconds)>=3000,"Less than three seconds of clean Explore timing.");
            comparisons.Add(new{tag,state=State(),metrics=Metrics(measured),firstFrame=measured.First().frame,lastFrame=measured.Last().frame,exclusions="Menus, one-second warmup, screenshot/capture pending frames, loss of focus and non-Explore frames excluded. Acceptance host instrumentation remains."});
            await Capture("office-"+tag);
        }
    }
    static async Task Way(float x,float z){await Input("navigate-point",new{x,z,seconds=60,tolerance=.18f},"Explore");await Seconds(.4,true);}
    static async Task Segment(string name,double held,double settle,params Key[] keys)
    {
        AcceptanceRun.RequireEnabled();Need(AcceptanceInputDriver.TestKeyboard!=null,"Acceptance keyboard missing.");
        sampler.Marker=name;object before=State();int start=sampler.Frames.Count;double began=Time.realtimeSinceStartupAsDouble;
        try{InputSystem.QueueStateEvent(AcceptanceInputDriver.TestKeyboard,new KeyboardState(keys));await Seconds(held,true);}
        finally{InputSystem.QueueStateEvent(AcceptanceInputDriver.TestKeyboard,new KeyboardState());}
        await Seconds(settle,true);var samples=sampler.Frames.Skip(start).ToArray();
        actions.Add(new{segment=name,keys=keys.Select(k=>k.ToString()).ToArray(),requestedHoldSeconds=held,requestedSettleSeconds=settle,actualSeconds=Time.realtimeSinceStartupAsDouble-began,before,after=State(),maximumSpeed=samples.Length>0?samples.Max(s=>s.speed):0,
            turningFrames=samples.Count(s=>s.turning),sideCollisionFrames=samples.Count(s=>s.sideCollision),leftSupportMaximum=samples.Length>0?samples.Max(s=>s.leftSupport):0,rightSupportMaximum=samples.Length>0?samples.Max(s=>s.rightSupport):0,source="QueueStateEvent on isolated acceptance keyboard; ordinary dynamic player update"});
        Need(session.player.ActualPlanarSpeed<.12f,"Released movement did not settle: "+name);
    }
    static void ValidateSprintPose()
    {
        // These read-only guards catch displaced/undrawable animation, not artistic gait quality.
        // Keep the ordinary input and the independent full-frame visual review.
        var running=sampler.Poses.Where(p=>p.marker=="sprint-and-stop"&&p.speed>1.5f).ToArray();
        var fullSpeed=running.Where(p=>p.speed>2.8f).ToArray();
        var invalid=running.Where(p=>!p.posePlausible||!p.viewportVisible||!p.bodyDrawable||p.actorHidden).ToArray();
        actions.Add(new{assertion="sprint pose and render eligibility",runningFrames=running.Length,fullSpeedFrames=fullSpeed.Length,invalidFrames=invalid.Length,
            maximumBoneDistance=running.Length>0?running.Max(p=>p.maximumBoneDistance):0,
            firstFailures=invalid.Take(8).ToArray(),
            thresholds="Every end-of-frame sample above 1.5 m/s: six required bones finite and within 3 m of controller; hips 0.45..1.50 m, head 1.10..2.30 m, feet -0.15..1.20 m relative to root; head at least 0.30 m above hips. Head/hips/feet must project inside the game viewport. At least one enabled, visible, camera-layer-eligible body SkinnedMeshRenderer must intersect the game camera frustum, with bounds near the controller. At least five frames above 2.8 m/s.",
            scope="Read-only end-of-frame humanoid world pose and actual game-camera render eligibility. Does not prove visible pixels, foot contact, natural gait or attachment quality; original screenshots still require visual review."});
        Need(fullSpeed.Length>=5,"Sprint never supplied five full-speed pose samples above 2.8 m/s.");
        Need(invalid.Length==0,"Sprint character pose/render guard failed in "+invalid.Length+" frames; first: "+(invalid.Length>0?invalid[0].failure:"none")+". See motion-pose-samples.json and original frames.");
    }
    static async Task Motion()
    {
        await OpenSettings();await Display(1280,720);await Preset(2);await Resume();await Way(4,0);await Way(0,0);await Way(0,-5);await Aim(0,24);await Segment("align-before-recording",1.0,.7,Key.W);
        Directory.CreateDirectory(Path.Combine(folder,"motion-frames"));sampler.CaptureMotion=true;sampler.Measure=true;sampler.Marker="standing-baseline";await Seconds(.7,true);
        await Segment("slow-walk-and-stop",1.2,.75,Key.W);
        await Segment("sprint-and-stop",1.4,.75,Key.W,Key.LeftShift);
        ValidateSprintPose();
        await Segment("turn-left-90",.75,.75,Key.A);
        await Segment("turn-right-180",.9,.75,Key.D);
        await Segment("short-left",.09,.75,Key.A);
        await Segment("short-right",.09,.75,Key.D);
        await Segment("forward-and-abrupt-release",1.1,.85,Key.W);
        sampler.Marker="navigation-to-wall";await Way(0,-4);await Aim(0,24);
        int wallStart=sampler.Frames.Count;await Segment("push-against-solid-wall",2.1,.8,Key.D);
        Need(sampler.Frames.Skip(wallStart).Any(f=>f.sideCollision),"Wall test never registered side collision.");
        sampler.Marker="navigation-to-office-door";await Way(0,0);await Aim(0,24);
        await Segment("cross-office-door",2.7,.8,Key.D);Need(session.player.transform.position.x>2.1f&&session.chapter.RoomAt(session.player.transform.position)?.id=="office","Ordinary movement did not cross into the office.");
        sampler.Marker="door-return-navigation";await Way(0,0);await Seconds(.7,true);
        // A second normal player-controlled view along the two open doorways keeps the feet in frame.
        // The earlier sideways crossing remains as evidence of ordinary camera collision/near-body hiding.
        sampler.Marker="door-aligned-view-setup";await Aim(90,24);
        await Segment("cross-office-door-aligned-view",2.7,.8,Key.W);
        Need(session.player.transform.position.x>2.1f&&session.chapter.RoomAt(session.player.transform.position)?.id=="office","Aligned-view normal W movement did not cross into the office.");
        sampler.Marker="aligned-door-return-navigation";await Way(0,0);await Seconds(.7,true);sampler.CaptureMotion=false;sampler.Measure=false;
        Need(string.IsNullOrEmpty(sampler.CaptureFailure),"Motion capture failed: "+sampler.CaptureFailure);Need(sampler.Images.Count>50,"Insufficient continuous motion frame evidence.");
        actions.Add(new{assertion="motion capture completed",frames=sampler.Images.Count,normalCamera=true,footContactStatus="requires visual review of full-frame sequence; support weights and bones alone are not shoe-ground acceptance"});
    }
}

// This component is created only by AcceptanceVisuals.Run after explicit profile gating.
internal sealed class AcceptanceVisualFrameSampler : MonoBehaviour
{
    public LabSession Session;
    public string Folder,Marker,CaptureFailure;
    public bool Measure,CaptureMotion;
    public readonly List<Frame> Frames=new List<Frame>();
    public readonly List<object> Images=new List<object>();
    public readonly List<Pose> Poses=new List<Pose>();
    Animator poseAnimator;
    Transform[] poseBones;
    SkinnedMeshRenderer[] poseRenderers;
    long previous;
    double nextImage;
    readonly FrameTiming[] timing=new FrameTiming[1];
    public sealed class Frame
    {
        public int frame;public double realtime,milliseconds,cpuMs,gpuMs;public string marker,phase;public bool eligible,captureIo,turning,sideCollision,actorHidden;public float speed,leftSupport,rightSupport;public float[] playerPosition;
    }
    public sealed class Pose
    {
        public int frame,drawableBodyRenderers,visibleBodyRenderers;
        public double realtime;
        public string marker,phase,failure;
        public float speed,maximumBoneDistance;
        public bool posePlausible,viewportVisible,bodyDrawable,actorHidden;
        public float[] root,hips,head,leftFoot,rightFoot,leftHand,rightHand,hipsViewport,headViewport,leftFootViewport,rightFootViewport;
    }
    static bool Finite(float f){return !float.IsNaN(f)&&!float.IsInfinity(f);}
    static bool Finite(Vector3 p){return Finite(p.x)&&Finite(p.y)&&Finite(p.z);}
    static float[] Point(Vector3 p){return new[]{p.x,p.y,p.z};}
    static bool InViewport(Camera camera,Vector3 p)
    {
        return Finite(p)&&p.z>camera.nearClipPlane&&p.z<camera.farClipPlane&&p.x>=0&&p.x<=1&&p.y>=0&&p.y<=1;
    }
    Pose ReadPose()
    {
        var motor=Session.player;var camera=Session.outputCamera;var a=motor?motor.animator:null;
        var pose=new Pose{frame=Time.frameCount,realtime=Time.realtimeSinceStartupAsDouble,marker=Marker,phase=Session.Phase.ToString(),
            speed=motor?motor.ActualPlanarSpeed:0,actorHidden=Session.orbit.LocalActorHidden};
        if(!motor||!camera||!a||!a.isHuman){pose.failure="Required player, game camera or humanoid Animator missing.";return pose;}
        if(poseAnimator!=a||poseBones==null)
        {
            poseAnimator=a;
            poseBones=new[]{a.GetBoneTransform(HumanBodyBones.Hips),a.GetBoneTransform(HumanBodyBones.Head),
                a.GetBoneTransform(HumanBodyBones.LeftFoot),a.GetBoneTransform(HumanBodyBones.RightFoot),
                a.GetBoneTransform(HumanBodyBones.LeftHand),a.GetBoneTransform(HumanBodyBones.RightHand)};
            poseRenderers=(motor.visual?motor.visual:motor.transform).GetComponentsInChildren<SkinnedMeshRenderer>(true);
        }
        if(poseBones.Any(b=>!b)){pose.failure="One of hips/head/feet/hands is absent from the humanoid skeleton.";return pose;}
        Vector3 root=motor.transform.position;var positions=poseBones.Select(b=>b.position).ToArray();
        pose.root=Point(root);pose.hips=Point(positions[0]);pose.head=Point(positions[1]);pose.leftFoot=Point(positions[2]);pose.rightFoot=Point(positions[3]);pose.leftHand=Point(positions[4]);pose.rightHand=Point(positions[5]);
        bool finite=Finite(root)&&positions.All(Finite);
        pose.maximumBoneDistance=finite?positions.Max(p=>Vector3.Distance(p,root)):float.PositiveInfinity;
        float hips=positions[0].y-root.y,head=positions[1].y-root.y,left=positions[2].y-root.y,right=positions[3].y-root.y;
        pose.posePlausible=finite&&pose.maximumBoneDistance<=3&&hips>=.45f&&hips<=1.5f&&head>=1.1f&&head<=2.3f&&head-hips>=.3f&&left>=-.15f&&left<=1.2f&&right>=-.15f&&right<=1.2f;
        var viewport=positions.Take(4).Select(p=>camera.WorldToViewportPoint(p)).ToArray();
        pose.hipsViewport=Point(viewport[0]);pose.headViewport=Point(viewport[1]);pose.leftFootViewport=Point(viewport[2]);pose.rightFootViewport=Point(viewport[3]);
        pose.viewportVisible=viewport.All(p=>InViewport(camera,p));
        var planes=GeometryUtility.CalculateFrustumPlanes(camera);
        foreach(var renderer in poseRenderers)
        {
            if(!renderer||!renderer.enabled||!renderer.gameObject.activeInHierarchy||renderer.forceRenderingOff||!renderer.sharedMesh||renderer.sharedMaterials.Length==0
                ||renderer.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly||(camera.cullingMask&(1<<renderer.gameObject.layer))==0)continue;
            Bounds bounds=renderer.bounds;
            // Ignore small attachment meshes; the body, not a surviving badge, must remain drawable.
            if(!Finite(bounds.center)||!Finite(bounds.size)||bounds.size.y<.6f||bounds.size.magnitude>4||Vector3.Distance(bounds.center,root)>3)continue;
            pose.drawableBodyRenderers++;
            if(renderer.isVisible&&GeometryUtility.TestPlanesAABB(planes,bounds))pose.visibleBodyRenderers++;
        }
        pose.bodyDrawable=pose.visibleBodyRenderers>0;
        var reasons=new List<string>();
        if(!pose.posePlausible)reasons.Add("Humanoid pose outside the physical envelope; maximum root-to-bone distance="+pose.maximumBoneDistance.ToString("F3"));
        if(!pose.viewportVisible)reasons.Add("Head/hips/feet do not all project inside the game viewport");
        if(!pose.bodyDrawable)reasons.Add("No visible drawable body mesh inside the game camera frustum");
        if(pose.actorHidden)reasons.Add("Orbit camera intentionally suppressed the actor");
        pose.failure=string.Join("; ",reasons);return pose;
    }
    public void ResetClock(){previous=0;}
    void Update()
    {
        long now=Stopwatch.GetTimestamp();double milliseconds=previous==0?0:(now-previous)*1000.0/Stopwatch.Frequency;previous=now;
        if(!Measure||!Session)return;
        uint count=FrameTimingManager.GetLatestTimings(1,timing);var support=Session.player.animator?Session.player.animator.GetComponent<TurnFootSupport>():null;var cc=Session.player.GetComponent<CharacterController>();Vector3 p=Session.player.transform.position;
        bool capture=CaptureMotion||Time.frameCount<=AcceptanceRun.CapturePendingUntilFrame;
        Frames.Add(new Frame{frame=Time.frameCount,realtime=Time.realtimeSinceStartupAsDouble,milliseconds=milliseconds,marker=Marker,phase=Session.Phase.ToString(),captureIo=capture,
            eligible=milliseconds>0&&Application.isFocused&&Session.Phase==InputPhase.Explore&&!capture,cpuMs=count>0?timing[0].cpuFrameTime:0,gpuMs=count>0?timing[0].gpuFrameTime:0,
            speed=Session.player.ActualPlanarSpeed,turning=Session.player.TurningInPlace,sideCollision=cc&&(cc.collisionFlags&CollisionFlags.Sides)!=0,actorHidden=Session.orbit.LocalActorHidden,
            leftSupport=support?support.LeftSupportWeight:0,rightSupport=support?support.RightSupportWeight:0,playerPosition=new[]{p.x,p.y,p.z}});
    }
    IEnumerator Start()
    {
        while(true)
        {
            yield return new WaitForEndOfFrame();
            if(!CaptureMotion||!Session)continue;
            // Sample after Animator/LateUpdate and the actual game render, including frames between JPEG captures.
            // This does not touch transforms, animation state, mesh data or the input path.
            var pose=ReadPose();Poses.Add(pose);
            if(Time.realtimeSinceStartupAsDouble<nextImage)continue;
            nextImage=Time.realtimeSinceStartupAsDouble+.10;int frame=Time.frameCount;double time=Time.realtimeSinceStartupAsDouble;string marker=Marker;var watch=Stopwatch.StartNew();
            AcceptanceRun.CapturePendingUntilFrame=Mathf.Max(AcceptanceRun.CapturePendingUntilFrame,frame+3);
            string path=Path.Combine(Folder,"motion-frames",Images.Count.ToString("00000")+"-f"+frame.ToString("000000")+".jpg");Texture2D texture=null;
            try
            {
                texture=ScreenCapture.CaptureScreenshotAsTexture();File.WriteAllBytes(path,texture.EncodeToJPG(90));
                Images.Add(new{path,frame,realtime=time,marker,width=texture.width,height=texture.height,captureEncodeWriteMilliseconds=watch.Elapsed.TotalMilliseconds,actorHidden=Session.orbit.LocalActorHidden,phase=Session.Phase.ToString(),pose,source="actual full composited frame at WaitForEndOfFrame; no crop, rescale or diagnostic camera"});
            }
            catch(Exception e){CaptureFailure=e.ToString();CaptureMotion=false;}
            finally{if(texture)Destroy(texture);}
        }
    }
}
