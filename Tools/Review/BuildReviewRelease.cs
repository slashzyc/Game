using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
public static class BuildReviewRelease {
 public static object Run(string name){
  if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||EditorUtility.scriptCompilationFailed)throw new InvalidOperationException("Stop Play and finish successful import/compilation first");
  foreach(bool editor in new[]{false,true}) {
   var sources=Directory.GetFiles("Assets/SecondPerson","*.cs",SearchOption.AllDirectories).Where(p=>p.Replace('\\','/').Contains("/Editor/")==editor).ToArray();
   string assembly=Path.Combine("Library","ScriptAssemblies",editor?"Assembly-CSharp-Editor.dll":"Assembly-CSharp.dll");
   if(sources.Any(p=>File.GetLastWriteTimeUtc(p)>File.GetLastWriteTimeUtc(assembly)))throw new InvalidOperationException("Newer source has not reached the compiled Editor assemblies. Refresh and finish compilation before building.");
  }
  if(string.IsNullOrEmpty(name)||name.Any(c=>!char.IsLetterOrDigit(c)&&c!='-'&&c!='_'))throw new ArgumentException("Simple version directory required");
  string output=Path.GetFullPath(Path.Combine("Builds","ReviewRelease",name));
  if(Directory.Exists(output))throw new IOException("Preserve previous build; use fresh name");
  Directory.CreateDirectory(output);UnityEditor.Rendering.CoreBuildData.instance.Dispose();
  var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/SecondPerson/Scenes/ChapterOne.unity"},locationPathName=Path.Combine(output,"SecondPerson.exe"),target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
  var result=new{utc=DateTime.UtcNow.ToString("O"),unity=Application.unityVersion,result=report.summary.result.ToString(),errors=report.summary.totalErrors,warnings=report.summary.totalWarnings,bytes=report.summary.totalSize,seconds=report.summary.totalTime.TotalSeconds,output,options="Release; acceptance runner is inert unless explicit local test profile flags are supplied",messages=report.steps.SelectMany(s=>s.messages).Where(m=>m.type==LogType.Error||m.type==LogType.Exception||m.type==LogType.Warning).Select(m=>m.content).ToArray()};
  File.WriteAllText(Path.Combine(output,"review-build.json"),Newtonsoft.Json.JsonConvert.SerializeObject(result,Newtonsoft.Json.Formatting.Indented));
  if(report.summary.result!=BuildResult.Succeeded||report.summary.totalErrors!=0)throw new Exception("Build failed; see review-build.json");return result;
 }
}