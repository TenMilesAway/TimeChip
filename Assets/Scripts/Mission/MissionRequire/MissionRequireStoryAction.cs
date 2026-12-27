using RedSaw.MissionSystem;

/// <summary>支线只要求完成约定的那次行动，不累计背包数量或一次捕获的鱼数。</summary>
public sealed class MissionRequireStoryAction : MissionRequire<MissionMessage>
{
    private readonly MissionEventType _action;

    public MissionRequireStoryAction(MissionEventType action)
    {
        _action = action;
    }

    public override bool CheckMessage(MissionMessage message) => message.type == _action;

    public sealed class Handle : MissionRequireHandle<MissionMessage>, IMissionProgressHandle
    {
        public Handle(MissionRequireStoryAction require) : base(require) { }

        public int CurrentCount { get; private set; }
        public int TargetCount => 1;

        public void RestoreProgress(int progress)
        {
            CurrentCount = progress > 0 ? 1 : 0;
        }

        protected override bool UseMessage(MissionMessage message)
        {
            CurrentCount = 1;
            return true;
        }
    }
}
