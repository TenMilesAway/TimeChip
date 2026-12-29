using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 管理 BUFF 的激活实例、回合结算与数值修正。BUFF 定义由 buffConfig 配置表提供。
/// </summary>
public sealed class BuffSystem : Singleton<BuffSystem>
{
    private const int HomeSatisfactionBuffSourceId = -1;
    private const int LowHealthDebuffId = 1003;
    private const int LowHealthDebuffThreshold = 60;

    private PlayerInfoManager _playerInfoManager;
    private bool _isSynchronizingHomeSatisfactionBuff;
    private int _lastKnownHealth;

    /// <summary>激活 BUFF 列表变化时触发，供表现层刷新图标。</summary>
    public event Action BuffsChanged;

    /// <summary>是否为永久生效的 BUFF 实例（含配置为 Permanent 或 remainingTurns 为 -1）。</summary>
    public static bool IsPermanentActiveBuff(ActiveBuffData activeBuff, cfg.BuffConfig config)
    {
        if (activeBuff == null || config == null)
        {
            return false;
        }

        if (activeBuff.remainingTurns < 0)
        {
            return true;
        }

        return ParseDurationType(config.DurationType) == BuffDurationType.Permanent;
    }

    public void Initialize(PlayerInfoManager playerInfoManager)
    {
        if (playerInfoManager == null)
        {
            throw new ArgumentNullException(nameof(playerInfoManager));
        }

        if (_playerInfoManager != null)
        {
            _playerInfoManager.TurnEnding -= OnTurnEnding;
            _playerInfoManager.TurnAdvanced -= OnTurnAdvanced;
            _playerInfoManager.PlayerInfoChanged -= OnPlayerInfoChanged;
        }

        _playerInfoManager = playerInfoManager;
        _lastKnownHealth = _playerInfoManager.Health;
        _playerInfoManager.TurnEnding += OnTurnEnding;
        _playerInfoManager.TurnAdvanced += OnTurnAdvanced;
        _playerInfoManager.PlayerInfoChanged += OnPlayerInfoChanged;
        RemoveMissingConfigurations();
        SynchronizeHomeSatisfactionBuff(_playerInfoManager);
        ApplyMonthlyWeather(false);
    }

    /// <summary>按配置添加 BUFF。即时 BUFF 会立刻结算而不会写入存档。</summary>
    public bool TryAddBuff(
        int buffId,
        int sourceId = 0,
        ISet<int> buffIdsToReplace = null)
    {
        cfg.BuffConfig config = GetConfig(buffId);
        if (config == null || !MeetsSatisfactionRequirement(config))
        {
            return false;
        }

        if (ParseDurationType(config.DurationType) == BuffDurationType.Instant)
        {
            ApplyTriggeredEffect(config);
            CommonMessageView.Show($"BUFF 激活：{config.Name}");
            return true;
        }

        List<ActiveBuffData> activeBuffs = _playerInfoManager.GetActiveBuffs();
        if (buffIdsToReplace != null)
        {
            activeBuffs.RemoveAll(activeBuff =>
                activeBuff.buffId != buffId &&
                buffIdsToReplace.Contains(activeBuff.buffId));
        }

        ActiveBuffData activeBuff = FindActiveBuff(activeBuffs, buffId);
        if (activeBuff == null)
        {
            activeBuffs.Add(new ActiveBuffData
            {
                buffId = buffId,
                remainingTurns = GetRemainingTurns(config),
                sourceId = sourceId
            });
        }
        else
        {
            UpdateExistingBuff(activeBuff, config, sourceId);
        }

        _playerInfoManager.SetActiveBuffs(activeBuffs);
        BuffsChanged?.Invoke();
        CommonMessageView.Show($"BUFF 激活：{config.Name}");
        return true;
    }

