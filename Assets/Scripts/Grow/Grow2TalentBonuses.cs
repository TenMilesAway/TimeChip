using System;
using System.Collections.Generic;

/// <summary>名称对应 grow2 表的单项效果。复合天赋先拆分，再按项求和。</summary>
public enum Grow2Effect
{
    WorkIncome, WorkExperience, MissionReward, ShopDiscount, FurnitureDiscountPct, AnnualCoins,
    Health, HealthFree, StartingHealth, MonthlyHealth, ClinicRecovery,
    CommunityRandomPct, CommunityExperiencePct, MonthlyOfferPct,
    FishRarePct, FishSalePct, LotteryLuck, MemoryGainPct, OfflineCapHours
}

/// <summary>点亮的天赋快照。局外预览和本局结算共用算法，不往玩家 BUFF 存档里写副本。</summary>
public sealed class Grow2TalentBonuses
{
    private readonly Dictionary<Grow2Effect, int> _totals = new Dictionary<Grow2Effect, int>();

    public static readonly Grow2TalentBonuses Empty = new Grow2TalentBonuses();
    public int this[Grow2Effect effect] => _totals.TryGetValue(effect, out int value) ? value : 0;

    private Grow2TalentBonuses() { }

    public static Grow2TalentBonuses Calculate(cfg.Grow2Table table, HashSet<int> unlocked)
    {
        if (table == null || unlocked == null || unlocked.Count == 0) return Empty;

        var result = new Grow2TalentBonuses();
        foreach (cfg.Grow2 node in table.DataList)
        {
            if (!unlocked.Contains(node.Id)) continue;
            if (node.Effect == "TimeEcho")
            {
                result.Add(Grow2Effect.WorkIncome, node.EffectValue);
                result.Add(Grow2Effect.MemoryGainPct, 2);
            }
            else if (Enum.TryParse(node.Effect, out Grow2Effect effect))
            {
                result.Add(effect, node.EffectValue);
            }
            else
            {
                UnityEngine.Debug.LogWarning($"[Grow2 天赋] 未实现的效果类型：{node.Effect}");
            }
        }
        return result;
    }

    private void Add(Grow2Effect effect, int value)
    {
        _totals[effect] = this[effect] + value;
    }
}
