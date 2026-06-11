using System;
using System.Collections.Generic;
using System.IO;
using TBH.CQ.Platform;
using UnityEngine;

namespace TBH.CQ.Shell
{
    /// <summary>独立版诊断日志：优先写在 exe 旁边，避免桌面路径/OneDrive 不一致。</summary>
    public static class CqStandaloneDiag
    {
        static string _primaryPath;

        /// <summary>主日志路径（Build\TBH_CQ_last_run.txt）。</summary>
        public static string PrimaryLogPath => _primaryPath ?? ResolvePrimaryPath();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            if (Application.isEditor)
                return;

            _primaryPath = ResolvePrimaryPath();
            ResetLog();
            Write("=== TBH_CQ start ===");
            Write($"log={PrimaryLogPath}");
            Write($"exe_dir={ResolveExeDir()}");
            Write($"args={string.Join(" ", Environment.GetCommandLineArgs())}");
            Write($"desktop={CqLaunchOptions.DesktopPassthrough}");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AfterScene()
        {
            if (Application.isEditor)
                return;

            if (!CqLaunchOptions.DesktopPassthrough)
            {
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
                Write($"windowed 1280x720 screen={Screen.width}x{Screen.height}");
            }
            else
            {
                WinWorkArea.TryFitGameWindow(true);
                var area = ShellUiUtil.UsableScreenRect();
                Write(
                    $"desktop shell usable={area.width}x{area.height} @ ({area.x},{area.y}) " +
                    $"screen={Screen.width}x{Screen.height}");
            }
        }

        public static void Write(string msg)
        {
            var line = $"[{DateTime.Now:HH:mm:ss}] {msg}";
            Debug.Log(line);

            foreach (var path in AllLogPaths())
            {
                try
                {
                    var dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir))
                        Directory.CreateDirectory(dir);
                    File.AppendAllText(path, line + Environment.NewLine);
                }
                catch
                {
                    // try next path
                }
            }
        }

        static void ResetLog()
        {
            var header = $"=== TBH_CQ log {DateTime.Now:yyyy-MM-dd HH:mm:ss} ==={Environment.NewLine}";
            foreach (var path in AllLogPaths())
            {
                try
                {
                    var dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir))
                        Directory.CreateDirectory(dir);
                    File.WriteAllText(path, header);
                }
                catch
                {
                    // ignore
                }
            }
        }

        static IEnumerable<string> AllLogPaths()
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in CandidatePaths())
            {
                if (string.IsNullOrWhiteSpace(p))
                    continue;
                var full = Path.GetFullPath(p);
                if (seen.Add(full))
                    yield return full;
            }
        }

        static IEnumerable<string> CandidatePaths()
        {
            var exeDir = ResolveExeDir();
            if (!string.IsNullOrEmpty(exeDir))
                yield return Path.Combine(exeDir, "TBH_CQ_last_run.txt");

            var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if (!string.IsNullOrEmpty(desktop))
                yield return Path.Combine(desktop, "TBH_CQ_last_run.txt");

            var user = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!string.IsNullOrEmpty(user))
            {
                yield return Path.Combine(user, "Desktop", "TBH_CQ_last_run.txt");
                yield return Path.Combine(user, "OneDrive", "Desktop", "TBH_CQ_last_run.txt");
            }

            yield return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "TBH_CQ",
                "last_run.txt");
        }

        static string ResolvePrimaryPath()
        {
            foreach (var path in CandidatePaths())
            {
                if (string.IsNullOrWhiteSpace(path))
                    continue;
                return Path.GetFullPath(path);
            }
            return "TBH_CQ_last_run.txt";
        }

        static string ResolveExeDir()
        {
            try
            {
                var args = Environment.GetCommandLineArgs();
                if (args.Length > 0 && !string.IsNullOrEmpty(args[0]))
                {
                    var dir = Path.GetDirectoryName(Path.GetFullPath(args[0]));
                    if (!string.IsNullOrEmpty(dir))
                        return dir;
                }
            }
            catch
            {
                // ignore
            }

            if (!Application.isEditor && !string.IsNullOrEmpty(Application.dataPath))
            {
                var dir = Path.GetDirectoryName(Application.dataPath);
                if (!string.IsNullOrEmpty(dir))
                    return dir;
            }

            return "";
        }
    }
}
