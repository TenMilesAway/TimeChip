using cfg;
using UnityEngine;

/// <summary>只有进入或读取存档时才应用天赋，局外查看天赋不会修改本局数据。</summary>
public sealed class Grow2TalentEffectSystem : Singleton<Grow2TalentEffectSystem>
{
    public const int TimeEchoTalentId = 1001;
    private const int FishRareRarityThreshold = 3;
    private const int LotteryHighTierItemLevelThreshold = 3;

    public bool IsActive { get; private set; }
    public Grow2TalentBonuses Bonuses { get; private set; } = Grow2TalentBonuses.Empty;
    public int ClinicRecovery => Bonuses[Grow2Effect.ClinicRecovery];
    public int WorkExperience => Bonuses[Grow2Effect.WorkExperience];
    public int CommunityExperiencePct => Bonuses[Grow2Effect.CommunityExperiencePct];
    public int MonthlyHealth => Bonuses[Grow2Effect.MonthlyHealth];
    public int FurnitureDiscountPct => Bonuses[Grow2Effect.FurnitureDiscountPct];
    public int MonthlyOfferPct => Bonuses[Grow2Effect.MonthlyOfferPct];
    public int StartingHealth => Bonuses[Grow2Effect.StartingHealth];
    public int AnnualCoins => Bonuses[Grow2Effect.AnnualCoins];
    public int FishSalePct => Bonuses[Grow2Effect.FishSalePct];
    public int OfflineCapHoursBonus => Bonuses[Grow2Effect.OfflineCapHours];

    public void ApplyForCurrentRun()
    {
        Grow2Table table = DataTableMananger.GetInstance().Tables?.Grow2Table;
        if (table == null)
        {
            Clear();
            Debug.LogWarning("[Grow2 天赋] 数据未就绪，跳过本局天赋效果。");
            return;
        }

        Bonuses = Grow2TalentBonuses.Calculate(table, GlobalInfoManager.GetInstance().GetUnlockedGrow2TalentIdSet());
        IsActive = true;
    }

    public void Clear()
    {
        IsActive = false;
        Bonuses = Grow2TalentBonuses.Empty;
    }

    public int ApplyMemoryGainBonus(int baseAmount)
    {
        if (!IsActive || baseAmount <= 0 || Bonuses[Grow2Effect.MemoryGainPct] <= 0)
        {
            return baseAmount;
        }

        int bonus = Mathf.RoundToInt(baseAmount * (Bonuses[Grow2Effect.MemoryGainPct] / 100f));
        return baseAmount + Mathf.Max(1, bonus);
    }

    public int ApplyShopPriceDiscount(int priceAfterBuffs)
    {
        if (!IsActive || priceAfterBuffs <= 0 || Bonuses[Grow2Effect.ShopDiscount] <= 0)
        {
            return priceAfterBuffs;
        }

        return Mathf.Max(0, priceAfterBuffs - Bonuses[Grow2Effect.ShopDiscount]);
    }

    public void ApplyWorkCoinBonus(ref int coinReward)
    {
        if (!IsActive || Bonuses[Grow2Effect.WorkIncome] <= 0)
        {
            return;
        }

        coinReward = Mathf.Max(0, coinReward + Bonuses[Grow2Effect.WorkIncome]);
    }

    public static float GetConfiguredCommunitySpawnProbability(string probabilityId)
    {
        return GetInstance().ApplyCommunitySpawnProbability(GameProbability.Get(probabilityId));
    }

    public int GetHealthCostPreview(int healthCostAfterBuffs)
    {
        if (!IsActive || healthCostAfterBuffs <= 0)
        {
            return healthCostAfterBuffs;
        }

        return Mathf.Max(0, healthCostAfterBuffs - Bonuses[Grow2Effect.Health]);
    }

    public int ResolveHealthCost(int healthCostAfterBuffs, string randomKey)
    {
        int cost = GetHealthCostPreview(healthCostAfterBuffs);
        if (cost <= 0 || Bonuses[Grow2Effect.HealthFree] <= 0 ||
            string.IsNullOrEmpty(randomKey))
        {
            return cost;
        }

        if (TurnRandom.Chance(randomKey, Bonuses[Grow2Effect.HealthFree] / 100f))
        {
            return 0;
        }

        return cost;
    }

    public float ApplyCommunitySpawnProbability(float baseProbability)
    {
        if (!IsActive || Bonuses[Grow2Effect.CommunityRandomPct] <= 0)
        {
            return baseProbability;
        }

        return Mathf.Clamp01(baseProbability + Bonuses[Grow2Effect.CommunityRandomPct] / 100f);
    }

    public int ApplyFishSalePrice(int basePrice)
    {
        return basePrice + Mathf.RoundToInt(basePrice * (FishSalePct / 100f));
    }

    public long GetFishWeight(cfg.Fish fishConfig, long baseWeight)
    {
        if (!IsActive || baseWeight <= 0 || fishConfig == null ||
            Bonuses[Grow2Effect.FishRarePct] <= 0 || fishConfig.Rarity < FishRareRarityThreshold)
        {
            return baseWeight;
        }

        return Mathf.Max(
            1,
            Mathf.RoundToInt(baseWeight * (1f + Bonuses[Grow2Effect.FishRarePct] / 100f)));
    }

    public long GetLotteryRewardWeight(int itemId, int itemCount, long baseWeight)
    {
        if (!IsActive || baseWeight <= 0 || !IsHighTierLotteryReward(itemId))
        {
            return baseWeight;
        }

        // 社区中心和天赋提升同一档奖励的权重，预览与落点统一在此计算一次。
        float factor = BuffSystem.GetInstance().GetEffectMultiplier("RareLotteryRewardWeightMultiplier")
            * (1f + Bonuses[Grow2Effect.LotteryLuck] / 100f);
        return Mathf.Max(1, Mathf.RoundToInt(baseWeight * factor));
    }

    public int GetMissionRewardCount(int itemId, int baseCount)
    {
        if (!IsActive || itemId != BasePropertyId.SimulationCoin || baseCount <= 0 || Bonuses[Grow2Effect.MissionReward] <= 0)
        {
            return baseCount;
        }

        return baseCount + Bonuses[Grow2Effect.MissionReward];
    }

    private bool IsHighTierLotteryReward(int itemId)
    {
        Tables tables = DataTableMananger.GetInstance().Tables;
        if (tables == null)
        {
            return false;
        }

        Item itemConfig = tables.ItemTable.GetOrDefault(itemId);
        return itemConfig != null &&
               itemConfig.Level > LotteryHighTierItemLevelThreshold;
    }
}
