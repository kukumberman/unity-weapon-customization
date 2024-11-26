using System.Diagnostics;
using System.IO;
using UnityEngine;

public static class FileSystemUtility
{
    public static void OpenDirectory(string path)
    {
        if (!Directory.Exists(path))
        {
            return;
        }

        var cmd = GetCmdName(Application.platform);

        if (cmd == null)
        {
            return;
        }

        string arguments = $"\"{path.Replace("/", @"\")}\"";

#if UNITY_EDITOR_WIN || ENABLE_IL2CPP
        var str = string.Format("{0} {1}", cmd, arguments);
        UnityEngine.Debug.Log(str);
        StartExternalProcess.Start(str, null);
#else
        var info = new ProcessStartInfo { FileName = cmd, Arguments = arguments, };

        var process = Process.Start(info);
        process.WaitForExit();
        process.Close();
#endif
    }

    private static string GetCmdName(RuntimePlatform platform)
    {
        if (platform == RuntimePlatform.WindowsEditor || platform == RuntimePlatform.WindowsPlayer)
        {
            return "explorer.exe";
        }

        if (platform == RuntimePlatform.OSXEditor || platform == RuntimePlatform.OSXPlayer)
        {
            return "open";
        }

        if (platform == RuntimePlatform.LinuxEditor || platform == RuntimePlatform.LinuxPlayer)
        {
            return "xdg-open";
        }

        return null;
    }
}
