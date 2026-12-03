// External demo setup. Load Run("snapshot") first, then invoke Run("prepare") inside ChapterInputIsolation.
// Every gameplay mutation uses the current ChapterInputDriver; no direct Model/Phase/transform/callback writes.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using SecondPerson;
using SecondPerson.UnityRuntime;

public static class ChapterDemoPrepare
{
    static LabSession session;
    static MethodInfo input;
    static List<object> actions;
    static Type Find(string name)
    {
        var type = AppDomain.CurrentDomain.GetAssemblies().Reverse().Select(a => a.GetType(name, false)).FirstOrDefault(t => t != null);
        if (type == null) throw new InvalidOperationException("Load current " + name + " first.");
        return type;
    }
    static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    static object State()
    {
        if (!session) return new { loaded = true, playing = Application.isPlaying };
        return new { loaded = true, playing = Application.isPlaying, focused = Application.isFocused, frame = Time.frameCount,
            phase = session.Phase.ToString(), position = session.player.transform.position.ToString("F4"),
            yaw = session.orbit.yaw, pitch = session.orbit.pitch, sensor = session.Model.State.SensorLocation.ToString(),
            outcome = session.Model.State.Outcome.ToString(), eventIds = session.Model.State.Events.Select(e => e.Id).ToArray() };
    }
    public static async Task<object> Run(string operation)
    {
        session = UnityEngine.Object.FindFirstObjectByType<LabSession>();
        if (operation == "snapshot") return new { operation, state = State(), requires = "Run(prepare) inside current ChapterInputIsolation with current ChapterInputDriver loaded" };
        Need(operation == "prepare", "Use snapshot or prepare.");
        Need(Application.isPlaying && session && session.chapter, "Running full chapter required.");
        Need(Application.isFocused, "Actual Game View focus must be restored before normal-input preparation.");
        Type driver = Find("ChapterInputDriver");
        Need(driver.GetField("TestKeyboard").GetValue(null) != null && driver.GetField("TestMouse").GetValue(null) != null,
            "ChapterInputIsolation must own dedicated input devices during preparation.");
        Need((bool)Find("ChapterInputIsolation").GetField("running", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null),
            "Invoke preparation through ChapterInputIsolation.Run.");
        input = driver.GetMethod("Run", BindingFlags.Static | BindingFlags.Public);
        Need(input != null, "Current input driver Run method missing.");
        Need(session.Phase == InputPhase.Title || session.Phase == InputPhase.Pause || session.Phase == InputPhase.Explore || session.Phase == InputPhase.Ending,
            "Preparation begins from an observed Title/Pause/Explore/Ending; resolve other live UI normally first.");
        string folder = Path.Combine(PortablePaths.EvidenceDirectory(Application.dataPath), "Recordings", "Input");
        Directory.CreateDirectory(folder);
        string evidence = Path.Combine(folder, "chapter-demo-prepare-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".json");
        object before = State(); actions = new List<object>(); string result = "failed", failure = null;
        try
        {
            if (session.Phase == InputPhase.Explore) await Do("pause exploration", "key", new { key = "Escape", frames = 3, settleFrames = 8 }, "Pause");
            if (session.Phase == InputPhase.Ending && !VisibleButton("返回标题")) await Click("转到本次记录", "Ending");
            if (session.Phase != InputPhase.Title) await Click("返回标题", "Title");
            await Click("开始新的记录", "Opening");
            await Click("继续", "Opening");
            await Click("继续", "Opening");
            await Click("开始调查", "Explore");
            Need(session.Model.State.Outcome == ChapterOutcome.None && session.Model.State.SensorLocation == SensorPosition.Rack &&
                session.Model.State.Events.Count(e => e.Id == "opening_refusal") == 1, "Fresh opening did not produce its actual starting state.");
            await Walk(4, 0);
            await Walk(0, 0);
            await Walk(0, 7.2f);
            await Do("frame corridor normally", "mouse-delta", new { dx = Mathf.DeltaAngle(session.orbit.yaw, 0) / session.orbit.sensitivity,
                dy = (session.orbit.pitch - 12) / session.orbit.sensitivity }, "Explore");
            Vector3 p = session.player.transform.position;
            Need(Mathf.Abs(p.x) < .4f && Mathf.Abs(p.z - 7.2f) < .4f, "Normal walking did not reach the corridor start.");
            Need(Mathf.Abs(Mathf.DeltaAngle(session.orbit.yaw, 0)) < 1 && Mathf.Abs(session.orbit.pitch - 12) < 1,
                "Normal mouse input did not reach the requested framing.");
            Need(Application.isFocused && session.Phase == InputPhase.Explore && session.Model.State.SensorLocation == SensorPosition.Rack &&
                session.Model.State.Outcome == ChapterOutcome.None, "Demo preconditions changed during preparation.");
            result = "prepared_by_normal_inputs";
        }
        catch (Exception e) { failure = e.ToString(); }
        finally
        {
            File.WriteAllText(evidence, JsonConvert.SerializeObject(new { result, failure, before, after = State(), actions,
                scope = "Fresh opening and corridor route via actual InputSystem events under ChapterInputIsolation; no Recorder started; no product state writes." }, Formatting.Indented));
        }
        if (failure != null) throw new InvalidOperationException("Demo preparation failed; evidence=" + evidence + "\n" + failure);
        return new { result, evidence, after = State(), next = "Run the 90-second demo under ChapterInputIsolation after harmless preloading of its target method." };
    }
    static bool VisibleButton(string label)
    {
        return UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(b => b.gameObject.activeInHierarchy && b.interactable &&
            b.GetComponentInChildren<TMP_Text>(true) && b.GetComponentInChildren<TMP_Text>(true).text == label);
    }
    static Task Click(string label, string phase) { return Do("click " + label, "click-label", new { label }, phase); }
    static Task Walk(float x, float z) { return Do("walk normally to " + x + "," + z, "navigate-point", new { x, z, seconds = 22, tolerance = .22f }, "Explore"); }
    static async Task Do(string label, string operation, object args, string expectedPhase)
    {
        Need(Application.isFocused, "Actual game focus lost before " + label + "; preparation will not suppress product focus handling.");
        object before = State();
        JObject value = JObject.FromObject(await (Task<object>)input.Invoke(null, new object[] { operation, JsonConvert.SerializeObject(args) }));
        actions.Add(new { label, operation, args, before, after = State(), output = value });
        string outcome = (string)value["outcome"];
        Need(outcome == "completed" || outcome == "arrived", label + " did not complete through normal input: " + outcome);
        Need(session.Phase.ToString() == expectedPhase, label + " expected " + expectedPhase + "; actual " + session.Phase);
    }
}
