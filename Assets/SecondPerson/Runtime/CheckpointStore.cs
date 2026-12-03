using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace SecondPerson.UnityRuntime
{
    [Serializable]
    public sealed class Checkpoint
    {
        public int FileVersion = 2;
        public string SceneId = "chapter1_signing";
        public GameState State;
        public Vector3 PlayerPosition;
        public float PlayerYaw;
        public float CameraYaw;
        public float CameraPitch = 12;
        public bool DoorOpen = true;
        public bool OpeningComplete;
        public ReportWorkspaceState Workspace;
    }

    public sealed class CheckpointCandidate
    {
        public string Path { get; internal set; }
        public bool Exists { get; internal set; }
        public bool IsValid { get { return Data != null; } }
        public Checkpoint Data { get; internal set; }
        public DateTime SavedUtc { get; internal set; }
        public string Error { get; internal set; }
        internal byte[] Bytes;
        internal string Fingerprint;
    }

    public sealed class CheckpointReadResult
    {
        public CheckpointCandidate Primary { get; internal set; }
        public CheckpointCandidate Backup { get; internal set; }
        public bool CanRecover { get { return !Primary.IsValid && Backup.IsValid; } }
    }

    public sealed class CheckpointRecoveryResult
    {
        public Checkpoint Data { get; internal set; }
        public string PreservedPrimaryPath { get; internal set; }
    }

    public static class CheckpointStore
    {
        const string FileName = "chapter1-checkpoint.json";
        public static string ActiveProfile { get { return ParseProfile(Environment.GetCommandLineArgs()); } }
        public static string DirectoryPath { get { return ResolveSaveDirectory(Application.dataPath, Environment.GetCommandLineArgs()); } }
        static string PathName { get { return Path.Combine(DirectoryPath, FileName); } }
        // A surviving backup must still expose the normal Continue/Load entry.
        public static bool Exists { get { return File.Exists(PathName) || File.Exists(PathName + ".backup"); } }

        public static string ResolveSaveDirectory(string dataPath, string[] arguments)
        {
            string directory = PortablePaths.SaveDirectory(dataPath);
            string profile = ParseProfile(arguments);
            return profile.Length == 0 ? directory : Path.Combine(directory, "Profiles", profile);
        }

        static string ParseProfile(string[] arguments)
        {
            string profile = "";
            bool found = false;
            if (arguments == null) return profile;
            for (int i = 0; i < arguments.Length; i++)
            {
                if (arguments[i] == "--save-profile" || arguments[i].StartsWith("-save-profile=", StringComparison.Ordinal) || arguments[i].StartsWith("--save-profile=", StringComparison.Ordinal))
                    throw new ArgumentException("Use -save-profile followed by a safe profile ID.");
                if (arguments[i] != "-save-profile") continue;
                if (found || ++i >= arguments.Length) throw new ArgumentException("-save-profile requires one unique profile ID.");
                found = true;
                profile = arguments[i];
                if (string.IsNullOrEmpty(profile) || profile.Length > 64 || profile.StartsWith("-", StringComparison.Ordinal)) throw new ArgumentException("Save profile IDs must contain 1 to 64 letters, digits, underscores or hyphens.");
                foreach (char c in profile)
                    if (!(c >= 'a' && c <= 'z') && !(c >= 'A' && c <= 'Z') && !(c >= '0' && c <= '9') && c != '_' && c != '-')
                        throw new ArgumentException("Save profile IDs must contain only letters, digits, underscores or hyphens.");
            }
            string reserved = profile.ToUpperInvariant();
            if (reserved == "CON" || reserved == "PRN" || reserved == "AUX" || reserved == "NUL" ||
                (reserved.Length == 4 && (reserved.StartsWith("COM", StringComparison.Ordinal) || reserved.StartsWith("LPT", StringComparison.Ordinal)) && reserved[3] >= '1' && reserved[3] <= '9'))
                throw new ArgumentException("This save profile ID is reserved by Windows.");
            return profile;
        }

        public static void Save(Checkpoint data) { Save(data, PathName); }
        // Explicit paths are for isolated tests/tools. The command line only accepts safe profile IDs.
        public static void Save(Checkpoint data, string primaryPath)
        {
            Validate(data);
            string path = AbsolutePath(primaryPath);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".pending-" + Guid.NewGuid().ToString("N");
            try
            {
                File.WriteAllText(temp, JsonUtility.ToJson(data, true), new UTF8Encoding(false));
                if (File.Exists(path)) File.Replace(temp, path, path + ".backup");
                else File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        public static Checkpoint Read() { return Read(PathName); }
        public static Checkpoint Read(string primaryPath)
        {
            var candidate = Probe(AbsolutePath(primaryPath));
            if (!candidate.IsValid) throw new InvalidDataException(candidate.Error);
            return candidate.Data;
        }

        public static CheckpointReadResult ReadWithRecoveryInfo() { return ReadWithRecoveryInfo(PathName); }
        public static CheckpointReadResult ReadWithRecoveryInfo(string primaryPath)
        {
            string path = AbsolutePath(primaryPath);
            return new CheckpointReadResult { Primary = Probe(path), Backup = Probe(path + ".backup") };
        }

        // Calling this method is the explicit confirmation step. Inspection never writes files.
        public static CheckpointRecoveryResult RecoverBackup(CheckpointReadResult inspected)
        {
            if (inspected == null || !inspected.CanRecover) throw new InvalidOperationException("没有可恢复的备份。现有记录已保留。");
            CheckpointCandidate primary = inspected.Primary;
            CheckpointCandidate backup = inspected.Backup;
            EnsureUnchanged(primary);
            EnsureUnchanged(backup);
            Checkpoint restored = Decode(backup.Bytes);
            string path = primary.Path;
            string directory = Path.GetDirectoryName(path);
            Directory.CreateDirectory(directory);
            string temp = path + ".recovery-" + Guid.NewGuid().ToString("N");
            string preserved = null;
            try
            {
                using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    stream.Write(backup.Bytes, 0, backup.Bytes.Length);
                // Reject a save made after the recovery page was displayed instead of replacing it.
                EnsureUnchanged(primary);
                EnsureUnchanged(backup);
                if (primary.Exists)
                {
                    string recoveryDirectory = Path.Combine(directory, "Recovery");
                    Directory.CreateDirectory(recoveryDirectory);
                    preserved = Path.Combine(recoveryDirectory, "chapter1-checkpoint-unreadable-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + "-" + Guid.NewGuid().ToString("N") + ".json");
                    File.Replace(temp, path, preserved);
                }
                else File.Move(temp, path);
                // Deliberately leave .backup untouched, and preserve the backup's exact JSON bytes.
                return new CheckpointRecoveryResult { Data = restored, PreservedPrimaryPath = preserved };
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }

        static CheckpointCandidate Probe(string path)
        {
            var result = new CheckpointCandidate { Path = path, Exists = File.Exists(path), Error = "未找到检查点文件。" };
            if (!result.Exists) return result;
            try
            {
                result.Bytes = File.ReadAllBytes(path);
                result.Fingerprint = Fingerprint(result.Bytes);
                result.SavedUtc = File.GetLastWriteTimeUtc(path);
                result.Data = Decode(result.Bytes);
                result.Error = "";
            }
            catch (Exception e) { result.Data = null; result.Error = e.Message; }
            return result;
        }

        static Checkpoint Decode(byte[] bytes)
        {
            string text = new UTF8Encoding(false, true).GetString(bytes);
            if (text.Length > 0 && text[0] == '\uFEFF') text = text.Substring(1);
            var checkpoint = JsonUtility.FromJson<Checkpoint>(text);
            Validate(checkpoint);
            return checkpoint;
        }

        static void EnsureUnchanged(CheckpointCandidate inspected)
        {
            bool exists = File.Exists(inspected.Path);
            if (exists != inspected.Exists || (exists && (inspected.Bytes == null || Fingerprint(File.ReadAllBytes(inspected.Path)) != inspected.Fingerprint)))
                throw new IOException("检查点在确认期间发生变化，请重新读取后再选择恢复。现有记录已保留。");
        }

        static string Fingerprint(byte[] bytes)
        {
            using (var sha = SHA256.Create()) return Convert.ToBase64String(sha.ComputeHash(bytes));
        }

        static string AbsolutePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path) || (Path.DirectorySeparatorChar == '\\' && Path.GetPathRoot(path).Length < 3))
                throw new ArgumentException("Checkpoint paths must be absolute.", "path");
            return Path.GetFullPath(path);
        }

        static void Validate(Checkpoint checkpoint)
        {
            if (checkpoint == null || checkpoint.State == null || !((checkpoint.FileVersion == 1 && checkpoint.SceneId == "laboratory_slice")
                || (checkpoint.FileVersion == 2 && checkpoint.SceneId == "chapter1_signing")))
                throw new InvalidDataException("存档版本或场景不匹配。原文件已保留。");
            if (!Finite(checkpoint.PlayerPosition.x) || !Finite(checkpoint.PlayerPosition.y) || !Finite(checkpoint.PlayerPosition.z)
                || !Finite(checkpoint.PlayerYaw) || !Finite(checkpoint.CameraYaw) || !Finite(checkpoint.CameraPitch))
                throw new InvalidDataException("存档位置无效。原文件已保留。");
            var restored = new ChapterModel(checkpoint.State);
            if (checkpoint.Workspace != null) checkpoint.Workspace.Validate(checkpoint.State);
            if (checkpoint.OpeningComplete != restored.HasEvent("opening_refusal"))
                throw new InvalidDataException("开场检查点与事件记录不一致。原文件已保留。");
        }

        static bool Finite(float value) { return !float.IsNaN(value) && !float.IsInfinity(value); }
    }
}