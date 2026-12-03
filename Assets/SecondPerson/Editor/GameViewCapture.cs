#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Recorder;
using UnityEditor.Recorder.Encoder;
using UnityEditor.Recorder.Input;
using UnityEngine;

namespace SecondPerson.EditorTools
{
    // Install only after com.unity.recorder 5.1.8 has resolved. Editor-only code.
    [InitializeOnLoad]
    public static class GameViewCapture
    {
        private static RecorderController controller;
        private static RecorderControllerSettings controllerSettings;
        private static MovieRecorderSettings movie;
        private static CaptureEvidence evidence;
        private static double startedAt;
        private static int startedFrame;
        private static string outputBase;

        [Serializable]
        private sealed class CaptureEvidence
        {
            public string source = "Unity Editor Play Mode Game View";
            public string recorderVersion = "5.1.8";
            public string editorVersion;
            public string startedUtc;
            public string finishedUtc;
            public string stopReason;
            public string outputFile;
            public string captureTiming = "Constant 30 fps; recording speed is not a real-time performance benchmark.";
            public int width = 1920;
            public int height = 1080;
            public int configuredFps = 30;
            public float requestedSeconds;
            public double wallSeconds;
            public int unityFramesDuringSession;
            public long outputBytes;
            public bool includesGameAudio = true;
            public bool fileExists;
        }

        static GameViewCapture()
        {
            EditorApplication.update += Update;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            AssemblyReloadEvents.beforeAssemblyReload += BeforeReload;
        }

        [MenuItem("Second Person/Recording/Save Game View PNG")]
        public static void SaveFrame()
        {
            if (!EditorApplication.isPlaying) throw new InvalidOperationException("Enter Play Mode before saving the real Game View.");
            string directory = Path.GetFullPath(Path.Combine(Application.dataPath,"../Evidence/GameView"));
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory,"game-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + ".png");
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("Actual Game View screenshot requested: " + path);
        }
        [MenuItem("Second Person/Recording/Start 70s Game View")]
        public static void Start70Seconds() => Start(70f);

        [MenuItem("Second Person/Recording/Start 5s smoke capture")]
        public static void StartSmokeCapture() => Start(5f);

        [MenuItem("Second Person/Recording/Start 70s Game View", true)]
        [MenuItem("Second Person/Recording/Start 5s smoke capture", true)]
        private static bool CanStart() => EditorApplication.isPlaying && controller == null;

        public static void Start(float seconds)
        {
            if (!EditorApplication.isPlaying)
                throw new InvalidOperationException("Enter Play Mode and show the Game View before recording.");
            if (controller != null)
                throw new InvalidOperationException("A Game View capture is already active.");
            if (seconds <= 0f)
                throw new ArgumentOutOfRangeException(nameof(seconds));

            var outputDirectory = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Evidence", "Recordings"));
            Directory.CreateDirectory(outputDirectory);
            outputBase = Path.Combine(outputDirectory, "SecondPerson_GameView_" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff"));
            controllerSettings = ScriptableObject.CreateInstance<RecorderControllerSettings>();
            controllerSettings.FrameRate = 30f;
            controllerSettings.FrameRatePlayback = FrameRatePlayback.Constant;
            controllerSettings.CapFrameRate = true;
            controllerSettings.ExitPlayMode = false;
            controllerSettings.SetRecordModeToTimeInterval(0f, seconds);

            movie = ScriptableObject.CreateInstance<MovieRecorderSettings>();
            movie.name = "SecondPerson continuous Game View";
            movie.Enabled = true;
            movie.EncoderSettings = new CoreEncoderSettings
            {
                Codec = CoreEncoderSettings.OutputCodec.MP4,
                EncodingQuality = CoreEncoderSettings.VideoEncodingQuality.High
            };
            movie.CaptureAlpha = false;
            movie.CaptureAudio = true;
            movie.ImageInputSettings = new GameViewInputSettings { OutputWidth = 1920, OutputHeight = 1080 };
            movie.OutputFile = outputBase;
            controllerSettings.AddRecorderSettings(movie);
            controller = new RecorderController(controllerSettings);
            evidence = new CaptureEvidence
            {
                editorVersion = Application.unityVersion,
                startedUtc = DateTime.UtcNow.ToString("O"),
                requestedSeconds = seconds,
                outputFile = outputBase + ".mp4"
            };
            startedAt = EditorApplication.timeSinceStartup;
            startedFrame = Time.frameCount;
            try
            {
                controller.PrepareRecording();
                if (!controller.StartRecording())
                    throw new InvalidOperationException("Unity Recorder could not start. Inspect the Unity Console for the specific encoder/input error.");
                Debug.Log("[GameViewCapture] Started uninterrupted Game View recording: " + evidence.outputFile);
            }
            catch
            {
                Finish("start_failed");
                throw;
            }
        }

        [MenuItem("Second Person/Recording/Stop Game View capture")]
        public static void Stop() => Finish("stopped_manually");

        [MenuItem("Second Person/Recording/Stop Game View capture", true)]
        private static bool CanStop() => controller != null;

        private static void Update()
        {
            if (controller != null && !controller.IsRecording())
                Finish("configured_interval_completed");
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingPlayMode)
                Finish("play_mode_exited");
        }

        private static void BeforeReload() => Finish("assembly_reload");

        private static void Finish(string reason)
        {
            if (controller == null) return;
            var activeController = controller;
            controller = null;
            try
            {
                activeController.StopRecording();
            }
            finally
            {
                evidence.finishedUtc = DateTime.UtcNow.ToString("O");
                evidence.stopReason = reason;
                evidence.wallSeconds = EditorApplication.timeSinceStartup - startedAt;
                evidence.unityFramesDuringSession = Math.Max(0, Time.frameCount - startedFrame);
                evidence.fileExists = File.Exists(evidence.outputFile);
                evidence.outputBytes = evidence.fileExists ? new FileInfo(evidence.outputFile).Length : 0;
                File.WriteAllText(outputBase + ".json", JsonUtility.ToJson(evidence, true));
                Debug.Log("[GameViewCapture] Finished (" + reason + "): " + evidence.outputFile + "; bytes=" + evidence.outputBytes);
                if (movie != null) UnityEngine.Object.DestroyImmediate(movie);
                if (controllerSettings != null) UnityEngine.Object.DestroyImmediate(controllerSettings);
                movie = null;
                controllerSettings = null;
                evidence = null;
            }
        }
    }
}
#endif
