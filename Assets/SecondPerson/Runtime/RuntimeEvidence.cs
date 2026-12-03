using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SecondPerson.UnityRuntime
{
    // Captures the rendered game, never a concept render or a hidden beauty camera.
    public sealed class RuntimeEvidence : MonoBehaviour
    {
        [Serializable] sealed class FrameSummary
        {
            public string source;
            public string scene, unityVersion, quality;
            public float renderScale;
            public int targetFrameRate, focusedFrames;
            public string timing = "Unscaled real player-frame deltas; excludes fixed-clock Recorder frames, warmup, menus and pauses.";
            public string graphics;
            public string processor;
            public int memoryMB;
            public int width;
            public int height;
            public string shadows;
            public int vsync;
            public int frames;
            public float measuredPlaySeconds;
            public float averageFPS;
            public float p99FrameMilliseconds;
        }
        readonly List<float> frames = new List<float>();
        float elapsed, warmup;
        int focusedFrames;
        bool written;
        LabSession session;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Install()
        {
            var active = UnityEngine.Object.FindFirstObjectByType<LabSession>();
            if (active && !active.GetComponent<RuntimeEvidence>()) active.gameObject.AddComponent<RuntimeEvidence>();
        }
        string Folder { get { return PortablePaths.EvidenceDirectory(Application.dataPath); } }
        void Awake() { session = GetComponent<LabSession>(); }
        void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f12Key.wasPressedThisFrame)
            {
                Directory.CreateDirectory(Folder);
                string path = Path.Combine(Folder,"game-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + ".png");
                ScreenCapture.CaptureScreenshot(path);
                Debug.Log("Actual game screenshot requested: " + path);
            }
            if (!session || written || (session.Phase != InputPhase.Explore && session.Phase != InputPhase.Action)) return;
            if (Time.captureDeltaTime > 0f) return; // Recorder controls the clock: never present that as performance.
            float duration = Time.unscaledDeltaTime;
            warmup += duration; if (warmup < 2f || duration <= 0f) return;
            if (Application.isFocused) focusedFrames++;
            frames.Add(duration); elapsed += duration;
            if (elapsed >= 60) Write();
        }
        void Write()
        {
            if (frames.Count < 2) return;
            Directory.CreateDirectory(Folder);
            frames.Sort();
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            var detail = UnityEngine.Object.FindFirstObjectByType<LowResolutionWorld>();
            var report = new FrameSummary {
                source = Application.isEditor ? "Unity Game View, exploration/action frames only" : "Windows player, exploration/action frames only",
                scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, unityVersion = Application.unityVersion,
                quality = detail ? LowResolutionWorld.QualityName(detail.Mode) : "Project default", renderScale = urp ? urp.renderScale : 1f,
                targetFrameRate = Application.targetFrameRate, focusedFrames = focusedFrames,
                graphics = SystemInfo.graphicsDeviceName, processor = SystemInfo.processorType, memoryMB = SystemInfo.systemMemorySize,
                width = Screen.width, height = Screen.height, shadows = QualitySettings.shadows.ToString(), vsync = QualitySettings.vSyncCount,
                frames = frames.Count, measuredPlaySeconds = elapsed, averageFPS = frames.Count / elapsed,
                p99FrameMilliseconds = frames[Mathf.Min(frames.Count - 1,(int)(frames.Count * .99f))] * 1000
            };
            File.WriteAllText(Path.Combine(Folder,"frame-times-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + ".json"), JsonUtility.ToJson(report,true));
            written = true;
        }
    }
}

