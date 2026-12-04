// External route checks. Must be invoked inside ChapterInputIsolation.Run; every mutation is a real input event.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using SecondPerson;
using SecondPerson.UnityRuntime;
internal static class AcceptanceRoutes
{
 static LabSession s;static ReportWorkbench board;
 static List<object> actions;static string folder;static DateTime started;
 public static object Describe(){return new{operations=new[]{"Office","A","B","CPrepare","CFinish","CResumeVerify"},requires="Explicit standalone acceptance profiles; engine virtual input only"};}
 static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
 public static async Task<object> Run(string operation)
 {
  AcceptanceRun.RequireEnabled();Need(Application.isPlaying,"Player session required.");s=UnityEngine.Object.FindFirstObjectByType<LabSession>();Need(s&&s.chapter,"Full chapter required.");board=s.chapter.workbench;

  actions=new List<object>();started=DateTime.UtcNow;
  folder=AcceptanceRun.RunDirectory;Directory.CreateDirectory(folder);
  object before=State();string result="failed",failure=null;
  try
  {
   if(operation=="Office")await Office();else if(operation=="B")await RouteB();else if(operation=="A")await RouteA();else if(operation=="CPrepare")await PrepareC();else if(operation=="CFinish")await FinishC();else if(operation=="CResumeVerify")await FinishC(false);else throw new ArgumentException("Office, A, B, CPrepare, CFinish or CResumeVerify required.");
   result="passed_engine_virtual_input_segment";
  }
  catch(Exception e){failure=e.ToString();try{await Capture("FAILED-actual-state");}catch(Exception screenshot){actions.Add(new{captureFailure=screenshot.ToString()});}}
  string evidence=Path.Combine(folder,"result.json");File.WriteAllText(evidence,JsonConvert.SerializeObject(new{result,failure,operation,
   startedUtc=started.ToString("O"),finishedUtc=DateTime.UtcNow.ToString("O"),scope="Engine virtual Keyboard/Mouse events through existing InputSystem, UI and gameplay under explicit local acceptance device isolation. Not native Windows input verification. No Model/Phase/position/cinematic writes or gameplay callback invocation.",
   before,after=State(),actions},Formatting.Indented));
  if(failure!=null)throw new InvalidOperationException("Route segment failed; evidence="+evidence+"\n"+failure);
  return new{result,evidence,after=State(),actions=actions.Count};
 }
 static object State(){var g=s.Model.State;return new{frame=Time.frameCount,utc=DateTime.UtcNow.ToString("O"),phase=s.Phase.ToString(),focused=Application.isFocused,
  position=s.player.transform.position.ToString("F4"),yaw=s.orbit.yaw,pitch=s.orbit.pitch,camera=s.outputCamera.transform.position.ToString("F4"),
  timeSlots=g.TimeSlots,samples=g.Samples,evidence=g.Evidence.ToArray(),outcome=g.Outcome.ToString(),reportRevision=g.ReportRevision,submitted=g.SubmittedReportRevision,
  title=s.view.heading.text,body=s.view.body.text,eventIds=g.Events.Select(e=>e.Id).ToArray()};}
 static async Task<JObject> Input(string op,object args,string expect=null)
 {
  object before=State();JObject output=JObject.FromObject(await AcceptanceInputDriver.Run(op,JsonConvert.SerializeObject(args)));
  actions.Add(new{operation=op,arguments=args,before,after=State(),input=output});string outcome=(string)output["outcome"];
  Need(op=="snapshot"||outcome=="completed"||outcome=="arrived",op+" did not complete: "+outcome);
  if(expect!=null)Need(s.Phase.ToString()==expect,"Expected "+expect+" after "+op+", actual "+s.Phase);
  return output;
 }
 static async Task<JObject> Report(string op,object args)
 {
  JObject output=JObject.FromObject(await AcceptanceReportDriver.Run(op,JsonConvert.SerializeObject(args)));actions.Add(new{reportOperation=op,arguments=args,output});
  Need(op=="snapshot"||(string)output["result"]=="passed","Report operation failed: "+output);return output;
 }
 static string Label(Button b){var t=b.GetComponentInChildren<TMP_Text>(true);return t?t.text:b.name;}
 static Rect Box(RectTransform r){Vector3[] c=new Vector3[4];r.GetWorldCorners(c);Canvas cv=r.GetComponentInParent<Canvas>();Camera camera=cv&&cv.renderMode!=RenderMode.ScreenSpaceOverlay?cv.worldCamera:null;Vector2 a=RectTransformUtility.WorldToScreenPoint(camera,c[0]),b=RectTransformUtility.WorldToScreenPoint(camera,c[2]);return Rect.MinMaxRect(a.x,a.y,b.x,b.y);}
 static async Task Click(string label,string expect=null)
 {
  for(int tries=0;tries<30;tries++)
  {
   Button[] found=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(b=>b.gameObject.activeInHierarchy&&b.interactable&&Label(b)==label).ToArray();
   Need(found.Length==1,"Expected one visible-action button named "+label+"; found "+found.Length);
   RectTransform rect=(RectTransform)found[0].transform;Rect box=Box(rect);ScrollRect scroll=rect.GetComponentInParent<ScrollRect>();
   if(new Rect(0,0,Screen.width,Screen.height).Contains(box.center)&&(!scroll||!scroll.viewport||Box(scroll.viewport).Contains(box.center)))
   {await Input("click-label",new{label},expect);return;}
   Need(scroll&&scroll.viewport,"Button is offscreen with no scroll area: "+label);Rect view=Box(scroll.viewport);
   await Input("scroll",new{x=view.center.x,y=view.center.y,dx=0,dy=box.center.y<view.yMin?-120:120});
  }
  throw new InvalidOperationException("Could not scroll to button "+label);
 }
 static async Task Key(string key,string phase=null){await Input("key",new{key,frames=3,settleFrames=8},phase);}
 static async Task Way(float x,float z){await Input("navigate-point",new{x,z,seconds=60,tolerance=.18f},"Explore");}
 static async Task Aim(Vector3 target,float yawOffset=0)
 {
  Need(s.Phase==InputPhase.Explore,"Aim requires normal exploration.");Vector3 d=target-s.player.transform.position;float yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg+yawOffset;
  float gain=s.orbit.sensitivity*GamePreferences.LookSensitivity;await Input("mouse-delta",new{dx=Mathf.DeltaAngle(s.orbit.yaw,yaw)/gain,dy=(20-s.orbit.pitch)/(gain*(GamePreferences.InvertLookY?1:-1))},"Explore");await Input("wait",new{seconds=.5f},"Explore");
 }
 static async Task Inspect(string id,string phase="Inspect")
 {
  Interactable target=s.objects.Single(o=>o&&o.stableId==id);await Aim(target.Focus);
  Need(target.AvailableFrom(s.player.transform,s.outputCamera.transform),"Normal target is unavailable: "+id);
  await Key("E",phase);
  if(phase=="Inspect")Need(s.view.heading.text==target.title,"E selected a different nearby object; expected "+id+", actual "+s.view.heading.text);
 }
 static async Task Capture(string name)
 {
  if(s.Phase==InputPhase.Dialogue)await Input("wait",new{seconds=1.5f},"Dialogue");
  string file=Path.Combine(folder,actions.Count.ToString("000")+"-"+name+".png");AcceptanceRun.CapturePendingUntilFrame=Time.frameCount+12;ScreenCapture.CaptureScreenshot(file);await Input("wait",new{frames=6});
  DateTime end=DateTime.UtcNow.AddSeconds(8);while((!File.Exists(file)||new FileInfo(file).Length==0)&&DateTime.UtcNow<end)await Input("wait",new{frames=3});
  Need(File.Exists(file)&&new FileInfo(file).Length>0,"Screenshot not written: "+file);actions.Add(new{screenshot=file,state=State(),source="actual Windows Player composited frame"});
 }
 static async Task Fresh()
 {
  if(s.Phase==InputPhase.Explore)await Key("Escape","Pause");
  if(s.Phase==InputPhase.Ending&&!UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(b=>b.gameObject.activeInHierarchy&&Label(b)=="返回标题"))await Click("转到本次记录","Ending");
  if(s.Phase!=InputPhase.Title)await Click("返回标题","Title");
  await Click("开始新的记录","Opening");await Click("继续","Opening");await Click("继续","Opening");await Click("开始调查","Explore");
  Need(s.Model.State.Outcome==ChapterOutcome.None&&s.Model.State.Events.Count(e=>e.Id=="opening_refusal")==1,"Fresh normal opening not recorded exactly once.");
 }
 static async Task RouteA()
 {
  await Fresh();actions.Add(new{nativeCapture=await AcceptanceSettings.SetCaptureQuality1080Native()});
  await Way(4.0f,0f);await Way(4.0f,2.0f);await Way(4.7f,2.0f);await Aim(s.objects.Single(o=>o&&o.stableId=="director").Focus);await Capture("director-normal-close-view");
  await Inspect("director","Dialogue");Need(s.view.eyebrow.text.Contains("沈衡"),"Wrong NPC dialogue.");await Capture("director-dialogue");
  await Click("核对当前资源与后续安排","Dialogue");await Capture("director-resource-arrangement");await Click("结束交流","Explore");
  await Way(4.0f,2.0f);await Way(4.0f,0f);await Way(0,0);await ArchiveEntrance();
  await Way(-3.25f,-8.4f);await Inspect("raw_logs");await Capture("archive-raw-log");await Click("返回","Explore");
  await Way(-5.12f,-7.14f);await Inspect("independent_replication");await Capture("independent-replication");await Click("返回","Explore");
  await Way(-3.1f,-7.2f);await Way(-3.1f,-4.65f);await Way(-5.8f,-4.61f);await Aim(new Vector3(-5.8f,1.55f,-3.82f));await Capture("boundary-board-normal-view");
  await Inspect("boundary_plot");await Click("返回","Explore");
  Need(s.Model.HasEvidence("observed_fit")&&s.Model.HasEvidence("independent_replication")&&s.Model.HasEvidence("boundary_limit"),"A evidence not acquired through normal hotspots.");
  await Way(-3.1f,-4.65f);await Way(-3.1f,-7.2f);await Way(0,-7.2f);await Meeting("A");
 }
 static async Task ArchiveEntrance()
 {
  await Way(0,-7.2f);await Way(-3,-7.2f);await Aim(new Vector3(-5.7f,1,-6.8f));await Capture("archive-room-shelves-and-table");
 }
 static async Task Meeting(string route)
 {
  await Way(0,7.2f);await Way(2.7f,7.2f);await Aim(new Vector3(5.9f,1.1f,7.3f));await Capture("meeting-room-table-and-people");
  await Way(3.6f,9.2f);await Way(5.7f,9.2f);await Aim(new Vector3(5.7f,1.45f,10.5f));await Capture("projection-world-before-report");
  await Inspect("draft_projection");await Click("整理报告并送入会议投影","Report");Need(board.AllowSubmission,"Physical projection did not allow submission.");
  await Report("scenario",new{route,overclaim=true,submit=true});
  int submittedBefore=s.Model.State.SubmittedReportRevision;
  await Report("choose-responsibility",new{value=route=="C"?"verified_delegation":"reserve"});
  Need(s.Model.State.SubmittedReportRevision==-1&&s.Model.State.ReportRevision>submittedBefore,"Draft edit did not invalidate the current submission.");
  Need(s.chapter.projectionText.text==ChapterFlow.ProjectionPendingText,"World projection presented the old submission as current after a draft edit.");
  await Capture("draft-change-requires-resubmission");
  await Report("choose-responsibility",new{value=route=="A"?"verified_delegation":route=="B"?"limited_verification":"reserve"});
  await Report("click-label",new{label="正式提交报告"});
  Need(s.Model.State.SubmittedReportRevision==s.Model.State.ReportRevision&&s.Model.State.ReportRevision>submittedBefore,"Explicit resubmission did not publish the revised report.");
  await Report("click-label",new{label="关闭工作台"});Need(s.Phase==InputPhase.Explore,"Closing physical workbench did not restore exploration.");
  string projection=s.chapter.projectionText.text;string[] lines=projection.Split('\n');var draft=s.Model.State.Draft;
  Need(lines.Length==7&&lines[0]=="报告第"+s.Model.State.ReportRevision+"版","Projection revision or seven-line layout differs from submitted report.");
  Need(lines[3]=="支持："+draft.Placements.Count(p=>p.Slot==ReportSlot.Support)+"份"&&lines[4]=="限制："+draft.Placements.Count(p=>p.Slot==ReportSlot.Limitations)+"份","Projection evidence counts differ from submitted cards.");
  ClaimScope expectedClaim=route=="A"?ClaimScope.VerifiedResult:route=="B"?ClaimScope.LimitedRange:ClaimScope.Reservation;
  Need(draft.Claim==expectedClaim,"Actual report claim differs from route selected through UI.");
  Need(lines[1]==(draft.Claim==ClaimScope.VerifiedResult?"主张：已验证范围可靠":draft.Claim==ClaimScope.LimitedRange?"主张：仅本轮验证范围":"主张：明确保留意见")&&lines[2]==(draft.Claim==ClaimScope.VerifiedResult?"推导：由系统提供":draft.Claim==ClaimScope.LimitedRange?"依据：校准后重复实验":"决定：延后个人署名"),"Projection claim or scope differs from actual draft.");
  Need(draft.Responsibility==(route=="A"?"verified_delegation":route=="B"?"limited_verification":"reserve"),"Actual responsibility differs from route selected through UI.");
  Need(lines[5]==(draft.Responsibility=="verified_delegation"?"责任：实证核查·委托披露":draft.Responsibility=="limited_verification"?"责任：仅限本轮范围":"责任：保存原始材料")&&lines[6]=="全文：评审终端","Projection responsibility or full report entry differs from submitted report.");
  await Way(4.0f,8.9f);await Aim(new Vector3(5.7f,1.45f,10.5f),-30f);
  await Capture("projection-world-after-report");actions.Add(new{worldMatrix=await AcceptanceSettings.CaptureWorldMatrix(route+"-projection")});
  await Way(8,8.4f);await Inspect("review_terminal");await Click("查看评审对当前报告的质询","Dialogue");
  Need(s.view.body.text.Contains("当前正式报告")&&s.view.body.text.Contains(ChapterCatalog.ClaimTitle(s.Model.State.Draft.Claim)),"Reviewer did not quote actual current report.");
  await Capture("actual-report-review");await Click("返回调查","Explore");
  actions.Add(new{nativeSigningCapture=await AcceptanceSettings.SetCaptureQuality1080Native()});await Way(8.3f,6.0f);await Way(6.82f,6.65f);await Inspect("signing_table");await Click("核对报告，决定是否署名","Report");Need(board.AllowFinish,"Signing table did not allow final confirmation.");
  ChapterOutcome ending=route=="A"?ChapterOutcome.DelegatedSignature:route=="B"?ChapterOutcome.LimitedSignature:ChapterOutcome.Reserved;
  await Report("click-label",new{label=route=="A"?"委托式署名":route=="B"?"有限范围签名":"保留意见"});await Capture("signature-confirmation");
  await Report("click-label",new{label="返回报告，暂不决定"});
  Need(s.Model.State.Outcome==ChapterOutcome.None,"Cancelling final confirmation committed an ending.");
  await Report("click-label",new{label=route=="A"?"委托式署名":route=="B"?"有限范围签名":"保留意见"});
  if(route=="A")
  {
   await Report("click-label",new{label="确认"+ChapterCatalog.OutcomeTitle(ending)});
   Need(s.Phase==InputPhase.Action&&s.Model.State.Outcome==ChapterOutcome.None,"Signing committed before the interruptible Action could be observed.");
   await Key("Escape","Pause");
   Need(s.Model.State.Outcome==ChapterOutcome.None&&s.contact.weight<=.001f,"Escape pause failed to cancel uncommitted signing contact.");
   Need(s.chapter.signatureText.text.Contains("签名：________________"),"Cancelled signing filled the paper signature.");
   await Capture("signing-interrupted-by-actual-escape");
   await Click("继续","Explore");await Inspect("signing_table");await Click("核对报告，决定是否署名","Report");
   await Report("click-label",new{label="委托式署名"});
  }
  JObject trace=JObject.FromObject(await AcceptanceContactTrace.Run("确认"+ChapterCatalog.OutcomeTitle(ending)));actions.Add(new{contactTrace=trace});
  Need(s.Model.State.Outcome==ending&&(int?)trace["outcomeEvents"]==1,"Actual normal contact did not commit expected ending exactly once.");
  if(route=="C"){Need(string.IsNullOrEmpty((string)trace["peakImage"]),"Reservation unexpectedly performed a signing contact.");Need(trace["points"].All(p=>(float)p["weight"]<=.001f&&(string)p["phase"]!="Action"),"Reservation entered a signing action.");Need(s.chapter.signatureText.text.Contains("签名：________________"),"Reservation filled the signature line.");}else Need(!string.IsNullOrEmpty((string)trace["peakImage"]),"No actual contact peak image was captured.");await Capture("ending-first-page");
  await Click("继续","Ending");await Capture("ending-director-reaction");await Click("继续","Ending");await Click("查看本次分支回顾","Ending");
  foreach(string item in s.Model.BranchReview())Need(s.view.body.text.Contains(item),"Ending review omitted an actual model event.");
  await Capture("actual-branch-review");CopyCheckpoint("ending-checkpoint.json");
 }
 static string PartialFolder(){return AcceptanceRun.ResumeDirectory;}
 static JObject Comparable(JObject snap){return new JObject{["placements"]=snap["displayedPlacements"].DeepClone(),["claim"]=snap["selectedClaimText"].DeepClone(),["responsibility"]=snap["selectedResponsibilityText"].DeepClone(),["reportRevision"]=snap["reportRevision"].DeepClone(),["submittedRevision"]=snap["submittedRevision"].DeepClone(),["resources"]=snap["resources"].DeepClone()};}
 static string FileHash(string path)
 {
  Need(File.Exists(path),"Required current build/checkpoint file missing: "+path);
  using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","");
 }
 static object RestartManifest()
 {
  using(var process=System.Diagnostics.Process.GetCurrentProcess())return new{processId=process.Id,processStartedUtc=process.StartTime.ToUniversalTime().ToString("O"),
   buildAssemblySha256=FileHash(Path.Combine(Application.dataPath,"Managed","Assembly-CSharp.dll")),saveProfile=CheckpointStore.ActiveProfile,settingsProfile=GamePreferences.Profile,
   checkpointPath=Path.Combine(CheckpointStore.DirectoryPath,"chapter1-checkpoint.json"),checkpointSha256=FileHash(Path.Combine(CheckpointStore.DirectoryPath,"chapter1-checkpoint.json")),
   playerX=s.player.transform.position.x,playerZ=s.player.transform.position.z,cameraYaw=s.orbit.yaw,cameraPitch=s.orbit.pitch};
 }
 static async Task PrepareC()
 {
  await Fresh();await Key("Tab","Journal");await Click("整理报告与证据","Report");
  await Report("choose-claim",new{value="Reservation"});await Report("place",new{evidenceId="derivation_gap",slot="Limitations",method="drag"});
  JObject snap=await Report("snapshot",new{});Need((int)snap["reportRevision"]==0&&((string)snap["selectedResponsibilityText"]).Contains("请选择"),"Partial draft unexpectedly selected responsibility or committed a full report.");
  await Capture("partial-draft-before-restart");string target=PartialFolder();Directory.CreateDirectory(target);File.WriteAllText(Path.Combine(target,"before.json"),Comparable(snap).ToString(Formatting.Indented));
  await Report("click-label",new{label="关闭工作台"});Need(s.Phase==InputPhase.Journal,"Journal report did not return to journal.");await Key("Escape","Explore");await Key("Escape","Pause");await Click("保存检查点","Pause");
  string saved=CopyCheckpoint("partial-checkpoint.json");File.Copy(saved,Path.Combine(target,"disk-before-restart.json"),true);
  File.WriteAllText(Path.Combine(target,"restart-manifest.json"),JsonConvert.SerializeObject(RestartManifest(),Formatting.Indented));
  actions.Add(new{requiredNextStep="The EXE exits after this segment. Launch the same executable with CResumeVerify (workspace only) or CFinish (legacy route), using the same isolated save/settings profiles."});
 }
 static async Task FinishC(bool continueRoute=true)
 {
  Need(s.Phase==InputPhase.Title,"CFinish/CResumeVerify must start in a newly started Player scene's title menu.");
  JObject manifest=JObject.Parse(File.ReadAllText(Path.Combine(PartialFolder(),"restart-manifest.json")));
  using(var process=System.Diagnostics.Process.GetCurrentProcess())Need((int)manifest["processId"]!=process.Id&&(string)manifest["processStartedUtc"]!=process.StartTime.ToUniversalTime().ToString("O"),"C did not cross an actual EXE process restart.");
  Need((string)manifest["buildAssemblySha256"]==FileHash(Path.Combine(Application.dataPath,"Managed","Assembly-CSharp.dll")),"C restart did not use the same final build.");
  Need((string)manifest["saveProfile"]==CheckpointStore.ActiveProfile&&(string)manifest["settingsProfile"]==GamePreferences.Profile,"C restart used different isolated profiles.");
  Need((string)manifest["checkpointPath"]==Path.Combine(CheckpointStore.DirectoryPath,"chapter1-checkpoint.json")&&(string)manifest["checkpointSha256"]==FileHash(Path.Combine(CheckpointStore.DirectoryPath,"chapter1-checkpoint.json")),"C checkpoint bytes changed between processes.");
  await Click("继续上次的记录","Explore");
  Need(Vector2.Distance(new Vector2((float)manifest["playerX"],(float)manifest["playerZ"]),new Vector2(s.player.transform.position.x,s.player.transform.position.z))<.05f,"C saved exploration position did not restore.");
  Need(Mathf.Abs(Mathf.DeltaAngle((float)manifest["cameraYaw"],s.orbit.yaw))<.10f&&Mathf.Abs((float)manifest["cameraPitch"]-s.orbit.pitch)<.10f,"C saved camera orientation did not restore.");
  await Key("Tab","Journal");await Click("整理报告与证据","Report");
  JObject actual=Comparable(await Report("snapshot",new{}));JObject expected=JObject.Parse(File.ReadAllText(Path.Combine(PartialFolder(),"before.json")));
  Need(JToken.DeepEquals(expected,actual),"Partial workspace differs after actual EXE restart: "+new JObject{["expected"]=expected,["actual"]=actual});
  File.WriteAllText(Path.Combine(PartialFolder(),"after.json"),actual.ToString(Formatting.Indented));await Capture("partial-draft-restored-new-scene");
  await Report("click-label",new{label="关闭工作台"});await Key("Escape","Explore");
  if(!continueRoute)
  {
   Need(s.Model.State.Outcome==ChapterOutcome.None&&s.Model.State.ReportRevision==0&&s.Model.State.SubmittedReportRevision==-1,"Workspace-only resume advanced or submitted the incomplete report.");
   actions.Add(new{assertion="Unfinished report restored across a real process restart; no legacy route executed",previousProcessId=(int)manifest["processId"],previousBuildAssemblySha256=(string)manifest["buildAssemblySha256"],expectedCheckpointSha256=(string)manifest["checkpointSha256"],currentProcess=RestartManifest(),workspace=actual,phase=s.Phase.ToString()});
   return;
  }
  await Way(4.0f,0f);await Way(0,0);await ArchiveEntrance();await Way(-3.25f,-8.4f);await Inspect("raw_logs");
  await Click("保留原始日志，禁止覆盖","Inspect");Need(s.Model.State.RawLogsPreserved,"Normal preserve-logs action was not recorded.");await Capture("original-logs-preserved");await Click("返回调查","Explore");
  await Way(-3,-7.2f);await Way(0,-7.2f);await Meeting("C");
 }
 static async Task Office()
 {
  await Fresh();await Key("R","Explore");Need(Mathf.Abs(s.orbit.pitch-s.orbit.defaultPitch)<.01f,"Explicit camera reset did not use the authored default pitch.");await Capture("office-explicit-reset-default-20");
  await Inspect("handwritten_derivation");await Capture("manuscript-clear-inspection");await Click("返回","Explore");
  await Key("Tab","Journal");await Capture("journal");await Key("Escape","Explore");
  await Key("Escape","Pause");await Click("操作与设置","Settings");await Capture("settings-entry");await Key("Escape","Pause");await Click("继续","Explore");
  await Way(4.5f,-.5f);await Aim(new Vector3(8.0f,1,-.5f));
  var before=s.player.transform.position;
  JObject slow=await Input("hold",new{key="W",seconds=2.0f,settleMotion=true},"Explore");
  Need(Vector3.Distance(before,s.player.transform.position)>.10f,"W did not move the controller through normal input.");await Capture("walk-stop");
  await Way(4.5f,-.5f);await Aim(new Vector3(8.0f,1,-.5f));
  JObject fast=await Input("hold",new{keys=new[]{"LeftShift","W"},seconds=2.0f,settleMotion=true},"Explore");
  float slowMax=slow["samples"].Max(x=>(float)x["actualSpeed"]),fastMax=fast["samples"].Max(x=>(float)x["actualSpeed"]);
  Need(fastMax>slowMax+.10f,"Shift+W did not produce higher actual speed on a clear path.");
  // Use the same clear eastward aisle for each camera-relative key; camera changes remain mouse input.
  foreach(string key in new[]{"A","D","S"})
  {
   await Way(4.5f,-.5f);
   Vector3 look=key=="A"?Vector3.back:key=="D"?Vector3.forward:Vector3.left;
   await Aim(s.player.transform.position+look*3+Vector3.up);
   Vector3 start=s.player.transform.position;await Input("hold",new{key,seconds=2.0f,settleMotion=true},"Explore");
   Need(Vector3.Distance(start,s.player.transform.position)>.10f,key+" did not move the controller after a real-time turn and walk interval.");
  }
  await Key("R","Explore");await Capture("movement-and-explicit-camera-reset");
  await Input("wait",new{frames=330},"Explore");
  await Key("Escape","Pause");await Click("保存检查点","Pause");CopyCheckpoint("office-checkpoint.json");
 }
 static async Task TargetStand(string id)
 {
  var target=s.objects.Single(o=>o&&o.stableId==id);Need(target.standPoint,"Missing normal stand point: "+id);
  await Way(target.standPoint.position.x,target.standPoint.position.z);
 }
 static async Task Contact(string label,Func<bool> success)
 {
  JObject trace=JObject.FromObject(await AcceptanceContactTrace.Run(label));actions.Add(new{contactLabel=label,contactTrace=trace});
  Need(success(),"Normal physical action did not commit: "+label);
  Need(!string.IsNullOrEmpty((string)trace["peakImage"]),"Physical action has no peak-frame evidence: "+label);
  if(s.Phase==InputPhase.Inspect)await Click("返回调查","Explore");
  Need(s.Phase==InputPhase.Explore,"Physical action did not return to exploration: "+label);
 }
 static async Task ConfigureExperiment(bool repeated)
 {
  Need(s.Phase==InputPhase.Experiment,"Experiment configuration is not open.");
  if(!s.view.body.text.Contains("范围：核心区间 292—302 K"))await Click("切换测试范围","Experiment");
  Need(s.view.body.text.Contains("范围：核心区间 292—302 K"),"Core interval is not explicitly selected in the visible configuration.");
  string desired=repeated?"采样：重复扫描（3次）":"采样：单次扫描";
  if(!s.view.body.text.Contains(desired))await Click("切换采样安排","Experiment");
  Need(s.view.body.text.Contains(desired),"The visible sampling choice differs from the intended experiment.");
 }
 static async Task DoubleConfirmExperiment()
 {
  var buttons=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(b=>b.gameObject.activeInHierarchy&&b.interactable&&Label(b)=="确认配置并运行").ToArray();
  Need(buttons.Length==1,"Experiment confirmation not available.");var rect=Box((RectTransform)buttons[0].transform);
  Need(new Rect(0,0,Screen.width,Screen.height).Contains(rect.center),"Experiment confirm is outside screen.");
  await Input("click-point",new{x=rect.center.x,y=rect.center.y});await Input("click-point",new{x=rect.center.x,y=rect.center.y});
 }
 static async Task BackAfterExperiment()
 {
  if(s.Phase==InputPhase.Inspect)await Click("返回调查","Explore");
  Need(s.Phase==InputPhase.Explore,"Experiment did not leave an ordinary result/return view.");
 }
 static async Task RouteB()
 {
  await Fresh();actions.Add(new{nativeCapture=await AcceptanceSettings.SetCaptureQuality1080Native()});await Inspect("handwritten_derivation");await Click("返回","Explore");
  await Way(4,0);await Way(0,0);await Way(0,7.2f);await Way(-2.4f,7.2f);await Capture("laboratory-normal-entrance");
  int dialogueSlots=s.Model.State.TimeSlots,dialogueSamples=s.Model.State.Samples;await Inspect("assistant","Dialogue");Need(s.view.eyebrow.text.Contains("陈岚"),"Laboratory conversation selected another character.");await Capture("assistant-normal-dialogue");await Click("谈谈第三步推导","Dialogue");await Capture("assistant-third-step-conversation");await Click("结束交流","Explore");Need(s.Model.State.TimeSlots==dialogueSlots&&s.Model.State.Samples==dialogueSamples,"Free assistant conversation consumed resources.");
  await TargetStand("sensor_rack");await Inspect("sensor_rack");await Contact("取出 S-17",()=>s.Model.State.SensorLocation==SensorPosition.Carried);
  await Way(-6.7f,7.2f);await Way(-5.6f,4.25f);await Way(-5.6f,2.8f);await TargetStand("calibration_station");await Inspect("calibration_station");await Capture("calibration-and-maintenance");
  await Click("记录误差，保留未校准状态","Inspect");Need(s.Model.State.ErrorDisclosed&&!s.Model.State.Calibrated,"Uncalibrated-bias disclosure was not explicit.");await Click("返回调查","Explore");
  await Way(-5.6f,2.8f);await Way(-5.6f,4.3f);await Way(-6.7f,7.2f);await TargetStand("experiment_bench");await Inspect("experiment_bench");await Contact("将 S-17 安装到接口",()=>s.Model.State.SensorLocation==SensorPosition.Installed);
  await Way(-6.7f,7.2f);await Way(-5.6f,4.25f);await Way(-5.6f,2.8f);await Way(-7.2f,-1.3f);await TargetStand("backup_power");await Inspect("backup_power");await Contact("接入备用电源",()=>s.Model.State.PowerOn);
  await TargetStand("main_terminal");await Inspect("main_terminal");await Click("打开实验配置","Experiment");await ConfigureExperiment(false);
  int time=s.Model.State.TimeSlots,samples=s.Model.State.Samples;
  await DoubleConfirmExperiment();Need(s.Model.State.Experiments.Count==1&&s.Model.State.TimeSlots==time-1&&s.Model.State.Samples==samples-1,"Repeated confirmation spent twice or did not run the single experiment.");
  Need(!s.Model.State.Experiments[0].WasCalibrated,"First experiment lost its actual uncalibrated conditions.");
  string originalExperiment=JsonConvert.SerializeObject(s.Model.State.Experiments[0]);await Capture("old-biased-experiment-preserved");await BackAfterExperiment();
  await TargetStand("calibration_station");await Inspect("calibration_station");await Click("设置校准修正量","Experiment");
  string correction=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(b=>b.gameObject.activeInHierarchy&&Label(b)=="确认委托：施加 −0.02 修正")?"确认委托：施加 −0.02 修正":"修正量 −0.02";
  time=s.Model.State.TimeSlots;await Click(correction,"Inspect");Need(s.Model.State.Calibrated&&s.Model.State.TimeSlots==time-1,"Calibration did not cost exactly one research slot.");await Click("返回调查","Explore");
  await Inspect("calibration_station");await Click("设置校准修正量","Experiment");time=s.Model.State.TimeSlots;await Click(correction,"Inspect");Need(s.Model.State.TimeSlots==time,"Repeated calibration consumed another slot.");await Click("返回调查","Explore");
  Need(JsonConvert.SerializeObject(s.Model.State.Experiments[0])==originalExperiment,"Calibration changed the historical experiment.");
  await TargetStand("main_terminal");await Inspect("main_terminal");await Click("打开实验配置","Experiment");await ConfigureExperiment(true);
  Need(s.view.body.text.Contains("重复扫描"),"Repeated sampling is not visible in configuration.");time=s.Model.State.TimeSlots;samples=s.Model.State.Samples;
  await DoubleConfirmExperiment();Need(s.Model.State.Experiments.Count==2&&s.Model.State.TimeSlots==time-2&&s.Model.State.Samples==samples-2,"Repeated scan resource use is inconsistent.");
  Need(s.Model.State.Experiments[1].SupportsLimitedClaim,"Calibrated repeated experiment did not support limited claim.");await Capture("calibrated-repeated-experiment");await BackAfterExperiment();
  await Inspect("main_terminal");await Click("打开实验配置","Experiment");await ConfigureExperiment(true);time=s.Model.State.TimeSlots;samples=s.Model.State.Samples;await Click("确认配置并运行","Inspect");
  Need(s.view.body.text.Contains("资源不足")&&s.Model.State.TimeSlots==time&&s.Model.State.Samples==samples&&s.Model.State.Experiments.Count==2,"Insufficient resources did not produce a non-spending result.");await Capture("insufficient-resource-feedback");await Click("返回调查","Explore");
  Need(JsonConvert.SerializeObject(s.Model.State.Experiments[0])==originalExperiment,"Old bias changed after calibrated repetition.");
  await Way(-3,0);await Way(0,0);await ArchiveEntrance();await Way(-3.25f,-8.4f);await Inspect("raw_logs");await Click("保留原始日志，禁止覆盖","Inspect");await Click("返回调查","Explore");
  await Way(-3,-7.2f);await Way(0,-7.2f);await Meeting("B");
 }
 static string CopyCheckpoint(string name)
 {
  string source=Path.Combine(CheckpointStore.DirectoryPath,"chapter1-checkpoint.json");Need(File.Exists(source),"Actual checkpoint file missing.");
  string target=Path.Combine(folder,name);File.Copy(source,target,false);string hash;using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(target))).Replace("-","");
  actions.Add(new{actualDiskCheckpoint=target,sha256=hash});return target;
 }
}
