using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SecondPerson.UnityRuntime
{
    public sealed partial class LabSession
    {
        // Opt-in observation only. Neither this bootstrap nor the probe changes input or story state.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartInputDiagnostics()
        {
            if (!Environment.GetCommandLineArgs().Any(a => a == "-input-diagnostics")) return;
            // The same Release build can be observed, but only with an explicit isolated
            // local test profile. Ordinary startup creates no observer or log file.
            if (!GamePreferences.IsIsolatedProfile || !GamePreferences.Profile.StartsWith("acceptance-", StringComparison.Ordinal) ||
                !CheckpointStore.ActiveProfile.StartsWith("acceptance-", StringComparison.Ordinal)) return;
            try
            {
                foreach (var session in FindObjectsByType<LabSession>(FindObjectsSortMode.None))
                    if (!session.GetComponent<InputDiagnosticsProbe>())
                        session.gameObject.AddComponent<InputDiagnosticsProbe>().Begin(session);
            }
            catch (Exception e) { Debug.LogWarning("Input diagnostics unavailable: " + e.GetType().Name); }
        }

        [DefaultExecutionOrder(10000)]
        public sealed class InputDiagnosticsProbe : MonoBehaviour
        {
            const long MaximumBytes = 20 * 1024 * 1024;
            static readonly Key[] Keys = { Key.W, Key.A, Key.S, Key.D, Key.LeftShift, Key.RightShift, Key.E, Key.Tab, Key.Escape };
            static readonly string[] ActionNames = { "Explore/Move", "Explore/Fast", "Explore/Interact", "Explore/Journal", "Common/Pause" };
            LabSession session;
            StreamWriter writer;
            InputAction[] actions;
            readonly Dictionary<int, float[]> previousKeys = new Dictionary<int, float[]>();
            bool subscribed, pendingInput;
            long bytes;
            double nextHeartbeat;
            string previousState;

            [Serializable] sealed class Header { public int schema = 1; public string kind, utc; public int frame; public double seconds; public bool focused; }
            [Serializable] sealed class BuildInfo { public string unity, inputSystem, buildGuid, assemblySha256, executableSha256, scene; public int processId; public bool editor, development; public string scope; }
            [Serializable] sealed class DeviceInfo { public int id; public string name, layout; public bool native, enabled, currentKeyboard; }
            [Serializable] sealed class BindingInfo { public string action, assetMask, mapMask, actionMask; public bool mapEnabled, enabled, restrictedDevices; public int[] deviceIds; public string[] bindings, controls; }
            [Serializable] sealed class Configuration { public string updateMode, backgroundBehavior; public DeviceInfo[] devices; public BindingInfo[] actions; }
            [Serializable] sealed class KeyValue { public string key; public float value; }
            [Serializable] sealed class RawKeys { public int eventId, deviceId; public string eventType; public double eventTime; public KeyValue[] changes; public State state; }
            [Serializable] sealed class ActionEvent { public string action, phase, control; public int deviceId; public double inputTime; public State state; }
            [Serializable] sealed class State
            {
                public string phase, nearest, updateMode;
                public bool sessionEnabled, modelPresent, workbenchOpen, waitingForNeutral, shortcutsAllowed, lookAllowed, focused;
                public int ignoreShortcutsUntilFrame, ignoreLookUntilFrame, keyboardId;
                public float timeScale, actualSpeed;
                public Vector3 playerPosition, cameraPosition;
                public bool taskActive, firstPerson;
            }
            [Serializable] sealed class ActionSample { public string action; public bool enabled, pressedThisFrame, releasedThisFrame, held; public Vector2 move; }
            [Serializable] sealed class UpdateSample { public bool keysSampled; public State state; public KeyValue[] keys; public ActionSample[] actions; }
            [Serializable] sealed class FocusInfo { public bool focused; }
            [Serializable] sealed class DeviceChangeInfo { public string change; public DeviceInfo device; }

            internal void Begin(LabSession target)
            {
                try
                {
                    session = target;
                    actions = ActionNames.Select(n => session.input.FindAction(n, true)).ToArray();
                    string directory = Path.Combine(PortablePaths.EvidenceDirectory(Application.dataPath), "InputDiagnostics");
                    Directory.CreateDirectory(directory);
                    string file = Path.Combine(directory, "input-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + "-" + Guid.NewGuid().ToString("N") + ".jsonl");
                    writer = new StreamWriter(new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.Read), new UTF8Encoding(false)) { AutoFlush = true };
                    string executable = Application.isEditor ? null : System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;
                    Write("build", new BuildInfo { unity = Application.unityVersion, inputSystem = InputSystem.version.ToString(), buildGuid = Application.buildGUID,
                        assemblySha256 = Hash(typeof(LabSession).Assembly.Location), executableSha256 = Hash(executable), scene = session.gameObject.scene.path,
                        processId = System.Diagnostics.Process.GetCurrentProcess().Id, editor = Application.isEditor, development = Debug.isDebugBuild,
                        scope = "Focused game keys only; observation, not native-input proof or performance measurement." });
                    WriteConfiguration();
                    subscribed = true; // Cleanup also covers a partially completed subscription.
                    InputSystem.onEvent += OnInputEvent;
                    InputSystem.onDeviceChange += OnDeviceChange;
                    Application.focusChanged += OnFocus;
                    foreach (var action in actions) { action.started += OnAction; action.performed += OnAction; action.canceled += OnAction; }
                    nextHeartbeat = Time.realtimeSinceStartupAsDouble;
                }
                catch (Exception e) { Fail(e); }
            }

            static string Hash(string file)
            {
                if (string.IsNullOrEmpty(file) || !File.Exists(file)) return "unavailable";
                using (var stream = File.OpenRead(file))
                using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
            }
            static DeviceInfo Device(InputDevice d) => new DeviceInfo { id = d.deviceId, name = d.name, layout = d.layout, native = d.native, enabled = d.enabled, currentKeyboard = d == Keyboard.current };
            void WriteConfiguration()
            {
                var asset = session.input;
                Write("configuration", new Configuration { updateMode = InputSystem.settings.updateMode.ToString(), backgroundBehavior = InputSystem.settings.backgroundBehavior.ToString(),
                    devices = InputSystem.devices.Where(d => d is Keyboard || d is Mouse).Select(Device).ToArray(),
                    actions = actions.Select(a => new BindingInfo { action = a.actionMap.name + "/" + a.name, enabled = a.enabled, mapEnabled = a.actionMap.enabled,
                        assetMask = asset.bindingMask?.ToString(), mapMask = a.actionMap.bindingMask?.ToString(), actionMask = a.bindingMask?.ToString(),
                        restrictedDevices = asset.devices.HasValue, deviceIds = asset.devices.HasValue ? asset.devices.Value.Select(d => d.deviceId).ToArray() : new int[0],
                        bindings = a.bindings.Select(b => b.effectivePath).ToArray(), controls = a.controls.Select(c => c.path).ToArray() }).ToArray() });
            }
            State ReadState() => new State { phase = session.Phase.ToString(), sessionEnabled = session.isActiveAndEnabled, modelPresent = session.Model != null,
                workbenchOpen = session.chapter && session.chapter.workbench && session.chapter.workbench.IsOpen,
                waitingForNeutral = session.waitForNeutralInput, ignoreShortcutsUntilFrame = session.ignoreUiShortcutsUntilFrame, ignoreLookUntilFrame = session.ignoreLookUntilFrame,
                shortcutsAllowed = Time.frameCount > session.ignoreUiShortcutsUntilFrame, lookAllowed = Time.frameCount > session.ignoreLookUntilFrame,
                nearest = session.nearest ? session.nearest.stableId : "", timeScale = Time.timeScale, focused = Application.isFocused,
                keyboardId = Keyboard.current == null ? 0 : Keyboard.current.deviceId, updateMode = InputSystem.settings.updateMode.ToString(),
                playerPosition=session.player.transform.position, cameraPosition=session.outputCamera.transform.position,
                actualSpeed=session.player.ActualPlanarSpeed,taskActive=session.TaskOn,firstPerson=session.orbit.InTaskView };

            void OnInputEvent(InputEventPtr evt, InputDevice device)
            {
                if (writer == null || !Application.isFocused || !(device is Keyboard keyboard) || (!evt.IsA<StateEvent>() && !evt.IsA<DeltaStateEvent>())) return;
                try
                {
                    // InputSystem.onEvent runs before application of this event; compare only the allowlisted controls.
                    if (!previousKeys.TryGetValue(device.deviceId, out var prior))
                    { prior = Keys.Select(k => keyboard[k].ReadValue()).ToArray(); previousKeys.Add(device.deviceId, prior); }
                    var changed = new List<KeyValue>();
                    for (int i = 0; i < Keys.Length; i++)
                        if (keyboard[Keys[i]].ReadValueFromEvent(evt, out float value) && !Mathf.Approximately(prior[i], value))
                        { changed.Add(new KeyValue { key = Keys[i].ToString(), value = value }); prior[i] = value; }
                    if (changed.Count == 0) return;
                    pendingInput = true;
                    Write("raw_keys", new RawKeys { eventId = evt.id, eventType = evt.type.ToString(), eventTime = evt.time, deviceId = device.deviceId, changes = changed.ToArray(), state = ReadState() });
                }
                catch (Exception e) { Fail(e); }
            }
            void OnAction(InputAction.CallbackContext context)
            {
                if (writer == null || !Application.isFocused) return;
                try
                {
                    // Do not record callbacks from a future non-allowlisted binding.
                    var key = context.control as UnityEngine.InputSystem.Controls.KeyControl;
                    if (key == null || Array.IndexOf(Keys, key.keyCode) < 0) return;
                    pendingInput = true;
                    Write("action", new ActionEvent { action = context.action.actionMap.name + "/" + context.action.name, phase = context.phase.ToString(),
                        control = key.path, deviceId = key.device.deviceId, inputTime = context.time, state = ReadState() });
                }
                catch (Exception e) { Fail(e); }
            }
            void OnFocus(bool focused)
            {
                if (writer == null) return;
                try { previousKeys.Clear(); pendingInput = false; Write("focus", new FocusInfo { focused = focused }); }
                catch (Exception e) { Fail(e); }
            }
            void OnDeviceChange(InputDevice device, InputDeviceChange change)
            {
                if (writer == null || (!(device is Keyboard) && !(device is Mouse))) return;
                try { previousKeys.Remove(device.deviceId); Write("device_change", new DeviceChangeInfo { change = change.ToString(), device = Device(device) }); WriteConfiguration(); }
                catch (Exception e) { Fail(e); }
            }
            void LateUpdate()
            {
                if (writer == null || !session) return;
                try
                {
                    State state = ReadState();
                    string serialized = JsonUtility.ToJson(state);
                    if (serialized != previousState) { Write("state_changed", state); previousState = serialized; }
                    bool focused = Application.isFocused;
                    bool edge = focused && actions.Any(a => a.WasPressedThisFrame() || a.WasReleasedThisFrame());
                    bool heartbeat = Time.realtimeSinceStartupAsDouble >= nextHeartbeat;
                    if (pendingInput || edge || heartbeat)
                    {
                        Write(pendingInput || edge ? "input_update" : "heartbeat", new UpdateSample { keysSampled = focused, state = state,
                            keys = focused && Keyboard.current != null ? Keys.Select(k => new KeyValue { key = k.ToString(), value = Keyboard.current[k].ReadValue() }).ToArray() : new KeyValue[0],
                            actions = actions.Select(a => new ActionSample { action = a.actionMap.name + "/" + a.name, enabled = a.enabled,
                                pressedThisFrame = focused && a.WasPressedThisFrame(), releasedThisFrame = focused && a.WasReleasedThisFrame(), held = focused && a.IsPressed(),
                                move = focused && a.name == "Move" ? a.ReadValue<Vector2>() : Vector2.zero }).ToArray() });
                        pendingInput = false;
                        if (heartbeat) nextHeartbeat = Time.realtimeSinceStartupAsDouble + 2;
                    }
                }
                catch (Exception e) { Fail(e); }
            }
            void Write(string kind, object payload)
            {
                var header = new Header { kind = kind, utc = DateTime.UtcNow.ToString("O"), frame = Time.frameCount, seconds = Time.realtimeSinceStartupAsDouble, focused = Application.isFocused };
                string prefix = JsonUtility.ToJson(header);
                string line = prefix.Substring(0, prefix.Length - 1) + ",\"data\":" + JsonUtility.ToJson(payload) + "}";
                bytes += Encoding.UTF8.GetByteCount(line) + 1;
                if (bytes > MaximumBytes) throw new IOException("Diagnostic size limit reached.");
                writer.WriteLine(line);
            }
            void Fail(Exception e)
            {
                Stop();
                Debug.LogWarning("Input diagnostics stopped; gameplay unchanged. " + e.GetType().Name);
            }
            void OnDisable() { Stop(); }
            void OnDestroy() { Stop(); }
            void Stop()
            {
                if (subscribed)
                {
                    subscribed = false;
                    try
                    {
                        InputSystem.onEvent -= OnInputEvent; InputSystem.onDeviceChange -= OnDeviceChange; Application.focusChanged -= OnFocus;
                        foreach (var action in actions) { action.started -= OnAction; action.performed -= OnAction; action.canceled -= OnAction; }
                    }
                    catch { } // Shutdown must never propagate an observer failure into gameplay.
                }
                try { writer?.Dispose(); } catch { }
                writer = null;
            }
        }
    }
}
