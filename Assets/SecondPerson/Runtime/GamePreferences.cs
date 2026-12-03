using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace SecondPerson.UnityRuntime
{
    // User preferences live beside the game, independently of narrative checkpoints.
    public static class GamePreferences
    {
        [Serializable]
        public sealed class Values
        {
            public int version = 1;
            public int worldDetail = 0;
            public bool shadows = true;
            public float lookSensitivity = 1;
            public bool invertLookY;
            public float masterVolume = 1;
            public float ambienceVolume = .6f;
            public bool largeText;
            public bool automaticContact;
            public bool hasDisplayPreference;
            public bool borderless;
            public int windowWidth = 1280;
            public int windowHeight = 720;
        }

        static Values values;
        static string path, profile;
        static bool invalidFile;
        public static string StoragePath { get { EnsureLoaded(); return path; } }
        public static string Profile { get { EnsureLoaded(); return profile; } }
        public static bool IsIsolatedProfile { get { EnsureLoaded(); return !string.IsNullOrEmpty(profile); } }
        public static int WorldDetail { get { EnsureLoaded(); return values.worldDetail; } }
        public static bool ShadowsEnabled { get { EnsureLoaded(); return values.shadows; } }
        public static float LookSensitivity { get { EnsureLoaded(); return values.lookSensitivity; } }
        public static bool InvertLookY { get { EnsureLoaded(); return values.invertLookY; } }
        public static float MasterVolume { get { EnsureLoaded(); return values.masterVolume; } }
        public static float AmbienceVolume { get { EnsureLoaded(); return values.ambienceVolume; } }
        public static bool LargeText { get { EnsureLoaded(); return values.largeText; } }
        public static bool AutomaticContact { get { EnsureLoaded(); return values.automaticContact; } }
        public static bool HasDisplayPreference { get { EnsureLoaded(); return values.hasDisplayPreference; } }
        public static bool Borderless { get { EnsureLoaded(); return values.borderless; } }
        public static int WindowWidth { get { EnsureLoaded(); return values.windowWidth; } }
        public static int WindowHeight { get { EnsureLoaded(); return values.windowHeight; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetCache() { values = null; path = profile = null; invalidFile = false; }

        static void EnsureLoaded()
        {
            if (values != null) return;
            profile = ParseProfile(Environment.GetCommandLineArgs());
            string directory = Path.Combine(PortablePaths.RootDirectory(Application.dataPath), "UserData", "Settings");
            path = string.IsNullOrEmpty(profile) ? Path.Combine(directory, "preferences.json") : Path.Combine(directory, "Profiles", profile + ".json");
            values = new Values();
            if (File.Exists(path))
            {
                try
                {
                    var loaded = JsonUtility.FromJson<Values>(File.ReadAllText(path));
                    if (loaded == null || loaded.version != 1) throw new InvalidDataException("Unsupported preference version.");
                    Validate(loaded); values = loaded; return;
                }
                catch (Exception e) { invalidFile = true; Debug.LogWarning("Preferences could not be read; original file preserved. " + e.GetType().Name); }
            }
            // Named test profiles intentionally never inherit the user's legacy preferences.
            if (!string.IsNullOrEmpty(profile)) return;
            values.worldDetail = Mathf.Clamp(PlayerPrefs.GetInt("graphics.worldDetail", 0), 0, 2);
            values.masterVolume = SafeFloat(PlayerPrefs.GetFloat("audio.master", 1), 1, 0, 1);
            values.ambienceVolume = SafeFloat(PlayerPrefs.GetFloat("audio.ambience", .6f), .6f, 0, 1);
            values.largeText = PlayerPrefs.GetInt("accessibility.largeText", 0) == 1;
            values.automaticContact = PlayerPrefs.GetInt("accessibility.contact", 0) == 1;
            values.shadows = PlayerPrefs.GetInt("graphics.shadows", 1) == 1;
        }

        public static string ParseProfile(string[] arguments)
        {
            string result = ""; bool found = false;
            if (arguments == null) return result;
            for (int i = 0; i < arguments.Length; i++)
            {
                string argument = arguments[i] ?? "";
                if (argument == "--settings-profile" || argument.StartsWith("-settings-profile=", StringComparison.Ordinal) || argument.StartsWith("--settings-profile=", StringComparison.Ordinal))
                    throw new ArgumentException("Use -settings-profile followed by a safe profile ID.");
                if (argument != "-settings-profile") continue;
                if (found || ++i >= arguments.Length) throw new ArgumentException("-settings-profile requires one unique profile ID.");
                found = true; result = arguments[i];
                if (string.IsNullOrEmpty(result) || result.Length > 64 || result.StartsWith("-", StringComparison.Ordinal))
                    throw new ArgumentException("A settings profile must contain 1 to 64 letters, digits, underscores or hyphens, and must not begin with a hyphen.");
                foreach (char c in result)
                    if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9') && c != '-' && c != '_')
                        throw new ArgumentException("Settings profile must contain only letters, numbers, hyphens or underscores.");
            }
            string reserved = result.ToUpperInvariant();
            if (reserved == "CON" || reserved == "PRN" || reserved == "AUX" || reserved == "NUL" ||
                (reserved.Length == 4 && (reserved.StartsWith("COM", StringComparison.Ordinal) || reserved.StartsWith("LPT", StringComparison.Ordinal)) && reserved[3] >= '1' && reserved[3] <= '9'))
                throw new ArgumentException("This settings profile ID is reserved by Windows.");
            return result;
        }

        static float SafeFloat(float value, float fallback, float min, float max)
        { return float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp(value, min, max); }
        static void Validate(Values data)
        {
            data.worldDetail = Mathf.Clamp(data.worldDetail, 0, 2);
            data.lookSensitivity = SafeFloat(data.lookSensitivity, 1, .25f, 3);
            data.masterVolume = SafeFloat(data.masterVolume, 1, 0, 1);
            data.ambienceVolume = SafeFloat(data.ambienceVolume, .6f, 0, 1);
            data.windowWidth = Mathf.Clamp(data.windowWidth, 640, 7680);
            data.windowHeight = Mathf.Clamp(data.windowHeight, 360, 4320);
        }
        public static void Save()
        {
            EnsureLoaded(); Validate(values);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            if (invalidFile && File.Exists(path))
            {
                File.Copy(path, path + ".unreadable-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
                invalidFile = false;
            }
            string temporary = path + ".pending";
            File.WriteAllText(temporary, JsonUtility.ToJson(values, true), new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(temporary, path, path + ".backup");
            else File.Move(temporary, path);
        }
        public static void SetWorldDetail(int value) { EnsureLoaded(); values.worldDetail = Mathf.Clamp(value, 0, 2); Save(); }
        public static void SetShadows(bool value) { EnsureLoaded(); values.shadows = value; Save(); }
        public static void SetLookSensitivity(float value) { EnsureLoaded(); values.lookSensitivity = SafeFloat(value, 1, .25f, 3); Save(); }
        public static void SetInvertLookY(bool value) { EnsureLoaded(); values.invertLookY = value; Save(); }
        public static void ResetLookControls() { EnsureLoaded(); values.lookSensitivity = 1; values.invertLookY = false; Save(); }
        public static void SetAudio(float master, float ambience) { EnsureLoaded(); values.masterVolume = SafeFloat(master, 1, 0, 1); values.ambienceVolume = SafeFloat(ambience, .6f, 0, 1); Save(); }
        public static void SetLargeText(bool value) { EnsureLoaded(); values.largeText = value; Save(); }
        public static void SetAutomaticContact(bool value) { EnsureLoaded(); values.automaticContact = value; Save(); }
        public static void SetDisplay(bool borderless, int width, int height)
        {
            EnsureLoaded(); values.hasDisplayPreference = true; values.borderless = borderless;
            values.windowWidth = width; values.windowHeight = height; Validate(values); try { Save(); } finally { ApplyDisplay(false); }
        }
        public static void ApplySavedDisplay() { ApplyDisplay(true); }
        static void ApplyDisplay(bool respectLaunchArguments)
        {
            EnsureLoaded();
            if (!values.hasDisplayPreference || Application.isEditor) return;
            if (respectLaunchArguments)
            {
                string[] args = Environment.GetCommandLineArgs();
                if (Array.Exists(args, a => a == "-screen-width" || a == "-screen-height" || a == "-screen-fullscreen")) return;
            }
            if (values.borderless)
                Screen.SetResolution(Screen.currentResolution.width, Screen.currentResolution.height, FullScreenMode.FullScreenWindow);
            else Screen.SetResolution(values.windowWidth, values.windowHeight, FullScreenMode.Windowed);
        }
    }
}