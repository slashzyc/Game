using System;
using System.IO;
using System.Linq;
using System.Text;
using SecondPerson;
using SecondPerson.UnityRuntime;
using UnityEngine;

public static class CheckpointRecoveryTests
{
    static int checks, cases;
    [Serializable] sealed class Summary { public int cases, checks, failed; public string root, scope; }
    static void Check(bool condition, string message) { checks++; if (!condition) throw new Exception(message); }
    static void Reject(Action operation, string message)
    {
        checks++;
        try { operation(); }
        catch (InvalidOperationException) { return; }
        catch (IOException) { return; }
        catch (InvalidDataException) { return; }
        catch (ArgumentException) { return; }
        throw new Exception(message);
    }
    static bool Same(byte[] a, byte[] b) { return a.SequenceEqual(b); }
    static string Case(string root, string name)
    {
        cases++;
        string directory = Path.Combine(root, name); Directory.CreateDirectory(directory);
        return Path.Combine(directory, "chapter1-checkpoint.json");
    }
    static Checkpoint Sample(bool legacy = false)
    {
        var model = new ChapterModel(); model.RecordOpening();
        model.State.SafeRoom = legacy ? "laboratory" : "office";
        var workspace = ReportWorkspaceState.FromDraft(model.State);
        workspace.ClaimChosen = true;
        workspace.Placements.Add(new EvidencePlacement("derivation_gap", ReportSlot.Limitations));
        return new Checkpoint { FileVersion = legacy ? 1 : 2, SceneId = legacy ? "laboratory_slice" : "chapter1_signing", State = model.State,
            PlayerPosition = new Vector3(1.2f, 0.02f, 1.5f), PlayerYaw = 22, CameraYaw = 14, CameraPitch = 12, OpeningComplete = true, Workspace = workspace };
    }
    static void Write(string path, Checkpoint checkpoint) { File.WriteAllText(path, JsonUtility.ToJson(checkpoint, true), new UTF8Encoding(false)); }
    static void Corrupt(string path) { File.WriteAllBytes(path, new byte[] { 123, 32, 0, 255, 65, 66, 67 }); }
    static void PartialWorkspace(Checkpoint data)
    {
        Check(data.State.ReportRevision == 0 && data.State.SubmittedReportRevision == -1, "Recovery invented a submitted report.");
        Check(data.Workspace != null && data.Workspace.ClaimChosen && !data.Workspace.ResponsibilityChosen, "Partial report choices changed.");
        Check(data.Workspace.Placements.Count == 1 && data.Workspace.Placements[0].EvidenceId == "derivation_gap" && data.Workspace.Placements[0].Slot == ReportSlot.Limitations, "Partial report card changed.");
    }
    public static string Run(string isolatedRoot)
    {
        checks = cases = 0;
        string root = Path.GetFullPath(isolatedRoot);
        if (!root.StartsWith("D:\\UNITY\\", StringComparison.OrdinalIgnoreCase) || root.IndexOf("Evidence", StringComparison.OrdinalIgnoreCase) < 0)
            throw new ArgumentException("Use a new isolated Evidence directory inside D:\\UNITY.");
        if (Directory.Exists(root) || File.Exists(root)) throw new IOException("The evidence directory must be new; previous fixtures are preserved.");
        Directory.CreateDirectory(root);

        string path = Case(root, "valid-primary");
        CheckpointStore.Save(Sample(), path); CheckpointStore.Save(Sample(true), path);
        byte[] primary = File.ReadAllBytes(path), backup = File.ReadAllBytes(path + ".backup");
        var info = CheckpointStore.ReadWithRecoveryInfo(path);
        Check(info.Primary.IsValid && info.Backup.IsValid && !info.CanRecover, "Valid primary must remain preferred.");
        Check(info.Primary.Data.FileVersion == 1 && info.Backup.Data.FileVersion == 2, "Save/backup rotation failed.");
        Reject(delegate { CheckpointStore.RecoverBackup(info); }, "Valid primary was replaced by a backup.");
        Check(Same(primary, File.ReadAllBytes(path)) && Same(backup, File.ReadAllBytes(path + ".backup")), "Inspection/invalid recovery mutated files.");

        path = Case(root, "corrupt-primary-valid-backup");
        Write(path + ".backup", Sample()); Corrupt(path);
        primary = File.ReadAllBytes(path); backup = File.ReadAllBytes(path + ".backup");
        DateTime timestamp = File.GetLastWriteTimeUtc(path + ".backup");
        info = CheckpointStore.ReadWithRecoveryInfo(path);
        Check(!info.Primary.IsValid && info.CanRecover && info.Backup.SavedUtc == timestamp, "Valid backup was not offered with its timestamp.");
        Check(Same(primary, File.ReadAllBytes(path)), "Inspection overwrote corrupt primary before consent.");
        Reject(delegate { CheckpointStore.Read(path); }, "Default Read silently fell back to backup.");
        var restored = CheckpointStore.RecoverBackup(info);
        Check(restored.PreservedPrimaryPath != null && Same(primary, File.ReadAllBytes(restored.PreservedPrimaryPath)), "Recovery lost original corrupt bytes.");
        Check(Same(backup, File.ReadAllBytes(path)) && Same(backup, File.ReadAllBytes(path + ".backup")), "Recovery changed backup bytes.");
        PartialWorkspace(CheckpointStore.Read(path));
        Reject(delegate { CheckpointStore.RecoverBackup(info); }, "Stale recovery confirmation replaced restored primary twice.");
        Check(Directory.GetFiles(Path.GetDirectoryName(restored.PreservedPrimaryPath)).Length == 1, "Repeat recovery created extra originals.");

        path = Case(root, "both-invalid"); Corrupt(path); Corrupt(path + ".backup");
        primary = File.ReadAllBytes(path); backup = File.ReadAllBytes(path + ".backup");
        info = CheckpointStore.ReadWithRecoveryInfo(path);
        Check(!info.Primary.IsValid && !info.Backup.IsValid && !info.CanRecover, "Double corruption offered a restore.");
        Reject(delegate { CheckpointStore.RecoverBackup(info); }, "Double corruption generated a blank checkpoint.");
        Check(Same(primary, File.ReadAllBytes(path)) && Same(backup, File.ReadAllBytes(path + ".backup")), "Double corruption damaged originals.");

        path = Case(root, "legacy-backup"); Corrupt(path); Write(path + ".backup", Sample(true));
        info = CheckpointStore.ReadWithRecoveryInfo(path);
        Check(info.CanRecover && info.Backup.Data.FileVersion == 1, "Supported legacy backup rejected.");
        restored = CheckpointStore.RecoverBackup(info);
        Check(restored.Data.SceneId == "laboratory_slice" && CheckpointStore.Read(path).FileVersion == 1, "Legacy recovery changed scene identity.");
        PartialWorkspace(CheckpointStore.Read(path));

        path = Case(root, "missing-primary"); Write(path + ".backup", Sample()); backup = File.ReadAllBytes(path + ".backup");
        info = CheckpointStore.ReadWithRecoveryInfo(path);
        Check(!info.Primary.Exists && info.CanRecover, "A surviving backup must be recoverable without a primary.");
        Check(!File.Exists(path), "Inspection created a new primary.");
        restored = CheckpointStore.RecoverBackup(info);
        Check(restored.PreservedPrimaryPath == null && Same(backup, File.ReadAllBytes(path)), "Missing-primary restore failed.");

        path = Case(root, "changed-after-confirmation"); Corrupt(path); Write(path + ".backup", Sample());
        info = CheckpointStore.ReadWithRecoveryInfo(path); Write(path, Sample(true)); primary = File.ReadAllBytes(path);
        Reject(delegate { CheckpointStore.RecoverBackup(info); }, "Concurrent valid primary was overwritten.");
        Check(Same(primary, File.ReadAllBytes(path)), "Changed primary bytes were not preserved.");
        Corrupt(path); info = CheckpointStore.ReadWithRecoveryInfo(path); Write(path + ".backup", Sample(true)); backup = File.ReadAllBytes(path + ".backup");
        Reject(delegate { CheckpointStore.RecoverBackup(info); }, "Changed backup silently replaced the selected backup.");
        Check(Same(backup, File.ReadAllBytes(path + ".backup")) && !CheckpointStore.ReadWithRecoveryInfo(path).Primary.IsValid, "Changed-backup refusal mutated files.");

        path = Case(root, "invalid-version-scene-workspace"); Corrupt(path);
        var bad = Sample(); bad.FileVersion = 99; Write(path + ".backup", bad);
        Check(!CheckpointStore.ReadWithRecoveryInfo(path).CanRecover, "Unknown file version accepted.");
        bad = Sample(); bad.SceneId = "laboratory_slice"; Write(path + ".backup", bad);
        Check(!CheckpointStore.ReadWithRecoveryInfo(path).CanRecover, "Mismatched scene/version accepted.");
        bad = Sample(); bad.Workspace.ModelRevision = 12; Write(path + ".backup", bad);
        Check(!CheckpointStore.ReadWithRecoveryInfo(path).CanRecover, "Mismatched report workspace accepted.");
        bad = Sample(); bad.OpeningComplete = false; Write(path + ".backup", bad);
        Check(!CheckpointStore.ReadWithRecoveryInfo(path).CanRecover, "Opening/event mismatch accepted.");
        bad = Sample(); bad.State.Samples = -1; Write(path + ".backup", bad);
        Check(!CheckpointStore.ReadWithRecoveryInfo(path).CanRecover, "Invalid domain state accepted.");

        path = Case(root, "locked-primary"); Corrupt(path); Write(path + ".backup", Sample()); primary = File.ReadAllBytes(path);
        using (var locked = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            info = CheckpointStore.ReadWithRecoveryInfo(path);
            Check(!info.Primary.IsValid, "Locked primary read unexpectedly succeeded.");
            Reject(delegate { CheckpointStore.RecoverBackup(info); }, "Unreadable primary was overwritten without preserving bytes.");
        }
        Check(Same(primary, File.ReadAllBytes(path)), "Locked-primary failure changed original bytes.");
        Check(!Directory.Exists(Path.Combine(Path.GetDirectoryName(path), "Recovery")), "Failed recovery created an original archive without complete source bytes.");

        path = Case(root, "valid-primary-corrupt-backup"); Write(path, Sample()); Corrupt(path + ".backup");
        info = CheckpointStore.ReadWithRecoveryInfo(path);
        Check(info.Primary.IsValid && !info.Backup.IsValid && !info.CanRecover, "A corrupt backup blocked a valid primary.");
        PartialWorkspace(CheckpointStore.Read(path));

        path = Case(root, "both-missing"); info = CheckpointStore.ReadWithRecoveryInfo(path);
        Check(!info.Primary.Exists && !info.Backup.Exists && !info.CanRecover, "Missing files offered a recovery.");
        Reject(delegate { CheckpointStore.RecoverBackup(info); }, "Missing files generated an empty checkpoint.");
        Check(!File.Exists(path) && !File.Exists(path + ".backup"), "Missing files were created without a valid source.");

        cases++;
        string dataPath = Path.Combine(root, "ProfileFixture", "SecondPerson_Data");
        string normal = PortablePaths.SaveDirectory(dataPath);
        Check(CheckpointStore.ResolveSaveDirectory(dataPath, new[] { "SecondPerson.exe" }) == normal, "Default save directory changed.");
        string profile = CheckpointStore.ResolveSaveDirectory(dataPath, new[] { "SecondPerson.exe", "-save-profile", "R15_a-1" });
        Check(profile == Path.Combine(normal, "Profiles", "R15_a-1"), "Safe profile is not isolated beneath default saves.");
        Check(CheckpointStore.ResolveSaveDirectory(dataPath, new[] { "-save-profile", "R15_b" }) != profile, "Profiles collide.");
        foreach (string invalid in new[] { "", "-", "-settings-profile", "-leading", "..", "../escape", "a/b", "a\\b", "a:b", "空白", "with space", "CON", "nul", "COM1", "LPT9", new string('x', 65) })
        {
            string candidate = invalid;
            Reject(delegate { CheckpointStore.ResolveSaveDirectory(dataPath, new[] { "-save-profile", candidate }); }, "Invalid profile was accepted: " + candidate);
        }
        Reject(delegate { CheckpointStore.ResolveSaveDirectory(dataPath, new[] { "-save-profile" }); }, "Missing profile fell back to user saves.");
        Reject(delegate { CheckpointStore.ResolveSaveDirectory(dataPath, new[] { "-save-profile", "a", "-save-profile", "b" }); }, "Duplicate profile silently selected a directory.");
        Reject(delegate { CheckpointStore.ResolveSaveDirectory(dataPath, new[] { "-save-profile=mistyped" }); }, "Malformed profile flag fell back to user saves.");
        string profileFile = Path.Combine(profile, "chapter1-checkpoint.json"); CheckpointStore.Save(Sample(), profileFile);
        Check(File.Exists(profileFile) && !File.Exists(Path.Combine(normal, "chapter1-checkpoint.json")), "Profile save touched the default checkpoint.");

        string report = JsonUtility.ToJson(new Summary { cases = cases, checks = checks, failed = 0, root = root,
#if CHECKPOINT_TEST_STANDALONE
            scope = "Production store/domain/workspace code with a standalone JSON adapter; real isolated filesystem. Unity JsonUtility and recovery UI require engine verification."
#else
            scope = "Production store/domain/workspace and Unity JsonUtility; real isolated filesystem. No UI input, real user saves, or route-completion claim."
#endif
        }, true);
        File.WriteAllText(Path.Combine(root, "summary.json"), report, new UTF8Encoding(false));
        return report;
    }
#if CHECKPOINT_TEST_STANDALONE
    public static int Main(string[] args)
    {
        try { Console.WriteLine(Run(args[0])); return 0; }
        catch (Exception e) { Console.Error.WriteLine(e); return 1; }
    }
#endif
}