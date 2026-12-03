using System;
using System.IO;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEditor;
using UnityEngine;

public static class FaceRuntimeProbe
{
 public static object Run()
 {
  string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../Evidence/CharacterFace"));
  Directory.CreateDirectory(folder);
  string path=Path.Combine(folder,"face-runtime-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".json");
  var rows=new List<object>();
  foreach(var renderer in UnityEngine.Object.FindObjectsByType<SkinnedMeshRenderer>(FindObjectsSortMode.None))
  {
   if(renderer.name.IndexOf("high-poly",StringComparison.OrdinalIgnoreCase)<0)continue;
   try { rows.Add(Read(renderer)); }
   catch(Exception e){rows.Add(new{renderer=renderer.name,error=e.ToString()});}
  }
  object evidence=new {
   utc=DateTime.UtcNow.ToString("O"),frame=Time.frameCount,playing=Application.isPlaying,focused=Application.isFocused,
   managedThread=System.Threading.Thread.CurrentThread.ManagedThreadId,
   synchronizationContext=System.Threading.SynchronizationContext.Current?.GetType().FullName,
   scope="Read-only current scene eye materials, humanoid transforms, mesh UV/skin weights and CPU BakeMesh vertex locations. No game phase, actor, camera or animation writes. All engine values copied to plain arrays before serialization.",
   actors=rows.ToArray()
  };
  // Serialize here on the Editor/main-thread script invocation, never through CLI's Unity-object result traversal.
  File.WriteAllText(path,JsonConvert.SerializeObject(evidence,Formatting.Indented));
  return new{path,count=rows.Count};
 }
 static float[] V(Vector3 v)=>new[]{v.x,v.y,v.z};
 static float[] Q(Quaternion q)=>new[]{q.x,q.y,q.z,q.w};
 static float[] C(Color c)=>new[]{c.r,c.g,c.b,c.a};
 static float[] V2(Vector2 v)=>new[]{v.x,v.y};
 static string PathOf(Transform t){var parts=new List<string>();for(var p=t;p;p=p.parent)parts.Add(p.name);parts.Reverse();return string.Join("/",parts.ToArray());}
 static object Bone(Transform t,Transform actor) {
  if(!t)return null;
  return new{name=t.name,path=PathOf(t),localPosition=V(t.localPosition),position=V(t.position),localRotation=Q(t.localRotation),
   localEuler=V(t.localEulerAngles),worldRotation=Q(t.rotation),forward=V(t.forward),up=V(t.up),right=V(t.right),
   forwardDotActorForward=actor?Vector3.Dot(t.forward,actor.forward):0f};
 }
 static object Read(SkinnedMeshRenderer renderer)
 {
  var animator=renderer.GetComponentInParent<Animator>();
  var actor=animator?animator.transform:renderer.transform;
  Transform left=null,right=null,head=null;
  if(animator&&animator.isHuman) {left=animator.GetBoneTransform(HumanBodyBones.LeftEye);right=animator.GetBoneTransform(HumanBodyBones.RightEye);head=animator.GetBoneTransform(HumanBodyBones.Head);}
  var materials=new List<object>();
  foreach(var mat in renderer.sharedMaterials)
  {
   if(!mat){materials.Add(new{missing=true});continue;}
   Texture baseMap=mat.HasProperty("_BaseMap")?mat.GetTexture("_BaseMap"):null;
   var scale=mat.HasProperty("_BaseMap")?mat.GetTextureScale("_BaseMap"):Vector2.zero;
   var offset=mat.HasProperty("_BaseMap")?mat.GetTextureOffset("_BaseMap"):Vector2.zero;
   materials.Add(new{name=mat.name,assetPath=AssetDatabase.GetAssetPath(mat),shader=mat.shader?mat.shader.name:null,
    baseMap=baseMap?baseMap.name:null,baseMapPath=baseMap?AssetDatabase.GetAssetPath(baseMap):null,
    textureSize=baseMap?new[]{baseMap.width,baseMap.height}:null,baseColor=mat.HasProperty("_BaseColor")?C(mat.GetColor("_BaseColor")):null,
    scale=V2(scale),offset=V2(offset),renderQueue=mat.renderQueue,
    surface=mat.HasProperty("_Surface")?mat.GetFloat("_Surface"):-1,alphaClip=mat.HasProperty("_AlphaClip")?mat.GetFloat("_AlphaClip"):-1,
    smoothness=mat.HasProperty("_Smoothness")?mat.GetFloat("_Smoothness"):-1,keywords=mat.shaderKeywords});
  }
  var mesh=renderer.sharedMesh;
  if(!mesh)throw new InvalidOperationException("Eye renderer has no sharedMesh.");
  var bones=renderer.bones;
  var weights=mesh.boneWeights;
  var sums=new double[bones.Length];var influenced=new int[bones.Length];
  foreach(var w in weights){
   AddWeight(w.boneIndex0,w.weight0,sums,influenced);AddWeight(w.boneIndex1,w.weight1,sums,influenced);
   AddWeight(w.boneIndex2,w.weight2,sums,influenced);AddWeight(w.boneIndex3,w.weight3,sums,influenced);
  }
  var skin=new List<object>();
  for(int i=0;i<bones.Length;i++)if(sums[i]>0)skin.Add(new{index=i,name=bones[i]?bones[i].name:null,totalWeight=sums[i],vertexCount=influenced[i],transform=Bone(bones[i],actor)});
  var baked=new Mesh();baked.name="TransientFaceProbeBake";
  object[] iris;
  try{
   renderer.BakeMesh(baked);
   var verts=baked.vertices;var normals=baked.normals;var uv=mesh.uv;
   iris=new[]{Iris("uv29_27",new Vector2(.29f,.27f),renderer,actor,left,right,verts,normals,uv,weights,bones,mesh.vertices,mesh.bindposes),
              Iris("uv73_70",new Vector2(.73f,.70f),renderer,actor,left,right,verts,normals,uv,weights,bones,mesh.vertices,mesh.bindposes)};
  }finally{UnityEngine.Object.DestroyImmediate(baked);}
  var map=new List<object>();
  if(animator&&animator.avatar)foreach(var human in animator.avatar.humanDescription.human)
   if(human.humanName=="LeftEye"||human.humanName=="RightEye"||human.humanName=="Head")map.Add(new{human.humanName,human.boneName});
  return new {renderer=renderer.name,path=PathOf(renderer.transform),actor=actor.name,position=V(actor.position),actorForward=V(actor.forward),
   actorUp=V(actor.up),rootBone=renderer.rootBone?renderer.rootBone.name:null,rendererLocalScale=V(renderer.transform.localScale),rendererLossyScale=V(renderer.transform.lossyScale),rendererBoundsCenter=V(renderer.bounds.center),rendererBoundsSize=V(renderer.bounds.size),sharedMeshBoundsCenter=V(mesh.bounds.center),
   animator=animator?animator.name:null,human=animator&&animator.isHuman,avatar=animator&&animator.avatar?animator.avatar.name:null,
   eyeMapping=map.ToArray(),head=Bone(head,actor),leftEye=Bone(left,actor),rightEye=Bone(right,actor),
   materials=materials.ToArray(),vertexCount=mesh.vertexCount,mesh=mesh.name,meshPath=AssetDatabase.GetAssetPath(mesh),
   bones=skin.ToArray(),irisSamples=iris};
 }
 static Vector3 SkinWorld(Vector3 p,BoneWeight w,Transform[] bones,Matrix4x4[] bindposes)
 {
  Vector3 world=Vector3.zero;
  int[] indices={w.boneIndex0,w.boneIndex1,w.boneIndex2,w.boneIndex3};float[] values={w.weight0,w.weight1,w.weight2,w.weight3};
  for(int i=0;i<4;i++)if(values[i]>0&&indices[i]>=0&&indices[i]<bones.Length&&indices[i]<bindposes.Length&&bones[indices[i]])
   world+=(bones[indices[i]].localToWorldMatrix*bindposes[indices[i]]).MultiplyPoint3x4(p)*values[i];
  return world;
 }
 static void AddWeight(int index,float value,double[] sums,int[] counts){if(value>0&&index>=0&&index<sums.Length){sums[index]+=value;counts[index]++;}}
 static object Iris(string label,Vector2 target,SkinnedMeshRenderer renderer,Transform actor,Transform left,Transform right,
  Vector3[] vertices,Vector3[] normals,Vector2[] uv,BoneWeight[] weights,Transform[] bones,Vector3[] sourceVertices,Matrix4x4[] bindposes)
 {
  if(uv.Length!=vertices.Length)throw new InvalidOperationException("Eye UV/vertex count mismatch.");
  var indices=new int[uv.Length];for(int i=0;i<indices.Length;i++)indices[i]=i;
  Array.Sort(indices,(a,b)=>(uv[a]-target).sqrMagnitude.CompareTo((uv[b]-target).sqrMagnitude));
  int count=Math.Min(12,indices.Length);var samples=new object[count];Vector3 mean=Vector3.zero,normal=Vector3.zero;
  for(int n=0;n<count;n++){
   int i=indices[n];Vector3 world=SkinWorld(sourceVertices[i],weights[i],bones,bindposes);
   Vector3 bakeWithScale=renderer.transform.TransformPoint(vertices[i]);Vector3 bakeWithoutScale=Matrix4x4.TRS(renderer.transform.position,renderer.transform.rotation,Vector3.one).MultiplyPoint3x4(vertices[i]);
   Vector3 wn=i<normals.Length?renderer.transform.TransformDirection(normals[i]).normalized:Vector3.zero;
   mean+=world;normal+=wn;
   object weight=null;
   if(i<weights.Length){var w=weights[i];weight=new{indices=new[]{w.boneIndex0,w.boneIndex1,w.boneIndex2,w.boneIndex3},values=new[]{w.weight0,w.weight1,w.weight2,w.weight3}};}
   samples[n]=new{vertex=i,uv=V2(uv[i]),distanceUV=Vector2.Distance(uv[i],target),world=V(world),worldNormal=V(wn),bakeRaw=V(vertices[i]),bakeWithTransformScale=V(bakeWithScale),bakeWithoutTransformScale=V(bakeWithoutScale),bakeScaledResidual=Vector3.Distance(world,bakeWithScale),bakeUnscaledResidual=Vector3.Distance(world,bakeWithoutScale),weight};
  }
  if(count>0)mean/=count;normal.Normalize();
  Transform eye=left&&right?(Vector3.Distance(mean,left.position)<Vector3.Distance(mean,right.position)?left:right):left?left:right;
  Vector3 fromEye=eye?mean-eye.position:Vector3.zero;
  return new{label,worldMethod="CPU bone.localToWorld * bindpose weighted skinning; BakeMesh candidates recorded with residuals to avoid duplicate imported FBX scale",requestedUV=V2(target),nearestEye=eye?eye.name:null,meanWorld=V(mean),meanNormal=V(normal),
   normalDotActorForward=Vector3.Dot(normal,actor.forward),pupilOffsetFromEye=V(fromEye),
   pupilOffsetForward=Vector3.Dot(fromEye,actor.forward),pupilOffsetUp=Vector3.Dot(fromEye,actor.up),samples};
 }
}