using System;
using System.Collections.Generic;

/// <summary>增益列表中的一行。固定值与倍率可以同一行展示，但不能相加。</summary>
public readonly struct PermanentBuffLine
{
    public readonly string Label;
    public readonly string Value;

    public PermanentBuffLine(string label, string value)
    {
        Label = label;
        Value = value;
    }
}

public static class PermanentBuffListPresentation
{
    private const string Coin = "D5FF00";
    private const string Health = "FA9C00";
    private const string Other = "00FFFA";

    private static string Highlight(string value, string color = Other)
        => $"<color=#{color}>{value}</color>";

    // 天赋内部先按点数相加，普通 BUFF 的倍率按 BuffSystem 的结算顺序连乘。
    public static List<PermanentBuffLine> BuildStackedDisplayLines(
        Grow2TalentBonuses talents, IReadOnlyList<cfg.BuffConfig> permanentBuffs = null, float satisfaction = 0f)
    {
        var lines = new List<PermanentBuffLine>();
        var factors = new Dictionary<string, float>();
        var descriptions = new List<string>();
        if (permanentBuffs != null)
        {
            foreach (cfg.BuffConfig buff in permanentBuffs)
            {
                if (buff == null || satisfaction < buff.MinSatisfaction) continue;
                Accumulate(buff.EffectType, buff.EffectValue);
                Accumulate(buff.ExtraEffectType, buff.ExtraEffectValue);
                if (string.IsNullOrEmpty(buff.EffectType) && string.IsNullOrEmpty(buff.ExtraEffectType))
                {
                    string desc = string.IsNullOrEmpty(buff.Desc) ? buff.Name : buff.Desc;
                    if (!string.IsNullOrEmpty(desc) && !desc.StartsWith("解锁", StringComparison.Ordinal)
                        && !descriptions.Contains(desc)) descriptions.Add(desc);
                }
            }
        }

        AddPrice("零工报酬", "WorkCoinMultiplier", talents[Grow2Effect.WorkIncome]);
        Add(Grow2Effect.WorkExperience, "零工职业经验");
        Add(Grow2Effect.MissionReward, "任务模拟币奖励");
        AddPrice("商品及治疗价格", "ShopPriceMultiplier", -talents[Grow2Effect.ShopDiscount]);
        Add(Grow2Effect.FurnitureDiscountPct, "家具额外折扣");
        Add(Grow2Effect.AnnualCoins, "每年 12 月奖金");

        AddMultiplier("零工健康消耗", "WorkHealthCostMultiplier", color: Health);
        Add(Grow2Effect.Health, "零工及翻找健康消耗");
        Add(Grow2Effect.HealthFree, "零工及翻找免消耗率");
        Add(Grow2Effect.StartingHealth, "开局健康及上限");
        Add(Grow2Effect.MonthlyHealth, "月初恢复健康");
        Add(Grow2Effect.ClinicRecovery, "每次治疗恢复健康");
        AddMultiplier("治疗及药物恢复量", "TreatmentAndDrugEffectMultiplier", color: Health);
        AddMultiplier("治疗费用", "TreatmentCostMultiplier", color: Coin);

        Add(Grow2Effect.CommunityRandomPct, "社区事件概率");
        AddMultiplier("社区中心经验", "CommunityExperienceMultiplier", talents[Grow2Effect.CommunityExperiencePct]);
        Add(Grow2Effect.MonthlyOfferPct, "每月社区委托概率");
        AddMultiplier("正面机遇权重", "PositiveEncounterWeightMultiplier");
        AddMultiplier("机遇奖励", "PositiveEncounterRewardMultiplier");
        AddMultiplier("钓鱼进度", "FishCatchProgressMultiplier");
        Add(Grow2Effect.FishRarePct, "稀有鱼权重");
        Add(Grow2Effect.FishSalePct, "鱼获基础售价");
        AddMultiplier("抽奖高品质权重", "RareLotteryRewardWeightMultiplier", talents[Grow2Effect.LotteryLuck]);
        Add(Grow2Effect.MemoryGainPct, "结算时光点数");
        Add(Grow2Effect.OfflineCapHours, "离线时长上限");

        foreach (string key in new SortedSet<string>(factors.Keys, StringComparer.Ordinal))
            AddMultiplier(key, key);
        foreach (string desc in descriptions)
            lines.Add(new PermanentBuffLine(desc, string.Empty));
        return lines;

        void Accumulate(string type, float value)
        {
            if (string.IsNullOrEmpty(type) || type.StartsWith("Unlock", StringComparison.Ordinal)) return;
            float current = factors.TryGetValue(type, out float factor) ? factor : 1f;
            factors[type] = current * (1f + value);
        }

        float TakeFactor(string type)
        {
            if (!factors.TryGetValue(type, out float factor)) return 1f;
            factors.Remove(type);
            return factor;
        }

        void Add(Grow2Effect type, string label)
        {
            int value = talents[type];
            if (value != 0) lines.Add(new PermanentBuffLine(label, FormatTalentValue(type, value)));
        }

        void AddPrice(string label, string type, int flat)
        {
            string value = Percent(TakeFactor(type));
            if (value.Length > 0) value = Highlight(value, Coin);
            if (flat != 0)
            {
                if (value.Length > 0) value += "  再 ";
                value += Highlight($"{flat:+0;-0}", Coin) + " 模拟币";
            }
            if (value.Length > 0) lines.Add(new PermanentBuffLine(label, value));
        }

        void AddMultiplier(string label, string type, int talentPercent = 0, string color = Other)
        {
            float factor = TakeFactor(type) * (1f + talentPercent / 100f);
            string value = Percent(factor);
            if (value.Length == 0) return;
            if (type.EndsWith("WeightMultiplier", StringComparison.Ordinal)) value = $"×{factor:0.00##}";
            lines.Add(new PermanentBuffLine(label, Highlight(value, color)));
        }
    }

    public static string FormatTalentValue(Grow2Effect effect, int amount)
    {
        switch (effect)
        {
            case Grow2Effect.WorkIncome:
            case Grow2Effect.MissionReward:
            case Grow2Effect.AnnualCoins: return Highlight($"+{amount}", Coin) + " 模拟币";
            case Grow2Effect.ShopDiscount: return Highlight($"-{amount}", Coin) + " 模拟币";
            case Grow2Effect.Health: return Highlight($"-{amount}", Health) + " 点";
            case Grow2Effect.HealthFree: return Highlight($"+{amount}%", Health);
            case Grow2Effect.WorkExperience: return Highlight($"+{amount}") + " 点";
            case Grow2Effect.ClinicRecovery:
            case Grow2Effect.MonthlyHealth:
            case Grow2Effect.StartingHealth: return Highlight($"+{amount}", Health) + " 点";
            case Grow2Effect.FurnitureDiscountPct: return Highlight($"-{amount}%", Coin);
            case Grow2Effect.FishSalePct: return Highlight($"+{amount}%", Coin);
            case Grow2Effect.OfflineCapHours: return Highlight($"+{amount}") + " 小时";
            default: return Highlight($"+{amount}%");
        }
    }

    private static string Percent(float factor)
    {
        float percent = (factor - 1f) * 100f;
        return Math.Abs(percent) < 0.005f ? string.Empty : $"{percent:+0.##;-0.##}%";
    }
}
