// External Pipeline script. Every gameplay action passes through actual Input System events.
// Prepare a fresh game normally at corridor (0,7.2); load ChapterInputDriver.Run(snapshot,{}) first.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using SecondPerson;
using SecondPerson.UnityRuntime;

public static class ChapterDemoInput
{
    static LabSession session;
    static MethodInfo inputRun, captureStart, captureStop;
    static FieldInfo captureController, captureOutput;
    static readonly List<object> steps = new List<object>();
    static DateTime beganUtc;
    static double beganGameTime;
    static bool ownsCapture;
    static string movieBase;
    static string evidenceFile;

    public static object Ready() => new { ready = true, requires = "ChapterInputIsolation, current ChapterInputDriver, and normal fresh Explore at (0,7.2). Run(90) records the demonstration." };

    public static async Task<object> Run(int seconds = 90)
    {
        if (seconds != 90) throw new ArgumentException("This demonstration is specified as one uninterrupted 90-second recording.");
        session = UnityEngine.Object.FindFirstObjectByType<LabSession>();
        Require(Application.isPlaying && session && session.chapter, "Enter the full chapter normally before recording.");
        Require(session.Phase == InputPhase.Explore, "Recording begins in normal Explore, not in a menu or action.");
        Require(session.Model.State.SensorLocation == SensorPosition.Rack && session.Model.State.Outcome == ChapterOutcome.None,
            "Prepare a fresh playthrough normally; this script will not reset game state.");
        Vector3 startPosition = session.player.transform.position;
        Require(Mathf.Abs(startPosition.x) < .8f && Mathf.Abs(startPosition.z - 7.2f) < .7f,
            "Walk normally to the central corridor outside the laboratory door, near (0,7.2), first.");
        inputRun = FindType("ChapterInputDriver").GetMethod("Run", BindingFlags.Public | BindingFlags.Static);
        Type captureType = FindType("SecondPerson.EditorTools.GameViewCapture");
        captureStart = captureType.GetMethod("Start", BindingFlags.Public | BindingFlags.Static);
        captureStop = captureType.GetMethod("Stop", BindingFlags.Public | BindingFlags.Static);
        captureController = captureType.GetField("controller", BindingFlags.NonPublic | BindingFlags.Static);
        captureOutput = captureType.GetField("outputBase", BindingFlags.NonPublic | BindingFlags.Static);
        Require(inputRun != null && captureStart != null && captureStop != null && captureController != null && captureOutput != null,
            "The loaded input driver / recorder contract differs from the checked source; stop and inspect it.");
        Require(captureController.GetValue(null) == null, "A recording is already active; this script will not replace or stop it.");
        string folder = Path.Combine(PortablePaths.EvidenceDirectory(Application.dataPath), "Recordings", "Input");
        Directory.CreateDirectory(folder);
        evidenceFile = Path.Combine(folder, "chapter-demo-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".json");
        steps.Clear(); ownsCapture = false; movieBase = null;
        beganUtc = DateTime.UtcNow; beganGameTime = Time.timeAsDouble;
        object before = Snapshot(); string result = "failed", failure = null;
        try
        {
            captureStart.Invoke(null, new object[] { (float)seconds });
            ownsCapture = true; movieBase = (string)captureOutput.GetValue(null);
            Mark("Recorder started", new { seconds, movieBase });
            if (!Application.isFocused)
            {
                var game = Resources.FindObjectsOfTypeAll<EditorWindow>().Single(w => w.GetType().FullName == "UnityEditor.GameView");
                game.Focus();
                await Input("one-time existing Game tab focus after Recorder setup", "wait", new { frames = 6 });
                Require(Application.isFocused, "Game tab focus did not restore actual application focus; no repeated focus stealing.");
            }
            if (session.Phase == InputPhase.Pause) await Click("继续");
            Require(Application.isFocused && session.Phase == InputPhase.Explore, "Recorder setup did not return to focused normal exploration.");
            await Walk("cross laboratory doorway", -2.3f, 7.2f);
            await Walk("laboratory centre aisle", -5.7f, 7.2f);
            await Walk("approach sensor rack", -7.6f, 8.3f);
            await Face("sensor_rack");
            await HoldUntil(12);
            await Interact("sensor_rack", InputPhase.Inspect);
            Require(session.inspection.image.gameObject.activeInHierarchy && session.inspection.inspectionCamera.enabled,
                "Sensor inspection preview did not become visible.");
            Rect preview = Box(session.inspection.image.rectTransform);
            Quaternion rotationBefore = session.inspection.pivot.rotation;
            float zoomBefore = Vector3.Distance(session.inspection.inspectionCamera.transform.position, session.inspection.pivot.position);
            await Input("rotate inspected sensor", "drag", new { fromX = preview.center.x - preview.width * .18f, fromY = preview.center.y,
                toX = preview.center.x + preview.width * .18f, toY = preview.center.y + preview.height * .10f, frames = 45 });
            Require(Quaternion.Angle(rotationBefore, session.inspection.pivot.rotation) > 5, "Actual preview drag did not rotate the object.");
            await Input("zoom inspected sensor", "scroll", new { x = preview.center.x, y = preview.center.y, dx = 0, dy = 120 });
            Require(Vector3.Distance(session.inspection.inspectionCamera.transform.position, session.inspection.pivot.position) < zoomBefore - .05f,
                "Actual preview scroll did not change zoom.");
            await HoldUntil(24);
            await Click("重置视角");
            await HoldUntil(28);
            await Click("取出 S-17");
            await WaitForExplore(10);
            Require(session.Model.State.SensorLocation == SensorPosition.Carried && session.Model.State.Events.Count(e => e.Id == "sensor_taken") == 1,
                "The normal reach action did not take exactly one sensor.");
            Mark("physical sensor take completed", Snapshot());
            await Walk("clear rack along table front", -6.1f, 6.7f);
            await Walk("approach assistant from south-west", -4.56f, 6.7f);
            await Face("assistant");
            await Interact("assistant", InputPhase.Dialogue);
            await HoldUntil(47);
            await Click("谈谈第三步推导");
            await HoldUntil(61);
            await Click("结束交流");
            Require(session.Phase == InputPhase.Explore && !session.orbit.cinematic, "Ending conversation did not restore the normal player camera.");
            Mark("normal camera restored", Snapshot());
            await Walk("return through laboratory aisle", -2.3f, 7.2f);
            await Walk("return through doorway to corridor", 0, 7.2f);
            await TurnTo(180);
            await HoldUntil(80);
            await TurnTo(0);
            Mark("required continuous demonstration actions complete", Snapshot());
            while (CaptureActive())
            {
                Require((DateTime.UtcNow - beganUtc).TotalSeconds < 360, "Recorder did not finish within the wall-clock watchdog.");
                await Input("wait for configured recording interval", "wait", new { frames = 30 });
            }
            string sidecar = movieBase + ".json";
            Require(File.Exists(sidecar), "Recorder ended without its actual capture sidecar.");
            JObject capture = JObject.Parse(File.ReadAllText(sidecar));
            Require((string)capture["stopReason"] == "configured_interval_completed", "Recorder stopped for a reason other than its configured interval: " + capture["stopReason"]);
            Require(File.Exists(movieBase + ".mp4") && new FileInfo(movieBase + ".mp4").Length > 0, "Recorder did not write a nonempty MP4.");
            result = "completed_inputs_movie_requires_decode_and_visual_review";
        }
        catch (Exception exception)
        {
            failure = exception.ToString();
            Mark("FAILED; stopping owned Recorder", new { failure, actual = Snapshot() });
        }
        finally
        {
            if (ownsCapture && CaptureActive())
            {
                try { captureStop.Invoke(null, null); }
                catch (Exception stopError) { failure = (failure ?? "") + "\nRecorder stop failed: " + stopError; result = "failed"; }
            }
            File.WriteAllText(evidenceFile, JsonConvert.SerializeObject(new { result, failure, requestedSeconds = seconds,
                startedUtc = beganUtc.ToString("O"), finishedUtc = DateTime.UtcNow.ToString("O"), movie = movieBase == null ? null : movieBase + ".mp4",
                scope = "One continuous Game View capture driven solely by real input events. No gameplay callbacks, Model, Phase, position, or Cinematic writes. Constant recording clock is not a real-time performance benchmark.",
                before, after = Snapshot(), steps = steps.ToArray() }, Formatting.Indented));
        }
        if (failure != null) throw new InvalidOperationException("Demo failed; actual evidence retained at " + evidenceFile + "\n" + failure);
        return new { result, evidence = evidenceFile, movie = movieBase + ".mp4", operations = steps.Count };
    }

    static Type FindType(string name)
    {
        Type found = AppDomain.CurrentDomain.GetAssemblies().Reverse().Select(a => a.GetType(name, false)).FirstOrDefault(t => t != null);
        if (found == null) throw new InvalidOperationException("Load the current " + name + " first; domain reloads unload prior Pipeline scripts.");
        return found;
    }
    static bool CaptureActive() { return captureController != null && captureController.GetValue(null) != null; }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    static object Snapshot()
    {
        return new { frame = Time.frameCount, gameTime = Time.timeAsDouble, focused = Application.isFocused, phase = session.Phase.ToString(),
            position = session.player.transform.position.ToString("F4"), yaw = session.orbit.yaw, pitch = session.orbit.pitch,
            camera = session.outputCamera.transform.position.ToString("F4"), cinematic = session.orbit.cinematic,
            sensor = session.Model.State.SensorLocation.ToString(), outcome = session.Model.State.Outcome.ToString(),
            title = session.view.heading.text, body = session.view.body.text, eventIds = session.Model.State.Events.Select(e => e.Id).ToArray() };
    }
    static void Mark(string name, object detail) { steps.Add(new { name, frame = Time.frameCount, gameTime = Time.timeAsDouble,
        recordedGameSeconds = Time.timeAsDouble - beganGameTime, wallSeconds = (DateTime.UtcNow - beganUtc).TotalSeconds, detail }); }
    static async Task<JObject> Input(string name, string operation, object args)
    {
        object before = Snapshot(); int firstFrame = Time.frameCount;
        object value = await (Task<object>)inputRun.Invoke(null, new object[] { operation, JsonConvert.SerializeObject(args) });
        JObject output = JObject.FromObject(value); string outcome = (string)output["outcome"];
        Mark(name, new { operation, args, outcome, firstFrame, finalFrame = Time.frameCount, before, after = Snapshot(),
            performedActions = output["performedActions"], inputPath = output["inputPath"] });
        Require(outcome == "completed" || outcome == "arrived", name + " failed through actual input: " + outcome);
        return output;
    }
    static async Task TurnTo(float yaw)
    {
        Require(session.Phase == InputPhase.Explore, "Mouse camera movement requires normal Explore.");
        for (int i = 0; i < 12; i++)
        {
            float angle = Mathf.DeltaAngle(session.orbit.yaw, yaw);
            if (Mathf.Abs(angle) < 1) break;
            await Input("normal mouse camera turn", "mouse-delta", new { dx = angle / (12 - i) / session.orbit.sensitivity, dy = 0 });
        }
    }
    static async Task Walk(string name, float x, float z)
    {
        Require(CaptureActive(), "Recorder stopped before required movement: " + name);
        Vector3 delta = new Vector3(x, 0, z) - new Vector3(session.player.transform.position.x, 0, session.player.transform.position.z);
        await TurnTo(Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg);
        await Input(name, "navigate-point", new { x, z, seconds = 15, tolerance = .23f });
    }
    static async Task Face(string id)
    {
        Interactable item = session.objects.Single(o => o && o.stableId == id);
        Vector3 delta = item.Focus - session.player.transform.position;
        await TurnTo(Mathf.Atan2(delta.x, delta.z) * Mathf.Rad2Deg);
        Require(item.AvailableFrom(session.player.transform, session.outputCamera.transform), "Target is not reachable / visible through normal interaction: " + id);
    }
    static async Task Interact(string id, InputPhase expected)
    {
        Require(CaptureActive(), "Recorder stopped before interaction: " + id);
        await Input("E interaction with " + id, "key", new { key = "E", frames = 3, settleFrames = 8 });
        Require(session.Phase == expected, "Expected " + expected + " after E on " + id + "; got " + session.Phase);
    }
    static async Task Click(string label) { Require(CaptureActive(), "Recorder stopped before visible button: " + label); await Input("click " + label, "click-label", new { label }); }
    static async Task HoldUntil(double recordedSeconds)
    {
        while (Time.timeAsDouble - beganGameTime < recordedSeconds)
        {
            Require(CaptureActive(), "Recorder stopped before reading dwell completed.");
            await Input("allow normal reading / observation", "wait", new { frames = 15 });
        }
    }
    static async Task WaitForExplore(double seconds)
    {
        double deadline = Time.timeAsDouble + seconds;
        while (session.Phase == InputPhase.Action && Time.timeAsDouble < deadline) await Input("wait for normal contact animation", "wait", new { frames = 3 });
        Require(session.Phase == InputPhase.Explore, "Contact did not return to exploration: " + session.view.toast.text);
    }
    static Rect Box(RectTransform rect)
    {
        Vector3[] corners = new Vector3[4]; rect.GetWorldCorners(corners);
        Canvas canvas = rect.GetComponentInParent<Canvas>(); Camera camera = canvas && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
        Vector2 a = RectTransformUtility.WorldToScreenPoint(camera, corners[0]), b = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
        return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
    }
}
