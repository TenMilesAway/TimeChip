using System.Collections.Generic;
using UnityEngine;
using RedSaw.MissionSystem;

public class MissionRewardCommon : MissionReward
{
    public List<CommonRewardItemData> rewards;
    public bool grantBeforePanel;

    public override void ApplyReward()
    {
        if (rewards == null || rewards.Count == 0)
        {
            return;
        }

        // 任务原型可能复用，保留表中数值，每次领取单独计算天赋收益。
        Grow2TalentEffectSystem talents = Grow2TalentEffectSystem.GetInstance();
        var items = rewards.ConvertAll(reward => new CommonRewardItemData
        {
            itemId = reward.itemId,
            itemCount = talents.GetMissionRewardCount(reward.itemId, reward.itemCount)
        });

        // 领取支线后会立即存档，避免在弹窗加载期间退出而丢失已领物品。
        if (grantBeforePanel) LotteryView.GrantRewards(items);
        UIManager.GetInstance().QueueRewardPanel(new OpenUIParam
        {
            data = items,
            rewardsAlreadyGranted = grantBeforePanel
        });
    }

    public static bool TryParseRewards(
        string rewardText,
        out List<CommonRewardItemData> rewards,
        out string errorMessage)
    {
        rewards = new List<CommonRewardItemData>();
        errorMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(rewardText))
        {
            return true;
        }

        string[] entries = rewardText.Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < entries.Length; i++)
        {
            string[] values = entries[i].Split(',');
            if (values.Length != 2 ||
                !int.TryParse(values[0].Trim(), out int itemId) ||
                !int.TryParse(values[1].Trim(), out int itemCount) ||
                itemId <= 0 ||
                itemCount <= 0)
            {
                errorMessage = $"奖励条目格式无效: {entries[i]}";
                rewards.Clear();
                return false;
            }

            rewards.Add(new CommonRewardItemData
            {
                itemId = itemId,
                itemCount = itemCount
            });
        }

        if (rewards.Count == 0)
        {
            errorMessage = "奖励格式无效，请使用 ItemID,num;ItemID,num。";
            return false;
        }

        return true;
    }
}