    /// <summary>计算零工结算前应采用的金币与体力数值。</summary>
    public WorkBuffResult CalculateWorkResult(cfg.Work workConfig)
    {
        if (workConfig == null)
        {
            throw new ArgumentNullException(nameof(workConfig));
        }

        int coinReward = workConfig.CoinReward;
        int healthCost = workConfig.HealthCost;
        float coinMultiplier = 1f;
        float healthCostMultiplier = 1f;
        List<ActiveBuffData> activeBuffs = _playerInfoManager.GetActiveBuffs();
        for (int i = 0; i < activeBuffs.Count; i++)
        {
            ActiveBuffData activeBuff = activeBuffs[i];
            cfg.BuffConfig config = GetConfig(activeBuff.buffId);
            if (config == null || !MeetsSatisfactionRequirement(config))
            {
                continue;
            }

            ApplyWorkEffect(
                config.EffectType,
                config.EffectValue,
                ref coinReward,
                ref healthCost,
                ref coinMultiplier,
                ref healthCostMultiplier);
            ApplyWorkEffect(
                config.ExtraEffectType,
                config.ExtraEffectValue,
                ref coinReward,
                ref healthCost,
                ref coinMultiplier,
                ref healthCostMultiplier);
        }

        int finalCoinReward = Mathf.Max(0, Mathf.RoundToInt(coinReward * coinMultiplier));
        int finalHealthCost = Mathf.Max(0, Mathf.RoundToInt(healthCost * healthCostMultiplier));
        Grow2TalentEffectSystem.GetInstance().ApplyWorkCoinBonus(ref finalCoinReward);
        return new WorkBuffResult(finalCoinReward, finalHealthCost);
    }

    /// <summary>计算受当前永久 BUFF 影响后的商店价格。</summary>
    public int CalculateShopPrice(int basePrice)
    {
        int price = Mathf.Max(
            0,
            Mathf.CeilToInt(Mathf.Max(0, basePrice) * GetEffectMultiplier("ShopPriceMultiplier")));
        return Grow2TalentEffectSystem.GetInstance().ApplyShopPriceDiscount(price);
    }

    /// <summary>家具沿用商店优惠，再逐件应用天赋折扣。折扣券由购买界面最后结算。</summary>
    public int CalculateFurniturePrice(int basePrice)
    {
        int price = CalculateShopPrice(basePrice);
        int discount = Mathf.Clamp(Grow2TalentEffectSystem.GetInstance().FurnitureDiscountPct, 0, 100);
        return price - (int)((long)price * discount / 100);
    }

    /// <summary>计算受当前永久 BUFF 和天赋影响后的社区经验。</summary>
    public int CalculateCommunityExperience(int baseExperience)
    {
        return Mathf.Max(
            0,
            Mathf.CeilToInt(
                Mathf.Max(0, baseExperience) *
                GetEffectMultiplier("CommunityExperienceMultiplier") *
                (1f + Grow2TalentEffectSystem.GetInstance().CommunityExperiencePct / 100f)));
    }

    /// <summary>返回指定倍率效果的最终乘数。</summary>
    public float GetEffectMultiplier(string effectType)
    {
        if (_playerInfoManager == null) return 1f;
        float multiplier = 1f;
        List<ActiveBuffData> activeBuffs = _playerInfoManager.GetActiveBuffs();
        for (int i = 0; i < activeBuffs.Count; i++)
        {
            ActiveBuffData activeBuff = activeBuffs[i];
            cfg.BuffConfig config = GetConfig(activeBuff.buffId);
            if (config == null || !MeetsSatisfactionRequirement(config))
            {
                continue;
            }

            multiplier *= GetMultiplierContribution(
                config.EffectType,
                config.EffectValue,
                effectType);
            multiplier *= GetMultiplierContribution(
                config.ExtraEffectType,
                config.ExtraEffectValue,
                effectType);
        }

        return Mathf.Max(0f, multiplier);
    }

    /// <summary>累加指定效果类型的当前数值。</summary>
    public float GetEffectValue(string effectType)
    {
        float value = 0f;
        List<ActiveBuffData> activeBuffs = _playerInfoManager.GetActiveBuffs();
        for (int i = 0; i < activeBuffs.Count; i++)
        {
            ActiveBuffData activeBuff = activeBuffs[i];
            cfg.BuffConfig config = GetConfig(activeBuff.buffId);
            if (config == null || !MeetsSatisfactionRequirement(config))
            {
                continue;
            }

            if (config.EffectType == effectType)
            {
                value += config.EffectValue;
            }

            if (config.ExtraEffectType == effectType)
            {
                value += config.ExtraEffectValue;
            }
        }

        return value;
    }

