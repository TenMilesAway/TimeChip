using System;
using System.Collections.Generic;

/// <summary>特殊奖池的配表、候选与概率。预览和实际抽取使用同一组权重。</summary>
internal static class SpecialLottery
{
    internal const int WheelSize = 12;
    internal const int GoldCount = 2;
    internal const int Guarantee = 4;
    internal const int BoxCount = 6;
    internal const int Side = 4;
    internal const int CardCount = Side * Side;
    internal const int LineCount = Side * 2;
    internal const string AchievementCondition = "CardLotteryComplete";

    internal static cfg.Achievement FullBoardAchievement
    {
        get
        {
            foreach (cfg.Achievement achievement in DataTableMananger.GetInstance().Tables.AchievementTable.DataList)
            {
                if (achievement.Condition == AchievementCondition &&
                    int.TryParse(achievement.Target, out int target) && target == CardCount)
                {
                    return achievement;
                }
            }

            return null;
        }
    }

    internal static bool IsScratchTicket(int itemId)
    {
        return itemId >= 8001 && itemId <= 8005;
    }

    internal static int CardOnLine(int line, int offset)
    {
        return line < Side ? line * Side + offset : offset * Side + line - Side;
    }

    internal static bool IsUnlockedCurrency(int id)
    {
        int replacement = DataTableMananger.GetInstance().Tables.ItemTable.GetOrDefault(id)?.Replace ?? 0;
        int property = replacement > 0 ? replacement : id;
        return (property != BasePropertyId.BoxCoin && property != BasePropertyId.CardCoin) ||
            PlayerInfoManager.GetInstance().HasCaughtFish;
    }

    internal static int FishUntilBox(int caught) => caught == 0 ? 1 : 5 - caught % 5;

    private const float TreasureStarChance = 0.30f;

    // 只有秘匣币按钓鱼次数发放。成功带回宝藏时另判定一次星阵币。
    internal static void AddFishingRewards(List<CommonRewardItemData> rewards, int caught, bool treasure)
    {
        if (caught < 1) return;
        int boxes = (FishUntilBox(caught - 1) == 1 ? 1 : 0) + (treasure ? 1 : 0);
        if (boxes > 0)
        {
            rewards.Add(new CommonRewardItemData { itemId = BasePropertyId.BoxCoin, itemCount = boxes });
        }

        if (treasure && PlayerInfoManager.GetInstance().OpenedCardCount < CardCount &&
            TurnRandom.Chance($"Fish.Treasure.Star.{caught}", TreasureStarChance))
        {
            rewards.Add(new CommonRewardItemData { itemId = BasePropertyId.CardCoin, itemCount = 1 });
        }
    }

    // 转盘和秘匣的 additionRewards 是金奖/珍藏候选，星阵则是固定的八份连线奖。
    internal static bool TryGetFeatured(cfg.Lottery config, out List<CommonRewardItemData> featured)
    {
        featured = null;
        if (config == null || !TryParseAdditionRewards(config.AdditionRewards, out featured)) return false;
        return featured.TrueForAll(item => HasRewardPresentation(item.itemId));
    }

    internal static bool Matches(List<CommonRewardItemData> prizes, CommonRewardItemData prize)
    {
        return prizes.Exists(p => p.itemId == prize.itemId && p.itemCount == prize.itemCount);
    }

    internal static bool IsBoardValid(List<CommonRewardItemData> board,
        List<CommonRewardItemData> featured, int size, int expectedFeatured)
    {
        if (board.Count != size) return false;
        var ids = new HashSet<int>();
        int count = 0;
        foreach (CommonRewardItemData reward in board)
        {
            if (reward == null || !ids.Add(reward.itemId) || !HasRewardPresentation(reward.itemId)) return false;
            if (Matches(featured, reward)) count++;
        }

        return count == expectedFeatured;
    }

    // 先抽取本轮的特殊奖，再按表中权重抽出不同的普通奖，最后打乱位置。
    internal static bool TryBuildBoard(cfg.Lottery config, List<CommonRewardItemData> featured,
        int count, int featuredCount, string key, bool applyLuck, out List<CommonRewardItemData> board)
    {
        board = new List<CommonRewardItemData>(count);
        var player = PlayerInfoManager.GetInstance();
        bool first = player.IsFirstTurn;
        bool Eligible(int id)
        {
            if (!HasRewardPresentation(id) || (first && IsScratchTicket(id))) return false;
            var tables = DataTableMananger.GetInstance().Tables;
            if (tables.ItemTable.GetOrDefault(id)?.Type != FurnitureSkinProgress.PrizeType) return true;
            return player.HasUnlockedFurnitureSkins && player.GetItemCount(id) == 0 &&
                FurnitureSkinProgress.TryGetPrize(tables, id, out _, out _);
        }
        var specials = new List<LotteryReward>();
        foreach (CommonRewardItemData reward in featured)
        {
            if (Eligible(reward.itemId)) specials.Add(new LotteryReward(reward.itemId, reward.itemCount, 100));
        }

        var common = ParseRewards(config.Rewards);
        common.RemoveAll(item => !Eligible(item.ItemId) || featured.Exists(p => p.itemId == item.ItemId));
        for (int i = 0; i < count; i++)
        {
            List<LotteryReward> candidates = i < featuredCount ? specials : common;
            if (candidates.Count == 0) return false;
            // 转盘的幸运天赋作用在指针落点；秘匣在生成六件奖品时生效。
            long[] weights = GetWeights(candidates, applyLuck);
            LotteryReward selected = candidates[Pick(weights, $"{key}.Prize.{i}")];
            board.Add(new CommonRewardItemData { itemId = selected.ItemId, itemCount = selected.ItemCount });
            candidates.RemoveAll(c => c.ItemId == selected.ItemId);
        }

        Shuffle(board, key);
        return true;
    }

