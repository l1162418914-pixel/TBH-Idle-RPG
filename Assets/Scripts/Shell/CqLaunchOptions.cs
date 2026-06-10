namespace TBH.CQ.Shell
{
    /// <summary>
    /// 默认：普通可见窗口（能玩、能找得到）。
    /// 加 --desktop 才启用全屏透明 + 桌面穿透。
    /// </summary>
    public static class CqLaunchOptions
    {
        public static bool DesktopPassthrough { get; private set; }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ParseArgs()
        {
            foreach (var arg in System.Environment.GetCommandLineArgs())
            {
                if (arg == "--desktop" || arg == "--passthrough")
                    DesktopPassthrough = true;
            }
        }
    }
}
