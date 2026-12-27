using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 独立于玩家存档的全局成长数据
/// </summary>
[Serializable]
public sealed class GlobalInfoData
{
    /// <summary>天赋树和时光藏馆共用的时光点数</summary>
    public int memoryPoints;

    /// <summary>已确认结档的正式局数，不包含首次因「生病啦」失败的结档。</summary>
    public int completedRunCount;
    public bool firstIllnessExcluded;

    // 只保留星阵本身。已发放的道具与模拟币仍属于领取时的那局。
    public StarBoardProgress stars = new StarBoardProgress();
    public bool starAchievementGranted;
    public AchievementTotals settledAchievements = new AchievementTotals();
    public List<int> earnedAchievementIds = new List<int>();
    public int lastOpeningStoryId;
    public List<int> storyAchievementIds = new List<int>();

    /// <summary>各成长卡牌的全局状态</summary>
    public List<GrowCardData> growCards = new List<GrowCardData>();

    /// <summary>已解锁的 Grow2 天赋 ID</summary>
    public List<int> unlockedGrow2TalentIds = new List<int>();
    public int grow2Revision;
}

[Serializable]
public sealed class StarBoardProgress
{
    public int version;
    public int coins;
    public bool unlocked;
    public List<PlayerCardLotteryItem> cards = new List<PlayerCardLotteryItem>();
    public List<PlayerCardLotteryAdditionReward> lines = new List<PlayerCardLotteryAdditionReward>();
    public List<int> claimed = new List<int>();

    public StarBoardProgress Copy()
    {
        return new StarBoardProgress
        {
            version = version,
            coins = coins,
            unlocked = unlocked,
            cards = PlayerInfoManager.CreateCardLotteryItemCopy(cards),
            lines = PlayerInfoManager.CreateCardLotteryAdditionRewardCopy(lines),
            claimed = claimed == null ? new List<int>() : new List<int>(claimed)
        };
    }
}

/// <summary>
/// 单张时光藏馆成长卡牌的全局状态
/// </summary>
[Serializable]
public sealed class GrowCardData
{
    /// <summary>对应 Grow 配置表中的唯一 ID</summary>
    public int growId;

    /// <summary>是否已解锁该卡牌</summary>
    public bool isUnlocked;

    /// <summary>当前星级，范围为 0 至 5</summary>
    public int starLevel;
}

/// <summary>
/// 提供回忆点与时光藏馆卡牌状态的统一访问和持久化
/// </summary>
public class GlobalInfoManager : Singleton<GlobalInfoManager>
{
    private const string SaveKey = "TimeChip.GlobalInfo";
    private const string BackupSaveKey = SaveKey + ".Backup";
    private const int MaxGrowCardStarLevel = 5;

    private GlobalInfoData _data;
    private bool _isInitialized;

    /// <summary>全局数据改变时触发</summary>
    public event Action<GlobalInfoManager> GlobalInfoChanged;

    public int CompletedRunCount
    {
        get
        {
            EnsureInitialized();
            return _data.completedRunCount;
        }
    }

    public bool FirstIllnessExcluded
    {
        get
        {
            EnsureInitialized();
            return _data.firstIllnessExcluded;
        }
    }

    internal AchievementTotals SettledAchievements
    {
        get { EnsureInitialized(); return _data.settledAchievements; }
    }

    internal int UnlockedTalentCount
    {
        get { EnsureInitialized(); return _data.unlockedGrow2TalentIds.Count; }
    }

    public bool HasAchievement(int id)
    {
        EnsureInitialized();
        return _data.earnedAchievementIds.Contains(id);
    }

    internal void AwardAchievement(cfg.Achievement entry)
    {
        if (HasAchievement(entry.Id)) return;
        _data.earnedAchievementIds.Add(entry.Id);
        if (entry.TimePoint > 0) AddMemoryPoints(entry.TimePoint);
        if (entry.Condition == "GrowUnlockCount")
            CommonTipView.Show($"达成「{entry.Name}」  时光点数 +{entry.TimePoint}");
        else
            AchievementProgress.Announce(entry);
    }

