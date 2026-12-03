using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using SecondPerson.UnityRuntime;
public static class ContactInputTrace {
 public static object Describe(){return new{entry="Run(string visibleConfirmationLabel)",scope="real input plus read-only arm/finger/camera samples"};}
 static object Point(Transform bone){return bone?(object)new{x=bone.position.x,y=bone.position.y,z=bone.position.z}:null;}
 static object Direction(Transform from,Transform to){if(!from||!to)return null;Vector3 d=(to.position-from.position).normalized;return new{x=d.x,y=d.y,z=d.z};}
 static float? Distance(Transform bone,Transform target){return bone&&target?(float?)Vector3.Distance(bone.position,target.position):null;}
 static float? VerticalGap(Transform bone,Transform target){return bone&&target?(float?)(bone.position.y-target.position.y):null;}
 public static async Task<object> Run(string label) {
  var s=UnityEngine.Object.FindFirstObjectByType<LabSession>();
  var a=s.player.animator; var upper=a.GetBoneTransform(HumanBodyBones.RightUpperArm);var elbow=a.GetBoneTransform(HumanBodyBones.RightLowerArm);var hand=a.GetBoneTransform(HumanBodyBones.RightHand);
  var indexBase=a.GetBoneTransform(HumanBodyBones.RightIndexProximal);var indexMiddle=a.GetBoneTransform(HumanBodyBones.RightIndexIntermediate);var indexDistal=a.GetBoneTransform(HumanBodyBones.RightIndexDistal);
  var middleBase=a.GetBoneTransform(HumanBodyBones.RightMiddleProximal);var middleMiddle=a.GetBoneTransform(HumanBodyBones.RightMiddleIntermediate);var middleDistal=a.GetBoneTransform(HumanBodyBones.RightMiddleDistal);
  var type=AppDomain.CurrentDomain.GetAssemblies().Reverse().Select(x=>x.GetType("ChapterInputDriver")).FirstOrDefault(x=>x!=null);
  var click=(Task<object>)type.GetMethod("Run").Invoke(null,new object[]{"click-label",Newtonsoft.Json.JsonConvert.SerializeObject(new{label})});
  var points=new List<object>();var end=DateTime.UtcNow.AddSeconds(4);int frame=-1;float minimum=float.MaxValue;string peakImage=null;int peakFrame=-1;
  while(DateTime.UtcNow<end){if(Time.frameCount!=frame){frame=Time.frameCount;var target=s.contact.target;float distance=target?Vector3.Distance(hand.position,target.position):-1;if(target)minimum=Mathf.Min(minimum,distance);if(target&&s.contact.weight>=.9999f&&peakImage==null){var directory=System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,"../Evidence/ChapterTests/ContactFrames"));System.IO.Directory.CreateDirectory(directory);peakImage=System.IO.Path.Combine(directory,"contact-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".png");peakFrame=Time.frameCount;ScreenCapture.CaptureScreenshot(peakImage);}points.Add(new{frame,phase=s.Phase.ToString(),weight=s.contact.weight,hand=hand.position.ToString("F4"),
   indexProximal=Point(indexBase),indexIntermediate=Point(indexMiddle),indexDistal=Point(indexDistal),
   middleProximal=Point(middleBase),middleIntermediate=Point(middleMiddle),middleDistal=Point(middleDistal),
   wristToIndexBase=Direction(hand,indexBase),indexChainDirection=Direction(indexBase,indexDistal),
   wristToMiddleBase=Direction(hand,middleBase),middleChainDirection=Direction(middleBase,middleDistal),
   indexDistalTargetDistance=Distance(indexDistal,target),middleDistalTargetDistance=Distance(middleDistal,target),
   indexDistalVerticalGap=VerticalGap(indexDistal,target),middleDistalVerticalGap=VerticalGap(middleDistal,target),
   cameraPosition=Point(s.outputCamera.transform),cameraForward=new{x=s.outputCamera.transform.forward.x,y=s.outputCamera.transform.forward.y,z=s.outputCamera.transform.forward.z},
   shoulder=upper.position.ToString("F4"),elbow=elbow.position.ToString("F4"),armLength=Vector3.Distance(upper.position,elbow.position)+Vector3.Distance(elbow.position,hand.position),target=target?target.position.ToString("F4"):null,distance,position=s.player.transform.position.ToString("F4")});}await Task.Delay(3);}
  await click;return new{fingerEvidenceScope="World positions of named humanoid finger joints and wrist-to-finger / proximal-to-distal directions. Distal bones are joints, not measured fingertip contact; signed vertical gap uses the target world Y. This trace does not certify visible paper contact.",minimumHandDistance=minimum,peakImage,peakFrame,sensor=s.Model.State.SensorLocation.ToString(),calibrated=s.Model.State.Calibrated,powerOn=s.Model.State.PowerOn,slots=s.Model.State.TimeSlots,samples=s.Model.State.Samples,experimentCount=s.Model.State.Experiments.Count,outcome=s.Model.State.Outcome.ToString(),outcomeEvents=s.Model.State.Events.Count(e=>e.Id=="chapter_outcome"),phase=s.Phase.ToString(),toast=s.view.toast.text,points};
 }
}


