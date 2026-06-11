namespace TBH.CQ.Gameplay.CampTask
{
    public readonly struct CampTaskSessionSnapshot
    {
        public bool Active { get; }
        public CampTaskPhase Phase { get; }
        public int CurrentTaskIndex { get; }
        public int TaskCount { get; }
        public float PhaseElapsedSeconds { get; }
        public float PhaseTotalSeconds { get; }
        public float PhaseRemainingSeconds { get; }
        public int CurrentTaskDurationMinutes { get; }
        public int RestDurationMinutes { get; }
        public bool AutoAdvance { get; }

        public CampTaskSessionSnapshot(
            bool active,
            CampTaskPhase phase,
            int currentTaskIndex,
            int taskCount,
            float phaseElapsedSeconds,
            float phaseTotalSeconds,
            int currentTaskDurationMinutes,
            int restDurationMinutes,
            bool autoAdvance)
        {
            Active = active;
            Phase = phase;
            CurrentTaskIndex = currentTaskIndex;
            TaskCount = taskCount;
            PhaseElapsedSeconds = phaseElapsedSeconds;
            PhaseTotalSeconds = phaseTotalSeconds;
            PhaseRemainingSeconds = phaseTotalSeconds > 0f
                ? System.Math.Max(0f, phaseTotalSeconds - phaseElapsedSeconds)
                : 0f;
            CurrentTaskDurationMinutes = currentTaskDurationMinutes;
            RestDurationMinutes = restDurationMinutes;
            AutoAdvance = autoAdvance;
        }
    }
}
