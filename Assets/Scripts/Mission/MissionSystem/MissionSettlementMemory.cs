using System.Collections.Generic;
using cfg;

/// <summary>
/// 以结算时的日期和任务记录计算时光点数，开局当月不计入。
/// </summary>
public static class MissionSettlementMemory
{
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
        for (int i = 0; i < completedMissionIds.Count; i++)
        {
            string missionIdText = completedMissionIds[i];
            if (string.IsNullOrWhiteSpace(missionIdText) ||
                !int.TryParse(missionIdText, out int missionId))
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

    public static int CalculateForRun(PlayerInfoData player)
    {
        int months = (player.currentAge - PlayerInfoManager.NewGameStartingAge) * 12 + player.currentMonth - 1;
        int basePoints = System.Math.Max(0, months) + SumForCompletedMissions(player.completedMissionIds);
        return Grow2TalentEffectSystem.GetInstance().ApplyMemoryGainBonus(basePoints);
    }
}
