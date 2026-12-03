// External revised-animation comparison. Gameplay is driven only by the shared real-input driver.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using SecondPerson.UnityRuntime;
public static class ChapterMotionAcceptance
{
 static LabSession s;static MethodInfo input,stop;static FieldInfo controller,output;
 static List<object> records;static DateTime started;static bool owns;static string movie;
 static object Snapshot(){return new{utc=DateTime.UtcNow.ToString("O"),frame=Time.frameCount,time=Time.timeAsDouble,focused=Application.isFocused,
  focusedWindow=EditorWindow.focusedWindow?EditorWindow.focusedWindow.titleContent.text:null,phase=s.Phase.ToString(),position=s.player.transform.position.ToString("F4"),
  camera=s.outputCamera.transform.position.ToString("F4"),yaw=s.orbit.yaw,pitch=s.orbit.pitch,actualSpeed=s.player.ActualPlanarSpeed};}
 static void Require(bool b,string m){if(!b)throw new InvalidOperationException(m);}
 static Type Find(string n){var t=AppDomain.CurrentDomain.GetAssemblies().Reverse().Select(a=>a.GetType(n,false)).FirstOrDefault(x=>x!=null);if(t==null)throw new InvalidOperationException("Load "+n+" first.");return t;}
 static async Task Do(string name,string op,object args,string phase=null){var before=Snapshot();var value=JObject.FromObject(await (Task<object>)input.Invoke(null,new object[]{op,JsonConvert.SerializeObject(args)}));
  records.Add(new{name,before,after=Snapshot(),input=value});string result=(string)value["outcome"];Require(result=="completed"||result=="arrived",name+": "+result);
  if(phase!=null)Require(s.Phase.ToString()==phase,name+": expected "+phase+"; actual "+s.Phase);}
 public static object Ready()=>new{ready=true,requires="ChapterInputIsolation and revised ChapterInputDriver loaded"};
 public static async Task<object> Run()
 {
  Require(Application.isPlaying&&!EditorApplication.isPaused,"A running handed-off Play session is required.");s=UnityEngine.Object.FindFirstObjectByType<LabSession>();Require(s&&s.chapter,"Full chapter required.");
  Require(s.Phase==InputPhase.Pause||s.Phase==InputPhase.Title||s.Phase==InputPhase.Inspect||s.Phase==InputPhase.Explore,"Start from observed exploration or menu; no forced phase changes.");
  input=Find("ChapterInputDriver").GetMethod("Run",BindingFlags.Static|BindingFlags.Public);Type capture=Find("SecondPerson.EditorTools.GameViewCapture");
  stop=capture.GetMethod("Stop");controller=capture.GetField("controller",BindingFlags.NonPublic|BindingFlags.Static);output=capture.GetField("outputBase",BindingFlags.NonPublic|BindingFlags.Static);
  Require(controller.GetValue(null)==null,"Another Recorder is active; do not replace it.");
  var oldRouting=InputSystem.settings.editorInputBehaviorInPlayMode;var oldBackground=InputSystem.settings.backgroundBehavior;
  records=new List<object>();started=DateTime.UtcNow;owns=false;movie=null;var beforeAll=Snapshot();string failure=null,result="failed";
  string folder=Path.Combine(PortablePaths.EvidenceDirectory(Application.dataPath),"Recordings","Input");Directory.CreateDirectory(folder);
  string evidence=Path.Combine(folder,"locomotion-revised-"+started.ToString("yyyyMMdd-HHmmss-fff")+".json");
  try
  {
   InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
   InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
   if(s.Phase==InputPhase.Inspect)await Do("close observed inspection","click-label",new{label="返回"},"Explore");
   if(s.Phase==InputPhase.Explore)await Do("normal pause","key",new{key="Escape",frames=3,settleFrames=8},"Pause");
   if(s.Phase==InputPhase.Pause)await Do("normal return to title","click-label",new{label="返回标题"},"Title");
   await Do("normal fresh game","click-label",new{label="开始新的记录"},"Opening");
   await Do("opening page 1","click-label",new{label="继续"},"Opening");
   await Do("opening page 2","click-label",new{label="继续"},"Opening");
   await Do("opening page 3","click-label",new{label="开始调查"},"Explore");
   await Do("walk office aisle","navigate-point",new{x=4.4f,z=0,seconds=15},"Explore");
   await Do("walk through office door","navigate-point",new{x=0,z=0,seconds=15},"Explore");
   await Do("aim normal camera along corridor","mouse-delta",new{dx=Mathf.DeltaAngle(s.orbit.yaw,0)/s.orbit.sensitivity,dy=(s.orbit.pitch-12)/s.orbit.sensitivity},"Explore");
   Require(Mathf.Abs(s.player.transform.position.x)<.4f&&Mathf.Abs(s.player.transform.position.z)<.4f,"Normal navigation did not reach the clear corridor centre.");
   Require(Mathf.Abs(Mathf.DeltaAngle(s.orbit.yaw,0))<1&&Mathf.Abs(s.orbit.pitch-12)<1,"Actual mouse aim did not reach the requested corridor framing.");
   capture.GetMethod("Start").Invoke(null,new object[]{20f});owns=true;movie=(string)output.GetValue(null);
   records.Add(new{name="Recorder actual Start(20)",snapshot=Snapshot(),movie});
   if(!Application.isFocused) {
    var game=Resources.FindObjectsOfTypeAll<EditorWindow>().Single(w=>w.GetType().FullName=="UnityEditor.GameView");
    game.Focus();
    await Do("one-time existing Game tab focus after Recorder setup","wait",new{frames=6});
    Require(Application.isFocused,"Game tab focus did not restore the actual application focus; no repeated focus stealing.");
   }
   if(s.Phase==InputPhase.Pause)await Do("normal resume after Recorder setup pause","click-label",new{label="继续"},"Explore");
   await Do("walk forward for 3 captured seconds","hold",new{keys=new[]{"W"},frames=90,settleFrames=0},"Explore");
   await Do("reverse and walk for 3 captured seconds","hold",new{keys=new[]{"S"},frames=90,settleFrames=0},"Explore");
   await Do("release and settle","wait",new{frames=15},"Explore");
   await Do("short left turn","hold",new{keys=new[]{"A"},frames=8,settleFrames=0},"Explore");
   await Do("rapid opposite right turn","hold",new{keys=new[]{"D"},frames=8,settleFrames=0},"Explore");
   await Do("rapid opposite left turn","hold",new{keys=new[]{"A"},frames=8,settleFrames=0},"Explore");
   await Do("right turn and settle","hold",new{keys=new[]{"D"},frames=20,settleFrames=20},"Explore");
   await Do("fast walk for 3 captured seconds","hold",new{keys=new[]{"W","LeftShift"},frames=90,settleFrames=0},"Explore");
   await Do("release and show return to idle","wait",new{frames=45},"Explore");
   while(controller.GetValue(null)!=null){Require((DateTime.UtcNow-started).TotalSeconds<180,"Recorder completion watchdog expired.");await Do("wait for configured video end","wait",new{frames=15},"Explore");}
   Require(File.Exists(movie+".json")&&File.Exists(movie+".mp4"),"Recorder did not produce both the sidecar and MP4.");
   Require((string)JObject.Parse(File.ReadAllText(movie+".json"))["stopReason"]=="configured_interval_completed","Recording ended prematurely.");
   result="recorded_actual_inputs_requires_decoding_and_visual_review";
  }
  catch(Exception e){failure=e.ToString();}
  finally
  {
   if(owns&&controller.GetValue(null)!=null){try{stop.Invoke(null,null);}catch(Exception e){failure=(failure??"")+"\nStop failed: "+e;result="failed";}}
   InputSystem.settings.editorInputBehaviorInPlayMode=oldRouting;InputSystem.settings.backgroundBehavior=oldBackground;
   await Task.Delay(100);
   File.WriteAllText(evidence,JsonConvert.SerializeObject(new{result,failure,startedUtc=started.ToString("O"),finishedUtc=DateTime.UtcNow.ToString("O"),movie=movie==null?null:movie+".mp4",
    before=beforeAll,after=Snapshot(),records,scope="One 20-second constant-30fps Game View recording of existing movement under actual W/S/Shift keyboard input. Includes normal-menu/new-game/navigation preparation. No Phase/Model/transform/cinematic/focus-callback writes. Not a realtime FPS benchmark."},Formatting.Indented));
  }
  if(failure!=null)throw new InvalidOperationException("Locomotion comparison failed; evidence="+evidence+"\n"+failure);
  return new{result,evidence,movie=movie+".mp4",after=Snapshot()};
 }
}