    /// <summary>判断指定解锁效果是否处于生效状态。</summary>
    public bool HasActiveEffect(string effectType)
    {
        List<ActiveBuffData> activeBuffs = _playerInfoManager.GetActiveBuffs();
        for (int i = 0; i < activeBuffs.Count; i++)
        {
            ActiveBuffData activeBuff = activeBuffs[i];
            cfg.BuffConfig config = GetConfig(activeBuff.buffId);
            if (config == null || !MeetsSatisfactionRequirement(config))
            {
                continue;
            }

            if ((config.EffectType == effectType && config.EffectValue > 0f) ||
                (config.ExtraEffectType == effectType && config.ExtraEffectValue > 0f))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>按当前小屋满意度同步唯一生效的档位 BUFF。</summary>
    public void RefreshHomeSatisfactionBuff()
    {
        if (_playerInfoManager == null)
        {
            Debug.LogError("BUFF 系统尚未初始化，无法同步小屋满意度 BUFF。");
            return;
        }

        SynchronizeHomeSatisfactionBuff(_playerInfoManager);
    }

    private void OnTurnAdvanced()
    {
        ApplyMonthlyWeather(true);
        AddAutomaticBuffs();
        ApplyEffectsForTrigger("TurnStart");
    }

    internal static bool IsWeather(cfg.BuffConfig config)
    {
        return config != null && (config.ActivationType == "Weather" || config.ActivationType == "WeatherDebuff");
    }

    private void ApplyMonthlyWeather(bool announce)
    {
        var buffs = _playerInfoManager.GetActiveBuffs();
        if (buffs.Exists(buff => IsWeather(GetConfig(buff.buffId)))) return;

        // 所有天气共用一次月度抽取。未分配的概率为平常天气，读档时使用同一回合种子。
        int roll = TurnRandom.Range("Buff.MonthlyWeather", 0, 10000);
        foreach (var config in DataTableMananger.GetInstance().Tables.BuffConfigTable.DataList)
        {
            if (!IsWeather(config)) continue;
            roll -= Mathf.RoundToInt(Mathf.Clamp01(config.ActivationChance) * 10000);
            if (roll >= 0) continue;

            buffs.Add(new ActiveBuffData { buffId = config.Id, remainingTurns = 1 });
            _playerInfoManager.SetActiveBuffs(buffs);
            BuffsChanged?.Invoke();
            if (announce) CommonMessageView.Show($"本月天气 · {config.Name}");
            return;
        }
    }

    private void OnPlayerInfoChanged(PlayerInfoManager playerInfoManager)
    {
        int currentHealth = playerInfoManager.Health;
        bool crossedLowHealthThreshold = _lastKnownHealth > LowHealthDebuffThreshold &&
            currentHealth <= LowHealthDebuffThreshold;
        _lastKnownHealth = currentHealth;

        SynchronizeHomeSatisfactionBuff(playerInfoManager);
        if (crossedLowHealthThreshold &&
            FindActiveBuff(playerInfoManager.GetActiveBuffs(), LowHealthDebuffId) == null)
        {
            TryAddBuff(LowHealthDebuffId);
        }
    }

    private void OnTurnEnding()
    {
        ApplyEffectsForTrigger("TurnEnd");

        List<ActiveBuffData> activeBuffs = _playerInfoManager.GetActiveBuffs();
        List<string> expiredBuffMessages = new List<string>();
        for (int i = activeBuffs.Count - 1; i >= 0; i--)
        {
            ActiveBuffData activeBuff = activeBuffs[i];
            if (activeBuff.remainingTurns < 0)
            {
                continue;
            }

            activeBuff.remainingTurns--;
            if (activeBuff.remainingTurns <= 0)
            {
                cfg.BuffConfig config = GetConfig(activeBuff.buffId);
                if (config != null && !IsWeather(config))
                {
                    expiredBuffMessages.Add($"BUFF 已失效：{config.Name}");
                }

                activeBuffs.RemoveAt(i);
            }
        }

        _playerInfoManager.SetActiveBuffs(activeBuffs);
        BuffsChanged?.Invoke();
        if (expiredBuffMessages.Count > 0)
        {
            CommonMessageView.Show(string.Join("\n", expiredBuffMessages));
        }
    }

    private void AddAutomaticBuffs()
    {
        IReadOnlyList<cfg.BuffConfig> configurations = DataTableMananger.GetInstance()
            .Tables.BuffConfigTable.DataList;
        for (int i = 0; i < configurations.Count; i++)
        {
            cfg.BuffConfig config = configurations[i];
            if (config.ActivationType == "RandomOnTurnStart" &&
                TurnRandom.Chance(
                    $"Buff.AutoActivation.{config.Id}",
                    Mathf.Clamp01(config.ActivationChance)))
            {
                TryAddBuff(config.Id);
            }
        }
    }

    private void ApplyEffectsForTrigger(string trigger)
    {
        List<ActiveBuffData> activeBuffs = _playerInfoManager.GetActiveBuffs();
        for (int i = 0; i < activeBuffs.Count; i++)
        {
            ActiveBuffData activeBuff = activeBuffs[i];
            cfg.BuffConfig config = GetConfig(activeBuff.buffId);
            if (config != null &&
                config.Trigger == trigger &&
                MeetsSatisfactionRequirement(config))
            {
                ApplyTriggeredEffect(config);
            }
        }
    }

    private void ApplyTriggeredEffect(cfg.BuffConfig config)
    {
        int amount = Mathf.RoundToInt(config.EffectValue);
        switch (config.EffectType)
        {
            case "HealthChange":
                _playerInfoManager.ChangeHealth(amount);
                break;
            case "SimulationCoinChange":
                _playerInfoManager.AddSimulationCoins(amount);
                break;
        }
    }

    private void UpdateExistingBuff(ActiveBuffData activeBuff, cfg.BuffConfig config, int sourceId)
    {
        activeBuff.remainingTurns = GetRemainingTurns(config);
        activeBuff.sourceId = sourceId;
    }

    private void RemoveMissingConfigurations()
    {
        List<ActiveBuffData> activeBuffs = _playerInfoManager.GetActiveBuffs();
        activeBuffs.RemoveAll(activeBuff => GetConfig(activeBuff.buffId) == null);
        _playerInfoManager.SetActiveBuffs(activeBuffs);
    }

    private void SynchronizeHomeSatisfactionBuff(PlayerInfoManager playerInfoManager)
    {
        if (_isSynchronizingHomeSatisfactionBuff || playerInfoManager == null)
        {
            return;
        }

        cfg.HomeSatisfactionBuff selectedTier = null;
        IReadOnlyList<cfg.HomeSatisfactionBuff> tiers = DataTableMananger.GetInstance()
            .Tables.HomeSatisfactionBuffTable.DataList;
        for (int i = 0; i < tiers.Count; i++)
        {
            cfg.HomeSatisfactionBuff tier = tiers[i];
            if (tier.MinSatisfaction <= playerInfoManager.Satisfaction &&
                (selectedTier == null || tier.MinSatisfaction > selectedTier.MinSatisfaction))
            {
                selectedTier = tier;
            }
        }

        List<ActiveBuffData> activeBuffs = playerInfoManager.GetActiveBuffs();
        ActiveBuffData currentTierBuff = activeBuffs.Find(
            activeBuff => activeBuff.sourceId == HomeSatisfactionBuffSourceId);
        if ((selectedTier == null && currentTierBuff == null) ||
            (selectedTier != null &&
             currentTierBuff != null &&
             currentTierBuff.buffId == selectedTier.BuffId))
        {
            return;
        }

        activeBuffs.RemoveAll(
            activeBuff => activeBuff.sourceId == HomeSatisfactionBuffSourceId);
        if (selectedTier != null)
        {
            if (GetConfig(selectedTier.BuffId) == null)
            {
                Debug.LogError($"小屋满意度 BUFF 配置不存在: [{selectedTier.BuffId}]");
                return;
            }

            activeBuffs.Add(new ActiveBuffData
            {
                buffId = selectedTier.BuffId,
                remainingTurns = -1,
                sourceId = HomeSatisfactionBuffSourceId
            });
        }

        _isSynchronizingHomeSatisfactionBuff = true;
        playerInfoManager.SetActiveBuffs(activeBuffs);
        _isSynchronizingHomeSatisfactionBuff = false;
        BuffsChanged?.Invoke();
    }

    private static void ApplyWorkEffect(
        string effectType,
        float effectValue,
        ref int coinReward,
        ref int healthCost,
        ref float coinMultiplier,
        ref float healthCostMultiplier)
    {
        switch (effectType)
        {
            case "WorkCoinFlat":
                coinReward += Mathf.RoundToInt(effectValue);
                break;
            case "WorkCoinMultiplier":
                coinMultiplier *= 1f + effectValue;
                break;
            case "WorkHealthCostFlat":
                healthCost += Mathf.RoundToInt(effectValue);
                break;
            case "WorkHealthCostMultiplier":
                healthCostMultiplier *= 1f + effectValue;
                break;
        }
    }

    private static float GetMultiplierContribution(
        string configuredEffectType,
        float effectValue,
        string requestedEffectType)
    {
        return configuredEffectType == requestedEffectType
            ? 1f + effectValue
            : 1f;
    }

    private static ActiveBuffData FindActiveBuff(List<ActiveBuffData> activeBuffs, int buffId)
    {
        for (int i = 0; i < activeBuffs.Count; i++)
        {
            if (activeBuffs[i].buffId == buffId)
            {
                return activeBuffs[i];
            }
        }

        return null;
    }

    private static BuffDurationType ParseDurationType(string durationType)
    {
        return Enum.TryParse(durationType, out BuffDurationType result)
            ? result
            : BuffDurationType.Instant;
    }

    private static int GetRemainingTurns(cfg.BuffConfig config)
    {
        return ParseDurationType(config.DurationType) == BuffDurationType.Permanent
            ? -1
            : Mathf.Max(1, config.DurationTurns);
    }

    private bool MeetsSatisfactionRequirement(cfg.BuffConfig config)
    {
        return _playerInfoManager.Satisfaction >= config.MinSatisfaction;
    }

    private static cfg.BuffConfig GetConfig(int buffId)
    {
        return DataTableMananger.GetInstance().Tables.BuffConfigTable.GetOrDefault(buffId);
    }

    private static readonly int[] UiTestPermanentBuffIds = { 2001, 2002, 2004, 2005 };
    private static readonly int[] UiTestTimedBuffIds = { 1001, 1002, 1003 };

    /// <summary>UI 测试：4 条永久 BUFF + 3 条期限 BUFF（覆盖当前激活列表，不含弹窗）。</summary>
    public void ApplyUiTestSeed()
    {
        List<ActiveBuffData> buffs = new List<ActiveBuffData>();
        for (int i = 0; i < UiTestPermanentBuffIds.Length; i++)
        {
            int buffId = UiTestPermanentBuffIds[i];
            cfg.BuffConfig config = GetConfig(buffId);
            if (config == null)
            {
                Debug.LogError($"BUFF UI 测试数据配置不存在: [{buffId}]");
                continue;
            }

            buffs.Add(new ActiveBuffData
            {
                buffId = buffId,
                remainingTurns = GetRemainingTurns(config),
                sourceId = 0
            });
        }

        for (int i = 0; i < UiTestTimedBuffIds.Length; i++)
        {
            int buffId = UiTestTimedBuffIds[i];
            cfg.BuffConfig config = GetConfig(buffId);
            if (config == null)
            {
                Debug.LogError($"BUFF UI 测试数据配置不存在: [{buffId}]");
                continue;
            }

            buffs.Add(new ActiveBuffData
            {
                buffId = buffId,
                remainingTurns = GetRemainingTurns(config),
                sourceId = 0
            });
        }

        _playerInfoManager.SetActiveBuffs(buffs);
        RefreshHomeSatisfactionBuff();
        BuffsChanged?.Invoke();
    }
}