    internal int LastOpeningStoryId
    {
        get { EnsureInitialized(); return _data.lastOpeningStoryId; }
        set { EnsureInitialized(); _data.lastOpeningStoryId = value; }
    }

    public bool HasStoryAchievement(int id)
    {
        EnsureInitialized();
        return _data.storyAchievementIds.Contains(id);
    }

    // 仅在实际领取终章任务时解锁。任务自身的时光点数仍由结档统一计算。
    internal cfg.Achievement TryUnlockStoryEnding(string completedId)
    {
        EnsureInitialized();
        foreach (cfg.Achievement achievement in DataTableMananger.GetInstance().Tables.AchievementTable.DataList)
        {
            if (achievement.Condition != StoryMissions.AchievementCondition ||
                achievement.Target != completedId || HasStoryAchievement(achievement.Id)) continue;

            _data.storyAchievementIds.Add(achievement.Id);
            if (achievement.TimePoint > 0) AddMemoryPoints(achievement.TimePoint);
            return achievement;
        }
        return null;
    }

    public bool StarAchievementGranted
    {
        get { EnsureInitialized(); return _data.starAchievementGranted; }
    }

    public int StarProgress
    {
        get { EnsureInitialized(); return _data.stars.cards?.Count ?? 0; }
    }

    // 存档管理器传入独立快照。旧存档优先保留已翻开更多格子的一方。
    public void RememberStarBoard(PlayerInfoData player)
    {
        EnsureInitialized();
        if (player == null || !player.hasObtainedCardCoin || (player.cardLotteryItems?.Count ?? 0) < StarProgress)
        {
            return;
        }

        _data.stars = new StarBoardProgress
        {
            version = player.starBoardVersion,
            coins = player.cardCoins,
            unlocked = true,
            cards = player.cardLotteryItems,
            lines = player.cardLotteryAdditionRewards,
            claimed = player.claimedCardLotteryAdditionIndices
        }.Copy();
    }

    public void RestoreStarBoard(PlayerInfoData player)
    {
        EnsureInitialized();
        if (!_data.stars.unlocked || (player.cardLotteryItems?.Count ?? 0) > StarProgress)
        {
            return;
        }

        StarBoardProgress state = _data.stars.Copy();
        player.starBoardVersion = state.version;
        player.hasObtainedCardCoin = true;
        player.cardCoins = state.coins;
        player.cardLotteryItems = state.cards;
        player.cardLotteryAdditionRewards = state.lines;
        player.claimedCardLotteryAdditionIndices = state.claimed;
    }

    public int TryCompleteStarAchievement()
    {
        EnsureInitialized();
        cfg.Achievement achievement = SpecialLottery.FullBoardAchievement;
        if (_data.starAchievementGranted || achievement == null ||
            PlayerInfoManager.GetInstance().OpenedCardCount != SpecialLottery.CardCount)
        {
            return 0;
        }

        _data.starAchievementGranted = true;
        AddMemoryPoints(achievement.TimePoint);
        return achievement.TimePoint;
    }

    /// <summary>当前拥有的时光点数</summary>
    public int MemoryPoints
    {
        get
        {
            EnsureInitialized();
            return _data.memoryPoints;
        }
    }

    /// <summary>
    /// 从专属全局存档加载数据, 重复调用不会重新加载或覆盖内存数据
    /// </summary>
    public void Init()
    {
        if (!_isInitialized)
        {
            _data = LoadData();
            NormalizeData();
            _isInitialized = true;
        }

        // 启动时可能先恢复星阵，等配置加载后再次 Init 才能核算旧天赋。
        if (Grow2TalentGraph.UpgradeLegacyTalents(_data, DataTableMananger.GetInstance().Tables?.Grow2Table))
        {
            Save();
            PlayerPrefs.Save();
        }
    }

    /// <summary>获取全局数据的独立副本</summary>
    public GlobalInfoData GetSnapshot()
    {
        EnsureInitialized();
        return CreateCopy(_data);
    }

