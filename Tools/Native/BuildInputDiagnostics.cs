using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class BuildInputDiagnostics
{
    public static object Run(string outputDirectory)
    {
        if (EditorApplication.isPlaying || EditorApplication.isCompiling)
            throw new InvalidOperationException("Stop Play and finish compilation first.");
        string root = Path.GetFullPath("Builds/InputAcceptance").TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        string output = Path.GetFullPath(outputDirectory);
        if (!output.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Diagnostic builds must stay in this project's Builds/InputAcceptance.");
        string executable = Path.Combine(output, "SecondPerson.exe");
        if (File.Exists(executable)) throw new IOException("Use a fresh build directory to preserve previous evidence.");
        Directory.CreateDirectory(output);
        UnityEditor.Rendering.CoreBuildData.instance.Dispose();
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new[] { "Assets/SecondPerson/Scenes/ChapterOne.unity" },
            locationPathName = executable,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development
        });
        var result = new {
            utc = DateTime.UtcNow.ToString("O"), unity = Application.unityVersion,
            result = report.summary.result.ToString(), errors = report.summary.totalErrors,
            warnings = report.summary.totalWarnings, bytes = report.summary.totalSize,
            seconds = report.summary.totalTime.TotalSeconds, output = executable,
            options = "Development only; no profiler connection or script debugging; enable logs with -input-diagnostics",
            messages = report.steps.SelectMany(s => s.messages).Where(m => m.type == LogType.Error || m.type == LogType.Exception).Select(m => m.content).ToArray()
        };
        File.WriteAllText(Path.Combine(output, "input-build.json"), Newtonsoft.Json.JsonConvert.SerializeObject(result, Newtonsoft.Json.Formatting.Indented));
        if (report.summary.result != BuildResult.Succeeded || report.summary.totalErrors != 0)
            throw new InvalidOperationException("Diagnostic build failed; see input-build.json.");
        return result;
    }
}