namespace Battle
{
    public enum AttackPresentationHand
    {
        Main,
        Off
    }

    public enum AttackProgressChange
    {
        Tick,
        External,
        CycleConsumed,
        Reset,
        ScheduleChanged
    }

    public readonly struct AttackPresentation
    {
        public ITarget Target { get; }
        public AttackPresentationHand Hand { get; }
        public float Moment { get; }

        public AttackPresentation(ITarget target, AttackPresentationHand hand, float moment)
        {
            Target = target;
            Hand = hand;
            Moment = moment;
        }
    }

    public readonly struct AttackPreparationState
    {
        public float Progress { get; }
        public float MainMoment { get; }
        public float OffHandMoment { get; }
        public int ResetVersion { get; }
        public bool IsSuppressed { get; }
        public bool IsLethalStrikePending { get; }
        public bool CanPrepare { get; }

        public AttackPreparationState(float progress, float mainMoment, float offHandMoment,
            int resetVersion, bool isSuppressed, bool isLethalStrikePending, bool canPrepare)
        {
            Progress = progress;
            MainMoment = mainMoment;
            OffHandMoment = offHandMoment;
            ResetVersion = resetVersion;
            IsSuppressed = isSuppressed;
            IsLethalStrikePending = isLethalStrikePending;
            CanPrepare = canPrepare;
        }
    }
}