    /// <summary>
    /// 将内存中的全局成长数据写入 PlayerPrefs，实际落盘由统一存档流程完成
    /// </summary>
    public void Save()
    {
        EnsureInitialized();

        string existingJson = PlayerPrefs.GetString(SaveKey, string.Empty);
        if (!string.IsNullOrEmpty(existingJson))
        {
            PlayerPrefs.SetString(BackupSaveKey, existingJson);
        }

        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(_data));
    }

    /// <summary>获取指定成长卡牌的独立副本；不存在时返回 null</summary>
    public GrowCardData GetGrowCard(int growId)
    {
        EnsureInitialized();
        GrowCardData card = FindGrowCard(growId);
        return card == null ? null : CreateCopy(card);
    }

    /// <summary>指定成长卡牌是否已解锁</summary>
    public bool IsGrowCardUnlocked(int growId)
    {
        EnsureInitialized();
        GrowCardData card = FindGrowCard(growId);
        return card != null && card.isUnlocked;
    }

    /// <summary>获取全部成长卡牌状态的独立副本</summary>
    public List<GrowCardData> GetGrowCards()
    {
        EnsureInitialized();
        return CreateGrowCardCopies(_data.growCards);
    }

    /// <summary>将回忆点设为指定值（用于 GM / 测试）</summary>
    public void SetMemoryPoints(int memoryPoints)
    {
        EnsureInitialized();
        _data.memoryPoints = Mathf.Max(0, memoryPoints);
        NotifyChanged();
    }

    /// <summary>确认结档才记录局数和收益。即使没有获得点数，也要保存首次因病结档的记录。</summary>
    public void RecordSettlement(MissionSettlementMemory.Result settlement)
    {
        EnsureInitialized();
        _data.memoryPoints = checked(_data.memoryPoints + settlement.Total);
        if (settlement.IsFirstIllness)
        {
            _data.firstIllnessExcluded = true;
        }
        else
        {
            _data.completedRunCount++;
        }

        Save();
        NotifyChanged();
    }

    /// <summary>增加指定数量的时光点数。</summary>
    public void AddMemoryPoints(int amount)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "回忆点增加数量必须大于零");
        }

        EnsureInitialized();
        _data.memoryPoints = checked(_data.memoryPoints + amount);
        NotifyChanged();
    }

    /// <summary>尝试消耗回忆点；余额不足时不会修改数据</summary>
    public bool TrySpendMemoryPoints(int amount)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), "回忆点消耗数量必须大于零");
        }

        EnsureInitialized();
        if (_data.memoryPoints < amount)
        {
            return false;
        }

        _data.memoryPoints -= amount;
        NotifyChanged();
        return true;
    }

    /// <summary>
    /// 根据成长配置补齐卡牌记录, 已有记录会保留其解锁与星级状态
    /// </summary>
    public void EnsureGrowCards(IEnumerable<int> growIds)
    {
        if (growIds == null)
        {
            throw new ArgumentNullException(nameof(growIds));
        }

        EnsureInitialized();
        bool changed = false;
        HashSet<int> ids = new HashSet<int>();
        foreach (int growId in growIds)
        {
            if (growId <= 0 || !ids.Add(growId) || FindGrowCard(growId) != null)
            {
                continue;
            }

            _data.growCards.Add(new GrowCardData { growId = growId });
            changed = true;
        }

        if (changed)
        {
            NotifyChanged();
        }
    }

    /// <summary>解锁指定成长卡牌</summary>
    public void UnlockGrowCard(int growId)
    {
        EnsureInitialized();
        GrowCardData card = GetRequiredGrowCard(growId);
        if (card.isUnlocked)
        {
            return;
        }

        card.isUnlocked = true;
        NotifyChanged();
    }

    /// <summary>设置已解锁成长卡牌的星级</summary>
    public void SetGrowCardStarLevel(int growId, int starLevel)
    {
        if (starLevel < 0 || starLevel > MaxGrowCardStarLevel)
        {
            throw new ArgumentOutOfRangeException(nameof(starLevel));
        }

        EnsureInitialized();
        GrowCardData card = GetRequiredGrowCard(growId);
        if (!card.isUnlocked)
        {
            throw new InvalidOperationException("未解锁的卡牌不能设置星级");
        }

        if (card.starLevel == starLevel)
        {
            return;
        }

        card.starLevel = starLevel;
        NotifyChanged();
    }

    /// <summary>返回全局已点亮的天赋 ID 副本。</summary>
    public HashSet<int> GetUnlockedGrow2TalentIdSet()
    {
        EnsureInitialized();
        NormalizeGrow2Talents();
        return new HashSet<int>(_data.unlockedGrow2TalentIds);
    }

    public bool IsGrow2TalentUnlocked(int grow2Id)
    {
        EnsureInitialized();
        return _data.unlockedGrow2TalentIds != null && _data.unlockedGrow2TalentIds.Contains(grow2Id);
    }

    public bool CanUnlockGrow2Talent(int grow2Id, Grow2TalentGraph graph)
    {
        EnsureInitialized();
        if (graph == null || !graph.TryGetNode(grow2Id, out cfg.Grow2 config))
        {
            return false;
        }

        if (IsGrow2TalentUnlocked(grow2Id))
        {
            return false;
        }

        if (!graph.IsPrerequisiteSatisfied(grow2Id, GetUnlockedGrow2TalentIdSet()))
        {
            return false;
        }

        return _data.memoryPoints >= config.MemoryPointCost;
    }

    public bool TryUnlockGrow2Talent(int grow2Id, Grow2TalentGraph graph)
    {
        EnsureInitialized();
        if (!CanUnlockGrow2Talent(grow2Id, graph))
        {
            return false;
        }

        graph.TryGetNode(grow2Id, out cfg.Grow2 config);
        _data.memoryPoints -= config.MemoryPointCost;
        if (_data.unlockedGrow2TalentIds == null)
        {
            _data.unlockedGrow2TalentIds = new List<int>();
        }

        _data.unlockedGrow2TalentIds.Add(grow2Id);
        AchievementProgress.Check("GrowUnlockCount", _data.unlockedGrow2TalentIds.Count);
        Save();
        PlayerPrefs.Save();
        NotifyChanged();
        return true;
    }

    public bool TryUpgradeGrowCard(int growId, int memoryPointCost)
    {
        if (memoryPointCost <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(memoryPointCost),
                "升星消耗的回忆点必须大于零");
        }

        EnsureInitialized();
        GrowCardData card = GetRequiredGrowCard(growId);
        if (!card.isUnlocked ||
            card.starLevel >= MaxGrowCardStarLevel ||
            _data.memoryPoints < memoryPointCost)
        {
            return false;
        }

        _data.memoryPoints -= memoryPointCost;
        card.starLevel++;
        NotifyChanged();
        return true;
    }

    /// <summary>
    /// 发放新人生的时光藏馆奖励，并从尚未解锁的卡牌中随机解锁指定数量
    /// </summary>
    /// <returns>本次实际解锁的卡牌数量</returns>
    public int GrantNewLifeReward(int memoryPointAmount, int unlockCount)
    {
        if (memoryPointAmount <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(memoryPointAmount),
                "新人生奖励的回忆点必须大于零");
        }

        if (unlockCount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(unlockCount));
        }

        EnsureInitialized();
        _data.memoryPoints = checked(_data.memoryPoints + memoryPointAmount);

        List<GrowCardData> lockedCards = new List<GrowCardData>();
        for (int index = 0; index < _data.growCards.Count; index++)
        {
            GrowCardData card = _data.growCards[index];
            if (!card.isUnlocked)
            {
                lockedCards.Add(card);
            }
        }

        int unlockedCount = Mathf.Min(unlockCount, lockedCards.Count);
        for (int index = 0; index < unlockedCount; index++)
        {
            int randomIndex = TurnRandom.Range(
                $"Grow.UnlockCard.{_data.memoryPoints}.{index}",
                index,
                lockedCards.Count);
            GrowCardData selectedCard = lockedCards[index];
            lockedCards[index] = lockedCards[randomIndex];
            lockedCards[randomIndex] = selectedCard;
            lockedCards[index].isUnlocked = true;
        }

        NotifyChanged();
        return unlockedCount;
    }

    private void EnsureInitialized()
    {
        if (!_isInitialized)
        {
            Init();
        }
    }

    private GlobalInfoData LoadData()
    {
        if (TryLoad(SaveKey, out GlobalInfoData data))
        {
            return data;
        }

        if (TryLoad(BackupSaveKey, out data))
        {
            return data;
        }

        return new GlobalInfoData();
    }

    private static bool TryLoad(string key, out GlobalInfoData data)
    {
        data = null;
        string json = PlayerPrefs.GetString(key, string.Empty);
        if (string.IsNullOrEmpty(json))
        {
            return false;
        }

        try
        {
            data = JsonUtility.FromJson<GlobalInfoData>(json);
            return data != null;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private void NormalizeData()
    {
        _data = _data ?? new GlobalInfoData();
        _data.memoryPoints = Mathf.Max(0, _data.memoryPoints);
        _data.completedRunCount = Mathf.Max(0, _data.completedRunCount);
        _data.stars ??= new StarBoardProgress();
        _data.settledAchievements ??= new AchievementTotals();
        _data.earnedAchievementIds ??= new List<int>();
        _data.storyAchievementIds ??= new List<int>();
        _data.growCards = _data.growCards ?? new List<GrowCardData>();
        NormalizeGrow2Talents();

        HashSet<int> knownIds = new HashSet<int>();
        for (int index = _data.growCards.Count - 1; index >= 0; index--)
        {
            GrowCardData card = _data.growCards[index];
            if (card == null || card.growId <= 0 || !knownIds.Add(card.growId))
            {
                _data.growCards.RemoveAt(index);
                continue;
            }

            card.starLevel = Mathf.Clamp(card.starLevel, 0, MaxGrowCardStarLevel);
        }
    }

    private void NormalizeGrow2Talents()
    {
        _data.unlockedGrow2TalentIds = _data.unlockedGrow2TalentIds ?? new List<int>();
        HashSet<int> knownGrow2Ids = new HashSet<int>();
        for (int index = _data.unlockedGrow2TalentIds.Count - 1; index >= 0; index--)
        {
            int grow2Id = _data.unlockedGrow2TalentIds[index];
            if (grow2Id <= 0 || !knownGrow2Ids.Add(grow2Id))
            {
                _data.unlockedGrow2TalentIds.RemoveAt(index);
            }
        }
    }

    private GrowCardData GetRequiredGrowCard(int growId)
    {
        GrowCardData card = FindGrowCard(growId);
        if (card == null)
        {
            throw new ArgumentException("找不到指定的成长卡牌", nameof(growId));
        }

        return card;
    }

    private GrowCardData FindGrowCard(int growId)
    {
        for (int index = 0; index < _data.growCards.Count; index++)
        {
            GrowCardData card = _data.growCards[index];
            if (card.growId == growId)
            {
                return card;
            }
        }

        return null;
    }

    private void NotifyChanged()
    {
        GlobalInfoChanged?.Invoke(this);
    }

    private static GlobalInfoData CreateCopy(GlobalInfoData source)
    {
        return new GlobalInfoData
        {
            memoryPoints = source.memoryPoints,
            completedRunCount = source.completedRunCount,
            firstIllnessExcluded = source.firstIllnessExcluded,
            stars = source.stars.Copy(),
            starAchievementGranted = source.starAchievementGranted,
            settledAchievements = source.settledAchievements.Copy(),
            earnedAchievementIds = new List<int>(source.earnedAchievementIds),
            lastOpeningStoryId = source.lastOpeningStoryId,
            storyAchievementIds = new List<int>(source.storyAchievementIds),
            growCards = CreateGrowCardCopies(source.growCards),
            grow2Revision = source.grow2Revision,
            unlockedGrow2TalentIds = source.unlockedGrow2TalentIds != null
                ? new List<int>(source.unlockedGrow2TalentIds)
                : new List<int>()
        };
    }

    private static List<GrowCardData> CreateGrowCardCopies(List<GrowCardData> source)
    {
        List<GrowCardData> copies = new List<GrowCardData>(source.Count);
        for (int index = 0; index < source.Count; index++)
        {
            copies.Add(CreateCopy(source[index]));
        }

        return copies;
    }

    private static GrowCardData CreateCopy(GrowCardData source)
    {
        return new GrowCardData
        {
            growId = source.growId,
            isUnlocked = source.isUnlocked,
            starLevel = source.starLevel
        };
    }
}
