namespace TBH.CQ.Presentation.Notification
{
    public interface INotificationPresenter
    {
        void Present(in NotificationRequest request, AudioIntrusionProfile profile);
        void Tick();
        void ClearStatusLine();
    }
}
