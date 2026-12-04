using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.SceneManagement;
using SecondPerson.UnityRuntime;
public static class InspectRunPose {
 static float[] V(Vector3 v)=>new[]{v.x,v.y,v.z};
 public static object Run(){
  if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Edit mode only");
  var player=UnityEngine.Object.FindFirstObjectByType<PlayerMotor>();
  if(!player||!player.visual)throw new Exception("Scene player required");
  var scene=EditorSceneManager.NewPreviewScene();var root=UnityEngine.Object.Instantiate(player.visual.gameObject);
  SceneManager.MoveGameObjectToScene(root,scene);root.transform.position=Vector3.zero;root.transform.rotation=Quaternion.identity;
  var animator=root.GetComponentInChildren<Animator>(true);animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
  var tree=(UnityEditor.Animations.BlendTree)((UnityEditor.Animations.AnimatorController)player.animator.runtimeAnimatorController).layers[0].stateMachine.states.Single(s=>s.state.name=="Locomotion").state.motion;
  var clips=tree.children.Select(c=>(AnimationClip)c.motion).ToArray();
  var records=new List<object>();var failures=new List<string>();
  Action<string,float,float> sample=(label,phase,blend)=>{
   var hips=animator.GetBoneTransform(HumanBodyBones.Hips);var left=animator.GetBoneTransform(HumanBodyBones.LeftFoot);var right=animator.GetBoneTransform(HumanBodyBones.RightFoot);
   // Normalized cloned rig: catch broken humanoid imports without claiming screen or sole contact validation.
   foreach(var bone in new[]{hips,left,right}) {
    var p=bone.position;
    if(!float.IsFinite(p.x)||!float.IsFinite(p.y)||!float.IsFinite(p.z)||Mathf.Abs(p.x)>1.5f||Mathf.Abs(p.z)>1.5f||p.y<-.25f||p.y>2.2f)failures.Add(label+" phase="+phase+" blend="+blend+" "+bone.name+"="+p);
   }
   if(hips.position.y<.5f||hips.position.y>1.3f)failures.Add(label+" abnormal hips height "+hips.position.y);
   records.Add(new{clip=label,phase,blend,root=V(root.transform.position),scale=V(root.transform.localScale),hips=V(hips.position),leftFoot=V(left.position),rightFoot=V(right.position)});
  };
  try {
   foreach(var clip in clips){
    var graph=PlayableGraph.Create("Read-only cloned rig pose audit");
    try{graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);var playable=AnimationClipPlayable.Create(graph,clip);var output=AnimationPlayableOutput.Create(graph,"clone",animator);output.SetSourcePlayable(playable);graph.Play();
     for(int i=0;i<=60;i++){float phase=i/60f;playable.SetTime(clip.length*phase);graph.Evaluate(0);sample(clip.name,phase,0);}
    }finally{graph.Destroy();animator.Rebind();}
   }
   var blendGraph=PlayableGraph.Create("Read-only walk run transition audit");
   try {
    blendGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);var mixer=AnimationMixerPlayable.Create(blendGraph,2);
    var walk=AnimationClipPlayable.Create(blendGraph,clips[1]);var run=AnimationClipPlayable.Create(blendGraph,clips[2]);
    blendGraph.Connect(walk,0,mixer,0);blendGraph.Connect(run,0,mixer,1);var output=AnimationPlayableOutput.Create(blendGraph,"clone",animator);output.SetSourcePlayable(mixer);blendGraph.Play();
    for(int weight=0;weight<=10;weight++){float w=weight/10f;mixer.SetInputWeight(0,1-w);mixer.SetInputWeight(1,w);
     for(int i=0;i<=30;i++){float phase=i/30f;walk.SetTime(clips[1].length*phase);run.SetTime(clips[2].length*phase);blendGraph.Evaluate(0);sample("Walk-Run",phase,w);}
    }
   }finally{blendGraph.Destroy();animator.Rebind();}
  }finally{UnityEngine.Object.DestroyImmediate(root);EditorSceneManager.ClosePreviewScene(scene);}
  string path="Evidence/run-pose-audit.json";File.WriteAllText(path,Newtonsoft.Json.JsonConvert.SerializeObject(new{scope="Cloned real character full gait and blends; not a normal-game visual acceptance",passed=failures.Count==0,samples=records.Count,failures,records},Newtonsoft.Json.Formatting.Indented));
  if(failures.Count>0)throw new Exception("Invalid pose samples: "+failures.Count+". See "+path);
  return new{path,passed=true,samples=records.Count};
 }
}