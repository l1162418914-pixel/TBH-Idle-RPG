using TBH.CQ.UI;

namespace TBH.CQ.Presentation.Notification
{
    /// <summary>按 Quiet / Normal 路由飘字与状态条。</summary>
    public sealed class StageBandNotificationPresenter : INotificationPresenter
    {
        public void Present(in NotificationRequest request, AudioIntrusionProfile profile)
        {
            if (request.ForceQuiet)
            {
                PresentQuiet(in request);
                return;
            }

            switch (profile)
            {
                case AudioIntrusionProfile.Quiet:
                    PresentQuiet(in request);
                    break;
                default:
                    PresentNormal(in request);
                    break;
            }
        }

        public void Tick() => CqExpeditionStatusToast.Tick();

        public void ClearStatusLine() => CqExpeditionStatusToast.ClearSticky();

        static void PresentQuiet(in NotificationRequest request)
        {
            switch (request.Topic)
            {
                case NotificationTopic.GoldGained:
                    if (request.Amount > 0)
                        CqQuietGoldFloat.Show(request.Amount);
                    break;
                case NotificationTopic.RunLoopStopped:
                    CqExpeditionStatusToast.ClearSticky();
                    break;
                case NotificationTopic.Hint:
                    if (!string.IsNullOrEmpty(request.Message))
                        CqExpeditionStatusToast.Show(request.Message, request.Duration);
                    break;
                // Quiet：不显示接战状态条，避免右栏信息打扰左营
            }
        }

        static void PresentNormal(in NotificationRequest request)
        {
            switch (request.Topic)
            {
                case NotificationTopic.GoldGained:
                    if (request.Amount > 0)
                        CqQuietGoldFloat.Show(request.Amount);
                    break;
                case NotificationTopic.ExpeditionPhase:
                    if (!string.IsNullOrEmpty(request.Message))
                        CqExpeditionStatusToast.ShowSticky(request.Message);
                    break;
                case NotificationTopic.RunLoopStopped:
                    CqExpeditionStatusToast.ClearSticky();
                    if (!string.IsNullOrEmpty(request.Message))
                        CqExpeditionStatusToast.Show(request.Message, request.Duration);
                    break;
                case NotificationTopic.Hint:
                    if (!string.IsNullOrEmpty(request.Message))
                        CqExpeditionStatusToast.Show(request.Message, request.Duration);
                    break;
                default:
                    if (request.Channel == NotificationChannel.StatusLine && !string.IsNullOrEmpty(request.Message))
                        CqExpeditionStatusToast.ShowSticky(request.Message);
                    else if (!string.IsNullOrEmpty(request.Message))
                        CqExpeditionStatusToast.Show(request.Message, request.Duration);
                    break;
            }
        }
    }
}
