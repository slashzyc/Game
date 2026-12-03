using System;
using System.IO;

namespace SecondPerson.UnityRuntime
{
    // Application.dataPath is Assets in the Editor and <name>_Data in a Windows player.
    // Callers pass it explicitly so path resolution stays independent of Unity and the working directory.
    public static class PortablePaths
    {
        public static string RootDirectory(string dataPath)
        {
            if (string.IsNullOrWhiteSpace(dataPath) || !Path.IsPathRooted(dataPath))
                throw new ArgumentException("Application data path must be absolute.", "dataPath");
            string pathRoot = Path.GetPathRoot(dataPath);
            // On Windows, drive-relative (D:Assets) and current-drive (\Assets) paths are rooted but not absolute.
            if (Path.DirectorySeparatorChar == '\\' && pathRoot.Length < 3)
                throw new ArgumentException("Application data path must include an absolute drive or share.", "dataPath");
            string fullPath = Path.GetFullPath(dataPath).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            if (fullPath == Path.GetPathRoot(Path.GetFullPath(dataPath)).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
                throw new ArgumentException("Application data path must have a parent directory.", "dataPath");
            return Path.GetDirectoryName(fullPath);
        }

        public static string SaveDirectory(string dataPath)
        {
            return Path.Combine(RootDirectory(dataPath), "UserData", "Saves");
        }

        public static string EvidenceDirectory(string dataPath)
        {
            return Path.Combine(RootDirectory(dataPath), "Evidence");
        }
    }
}
