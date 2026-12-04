// Local opt-in acceptance host. No instance, device, file or diagnostic is created during ordinary startup.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.Profiling;
using SecondPerson.UnityRuntime;
using Debug = UnityEngine.Debug;

internal sealed class AcceptanceRun : MonoBehaviour
{
    internal static bool Enabled { get; private set; }
    internal static string RunDirectory { get; private set; }
    internal static string ResumeDirectory { get; private set; }
    internal static int CapturePendingUntilFrame;
    static string route, saveProfile, settingsProfile;
    readonly List<object> inputActions=new List<object>(),focusEvents=new List<object>(),memories=new List<object>();
    readonly List<FrameSample> frames=new List<FrameSample>();
    readonly HashSet<string> rooms=new HashSet<string>();
    readonly FrameTiming[] timing=new FrameTiming[1];
    readonly Dictionary<InputActionAsset,ReadOnlyArray<InputDevice>?> originalDevices=new Dictionary<InputActionAsset,ReadOnlyArray<InputDevice>?>();
    LabSession session; Keyboard keyboard,oldKeyboard; Mouse mouse,oldMouse;
    long previousFrameTicks; double startTime; bool written,installed; int virtualEvents,nativeEvents;
    string defaultSave,defaultSettings,saveBefore,settingsBefore,saveBackupBefore,settingsBackupBefore; bool protectedSnapshotTaken,integrityViolation;
    [Serializable] internal sealed class FrameSample { public int frame;public double milliseconds;public string phase;public bool focused,captureIo;public float speed;public double cpuMs,gpuMs; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        Enabled=false;RunDirectory=ResumeDirectory=null;
        string[] args=Environment.GetCommandLineArgs();
        if(!args.Contains("-chapter-acceptance"))return;
        try
        {
            if(Application.isEditor)throw new InvalidOperationException("Acceptance bootstrap runs only in the Windows standalone Player.");
            route=Argument(args,"-chapter-acceptance");saveProfile=Argument(args,"-save-profile");settingsProfile=Argument(args,"-settings-profile");
            if(!new[]{"A","B","CPrepare","CFinish","CResumeVerify","Office","Quality","Motion","SettingsPrepare","SettingsFinish","SettingsVerifyOn","SettingsFault","RecoveryPrepare","RecoveryFinish","ScifiA","ScifiB","ScifiC","ScifiOffice"}.Contains(route))throw new ArgumentException("Unsupported acceptance route.");
            ValidateProfile(saveProfile);ValidateProfile(settingsProfile);
            string root=Path.GetFullPath(PortablePaths.RootDirectory(Application.dataPath));
            if(!root.StartsWith("D:\\UNITY\\",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Acceptance outputs must remain below D:/UNITY.");
            if(CheckpointStore.ActiveProfile!=saveProfile||GamePreferences.Profile!=settingsProfile||!GamePreferences.IsIsolatedProfile)throw new InvalidOperationException("Isolated save/settings profile routing did not match the explicit arguments.");
            string expected=Path.Combine(PortablePaths.SaveDirectory(Application.dataPath),"Profiles",saveProfile);
            if(!string.Equals(Path.GetFullPath(expected),Path.GetFullPath(CheckpointStore.DirectoryPath),StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Unsafe checkpoint route.");
            string baseDirectory=Path.Combine(PortablePaths.EvidenceDirectory(Application.dataPath),"Acceptance",saveProfile);
            RunDirectory=Path.Combine(baseDirectory,DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+"-"+route);
            ResumeDirectory=Path.Combine(baseDirectory,"Resume");Directory.CreateDirectory(RunDirectory);
            Enabled=true;var host=new GameObject("Explicit local chapter acceptance");DontDestroyOnLoad(host);host.AddComponent<AcceptanceRun>();
        }
        catch(Exception e)
        {
            Debug.LogError("Local acceptance rejected before any test device: "+e.Message);
            Application.Quit(2);
        }
    }
    static string Argument(string[] args,string key)
    {
        int index=Array.IndexOf(args,key);
        if(index<0||index+1>=args.Length||Array.LastIndexOf(args,key)!=index||args[index+1].StartsWith("-",StringComparison.Ordinal))throw new ArgumentException("One explicit "+key+" value is required.");
        return args[index+1];
    }
    static void ValidateProfile(string value)
    {
        if(value.Length>64||!value.StartsWith("acceptance-",StringComparison.Ordinal)||value.Length<=11||value.Any(c=>!(c>='a'&&c<='z')&&!(c>='A'&&c<='Z')&&!(c>='0'&&c<='9')&&c!='-'&&c!='_'))throw new ArgumentException("Use an isolated acceptance-<run-id> profile.");
    }
    internal static void RequireEnabled(){if(!Enabled)throw new InvalidOperationException("Explicit isolated acceptance is not active.");}
    async void Start()
    {
        object result=null;string failure=null;startTime=Time.realtimeSinceStartupAsDouble;
        try
        {
            while(!(session=FindFirstObjectByType<LabSession>())&&Time.realtimeSinceStartupAsDouble-startTime<15)await Task.Delay(10);
            if(!session)throw new InvalidOperationException("Chapter session did not load.");
            while(!Application.isFocused&&Time.realtimeSinceStartupAsDouble-startTime<25)await Task.Delay(20);
            if(!Application.isFocused)throw new InvalidOperationException("Player never received window focus. No acceptance input sent.");
            defaultSave=Path.Combine(PortablePaths.SaveDirectory(Application.dataPath),"chapter1-checkpoint.json");
            defaultSettings=Path.Combine(PortablePaths.RootDirectory(Application.dataPath),"UserData","Settings","preferences.json");
            saveBefore=Hash(defaultSave);settingsBefore=Hash(defaultSettings);saveBackupBefore=Hash(defaultSave+".backup");settingsBackupBefore=Hash(defaultSettings+".backup");protectedSnapshotTaken=true;
            InstallDevices();await AcceptanceInputDriver.Run("wait","{\"frames\":30}");
            result=route.StartsWith("Scifi",StringComparison.Ordinal)?await AcceptanceScifi.Run(route):route=="Quality"||route=="Motion"?await AcceptanceVisuals.Run(route):route.StartsWith("Settings",StringComparison.Ordinal)||route.StartsWith("Recovery",StringComparison.Ordinal)?await AcceptanceSettings.Run(route):await AcceptanceRoutes.Run(route);
            if(Hash(defaultSave)!=saveBefore||Hash(defaultSettings)!=settingsBefore||Hash(defaultSave+".backup")!=saveBackupBefore||Hash(defaultSettings+".backup")!=settingsBackupBefore)throw new InvalidOperationException("Default user files changed during the isolated run.");
        }
        catch(Exception e)
        {
            failure=e.ToString();
            try {ScreenCapture.CaptureScreenshot(Path.Combine(RunDirectory,"FAILED-final-frame.png"));await Task.Delay(300);}catch(Exception capture){failure+="\nCapture: "+capture.Message;}
        }
        finally
        {
            try {if(installed)await AcceptanceInputDriver.Run("wait","{\"frames\":6}");}catch(Exception release){failure=(failure??"")+"\nFinal frames: "+release.Message;}
            RestoreDevices();WriteResult(failure==null?"passed_engine_virtual_input":"failed",failure,result);Enabled=false;Application.Quit(failure==null&&!integrityViolation?0:1);
        }
    }
    void InstallDevices()
    {
        oldKeyboard=Keyboard.current;oldMouse=Mouse.current;
        keyboard=InputSystem.AddDevice<Keyboard>("ChapterAcceptanceKeyboard");mouse=InputSystem.AddDevice<Mouse>("ChapterAcceptanceMouse");
        AcceptanceInputDriver.TestKeyboard=keyboard;AcceptanceInputDriver.TestMouse=mouse;
        var assets=new List<InputActionAsset>{session.input};assets.AddRange(FindObjectsByType<InputSystemUIInputModule>(FindObjectsSortMode.None).Select(m=>m.actionsAsset));
        foreach(var asset in assets.Where(a=>a).Distinct())
        {
            originalDevices[asset]=asset.devices.HasValue?(ReadOnlyArray<InputDevice>?)new ReadOnlyArray<InputDevice>(asset.devices.Value.ToArray()):null;
            asset.devices=new ReadOnlyArray<InputDevice>(new InputDevice[]{keyboard,mouse});
        }
        InputSystem.onAfterUpdate+=MakeCurrent;InputSystem.onEvent+=OnInputEvent;Application.focusChanged+=OnFocus;
        foreach(var map in session.input.actionMaps)map.actionTriggered+=OnAction;
        MakeCurrent();InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(Screen.width*.5f,Screen.height*.5f)});
        installed=true;focusEvents.Add(new{frame=Time.frameCount,focused=Application.isFocused,utc=DateTime.UtcNow.ToString("O")});
    }
    void MakeCurrent(){if(keyboard!=null&&keyboard.added)keyboard.MakeCurrent();if(mouse!=null&&mouse.added)mouse.MakeCurrent();}
    void OnInputEvent(InputEventPtr e,InputDevice device){if(device==keyboard||device==mouse)virtualEvents++;else if(device is Keyboard||device is Mouse)nativeEvents++;}
    void OnFocus(bool focused){focusEvents.Add(new{frame=Time.frameCount,focused,utc=DateTime.UtcNow.ToString("O")});}
    void OnAction(InputAction.CallbackContext context){if(context.performed&&inputActions.Count<20000)inputActions.Add(new{frame=Time.frameCount,action=context.action.name,device=context.control?.device.name,control=context.control?.path});}
    void Update()
    {
        if(!Enabled||written)return;
        long now=Stopwatch.GetTimestamp();double dt=previousFrameTicks==0?0:(now-previousFrameTicks)*1000.0/Stopwatch.Frequency;previousFrameTicks=now;
        if(session)
        {
            if(session.chapter){var room=session.chapter.RoomAt(session.player.transform.position);if(room!=null)rooms.Add(room.id);}
            FrameTimingManager.CaptureFrameTimings();uint count=FrameTimingManager.GetLatestTimings(1,timing);
            if(frames.Count<120000)frames.Add(new FrameSample{frame=Time.frameCount,milliseconds=dt,phase=session.Phase.ToString(),focused=Application.isFocused,captureIo=Time.frameCount<=CapturePendingUntilFrame,speed=session.player.ActualPlanarSpeed,cpuMs=count>0?timing[0].cpuFrameTime:0,gpuMs=count>0?timing[0].gpuFrameTime:0});
            if(Time.frameCount%60==0)
            {
                long workingSet=0;try{using(var process=Process.GetCurrentProcess())workingSet=process.WorkingSet64;}catch{}
                memories.Add(new{frame=Time.frameCount,allocatedBytes=Profiler.GetTotalAllocatedMemoryLong(),reservedBytes=Profiler.GetTotalReservedMemoryLong(),monoUsedBytes=Profiler.GetMonoUsedSizeLong(),processWorkingSetBytes=workingSet});
            }
        }
        if(startTime>0&&Time.realtimeSinceStartupAsDouble-startTime>1800){RestoreDevices();WriteResult("failed","30-minute acceptance watchdog expired.",null);Enabled=false;Application.Quit(1);}
    }
    void RestoreDevices()
    {
        if(!installed)return;
        InputSystem.onAfterUpdate-=MakeCurrent;InputSystem.onEvent-=OnInputEvent;Application.focusChanged-=OnFocus;
        if(session&&session.input)foreach(var map in session.input.actionMaps)map.actionTriggered-=OnAction;
        foreach(var pair in originalDevices)if(pair.Key)pair.Key.devices=pair.Value;
        AcceptanceInputDriver.TestKeyboard=null;AcceptanceInputDriver.TestMouse=null;
        if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);
        if(oldKeyboard!=null&&oldKeyboard.added)oldKeyboard.MakeCurrent();if(oldMouse!=null&&oldMouse.added)oldMouse.MakeCurrent();installed=false;
    }
    static string Hash(string path){if(string.IsNullOrEmpty(path)||!File.Exists(path))return "absent";using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path))).Replace("-","");}
    static object Metrics(IEnumerable<FrameSample> collection)
    {
        double[] data=collection.Select(f=>f.milliseconds).Where(v=>v>0).OrderBy(v=>v).ToArray();
        return new{count=data.Length,medianMs=data.Length==0?0:data[(data.Length-1)/2],p95Ms=data.Length==0?0:data[(int)((data.Length-1)*.95)],p99Ms=data.Length==0?0:data[(int)((data.Length-1)*.99)],maximumMs=data.Length==0?0:data[data.Length-1],over33ms=data.Count(v=>v>33.333),over50ms=data.Count(v=>v>50)};
    }
    void WriteResult(string status,string failure,object result)
    {
        if(written||string.IsNullOrEmpty(RunDirectory))return;written=true;
        if(protectedSnapshotTaken&&(Hash(defaultSave)!=saveBefore||Hash(defaultSettings)!=settingsBefore||Hash(defaultSave+".backup")!=saveBackupBefore||Hash(defaultSettings+".backup")!=settingsBackupBefore))
        {integrityViolation=true;status="failed";failure=(failure??"")+"\nDefault user main/backup file integrity changed. No automatic restoration was attempted.";}
        try
        {
            File.WriteAllText(Path.Combine(RunDirectory,"frame-times.json"),JsonConvert.SerializeObject(frames));
            File.WriteAllText(Path.Combine(RunDirectory,"memory-samples.json"),JsonConvert.SerializeObject(memories,Formatting.Indented));
            File.WriteAllText(Path.Combine(RunDirectory,"acceptance-summary.json"),JsonConvert.SerializeObject(new{status,failure,route,saveProfile,settingsProfile,utc=DateTime.UtcNow.ToString("O"),unity=Application.unityVersion,
                inputEvidence="Engine virtual Keyboard/Mouse via InputSystem, UI raycasts and the normal player loop. This is not Windows native/physical keyboard acceptance.",
                buildAssemblySha256=Hash(Path.Combine(Application.dataPath,"Managed","Assembly-CSharp.dll")),devicesRestored=!installed,virtualEvents,nativeEvents,visitedRooms=rooms.OrderBy(x=>x).ToArray(),
                width=Screen.width,height=Screen.height,quality=GamePreferences.WorldDetail,shadows=GamePreferences.ShadowsEnabled,largeText=GamePreferences.LargeText,
                protectedUserFiles=new{protectedSnapshotTaken,integrityViolation,saveBefore,saveAfter=Hash(defaultSave),saveBackupBefore,saveBackupAfter=protectedSnapshotTaken?Hash(defaultSave+".backup"):null,settingsBefore,settingsAfter=Hash(defaultSettings),settingsBackupBefore,settingsBackupAfter=protectedSnapshotTaken?Hash(defaultSettings+".backup"):null},
                timing=new{source="Stopwatch elapsed time between actual Player Update frames; not video FPS. CPU/GPU timing is auxiliary and zero means unavailable. captureIo also marks read-only acceptance path planning. These real frame times include virtual-input generation and acceptance sampling overhead; this is not an uninstrumented benchmark.",all=Metrics(frames.Skip(30)),exploreFocusedNoCapture=Metrics(frames.Skip(30).Where(f=>f.phase=="Explore"&&f.focused&&!f.captureIo)),memorySampleCount=memories.Count,sampleLimitReached=frames.Count>=120000},
                focusEvents,inputActions,result},Formatting.Indented));
        }
        catch(Exception e){Debug.LogError("Acceptance evidence write failed: "+e);}
    }
    void OnApplicationQuit(){RestoreDevices();if(!written)WriteResult("interrupted","The process exited before the route completed.",null);}
    void OnDestroy(){RestoreDevices();}
}
