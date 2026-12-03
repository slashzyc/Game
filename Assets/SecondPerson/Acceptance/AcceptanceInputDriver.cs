// External Editor probe. Every action reaches the existing Input System and normal player loop.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using TMPro;
using SecondPerson.UnityRuntime;
internal static class AcceptanceInputDriver
{
 public const string ExplicitDeviceRevision = "20261201-v1";
 public static Keyboard TestKeyboard;
 public static Mouse TestMouse;
 static Keyboard ActiveKeyboard => TestKeyboard ?? Keyboard.current;
 static Mouse ActiveMouse => TestMouse ?? Mouse.current;
 static LabSession Session(){if(!Application.isPlaying)throw new InvalidOperationException("A running acceptance Player is required.");return UnityEngine.Object.FindFirstObjectByType<LabSession>();}
 static async Task Frames(int count){int first=Time.frameCount;var start=DateTime.UtcNow;while(Time.frameCount<first+count){if((DateTime.UtcNow-start).TotalSeconds>8)throw new TimeoutException("Player frames stopped; check Run In Background.");await Task.Delay(3);}}
 static async Task ObserveSeconds(LabSession session,List<object> samples,double seconds)
 {
  double end=Time.realtimeSinceStartupAsDouble+seconds;
  do {await Frames(1);samples.Add(Sample(session));}while(Time.realtimeSinceStartupAsDouble<end);
 }
 static async Task SettleMotion(LabSession session,List<object> samples)
 {
  double started=Time.realtimeSinceStartupAsDouble,stableSince=-1;
  while(Time.realtimeSinceStartupAsDouble-started<2.5)
  {
   await Frames(1);samples.Add(Sample(session));double now=Time.realtimeSinceStartupAsDouble;
   if(session.player.ActualPlanarSpeed<.025f&&!session.player.TurningInPlace)
   {if(stableSince<0)stableSince=now;if(now-stableSince>=.12)return;}
   else stableSince=-1;
  }
  throw new TimeoutException("Controller did not settle after neutral input within 2.5 real seconds.");
 }
 static string Label(Button b){var t=b.GetComponentInChildren<TMP_Text>(true);return t?t.text:b.name;}
 static Rect ScreenBox(RectTransform r){var c=new Vector3[4];r.GetWorldCorners(c);var canvas=r.GetComponentInParent<Canvas>();var cam=canvas&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;var a=RectTransformUtility.WorldToScreenPoint(cam,c[0]);var b=RectTransformUtility.WorldToScreenPoint(cam,c[2]);return Rect.MinMaxRect(a.x,a.y,b.x,b.y);}
 static object Box(Rect r){return new{x=r.x,y=r.y,width=r.width,height=r.height};}
 static string Path(Transform t){return t.parent?Path(t.parent)+"/"+t.name:t.name;}
 static object Point(Vector3 p){return new{x=p.x,y=p.y,z=p.z};}
 static object Sample(LabSession s)
 {
  var a=s.player.animator;var selected=EventSystem.current?EventSystem.current.currentSelectedGameObject:null;
  var left=a&&a.isHuman?a.GetBoneTransform(HumanBodyBones.LeftFoot):null;var right=a&&a.isHuman?a.GetBoneTransform(HumanBodyBones.RightFoot):null;
  return new{frame=Time.frameCount,time=Time.realtimeSinceStartup,dt=Time.deltaTime,phase=s.Phase.ToString(),position=Point(s.player.transform.position),velocity=Point(s.player.ActualVelocity),
   actualSpeed=s.player.ActualPlanarSpeed,grounded=s.player.IsGrounded,turnRate=s.player.TurnRate,turningInPlace=s.player.TurningInPlace,visualYaw=s.player.visual?s.player.visual.eulerAngles.y:0,
   move=s.input.FindAction("Explore/Move").ReadValue<Vector2>().ToString(),animationSpeed=a?a.GetFloat("Speed"):0,animationTime=a?a.GetCurrentAnimatorStateInfo(0).normalizedTime:0,
   leftFoot=left?Point(left.position):null,rightFoot=right?Point(right.position):null,cameraPosition=Point(s.outputCamera.transform.position),cameraYaw=s.orbit.yaw,cameraPitch=s.orbit.pitch,
   cameraDistance=s.orbit.ResolvedDistance,cameraObstructed=s.orbit.Obstructed,localActorHidden=s.orbit.LocalActorHidden,shoulderSide=s.orbit.ShoulderSide,collisionFlags=s.player.GetComponent<CharacterController>().collisionFlags.ToString(),selected=selected?selected.name:null};
 }
 static object Snapshot(LabSession s)
 {
  return new{sample=Sample(s),uiTargets=UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None)
   .Where(r=>r.gameObject.activeInHierarchy&&r.GetComponents<MonoBehaviour>().Any(c=>c is IDropHandler||c is IBeginDragHandler||c is IPointerClickHandler))
   .Select(r=>new{path=Path(r),name=r.name,rect=Box(ScreenBox(r)),text=string.Join(" ",r.GetComponentsInChildren<TMP_Text>().Select(t=>t.text))}).ToArray(),buttons=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(b=>b.gameObject.activeInHierarchy).Select(b=>new{label=Label(b),interactable=b.interactable,rect=Box(ScreenBox((RectTransform)b.transform))}).ToArray(),
   nearby=s.objects.Where(i=>i&&i.isActiveAndEnabled).Select(i=>new{id=i.stableId,title=i.title,position=Point(i.Focus),distance=Vector3.Distance(i.Focus,s.player.transform.position),available=i.AvailableFrom(s.player.transform,s.outputCamera.transform)}).OrderBy(i=>i.distance).Take(8).ToArray()};
 }
 static Key[] Keys(JObject args)
 {
  string[] values=args["keys"] is JArray array?array.Values<string>().ToArray():new[]{(string)args["key"]??"W"};
  return values.Select(v=>(Key)Enum.Parse(typeof(Key),v,true)).ToArray();
 }
 static void KeyboardStateFor(Key[] keys){InputSystem.QueueStateEvent(ActiveKeyboard,new KeyboardState(keys));}
 static async Task Release(){KeyboardStateFor(new Key[0]);if(ActiveMouse!=null)InputSystem.QueueStateEvent(ActiveMouse,new MouseState{position=ActiveMouse.position.ReadValue()});await Frames(3);}
 public static async Task<object> Run(string operation,string arguments)
 {
  AcceptanceRun.RequireEnabled();var s=Session();var args=string.IsNullOrWhiteSpace(arguments)?new JObject():JObject.Parse(arguments);
  if(operation=="snapshot")return Snapshot(s);
  
  var samples=new List<object>();var steps=new List<object>();var actionEvents=new List<object>();
  Action step=()=>steps.Add(new{frame=Time.frameCount,time=Time.realtimeSinceStartup,position=Point(s.player.transform.position)});
  Action<InputAction.CallbackContext> trace=c=>{if(c.performed)actionEvents.Add(new{frame=Time.frameCount,action=c.action.name,control=c.control?.path,deviceId=c.control?.device.deviceId,deviceName=c.control?.device.name});};
  s.player.Footstep+=step;foreach(var map in s.input.actionMaps)map.actionTriggered+=trace;
  string outcome="completed";object before=Snapshot(s);
  try
  {
   
   
   switch(operation)
   {
    case "key":case "hold":
     KeyboardStateFor(Keys(args));
     if(args["seconds"]!=null)await ObserveSeconds(s,samples,Mathf.Clamp((float)args["seconds"],.02f,10f));
     else {int frames=Mathf.Clamp((int?)args["frames"]??(operation=="key"?3:30),1,600);for(int i=0;i<frames;i++){await Frames(1);samples.Add(Sample(s));}}
     await Release();
     if((bool?)args["settleMotion"]==true)await SettleMotion(s,samples);
     else if(args["settleSeconds"]!=null)await ObserveSeconds(s,samples,Mathf.Clamp((float)args["settleSeconds"],0,3));
     else {int settle=Mathf.Clamp((int?)args["settleFrames"]??18,0,120);for(int i=0;i<settle;i++){await Frames(1);samples.Add(Sample(s));}}break;
    case "wait":
     if(args["seconds"]!=null)await ObserveSeconds(s,samples,Mathf.Clamp((float)args["seconds"],.02f,30f));
     else {int wait=Mathf.Clamp((int?)args["frames"]??30,1,900);for(int i=0;i<wait;i++){await Frames(1);samples.Add(Sample(s));}}break;
    case "mouse-delta":case "scroll":
     if(args["x"]!=null&&args["y"]!=null){InputSystem.QueueStateEvent(ActiveMouse,new MouseState{position=new Vector2((float)args["x"],(float)args["y"])});await Frames(2);}
     var delta=new Vector2((float?)args["dx"]??0,(float?)args["dy"]??0);
     if(operation=="mouse-delta")InputSystem.QueueDeltaStateEvent(ActiveMouse.delta,delta);else InputSystem.QueueDeltaStateEvent(ActiveMouse.scroll,delta);
     await Frames(3);samples.Add(Sample(s));break;
    case "click-point":
     Vector2 point=new Vector2((float)args["x"],(float)args["y"]);
     if(!new Rect(0,0,Screen.width,Screen.height).Contains(point))throw new ArgumentException("Point is outside GameView pixels.");
     InputSystem.QueueStateEvent(ActiveMouse,new MouseState{position=point});await Frames(2);
     InputSystem.QueueStateEvent(ActiveMouse,new MouseState{position=point,buttons=1});await Frames(2);
     InputSystem.QueueStateEvent(ActiveMouse,new MouseState{position=point});await Frames(3);samples.Add(Sample(s));break;
    case "drag":
     Vector2 from=new Vector2((float)args["fromX"],(float)args["fromY"]),to=new Vector2((float)args["toX"],(float)args["toY"]);
     int dragFrames=Mathf.Clamp((int?)args["frames"]??24,4,180);
     InputSystem.QueueStateEvent(ActiveMouse,new MouseState{position=from});await Frames(2);
     InputSystem.QueueStateEvent(ActiveMouse,new MouseState{position=from,buttons=1});await Frames(2);
     Vector2 previous=from;
     for(int i=1;i<=dragFrames;i++){Vector2 next=Vector2.Lerp(from,to,(float)i/dragFrames);InputSystem.QueueStateEvent(ActiveMouse,new MouseState{position=next,delta=next-previous,buttons=1});previous=next;await Frames(1);samples.Add(Sample(s));}
     InputSystem.QueueStateEvent(ActiveMouse,new MouseState{position=to});await Frames(3);break;
    case "pointer-sequence":
     foreach(JObject item in (JArray)args["steps"])
     {
      Vector2 pointAt=new Vector2((float)item["x"],(float)item["y"]);Vector2 previousAt=ActiveMouse.position.ReadValue();
      InputSystem.QueueStateEvent(ActiveMouse,new MouseState{position=pointAt,delta=pointAt-previousAt,buttons=(ushort)((int?)item["buttons"]??0)});
      await Frames(Mathf.Clamp((int?)item["frames"]??2,1,180));samples.Add(Sample(s));
     }break;
    case "click-label":
     string label=(string)args["label"]??throw new ArgumentException("label required");
     var buttons=UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(b=>b.gameObject.activeInHierarchy&&b.interactable&&Label(b)==label).ToArray();
     if(buttons.Length!=1)throw new InvalidOperationException("Expected one active enabled button: "+label+"; found "+buttons.Length);
     var button=buttons[0];Rect box=ScreenBox((RectTransform)button.transform);Vector2 center=box.center;
     var scroll=button.GetComponentInParent<ScrollRect>();
     if(!new Rect(0,0,Screen.width,Screen.height).Contains(center)||(scroll&&scroll.viewport&&!ScreenBox(scroll.viewport).Contains(center)))
      throw new InvalidOperationException("Button is outside the visible viewport. Navigate/scroll before clicking.");
     InputSystem.QueueStateEvent(ActiveMouse,new MouseState{position=center});await Frames(2);
     InputSystem.QueueStateEvent(ActiveMouse,new MouseState{position=center,buttons=1});await Frames(2);
     InputSystem.QueueStateEvent(ActiveMouse,new MouseState{position=center});await Frames(3);samples.Add(Sample(s));break;
    case "navigate-point":
     if(s.Phase!=InputPhase.Explore)throw new InvalidOperationException("Navigate requires Explore; no phase will be changed by the driver.");
     Vector3 goal=new Vector3((float)args["x"],s.player.transform.position.y,(float)args["z"]);
     float tolerance=Mathf.Clamp((float?)args["tolerance"]??.23f,.1f,1);
     var waypoints=AcceptanceNavigation.Plan(s,goal);int waypointIndex=0;var finalGoal=goal;goal=waypoints[0];var timer=System.Diagnostics.Stopwatch.StartNew();float best=Vector3.Distance(goal,s.player.transform.position);double progressAt=0;
     outcome="timeout";
     while(timer.Elapsed.TotalSeconds<Mathf.Clamp((float?)args["seconds"]??45,1,90))
     {
      if(s.Phase!=InputPhase.Explore){outcome="phase_changed";break;}
      Vector3 deltaWorld=goal-s.player.transform.position;deltaWorld.y=0;float distance=deltaWorld.magnitude;
      float stop=s.player.ActualPlanarSpeed*s.player.ActualPlanarSpeed/(2*Mathf.Max(1,s.player.deceleration));
      if(distance<=tolerance+stop){await Release();await SettleMotion(s,samples);var remain=goal-s.player.transform.position;remain.y=0;if(remain.magnitude<=tolerance+.08f){if(++waypointIndex>=waypoints.Count){outcome="arrived";break;}goal=waypoints[waypointIndex];best=Vector3.Distance(goal,s.player.transform.position);progressAt=timer.Elapsed.TotalSeconds;continue;}}
      if(distance<best-.03f){best=distance;progressAt=timer.Elapsed.TotalSeconds;}
      if(timer.Elapsed.TotalSeconds-progressAt>4.0){outcome="blocked";break;}
      Vector3 local=Quaternion.Inverse(Quaternion.Euler(0,s.orbit.yaw,0))*deltaWorld.normalized;var keys=new List<Key>();
      if(local.z>.28f)keys.Add(Key.W);else if(local.z<-.28f)keys.Add(Key.S);
      if(local.x>.28f)keys.Add(Key.D);else if(local.x<-.28f)keys.Add(Key.A);
      KeyboardStateFor(keys.ToArray());await Frames(1);samples.Add(Sample(s));
     }break;
    default:throw new ArgumentException("Use snapshot/key/hold/mouse-delta/scroll/click-label/click-point/drag/pointer-sequence/navigate-point/wait.");
   }
   return new{operation,arguments,outcome,before,after=Snapshot(s),samples,footsteps=steps,performedActions=actionEvents,
    inputPath="InputSystem.QueueStateEvent/QueueDeltaStateEvent -> normal dynamic player update; no Tick, Phase, transform or Model writes",temporaryFocusRouting=false};
  }
  finally
  {
   try{await Release();}finally{s.player.Footstep-=step;foreach(var map in s.input.actionMaps)map.actionTriggered-=trace;
    }
  }
 }
}



