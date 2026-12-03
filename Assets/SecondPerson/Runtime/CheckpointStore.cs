using System;
using System.IO;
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

    public static class CheckpointStore
    {
        static string PathName { get { return Path.Combine(PortablePaths.SaveDirectory(Application.dataPath), "chapter1-checkpoint.json"); } }
        public static bool Exists { get { return File.Exists(PathName); } }
        public static void Save(Checkpoint data)
        {
            Validate(data);
            string path = PathName;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + ".pending";
            File.WriteAllText(temp, JsonUtility.ToJson(data, true), new System.Text.UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(temp, path, path + ".backup");
            else File.Move(temp, path);
        }
        public static Checkpoint Read()
        {
            var checkpoint = JsonUtility.FromJson<Checkpoint>(File.ReadAllText(PathName));
            Validate(checkpoint);
            return checkpoint;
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
