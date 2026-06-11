namespace TBH.CQ.Presentation.Notification
{
    public enum NotificationTopic
    {
        Generic,
        /// <summary>启动提示、操作说明。</summary>
        Hint,
        /// <summary>挂机阶段（出征 / 接战 / 养伤）。</summary>
        ExpeditionPhase,
        /// <summary>挂机停止。</summary>
        RunLoopStopped,
        /// <summary>获得金币（战后、慢链等）。</summary>
        GoldGained,
    }

    public enum NotificationChannel
    {
        /// <summary>飘字优先，默认无声（Quiet 友好）。</summary>
        VisualFirst,
        /// <summary>Hud 上方一行，可 sticky。</summary>
        StatusLine,
        /// <summary>短时 toast。</summary>
        Toast,
    }
}
