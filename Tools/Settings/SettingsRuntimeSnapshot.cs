using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;
using SecondPerson.UnityRuntime;

// External read-only snapshot. Run through the Editor CLI; also usable from a compiled acceptance harness.
public static class SettingsRuntimeSnapshot
{
    public static object Run(string label)
    {
        if (!Application.isPlaying) throw new InvalidOperationException("A running game is required.");
        if (string.IsNullOrEmpty(label) || label.Any(c => !char.IsLetterOrDigit(c) && c != '-' && c != '_')) throw new ArgumentException("Use a simple evidence label.");
        var session = UnityEngine.Object.FindFirstObjectByType<LabSession>();
        if (!session) throw new InvalidOperationException("No chapter session.");
        var quality = session.outputCamera ? session.outputCamera.GetComponent<LowResolutionWorld>() : null;
        Canvas.ForceUpdateCanvases();
        var values = new {
            worldDetail = GamePreferences.WorldDetail, shadows = GamePreferences.ShadowsEnabled,
            lookSensitivity = GamePreferences.LookSensitivity, invertLookY = GamePreferences.InvertLookY,
            masterVolume = GamePreferences.MasterVolume, ambienceVolume = GamePreferences.AmbienceVolume,
            largeText = GamePreferences.LargeText, automaticContact = GamePreferences.AutomaticContact,
            hasDisplayPreference = GamePreferences.HasDisplayPreference, borderless = GamePreferences.Borderless,
            windowWidth = GamePreferences.WindowWidth, windowHeight = GamePreferences.WindowHeight
        };
        var snapshot = new {
            utc = DateTime.UtcNow.ToString("O"), label, processId = System.Diagnostics.Process.GetCurrentProcess().Id,
            editor = Application.isEditor, frame = Time.frameCount, unity = Application.unityVersion,
            profile = GamePreferences.Profile, storagePath = GamePreferences.StoragePath, storageExists = File.Exists(GamePreferences.StoragePath),
            storageSha256 = Hash(GamePreferences.StoragePath), preferences = values,
            actual = new {
                width = Screen.width, height = Screen.height, fullScreenMode = Screen.fullScreenMode.ToString(),
                renderScale = quality ? quality.CurrentRenderScale : 1, shadowDistance = quality ? quality.CurrentShadowDistance : -1,
                mainLightShadowSupport = quality && quality.MainLightShadowSupport, additionalLightShadowSupport = quality && quality.AdditionalLightShadowSupport,
                masterVolume = session.sound.MasterVolume, ambienceVolume = session.sound.AmbienceVolume,
                phase = session.Phase.ToString(), timeScale = Time.timeScale,
                outputRoot = PortablePaths.RootDirectory(Application.dataPath)
            },
            ui = session.view.GetComponentsInChildren<Selectable>().Where(s => s.isActiveAndEnabled).Select(s => new {
                name = s.name, kind = s.GetType().Name, interactable = s.IsInteractable(),
                width = ((RectTransform)s.transform).rect.width, height = ((RectTransform)s.transform).rect.height,
                min = WorldRect((RectTransform)s.transform)[0], max = WorldRect((RectTransform)s.transform)[2]
            }).ToArray(),
            scope = "Read-only runtime state and UI layout. Does not press controls, advance story, or prove normal keyboard play."
        };
        string directory = Path.Combine(PortablePaths.EvidenceDirectory(Application.dataPath), "SettingsChecks");
        Directory.CreateDirectory(directory);
        string output = Path.Combine(directory, label + "-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".json");
        File.WriteAllText(output, JsonConvert.SerializeObject(snapshot, Formatting.Indented));
        return new { output, snapshot };
    }
    static float[][] WorldRect(RectTransform rect) { var corners = new Vector3[4]; rect.GetWorldCorners(corners); return corners.Select(v => new[] { v.x, v.y, v.z }).ToArray(); }
    static string Hash(string path)
    {
        if (!File.Exists(path)) return null;
        using (var stream = File.OpenRead(path))
        using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
    }
}