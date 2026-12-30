using System;
using System.Collections.Generic;
using RedSaw.MissionSystem;

// 一条路线对应一章中的一个选项。例 FishCatch:2:unique>FishAlbum，描述用 | 分步。
// 第三段也可写允许的物品 ID，例如 KitchenCook:1:7006,7008。
internal sealed class StoryRoute : MissionProperty
{
    internal const int Listener = -2;
    private sealed class Step
    {
        internal MissionEventType Action;
        internal int Count;
        internal bool Unique;
        internal HashSet<int> Allowed;
    }

    private readonly List<Step> _steps = new List<Step>();
    private readonly HashSet<int> _collected = new HashSet<int>();
    internal int Total { get; private set; }
    internal int Progress { get; private set; }
    private int _index;
    private int _start;
    private Step Current => _steps[_index];
    internal MissionEventType Action => Current.Action;

    internal static bool TryParse(string target, out StoryRoute route)
    {
        route = new StoryRoute();
        if (string.IsNullOrEmpty(target)) return false;
        foreach (string token in target.Split('>'))
        {
            string[] parts = token.Split(':');
            var step = new Step { Count = 1 };
            if (parts.Length > 3 || !Enum.TryParse(parts[0], out step.Action) ||
                step.Action.ToString() != parts[0] || !Enum.IsDefined(typeof(MissionEventType), step.Action))
                return false;
            if (parts.Length > 1 && (!int.TryParse(parts[1], out step.Count) || step.Count < 1))
                return false;
            if (parts.Length == 3)
            {
                step.Unique = parts[2] == "unique";
                if (!step.Unique)
                {
                    step.Allowed = new HashSet<int>();
                    foreach (string value in parts[2].Split(','))
                    {
                        if (!int.TryParse(value, out int id) || id <= 0) return false;
                        step.Allowed.Add(id);
                    }
                }
            }
            route._steps.Add(step);
            route.Total += step.Count;
        }
        return true;
    }

    internal bool Accepts(MissionMessage message)
    {
        if (Progress >= Total || message.type != Action || message.amount <= 0) return false;
        if (!Current.Unique && Current.Allowed == null) return true;
        if (!int.TryParse(message.args, out int id) || id <= 0) return false;
        return Current.Unique ? !_collected.Contains(id) : Current.Allowed.Contains(id);
    }

    internal void Record(MissionMessage message)
    {
        if (Current.Unique) _collected.Add(int.Parse(message.args));
        int remaining = _start + Current.Count - Progress;
        Progress += Current.Unique ? 1 : Math.Min(remaining, message.amount);
        if (Progress < Total && Progress == _start + Current.Count)
        {
            _start = Progress;
            _index++;
            _collected.Clear();
        }
    }

    internal string Describe(string desc)
    {
        string[] steps = desc.Split('|');
        if (_index >= steps.Length) return desc;
        string text = steps[_index];
        if (_steps.Count > 1 && Current.Count > 1)
            text += $" <color=#00FFFA>({Progress - _start}/{Current.Count})</color>";
        return text;
    }

    // 首位由通用任务系统写入。旧版支线只存一位，1 表示已完成待领取。
    internal void SaveCollection(List<int> values)
    {
        values.Add(_collected.Count);
        values.AddRange(_collected);
    }

    internal void RestoreCollection(List<int> values)
    {
        if (values == null || values.Count == 0) return;
        if (values.Count == 1 && values[0] > 0) values[0] = Total;
        for (int i = 2; i < values.Count; i++) _collected.Add(values[i]);
    }

    internal void Restore(int count)
    {
        Progress = Math.Max(0, Math.Min(count, Total));
        _index = _start = 0;
        while (_index + 1 < _steps.Count && Progress >= _start + Current.Count)
        {
            _start += Current.Count;
            _index++;
        }
    }
}

public sealed class MissionRequireStoryAction : MissionRequire<MissionMessage>
{
    private readonly StoryRoute _route;

    internal MissionRequireStoryAction(StoryRoute route) => _route = route;
    public override bool CheckMessage(MissionMessage message) => _route.Accepts(message);

    public sealed class Handle : MissionRequireHandle<MissionMessage>, IMissionProgressHandle
    {
        private readonly StoryRoute _route;
        public Handle(MissionRequireStoryAction require) : base(require) => _route = require._route;
        public int CurrentCount => _route.Progress;
        public int TargetCount => _route.Total;
        public void RestoreProgress(int progress) => _route.Restore(progress);
        protected override bool UseMessage(MissionMessage message)
        {
            _route.Record(message);
            return CurrentCount >= TargetCount;
        }
    }
}
