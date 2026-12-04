// Explicit isolated standalone acceptance: read state and send virtual input only.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using SecondPerson;
using SecondPerson.UnityRuntime;
internal static class AcceptanceScifi
{
 static LabSession s; static ReportWorkbench board; static string folder,mode; static List<object> actions;
 static readonly HashSet<string> roomImages=new HashSet<string>();
 static Vector3 operationPosition; static float operationYaw,operationPitch;
 static FirstPersonTask TaskView=>s.GetComponent<FirstPersonTask>();
 static void Need(bool okay,string message){if(!okay)throw new InvalidOperationException(message);}
 public static async Task<object> Run(string operation)
 {
  AcceptanceRun.RequireEnabled();Need(new[]{"ScifiA","ScifiB","ScifiC","ScifiOffice"}.Contains(operation),"Unsupported Scifi mode.");
  s=UnityEngine.Object.FindFirstObjectByType<LabSession>();Need(s&&s.chapter,"Full chapter required.");board=s.chapter.workbench;
  folder=AcceptanceRun.RunDirectory;mode=operation;actions=new List<object>();roomImages.Clear();
  DateTime started=DateTime.UtcNow;object before=State();string failure=null;
  try{await Fresh();await Office();if(operation!="ScifiOffice"){await Laboratory();await Archive();await Meeting(operation.Substring(operation.Length-1));Need(roomImages.Count==6,"Not all six rooms were captured.");}}
  catch(Exception e){failure=e.ToString();try{await Capture("FAILED-current-game-state");}catch(Exception c){actions.Add(new{captureFailure=c.Message});}}
  string evidence=Path.Combine(folder,"scifi-result.json");
  File.WriteAllText(evidence,JsonConvert.SerializeObject(new{mode,status=failure==null?"passed_engine_virtual_input":"failed",failure,startedUtc=started.ToString("O"),finishedUtc=DateTime.UtcNow.ToString("O"),
   scope="Queued virtual Keyboard/Mouse through ordinary input, controller, UI raycasts and task hit-tests. No Model/Phase/player transform writes, teleport or story callback invocation.",
   remainingLimits="Not physical keyboard acceptance. Escape task cancellation and exploration pause are covered; OS focus-loss interruption, direct audio listening and subjective art review are separate checks.",
   capturedRooms=roomImages.OrderBy(r=>r).ToArray(),before,after=State(),actions},Formatting.Indented));
  if(failure!=null)throw new InvalidOperationException("Scifi route failed; evidence="+evidence+"\n"+failure);
  return new{result="passed_engine_virtual_input",evidence,after=State(),actions=actions.Count};
 }
 static object State()
 {
  var g=s.Model.State;var m=s.CurrentMission;var task=TaskView;
  return new{frame=Time.frameCount,phase=s.Phase.ToString(),focused=Application.isFocused,mission=new{m.Index,m.TargetId,m.Title,m.Complete},taskOn=s.TaskOn,kind=task?task.Kind.ToString():null,progress=task?task.Progress:0,
   player=Point(s.player.transform.position),camera=Point(s.outputCamera.transform.position),taskCamera=s.orbit.InTaskView,yaw=s.orbit.yaw,pitch=s.orbit.pitch,speed=s.player.ActualPlanarSpeed,
   resources=new{g.TimeSlots,g.Samples},sensor=g.SensorLocation.ToString(),g.Calibrated,g.ErrorDisclosed,g.PowerOn,g.RawLogsPreserved,experiments=g.Experiments.Count,evidence=g.Evidence.ToArray(),events=g.Events.Select(e=>new{e.Id,e.Action}).ToArray(),
   reportRevision=g.ReportRevision,submittedRevision=g.SubmittedReportRevision,outcome=g.Outcome.ToString()};
 }
 static object Point(Vector3 p)=>new{x=p.x,y=p.y,z=p.z};
 static string Domain()=>JsonConvert.SerializeObject(s.Model.State);
 static void Mission(int index,string id=null){Need(s.CurrentMission.Index==index,"Expected mission "+index+", actual "+s.CurrentMission.Index+" / "+s.CurrentMission.Title);if(id!=null)Need(s.CurrentMission.TargetId==id,"Wrong next target: "+s.CurrentMission.TargetId);}
 static void Once(string id){Need(s.Model.State.Events.Count(e=>e.Id==id)==1,"Expected one event: "+id);Need(s.Model.State.Events.GroupBy(e=>e.Id).All(g=>g.Count()==1),"Duplicate committed event.");}
 static void Resources(int time,int samples,string context){Need(s.Model.State.TimeSlots==time&&s.Model.State.Samples==samples,"Unexpected resource change: "+context);}
 static async Task<JObject> Input(string op,object args,string phase=null)
 {
  object before=State();var result=JObject.FromObject(await AcceptanceInputDriver.Run(op,JsonConvert.SerializeObject(args)));actions.Add(new{operation=op,args,before,after=State(),input=result});
  string outcome=(string)result["outcome"];Need(op=="snapshot"||outcome=="completed"||outcome=="arrived",op+" failed: "+outcome);
  if(phase!=null)Need(s.Phase.ToString()==phase,"Expected "+phase+" after "+op+", actual "+s.Phase);return result;
 }
 static async Task Wait(float seconds=.15f){await Input("wait",new{seconds});}
 static async Task Key(string key,string phase=null){await Input("key",new{key,frames=3,settleFrames=8},phase);}
 static async Task Hold(float seconds=1.25f){await Input("hold",new{key="E",seconds,settleFrames=8});}
 static string Label(Button b){var t=b.GetComponentInChildren<TMP_Text>(true);return t?t.text:b.name;}
 static Rect Box(RectTransform r)
 {
  var c=new Vector3[4];r.GetWorldCorners(c);var canvas=r.GetComponentInParent<Canvas>();Camera camera=canvas&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
  Vector2 a=RectTransformUtility.WorldToScreenPoint(camera,c[0]),b=RectTransformUtility.WorldToScreenPoint(camera,c[2]);return Rect.MinMaxRect(a.x,a.y,b.x,b.y);
 }
 static async Task Click(string label,string phase=null)
 {
  float amount=1;int previous=0;
  for(int n=0;n<40;n++)
  {
   var found=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(b=>b.gameObject.activeInHierarchy&&b.interactable&&Label(b)==label).ToArray();Need(found.Length==1,"Expected one active button "+label+", found "+found.Length);
   var rect=(RectTransform)found[0].transform;Rect box=Box(rect);var scroll=rect.GetComponentInParent<ScrollRect>();
   if(new Rect(0,0,Screen.width,Screen.height).Contains(box.center)&&(!scroll||!scroll.viewport||Box(scroll.viewport).Contains(box.center))){await Input("click-label",new{label},phase);return;}
   Need(scroll&&scroll.viewport,"Offscreen button without scroll: "+label);Rect view=Box(scroll.viewport);int direction=box.center.y<view.yMin?-1:1;
   if(previous!=0&&previous!=direction)amount=Mathf.Max(.015625f,amount*.5f);previous=direction;
   await Input("scroll",new{x=view.center.x,y=view.center.y,dx=0,dy=direction*amount});await Wait(.1f);
  }
  throw new InvalidOperationException("Cannot mouse-scroll to "+label);
 }
 static RectTransform Control(string name)
 {
  var found=UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None).Where(t=>t.gameObject.activeInHierarchy&&t.name==name&&t.GetComponentInParent<Canvas>()&&t.GetComponentInParent<Canvas>().name=="FieldTaskCanvas").ToArray();
  Need(found.Length==1,"Expected one task control "+name+", found "+found.Length);return found[0];
 }
 static async Task ClickControl(string name){Vector2 p=Box(Control(name)).center;await Input("click-point",new{x=p.x,y=p.y});}
 static async Task HoldControl(string name,float seconds)
 {
  AcceptanceRun.RequireEnabled();Need(AcceptanceInputDriver.TestMouse!=null,"Explicit acceptance mouse missing.");
  Vector2 point=Box(Control(name)).center;object before=State();int firstFrame=Time.frameCount;double began=Time.realtimeSinceStartupAsDouble;
  // A timed ordinary pointer hold, independent of the machine's frame rate.
  try
  {
   InputSystem.QueueStateEvent(AcceptanceInputDriver.TestMouse,new MouseState{position=point});await Task.Delay(30);
   InputSystem.QueueStateEvent(AcceptanceInputDriver.TestMouse,new MouseState{position=point,buttons=1});
   var timer=System.Diagnostics.Stopwatch.StartNew();
   while(timer.Elapsed.TotalSeconds<seconds){Need(Application.isFocused,"Pointer hold lost game focus.");await Task.Delay(4);}
  }
  finally{InputSystem.QueueStateEvent(AcceptanceInputDriver.TestMouse,new MouseState{position=point});}
  await Wait(.15f);Need(Time.frameCount>firstFrame,"Pointer hold did not advance game frames.");
  actions.Add(new{operation="timed-pointer-hold",control=name,x=point.x,y=point.y,requestedSeconds=seconds,actualSeconds=Time.realtimeSinceStartupAsDouble-began,firstFrame,lastFrame=Time.frameCount,before,after=State(),source="QueueStateEvent on explicit acceptance Mouse; normal task hit testing"});
 }
 static async Task Drag(string from,string to){Vector2 a=Box(Control(from)).center,b=Box(Control(to)).center;await Input("drag",new{fromX=a.x,fromY=a.y,toX=b.x,toY=b.y,frames=20});await Wait(.12f);}
 static async Task Dial(float value){Rect track=Box(Control("DialTrack"));Vector2 from=Box(Control("DialHandle")).center;await Input("drag",new{fromX=from.x,fromY=from.y,toX=Mathf.Lerp(track.xMin,track.xMax,value),toY=track.center.y,frames=20});}
 static async Task Way(float x,float z){await Input("navigate-point",new{x,z,seconds=75,tolerance=.18f},"Explore");}
 static Interactable Target(string id)=>s.objects.Single(t=>t&&t.stableId==id);
 static async Task Stand(string id){var t=Target(id);Need(t.standPoint,"No authored stand point: "+id);await Way(t.standPoint.position.x,t.standPoint.position.z);}
 static async Task Aim(Vector3 target)
 {
  Need(s.Phase==InputPhase.Explore,"Aim requires Explore.");Vector3 delta=target-s.player.transform.position;float yaw=Mathf.Atan2(delta.x,delta.z)*Mathf.Rad2Deg,gain=s.orbit.sensitivity*GamePreferences.LookSensitivity;
  await Input("mouse-delta",new{dx=Mathf.DeltaAngle(s.orbit.yaw,yaw)/gain,dy=(20-s.orbit.pitch)/(gain*(GamePreferences.InvertLookY?1:-1))},"Explore");await Wait(.5f);
 }
 static async Task Open(string id,string phase)
 {
  var target=Target(id);await Aim(target.Focus);Need(target.AvailableFrom(s.player.transform,s.outputCamera.transform),"Target unavailable: "+id);Need(s.view.IsInteractionFocusNear(target.Focus,.04f),"Visible E prompt selected another target instead of "+id);await Key("E",phase);
  if(phase=="Inspect")Need(s.view.heading.text==target.title,"E selected the wrong target instead of "+id);
 }
 static async Task Capture(string name)
 {
  string file=Path.Combine(folder,actions.Count.ToString("0000")+"-"+name+".png");AcceptanceRun.CapturePendingUntilFrame=Time.frameCount+12;ScreenCapture.CaptureScreenshot(file);await Input("wait",new{frames=6});
  DateTime end=DateTime.UtcNow.AddSeconds(8);while((!File.Exists(file)||new FileInfo(file).Length==0)&&DateTime.UtcNow<end)await Input("wait",new{frames=3});
  Need(File.Exists(file)&&new FileInfo(file).Length>0,"Screenshot missing: "+file);actions.Add(new{screenshot=file,state=State(),source="Actual standalone composited game frame"});
 }
 static async Task CaptureRoom(string expected,string name){var room=s.chapter.RoomAt(s.player.transform.position);Need(room!=null,"No room at actual position.");roomImages.Add(room.id);actions.Add(new{expectedRoom=expected,actualRoom=room.id,room.displayName});await Capture(name);}
 static async Task Fresh()
 {
  Need(s.Phase==InputPhase.Title,"Isolated process must start at title.");await Click("开始新的记录","Opening");await Click("继续","Opening");await Click("继续","Opening");await Click("开始调查","Explore");
  Once("opening_refusal");Once("field:sequence");Mission(1,"handwritten_derivation");await CaptureRoom("office","office-new-mission-hud");
 }
 static void RememberTaskPose(){operationPosition=s.player.transform.position;operationYaw=s.orbit.yaw;operationPitch=s.orbit.pitch;}
 static async Task BeginTask(string id,FieldTaskKind kind)
 {
  await Aim(Target(id).Focus);Need(Target(id).AvailableFrom(s.player.transform,s.outputCamera.transform),"Task unavailable: "+id);Need(s.view.IsInteractionFocusNear(Target(id).Focus,.04f),"Task target is not selected by the visible prompt: "+id);RememberTaskPose();
  await Key("E","Action");await Wait(.7f);Need(s.TaskOn&&TaskView.Kind==kind,"Wrong physical task: "+kind);CheckTaskCamera(kind);await Capture("task-"+kind+"-first-person");
 }
 static void CheckTaskCamera(FieldTaskKind kind)
 {
  Need(s.orbit.InTaskView,"Task camera missing.");Need(Vector3.Distance(s.player.transform.position,operationPosition)<.035f,"Task moved player root.");
  float eye=(kind==FieldTaskKind.Manuscript||kind==FieldTaskKind.Signature||kind==FieldTaskKind.InstallSensor)?1.43f:1.57f;
  Need(Vector3.Distance(s.outputCamera.transform.position,operationPosition+Vector3.up*eye)<.19f,"Camera did not reach player eye position.");
 }
 static async Task TaskFinished(int mission,string eventId,int time,int samples)
 {
  await Wait(.55f);Need(!s.TaskOn&&!s.orbit.InTaskView&&s.Phase==InputPhase.Explore,"Task did not restore exploration.");Need(Vector3.Distance(s.player.transform.position,operationPosition)<.035f,"Task completion moved player root.");
  Need(Mathf.Abs(Mathf.DeltaAngle(s.orbit.yaw,operationYaw))<.15f&&Mathf.Abs(s.orbit.pitch-operationPitch)<.15f,"Task pointer movement altered exploration yaw/pitch.");
  Mission(mission);if(eventId!=null)Once(eventId);Resources(time,samples,eventId??"task");actions.Add(new{assertion="Task committed once with exact resource delta, restored camera and unchanged player root",eventId,state=State()});
 }
 static async Task Office()
 {
  await Stand("handwritten_derivation");await Aim(Target("handwritten_derivation").Focus);int time=s.Model.State.TimeSlots,samples=s.Model.State.Samples;string before=Domain();
  await BeginTask("handwritten_derivation",FieldTaskKind.Manuscript);Vector2 from=Box(Control("DragPiece")).center;Rect surface=Box(Control("TaskSurface"));
  await Input("drag",new{fromX=from.x,fromY=from.y,toX=surface.center.x,toY=surface.yMax-surface.height*.12f,frames=16});
  Need(s.TaskOn&&Domain()==before,"Wrong manuscript drop committed state.");await ClickControl("CancelButton");await Wait(.55f);
  Need(!s.TaskOn&&s.Phase==InputPhase.Explore&&!s.orbit.InTaskView&&Domain()==before,"Pointer cancellation did not restore unmodified task.");Mission(1);
  await BeginTask("handwritten_derivation",FieldTaskKind.Manuscript);await Key("Escape","Explore");Need(Domain()==before&&!s.TaskOn,"Escape cancellation committed state.");
  await Key("Escape","Pause");await Capture("cancelled-task-then-pause");await Click("继续","Explore");await Key("Tab","Journal");await Click("返回","Explore");
  await BeginTask("handwritten_derivation",FieldTaskKind.Manuscript);await Drag("DragPiece","DropSocket");await TaskFinished(2,"minus_sign_corrected",time,samples);await Capture("office-corrected-next-step");
  await Way(4,0);await Way(0,0);await CaptureRoom("corridor","corridor-service-spine");await Sprint();
  await Way(0,0);await Way(-3,0);await Stand("calibration_station");await Aim(Target("calibration_station").Focus);before=Domain();await Open("calibration_station","Explore");
  Need(Domain()==before&&!s.TaskOn,"Out-of-order calibration changed domain.");Need(s.view.toast.text.Contains(s.CurrentMission.Title),"Early target rejection did not explain the current task.");Mission(2);await Capture("early-calibration-rejected");
  if(mode=="ScifiOffice"){await Way(-3,0);await Way(0,0);await Way(4,0);await Aim(Target("handwritten_derivation").Focus);await Key("Escape","Pause");await Click("保存检查点","Pause");await Capture("office-isolated-checkpoint");}
 }
 static async Task Sprint()
 {
  await Way(0,-3.1f);await Aim(new Vector3(0,1,9));var walk=await Input("hold",new{key="W",seconds=2.4f,settleMotion=true},"Explore");
  float walkPeak=walk["samples"].Select(x=>(float?)x["actualSpeed"]??0).DefaultIfEmpty(0).Max();
  await Way(0,-3.1f);await Aim(new Vector3(0,1,9));var run=await Input("hold",new{keys=new[]{"W","LeftShift"},seconds=2.4f,settleMotion=true},"Explore");
  float runPeak=run["samples"].Select(x=>(float?)x["actualSpeed"]??0).DefaultIfEmpty(0).Max();
  Need(walkPeak>=1.2f&&walkPeak<=1.6f,"Walking did not reach the expected measured 1.2 to 1.6 m/s range after normal turning and acceleration.");Need(runPeak>2.8f&&runPeak>walkPeak+.7f,"Shift did not produce measured speed >2.8 m/s and faster than walking.");Need(s.player.ActualPlanarSpeed<.03f,"Released movement did not settle.");
  actions.Add(new{assertion="Actual controller speed under 2.4s W vs 2.4s Shift+W; each includes natural turn and acceleration",walkPeak,runPeak});await Capture("corridor-sprint-release");
 }
 static async Task Laboratory()
 {
  await Way(-3,0);await Way(0,0);await Way(0,7.2f);await Way(-2.4f,7.2f);await CaptureRoom("laboratory","laboratory-entrance");
  await Open("assistant","Dialogue");await Capture("assistant-work-order");int time=s.Model.State.TimeSlots,samples=s.Model.State.Samples;
  await Click("接过 S-17 复验工作单","Explore");Mission(3,"sensor_rack");Once("field:briefing");Once("assistant_credit");Resources(time,samples,"briefing");
  await Stand("sensor_rack");await BeginTask("sensor_rack",FieldTaskKind.TakeSensor);string before=Domain();await Hold(.25f);Need(Domain()==before&&s.TaskOn,"Sensor taken without opening latch.");
  await ClickControl("LatchPad");await Hold(1.45f);await TaskFinished(4,"sensor_taken",time,samples);Need(s.Model.State.SensorLocation==SensorPosition.Carried,"Sensor not carried.");
  await Way(-6.7f,7.2f);await Way(-5.6f,4.25f);await Way(-5.6f,2.8f);await Stand("calibration_station");await CaptureRoom("control","control-calibration-power");
  await BeginTask("calibration_station",FieldTaskKind.Calibration);before=Domain();await Hold(.85f);Need(Domain()==before&&!s.Model.State.Calibrated&&s.TaskOn,"Uncorrected +0.02 reading was accepted.");
  await Dial(.3f);await Capture("calibration-zero-before-commit");await Key("Escape","Explore");Need(Domain()==before,"Cancelling zeroed calibration spent resources.");
  if(mode=="ScifiC")
  {
   await BeginTask("calibration_station",FieldTaskKind.Calibration);await HoldControl("DisclosePad",1.5f);await TaskFinished(5,"error_disclosed",time,samples);
   Need(!s.Model.State.Calibrated&&s.Model.State.ErrorDisclosed&&!s.Model.HasEvent("sensor_calibrated"),"Disclosing the known bias was incorrectly treated as calibration.");
  }
  else{await BeginTask("calibration_station",FieldTaskKind.Calibration);await Dial(.3f);await Hold(1.5f);time--;await TaskFinished(5,"sensor_calibrated",time,samples);}
  await Stand("backup_power");await BeginTask("backup_power",FieldTaskKind.Power);before=Domain();await ClickControl("PowerSwitch3");Need(Domain()==before&&!s.Model.State.PowerOn,"Wrong power switch order connected load.");
  await ClickControl("PowerSwitch1");await ClickControl("PowerSwitch2");await Hold(1.5f);await TaskFinished(6,"power_on",time,samples);
  await Way(-5.6f,2.8f);await Way(-5.6f,4.25f);await Way(-6.7f,7.2f);await Stand("experiment_bench");await BeginTask("experiment_bench",FieldTaskKind.InstallSensor);before=Domain();
  await Drag("DragPiece","DropSocket");Need(Domain()==before&&s.TaskOn,"Installation committed before locking.");await Hold(1.4f);await TaskFinished(7,"sensor_installed",time,samples);
  bool biasedReservation=mode=="ScifiC";
  await ConfigureScan(biasedReservation);before=Domain();await BeginScan();await Dial(.15f);await Hold(1.1f);Need(Domain()==before&&s.Model.State.Experiments.Count==0,"Partial scan committed experiment.");
  await Key("Escape","Explore");Need(Domain()==before,"Cancelling partial scan spent resources.");await ConfigureScan(biasedReservation);await BeginScan();await CompleteScans();time-=biasedReservation?3:2;samples-=2;
  await TaskFinished(8,null,time,samples);Need(s.Model.State.Experiments.Count==1,"Completed scan did not create exactly one record.");
  if(biasedReservation)CheckBiasedRecords(1);
  else Need(s.Model.State.Experiments[0].SupportsLimitedClaim,"Calibrated repeated scan did not create one limited-range record.");
  Once("experiment:"+s.Model.State.Experiments[0].Id);string original=JsonConvert.SerializeObject(s.Model.State.Experiments[0]);await Capture("laboratory-repeated-scan-committed");
  if(mode=="ScifiB")
  {
   await ConfigureScan();await BeginScan();await CompleteScans();time-=2;samples-=2;await TaskFinished(8,null,time,samples);Need(s.Model.State.Experiments.Count==2,"Second normal scan did not create one new record.");
   Need(JsonConvert.SerializeObject(s.Model.State.Experiments[0])==original,"Later scan overwrote prior record.");await ConfigureScan();before=Domain();await Click("确认配置并运行","Experiment");
   Need(!s.TaskOn&&Domain()==before,"Insufficient resources began or charged a third scan.");Need(s.view.toast.text.Contains("资源不足"),"Insufficient-resource rejection has no player-facing explanation.");await Capture("insufficient-resources-no-task");await Click("返回","Explore");
  }
  if(biasedReservation)
  {
   await ConfigureScan(true);await BeginScan();await CompleteScans();time-=3;samples-=2;await TaskFinished(8,null,time,samples);
   Resources(0,0,"two extended repeated scans naturally exhausted the initial budget");CheckBiasedRecords(2);
   Need(JsonConvert.SerializeObject(s.Model.State.Experiments[0])==original,"Second biased scan rewrote the original record.");
   foreach(var record in s.Model.State.Experiments)Once("experiment:"+record.Id);
   await Capture("c-biased-scans-resources-exhausted");await ExhaustedCalibration();
  }
 }
 static void CheckBiasedRecords(int count)
 {
  Need(!s.Model.State.Calibrated&&s.Model.State.ErrorDisclosed&&s.Model.State.Experiments.Count==count,"Reservation bias state or record count is wrong.");
  Need(s.Model.State.Experiments.All(r=>r.Range==TestRange.Extended&&r.Sampling==SamplingPlan.Repeated&&r.Repeats==3&&!r.WasCalibrated&&r.ErrorWasDisclosed&&r.ResidualBiasBasisPoints==200&&!r.SupportsLimitedClaim),"A disclosed uncalibrated extended scan lost its original +0.02 limitation or gained limited-claim eligibility.");
 }
 static async Task ExhaustedCalibration()
 {
  await Way(-6.7f,7.2f);await Way(-5.6f,4.25f);await Way(-5.6f,2.8f);await Stand("calibration_station");
  string before=Domain();Vector3 root=s.player.transform.position;string records=JsonConvert.SerializeObject(s.Model.State.Experiments);
  for(int attempt=0;attempt<2;attempt++)
  {
   await Open("calibration_station","Inspect");await Click("设置校准修正量","Experiment");
   Need(!s.TaskOn&&!s.orbit.InTaskView&&Domain()==before,"Zero-time calibration entered a first-person task or changed state.");
   Need(s.view.heading.text=="校准需要 1 个研究时段"&&s.view.body.text.Contains("当前剩余 0 个研究时段"),"Missing explicit zero-time calibration explanation.");
   Need(Vector3.Distance(root,s.player.transform.position)<.035f,"Rejected calibration moved the controller.");
   await Capture("c-no-time-calibration-menu-"+attempt);await Click("记录 +0.02 偏差（免费）","Inspect");
   Resources(0,0,"free repeated bias disclosure");CheckBiasedRecords(2);Once("error_disclosed");
   Need(!s.TaskOn&&!s.orbit.InTaskView&&Domain()==before&&JsonConvert.SerializeObject(s.Model.State.Experiments)==records,"Free bias disclosure charged resources or rewrote prior evidence.");
   await Capture("c-free-disclosure-idempotent-"+attempt);await Click("返回调查","Explore");Mission(8,"raw_logs");
  }
  actions.Add(new{assertion="Two normal Extended/Repeated scans spent 6 time slots and 4 samples; zero-time calibration rejected before first-person mode; free disclosure twice is idempotent; both old residual biases remain +200 basis points",state=State(),records=s.Model.State.Experiments.ToArray()});
  // Rejoin the existing archive departure at the lab via its clear interior doorway.
  await Way(-5.6f,2.8f);await Way(-5.6f,4.25f);await Way(-6.7f,7.2f);
 }
 static async Task ConfigureScan(bool extended=false)
 {
  string rangeLabel=extended?"范围：扩展区间 286—308 K":"范围：核心区间 292—302 K";
  await Open("experiment_bench","Experiment");if(!s.view.body.text.Contains(rangeLabel))await Click("切换测试范围","Experiment");if(!s.view.body.text.Contains("采样：重复扫描（3次）"))await Click("切换采样安排","Experiment");
  Need(s.view.body.text.Contains(rangeLabel)&&s.view.body.text.Contains("采样：重复扫描（3次）"),"Visible scan configuration is not the selected range / Repeated.");
 }
 static async Task BeginScan(){RememberTaskPose();await Click("确认配置并运行","Action");await Wait(.7f);Need(s.TaskOn&&TaskView.Kind==FieldTaskKind.Sample,"Scan task missing.");CheckTaskCamera(FieldTaskKind.Sample);await Capture("task-Sample-first-person");}
 static async Task CompleteScans(){foreach(float dial in new[]{.15f,.5f,.85f}){Need(s.TaskOn,"Scan ended before final readout.");await Dial(dial);await Hold(1.15f);}}
 static async Task Archive()
 {
  // Chen Lan patrols (-3.7,7.1) to (-3.9,8.2), pausing beside the player.
  // Reuse the already-traversed lab/control interior doorway at x=-5.6,
  // then the control-room corridor door at z=0; this avoids the entire patrol corridor.
  // These remain ordinary keyboard destinations; collision and arrival thresholds are unchanged.
  await Way(-6.7f,7.2f);await Way(-5.6f,4.25f);await Way(-5.6f,2.8f);await Way(-3,0);await Way(0,0);
  await Way(0,-7.2f);await Way(-3,-7.2f);await CaptureRoom("archive","archive-records-source-table");await Stand("raw_logs");
  int time=s.Model.State.TimeSlots,samples=s.Model.State.Samples;await BeginTask("raw_logs",FieldTaskKind.Archive);await Drag("DragPiece","DropSocket");await Hold(1.4f);await TaskFinished(9,"raw_logs_preserved",time,samples);
  Need(s.Model.HasEvidence("observed_fit"),"Logs did not expose their existing evidence.");await Stand("independent_replication");await BeginTask("independent_replication",FieldTaskKind.Source);await Drag("DragPiece","DropSocket");await TaskFinished(10,"inspect:independent_replication",time,samples);
  await Way(-3.1f,-7.2f);await Way(-3.1f,-4.65f);await Stand("boundary_plot");await BeginTask("boundary_plot",FieldTaskKind.Boundary);await Drag("DragPiece","DropSocket");await TaskFinished(11,"field:boundary",time,samples);Need(s.Model.HasEvidence("boundary_limit"),"Interval did not retain boundary evidence.");
 }
 static async Task<JObject> Report(string op,object args){var output=JObject.FromObject(await AcceptanceReportDriver.Run(op,JsonConvert.SerializeObject(args)));actions.Add(new{reportOperation=op,args,output});Need(op=="snapshot"||(string)output["result"]=="passed","Report UI failed: "+output);return output;}
 static async Task Meeting(string route)
 {
  await Way(-3.1f,-4.65f);await Way(-3.1f,-7.2f);await Way(0,-7.2f);await Way(0,7.2f);await Way(2.7f,7.2f);await CaptureRoom("meeting","meeting-arrival");await Way(3.6f,9.2f);await Stand("draft_projection");
  await Open("draft_projection","Inspect");await Click("整理报告并送入会议投影","Report");Need(board.AllowSubmission&&!board.AllowFinish,"Projection context permits early ending.");
  await Report("scenario",new{route,overclaim=true,submit=true});Mission(12,"review_terminal");await Report("click-label",new{label="关闭工作台"});Need(s.Phase==InputPhase.Explore,"Report close did not restore Explore.");
  string[] lines=s.chapter.projectionText.text.Split('\n');var draft=s.Model.State.Draft;
  Need(lines.Length==7&&lines[0]=="报告第"+s.Model.State.ReportRevision+"版","Projection does not show current seven-line report.");
  Need(lines[3]=="支持："+draft.Placements.Count(p=>p.Slot==ReportSlot.Support)+"份"&&lines[4]=="限制："+draft.Placements.Count(p=>p.Slot==ReportSlot.Limitations)+"份","Projection counts differ from report cards.");await Capture("projection-current-"+route);
  await Stand("review_terminal");await Way(8.3f,6);await Stand("signing_table");string before=Domain();await Open("signing_table","Explore");Need(Domain()==before&&!s.TaskOn,"Signing bypassed current-version review.");Need(s.view.toast.text.Contains(s.CurrentMission.Title),"Early signing rejection did not explain the required review.");
  await Stand("review_terminal");await BeginTask("review_terminal",FieldTaskKind.Review);int time=s.Model.State.TimeSlots,samples=s.Model.State.Samples,revision=s.Model.State.ReportRevision;
  await Drag("DragPiece","DropSocket");await Hold(1.4f);await TaskFinished(13,"field:review:"+revision,time,samples);
  await Open("review_terminal","Inspect");await Click("核对或重新提交报告","Report");await Report("choose-responsibility",new{value=route=="C"?"verified_delegation":"reserve"});
  Need(s.Model.State.SubmittedReportRevision==-1&&s.chapter.projectionText.text==ChapterFlow.ProjectionPendingText,"Draft edit left stale submission visible.");Mission(11);
  await Report("choose-responsibility",new{value=route=="A"?"verified_delegation":route=="B"?"limited_verification":"reserve"});await Report("click-label",new{label="正式提交报告"});Mission(12);await Report("click-label",new{label="关闭工作台"});
  await BeginTask("review_terminal",FieldTaskKind.Review);await Drag("DragPiece","DropSocket");await Hold(1.4f);await TaskFinished(13,"field:review:"+s.Model.State.ReportRevision,time,samples);
  await Way(8.3f,6);await Stand("signing_table");await SigningReport();string decision=route=="A"?"委托式署名":route=="B"?"有限范围签名":"保留意见";
  ChapterOutcome expected=route=="A"?ChapterOutcome.DelegatedSignature:route=="B"?ChapterOutcome.LimitedSignature:ChapterOutcome.Reserved;
  await Report("click-label",new{label=decision});await Report("click-label",new{label="返回报告，暂不决定"});Need(s.Model.State.Outcome==ChapterOutcome.None,"Cancelled final confirmation committed outcome.");
  await Report("click-label",new{label=decision});RememberTaskPose();await Report("click-label",new{label="确认"+ChapterCatalog.OutcomeTitle(expected)});
  if(route=="C")
  {
   Need(s.Model.State.Outcome==expected&&!s.TaskOn&&!s.orbit.InTaskView,"Reservation performed signature task.");Need(s.chapter.signatureText.text.Contains("签名：________________"),"Reservation filled paper signature.");
   Resources(0,0,"reservation ending keeps exhausted budget");CheckBiasedRecords(2);
  }
  else
  {
   await Wait(.7f);Need(s.TaskOn&&TaskView.Kind==FieldTaskKind.Signature&&s.Model.State.Outcome==ChapterOutcome.None,"Signature committed before physical input.");CheckTaskCamera(FieldTaskKind.Signature);before=Domain();Rect line=Box(Control("SignatureLine"));
   await Input("drag",new{fromX=line.xMin+line.width*.07f,fromY=line.center.y,toX=line.center.x,toY=line.center.y,frames=18});Need(s.TaskOn&&s.Model.State.Outcome==ChapterOutcome.None,"Partial stroke committed ending.");await Capture("signature-partial-uncommitted");
   await Key("Escape","Explore");Need(Domain()==before,"Cancelling signature committed result.");await SigningReport();await Report("click-label",new{label=decision});RememberTaskPose();
   await Report("click-label",new{label="确认"+ChapterCatalog.OutcomeTitle(expected)});await Wait(.7f);CheckTaskCamera(FieldTaskKind.Signature);line=Box(Control("SignatureLine"));await Capture("signature-before-full-stroke");
   await Input("drag",new{fromX=line.xMin+line.width*.07f,fromY=line.center.y,toX=line.xMax-line.width*.06f,toY=line.center.y,frames=60});await Wait(.3f);
   Need(s.Model.State.Outcome==expected&&!s.TaskOn,"Complete signature did not commit selected ending.");Need(Vector3.Distance(s.player.transform.position,operationPosition)<.035f,"Signature moved player root.");
  }
  Once("chapter_outcome");Resources(time,samples,"final decision");await Capture("ending-"+route+"-first-page");await Click("继续","Ending");await Click("继续","Ending");await Click("查看本次分支回顾","Ending");
  foreach(string item in s.Model.BranchReview())Need(s.view.body.text.Contains(item),"Ending omitted a committed operation.");await Capture("ending-"+route+"-actual-branch-review");
 }
 static async Task SigningReport(){await Open("signing_table","Inspect");await Click("核对报告，决定是否署名","Report");Need(board.AllowFinish,"Reviewed signing table cannot finish.");}
}
