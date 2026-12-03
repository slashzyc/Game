using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Optional one-shot diagnostic render, not normal Game View or gameplay evidence.
public static class FaceMacroCapture
{
 public static object Run(string actorName="LinZhiyuan")
 {
  Animator animator=null;
  foreach(var candidate in UnityEngine.Object.FindObjectsByType<Animator>(FindObjectsSortMode.None))
   if(candidate.isHuman&&candidate.name==actorName){if(animator)throw new InvalidOperationException("Actor name is ambiguous.");animator=candidate;}
  if(!animator)throw new InvalidOperationException("Active humanoid not found: "+actorName);
  var left=animator.GetBoneTransform(HumanBodyBones.LeftEye);var right=animator.GetBoneTransform(HumanBodyBones.RightEye);var head=animator.GetBoneTransform(HumanBodyBones.Head);
  if(!left||!right||!head)throw new InvalidOperationException("Head and both eye mappings required.");
  Vector3 target=(left.position+right.position)*.5f+animator.transform.up*.012f;
  string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../Evidence/CharacterFace"));
  Directory.CreateDirectory(folder);
  string stem="DIAGNOSTIC_UnityFace_"+actorName+"_"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff");
  string path=Path.Combine(folder,stem+".png");string metadata=Path.Combine(folder,stem+".json");
  GameObject temporary=null;RenderTexture texture=null;Texture2D pixels=null;RenderTexture prior=RenderTexture.active;
  try{
   temporary=new GameObject("TemporaryFaceDiagnosticCamera");temporary.hideFlags=HideFlags.HideAndDontSave;
   var camera=temporary.AddComponent<Camera>();camera.enabled=false;camera.orthographic=true;camera.orthographicSize=.17f;camera.aspect=1;
   camera.nearClipPlane=.01f;camera.farClipPlane=2f;camera.allowHDR=false;camera.allowMSAA=false;
   camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.025f,.035f,.045f,1);
   // Include each actual actor child layer; FBX reimport can add a child still on its default layer.
   camera.cullingMask=0;foreach(var renderer in animator.GetComponentsInChildren<Renderer>(true))camera.cullingMask|=1<<renderer.gameObject.layer;
   camera.transform.position=target+animator.transform.forward*.55f;
   camera.transform.rotation=Quaternion.LookRotation(target-camera.transform.position,animator.transform.up);
   var data=camera.GetUniversalAdditionalCameraData();data.renderType=CameraRenderType.Base;data.renderPostProcessing=false;
   data.requiresColorTexture=false;data.requiresDepthTexture=false;data.renderShadows=true;
   texture=RenderTexture.GetTemporary(512,512,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.sRGB);
   var request=new UniversalRenderPipeline.SingleCameraRequest{destination=texture};
   if(!RenderPipeline.SupportsRenderRequest(camera,request))throw new InvalidOperationException("Current pipeline does not support URP SingleCameraRequest.");
   RenderPipeline.SubmitRenderRequest(camera,request);
   RenderTexture.active=texture;
   pixels=new Texture2D(512,512,TextureFormat.RGBA32,false);pixels.ReadPixels(new Rect(0,0,512,512),0,0,false);pixels.Apply(false,false);
   File.WriteAllBytes(path,pixels.EncodeToPNG());
   var pipeline=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
   File.WriteAllText(metadata,JsonConvert.SerializeObject(new {
    utc=DateTime.UtcNow.ToString("O"),frame=Time.frameCount,actor=actorName,image=path,
    scope="DIAGNOSTIC render from a temporary camera, not normal Game View. Current actor mesh/material/pose and existing scene lights; actual actor child layers; post-processing off. No product cameras, model state, actor transforms or animation state changed.",
    outputSize=new[]{512,512},pipelineRenderScale=pipeline?pipeline.renderScale:1f,
    cameraPosition=V(camera.transform.position),cameraForward=V(camera.transform.forward),target=V(target),
    leftEye=V(left.position),rightEye=V(right.position),actorForward=V(animator.transform.forward)
   },Formatting.Indented));
   return new{path,metadata,scope="diagnostic render, not Game View"};
  } finally{
   RenderTexture.active=prior;
   if(pixels)UnityEngine.Object.DestroyImmediate(pixels);
   if(texture)RenderTexture.ReleaseTemporary(texture);
   if(temporary)UnityEngine.Object.DestroyImmediate(temporary);
  }
 }
 static float[] V(Vector3 v)=>new[]{v.x,v.y,v.z};
}