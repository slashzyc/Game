using System;using System.Linq;using System.Reflection;using System.Threading.Tasks;
public static class MotionReviewCombined {
 public static object Ready()=>new{ready=true};
 static Type Find(string n)=>AppDomain.CurrentDomain.GetAssemblies().Reverse().Select(a=>a.GetType(n,false)).First(t=>t!=null);
 public static async Task<object> Run(){
  var trace=(Task<object>)Find("MotionContactTrace").GetMethod("Run").Invoke(null,new object[]{38f});
  var movie=(Task<object>)Find("ChapterMotionAcceptance").GetMethod("Run").Invoke(null,null);
  await Task.WhenAll(trace,movie);return new{mesh=trace.Result,movie=movie.Result,scope="Read-only shoe mesh trace concurrent with ordinary virtual-key movement recording. Includes mesh sampling overhead; do not use for performance."};
 }
}