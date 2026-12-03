using System;
using System.IO;
using SecondPerson.UnityRuntime;

internal static class PortablePathsTests
{
    static int checks;
    static void Equal(string expected, string actual)
    {
        checks++;
        if (!string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase))
            throw new Exception("Expected " + expected + "; got " + actual);
    }
    static void Reject(string value)
    {
        checks++;
        try { PortablePaths.RootDirectory(value); }
        catch (ArgumentException) { return; }
        throw new Exception("Expected rejection: " + (value ?? "<null>"));
    }
    public static int Main()
    {
        try
        {
            Equal(@"D:\UNITY\SecondPersonUnity", PortablePaths.RootDirectory(@"D:\UNITY\SecondPersonUnity\Assets"));
            Equal(@"D:\UNITY\SecondPersonUnity\UserData\Saves", PortablePaths.SaveDirectory(@"D:\UNITY\SecondPersonUnity\Assets"));
            Equal(@"D:\UNITY\SecondPersonUnity\Evidence", PortablePaths.EvidenceDirectory(@"D:\UNITY\SecondPersonUnity\Assets"));
            Equal(@"D:\UNITY\SecondPersonUnity\Builds\Windows\UserData\Saves", PortablePaths.SaveDirectory(@"D:\UNITY\SecondPersonUnity\Builds\Windows\SecondPerson_Data"));
            Equal(@"D:\UNITY\SecondPersonUnity\Builds\Windows\Evidence", PortablePaths.EvidenceDirectory(@"D:\UNITY\SecondPersonUnity\Builds\Windows\SecondPerson_Data"));
            Equal(@"E:\便携 游戏\第一章\Evidence", PortablePaths.EvidenceDirectory("E:/便携 游戏/第一章/SecondPerson_Data/"));
            Equal(@"D:\UNITY\SecondPersonUnity", PortablePaths.RootDirectory(@"D:\UNITY\SecondPersonUnity\Assets\..\Assets\"));
            Equal(@"D:\UserData\Saves", PortablePaths.SaveDirectory(@"D:\SecondPerson_Data"));
            Equal(@"\\server\share\游戏\Evidence", PortablePaths.EvidenceDirectory(@"\\server\share\游戏\SecondPerson_Data"));
            string prior = Environment.CurrentDirectory;
            try
            {
                Environment.CurrentDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
                Equal(@"D:\UNITY\SecondPersonUnity\UserData\Saves", PortablePaths.SaveDirectory(@"D:\UNITY\SecondPersonUnity\Assets"));
            }
            finally { Environment.CurrentDirectory = prior; }
            Reject(null); Reject(""); Reject(" "); Reject("Assets"); Reject(@"..\Assets"); Reject(@"D:Assets"); Reject(@"\Assets"); Reject(@"D:\");
            Console.WriteLine("RESULT: " + checks + " portable path checks passed; 0 failed.");
            Console.WriteLine("SCOPE: pure System Windows path resolution, relocation and current-directory independence. Not Unity file writes, screenshots, Editor import or a player build.");
            return 0;
        }
        catch (Exception exception) { Console.Error.WriteLine(exception); return 1; }
    }
}
