#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using SecondPerson.UnityRuntime;

namespace SecondPerson.EditorTools
{
    // Build and structural checks are separate from playthrough evidence.
    public static class ChapterDelivery
    {
        public const string ScenePath = "Assets/SecondPerson/Scenes/ChapterOne.unity";
        [Serializable] public sealed class Audit
        {
            public string checkedUtc, unityVersion, scene;
            public bool playMode;
            public int renderers, triangles, lights, shadowLights, colliders, animations, missingScripts;
            public string[] hotspotIds, missingHotspots, duplicateHotspots, issues;
        }
        [Serializable] public sealed class BuildEvidence
        {
            public string startedUtc, finishedUtc, unityVersion, scene, output, result;
            public string[] errors;
            public int totalErrors, totalWarnings;
            public ulong bytes;
            public double seconds;
            public bool exeExists;
        }
        [MenuItem("第二人称/第一章/检查完整场景")]
        public static void AuditScene()
        {
            var a = Inspect();
            Directory.CreateDirectory("Evidence/Chapter");
            File.WriteAllText("Evidence/Chapter/scene-structure.json", JsonUtility.ToJson(a,true));
            if(a.issues.Length > 0) throw new InvalidOperationException(string.Join("\n",a.issues));
            Debug.Log("Chapter structure passed. This does not replace keyboard or route playthroughs.");
        }
        public static Audit Inspect()
        {
            var scene=SceneManager.GetActiveScene();
            var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
            var issues=new List<string>();
            var objects=all.SelectMany(t=>t.GetComponents<Interactable>()).ToArray();
            var ids=objects.Select(o=>o.stableId).Where(s=>!string.IsNullOrEmpty(s)).ToArray();
            var required=SecondPerson.ChapterCatalog.HotspotIds;
            var missing=required.Except(ids).ToArray();
            var duplicate=ids.GroupBy(s=>s).Where(g=>g.Count()>1).Select(g=>g.Key).ToArray();
            if(scene.path!=ScenePath) issues.Add("Expected the complete ChapterOne scene; actual="+scene.path);
            if(missing.Length>0) issues.Add("Missing chapter hotspots: "+string.Join(",",missing));
            if(duplicate.Length>0) issues.Add("Duplicate stable IDs: "+string.Join(",",duplicate));
            var session=all.Select(t=>t.GetComponent<LabSession>()).FirstOrDefault(s=>s);
            if(!session) issues.Add("No LabSession");
            else {
                if(!session.player || !session.view || !session.outputCamera || !session.assistant) issues.Add("Missing session/player/UI/camera/assistant binding");
                if(session.objects==null || required.Except(session.objects.Where(o=>o).Select(o=>o.stableId)).Any()) issues.Add("Session hotspot registry incomplete");
                var chapterField=typeof(LabSession).GetField("chapter");
                var chapter=chapterField?.GetValue(session) as Component;
                if(!chapter) issues.Add("No complete chapter controller binding");
                else foreach(string field in new[]{"workbench","officeSpawn","titleCamera","titleLookAt","openingCamera","openingLookAt","meetingCamera","meetingLookAt","director","reviewer","projectionText","noticeText","signatureText"}) {
                    var info=chapter.GetType().GetField(field);
                    if(info==null || !(info.GetValue(chapter) as UnityEngine.Object)) issues.Add("Missing chapter binding: "+field);
                }
            }
            var renders=all.SelectMany(t=>t.GetComponents<Renderer>()).ToArray();
            foreach(var r in renders) foreach(var m in r.sharedMaterials)
                if(!m || !m.shader || m.shader.name=="Hidden/InternalErrorShader") issues.Add("Missing material/shader: "+r.name);
            int missingScripts=all.Sum(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
            if(missingScripts!=0) issues.Add("Missing scripts: "+missingScripts);
            var anim=all.SelectMany(t=>t.GetComponents<Animator>()).ToArray();
            foreach(string name in new[]{"LinZhiyuan","Assistant","Director","Reviewer"})
                if(!anim.Any(a=>a.avatar && a.avatar.isHuman && (a.name.Contains(name)||a.avatar.name.Contains(name)))) issues.Add("Human avatar not found: "+name);
            foreach(var a in anim) if(a.avatar && !a.runtimeAnimatorController) issues.Add("No animation controller: "+a.name);
            var lights=all.SelectMany(t=>t.GetComponents<Light>()).ToArray();
            int triangles=all.Sum(t=> {var mf=t.GetComponent<MeshFilter>();return mf&&mf.sharedMesh?(int)(mf.sharedMesh.GetIndexCount(0)/3):0;});
            return new Audit{checkedUtc=DateTime.UtcNow.ToString("O"),unityVersion=Application.unityVersion,scene=scene.path,playMode=Application.isPlaying,renderers=renders.Length,triangles=triangles,lights=lights.Length,shadowLights=lights.Count(l=>l.shadows!=LightShadows.None),colliders=all.Sum(t=>t.GetComponents<Collider>().Length),animations=anim.Length,missingScripts=missingScripts,hotspotIds=ids,missingHotspots=missing,duplicateHotspots=duplicate,issues=issues.Distinct().ToArray()};
        }
        [MenuItem("第二人称/第一章/构建 Windows 完整章节")]
        public static void BuildWindows()
        {
            if(EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode before building.");
            if(!File.Exists(ScenePath)) throw new FileNotFoundException("Build the complete chapter scene first.",ScenePath);
            if(SceneManager.GetActiveScene().path!=ScenePath) EditorSceneManager.OpenScene(ScenePath);
            AuditScene();
            string output=Path.GetFullPath("Builds/Windows/SecondPerson.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var e=new BuildEvidence{startedUtc=DateTime.UtcNow.ToString("O"),unityVersion=Application.unityVersion,scene=ScenePath,output=output};
            // URP can cache the temporary Play-mode quality clone during shader preview.
            // Recollect build assets from the restored project settings before preprocessing.
            UnityEditor.Rendering.CoreBuildData.instance.Dispose();
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName=output,target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
            e.finishedUtc=DateTime.UtcNow.ToString("O");e.result=report.summary.result.ToString();
            e.totalErrors=report.summary.totalErrors;e.totalWarnings=report.summary.totalWarnings;e.bytes=report.summary.totalSize;e.seconds=report.summary.totalTime.TotalSeconds;e.exeExists=File.Exists(output);
            e.errors=report.steps.SelectMany(s=>s.messages).Where(m=>m.type==LogType.Error || m.type==LogType.Exception).Select(m=>m.content).ToArray();
            File.WriteAllText("Evidence/Chapter/windows-build.json",JsonUtility.ToJson(e,true));
            if(report.summary.result!=BuildResult.Succeeded || report.summary.totalErrors != 0 || !e.exeExists) throw new InvalidOperationException("Windows build failed; see Evidence/Chapter/windows-build.json");
            Debug.Log("Complete chapter Windows build succeeded: "+output);
        }
    }
}
#endif

