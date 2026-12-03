using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using SecondPerson.UnityRuntime;
public static class ReviewBaseline {
 public static object Ready(){return new{ready=true,scope="Normal input navigation; graphics-only comparison."};}
 public static async Task<object> Run(string label="OfficeOnly"){
  var s=UnityEngine.Object.FindFirstObjectByType<LabSession>();
  var type=AppDomain.CurrentDomain.GetAssemblies().Reverse().Select(a=>a.GetType("ChapterInputDriver",false)).First(t=>t!=null);
  var method=type.GetMethod("Run");
  Func<string,object,Task<object>> input=async(op,args)=>await (Task<object>)method.Invoke(null,new object[]{op,JsonConvert.SerializeObject(args)});
  UnityEditor.EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
  await input("wait",new{frames=8});
  if(s.Phase==InputPhase.Title){await input("click-label",new{label="开始新的记录"});await input("click-label",new{label="结束开场，开始调查"});}
  if(s.Phase==InputPhase.Pause)await input("click-label",new{label="继续"});
  var walk=JObject.FromObject(await input("navigate-point",new{x=6.7f,z=.48f,seconds=22,tolerance=.12f}));
  if((string)walk["outcome"]!="arrived")throw new Exception("Baseline navigation: "+walk["outcome"]);
  await input("mouse-delta",new{dx=Mathf.DeltaAngle(s.orbit.yaw,0)/s.orbit.sensitivity,dy=(s.orbit.pitch-12)/s.orbit.sensitivity});
  await input("wait",new{frames=25});
  string root=Path.GetFullPath("Evidence/ReviewCompletion/20261203-080246/"+label+"");Directory.CreateDirectory(root);
  var world=UnityEngine.Object.FindFirstObjectByType<LowResolutionWorld>();int old=world.Mode;
  try{foreach(int mode in new[]{1,0,2}){world.SetQuality(mode);await input("wait",new{frames=30});string path=Path.Combine(root,"office-"+(mode==1?"50":mode==0?"75":"100")+".png");ScreenCapture.CaptureScreenshot(path);await input("wait",new{frames=12});}}
  finally{world.SetQuality(old);}
  var state=new{scope="Normal keyboard navigation and mouse look; only graphics preset changed directly for same-camera comparison, restored afterward",position=new{x=s.player.transform.position.x,y=s.player.transform.position.y,z=s.player.transform.position.z},yaw=s.orbit.yaw,pitch=s.orbit.pitch,width=Screen.width,height=Screen.height,restoredMode=world.Mode,phase=s.Phase.ToString(),focused=Application.isFocused};
  File.WriteAllText(Path.Combine(root,"baseline.json"),JsonConvert.SerializeObject(state,Formatting.Indented));return state;
 }
}