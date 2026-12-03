using System;
using System.IO;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEditor;
public static class GlassesRuntimeProbe
{
 static float[] V(Vector3 v)=>new[]{v.x,v.y,v.z};
 public static object Run(){
  var rows=new List<object>();
  foreach(var renderer in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None)){
   if(!renderer.name.StartsWith("Glasses"))continue;
   try{
    Mesh mesh=null;var skin=renderer as SkinnedMeshRenderer;var filter=renderer.GetComponent<MeshFilter>();if(skin)mesh=skin.sharedMesh;else if(filter)mesh=filter.sharedMesh;
    var materials=new List<object>();foreach(var m in renderer.sharedMaterials)materials.Add(m?(object)new{name=m.name,path=AssetDatabase.GetAssetPath(m),shader=m.shader?m.shader.name:null,cull=m.HasProperty("_Cull")?m.GetFloat("_Cull"):-1,alpha=m.HasProperty("_BaseColor")?m.GetColor("_BaseColor").a:-1}:null);
    var bones=new List<object>();var weightTotals=new List<object>();Vector3 worldCenter=Vector3.zero;
    if(skin&&mesh){
     Transform[] bs=skin.bones;Matrix4x4[] bp=mesh.bindposes;BoneWeight[] ws=mesh.boneWeights;Vector3[] vs=mesh.vertices;
     var totals=new float[bs.Length];for(int j=0;j<vs.Length;j++){var w=ws[j];int[] ix={w.boneIndex0,w.boneIndex1,w.boneIndex2,w.boneIndex3};float[] values={w.weight0,w.weight1,w.weight2,w.weight3};
      for(int k=0;k<4;k++)if(values[k]>0&&ix[k]<bs.Length&&ix[k]<bp.Length&&bs[ix[k]]){totals[ix[k]]+=values[k];worldCenter+=(bs[ix[k]].localToWorldMatrix*bp[ix[k]]).MultiplyPoint3x4(vs[j])*values[k];}
     }if(vs.Length>0)worldCenter/=vs.Length;
     for(int i=0;i<bs.Length;i++)bones.Add(new{index=i,name=bs[i]?bs[i].name:null,world=bs[i]?V(bs[i].position):null,totalWeight=totals[i]});
    }else if(mesh){foreach(var v in mesh.vertices)worldCenter+=renderer.transform.TransformPoint(v);worldCenter/=mesh.vertexCount;}
    rows.Add(new{name=renderer.name,type=renderer.GetType().Name,active=renderer.gameObject.activeInHierarchy,enabled=renderer.enabled,forceRenderingOff=renderer.forceRenderingOff,shadowMode=renderer.shadowCastingMode.ToString(),
     layer=renderer.gameObject.layer,parent=renderer.transform.parent?renderer.transform.parent.name:null,position=V(renderer.transform.position),localPosition=V(renderer.transform.localPosition),lossyScale=V(renderer.transform.lossyScale),
     boundsCenter=V(renderer.bounds.center),boundsSize=V(renderer.bounds.size),cpuWorldCenter=V(worldCenter),mesh=mesh?mesh.name:null,meshPath=mesh?AssetDatabase.GetAssetPath(mesh):null,vertices=mesh?mesh.vertexCount:0,
     rootBone=skin&&skin.rootBone?skin.rootBone.name:null,updateWhenOffscreen=skin&&skin.updateWhenOffscreen,bones=bones.ToArray(),materials=materials.ToArray()});
   }catch(Exception ex){rows.Add(new{name=renderer.name,error=ex.ToString()});}
  }
  string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../Evidence/CharacterFace"));Directory.CreateDirectory(folder);
  string path=Path.Combine(folder,"glasses-runtime-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".json");
  File.WriteAllText(path,JsonConvert.SerializeObject(new{frame=Time.frameCount,rows=rows.ToArray()},Formatting.Indented));return new{path,count=rows.Count};
 }
}