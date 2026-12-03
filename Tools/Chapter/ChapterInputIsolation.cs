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
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem.Utilities;
using SecondPerson.UnityRuntime;

// Temporary external engine-input fixture; no product state, callbacks or transforms changed.
public static class ChapterInputIsolation
{
 public const string Revision="20261201-v1";
 static bool running;
 static async Task Frames(int n) {
  int start=Time.frameCount;var timer=System.Diagnostics.Stopwatch.StartNew();
  while(Time.frameCount<start+n) {if(timer.Elapsed.TotalSeconds>8)throw new TimeoutException("Player frames stopped.");await Task.Delay(3);}
 }
 static object Device(InputDevice d)=>d==null?null:new {d.deviceId,d.name,d.layout,d.native};
 public static object Ready()=>new {Revision,scope="External engine virtual input; not OS keyboard validation."};
 public static async Task<object> Run(string typeName,string methodName,string argumentsJson)
 {
  if(running)throw new InvalidOperationException("Input isolation already active.");
  if(!Application.isPlaying||EditorApplication.isPaused)throw new InvalidOperationException("Running Play session required.");
  var session=UnityEngine.Object.FindFirstObjectByType<LabSession>();
  if(!session)throw new InvalidOperationException("Chapter session not found.");
  var driverTypes=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType("ChapterInputDriver",false))
   .Where(t=>t!=null&&t.GetField("ExplicitDeviceRevision")?.GetRawConstantValue()?.ToString()==Revision).ToArray();
  if(driverTypes.Length==0)throw new InvalidOperationException("Load revised ChapterInputDriver using Run(snapshot,{}) first.");
  var target=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(typeName,false)).Where(t=>t!=null)
   .Select(t=>t.GetMethod(methodName,BindingFlags.Public|BindingFlags.Static)).LastOrDefault(m=>m!=null);
  if(target==null)throw new InvalidOperationException("Load target runner first: "+typeName+"."+methodName);
  var args=JArray.Parse(argumentsJson??"[]");var parameters=target.GetParameters();
  if(args.Count!=parameters.Length)throw new ArgumentException("Runner argument count mismatch.");
  var values=parameters.Select((p,i)=>args[i].ToObject(p.ParameterType)).ToArray();
  var assets=new List<InputActionAsset>{session.input};
  assets.AddRange(UnityEngine.Object.FindObjectsByType<InputSystemUIInputModule>(FindObjectsSortMode.None).Select(m=>m.actionsAsset));
  assets=assets.Where(a=>a!=null).Distinct().ToList();
  var restrictions=assets.Select(a=>a.devices.HasValue ? (ReadOnlyArray<InputDevice>?)new ReadOnlyArray<InputDevice>(a.devices.Value.ToArray()) : null).ToArray();
  var priorDriver=driverTypes.Select(t=>new object[]{t.GetField("TestKeyboard").GetValue(null),t.GetField("TestMouse").GetValue(null)}).ToArray();
  var oldKeyboard=Keyboard.current;var oldMouse=Mouse.current;
  var priorRouting=InputSystem.settings.editorInputBehaviorInPlayMode;
  var priorBackground=InputSystem.settings.backgroundBehavior;
  Keyboard keyboard=null;Mouse mouse=null;object result=null;string failure=null;bool restored=false;
  var focus=new List<object>();var actions=new List<object>();int externalEvents=0,virtualEvents=0;
  Action makeCurrent=()=>{keyboard?.MakeCurrent();mouse?.MakeCurrent();};
  Action<bool> onFocus=f=>focus.Add(new {frame=Time.frameCount,focused=f,utc=DateTime.UtcNow});
  Action<InputAction.CallbackContext> onAction=c=>{if(c.performed&&actions.Count<10000)actions.Add(new{frame=Time.frameCount,action=c.action.name,control=c.control?.path,deviceId=c.control?.device.deviceId});};
  Action<InputEventPtr,InputDevice> onEvent=(e,d)=>{if(d==keyboard||d==mouse)virtualEvents++;else if(d is Keyboard||d is Mouse)externalEvents++;};
  string evidence=Path.Combine(Application.dataPath,"../Evidence/ChapterTests/InputIsolation/isolation-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".json");
  running=true;AssetDatabase.DisallowAutoRefresh();var started=DateTime.UtcNow;object deviceInfo=null;
  try {
   keyboard=InputSystem.AddDevice<Keyboard>("ChapterTestKeyboard");mouse=InputSystem.AddDevice<Mouse>("ChapterTestMouse");
   deviceInfo=new{keyboard=Device(keyboard),mouse=Device(mouse),previousKeyboard=Device(oldKeyboard),previousMouse=Device(oldMouse)};
   foreach(var t in driverTypes){t.GetField("TestKeyboard").SetValue(null,keyboard);t.GetField("TestMouse").SetValue(null,mouse);}
   var allowed=new ReadOnlyArray<InputDevice>(new InputDevice[]{keyboard,mouse});foreach(var a in assets)a.devices=allowed;
   InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
   InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
   InputSystem.onAfterUpdate+=makeCurrent;InputSystem.onEvent+=onEvent;Application.focusChanged+=onFocus;
   foreach(var map in session.input.actionMaps)map.actionTriggered+=onAction;
   focus.Add(new{frame=Time.frameCount,focused=Application.isFocused,utc=DateTime.UtcNow});
   var gameWindow=Resources.FindObjectsOfTypeAll<EditorWindow>().Single(w=>w.GetType().FullName=="UnityEditor.GameView"); gameWindow.Focus(); makeCurrent();
   InputSystem.QueueStateEvent(keyboard,new KeyboardState());
   InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(Screen.width*.5f,Screen.height*.5f)});await Frames(3);
   var invocation=target.Invoke(null,values);
   if(invocation is Task task){await task;result=task.GetType().GetProperty("Result")?.GetValue(task);}else result=invocation;
  } catch(Exception ex) {failure=(ex is TargetInvocationException tie?tie.InnerException??ex:ex).ToString();}
  finally {
   try {
    if(keyboard!=null&&keyboard.added)InputSystem.QueueStateEvent(keyboard,new KeyboardState());
    if(mouse!=null&&mouse.added)InputSystem.QueueStateEvent(mouse,new MouseState{position=mouse.position.ReadValue()});
    if(Application.isPlaying&&!EditorApplication.isPaused)await Frames(3);
   } catch(Exception ex){failure=(failure??"")+"\nRelease: "+ex;}
   finally {
    InputSystem.onAfterUpdate-=makeCurrent;InputSystem.onEvent-=onEvent;Application.focusChanged-=onFocus;
    if(session&&session.input)foreach(var map in session.input.actionMaps)map.actionTriggered-=onAction;
    for(int i=0;i<assets.Count;i++)if(assets[i])assets[i].devices=restrictions[i];
    for(int i=0;i<driverTypes.Length;i++){driverTypes[i].GetField("TestKeyboard").SetValue(null,priorDriver[i][0]);driverTypes[i].GetField("TestMouse").SetValue(null,priorDriver[i][1]);}
    if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);
    if(oldKeyboard!=null&&oldKeyboard.added)oldKeyboard.MakeCurrent();if(oldMouse!=null&&oldMouse.added)oldMouse.MakeCurrent();
    InputSystem.settings.editorInputBehaviorInPlayMode=priorRouting;InputSystem.settings.backgroundBehavior=priorBackground;
    restored=true;running=false;AssetDatabase.AllowAutoRefresh();
   }
   Directory.CreateDirectory(Path.GetDirectoryName(evidence));
   File.WriteAllText(evidence,JsonConvert.SerializeObject(new {
    Revision,started,finished=DateTime.UtcNow,typeName,methodName,argumentsJson,deviceInfo,
    assetRestrictions=assets.Select((a,i)=>new{name=a?a.name:"destroyed",previous=restrictions[i]?.Select(d=>d.deviceId).ToArray()}),
    externalEvents,virtualEvents,focus,actions,restored,failure,result,
    scope="Unity Input System virtual Keyboard/Mouse -> normal UI/game loop; not OS-native keyboard. Device restrictions and raw-current routing restored. Product focus pause remains active."
   },Formatting.Indented));
  }
  return new {success=failure==null,restored,evidence,result,failure};
 }
}