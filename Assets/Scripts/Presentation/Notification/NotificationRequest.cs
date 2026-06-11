namespace TBH.CQ.Presentation.Notification
{
    public readonly struct NotificationRequest
    {
        public NotificationTopic Topic { get; }
        public NotificationChannel Channel { get; }
        public string Message { get; }
        public long Amount { get; }
        /// <summary>战后等：始终走 Quiet 飘字，不受 Normal 打扰。</summary>
        public bool ForceQuiet { get; }
        public float Duration { get; }

        public NotificationRequest(
            NotificationTopic topic,
            NotificationChannel channel,
            string message = null,
            long amount = 0,
            bool forceQuiet = false,
            float duration = 2.5f)
        {
            Topic = topic;
            Channel = channel;
            Message = message;
            Amount = amount;
            ForceQuiet = forceQuiet;
            Duration = duration;
        }
    }
}
