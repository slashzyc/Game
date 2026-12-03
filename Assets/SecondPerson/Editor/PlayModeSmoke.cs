using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using SecondPerson.UnityRuntime;

namespace SecondPerson.EditorTools
{
    // Exercises the real scene and its existing menu buttons. This is only an
    // entry-flow smoke check, not spatial, contact-animation or route validation.
    [InitializeOnLoad]
    public static class PlayModeSmoke
    {
        const string Key = "SecondPerson.PlaySmoke";
        static int step;
        static double next;
        static readonly List<string> errors = new List<string>();
        [Serializable] sealed class Result
        {
            public string scope = "Real Unity Play Mode: title, opening skip and exploration entry via existing UI buttons only. Not interaction/route/visual acceptance.";
            public string editor;
            public string timeUtc;
            public string phase;
            public bool openingRecorded;
            public bool checkpointExists;
            public string[] errors;
        }
        static PlayModeSmoke()
        {
            EditorApplication.playModeStateChanged += State;
            Application.logMessageReceived += Log;
        }
        [MenuItem("第二人称/验证/运行开场实机检查")]
        public static void Begin()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop the current Play session before the smoke check.");
            ChapterWorldBuilder.Build();
            SessionState.SetBool(Key, true);
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            EditorApplication.EnterPlaymode();
        }
        static void State(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Key, false))
            {
                errors.Clear(); step = 0; next = EditorApplication.timeSinceStartup + 5;
                EditorApplication.update -= Tick;
                EditorApplication.update += Tick;
            }
            if (state == PlayModeStateChange.ExitingPlayMode) Stop();
        }
        static void Log(string message, string trace, LogType type)
        {
            if (SessionState.GetBool(Key, false) && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)) errors.Add(message);
        }
        static void Tick()
        {
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + 4;
            try
            {
                var session = UnityEngine.Object.FindFirstObjectByType<LabSession>();
                if (!session) throw new InvalidOperationException("LabSession was not created in Play Mode.");
                if (step == 0) { Require(session.Phase == InputPhase.Title, "Expected title screen"); Capture("01-title.png"); }
                else if (step == 1) Click(session, "开始新的记录");
                else if (step == 2) { Require(session.Phase == InputPhase.Opening, "Expected opening"); Capture("02-opening.png"); }
                else if (step == 3) Click(session, "结束开场，开始调查");
                else if (step == 4) { Require(session.Phase == InputPhase.Explore, "Expected exploration after opening"); Capture("03-exploration.png"); }
                else
                {
                    Write(session);
                    Stop();
                    Debug.Log("Play Mode entry smoke check completed; inspect screenshots before visual acceptance.");
                }
                step++;
            }
            catch (Exception e)
            {
                errors.Add(e.ToString());
                Write(UnityEngine.Object.FindFirstObjectByType<LabSession>());
                Stop();
                Debug.LogError("Play Mode entry smoke check failed: " + e.Message);
            }
        }
        static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        static void Click(LabSession session, string label)
        {
            foreach (var container in new[] { session.view.choices, session.view.footerChoices })
            {
                if (!container) continue;
                foreach (var button in container.GetComponentsInChildren<Button>())
                {
                    TMP_Text caption = button.GetComponentInChildren<TMP_Text>();
                    if (button.gameObject.activeInHierarchy && button.interactable && caption && caption.text == label)
                    { button.onClick.Invoke(); return; }
                }
            }
            throw new InvalidOperationException("Visible menu choice missing: " + label);
        }
        static string EvidenceFolder { get { return Path.Combine(PortablePaths.EvidenceDirectory(Application.dataPath), "GameView"); } }
        static void Capture(string filename)
        {
            Directory.CreateDirectory(EvidenceFolder);
            ScreenCapture.CaptureScreenshot(Path.Combine(EvidenceFolder, filename));
        }
        static void Write(LabSession session)
        {
            Directory.CreateDirectory(EvidenceFolder);
            var result = new Result { editor = Application.unityVersion, timeUtc = DateTime.UtcNow.ToString("O"),
                phase = session ? session.Phase.ToString() : "No session", openingRecorded = session && session.Model != null && session.Model.HasEvent("opening_refusal"),
                checkpointExists = CheckpointStore.Exists, errors = errors.ToArray() };
            File.WriteAllText(Path.Combine(EvidenceFolder, "entry-smoke.json"), JsonUtility.ToJson(result,true));
        }
        static void Stop()
        {
            SessionState.SetBool(Key, false);
            EditorApplication.update -= Tick;
        }
    }
}
