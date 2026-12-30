using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>本局增量随玩家存档保存，确认结档时才汇入生涯总数，防止读档或预览结算重复累计。</summary>
[Serializable]
public sealed class AchievementTotals
{
    public long income;
    public int work;
    public int purchases;
    public int orders;
    public int catches;
    public int draws;

    public AchievementTotals Copy() => (AchievementTotals)MemberwiseClone();

    internal void Merge(PlayerInfoData run)
    {
        income += run.achievementTotals.income;
        work += run.achievementTotals.work;
        purchases += run.achievementTotals.purchases;
        orders += run.achievementTotals.orders;
        catches += run.fishCatchCount;
        draws += run.normalLotteryDrawSerial;
    }
}

internal static class AchievementProgress
{
    internal const string Discovery = "Discovery";
    private static readonly Queue<(string message, cfg.Achievement entry)> Notices =
        new Queue<(string, cfg.Achievement)>();
    private static float _showAfter;

    internal static bool IsSecret(cfg.Achievement entry) =>
        entry.Condition == Discovery || entry.Condition == StoryMissions.AchievementCondition;

    internal static void Announce(cfg.Achievement entry)
    {
        QueueNotice(null, entry);
    }

    // 共用延迟提示，避免收杆提示、成果弹窗和成就互相覆盖。
    internal static void QueueNotice(string message, cfg.Achievement entry = null)
    {
        Notices.Enqueue((message, entry));
        _showAfter = Mathf.Max(_showAfter, Time.unscaledTime + 0.8f);
    }

    internal static void ResetNotices()
    {
        Notices.Clear();
        _showAfter = 0f;
    }

    internal static void ShowPending()
    {
        if (Notices.Count == 0 || Time.unscaledTime < _showAfter) return;
        UIManager ui = UIManager.GetInstance();
        if (ui.HasActiveOrQueuedRewardPanel || ui.GetOpeningPanel(GlobalDefine.DialogueView) != null) return;
        if (ui.GetOpeningPanel(AchievementToast.Path) != null || AchievementToast.IsOpening) return;
        var notice = Notices.Dequeue();
        _showAfter = Time.unscaledTime + 3.5f;
        if (notice.entry != null) AchievementToast.Show(notice.entry);
        else CommonTipView.Show(notice.message);
    }

    internal static void Discover(string key)
    {
        var table = DataTableMananger.GetInstance().Tables?.AchievementTable;
        if (table == null) return;
        foreach (var entry in table.DataList)
            if (entry.Condition == Discovery && entry.Target == key)
                GlobalInfoManager.GetInstance().AwardAchievement(entry);
    }

    internal static void Check(string condition, long value)
    {
        var table = DataTableMananger.GetInstance().Tables?.AchievementTable;
        if (table == null || value <= 0) return;
        foreach (var entry in table.DataList)
        {
            if (entry.Condition == condition && int.TryParse(entry.Target, out int threshold) &&
                threshold > 0 && value >= threshold)
                GlobalInfoManager.GetInstance().AwardAchievement(entry);
        }
    }

    internal static void CheckMedals(PlayerInfoData data)
    {
        var tables = DataTableMananger.GetInstance().Tables;
        if (tables == null || data.fishRecords == null || tables.FishTable.DataList.Count == 0) return;
        int minimum = 4;
        foreach (var fish in tables.FishTable.DataList)
        {
            var record = data.fishRecords.Find(r => r != null && r.fishId == fish.Id);
            if (record == null) return;
            minimum = Mathf.Min(minimum, PlayerInfoManager.GetFishMedalLevel(fish, record.maxLengthCm));
            if (minimum == 0) return;
        }

        foreach (var entry in tables.AchievementTable.DataList)
        {
            if (entry.Condition != "FishMedalAll") continue;
            if (minimum >= MedalLevel(entry.Target)) GlobalInfoManager.GetInstance().AwardAchievement(entry);
        }
    }

    private static int MedalLevel(string target) => target switch
    {
        "bronze" => 1, "silver" => 2, "gold" => 3, "perfect" => 4, _ => int.MaxValue
    };

    // 公开成就的分子采用与结算相同的口径。没有存档时不使用上一次留在内存里的玩家对象。
    internal static string PublicProgress(cfg.Achievement entry, PlayerInfoData run)
    {
        if (IsSecret(entry)) return "";
        var global = GlobalInfoManager.GetInstance();
        var bank = global.SettledAchievements;
        var current = run?.achievementTotals;
        var tables = DataTableMananger.GetInstance().Tables;
        if (entry.Condition == "FishMedalAll")
        {
            int count = 0;
            int level = MedalLevel(entry.Target);
            foreach (var fish in tables.FishTable.DataList)
            {
                var record = run?.fishRecords?.Find(r => r != null && r.fishId == fish.Id);
                if (record != null && PlayerInfoManager.GetFishMedalLevel(fish, record.maxLengthCm) >= level)
                    count++;
            }
            return $"{count}/{tables.FishTable.DataList.Count}";
        }

        if (!int.TryParse(entry.Target, out int target) || target <= 0) return "";
        long progress;
        switch (entry.Condition)
        {
            case "SimulationCoinTotal": progress = bank.income + (current?.income ?? 0); break;
            case "WorkCount": progress = bank.work + (current?.work ?? 0); break;
            case "KitchenOrderCount": progress = bank.orders + (current?.orders ?? 0); break;
            case "ConveniencePurchaseCount": progress = bank.purchases + (current?.purchases ?? 0); break;
            case "FishCatchCount": progress = bank.catches + (run?.fishCatchCount ?? 0); break;
            case "NormalLotteryCount": progress = bank.draws + (run?.normalLotteryDrawSerial ?? 0); break;
            case "HomeUnlockCount": progress = run?.unlockedHomeIds?.Count ?? 0; break;
            case "HomeSatisfaction":
                float total = 0;
                if (run?.unlockedHomeIds != null)
                    foreach (int id in run.unlockedHomeIds)
                        total += tables.HomeTable.GetOrDefault(id)?.Satisfaction ?? 0;
                progress = Mathf.FloorToInt(total);
                break;
            case "CommunityCentreLevel": progress = run?.communityCentreLevel ?? 1; break;
            case "AgeReached": progress = run?.currentAge ?? PlayerInfoManager.NewGameStartingAge; break;
            case "GrowUnlockCount": progress = global.UnlockedTalentCount; break;
            case SpecialLottery.AchievementCondition:
                progress = run?.cardLotteryItems?.Count ?? 0;
                break;
            default: return "";
        }
        return $"{Math.Min(progress, target)}/{target}";
    }

    internal static void CheckLoaded(PlayerInfoData data, float satisfaction)
    {
        var global = GlobalInfoManager.GetInstance();
        var career = global.SettledAchievements;
        Check("SimulationCoinTotal", career.income + data.achievementTotals.income);
        Check("FishCatchCount", career.catches + data.fishCatchCount);
        Check("NormalLotteryCount", career.draws + data.normalLotteryDrawSerial);
        Check("WorkCount", career.work + data.achievementTotals.work);
        Check("ConveniencePurchaseCount", career.purchases + data.achievementTotals.purchases);
        Check("KitchenOrderCount", career.orders + data.achievementTotals.orders);
        Check("HomeUnlockCount", data.unlockedHomeIds.Count);
        Check("HomeSatisfaction", Mathf.FloorToInt(satisfaction));
        Check("CommunityCentreLevel", data.communityCentreLevel);
        Check("AgeReached", data.currentAge);
        Check("GrowUnlockCount", global.UnlockedTalentCount);
        CheckMedals(data);
    }
}
