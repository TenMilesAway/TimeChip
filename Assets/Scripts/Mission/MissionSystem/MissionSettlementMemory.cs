using System.Collections.Generic;
using cfg;

/// <summary>
/// 以结算时的日期和任务记录计算时光点数，开局当月不计入。
/// </summary>
public static class MissionSettlementMemory
{
    private const int IllnessMissionId = 2000;

    public readonly struct Result
    {
        public readonly int Months;
        public readonly int Missions;
        public readonly int TalentBonus;
        public readonly int StarterBonus;
        public readonly bool IsFirstIllness;
        public int Total => Months + Missions + TalentBonus + StarterBonus;

        public Result(int months, int missions, int talentBonus, int starterBonus, bool isFirstIllness)
        {
            Months = months;
            Missions = missions;
            TalentBonus = talentBonus;
            StarterBonus = starterBonus;
            IsFirstIllness = isFirstIllness;
        }
    }

    /// <summary>
    /// 统计已完成任务在配置表中的 <see cref="Mission.SettlementMemoryPoint"/> 之和。
    /// </summary>
    public static int SumForCompletedMissions(IReadOnlyList<string> completedMissionIds)
    {
        if (completedMissionIds == null || completedMissionIds.Count == 0)
        {
            return 0;
        }

        Tables tables = DataTableMananger.GetInstance().Tables;
        if (tables?.MissionTable == null)
        {
            return 0;
        }

        int total = 0;
        HashSet<int> counted = new HashSet<int>();
        for (int i = 0; i < completedMissionIds.Count; i++)
        {
            string missionIdText = completedMissionIds[i];
            if (string.IsNullOrWhiteSpace(missionIdText) ||
                !int.TryParse(missionIdText, out int missionId) || !counted.Add(missionId))
            {
                continue;
            }

            Mission missionConfig = tables.MissionTable.GetOrDefault(missionId);
            if (missionConfig == null || missionConfig.SettlementMemoryPoint <= 0)
            {
                continue;
            }

            total += missionConfig.SettlementMemoryPoint;
        }

        return total;
    }

    public static Result Calculate(PlayerInfoData player, cfg.Mission failedMission)
    {
        GlobalInfoManager global = GlobalInfoManager.GetInstance();
        // 只判断最终导致结档的任务。触发后恢复、其他任务失败和主动结档都不消耗豁免。
        bool firstIllness = failedMission?.Id == IllnessMissionId && !global.FirstIllnessExcluded;
        int months = System.Math.Max(0,
            (player.currentAge - PlayerInfoManager.NewGameStartingAge) * 12 + player.currentMonth - 1);
        int missions = SumForCompletedMissions(player.completedMissionIds);
        int basePoints = months + missions;
        int total = Grow2TalentEffectSystem.GetInstance().ApplyMemoryGainBonus(basePoints);
        int starterBonus = failedMission != null && !firstIllness ? GetStarterBonus(total) : 0;
        return new Result(months, missions, total - basePoints, starterBonus, firstIllness);
    }

    // 正式局自然失败时，只补足点亮起点所缺的部分。
    private static int GetStarterBonus(int runPoints)
    {
        GlobalInfoManager global = GlobalInfoManager.GetInstance();
        cfg.Grow2 first = DataTableMananger.GetInstance().Tables.Grow2Table
            .GetOrDefault(Grow2TalentEffectSystem.TimeEchoTalentId);
        if (first == null || global.IsGrow2TalentUnlocked(first.Id))
        {
            return 0;
        }

        return System.Math.Max(0, first.MemoryPointCost - global.MemoryPoints - runPoints);
    }
}
