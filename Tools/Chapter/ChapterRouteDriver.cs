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
public static class ChapterRouteDriver
{
 static LabSession s;static ReportWorkbench board;static MethodInfo input,report,contact;
 static List<object> actions;static string folder;static DateTime started;
 public static object Describe(){return new{operations=new[]{"A","CPrepare","CFinish"},requires="ChapterInputIsolation plus current ChapterInputDriver, ReportUiDriver, ContactInputTrace loaded; normal UI only"};}
 static Type Find(string name){var t=AppDomain.CurrentDomain.GetAssemblies().Reverse().Select(a=>a.GetType(name,false)).FirstOrDefault(v=>v!=null);if(t==null)throw new InvalidOperationException("Load "+name+" first.");return t;}
 static void Need(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
 public static async Task<object> Run(string operation)
 {
  Need(Application.isPlaying,"Play session required.");s=UnityEngine.Object.FindFirstObjectByType<LabSession>();Need(s&&s.chapter,"Full chapter required.");board=s.chapter.workbench;
  input=Find("ChapterInputDriver").GetMethod("Run");report=Find("ReportUiDriver").GetMethod("Run");contact=Find("ContactInputTrace").GetMethod("Run");
  actions=new List<object>();started=DateTime.UtcNow;
  folder=Path.Combine(PortablePaths.EvidenceDirectory(Application.dataPath),"Chapter",operation=="A"?"A3":"C",operation+"-"+started.ToString("yyyyMMdd-HHmmss-fff"));Directory.CreateDirectory(folder);
  object before=State();string result="failed",failure=null;
  try
  {
   if(operation=="A")await RouteA();else if(operation=="CPrepare")await PrepareC();else if(operation=="CFinish")await FinishC();else throw new ArgumentException("A, CPrepare or CFinish required.");
   result="passed_engine_virtual_input_segment";
  }
  catch(Exception e){failure=e.ToString();try{await Capture("FAILED-actual-state");}catch(Exception screenshot){actions.Add(new{captureFailure=screenshot.ToString()});}}
  string evidence=Path.Combine(folder,"result.json");File.WriteAllText(evidence,JsonConvert.SerializeObject(new{result,failure,operation,
   startedUtc=started.ToString("O"),finishedUtc=DateTime.UtcNow.ToString("O"),scope="Engine virtual Keyboard/Mouse events through existing InputSystem, UI and gameplay under ChapterInputIsolation. Not native Windows input verification. No Model/Phase/position/cinematic writes or gameplay callback invocation.",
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
  object before=State();JObject output=JObject.FromObject(await (Task<object>)input.Invoke(null,new object[]{op,JsonConvert.SerializeObject(args)}));
  actions.Add(new{operation=op,arguments=args,before,after=State(),input=output});string outcome=(string)output["outcome"];
  Need(op=="snapshot"||outcome=="completed"||outcome=="arrived",op+" did not complete: "+outcome);
  if(expect!=null)Need(s.Phase.ToString()==expect,"Expected "+expect+" after "+op+", actual "+s.Phase);
  return output;
 }
 static async Task<JObject> Report(string op,object args)
 {
  JObject output=JObject.FromObject(await (Task<object>)report.Invoke(null,new object[]{op,JsonConvert.SerializeObject(args)}));actions.Add(new{reportOperation=op,arguments=args,output});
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
 static async Task Way(float x,float z){await Input("navigate-point",new{x,z,seconds=22,tolerance=.22f},"Explore");}
 static async Task Aim(Vector3 target)
 {
  Need(s.Phase==InputPhase.Explore,"Aim requires normal exploration.");Vector3 d=target-s.player.transform.position;float yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
  await Input("mouse-delta",new{dx=Mathf.DeltaAngle(s.orbit.yaw,yaw)/s.orbit.sensitivity,dy=(s.orbit.pitch-12)/s.orbit.sensitivity},"Explore");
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
  string file=Path.Combine(folder,actions.Count.ToString("000")+"-"+name+".png");ScreenCapture.CaptureScreenshot(file);await Input("wait",new{frames=6});
  DateTime end=DateTime.UtcNow.AddSeconds(8);while((!File.Exists(file)||new FileInfo(file).Length==0)&&DateTime.UtcNow<end)await Input("wait",new{frames=3});
  Need(File.Exists(file)&&new FileInfo(file).Length>0,"Screenshot not written: "+file);actions.Add(new{screenshot=file,state=State(),source="actual Play Mode composited Game View"});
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
  await Fresh();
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
  await Report("scenario",new{route,overclaim=true,submit=true});await Report("click-label",new{label="关闭工作台"});Need(s.Phase==InputPhase.Explore,"Closing physical workbench did not restore exploration.");
  await Capture("projection-world-after-report");
  await Way(8,8.4f);await Inspect("review_terminal");await Click("查看评审对当前报告的质询","Dialogue");
  Need(s.view.body.text.Contains("当前正式报告")&&s.view.body.text.Contains(ChapterCatalog.ClaimTitle(s.Model.State.Draft.Claim)),"Reviewer did not quote actual current report.");
  await Capture("actual-report-review");await Click("返回调查","Explore");
  await Way(8.3f,6.0f);await Way(6.82f,6.65f);await Inspect("signing_table");await Click("核对报告，决定是否署名","Report");Need(board.AllowFinish,"Signing table did not allow final confirmation.");
  ChapterOutcome ending=route=="A"?ChapterOutcome.DelegatedSignature:ChapterOutcome.Reserved;
  await Report("click-label",new{label=route=="A"?"委托式署名":"保留意见"});await Capture("signature-confirmation");
  JObject trace=JObject.FromObject(await (Task<object>)contact.Invoke(null,new object[]{"确认"+ChapterCatalog.OutcomeTitle(ending)}));actions.Add(new{contactTrace=trace});
  Need(s.Model.State.Outcome==ending&&(int?)trace["outcomeEvents"]==1,"Actual normal contact did not commit expected ending exactly once.");
  Need(!string.IsNullOrEmpty((string)trace["peakImage"]),"No actual contact peak image was captured.");await Capture("ending-first-page");
  await Click("继续","Ending");await Capture("ending-director-reaction");await Click("继续","Ending");await Click("查看本次分支回顾","Ending");
  foreach(string item in s.Model.BranchReview())Need(s.view.body.text.Contains(item),"Ending review omitted an actual model event.");
  await Capture("actual-branch-review");CopyCheckpoint("ending-checkpoint.json");
 }
 static string PartialFolder(){return Path.Combine(PortablePaths.EvidenceDirectory(Application.dataPath),"Chapter","C","PartialRoundTrip");}
 static JObject Comparable(JObject snap){return new JObject{["placements"]=snap["displayedPlacements"].DeepClone(),["claim"]=snap["selectedClaimText"].DeepClone(),["responsibility"]=snap["selectedResponsibilityText"].DeepClone(),["reportRevision"]=snap["reportRevision"].DeepClone(),["submittedRevision"]=snap["submittedRevision"].DeepClone(),["resources"]=snap["resources"].DeepClone()};}
 static async Task PrepareC()
 {
  await Fresh();await Key("Tab","Journal");await Click("整理报告与证据","Report");
  await Report("choose-claim",new{value="Reservation"});await Report("place",new{evidenceId="derivation_gap",slot="Limitations",method="drag"});
  JObject snap=await Report("snapshot",new{});Need((int)snap["reportRevision"]==0&&((string)snap["selectedResponsibilityText"]).Contains("请选择"),"Partial draft unexpectedly selected responsibility or committed a full report.");
  await Capture("partial-draft-before-restart");string target=PartialFolder();Directory.CreateDirectory(target);File.WriteAllText(Path.Combine(target,"before.json"),Comparable(snap).ToString(Formatting.Indented));
  await Report("click-label",new{label="关闭工作台"});Need(s.Phase==InputPhase.Journal,"Journal report did not return to journal.");await Key("Escape","Explore");await Key("Escape","Pause");await Click("保存检查点","Pause");
  string saved=CopyCheckpoint("partial-checkpoint.json");File.Copy(saved,Path.Combine(target,"disk-before-restart.json"),true);
  actions.Add(new{requiredNextStep="Owner must stop and restart Play Mode, reload current external helper types, then normal Continue via CFinish. Do not keep same scene instance."});
 }
 static async Task FinishC()
 {
  Need(s.Phase==InputPhase.Title,"CFinish must start in a newly started Play scene's title menu.");await Click("继续上次的记录","Explore");await Key("Tab","Journal");await Click("整理报告与证据","Report");
  JObject actual=Comparable(await Report("snapshot",new{}));JObject expected=JObject.Parse(File.ReadAllText(Path.Combine(PartialFolder(),"before.json")));
  Need(JToken.DeepEquals(expected,actual),"Partial workspace differs after actual Play restart: "+new JObject{["expected"]=expected,["actual"]=actual});
  File.WriteAllText(Path.Combine(PartialFolder(),"after.json"),actual.ToString(Formatting.Indented));await Capture("partial-draft-restored-new-scene");
  await Report("click-label",new{label="关闭工作台"});await Key("Escape","Explore");
  await Way(4.0f,0f);await Way(0,0);await ArchiveEntrance();await Way(-3.25f,-8.4f);await Inspect("raw_logs");
  await Click("保留原始日志，禁止覆盖","Inspect");Need(s.Model.State.RawLogsPreserved,"Normal preserve-logs action was not recorded.");await Capture("original-logs-preserved");await Click("返回调查","Explore");
  await Way(-3,-7.2f);await Way(0,-7.2f);await Meeting("C");
 }
 static string CopyCheckpoint(string name)
 {
  string source=Path.GetFullPath(Path.Combine(Application.dataPath,"../UserData/Saves/chapter1-checkpoint.json"));Need(File.Exists(source),"Actual checkpoint file missing.");
  string target=Path.Combine(folder,name);File.Copy(source,target,false);string hash;using(var sha=SHA256.Create())hash=BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(target))).Replace("-","");
  actions.Add(new{actualDiskCheckpoint=target,sha256=hash});return target;
 }
}