    internal static void Shuffle(List<CommonRewardItemData> rewards, string key)
    {
        for (int i = rewards.Count - 1; i > 0; i--)
        {
            int swap = TurnRandom.Range($"{key}.Shuffle.{i}", 0, i + 1);
            (rewards[i], rewards[swap]) = (rewards[swap], rewards[i]);
        }
    }

    internal static long[] WheelWeights(List<CommonRewardItemData> wheel,
        List<CommonRewardItemData> gold, int misses)
    {
        bool goldOnly = misses >= Guarantee - 1;
        long[] weights = new long[wheel.Count];
        for (int i = 0; i < wheel.Count; i++)
        {
            CommonRewardItemData reward = wheel[i];
            if (goldOnly && !Matches(gold, reward)) continue;
            weights[i] = Grow2TalentEffectSystem.GetInstance()
                .GetLotteryRewardWeight(reward.itemId, reward.itemCount, 100);
        }

        return weights;
    }

    internal static List<LotteryReward> RemainingStars(cfg.Lottery config, PlayerInfoManager player)
    {
        var claimed = new HashSet<int>();
        for (int i = 0; i < CardCount; i++)
        {
            if (player.TryGetCardLotteryItemAt(i, out int id, out _)) claimed.Add(id);
        }

        var rewards = ParseRewards(config.Rewards);
        rewards.RemoveAll(r => claimed.Contains(r.ItemId) || !HasRewardPresentation(r.ItemId));
        return rewards;
    }

    internal static long[] GetWeights(List<LotteryReward> choices, bool applyLuck)
    {
        long[] result = new long[choices.Count];
        for (int i = 0; i < choices.Count; i++)
        {
            LotteryReward item = choices[i];
            result[i] = applyLuck
                ? Grow2TalentEffectSystem.GetInstance().GetLotteryRewardWeight(
                    item.ItemId, item.ItemCount, item.Weight)
                : item.Weight;
        }
        return result;
    }

    internal static long Total(long[] weights)
    {
        long sum = 0;
        foreach (long weight in weights) sum += weight;
        return sum;
    }

    internal static int Pick(long[] weights, string key)
    {
        long roll = TurnRandom.Range(key, Total(weights));
        for (int i = 0; i < weights.Length; i++)
        {
            roll -= weights[i];
            if (roll < 0) return i;
        }

        throw new InvalidOperationException("奖池权重无效");
    }

    internal readonly struct LotteryReward
    {
        public readonly int ItemId;
        public readonly int ItemCount;
        public readonly int Weight;

        public LotteryReward(int itemId, int itemCount, int weight)
        {
            ItemId = itemId;
            ItemCount = itemCount;
            Weight = weight;
        }
    }

    internal static bool TryParseAdditionRewards(
        string rewardConfig,
        out List<CommonRewardItemData> rewards)
    {
        rewards = new List<CommonRewardItemData>();
        if (string.IsNullOrWhiteSpace(rewardConfig))
        {
            return false;
        }

        string[] entries = rewardConfig.Split(new[] { '&' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < entries.Length; i++)
        {
            string[] values = entries[i].Split(',');
            if (values.Length != 2 ||
                !int.TryParse(values[0], out int itemId) ||
                !int.TryParse(values[1], out int itemCount) ||
                itemId <= 0 || itemCount <= 0)
            {
                return false;
            }

            rewards.Add(new CommonRewardItemData { itemId = itemId, itemCount = itemCount });
        }

        return rewards.Count > 0;
    }

    internal static List<LotteryReward> ParseRewards(string rewardConfig)
    {
        List<LotteryReward> rewards = new List<LotteryReward>();
        if (string.IsNullOrWhiteSpace(rewardConfig)) return rewards;
        string[] rewardEntries = rewardConfig.Split(new[] { '&' }, StringSplitOptions.RemoveEmptyEntries);

        for (int i = 0; i < rewardEntries.Length; i++)
        {
            string[] values = rewardEntries[i].Split(',');

            if (values.Length != 3 ||
                !int.TryParse(values[0], out int itemId) ||
                !int.TryParse(values[1], out int itemCount) ||
                !int.TryParse(values[2], out int weight) ||
                itemId <= 0 || itemCount <= 0 || weight <= 0)
            {
                continue;
            }

            rewards.Add(new LotteryReward(itemId, itemCount, weight));
        }

        return rewards;
    }

    internal static bool HasRewardPresentation(int itemId)
    {
        cfg.Tables tables = DataTableMananger.GetInstance().Tables;
        return tables.BaseTable.GetOrDefault(itemId) != null ||
            tables.ItemTable.GetOrDefault(itemId) != null;
    }
}
