using System;
using System.Collections.Generic;

/// <summary>
/// 剧情首章在 mission 表以 story:权重 开头，附加条件仍用 & 连接。
/// 后续章节沿用 mission 和 missionSelect，选过的路线在本局内固定。
/// </summary>
internal static class StoryMissions
{
    internal const string Message = "StoryAction";
    internal const string OpeningPrefix = "story:";
    internal const string AchievementCondition = "StoryEnding";
    internal const string Fishing = "fishCaught:";
    internal const string Canteen = "kitchenLevel:";
    private const int FirstMonth = 6;
    private const int Interval = 4;

    // 同一条支线沿用同一个熟面孔，未指定的故事用任务表中的道具图标。
    internal static string Portrait(cfg.Mission mission)
    {
        if (mission.Message != Message || string.IsNullOrEmpty(mission.DialogueStart)) return null;
        switch (mission.DialogueStart.Split(',')[0])
        {
            case "BranchReport": return "role_daughter_smile";
            case "BranchRadio": return "xiong_dashan_happy";
            case "BranchDumplings": return "role_girlfriend_delighted";
            case "BranchLunch": return "tu_anning_doctor_avatar";
            case "BranchCat": return "lu_boan_happy";
            case "BranchRiver": return "hu_xiaoman_happy";
            case "BranchFloat": return "role_daughter_yeah";
            case "BranchBasket": return "hu_xiaoman_avatar";
            case "BranchPier": return "xiong_dashan_normal";
            case "BranchApron": return "role_daughter_adore";
            case "BranchNight": return "lu_boan_avatar";
            default: return null;
        }
    }

    internal static bool IsOpening(cfg.Mission mission)
    {
        return mission.Message == Message &&
            mission.Condition.StartsWith(OpeningPrefix, StringComparison.Ordinal);
    }

    internal static void TryStartSeries(
        PlayerInfoManager player, PlayerInfoData snapshot, Func<cfg.Mission, bool> meetsConditions, string venue)
    {
        int month = (player.CurrentAge - PlayerInfoManager.NewGameStartingAge) * 12 + player.CurrentMonth;
        // 从河边或食堂回家时可优先遇到当地故事。同一个月不会再开启第二条新线。
        int earliest = venue == null ? player.NextStoryMonth : player.NextStoryMonth - Interval + 1;
        if (month < FirstMonth || month < earliest) return;

        var table = DataTableMananger.GetInstance().Tables.MissionTable;
        // 包括尚未作出选择、等待领奖的章节。居民委托和主线不占这个位置。
        foreach (PlayerMissionData active in snapshot.activeMissions)
        {
            if (int.TryParse(active.missionId, out int id) && table.GetOrDefault(id)?.Message == Message)
                return;
        }

        var candidates = new List<(int id, int weight)>();
        foreach (cfg.Mission mission in table.DataList)
        {
            if (!IsOpening(mission) || player.HasCompletedMission(mission.Id) || !meetsConditions(mission))
                continue;

            if (venue != null && mission.Condition.IndexOf("&" + venue, StringComparison.Ordinal) < 0)
                continue;

            string weight = mission.Condition.Split('&')[0].Substring(OpeningPrefix.Length);
            if (int.TryParse(weight, out int value) && value > 0)
                candidates.Add((mission.Id, value));
        }

        if (candidates.Count == 0) return;
        bool first = player.NextStoryMonth == 0;
        GlobalInfoManager global = GlobalInfoManager.GetInstance();
        if (first && candidates.Count > 1)
        {
            candidates.RemoveAll(pair => pair.id == global.LastOpeningStoryId);
        }

        int total = 0;
        foreach (var candidate in candidates) total += candidate.weight;
        int roll = TurnRandom.Range("Mission.Story.Opening", 0, total);
        foreach (var candidate in candidates)
        {
            roll -= candidate.weight;
            if (roll >= 0) continue;
            if (MissionAPI.TryStartMissionById(candidate.id))
            {
                player.NextStoryMonth = month + Interval;
                if (first) global.LastOpeningStoryId = candidate.id;
                Launcher.Instance?.SaveCurrentGame();
            }
            return;
        }
    }
}
