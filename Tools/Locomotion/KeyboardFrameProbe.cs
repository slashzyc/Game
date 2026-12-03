using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using SecondPerson.UnityRuntime;
public static class KeyboardFrameProbe
{
 static async Task Frames(int count) {int first=Time.frameCount;var start=DateTime.UtcNow;while(Time.frameCount<first+count){if((DateTime.UtcNow-start).TotalSeconds>10)throw new TimeoutException("Player loop stopped");await Task.Delay(5);}}
 static async Task Press(Key key,int held=3){InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(key));await Frames(held);InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());await Frames(3);}
 static string Selected(){var go=EventSystem.current?EventSystem.current.currentSelectedGameObject:null;return !go?null:go.GetComponentInChildren<TMP_Text>()?.text;}
 static object Sample(LabSession s){return new {frame=Time.frameCount,phase=s.Phase.ToString(),focused=Application.isFocused,keyboardEnabled=Keyboard.current.enabled,move=s.input.FindAction("Explore/Move").ReadValue<Vector2>().ToString(),position=new[]{s.player.transform.position.x,s.player.transform.position.y,s.player.transform.position.z},actualSpeed=s.player.ActualVelocity.magnitude,selected=Selected()};}
 static void Click(LabSession s,string label){var b=s.view.GetComponentsInChildren<Button>(false).Single(b=>b.interactable&&b.GetComponentInChildren<TMP_Text>()?.text==label);b.onClick.Invoke();}
 public static async Task<object> Run()
 {
  if(!Application.isPlaying)throw new InvalidOperationException("Owner must start Play");
  var s=UnityEngine.Object.FindFirstObjectByType<LabSession>();if(s.Phase!=InputPhase.Title)throw new InvalidOperationException("Fresh Title required");
  var original=InputSystem.settings;var originalName=original.editorInputBehaviorInPlayMode.ToString();var originalRouting=original.editorInputBehaviorInPlayMode;var originalBackground=original.backgroundBehavior;
  var test=original;var steps=new List<object>();var actions=new List<object>();
  Action<InputAction.CallbackContext> trace=c=>{if(c.performed)actions.Add(new {frame=Time.frameCount,name=c.action.name,control=c.control?.path});};
  foreach(var map in s.input.actionMaps) map.actionTriggered+=trace;
  AssetDatabase.DisallowAutoRefresh();
  try {
   Click(s,"继续上次的记录");await Frames(5);steps.Add(new{test="Continue is setup callback, not keyboard evidence",sample=Sample(s)});
   string before=s.Phase.ToString();await Press(Key.Escape);steps.Add(new{test="default-focus cross-frame Escape",before,sample=Sample(s)});
   if(s.Phase!=InputPhase.Explore){s.Resume();await Frames(4);}
   test.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
   test.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;InputSystem.settings=test;await Frames(4);
   InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.Escape));InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());InputSystem.Update();await Frames(4);
   steps.Add(new{test="old same-update flush under unblocked routing",sample=Sample(s)});
   if(s.Phase!=InputPhase.Explore){s.Resume();await Frames(4);}
   before=s.Phase.ToString();await Press(Key.Escape);steps.Add(new{test="cross-frame Escape",before,sample=Sample(s),passed=s.Phase==InputPhase.Pause});
   if(s.Phase!=InputPhase.Pause)throw new InvalidOperationException("Cross-frame keyboard failed to pause");
   await Press(Key.Escape);steps.Add(new{test="cross-frame Escape resume",sample=Sample(s),passed=s.Phase==InputPhase.Explore});
   await Press(Key.Tab);steps.Add(new{test="cross-frame Tab journal",sample=Sample(s),passed=s.Phase==InputPhase.Journal});
   await Press(Key.Tab);await Frames(4);
   var start=s.player.transform.position;int frame=Time.frameCount;
   InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.W));await Frames(16);var held=Sample(s);InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());await Frames(6);
   steps.Add(new{test="W through InputAction and LabSession.Update",firstFrame=frame,lastFrame=Time.frameCount,held,displacement=Vector3.Distance(start,s.player.transform.position),sample=Sample(s)});
   start=s.player.transform.position;InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.S,Key.LeftShift));await Frames(12);held=Sample(s);InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());await Frames(5);
   steps.Add(new{test="Shift+S through InputAction",held,displacement=Vector3.Distance(start,s.player.transform.position),sample=Sample(s)});
   var nearest=s.objects.Where(o=>o&&o.AvailableFrom(s.player.transform,s.outputCamera.transform)).OrderBy(o=>(o.Focus-s.player.transform.position).sqrMagnitude).FirstOrDefault();
   if(nearest){string id=nearest.stableId;await Press(Key.E);steps.Add(new{test="E interaction through InputAction",target=id,sample=Sample(s),passed=s.Phase==InputPhase.Inspect||s.Phase==InputPhase.Dialogue});await Press(Key.Escape);}
   await Press(Key.Escape);if(s.Phase==InputPhase.Pause){Click(s,"返回标题");await Frames(4);}
   if(s.Phase==InputPhase.Title){string selected=Selected();await Press(Key.DownArrow);steps.Add(new{test="UI DownArrow through InputSystemUIInputModule",before=selected,after=Selected(),passed=selected!=Selected()});await Press(Key.DownArrow);if(Selected()=="操作与设置"){await Press(Key.Enter);steps.Add(new{test="UI Enter opens settings",sample=Sample(s),passed=s.Phase==InputPhase.Settings});await Press(Key.Escape);}}
   return new{originalEditorInputBehavior=originalName,temporaryRouting=test.editorInputBehaviorInPlayMode.ToString(),temporaryBackground=test.backgroundBehavior.ToString(),method="InputSystem.QueueStateEvent on Keyboard.current, held across normal player frames; no PlayerMotor.Tick invocation",steps,performedActions=actions};
  } finally {InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());await Frames(3);foreach(var map in s.input.actionMaps) map.actionTriggered-=trace;try {InputSystem.settings.editorInputBehaviorInPlayMode=originalRouting;InputSystem.settings.backgroundBehavior=originalBackground;} finally {AssetDatabase.AllowAutoRefresh();}}
 }
}



