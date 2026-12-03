// External explicit input sequence. Never resumes automatically: each normal UI click must appear in the supplied plan.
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
public static class ChapterInputSequence
{
 static object Snapshot(LabSession s){return new{utc=DateTime.UtcNow.ToString("O"),frame=Time.frameCount,time=Time.realtimeSinceStartup,
  gameFocused=Application.isFocused,editorFocused=EditorWindow.focusedWindow?EditorWindow.focusedWindow.titleContent.text:null,
  phase=s.Phase.ToString(),position=new{x=s.player.transform.position.x,y=s.player.transform.position.y,z=s.player.transform.position.z},yaw=s.orbit.yaw};}
 public static async Task<object> Run(string json)
 {
  if(!Application.isPlaying||EditorApplication.isPaused)throw new InvalidOperationException("A running owner-controlled Play session is required.");
  var s=UnityEngine.Object.FindFirstObjectByType<LabSession>();
  var type=AppDomain.CurrentDomain.GetAssemblies().Reverse().Select(a=>a.GetType("ChapterInputDriver",false)).FirstOrDefault(t=>t!=null);
  if(type==null)throw new InvalidOperationException("Load the current ChapterInputDriver snapshot first.");
  var run=type.GetMethod("Run",BindingFlags.Public|BindingFlags.Static);var plan=JArray.Parse(json);
  var records=new List<object>();var before=Snapshot(s);string result="failed",failure=null;
  var previousRouting=InputSystem.settings.editorInputBehaviorInPlayMode;var previousBackground=InputSystem.settings.backgroundBehavior;
  string folder=Path.Combine(PortablePaths.EvidenceDirectory(Application.dataPath),"Chapter","FocusSequences");Directory.CreateDirectory(folder);
  string file=Path.Combine(folder,"input-sequence-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".json");
  try
  {
   InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
   InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
   foreach(JObject step in plan)
   {
    string op=(string)step["operation"];JToken args=step["arguments"]??new JObject();object start=Snapshot(s);
    object output=await (Task<object>)run.Invoke(null,new object[]{op,args.ToString(Formatting.None)});
    JObject value=JObject.FromObject(output);records.Add(new{step,start,end=Snapshot(s),input=value});
    string outcome=(string)value["outcome"];
    if(op!="snapshot"&&outcome!="completed"&&outcome!="arrived")throw new InvalidOperationException("Actual input did not complete: "+op+" / "+outcome);
    if(step["expectPhase"]!=null&&s.Phase.ToString()!=(string)step["expectPhase"])throw new InvalidOperationException("Expected "+step["expectPhase"]+" after "+op+"; actual "+s.Phase);
   }
   result="completed_explicit_input_sequence";
  }
  catch(Exception e){failure=e.ToString();}
  finally
  {
   InputSystem.settings.editorInputBehaviorInPlayMode=previousRouting;
   InputSystem.settings.backgroundBehavior=previousBackground;
   await Task.Delay(100);
   File.WriteAllText(file,JsonConvert.SerializeObject(new{result,failure,before,after=Snapshot(s),records,
    scope="Explicit real-input operations under one temporary focus-routing scope. No Phase, Model, transform, focus callbacks or gameplay settings are modified. Prior input settings restored in finally."},Formatting.Indented));
  }
  if(failure!=null)throw new InvalidOperationException("Input sequence failed; evidence="+file+"\n"+failure);
  return new{result,evidence=file,after=Snapshot(s),steps=records.Count};
 }
}
