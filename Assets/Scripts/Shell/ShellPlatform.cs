namespace TBH.CQ.Shell
{
    /// <summary>Editor Play 只做 UI 预览；Win32 壳层仅在 Windows 独立构建启用。</summary>
    public static class ShellPlatform
    {
        public static bool UseNativeDesktopShell
        {
            get
            {
#if UNITY_EDITOR
                return false;
#elif UNITY_STANDALONE_WIN
                return CqLaunchOptions.DesktopPassthrough;
#else
                return false;
#endif
            }
        }
    }
}
