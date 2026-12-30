using RedSaw.MissionSystem;
using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 玩家当前状态的数据模型，用于初始化、存档和生成只读快照
/// </summary>
[Serializable]
public sealed class PlayerInfoData
{
    /// <summary>玩家的当前年龄</summary>
    public int currentAge = 18;

    /// <summary>当前年份中的月份, 取值范围为 1 至 12</summary>
    public int currentMonth = 1;

    /// <summary>当前回合的随机种子</summary>
    public int turnRandomSeed;

    /// <summary>玩家的当前健康值</summary>
    public int health = 100;

    /// <summary>玩家的最大健康值</summary>
    public int maxHealth = 100;

    /// <summary>玩家持有的模拟币数量</summary>
    public int simulationCoins;

    /// <summary>玩家持有的时间币数量</summary>
    public int timeCoins;

    /// <summary>普通抽奖已提交的抽奖序号，只增不减，避免结果只由货币余额决定</summary>
    public int normalLotteryDrawSerial;

    /// <summary>各奖池大奖保底进度，自上次获得大奖以来的抽奖次数</summary>
    public List<PlayerLotteryGrandPrizeProgress> lotteryGrandPrizeProgressList =
        new List<PlayerLotteryGrandPrizeProgress>();

    /// <summary>神秘转盘已提交的抽奖序号，只增不减，避免结果只由转盘币余额决定</summary>
    public int mysteryWheelDrawSerial;

    /// <summary>社区中心初级礼盒概率判定序号，每次提交物资独立掷骰</summary>
    public int communityCentrePrimaryGiftBoxRollSerial;

    /// <summary>背包道具使用效果随机序号，每掷骰一次递增，避免同回合重复开箱得到相同结果</summary>
    public int inventoryUseEffectSerial;

    /// <summary>玩家持有的转盘币数量</summary>
    public int wheelCoins;

    /// <summary>玩家持有的秘匣币数量</summary>
    public int boxCoins;

    /// <summary>是否已经获得过刮刮卡。获得后街区入口保持显示。</summary>
    public bool hasObtainedScratchTicket;

    /// <summary>玩家持有的星阵币数量</summary>
    public int cardCoins;

    /// <summary>玩家是否曾获得过转盘币</summary>
    public bool hasObtainedWheelCoin;

    /// <summary>玩家是否曾获得过秘匣币</summary>
    public bool hasObtainedBoxCoin;

    /// <summary>玩家是否曾获得过星阵币</summary>
    public bool hasObtainedCardCoin;

    /// <summary>社区中心等级，范围为 1 至 6</summary>
    public int communityCentreLevel = 1;

    /// <summary>当前社区等级内积累的经验</summary>
    public int communityCentreExperience;

    /// <summary>社区升级后尚未使用的提案选择次数</summary>
    public int communityCentreProposalChoiceCount;

    /// <summary>当前待选择的社区提案配置 ID</summary>
    public List<int> communityCentreProposalOfferIds = new List<int>();

    /// <summary>社区需求上次刷新的年龄</summary>
    public int communityCentreNeedAge = -1;

    /// <summary>社区需求上次刷新的月份</summary>
    public int communityCentreNeedMonth = -1;

    /// <summary>当月社区需求及其提交状态</summary>
    public List<PlayerCommunityCentreNeed> communityCentreNeeds =
        new List<PlayerCommunityCentreNeed>();

    /// <summary>当月全部社区需求的额外经验是否已领取</summary>
    public bool communityCentreAllNeedsBonusGranted;

    /// <summary>垃圾桶上次刷新的年龄</summary>
    public int trashCanRefreshAge = -1;

    /// <summary>垃圾桶上次刷新的月份</summary>
    public int trashCanRefreshMonth = -1;

    /// <summary>每个垃圾桶点位当前显示的子物体索引，-1 表示未显示或已翻取</summary>
    public List<int> trashCanChildIndices = new List<int>();

    /// <summary>自动售货机上次补货的年龄</summary>
    public int vendingMachineRefreshAge = -1;

    /// <summary>自动售货机上次补货的月份</summary>
    public int vendingMachineRefreshMonth = -1;

    /// <summary>自动售货机在当前回合是否有货</summary>
    public bool vendingMachineHasStock;

    /// <summary>遗失钱包上次刷新的年龄</summary>
    public int lostWalletRefreshAge = -1;

    /// <summary>遗失钱包上次刷新的月份</summary>
    public int lostWalletRefreshMonth = -1;

    /// <summary>当前回合遗失钱包出现的点位索引，-1 表示未出现或已处理</summary>
    public int lostWalletPointIndex = -1;

    /// <summary>流浪猫食物盆上次刷新的年龄</summary>
    public int strayCatFoodBowlRefreshAge = -1;

    /// <summary>流浪猫食物盆上次刷新的月份</summary>
    public int strayCatFoodBowlRefreshMonth = -1;

    /// <summary>当前回合流浪猫食物盆出现的点位索引，-1 表示未出现或已喂养</summary>
    public int strayCatFoodBowlPointIndex = -1;

    /// <summary>社区募捐箱上次刷新的年龄</summary>
    public int donationRefreshAge = -1;

    /// <summary>社区募捐箱上次刷新的月份</summary>
    public int donationRefreshMonth = -1;

    /// <summary>当前回合社区募捐箱是否可捐赠</summary>
    public bool donationAvailable;

    /// <summary>港口集装箱上次刷新的年龄</summary>
    public int portContainerRefreshAge = -1;

    /// <summary>港口集装箱上次刷新的月份</summary>
    public int portContainerRefreshMonth = -1;

    /// <summary>当前回合港口集装箱列表</summary>
    public List<PlayerPortContainerOffer> portContainerOffers =
        new List<PlayerPortContainerOffer>();

    /// <summary>厨房订单上次刷新的年龄</summary>
    public int kitchenOrderRefreshAge = -1;

    /// <summary>厨房订单上次刷新的月份</summary>
    public int kitchenOrderRefreshMonth = -1;

    /// <summary>当前回合厨房订单（固定 4 条）</summary>
    public List<PlayerKitchenOrder> kitchenOrders = new List<PlayerKitchenOrder>();

    /// <summary>标识玩家在当前回合是否已经打工</summary>
    public bool workedThisTurn;

    /// <summary>标识玩家本回合是否已完成体检</summary>
    public bool examinedThisTurn;

    /// <summary>标识玩家本回合是否已使用治疗服务</summary>
    public bool treatedThisTurn;

    /// <summary>标识玩家本回合是否已在药房购买治疗物品</summary>
    public bool purchasedClinicItemThisTurn;

    /// <summary>治疗服务一的当前价格</summary>
    public int cureService1Price = 100;

    /// <summary>治疗服务二的当前价格</summary>
    public int cureService2Price = 300;

    /// <summary>玩家拥有的可叠加道具列表</summary>
    public List<PlayerInventoryItem> inventory = new List<PlayerInventoryItem>();

    /// <summary>鱼钩道具 ID 迁移版本</summary>
    public int fishHookItemIdVersion;

    /// <summary>当前装备的鱼钩道具 ID</summary>
    public int equippedFishHookItemId;

    /// <summary>当前装备的鱼饵道具 ID，零表示未装备</summary>
    public int equippedFishBaitItemId;

    /// <summary>已钓到鱼种的最大尺寸</summary>
    public List<PlayerFishRecord> fishRecords = new List<PlayerFishRecord>();

    /// <summary>玩家已解锁的家具配置 ID 列表</summary>
    public List<int> unlockedHomeIds = new List<int>();

    /// <summary>本局已换肤的家具，未记录的使用原款</summary>
    public List<FurnitureSkin> furnitureSkins = new List<FurnitureSkin>();

    /// <summary>当前生效的 BUFF 实例</summary>
    public List<ActiveBuffData> activeBuffs = new List<ActiveBuffData>();

    /// <summary>玩家当前进行中的任务及其条件进度</summary>
    public List<PlayerMissionData> activeMissions = new List<PlayerMissionData>();

    /// <summary>玩家已经完成的任务 ID</summary>
    public List<string> completedMissionIds = new List<string>();
    public AchievementTotals achievementTotals = new AchievementTotals();
    public List<int> fishSpeciesThisMonth = new List<int>();
    public KitchenProgress kitchen = new KitchenProgress();
    public int nextStoryMonth; // 从开局一月算起。0 表示本局尚未抽过故事。

    /// <summary>已完成 select 任务的选项索引（用于 missionSelect: 条件）</summary>
    public List<PlayerMissionSelectOutcome> completedMissionSelectOutcomes =
        new List<PlayerMissionSelectOutcome>();

    /// <summary>熊大山便利店对话是否已播放</summary>
    public bool bearConvenienceDialoguePlayed;

    /// <summary>本月随机委托是否已完成生成判定</summary>
    public bool randomMissionOfferGenerated;

    /// <summary>本月是否有尚未领取的随机委托</summary>
    public bool hasRandomMissionOffer;

    /// <summary>本月随机委托的任务 ID</summary>
    public int randomMissionOfferId;

    /// <summary>随机委托生成时的年龄</summary>
    public int randomMissionOfferAge = -1;

    /// <summary>随机委托生成时的月份</summary>
    public int randomMissionOfferMonth = -1;

    /// <summary>随机委托要求收集的道具 ID</summary>
    public int randomMissionTargetItemId;

    /// <summary>随机委托要求收集的道具数量</summary>
    public int randomMissionTargetCount;

    /// <summary>各零工类型的等级与经验</summary>
    public List<PlayerWorkProgress> workProgresses = new List<PlayerWorkProgress>();

    /// <summary>便利店商品上次刷新的年龄</summary>
    public int convenienceOfferAge = -1;

    /// <summary>便利店商品上次刷新的月份</summary>
    public int convenienceOfferMonth = -1;

    /// <summary>当月便利店商品及其剩余购买次数</summary>
    public List<PlayerConvenienceOffer> convenienceOffers = new List<PlayerConvenienceOffer>();

    /// <summary>便利店超市小游戏上次判定的年龄</summary>
    public int convenienceSuperMarketRefreshAge = -1;

    /// <summary>便利店超市小游戏上次判定的月份</summary>
    public int convenienceSuperMarketRefreshMonth = -1;

    /// <summary>当前回合进入便利店是否命中超市小游戏</summary>
    public bool convenienceSuperMarketTriggered;

    /// <summary>当前回合超市小游戏是否已触发并播放</summary>
    public bool convenienceSuperMarketConsumed;

    /// <summary>超市小游戏胜利折扣生效的年龄</summary>
    public int convenienceSuperMarketDiscountAge = -1;

    /// <summary>超市小游戏胜利折扣生效的月份</summary>
    public int convenienceSuperMarketDiscountMonth = -1;

    /// <summary>河边商店商品及其剩余购买次数</summary>
    public List<PlayerFishStoreOffer> fishStoreOffers = new List<PlayerFishStoreOffer>();

    /// <summary>鱼饵购买次数上次刷新的年龄</summary>
    public int fishStoreBaitRefreshAge = -1;

    /// <summary>鱼饵购买次数上次刷新的月份</summary>
    public int fishStoreBaitRefreshMonth = -1;

    /// <summary>神秘转盘上次刷新的年龄</summary>
    public int mysteryWheelAge = -1;

    /// <summary>神秘转盘上次刷新的月份</summary>
    public int mysteryWheelMonth = -1;

    /// <summary>当月神秘转盘奖励</summary>
    public List<PlayerMysteryWheelReward> mysteryWheelRewards = new List<PlayerMysteryWheelReward>();

    // 同一轮的六个位置跨月固定，只有抽中珍藏才进入下一轮。
    public int boxLotteryRound;
    public int openedBoxMask;
    public List<CommonRewardItemData> boxLotteryRewards = new List<CommonRewardItemData>();

    public int fishCatchCount;
    public int starBoardVersion;

    /// <summary>时光星阵已翻开的卡牌奖励</summary>
    public List<PlayerCardLotteryItem> cardLotteryItems = new List<PlayerCardLotteryItem>();

    /// <summary>时光星阵初始化后固定的附加奖励</summary>
    public List<PlayerCardLotteryAdditionReward> cardLotteryAdditionRewards =
        new List<PlayerCardLotteryAdditionReward>();

    /// <summary>已领取的时光星阵附加奖励索引</summary>
    public List<int> claimedCardLotteryAdditionIndices = new List<int>();

    /// <summary>上次完成新春接福时的年龄，两个社区点位共用一次机会。</summary>
    public int springFestivalCompletedAge = -1;

    /// <summary>八月灯谜上次刷新的年龄</summary>
    public int augustLanternRiddleAge = -1;

    /// <summary>八月灯谜上次刷新的月份</summary>
    public int augustLanternRiddleMonth = -1;

    /// <summary>当月随机抽中的四条灯谜配置 id，顺序对应四个花灯</summary>
    public List<int> augustLanternRiddleIds = new List<int>();

    /// <summary>四个花灯槽位的作答结果，取值见 <see cref="AugustLanternRiddleAnswerState"/></summary>
    public List<int> augustLanternRiddleAnswerStates = new List<int>();

    /// <summary>八月灯谜本回合结算奖池是否已发放</summary>
    public bool augustLanternCompletionRewardGranted;
}

public enum FishStorePurchaseResult
{
    Success,
    SoldOut,
    InsufficientCoins,
    InvalidOffer
}

/// <summary>
/// 玩家单个零工类型的等级与经验存档数据
/// </summary>
[Serializable]
public sealed class PlayerWorkProgress
{
    public string workType;
    public int level = 1;
    public int experience;
}

/// <summary>
/// 玩家当月单个便利店商品的购买状态
/// </summary>
[Serializable]
public sealed class PlayerConvenienceOffer
{
    public int convenienceId;
    public int remainingCount;
}

/// <summary>河边商店单个商品的购买状态</summary>
[Serializable]
public sealed class PlayerFishStoreOffer
{
    public int fishStoreId;
    public int remainingCount;
}

/// <summary>港口集装箱的当前回合购买状态</summary>
[Serializable]
public sealed class PlayerPortContainerOffer
{
    public int lotteryPoolId;
    public int price;
    public int rewardCount;
    public bool purchased;
}

/// <summary>神秘转盘中的单个奖励存档数据</summary>
[Serializable]
public sealed class PlayerMysteryWheelReward
{
    public int itemId;
    public int amount;
}

/// <summary>奖池大奖保底进度</summary>
[Serializable]
public sealed class PlayerLotteryGrandPrizeProgress
{
    public int lotteryPoolId;
    public int progress;
}

/// <summary>时光星阵单张已翻开卡牌的奖励</summary>
[Serializable]
public sealed class PlayerCardLotteryItem
{
    public int index;
    public int itemId;
    public int amount;
}

/// <summary>时光星阵附加奖励</summary>
[Serializable]
public sealed class PlayerCardLotteryAdditionReward
{
    public int itemId;
    public int amount;
}

/// <summary>当月单个社区需求的存档数据</summary>
[Serializable]
public sealed class PlayerCommunityCentreNeed
{
    public int itemId;
    public bool submitted;
}

public enum ConveniencePurchaseResult
{
    Success,
    SoldOut,
    InsufficientCoins,
    InvalidOffer
}

public enum CommunityCentreNeedSubmitResult
{
    Success,
    AlreadySubmitted,
    InsufficientItem,
    InvalidNeed
}

public enum CommunityCentreRedundancySubmitResult
{
    Success,
    InsufficientRedundancy,
    InvalidItem
}

public enum ClinicExaminationResult
{
    Success,
    AlreadyExamined,
    InsufficientCoins,
    InvalidCost
}

public enum ClinicTreatmentResult
{
    Success,
    AlreadyTreated,
    InsufficientCoins,
    HealthFull,
    InvalidService
}

public enum ClinicItemPurchaseResult
{
    Success,
    AlreadyPurchased,
    InsufficientCoins,
    InvalidItem
}

/// <summary>
/// 玩家当前进行中的单个任务存档数据
/// </summary>
[Serializable]
public sealed class PlayerMissionData
{
    /// <summary>任务原型的唯一标识</summary>
    public string missionId;

    /// <summary>按任务条件定义顺序保存的完成进度</summary>
    public List<int> requirementProgress = new List<int>();

    /// <summary>任务开始时的年龄</summary>
    public int startedAge;

    /// <summary>任务开始时的月份</summary>
    public int startedMonth;

    /// <summary>任务截止时的年龄，零表示没有截止日期</summary>
    public int deadlineAge;

    /// <summary>任务截止时的月份，零表示没有截止日期</summary>
    public int deadlineMonth;

    /// <summary>随机道具收集任务固定后的目标道具 ID</summary>
    public int targetItemId;

    /// <summary>随机道具收集任务固定后的目标数量</summary>
    public int targetItemCount;

    /// <summary>select 任务是否在等待对话选项确定目标</summary>
    public bool awaitingSelectTarget;

    /// <summary>select 任务玩家选中的 selectTarget 分段索引</summary>
    public int selectTargetIndex = -1;

    /// <summary>select 任务确定后的目标文本（段内 ; 分隔）</summary>
    public string resolvedSelectTarget = string.Empty;
}

/// <summary>已钓到的一种鱼及其最大尺寸</summary>
[Serializable]
public sealed class PlayerFishRecord
{
    public int fishId;
    public int maxLengthCm;

    /// <summary>已领取的图鉴宝箱位掩码，第 0 至 3 位对应铜、银、金、紫金</summary>
    public int claimedChestMask;
}

/// <summary>已完成任务所记录的 select 分支索引</summary>
[Serializable]
public sealed class PlayerMissionSelectOutcome
{
    public string missionId = string.Empty;
    public int selectTargetIndex = -1;
}

/// <summary>
/// 玩家背包中的单种道具及其数量
/// </summary>
[Serializable]
public sealed class PlayerInventoryItem
{
    /// <summary>道具的配置 ID</summary>
    public int itemId;

    /// <summary>玩家持有该道具的数量</summary>
    public int amount;
}

/// <summary>
/// 玩家数据的单例管理器，是游戏逻辑与 UI 获取玩家状态的统一入口
/// </summary>
public class PlayerInfoManager : Singleton<PlayerInfoManager>
{
    private const int FishHookItemIdVersion = 1;
    /// <summary>每年的月份数量</summary>
    private const int MonthsPerYear = 12;
    private const int MonthlyTimeCoinReward = 1;
    private const int MinCommunityCentreLevel = 1;
    private const int MaxCommunityCentreLevel = 6;
    private const int CommunitySupplyGiftBoxItemId = 3010;
    private const string CommunityCentreSubmitPrimaryGiftBoxProbabilityId =
        "Community.Centre.Submit.PrimaryGiftBox";
    private const int CureService1PriceIncrease = 10;
    private const int CureService2PriceIncrease = 30;
    public const int MaxWorkLevel = 5;
    public const int NewGameStartingAge = 22;
    public bool IsFirstTurn =>
        _data.currentAge == NewGameStartingAge && _data.currentMonth == 1;
    public bool IsSpringFestivalMonth => _data.currentAge > NewGameStartingAge && _data.currentMonth == 1;
    public const int AugustFestivalMonth = 8;
    public const int AugustLanternRiddleSlotCount = 4;
    private static readonly int[] WorkLevelExperienceRequirements = { 100, 240, 540, 1100 };
    private static readonly int[] CommunityCentreExperienceRequirements =
        { 300, 500, 1000, 1500, 3000 };

    /// <summary>当前由管理器维护的玩家数据</summary>
    private PlayerInfoData _data = new PlayerInfoData();

    /// <summary>获取玩家当前年龄</summary>
    public int CurrentAge { get { return _data.currentAge; } }

    /// <summary>获取当前月份, 范围为 1 至 12</summary>
    public int CurrentMonth { get { return _data.currentMonth; } }

    /// <summary>获取当前回合随机种子。</summary>
    public int TurnRandomSeed { get { return _data.turnRandomSeed; } }

    /// <summary>获取玩家当前健康值</summary>
    public int Health { get { return _data.health; } }

    /// <summary>获取玩家最大健康值</summary>
    public int MaxHealth { get { return _data.maxHealth; } }

    /// <summary>获取玩家当前持有的模拟币数量</summary>
    public int SimulationCoins { get { return _data.simulationCoins; } }

    /// <summary>获取玩家当前持有的时间币数量</summary>
    public int TimeCoins { get { return _data.timeCoins; } }

    /// <summary>获取下一次普通抽奖使用的序号</summary>
    public int NormalLotteryDrawSerial { get { return _data.normalLotteryDrawSerial; } }

    /// <summary>获取下一次神秘转盘抽奖使用的序号</summary>
    public int MysteryWheelDrawSerial { get { return _data.mysteryWheelDrawSerial; } }

    /// <summary>获取玩家当前持有的转盘币数量</summary>
    public int WheelCoins { get { return _data.wheelCoins; } }

    /// <summary>获取玩家当前持有的秘匣币数量</summary>
    public int BoxCoins { get { return _data.boxCoins; } }

    /// <summary>获取玩家当前持有的星阵币数量</summary>
    public int CardCoins { get { return _data.cardCoins; } }
    internal KitchenProgress Kitchen => _data.kitchen;

    internal void CheckAchievements()
    {
        AchievementProgress.CheckLoaded(_data, Satisfaction);
    }

    private static AchievementTotals Career => GlobalInfoManager.GetInstance().SettledAchievements;
    public int FishCatchCount => _data.fishCatchCount;
    public bool HasCaughtFish => _data.fishCatchCount > 0 || _data.fishRecords?.Count > 0;
    public int OpenedCardCount => _data.cardLotteryItems.Count;
    public int BoxLotteryRound => _data.boxLotteryRound;
    public bool IsBoxOpen(int index) => index >= 0 && index < SpecialLottery.BoxCount &&
        (_data.openedBoxMask & (1 << index)) != 0;

    /// <summary>玩家是否已解锁神秘转盘</summary>
    public bool HasUnlockedMysteryWheelLottery { get { return _data.hasObtainedWheelCoin; } }

    /// <summary>玩家是否已解锁时光秘匣</summary>
    public bool HasUnlockedBoxLottery { get { return _data.hasObtainedBoxCoin; } }

    /// <summary>玩家是否已解锁时光星阵</summary>
    public bool HasUnlockedCardLottery { get { return _data.hasObtainedCardCoin; } }

    /// <summary>是否已经获得过刮刮卡，用于保持街区入口显示。</summary>
    public bool HasUnlockedBlock { get { return _data.hasObtainedScratchTicket; } }

    private const int FirstScratchTicketItemId = 8001;
    private const int LastScratchTicketItemId = 8005;

    private static bool IsScratchTicket(int itemId)
    {
        return itemId >= FirstScratchTicketItemId && itemId <= LastScratchTicketItemId;
    }

    private static bool HasStoredScratchTicket(PlayerInfoData data)
    {
        if (data?.inventory == null)
        {
            return false;
        }

        for (int i = 0; i < data.inventory.Count; i++)
        {
            PlayerInventoryItem item = data.inventory[i];
            if (item != null && item.amount > 0 && IsScratchTicket(item.itemId))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>当前装备的鱼钩道具 ID</summary>
    public int EquippedFishHookItemId { get { return _data.equippedFishHookItemId; } }

    /// <summary>当前装备的鱼饵道具 ID，零表示未装备</summary>
    public int EquippedFishBaitItemId { get { return _data.equippedFishBaitItemId; } }

    /// <summary>当前社区中心等级</summary>
    public int CommunityCentreLevel { get { return _data.communityCentreLevel; } }

    /// <summary>当前社区等级内积累的经验</summary>
    public int CommunityCentreExperience { get { return _data.communityCentreExperience; } }

    /// <summary>尚未使用的社区提案选择次数</summary>
    public int CommunityCentreProposalChoiceCount
    {
        get { return _data.communityCentreProposalChoiceCount; }
    }

    /// <summary>获取当前待选择的社区提案配置 ID。</summary>
    public List<int> GetCommunityCentreProposalOfferIds()
    {
        return new List<int>(_data.communityCentreProposalOfferIds);
    }

    /// <summary>保存当前待选择的社区提案配置 ID。</summary>
    public void SetCommunityCentreProposalOfferIds(IReadOnlyList<int> offerIds)
    {
        if (offerIds == null || offerIds.Count == 0)
        {
            throw new ArgumentException("社区提案候选不能为空", nameof(offerIds));
        }

        HashSet<int> uniqueOfferIds = new HashSet<int>();
        for (int i = 0; i < offerIds.Count; i++)
        {
            if (offerIds[i] <= 0 || !uniqueOfferIds.Add(offerIds[i]))
            {
                throw new ArgumentException("社区提案候选必须为不重复的有效配置", nameof(offerIds));
            }
        }

        if (_data.portContainerOffers == null)
        {
            _data.portContainerOffers = new List<PlayerPortContainerOffer>();
        }

        _data.portContainerOffers.RemoveAll(offer => offer == null ||
            offer.lotteryPoolId < 12 ||
            offer.lotteryPoolId > 16 ||
            offer.price < 0 ||
            offer.rewardCount <= 0);

        _data.communityCentreProposalOfferIds = new List<int>(offerIds);
        NotifyPlayerInfoChanged();
    }

    /// <summary>消耗一次社区提案选择次数，并清除当前候选。</summary>
    public bool TryConsumeCommunityCentreProposalChoice()
    {
        if (_data.communityCentreProposalChoiceCount <= 0)
        {
            return false;
        }

        _data.communityCentreProposalChoiceCount--;
        _data.communityCentreProposalOfferIds.Clear();
        NotifyPlayerInfoChanged();
        return true;
    }

    public bool TryGetCurrentTurnPortContainerOffers(
        out List<PlayerPortContainerOffer> offers)
    {
        offers = null;
        if (_data.portContainerRefreshAge != _data.currentAge ||
            _data.portContainerRefreshMonth != _data.currentMonth ||
            _data.portContainerOffers == null ||
            _data.portContainerOffers.Count < 2 ||
            _data.portContainerOffers.Count > 4)
        {
            return false;
        }

        offers = CreatePortContainerOfferCopies(_data.portContainerOffers);
        return true;
    }

    public void SetCurrentTurnPortContainerOffers(
        IReadOnlyList<PlayerPortContainerOffer> offers)
    {
        if (offers == null || offers.Count < 2 || offers.Count > 4)
        {
            Debug.LogError("港口集装箱数量必须介于 2 至 4 个。");
            return;
        }

        List<PlayerPortContainerOffer> copies = new List<PlayerPortContainerOffer>(
            offers.Count);
        for (int i = 0; i < offers.Count; i++)
        {
            PlayerPortContainerOffer offer = offers[i];
            if (offer == null ||
                offer.lotteryPoolId < 12 ||
                offer.lotteryPoolId > 16 ||
                offer.price < 0 ||
                offer.rewardCount <= 0)
            {
                Debug.LogError("港口集装箱配置无效。");
                return;
            }

            copies.Add(new PlayerPortContainerOffer
            {
                lotteryPoolId = offer.lotteryPoolId,
                price = offer.price,
                rewardCount = offer.rewardCount,
                purchased = offer.purchased
            });
        }

        _data.portContainerRefreshAge = _data.currentAge;
        _data.portContainerRefreshMonth = _data.currentMonth;
        _data.portContainerOffers = copies;
        NotifyPlayerInfoChanged();
    }

    public bool TryPurchaseCurrentTurnPortContainer(int index, int expectedPrice)
    {
        if (!TryGetCurrentTurnPortContainerOffers(
                out List<PlayerPortContainerOffer> offers) ||
            index < 0 ||
            index >= offers.Count ||
            expectedPrice < 0)
        {
            return false;
        }

        PlayerPortContainerOffer offer = _data.portContainerOffers[index];
        if (offer.purchased ||
            offer.price != expectedPrice ||
            _data.simulationCoins < offer.price)
        {
            return false;
        }

        _data.simulationCoins -= offer.price;
        offer.purchased = true;
        NotifyPlayerInfoChanged();
        return true;
    }

    internal void OpenCanteen()
    {
        KitchenOrderTurnService.EnsureCurrentTurnOrders(this);
        if (_data.kitchen.opened) return;
        // 兼容等级制之前的当月订单，仅替换还未交付且尚未解锁的菜，保留已上菜数和报酬。
        foreach (PlayerKitchenOrder order in _data.kitchenOrders)
        {
            if (order == null || order.isCompleted) continue;
            for (int i = order.deliveredDishCount; i < order.RequiredDishCount; i++)
                if (!_data.kitchen.CanMake(order.requiredDishItemIds[i]))
                    order.requiredDishItemIds[i] = KitchenProgress.Menu[i % 2];
        }

        _data.kitchen.opened = true;
        foreach (int item in new[] { 7104, 7124, 7108, 7122 }) AddItem(item, 2);
        CommonTipView.Show("开张啦！冰箱里备好了四份家常菜的食材");
    }

    public bool HasCurrentTurnKitchenOrders()
    {
        return _data.kitchenOrderRefreshAge == _data.currentAge &&
            _data.kitchenOrderRefreshMonth == _data.currentMonth &&
            _data.kitchenOrders != null &&
            _data.kitchenOrders.Count == KitchenOrderTurnService.OrdersPerTurn;
    }

    public bool TryGetCurrentTurnKitchenOrders(out List<PlayerKitchenOrder> orders)
    {
        orders = null;
        if (!HasCurrentTurnKitchenOrders())
        {
            return false;
        }

        orders = CreateKitchenOrderCopies(_data.kitchenOrders);
        return true;
    }

    public void SetCurrentTurnKitchenOrders(IReadOnlyList<PlayerKitchenOrder> orders)
    {
        if (orders == null || orders.Count != KitchenOrderTurnService.OrdersPerTurn)
        {
            Debug.LogError(
                $"厨房订单数量必须为 {KitchenOrderTurnService.OrdersPerTurn} 条。");
            return;
        }

        _data.kitchenOrderRefreshAge = _data.currentAge;
        _data.kitchenOrderRefreshMonth = _data.currentMonth;
        _data.kitchenOrders = CreateKitchenOrderCopies(orders);
        NotifyPlayerInfoChanged();
    }

    public void RefreshKitchenOrdersForCurrentTurn()
    {
        List<PlayerKitchenOrder> orders = new List<PlayerKitchenOrder>(
            KitchenOrderTurnService.OrdersPerTurn);
        for (int i = 0; i < KitchenOrderTurnService.OrdersPerTurn; i++)
        {
            if (!KitchenOrderGenerator.TryGenerate(
                    $"Kitchen.Order.{_data.currentAge}.{_data.currentMonth}.{i}",
                    out KitchenRuntimeOrder runtimeOrder))
            {
                Debug.LogError($"厨房订单生成失败: slot [{i}]");
                return;
            }

            orders.Add(KitchenOrderTurnService.ToPlayerOrder(runtimeOrder));
        }

        SetCurrentTurnKitchenOrders(orders);
    }

    public bool TryDeliverKitchenOrderDish(
        int orderIndex,
        out bool orderJustCompleted,
        out List<CommonRewardItemData> completionRewards,
        out int? simulationCoinDisplayStart)
    {
        orderJustCompleted = false;
        completionRewards = null;
        simulationCoinDisplayStart = null;
        if (!HasCurrentTurnKitchenOrders() ||
            orderIndex < 0 ||
            orderIndex >= _data.kitchenOrders.Count)
        {
            return false;
        }

        PlayerKitchenOrder order = _data.kitchenOrders[orderIndex];
        if (order == null || order.isCompleted || !order.TryGetCurrentRequiredDish(out int requiredDishId))
        {
            return false;
        }

        int consumeItemId = KitchenDishMatchRules.GetPreferredConsumeItemId(requiredDishId, this);
        if (consumeItemId <= 0 || !TryConsumeItem(consumeItemId))
        {
            return false;
        }

        bool willCompleteOrder = order.deliveredDishCount + 1 >= order.RequiredDishCount;
        if (willCompleteOrder)
        {
            completionRewards = BuildKitchenOrderCompletionRewards(order);
            if (order.rewardSimulationCoins > 0)
            {
                simulationCoinDisplayStart = _data.simulationCoins;
            }
        }

        order.deliveredDishCount++;
        _data.kitchen.Serve(willCompleteOrder, consumeItemId != requiredDishId);
        MissionAPI.Broadcast(new MissionMessage(MissionEventType.KitchenServe, 1, requiredDishId.ToString()));
        if (willCompleteOrder)
        {
            CompleteKitchenOrder(order);
            orderJustCompleted = true;
            _data.achievementTotals.orders++;
            AchievementProgress.Check("KitchenOrderCount", Career.orders + _data.achievementTotals.orders);
            if (_data.kitchenOrders.TrueForAll(row => row != null && row.isCompleted))
                AchievementProgress.Discover("FullDiningRoom");
            MissionAPI.Broadcast(new MissionMessage(MissionEventType.KitchenOrder));
        }

        NotifyPlayerInfoChanged();
        return true;
    }

    private static List<CommonRewardItemData> BuildKitchenOrderCompletionRewards(
        PlayerKitchenOrder order)
    {
        List<CommonRewardItemData> rewards = new List<CommonRewardItemData>(2);
        if (order == null)
        {
            return rewards;
        }

        if (order.rewardSimulationCoins > 0)
        {
            rewards.Add(new CommonRewardItemData
            {
                itemId = BasePropertyId.SimulationCoin,
                itemCount = order.rewardSimulationCoins
            });
        }

        if (order.rewardGiftItemId > 0 && order.rewardGiftCount > 0)
        {
            rewards.Add(new CommonRewardItemData
            {
                itemId = order.rewardGiftItemId,
                itemCount = order.rewardGiftCount
            });
        }

        return rewards;
    }

    private void CompleteKitchenOrder(PlayerKitchenOrder order)
    {
        if (order == null || order.isCompleted)
        {
            return;
        }

        order.isCompleted = true;
        if (order.rewardSimulationCoins > 0)
        {
            AddSimulationCoins(order.rewardSimulationCoins);
        }

        if (order.rewardGiftItemId > 0 && order.rewardGiftCount > 0)
        {
            AddItem(order.rewardGiftItemId, order.rewardGiftCount);
        }
    }

    /// <summary>当月社区需求是否已生成且数量有效</summary>
    public bool HasMonthlyCommunityCentreNeeds(int expectedCount)
    {
        return expectedCount > 0 &&
            _data.communityCentreNeedAge == _data.currentAge &&
            _data.communityCentreNeedMonth == _data.currentMonth &&
            _data.communityCentreNeeds != null &&
            _data.communityCentreNeeds.Count == expectedCount;
    }

    /// <summary>获取当月指定槽位的社区需求</summary>
    public bool TryGetMonthlyCommunityCentreNeedAt(
        int index,
        out int itemId,
        out bool submitted)
    {
        itemId = 0;
        submitted = false;
        if (index < 0 || _data.communityCentreNeeds == null ||
            index >= _data.communityCentreNeeds.Count)
        {
            return false;
        }

        PlayerCommunityCentreNeed need = _data.communityCentreNeeds[index];
        if (need == null || need.itemId <= 0)
        {
            return false;
        }

        itemId = need.itemId;
        submitted = need.submitted;
        return true;
    }

    /// <summary>保存本月随机生成的社区需求</summary>
    public void SetMonthlyCommunityCentreNeeds(IReadOnlyList<int> itemIds)
    {
        if (itemIds == null || itemIds.Count == 0)
        {
            throw new ArgumentException("社区需求不能为空", nameof(itemIds));
        }

        HashSet<int> uniqueItemIds = new HashSet<int>();
        List<PlayerCommunityCentreNeed> needs =
            new List<PlayerCommunityCentreNeed>(itemIds.Count);
        for (int i = 0; i < itemIds.Count; i++)
        {
            if (itemIds[i] <= 0 || !uniqueItemIds.Add(itemIds[i]))
            {
                throw new ArgumentException("社区需求必须为不重复的有效道具", nameof(itemIds));
            }

            needs.Add(new PlayerCommunityCentreNeed { itemId = itemIds[i] });
        }

        _data.communityCentreNeedAge = _data.currentAge;
        _data.communityCentreNeedMonth = _data.currentMonth;
        _data.communityCentreNeeds = needs;
        _data.communityCentreAllNeedsBonusGranted = false;
        NotifyPlayerInfoChanged();
    }

    /// <summary>提交一个当月社区需求，按概率发放初级社区物资礼盒、随机社区经验及全数提交奖励。</summary>
    public CommunityCentreNeedSubmitResult TrySubmitCommunityCentreNeed(
        int index,
        out int experienceGained,
        out int bonusExperienceGained,
        out int rewardItemIdGranted)
    {
        experienceGained = 0;
        bonusExperienceGained = 0;
        rewardItemIdGranted = 0;
        if (_data.communityCentreNeeds == null ||
            !HasMonthlyCommunityCentreNeeds(_data.communityCentreNeeds.Count) ||
            index < 0 || index >= _data.communityCentreNeeds.Count)
        {
            return CommunityCentreNeedSubmitResult.InvalidNeed;
        }

        PlayerCommunityCentreNeed need = _data.communityCentreNeeds[index];
        if (need == null || need.itemId <= 0)
        {
            return CommunityCentreNeedSubmitResult.InvalidNeed;
        }

        if (need.submitted)
        {
            return CommunityCentreNeedSubmitResult.AlreadySubmitted;
        }

        cfg.Item itemConfig = DataTableMananger.GetInstance().Tables.ItemTable
            .GetOrDefault(need.itemId);
        if (itemConfig == null ||
            !TryGetCommunityCentreNeedExperience(itemConfig.Level, out int baseExperienceGained))
        {
            return CommunityCentreNeedSubmitResult.InvalidNeed;
        }

        if (!TryConsumeItem(need.itemId))
        {
            return CommunityCentreNeedSubmitResult.InsufficientItem;
        }

        need.submitted = true;
        if (RollCommunityCentrePrimaryGiftBox($"Need.{index}"))
        {
            AddItem(CommunitySupplyGiftBoxItemId, 1);
            rewardItemIdGranted = CommunitySupplyGiftBoxItemId;
        }

        experienceGained = baseExperienceGained;
        if (AreAllCommunityCentreNeedsSubmitted() &&
            !_data.communityCentreAllNeedsBonusGranted)
        {
            _data.communityCentreAllNeedsBonusGranted = true;
            bonusExperienceGained = 20;
            experienceGained += bonusExperienceGained;
        }

        experienceGained = AddCommunityCentreExperience(experienceGained);
        return CommunityCentreNeedSubmitResult.Success;
    }

    /// <summary>提交一个冗余社区道具，按阶数固定回馈礼盒和社区经验。</summary>
    public CommunityCentreRedundancySubmitResult TrySubmitCommunityCentreRedundancyItem(
        int itemId,
        out int experienceGained,
        out int rewardItemIdGranted)
    {
        const int communityExperienceReward = 10;
        experienceGained = 0;
        rewardItemIdGranted = 0;

        cfg.Item itemConfig = DataTableMananger.GetInstance().Tables.ItemTable
            .GetOrDefault(itemId);
        if (!CommunityCentreRedundancyHelper.CanSubmitAsRedundancy(itemConfig))
        {
            return CommunityCentreRedundancySubmitResult.InvalidItem;
        }

        if (GetItemCount(itemId) <= 1)
        {
            return CommunityCentreRedundancySubmitResult.InsufficientRedundancy;
        }

        if (!TryConsumeItem(itemId))
        {
            return CommunityCentreRedundancySubmitResult.InsufficientRedundancy;
        }

        int configuredRewardItemId =
            CommunityCentreRedundancyHelper.GetSubmitRewardItemId(itemConfig);
        if (configuredRewardItemId > 0)
        {
            AddItem(configuredRewardItemId, 1);
            rewardItemIdGranted = configuredRewardItemId;
        }

        experienceGained = AddCommunityCentreExperience(communityExperienceReward);
        return CommunityCentreRedundancySubmitResult.Success;
    }

    private bool RollCommunityCentrePrimaryGiftBox(string rollCategoryKey)
    {
        int rollSerial = _data.communityCentrePrimaryGiftBoxRollSerial;
        bool won = TurnRandom.Chance(
            $"{CommunityCentreSubmitPrimaryGiftBoxProbabilityId}.{rollCategoryKey}.{rollSerial}",
            GameProbability.Get(CommunityCentreSubmitPrimaryGiftBoxProbabilityId));
        SetValue(
            ref _data.communityCentrePrimaryGiftBoxRollSerial,
            rollSerial + 1);
        return won;
    }

    /// <summary>获取玩家在本回合是否已经打工</summary>
    public bool WorkedThisTurn { get { return _data.workedThisTurn; } }

    /// <summary>获取玩家本回合是否已完成体检</summary>
    public bool ExaminedThisTurn { get { return _data.examinedThisTurn; } }

    /// <summary>获取玩家本回合是否已使用治疗服务</summary>
    public bool TreatedThisTurn { get { return _data.treatedThisTurn; } }

    /// <summary>获取玩家本回合是否已购买治疗物品</summary>
    public bool PurchasedClinicItemThisTurn { get { return _data.purchasedClinicItemThisTurn; } }

    /// <summary>获取治疗服务一当前价格</summary>
    public int CureService1Price
    {
        get { return BuffSystem.GetInstance().CalculateShopPrice(_data.cureService1Price); }
    }

    /// <summary>获取治疗服务二当前价格</summary>
    public int CureService2Price
    {
        get { return BuffSystem.GetInstance().CalculateShopPrice(_data.cureService2Price); }
    }

    /// <summary>已购家具提供的满意度总和</summary>
    public float Satisfaction
    {
        get
        {
            float satisfaction = 0f;
            cfg.Tables tables = DataTableMananger.GetInstance().Tables;
            if (tables == null)
            {
                return satisfaction;
            }

            for (int i = 0; i < _data.unlockedHomeIds.Count; i++)
            {
                cfg.Home home = tables.HomeTable.GetOrDefault(_data.unlockedHomeIds[i]);
                if (home != null)
                {
                    satisfaction += home.Satisfaction;
                }
            }

            return satisfaction;
        }
    }

    /// <summary>玩家数据发生变化时触发, UI 可订阅此事件刷新界面</summary>
    public event Action<PlayerInfoManager> PlayerInfoChanged;

    /// <summary>回合推进完成时触发, 其他系统可订阅此事件执行回合状态重置</summary>
    public event Action TurnAdvanced;

    /// <summary>全部回合逻辑和状态通知完成后触发，用于保存最终状态。</summary>
    public event Action TurnCompleted;

    /// <summary>当前回合结束、月份切换前触发，用于结算回合末效果。</summary>
    public event Action TurnEnding;

    public bool TryGetCurrentTurnTrashCanChildIndices(
        int expectedPointCount,
        out List<int> childIndices)
    {
        childIndices = null;
        if (expectedPointCount <= 0 ||
            _data.trashCanRefreshAge != _data.currentAge ||
            _data.trashCanRefreshMonth != _data.currentMonth ||
            _data.trashCanChildIndices == null ||
            _data.trashCanChildIndices.Count != expectedPointCount)
        {
            return false;
        }

        childIndices = new List<int>(_data.trashCanChildIndices);
        return true;
    }

    public void SetCurrentTurnTrashCanChildIndices(IReadOnlyList<int> childIndices)
    {
        if (childIndices == null || childIndices.Count == 0)
        {
            Debug.LogError("垃圾桶点位状态不能为空。");
            return;
        }

        _data.trashCanRefreshAge = _data.currentAge;
        _data.trashCanRefreshMonth = _data.currentMonth;
        _data.trashCanChildIndices = new List<int>(childIndices);
        NotifyPlayerInfoChanged();
    }

    public bool TryConsumeCurrentTurnTrashCan(int pointIndex, int childIndex)
    {
        if (!TryGetCurrentTurnTrashCanChildIndices(
                _data.trashCanChildIndices == null ? 0 : _data.trashCanChildIndices.Count,
                out List<int> childIndices) ||
            pointIndex < 0 ||
            pointIndex >= childIndices.Count ||
            childIndices[pointIndex] != childIndex)
        {
            return false;
        }

        childIndices[pointIndex] = -1;
        _data.trashCanChildIndices = childIndices;
        NotifyPlayerInfoChanged();
        return true;
    }

    /// <summary>确保自动售货机已在当前回合补货。</summary>
    public void EnsureCurrentTurnVendingMachineStock()
    {
        if (_data.vendingMachineRefreshAge == _data.currentAge &&
            _data.vendingMachineRefreshMonth == _data.currentMonth)
        {
            return;
        }

        _data.vendingMachineRefreshAge = _data.currentAge;
        _data.vendingMachineRefreshMonth = _data.currentMonth;
        _data.vendingMachineHasStock = true;
        NotifyPlayerInfoChanged();
    }

    /// <summary>获取自动售货机在当前回合是否有货。</summary>
    public bool HasCurrentTurnVendingMachineStock()
    {
        return _data.vendingMachineRefreshAge == _data.currentAge &&
            _data.vendingMachineRefreshMonth == _data.currentMonth &&
            _data.vendingMachineHasStock;
    }

    /// <summary>尝试购买当前回合自动售货机中的商品。</summary>
    public bool TryPurchaseCurrentTurnVendingMachine(int cost)
    {
        if (cost < 0 ||
            !HasCurrentTurnVendingMachineStock() ||
            _data.simulationCoins < cost)
        {
            return false;
        }

        _data.simulationCoins -= cost;
        _data.vendingMachineHasStock = false;
        NotifyPlayerInfoChanged();
        return true;
    }

    public bool TryGetCurrentTurnLostWalletPointIndex(
        int expectedPointCount,
        out int pointIndex)
    {
        pointIndex = -1;
        if (expectedPointCount <= 0 ||
            _data.lostWalletRefreshAge != _data.currentAge ||
            _data.lostWalletRefreshMonth != _data.currentMonth ||
            _data.lostWalletPointIndex < -1 ||
            _data.lostWalletPointIndex >= expectedPointCount)
        {
            return false;
        }

        pointIndex = _data.lostWalletPointIndex;
        return true;
    }

    public void SetCurrentTurnLostWalletPointIndex(int pointIndex, int pointCount)
    {
        if (pointCount <= 0 || pointIndex < -1 || pointIndex >= pointCount)
        {
            Debug.LogError("遗失钱包点位索引无效。");
            return;
        }

        _data.lostWalletRefreshAge = _data.currentAge;
        _data.lostWalletRefreshMonth = _data.currentMonth;
        _data.lostWalletPointIndex = pointIndex;
        NotifyPlayerInfoChanged();
    }

    public bool TryConsumeCurrentTurnLostWallet(int pointIndex, int pointCount)
    {
        if (!TryGetCurrentTurnLostWalletPointIndex(pointCount, out int currentPointIndex) ||
            currentPointIndex != pointIndex)
        {
            return false;
        }

        _data.lostWalletPointIndex = -1;
        NotifyPlayerInfoChanged();
        return true;
    }

    public bool TryGetCurrentTurnStrayCatFoodBowlPointIndex(
        int expectedPointCount,
        out int pointIndex)
    {
        pointIndex = -1;
        if (expectedPointCount <= 0 ||
            _data.strayCatFoodBowlRefreshAge != _data.currentAge ||
            _data.strayCatFoodBowlRefreshMonth != _data.currentMonth ||
            _data.strayCatFoodBowlPointIndex < -1 ||
            _data.strayCatFoodBowlPointIndex >= expectedPointCount)
        {
            return false;
        }

        pointIndex = _data.strayCatFoodBowlPointIndex;
        return true;
    }

    public void SetCurrentTurnStrayCatFoodBowlPointIndex(
        int pointIndex,
        int pointCount)
    {
        if (pointCount <= 0 || pointIndex < -1 || pointIndex >= pointCount)
        {
            Debug.LogError("流浪猫食物盆点位索引无效。");
            return;
        }

        _data.strayCatFoodBowlRefreshAge = _data.currentAge;
        _data.strayCatFoodBowlRefreshMonth = _data.currentMonth;
        _data.strayCatFoodBowlPointIndex = pointIndex;
        NotifyPlayerInfoChanged();
    }

    public bool TryConsumeCurrentTurnStrayCatFoodBowl(int pointIndex, int pointCount)
    {
        if (!TryGetCurrentTurnStrayCatFoodBowlPointIndex(
                pointCount,
                out int currentPointIndex) ||
            currentPointIndex != pointIndex)
        {
            return false;
        }

        _data.strayCatFoodBowlPointIndex = -1;
        NotifyPlayerInfoChanged();
        return true;
    }

    public bool TryGetCurrentTurnDonationAvailable(out bool isAvailable)
    {
        isAvailable = false;
        if (_data.donationRefreshAge != _data.currentAge ||
            _data.donationRefreshMonth != _data.currentMonth)
        {
            return false;
        }

        isAvailable = _data.donationAvailable;
        return true;
    }

    public void SetCurrentTurnDonationAvailable(bool isAvailable)
    {
        _data.donationRefreshAge = _data.currentAge;
        _data.donationRefreshMonth = _data.currentMonth;
        _data.donationAvailable = isAvailable;
        NotifyPlayerInfoChanged();
    }

    public bool TryConsumeCurrentTurnDonation()
    {
        if (!TryGetCurrentTurnDonationAvailable(out bool isAvailable) || !isAvailable)
        {
            return false;
        }

        _data.donationAvailable = false;
        NotifyPlayerInfoChanged();
        return true;
    }

    public bool TryGetCurrentTurnConvenienceSuperMarketTriggered(out bool triggered)
    {
        triggered = false;
        if (_data.convenienceSuperMarketRefreshAge != _data.currentAge ||
            _data.convenienceSuperMarketRefreshMonth != _data.currentMonth)
        {
            return false;
        }

        triggered = _data.convenienceSuperMarketTriggered;
        return true;
    }

    public void SetCurrentTurnConvenienceSuperMarketTriggered(bool triggered)
    {
        _data.convenienceSuperMarketRefreshAge = _data.currentAge;
        _data.convenienceSuperMarketRefreshMonth = _data.currentMonth;
        _data.convenienceSuperMarketTriggered = triggered;
        _data.convenienceSuperMarketConsumed = false;
        NotifyPlayerInfoChanged();
    }

    public bool CanPlayCurrentTurnConvenienceSuperMarketMiniGame()
    {
        return TryGetCurrentTurnConvenienceSuperMarketTriggered(out bool triggered) &&
            triggered &&
            !_data.convenienceSuperMarketConsumed;
    }

    public bool TryConsumeCurrentTurnConvenienceSuperMarketMiniGame()
    {
        if (!CanPlayCurrentTurnConvenienceSuperMarketMiniGame())
        {
            return false;
        }

        _data.convenienceSuperMarketConsumed = true;
        NotifyPlayerInfoChanged();
        return true;
    }

    public bool HasConvenienceSuperMarketMonthlyDiscount()
    {
        return _data.convenienceSuperMarketDiscountAge == _data.currentAge &&
            _data.convenienceSuperMarketDiscountMonth == _data.currentMonth;
    }

    public void GrantConvenienceSuperMarketMonthlyDiscount()
    {
        _data.convenienceSuperMarketDiscountAge = _data.currentAge;
        _data.convenienceSuperMarketDiscountMonth = _data.currentMonth;
        NotifyPlayerInfoChanged();
    }

    /// <summary>初始化玩家数据; 未提供初始数据时使用默认值</summary>
    public void Init(PlayerInfoData initialData = null)
    {
        _data = initialData == null ? new PlayerInfoData() : CreateCopy(initialData);
        NormalizeData();
        FurnitureSkinProgress.Refresh(_data, _unlockedSkinIds);
        KitchenBackgroundWork.UseStation(_data.kitchen.station);
        if (_data.turnRandomSeed == 0)
        {
            _data.turnRandomSeed = CreateInitialTurnRandomSeed();
        }

        EnsureAugustLanternRiddlesInitialized();
        NotifyPlayerInfoChanged();
    }

    /// <summary>获取独立的数据快照, 修改返回对象不会影响内部数据</summary>
    /// <returns>当前玩家数据的副本</returns>
    public PlayerInfoData GetSnapshot()
    {
        return CreateCopy(_data);
    }

    /// <summary>
    /// 更新当前进行中的任务存档数据
    /// </summary>
    /// <param name="missions">需要保存的任务状态</param>
    public void SetActiveMissions(List<PlayerMissionData> missions)
    {
        _data.activeMissions = CreateMissionCopy(missions);
        NotifyPlayerInfoChanged();
    }

    /// <summary>当前月份是否有可从公告栏领取的随机委托。</summary>
    public bool HasMonthlyRandomMissionOffer()
    {
        int missionId = GetMonthlyRandomMissionOfferId();
        return _data.hasRandomMissionOffer &&
            _data.randomMissionOfferAge == _data.currentAge &&
            _data.randomMissionOfferMonth == _data.currentMonth &&
            missionId > 0 &&
            (missionId == 3004 ||
             missionId == 3005 ||
             (_data.randomMissionTargetItemId > 0 &&
              _data.randomMissionTargetCount > 0));
    }

    /// <summary>获取本月随机委托任务 ID，兼容旧存档。</summary>
    public int GetMonthlyRandomMissionOfferId()
    {
        return _data.randomMissionOfferId > 0
            ? _data.randomMissionOfferId
            : (_data.hasRandomMissionOffer &&
               _data.randomMissionTargetItemId > 0 &&
               _data.randomMissionTargetCount > 0
                ? 3001
                : 0);
    }

    /// <summary>本月是否已完成随机委托的生成判定。</summary>
    public bool HasGeneratedMonthlyRandomMissionOffer()
    {
        return _data.randomMissionOfferGenerated &&
            _data.randomMissionOfferAge == _data.currentAge &&
            _data.randomMissionOfferMonth == _data.currentMonth;
    }

    /// <summary>保存本月生成的随机委托目标。</summary>
    public void SetMonthlyRandomMissionOffer(int itemId, int count)
    {
        SetMonthlyRandomMissionOffer(3001, itemId, count);
    }

    /// <summary>保存本月生成的随机委托。</summary>
    public void SetMonthlyRandomMissionOffer(int missionId, int itemId, int count)
    {
        if (missionId <= 0 || itemId <= 0 || count <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(missionId));
        }

        _data.randomMissionOfferGenerated = true;
        _data.hasRandomMissionOffer = true;
        _data.randomMissionOfferAge = _data.currentAge;
        _data.randomMissionOfferMonth = _data.currentMonth;
        _data.randomMissionOfferId = missionId;
        _data.randomMissionTargetItemId = itemId;
        _data.randomMissionTargetCount = count;
        NotifyPlayerInfoChanged();
    }

    /// <summary>保存本月生成的无道具目标的随机委托（如盖章挑战）。</summary>
    public void SetMonthlyRandomMissionOfferForMission(int missionId)
    {
        if (missionId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(missionId));
        }

        _data.randomMissionOfferGenerated = true;
        _data.hasRandomMissionOffer = true;
        _data.randomMissionOfferAge = _data.currentAge;
        _data.randomMissionOfferMonth = _data.currentMonth;
        _data.randomMissionOfferId = missionId;
        _data.randomMissionTargetItemId = 0;
        _data.randomMissionTargetCount = 0;
        NotifyPlayerInfoChanged();
    }

    /// <summary>记录本月未生成随机委托，避免同月重复抽取。</summary>
    public void MarkMonthlyRandomMissionOfferGenerated()
    {
        _data.randomMissionOfferGenerated = true;
        _data.hasRandomMissionOffer = false;
        _data.randomMissionOfferAge = _data.currentAge;
        _data.randomMissionOfferMonth = _data.currentMonth;
        _data.randomMissionOfferId = 0;
        _data.randomMissionTargetItemId = 0;
        _data.randomMissionTargetCount = 0;
        NotifyPlayerInfoChanged();
    }

    /// <summary>领取公告栏中的随机委托后移除本月待领取标记。</summary>
    public void ClearMonthlyRandomMissionOffer()
    {
        if (!_data.hasRandomMissionOffer)
        {
            return;
        }

        _data.hasRandomMissionOffer = false;
        NotifyPlayerInfoChanged();
    }

    /// <summary>记录钓到的鱼。仅在首次钓到或刷新最大尺寸时写入存档。</summary>
    public void RecordCaughtFish(int fishId, int lengthCm)
    {
        if (_data == null || fishId <= 0 || lengthCm <= 0)
        {
            return;
        }

        // 没有刷新最大尺寸的渔获同样计入钓鱼里程碑。
        _data.fishCatchCount++;
        AchievementProgress.Check("FishCatchCount", Career.catches + _data.fishCatchCount);
        if (!_data.fishSpeciesThisMonth.Contains(fishId))
        {
            _data.fishSpeciesThisMonth.Add(fishId);
            if (_data.fishSpeciesThisMonth.Count == 3) AchievementProgress.Discover("ThreeSpecies");
        }
        if (_data.fishRecords == null)
        {
            _data.fishRecords = new List<PlayerFishRecord>();
        }

        for (int i = 0; i < _data.fishRecords.Count; i++)
        {
            PlayerFishRecord record = _data.fishRecords[i];
            if (record == null || record.fishId != fishId)
            {
                continue;
            }

            if (lengthCm > record.maxLengthCm)
            {
                record.maxLengthCm = lengthCm;
                AchievementProgress.CheckMedals(_data);
                FurnitureSkinProgress.Refresh(_data, _unlockedSkinIds, FurnitureSkinProgress.Fish);
            }
            NotifyPlayerInfoChanged();
            return;
        }

        _data.fishRecords.Add(new PlayerFishRecord
        {
            fishId = fishId,
            maxLengthCm = lengthCm,
            claimedChestMask = 0
        });
        AchievementProgress.CheckMedals(_data);
        FurnitureSkinProgress.Refresh(_data, _unlockedSkinIds, FurnitureSkinProgress.Fish);
        NotifyPlayerInfoChanged();
    }

    /// <summary>图鉴宝箱数量，按铜、银、金、紫金排序</summary>
    public const int FishCollectChestCount = 4;

    private static readonly int[] FishCollectChestItemIds = { 3031, 3032, 3033, 3034 };

    /// <summary>按最大尺寸计算图鉴奖牌等级。0 表示未达铜牌，4 表示紫金。</summary>
    public static int GetFishMedalLevel(cfg.Fish fishConfig, int maxLengthCm)
    {
        if (fishConfig == null || maxLengthCm <= 0)
        {
            return 0;
        }

        if (fishConfig.PerfectSizeCm > 0 && maxLengthCm >= fishConfig.PerfectSizeCm)
        {
            return 4;
        }

        if (fishConfig.GoldSizeCm > 0 && maxLengthCm >= fishConfig.GoldSizeCm)
        {
            return 3;
        }

        if (fishConfig.SilverSizeCm > 0 && maxLengthCm >= fishConfig.SilverSizeCm)
        {
            return 2;
        }

        if (fishConfig.BronzeSizeCm > 0 && maxLengthCm >= fishConfig.BronzeSizeCm)
        {
            return 1;
        }

        return 0;
    }

    /// <summary>读取图鉴宝箱对应的道具 ID。索引无效时返回 0。</summary>
    public static int GetFishCollectChestItemId(int chestIndex)
    {
        if (chestIndex < 0 || chestIndex >= FishCollectChestItemIds.Length)
        {
            return 0;
        }

        return FishCollectChestItemIds[chestIndex];
    }

    /// <summary>指定图鉴宝箱是否已领取。</summary>
    public bool IsFishCollectChestClaimed(int fishId, int chestIndex)
    {
        if (!TryGetFishRecordInternal(fishId, out PlayerFishRecord record) ||
            chestIndex < 0 ||
            chestIndex >= FishCollectChestCount)
        {
            return false;
        }

        return (record.claimedChestMask & (1 << chestIndex)) != 0;
    }

    /// <summary>奖牌达到对应级别且尚未领取时，发放该图鉴宝箱。</summary>
    public bool TryClaimFishCollectChest(int fishId, int chestIndex, out int chestItemId)
    {
        chestItemId = 0;
        if (_data == null ||
            fishId <= 0 ||
            chestIndex < 0 ||
            chestIndex >= FishCollectChestCount)
        {
            return false;
        }

        cfg.Fish fishConfig = DataTableMananger.GetInstance()?.Tables?.FishTable?.GetOrDefault(fishId);
        if (fishConfig == null ||
            !TryGetFishRecordInternal(fishId, out PlayerFishRecord record))
        {
            return false;
        }

        int medalLevel = GetFishMedalLevel(fishConfig, record.maxLengthCm);
        if (medalLevel <= chestIndex)
        {
            return false;
        }

        int chestBit = 1 << chestIndex;
        if ((record.claimedChestMask & chestBit) != 0)
        {
            return false;
        }

        chestItemId = FishCollectChestItemIds[chestIndex];
        record.claimedChestMask |= chestBit;
        AddItem(chestItemId, 1);
        return true;
    }

    private bool TryGetFishRecordInternal(int fishId, out PlayerFishRecord record)
    {
        record = null;
        if (_data?.fishRecords == null || fishId <= 0)
        {
            return false;
        }

        for (int i = 0; i < _data.fishRecords.Count; i++)
        {
            PlayerFishRecord current = _data.fishRecords[i];
            if (current == null || current.fishId != fishId || current.maxLengthCm <= 0)
            {
                continue;
            }

            record = current;
            return true;
        }

        return false;
    }

    /// <summary>读取某种鱼的最大钓获尺寸。未钓到时返回 false。</summary>
    public bool TryGetFishRecord(int fishId, out int maxLengthCm)
    {
        maxLengthCm = 0;
        if (_data?.fishRecords == null || fishId <= 0)
        {
            return false;
        }

        for (int i = 0; i < _data.fishRecords.Count; i++)
        {
            PlayerFishRecord record = _data.fishRecords[i];
            if (record == null || record.fishId != fishId || record.maxLengthCm <= 0)
            {
                continue;
            }

            maxLengthCm = record.maxLengthCm;
            return true;
        }

        return false;
    }

    /// <summary>更新已完成任务记录。</summary>
    public void SetCompletedMissionIds(List<string> missionIds)
    {
        _data.completedMissionIds = CreateMissionIdCopy(missionIds);
        NotifyPlayerInfoChanged();
    }

    internal int NextStoryMonth
    {
        get => _data.nextStoryMonth;
        set => _data.nextStoryMonth = value;
    }

    /// <summary>判断指定任务是否已经完成。</summary>
    public bool HasCompletedMission(int missionId)
    {
        return missionId > 0 &&
            _data != null &&
            _data.completedMissionIds != null &&
            _data.completedMissionIds.Contains(missionId.ToString());
    }

    /// <summary>读取已完成任务的 select 分支索引；未记录时返回 false。</summary>
    public bool TryGetCompletedMissionSelectIndex(string missionId, out int selectTargetIndex)
    {
        selectTargetIndex = -1;
        if (_data?.completedMissionSelectOutcomes == null || string.IsNullOrEmpty(missionId))
        {
            return false;
        }

        for (int i = 0; i < _data.completedMissionSelectOutcomes.Count; i++)
        {
            PlayerMissionSelectOutcome outcome = _data.completedMissionSelectOutcomes[i];
            if (outcome == null || outcome.missionId != missionId)
            {
                continue;
            }

            selectTargetIndex = outcome.selectTargetIndex;
            return selectTargetIndex >= 0;
        }

        return false;
    }

    /// <summary>任务完成时记录 select 分支（重复写入会更新索引）。</summary>
    public void RecordCompletedMissionSelectOutcome(string missionId, int selectTargetIndex)
    {
        if (_data == null ||
            string.IsNullOrEmpty(missionId) ||
            selectTargetIndex < 0)
        {
            return;
        }

        if (_data.completedMissionSelectOutcomes == null)
        {
            _data.completedMissionSelectOutcomes = new List<PlayerMissionSelectOutcome>();
        }

        for (int i = 0; i < _data.completedMissionSelectOutcomes.Count; i++)
        {
            PlayerMissionSelectOutcome outcome = _data.completedMissionSelectOutcomes[i];
            if (outcome == null || outcome.missionId != missionId)
            {
                continue;
            }

            outcome.selectTargetIndex = selectTargetIndex;
            NotifyPlayerInfoChanged();
            return;
        }

        _data.completedMissionSelectOutcomes.Add(new PlayerMissionSelectOutcome
        {
            missionId = missionId,
            selectTargetIndex = selectTargetIndex
        });
        NotifyPlayerInfoChanged();
    }

    public bool HasPlayedBearConvenienceDialogue
    {
        get { return _data != null && _data.bearConvenienceDialoguePlayed; }
    }

    public bool TryMarkBearConvenienceDialoguePlayed()
    {
        if (_data == null || _data.bearConvenienceDialoguePlayed)
        {
            return false;
        }

        _data.bearConvenienceDialoguePlayed = true;
        NotifyPlayerInfoChanged();
        return true;
    }

    /// <summary>获取激活 BUFF 的独立副本。</summary>
    public List<ActiveBuffData> GetActiveBuffs()
    {
        return CreateActiveBuffCopy(_data.activeBuffs);
    }

    /// <summary>更新激活 BUFF 列表。</summary>
    public void SetActiveBuffs(List<ActiveBuffData> activeBuffs)
    {
        _data.activeBuffs = CreateActiveBuffCopy(activeBuffs);
        NotifyPlayerInfoChanged();
    }

    /// <summary>设置玩家年龄, 年龄不能小于零</summary>
    /// <param name="age">要设置的年龄</param>
    public void SetCurrentAge(int age)
    {
        SetValue(ref _data.currentAge, Mathf.Max(0, age));
    }

    /// <summary>设置当前月份, 输入值会限制在 1 至 12 之间</summary>
    /// <param name="month">要设置的月份</param>
    public void SetCurrentMonth(int month)
    {
        SetValue(ref _data.currentMonth, Mathf.Clamp(month, 1, MonthsPerYear));
    }

    /// <summary>设置最大健康值, 并同步限制当前健康值不超过新的上限</summary>
    /// <param name="maxHealth">要设置的最大健康值, 最小为 1</param>
    public void SetMaxHealth(int maxHealth)
    {
        maxHealth = Mathf.Max(1, maxHealth);
        if (_data.maxHealth == maxHealth && _data.health <= maxHealth)
        {
            return;
        }

        _data.maxHealth = maxHealth;
        _data.health = Mathf.Clamp(_data.health, 0, _data.maxHealth);
        NotifyPlayerInfoChanged();
    }

    /// <summary>按指定数值增减健康值, 结果限制在零与最大健康值之间</summary>
    /// <param name="amount">健康值变化量, 正数增加, 负数减少</param>
    public void ChangeHealth(int amount)
    {
        int health = Mathf.Clamp(_data.health + amount, 0, _data.maxHealth);
        if (_data.health == health)
        {
            return;
        }

        _data.health = health;
        NotifyPlayerInfoChanged();
        MissionAPI.Broadcast(new MissionMessage(MissionEventType.Health, _data.health));
    }

    /// <summary>设置当前健康值，结果限制在零与最大健康值之间</summary>
    public void SetHealth(int health)
    {
        ChangeHealth(health - _data.health);
    }

    /// <summary>按指定数值增减模拟币, 模拟币不会低于零</summary>
    /// <param name="amount">模拟币变化量, 正数增加, 负数减少</param>
    public void AddSimulationCoins(int amount)
    {
        if (amount > 0) RecordIncome(amount);
        SetValue(ref _data.simulationCoins, Mathf.Max(0, _data.simulationCoins + amount));
        if (amount > 0)
        {
            MissionAPI.Broadcast(new MissionMessage(MissionEventType.Coin, amount));
        }
    }

    private void RecordIncome(int amount)
    {
        _data.achievementTotals.income += amount;
        AchievementProgress.Check("SimulationCoinTotal", Career.income + _data.achievementTotals.income);
    }

    internal void RefundSimulationCoins(int amount)
    {
        if (amount > 0) SetValue(ref _data.simulationCoins, _data.simulationCoins + amount);
    }

    /// <summary>尝试消耗指定数量的模拟币</summary>
    /// <param name="amount">要消耗的模拟币数量, 必须为非负数</param>
    /// <returns>模拟币充足且成功扣除时返回 true, 否则返回 false</returns>
    public bool TrySpendSimulationCoins(int amount)
    {
        return TrySpendCoins(ref _data.simulationCoins, amount);
    }

    /// <summary>按指定数值增减时间币, 时间币不会低于零</summary>
    /// <param name="amount">时间币变化量, 正数增加, 负数减少</param>
    public void AddTimeCoins(int amount)
    {
        SetValue(ref _data.timeCoins, Mathf.Max(0, _data.timeCoins + amount));
    }

    /// <summary>尝试消耗指定数量的时间币</summary>
    /// <param name="amount">要消耗的时间币数量, 必须为非负数</param>
    /// <returns>时间币充足且成功扣除时返回 true, 否则返回 false</returns>
    public bool TrySpendTimeCoins(int amount)
    {
        return TrySpendCoins(ref _data.timeCoins, amount);
    }

    /// <summary>普通抽奖成功提交后推进序号，保证下一次随机键不同</summary>
    public void AdvanceNormalLotteryDrawSerial()
    {
        SetValue(ref _data.normalLotteryDrawSerial, _data.normalLotteryDrawSerial + 1);
        AchievementProgress.Check("NormalLotteryCount", Career.draws + _data.normalLotteryDrawSerial);
    }

    /// <summary>获取下一次背包使用效果掷骰使用的序号</summary>
    public int InventoryUseEffectSerial => _data.inventoryUseEffectSerial;

    /// <summary>背包道具使用效果掷骰后推进序号</summary>
    public void AdvanceInventoryUseEffectSerial()
    {
        SetValue(ref _data.inventoryUseEffectSerial, _data.inventoryUseEffectSerial + 1);
    }

    /// <summary>获取指定奖池自上次获得大奖以来的抽奖次数</summary>
    public int GetLotteryGrandPrizeProgress(int lotteryPoolId)
    {
        if (_data.lotteryGrandPrizeProgressList == null)
        {
            return 0;
        }

        for (int i = 0; i < _data.lotteryGrandPrizeProgressList.Count; i++)
        {
            PlayerLotteryGrandPrizeProgress entry = _data.lotteryGrandPrizeProgressList[i];
            if (entry.lotteryPoolId == lotteryPoolId)
            {
                return entry.progress;
            }
        }

        return 0;
    }

    /// <summary>更新指定奖池的大奖保底进度</summary>
    public void SetLotteryGrandPrizeProgress(int lotteryPoolId, int progress)
    {
        if (_data.lotteryGrandPrizeProgressList == null)
        {
            _data.lotteryGrandPrizeProgressList = new List<PlayerLotteryGrandPrizeProgress>();
        }

        progress = Mathf.Max(0, progress);
        for (int i = 0; i < _data.lotteryGrandPrizeProgressList.Count; i++)
        {
            PlayerLotteryGrandPrizeProgress entry = _data.lotteryGrandPrizeProgressList[i];
            if (entry.lotteryPoolId == lotteryPoolId)
            {
                SetValue(ref entry.progress, progress);
                return;
            }
        }

        _data.lotteryGrandPrizeProgressList.Add(new PlayerLotteryGrandPrizeProgress
        {
            lotteryPoolId = lotteryPoolId,
            progress = progress
        });
        NotifyPlayerInfoChanged();
    }

    /// <summary>神秘转盘抽奖成功提交后推进序号，保证下一次随机键不同</summary>
    public void AdvanceMysteryWheelDrawSerial(int drawCount = 1)
    {
        SetValue(ref _data.mysteryWheelDrawSerial, _data.mysteryWheelDrawSerial + drawCount);
    }

    /// <summary>按指定数值增加或减少转盘币, 转盘币不会低于零</summary>
    public void AddWheelCoins(int amount)
    {
        if (amount > 0)
        {
            _data.hasObtainedWheelCoin = true;
        }

        SetValue(ref _data.wheelCoins, Mathf.Max(0, _data.wheelCoins + amount));
    }

    /// <summary>尝试消耗指定数量的转盘币</summary>
    public bool TrySpendWheelCoins(int amount)
    {
        return TrySpendCoins(ref _data.wheelCoins, amount);
    }

    /// <summary>按指定数值增加或减少秘匣币, 秘匣币不会低于零</summary>
    public void AddBoxCoins(int amount)
    {
        if (amount > 0)
        {
            _data.hasObtainedBoxCoin = true;
        }

        SetValue(ref _data.boxCoins, Mathf.Max(0, _data.boxCoins + amount));
    }

    /// <summary>尝试消耗指定数量的秘匣币</summary>
    public bool TrySpendBoxCoins(int amount)
    {
        return TrySpendCoins(ref _data.boxCoins, amount);
    }

    /// <summary>按指定数值增减星阵币, 星阵币不会低于零</summary>
    public void AddCardCoins(int amount)
    {
        if (amount > 0)
        {
            _data.hasObtainedCardCoin = true;
        }

        SetValue(ref _data.cardCoins, Mathf.Max(0, _data.cardCoins + amount));
    }

    /// <summary>尝试消耗指定数量的星阵币</summary>
    public bool TrySpendCardCoins(int amount)
    {
        if (OpenedCardCount >= SpecialLottery.CardCount) return false;
        return TrySpendCoins(ref _data.cardCoins, amount);
    }

    /// <summary>增加社区经验，升级后自动获得一次社区提案选择次数。</summary>
    public int AddCommunityCentreExperience(int amount)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount),
                "社区经验增加数量必须大于零");
        }

        if (_data.communityCentreLevel >= MaxCommunityCentreLevel)
        {
            return 0;
        }

        int adjustedAmount = BuffSystem.GetInstance()
            .CalculateCommunityExperience(amount);
        _data.communityCentreExperience = checked(
            _data.communityCentreExperience + adjustedAmount);
        while (_data.communityCentreLevel < MaxCommunityCentreLevel)
        {
            int requiredExperience = GetCommunityCentreExperienceRequired(
                _data.communityCentreLevel);
            if (_data.communityCentreExperience < requiredExperience)
            {
                break;
            }

            _data.communityCentreExperience -= requiredExperience;
            _data.communityCentreLevel++;
            _data.communityCentreProposalChoiceCount++;
        }

        if (_data.communityCentreLevel >= MaxCommunityCentreLevel)
        {
            _data.communityCentreExperience = 0;
        }

        AchievementProgress.Check("CommunityCentreLevel", _data.communityCentreLevel);
        NotifyPlayerInfoChanged();
        return adjustedAmount;
    }

    /// <summary>尝试消耗当前社区等级的经验，经验不足时不发生改变。</summary>
    public bool TrySpendCommunityCentreExperience(int amount)
    {
        if (amount <= 0 || _data.communityCentreExperience < amount)
        {
            return false;
        }

        _data.communityCentreExperience -= amount;
        NotifyPlayerInfoChanged();
        return true;
    }

    /// <summary>获取升至下一社区等级所需的经验；满级时返回零。</summary>
    public int GetCommunityCentreExperienceRequired()
    {
        return GetCommunityCentreExperienceRequired(_data.communityCentreLevel);
    }

    /// <summary>向背包添加道具; 相同道具会自动叠加数量</summary>
    /// <param name="itemId">要添加的道具 ID, 必须大于零</param>
    /// <param name="amount">要添加的数量, 必须大于零</param>
    public void AddItem(int itemId, int amount)
    {
        if (itemId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(itemId));
        }

        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }

        if (IsScratchTicket(itemId))
        {
            _data.hasObtainedScratchTicket = true;
        }

        int replacementBasePropertyId = GetReplacementBasePropertyId(itemId);
        if (replacementBasePropertyId > 0)
        {
            AddBaseProperty(replacementBasePropertyId, amount);
            return;
        }

        for (int i = 0; i < _data.inventory.Count; i++)
        {
            PlayerInventoryItem item = _data.inventory[i];
            if (item.itemId != itemId)
            {
                continue;
            }

            item.amount += amount;
            NotifyPlayerInfoChanged();
            MissionAPI.Broadcast(new MissionMessage(
                MissionEventType.Item,
                amount,
                itemId.ToString()));
            return;
        }

        _data.inventory.Add(new PlayerInventoryItem
        {
            itemId = itemId,
            amount = amount
        });
        var tables = DataTableMananger.GetInstance().Tables;
        bool notified = false;
        if (tables?.ItemTable.GetOrDefault(itemId)?.Type == FurnitureSkinProgress.PrizeType &&
            FurnitureSkinProgress.TryGetPrize(tables, itemId, out int homeId, out int styleId))
        {
            // 收藏凭证随本局背包存档。已有家具保留原搭配，新家具直接穿戴限定款。
            _unlockedSkinIds.Add(styleId);
            if (!IsHomeUnlocked(homeId))
            {
                _data.furnitureSkins.Add(new FurnitureSkin { homeId = homeId, style = styleId });
                notified = UnlockHome(homeId);
            }
        }
        if (!notified) NotifyPlayerInfoChanged();
        MissionAPI.Broadcast(new MissionMessage(
            MissionEventType.Item,
            amount,
            itemId.ToString()));
    }

    /// <summary>获取背包中指定道具的持有数量</summary>
    /// <param name="itemId">要查询的道具 ID</param>
    /// <returns>指定道具的持有数量, 未拥有时返回零</returns>
    public int GetItemCount(int itemId)
    {
        for (int i = 0; i < _data.inventory.Count; i++)
        {
            PlayerInventoryItem item = _data.inventory[i];
            if (item.itemId == itemId)
            {
                return item.amount;
            }
        }

        return 0;
    }

    /// <summary>尝试装备背包中持有的鱼钩或鱼饵。</summary>
    public bool TryEquipFishingItem(cfg.Item itemConfig)
    {
        const int FishHookCategory = 7;
        const int FishBaitCategory = 8;
        if (itemConfig == null ||
            GetItemCount(itemConfig.Id) <= 0)
        {
            return false;
        }

        if (itemConfig.Category == FishHookCategory)
        {
            _data.equippedFishHookItemId = itemConfig.Id;
        }
        else if (itemConfig.Category == FishBaitCategory)
        {
            _data.equippedFishBaitItemId = itemConfig.Id;
        }
        else
        {
            return false;
        }

        NotifyPlayerInfoChanged();
        return true;
    }

    /// <summary>尝试消耗背包中的指定道具数量。</summary>
    /// <returns>道具充足且成功消耗时返回 true，否则返回 false。</returns>
    public bool TryConsumeItem(int itemId, int amount = 1)
    {
        if (itemId <= 0 || amount <= 0)
        {
            return false;
        }
        // 珍藏是本局换装凭证，不参加道具消耗。
        if (DataTableMananger.GetInstance().Tables?.ItemTable.GetOrDefault(itemId)?.Type ==
            FurnitureSkinProgress.PrizeType) return false;

        for (int i = 0; i < _data.inventory.Count; i++)
        {
            PlayerInventoryItem item = _data.inventory[i];
            if (item.itemId != itemId || item.amount < amount)
            {
                continue;
            }

            item.amount -= amount;
            if (item.amount == 0)
            {
                _data.inventory.RemoveAt(i);
                if (_data.equippedFishBaitItemId == itemId)
                {
                    _data.equippedFishBaitItemId = 0;
                }
            }

            NotifyPlayerInfoChanged();
            return true;
        }

        return false;
    }

    /// <summary>获取可作为消耗资源的基础货币或背包道具数量</summary>
    public int GetConsumableCount(int itemId)
    {
        switch (itemId)
        {
            case BasePropertyId.SimulationCoin:
                return _data.simulationCoins;
            case BasePropertyId.TimeCoin:
                return _data.timeCoins;
            case BasePropertyId.WheelCoin:
                return _data.wheelCoins;
            case BasePropertyId.BoxCoin:
                return _data.boxCoins;
            case BasePropertyId.CardCoin:
                return _data.cardCoins;
            default:
                return GetItemCount(itemId);
        }
    }

    /// <summary>尝试消耗基础货币或背包道具</summary>
    public bool TrySpendConsumable(int itemId, int amount)
    {
        switch (itemId)
        {
            case BasePropertyId.SimulationCoin:
                return TrySpendSimulationCoins(amount);
            case BasePropertyId.TimeCoin:
                return TrySpendTimeCoins(amount);
            case BasePropertyId.WheelCoin:
                return TrySpendWheelCoins(amount);
            case BasePropertyId.BoxCoin:
                return TrySpendBoxCoins(amount);
            case BasePropertyId.CardCoin:
                return TrySpendCardCoins(amount);
            default:
                return TryConsumeItem(itemId, amount);
        }
    }

    /// <summary>判断当前月份是否已有指定数量的神秘转盘奖励</summary>
    public bool HasMonthlyMysteryWheelRewards(int expectedCount)
    {
        return expectedCount > 0 &&
            _data.mysteryWheelAge == _data.currentAge &&
            _data.mysteryWheelMonth == _data.currentMonth &&
            _data.mysteryWheelRewards != null &&
            _data.mysteryWheelRewards.Count == expectedCount;
    }

    /// <summary>获取当月指定槽位的神秘转盘奖励</summary>
    public bool TryGetMonthlyMysteryWheelRewardAt(int index, out int itemId, out int amount)
    {
        itemId = 0;
        amount = 0;
        if (index < 0 || _data.mysteryWheelRewards == null || index >= _data.mysteryWheelRewards.Count)
        {
            return false;
        }

        PlayerMysteryWheelReward reward = _data.mysteryWheelRewards[index];
        if (reward == null || reward.itemId <= 0 || reward.amount <= 0)
        {
            return false;
        }

        itemId = reward.itemId;
        amount = reward.amount;
        return true;
    }

    /// <summary>保存当前月份随机生成的神秘转盘奖励</summary>
    public void SetMonthlyMysteryWheelRewards(IReadOnlyList<CommonRewardItemData> rewards)
    {
        if (rewards == null || rewards.Count == 0)
        {
            throw new ArgumentException("神秘转盘奖励不能为空", nameof(rewards));
        }

        List<PlayerMysteryWheelReward> monthlyRewards =
            new List<PlayerMysteryWheelReward>(rewards.Count);
        for (int i = 0; i < rewards.Count; i++)
        {
            CommonRewardItemData reward = rewards[i];
            if (reward == null || reward.itemId <= 0 || reward.itemCount <= 0)
            {
                throw new ArgumentException("神秘转盘奖励必须为有效物品", nameof(rewards));
            }

            monthlyRewards.Add(new PlayerMysteryWheelReward
            {
                itemId = reward.itemId,
                amount = reward.itemCount
            });
        }

        _data.mysteryWheelAge = _data.currentAge;
        _data.mysteryWheelMonth = _data.currentMonth;
        _data.mysteryWheelRewards = monthlyRewards;
        NotifyPlayerInfoChanged();
    }

    public bool CanPlaySpringFestival()
    {
        return IsSpringFestivalMonth &&
            _data.springFestivalCompletedAge != _data.currentAge;
    }

    /// <summary>仅在本局计时结束后占用当年的机会。先标记再发奖，避免回调重复结算。</summary>
    public bool TryCompleteSpringFestival(int startAge)
    {
        if (startAge != _data.currentAge || !CanPlaySpringFestival())
        {
            return false;
        }

        _data.springFestivalCompletedAge = startAge;
        NotifyPlayerInfoChanged();
        return true;
    }

    /// <summary>八月且尚未为本月生成灯谜时，从配置表随机抽取四条不重复的灯谜。</summary>
    public void EnsureAugustLanternRiddlesInitialized()
    {
        if (_data.currentMonth != AugustFestivalMonth)
        {
            return;
        }

        if (HasAugustLanternRiddlesForCurrentMonth())
        {
            return;
        }

        RefreshLanternRiddlesForCurrentTurn();
    }

    /// <summary>按当前回合重新随机四条灯谜并重置作答进度（每回合推进时调用）。</summary>
    public void RefreshLanternRiddlesForCurrentTurn()
    {
        cfg.Tables tables = DataTableMananger.GetInstance().Tables;
        if (tables?.LanternTable == null)
        {
            Debug.LogError("灯谜配置表尚未加载，无法刷新灯谜。");
            return;
        }

        IReadOnlyList<cfg.Lantern> allRiddles = tables.LanternTable.DataList;
        if (allRiddles == null || allRiddles.Count < AugustLanternRiddleSlotCount)
        {
            Debug.LogError(
                $"灯谜数量不足，需要至少 {AugustLanternRiddleSlotCount} 条，当前为 {allRiddles?.Count ?? 0}。");
            return;
        }

        List<int> candidateIds = new List<int>(allRiddles.Count);
        for (int i = 0; i < allRiddles.Count; i++)
        {
            cfg.Lantern entry = allRiddles[i];
            if (entry != null && entry.Id > 0)
            {
                candidateIds.Add(entry.Id);
            }
        }

        if (candidateIds.Count < AugustLanternRiddleSlotCount)
        {
            Debug.LogError("灯谜配置 id 无效，无法刷新灯谜。");
            return;
        }

        List<int> pickedIds = new List<int>(AugustLanternRiddleSlotCount);
        List<int> pool = new List<int>(candidateIds);
        for (int pickIndex = 0; pickIndex < AugustLanternRiddleSlotCount; pickIndex++)
        {
            int choiceIndex = TurnRandom.Range(
                $"AugustLantern.Pick.{_data.turnRandomSeed}.{pickIndex}",
                0,
                pool.Count);
            pickedIds.Add(pool[choiceIndex]);
            pool.RemoveAt(choiceIndex);
        }

        _data.augustLanternRiddleAge = _data.currentAge;
        _data.augustLanternRiddleMonth = _data.currentMonth;
        _data.augustLanternRiddleIds = pickedIds;
        _data.augustLanternRiddleAnswerStates = new List<int>(AugustLanternRiddleSlotCount);
        for (int i = 0; i < AugustLanternRiddleSlotCount; i++)
        {
            _data.augustLanternRiddleAnswerStates.Add((int)AugustLanternRiddleAnswerState.Unanswered);
        }

        _data.augustLanternCompletionRewardGranted = false;

        NotifyPlayerInfoChanged();
    }

    public bool HasAugustLanternRiddlesForCurrentMonth()
    {
        return _data.augustLanternRiddleAge == _data.currentAge &&
            _data.augustLanternRiddleMonth == _data.currentMonth &&
            _data.augustLanternRiddleIds != null &&
            _data.augustLanternRiddleIds.Count == AugustLanternRiddleSlotCount &&
            _data.augustLanternRiddleAnswerStates != null &&
            _data.augustLanternRiddleAnswerStates.Count == AugustLanternRiddleSlotCount;
    }

    public bool TryGetAugustLanternRiddleIdAt(int slotIndex, out int riddleId)
    {
        riddleId = 0;
        if (!HasAugustLanternRiddlesForCurrentMonth() ||
            slotIndex < 0 ||
            slotIndex >= AugustLanternRiddleSlotCount)
        {
            return false;
        }

        riddleId = _data.augustLanternRiddleIds[slotIndex];
        return riddleId > 0;
    }

    public AugustLanternRiddleAnswerState GetAugustLanternRiddleAnswerStateAt(int slotIndex)
    {
        if (!HasAugustLanternRiddlesForCurrentMonth() ||
            slotIndex < 0 ||
            slotIndex >= AugustLanternRiddleSlotCount)
        {
            return AugustLanternRiddleAnswerState.Unanswered;
        }

        int rawState = _data.augustLanternRiddleAnswerStates[slotIndex];
        if (rawState == (int)AugustLanternRiddleAnswerState.Correct)
        {
            return AugustLanternRiddleAnswerState.Correct;
        }

        if (rawState == (int)AugustLanternRiddleAnswerState.Wrong)
        {
            return AugustLanternRiddleAnswerState.Wrong;
        }

        return AugustLanternRiddleAnswerState.Unanswered;
    }

    public bool AreAllAugustLanternRiddlesAnswered()
    {
        if (!HasAugustLanternRiddlesForCurrentMonth())
        {
            return false;
        }

        for (int i = 0; i < AugustLanternRiddleSlotCount; i++)
        {
            if (GetAugustLanternRiddleAnswerStateAt(i) == AugustLanternRiddleAnswerState.Unanswered)
            {
                return false;
            }
        }

        return true;
    }

    public bool TryRecordAugustLanternRiddleAnswer(int slotIndex, bool isCorrect)
    {
        if (!HasAugustLanternRiddlesForCurrentMonth() ||
            slotIndex < 0 ||
            slotIndex >= AugustLanternRiddleSlotCount ||
            GetAugustLanternRiddleAnswerStateAt(slotIndex) != AugustLanternRiddleAnswerState.Unanswered)
        {
            return false;
        }

        _data.augustLanternRiddleAnswerStates[slotIndex] = isCorrect
            ? (int)AugustLanternRiddleAnswerState.Correct
            : (int)AugustLanternRiddleAnswerState.Wrong;
        NotifyPlayerInfoChanged();
        return true;
    }

    public int CountAugustLanternCorrectAnswers()
    {
        if (!HasAugustLanternRiddlesForCurrentMonth())
        {
            return 0;
        }

        int correctCount = 0;
        for (int i = 0; i < AugustLanternRiddleSlotCount; i++)
        {
            if (GetAugustLanternRiddleAnswerStateAt(i) == AugustLanternRiddleAnswerState.Correct)
            {
                correctCount++;
            }
        }

        return correctCount;
    }

    public bool TryMarkAugustLanternCompletionRewardGranted()
    {
        if (!AreAllAugustLanternRiddlesAnswered() || _data.augustLanternCompletionRewardGranted)
        {
            return false;
        }

        _data.augustLanternCompletionRewardGranted = true;
        NotifyPlayerInfoChanged();
        return true;
    }

    public List<CommonRewardItemData> GetBoxLotteryRewards()
    {
        return CopyBoxRewards(_data.boxLotteryRewards);
    }

    public void SetBoxLotteryRewards(List<CommonRewardItemData> rewards)
    {
        _data.boxLotteryRewards = CopyBoxRewards(rewards);
        _data.openedBoxMask = 0;
    }

    public void OpenBox(int index, bool isTreasure)
    {
        if (index < 0 || index >= _data.boxLotteryRewards.Count || IsBoxOpen(index)) return;
        if (isTreasure)
        {
            _data.boxLotteryRound++;
            _data.openedBoxMask = 0;
            _data.boxLotteryRewards.Clear();
        }
        else
        {
            _data.openedBoxMask |= 1 << index;
        }
    }

    private static List<CommonRewardItemData> CopyBoxRewards(List<CommonRewardItemData> source)
    {
        var copy = new List<CommonRewardItemData>();
        if (source == null) return copy;
        foreach (CommonRewardItemData reward in source)
        {
            if (reward == null || reward.itemId <= 0 || reward.itemCount <= 0)
            {
                copy.Clear();
                break;
            }

            copy.Add(new CommonRewardItemData { itemId = reward.itemId, itemCount = reward.itemCount });
        }
        return copy;
    }

    /// <summary>获取指定星阵卡牌已保存的奖励。</summary>
    public bool TryGetCardLotteryItemAt(int index, out int itemId, out int amount)
    {
        itemId = 0;
        amount = 0;
        PlayerCardLotteryItem cardItem = FindCardLotteryItem(index);
        if (cardItem == null)
        {
            return false;
        }

        itemId = cardItem.itemId;
        amount = cardItem.amount;
        return true;
    }

    /// <summary>保存刚翻开的星阵卡牌奖励；相同位置不可重复保存。</summary>
    public bool TrySetCardLotteryItem(
        int index,
        CommonRewardItemData reward,
        int expectedCardCount)
    {
        if (index < 0 || index >= expectedCardCount || reward == null ||
            reward.itemId <= 0 || reward.itemCount <= 0 ||
            FindCardLotteryItem(index) != null)
        {
            return false;
        }

        _data.cardLotteryItems.Add(new PlayerCardLotteryItem
        {
            index = index,
            itemId = reward.itemId,
            amount = reward.itemCount
        });
        NotifyPlayerInfoChanged();
        return true;
    }

    /// <summary>判断时光星阵附加奖励是否已初始化。</summary>
    public bool HasCardLotteryAdditionRewards(int expectedCount)
    {
        return expectedCount > 0 && _data.starBoardVersion >= 1 &&
            _data.cardLotteryAdditionRewards != null &&
            _data.cardLotteryAdditionRewards.Count == expectedCount;
    }

    /// <summary>初始化时光星阵的固定附加奖励；已初始化时保持原奖励不变。</summary>
    public void SetCardLotteryAdditionRewards(IReadOnlyList<CommonRewardItemData> rewards)
    {
        if (rewards == null || rewards.Count == 0 ||
            HasCardLotteryAdditionRewards(rewards.Count))
        {
            return;
        }

        List<PlayerCardLotteryAdditionReward> additionRewards =
            new List<PlayerCardLotteryAdditionReward>(rewards.Count);
        for (int i = 0; i < rewards.Count; i++)
        {
            CommonRewardItemData reward = rewards[i];
            if (reward == null || reward.itemId <= 0 || reward.itemCount <= 0)
            {
                throw new ArgumentException("时光星阵附加奖励必须有效", nameof(rewards));
            }

            additionRewards.Add(new PlayerCardLotteryAdditionReward
            {
                itemId = reward.itemId,
                amount = reward.itemCount
            });
        }

        // 旧版星阵货币数量过高。替换尚未领取的连线奖励，已领取的展示及记录保留。
        foreach (int index in _data.claimedCardLotteryAdditionIndices)
        {
            if (index >= 0 && index < additionRewards.Count &&
                index < _data.cardLotteryAdditionRewards.Count)
            {
                additionRewards[index] = _data.cardLotteryAdditionRewards[index];
            }
        }
        _data.cardLotteryAdditionRewards = additionRewards;
        _data.starBoardVersion = 1;
        NotifyPlayerInfoChanged();
    }

    /// <summary>获取指定星阵附加奖励。</summary>
    public bool TryGetCardLotteryAdditionRewardAt(int index, out int itemId, out int amount)
    {
        itemId = 0;
        amount = 0;
        if (index < 0 || _data.cardLotteryAdditionRewards == null ||
            index >= _data.cardLotteryAdditionRewards.Count)
        {
            return false;
        }

        PlayerCardLotteryAdditionReward reward = _data.cardLotteryAdditionRewards[index];
        if (reward == null || reward.itemId <= 0 || reward.amount <= 0)
        {
            return false;
        }

        itemId = reward.itemId;
        amount = reward.amount;
        return true;
    }

    public bool IsStarLineComplete(int index)
    {
        if (index < 0 || index >= SpecialLottery.LineCount) return false;
        for (int i = 0; i < SpecialLottery.Side; i++)
        {
            if (FindCardLotteryItem(SpecialLottery.CardOnLine(index, i)) == null) return false;
        }

        return true;
    }

    /// <summary>领取一次星阵附加奖励；已经领取时返回 false。</summary>
    public bool TryClaimCardLotteryAdditionReward(
        int index,
        out int itemId,
        out int amount)
    {
        if (!IsStarLineComplete(index) ||
            !TryGetCardLotteryAdditionRewardAt(index, out itemId, out amount) ||
            _data.claimedCardLotteryAdditionIndices.Contains(index))
        {
            itemId = 0;
            amount = 0;
            return false;
        }

        _data.claimedCardLotteryAdditionIndices.Add(index);
        NotifyPlayerInfoChanged();
        return true;
    }

    /// <summary>判断指定时光星阵附加奖励是否已经领取。</summary>
    public bool HasClaimedCardLotteryAdditionReward(int index)
    {
        return _data.claimedCardLotteryAdditionIndices != null &&
            _data.claimedCardLotteryAdditionIndices.Contains(index);
    }

    /// <summary>判断当前月份是否已有指定数量的便利店商品。</summary>
    public bool HasMonthlyConvenienceOffers(int expectedCount)
    {
        return expectedCount > 0 &&
            _data.convenienceOfferAge == _data.currentAge &&
            _data.convenienceOfferMonth == _data.currentMonth &&
            _data.convenienceOffers != null &&
            _data.convenienceOffers.Count == expectedCount;
    }

    /// <summary>按本月抽取时的顺序获取指定槽位的便利店商品 ID。</summary>
    public int GetMonthlyConvenienceOfferIdAt(int index)
    {
        if (index < 0 || _data.convenienceOffers == null || index >= _data.convenienceOffers.Count)
        {
            return 0;
        }

        PlayerConvenienceOffer offer = _data.convenienceOffers[index];
        return offer == null ? 0 : offer.convenienceId;
    }

    /// <summary>保存当前月份随机生成的便利店商品。</summary>
    public void SetMonthlyConvenienceOffers(IReadOnlyList<cfg.Convenience> offers)
    {
        if (offers == null || offers.Count == 0)
        {
            throw new ArgumentException("便利店商品不能为空。", nameof(offers));
        }

        List<PlayerConvenienceOffer> monthlyOffers = new List<PlayerConvenienceOffer>(offers.Count);
        for (int i = 0; i < offers.Count; i++)
        {
            cfg.Convenience offer = offers[i];
            if (offer == null ||
                offer.Id <= 0 ||
                offer.Num <= 0 ||
                FindConvenienceOffer(monthlyOffers, offer.Id) != null)
            {
                throw new ArgumentException("便利店商品必须有不重复的有效库存。", nameof(offers));
            }

            monthlyOffers.Add(new PlayerConvenienceOffer
            {
                convenienceId = offer.Id,
                remainingCount = offer.Num
            });
        }

        _data.convenienceOfferAge = _data.currentAge;
        _data.convenienceOfferMonth = _data.currentMonth;
        _data.convenienceOffers = monthlyOffers;
        NotifyPlayerInfoChanged();
    }

    /// <summary>获取当月指定便利店商品的剩余购买次数。</summary>
    public int GetConvenienceOfferRemainingCount(int convenienceId)
    {
        PlayerConvenienceOffer offer = FindConvenienceOffer(_data.convenienceOffers, convenienceId);
        return offer == null ? 0 : offer.remainingCount;
    }

    /// <summary>判断指定商品是否属于本月便利店商品。</summary>
    public bool HasMonthlyConvenienceOffer(int convenienceId)
    {
        return FindConvenienceOffer(_data.convenienceOffers, convenienceId) != null;
    }

    /// <summary>尝试购买本月便利店商品，同时扣除模拟币、库存并发放物品。</summary>
    public ConveniencePurchaseResult TryPurchaseConvenienceOffer(cfg.Convenience offerConfig)
    {
        if (offerConfig == null ||
            !HasMonthlyConvenienceOffers(_data.convenienceOffers.Count))
        {
            return ConveniencePurchaseResult.InvalidOffer;
        }

        PlayerConvenienceOffer offer = FindConvenienceOffer(_data.convenienceOffers, offerConfig.Id);
        if (offer == null)
        {
            return ConveniencePurchaseResult.InvalidOffer;
        }

        if (offer.remainingCount <= 0)
        {
            return ConveniencePurchaseResult.SoldOut;
        }

        cfg.Item itemConfig = DataTableMananger.GetInstance().Tables.ItemTable
            .GetOrDefault(offerConfig.ItemId);
        cfg.Base baseConfig = DataTableMananger.GetInstance().Tables.BaseTable
            .GetOrDefault(offerConfig.ItemId);
        if (itemConfig == null && (baseConfig == null || !IsSupportedBaseProperty(baseConfig.Id)))
        {
            return ConveniencePurchaseResult.InvalidOffer;
        }

        int price = ConvenienceStorePricing.GetPrice(offerConfig);
        if (offerConfig.Price < 0 || _data.simulationCoins < price)
        {
            return ConveniencePurchaseResult.InsufficientCoins;
        }

        _data.simulationCoins -= price;
        offer.remainingCount--;
        if (itemConfig != null)
        {
            AddItem(itemConfig.Id, 1);
        }
        else
        {
            AddBaseProperty(baseConfig.Id);
        }

        AchievementProgress.Check("ConveniencePurchaseCount", Career.purchases + ++_data.achievementTotals.purchases);
        return ConveniencePurchaseResult.Success;
    }

    /// <summary>确保河边商店商品已建立购买次数，并在新回合重置鱼饵购买次数。</summary>
    public void RefreshFishStoreOffers(IReadOnlyList<cfg.FishStore> offers)
    {
        if (offers == null)
        {
            throw new ArgumentNullException(nameof(offers));
        }

        if (_data.fishStoreOffers == null)
        {
            _data.fishStoreOffers = new List<PlayerFishStoreOffer>();
        }

        bool isNewTurn = _data.fishStoreBaitRefreshAge != _data.currentAge ||
            _data.fishStoreBaitRefreshMonth != _data.currentMonth;
        for (int i = 0; i < offers.Count; i++)
        {
            cfg.FishStore offerConfig = offers[i];
            if (!IsValidFishStoreOffer(offerConfig))
            {
                continue;
            }

            PlayerFishStoreOffer offer = FindFishStoreOffer(_data.fishStoreOffers, offerConfig.Id);
            if (offer == null)
            {
                offer = new PlayerFishStoreOffer
                {
                    fishStoreId = offerConfig.Id,
                    remainingCount = offerConfig.Num
                };
                _data.fishStoreOffers.Add(offer);
            }
            else if (isNewTurn && IsFishBaitOffer(offerConfig.Id))
            {
                offer.remainingCount = offerConfig.Num;
            }
        }

        if (isNewTurn)
        {
            _data.fishStoreBaitRefreshAge = _data.currentAge;
            _data.fishStoreBaitRefreshMonth = _data.currentMonth;
            NotifyPlayerInfoChanged();
        }
    }

    /// <summary>获取河边商店指定商品的剩余购买次数。</summary>
    public int GetFishStoreOfferRemainingCount(int fishStoreId)
    {
        PlayerFishStoreOffer offer = FindFishStoreOffer(_data.fishStoreOffers, fishStoreId);
        return offer == null ? 0 : offer.remainingCount;
    }

    /// <summary>购买河边商店商品，同时扣除模拟币并发放对应道具。</summary>
    public FishStorePurchaseResult TryPurchaseFishStoreOffer(cfg.FishStore offerConfig)
    {
        if (!IsValidFishStoreOffer(offerConfig))
        {
            return FishStorePurchaseResult.InvalidOffer;
        }

        PlayerFishStoreOffer offer = FindFishStoreOffer(_data.fishStoreOffers, offerConfig.Id);
        if (offer == null)
        {
            return FishStorePurchaseResult.InvalidOffer;
        }

        if (offer.remainingCount <= 0)
        {
            return FishStorePurchaseResult.SoldOut;
        }

        int price = BuffSystem.GetInstance().CalculateShopPrice(offerConfig.Price);
        if (_data.simulationCoins < price)
        {
            return FishStorePurchaseResult.InsufficientCoins;
        }

        cfg.Item itemConfig = DataTableMananger.GetInstance().Tables.ItemTable
            .GetOrDefault(offerConfig.ItemId);
        if (itemConfig == null)
        {
            return FishStorePurchaseResult.InvalidOffer;
        }

        _data.simulationCoins -= price;
        offer.remainingCount--;
        AddItem(itemConfig.Id, 1);
        return FishStorePurchaseResult.Success;
    }

    /// <summary>尝试花费模拟币完成本回合体检。</summary>
    public ClinicExaminationResult TryUseClinicExamination(int cost)
    {
        if (_data.examinedThisTurn)
        {
            return ClinicExaminationResult.AlreadyExamined;
        }

        if (cost < 0)
        {
            return ClinicExaminationResult.InvalidCost;
        }

        if (!TrySpendSimulationCoins(cost))
        {
            return ClinicExaminationResult.InsufficientCoins;
        }

        _data.examinedThisTurn = true;
        NotifyPlayerInfoChanged();
        return ClinicExaminationResult.Success;
    }

    public int GetClinicTreatmentRecovery(int serviceId)
    {
        int bonus = Grow2TalentEffectSystem.GetInstance().ClinicRecovery;
        switch (serviceId)
        {
            case 1: return 10 + bonus;
            case 2: return 25 + bonus;
            default: return 0;
        }
    }

    /// <summary>尝试使用治疗服务并在成功后提高该服务的下次价格。</summary>
    public ClinicTreatmentResult TryUseClinicTreatment(int serviceId)
    {
        if (_data.treatedThisTurn)
        {
            return ClinicTreatmentResult.AlreadyTreated;
        }

        int healthRestore = GetClinicTreatmentRecovery(serviceId);
        if (healthRestore == 0)
        {
            return ClinicTreatmentResult.InvalidService;
        }

        if (_data.health >= _data.maxHealth)
        {
            return ClinicTreatmentResult.HealthFull;
        }

        int price = serviceId == 1 ? CureService1Price : CureService2Price;
        if (_data.simulationCoins < price)
        {
            return ClinicTreatmentResult.InsufficientCoins;
        }

        _data.simulationCoins -= price;
        _data.health = Mathf.Clamp(_data.health + healthRestore, 0, _data.maxHealth);
        _data.treatedThisTurn = true;
        if (serviceId == 1)
        {
            _data.cureService1Price = IncreaseClinicServicePrice(
                _data.cureService1Price,
                CureService1PriceIncrease);
        }
        else
        {
            _data.cureService2Price = IncreaseClinicServicePrice(
                _data.cureService2Price,
                CureService2PriceIncrease);
        }

        NotifyPlayerInfoChanged();
        MissionAPI.Broadcast(new MissionMessage(MissionEventType.Health, _data.health));
        return ClinicTreatmentResult.Success;
    }

    /// <summary>尝试购买本回合唯一可购买的治疗物品。</summary>
    public ClinicItemPurchaseResult TryPurchaseClinicItem(int itemId, int price)
    {
        if (_data.purchasedClinicItemThisTurn)
        {
            return ClinicItemPurchaseResult.AlreadyPurchased;
        }

        if (itemId <= 0 ||
            price < 0 ||
            DataTableMananger.GetInstance().Tables.ItemTable.GetOrDefault(itemId) == null)
        {
            return ClinicItemPurchaseResult.InvalidItem;
        }

        price = BuffSystem.GetInstance().CalculateShopPrice(price);
        if (_data.simulationCoins < price)
        {
            return ClinicItemPurchaseResult.InsufficientCoins;
        }

        _data.simulationCoins -= price;
        _data.purchasedClinicItemThisTurn = true;
        AddItem(itemId, 1);
        return ClinicItemPurchaseResult.Success;
    }

    /// <summary>获取指定零工类型的当前等级; 未进行过该零工时默认为一级。</summary>
    public int GetWorkLevel(string workType)
    {
        PlayerWorkProgress progress = FindWorkProgress(workType);
        return progress == null ? 1 : progress.level;
    }

    /// <summary>获取指定零工类型当前等级的经验。</summary>
    public int GetWorkExperience(string workType)
    {
        PlayerWorkProgress progress = FindWorkProgress(workType);
        return progress == null ? 0 : progress.experience;
    }

    /// <summary>获取指定零工等级升级所需的经验，满级时返回零。</summary>
    public static int GetWorkExperienceRequired(int level)
    {
        return level < 1 || level >= MaxWorkLevel
            ? 0
            : WorkLevelExperienceRequirements[level - 1];
    }

    /// <summary>增加指定零工类型的经验，并在达到各等级阈值时自动升级。</summary>
    public void AddWorkExperience(string workType, int amount)
    {
        if (string.IsNullOrWhiteSpace(workType))
        {
            throw new ArgumentException("零工类型不能为空。", nameof(workType));
        }

        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount));
        }

        PlayerWorkProgress progress = FindWorkProgress(workType);
        if (progress == null)
        {
            progress = new PlayerWorkProgress { workType = workType };
            _data.workProgresses.Add(progress);
        }

        if (progress.level >= MaxWorkLevel)
        {
            return;
        }

        long totalExperience = (long)progress.experience + amount;
        while (progress.level < MaxWorkLevel)
        {
            int requiredExperience = GetWorkExperienceRequired(progress.level);
            if (totalExperience < requiredExperience)
            {
                progress.experience = (int)totalExperience;
                break;
            }

            totalExperience -= requiredExperience;
            progress.level++;
            if (progress.level >= MaxWorkLevel)
            {
                progress.experience = 0;
            }
        }

        NotifyPlayerInfoChanged();
    }

    public bool HasUnlockedFurnitureSkins =>
        FurnitureSkin.IsUnlocked(DataTableMananger.GetInstance().Tables, Satisfaction);

    private readonly HashSet<int> _unlockedSkinIds = new HashSet<int>();

    // 是否收集到款式与本局是否已买家具、满意度是否达标分别判断。
    public bool HasFurnitureSkin(int styleId) => styleId == FurnitureSkin.Original || _unlockedSkinIds.Contains(styleId);

    internal int GetFurnitureSkinProgress(cfg.HomeSkin rule) =>
        FurnitureSkinProgress.Count(rule, _data, DataTableMananger.GetInstance().Tables);

    internal void RecordCookedDish(int itemId, bool usedRiverFish)
    {
        int before = _data.kitchen.cookedMask;
        _data.kitchen.Collect(itemId, usedRiverFish);
        if (_data.kitchen.cookedMask != before)
            FurnitureSkinProgress.Refresh(_data, _unlockedSkinIds, FurnitureSkinProgress.Recipe);
    }

    public int GetFurnitureStyle(int homeId)
    {
        foreach (FurnitureSkin skin in _data.furnitureSkins)
        {
            if (skin.homeId == homeId)
            {
                // 旧档的穿戴记录不能代替解锁。达成图鉴条件后可重新显示原有搭配。
                return HasFurnitureSkin(skin.style) ? skin.style : FurnitureSkin.Original;
            }
        }
        return FurnitureSkin.Original;
    }

    /// <summary>整套校验通过再提交，试搭期间不修改玩家数据。</summary>
    public bool TryApplyFurnitureSkins(FurnitureSkinCatalog catalog, IReadOnlyDictionary<int, int> choices)
    {
        if (catalog == null || choices == null || choices.Count == 0 || !HasUnlockedFurnitureSkins)
        {
            return false;
        }

        bool changed = false;
        foreach (var pair in choices)
        {
            if (!IsHomeUnlocked(pair.Key) ||
                DataTableMananger.GetInstance().Tables.HomeTable.GetOrDefault(pair.Key) == null ||
                !catalog.Supports(pair.Key, pair.Value) ||
                !HasFurnitureSkin(pair.Value))
            {
                return false;
            }
            changed |= GetFurnitureStyle(pair.Key) != pair.Value;
        }
        if (!changed)
        {
            return false;
        }

        _data.furnitureSkins.RemoveAll(skin => choices.ContainsKey(skin.homeId));
        foreach (var pair in choices)
        {
            if (pair.Value != FurnitureSkin.Original)
            {
                _data.furnitureSkins.Add(new FurnitureSkin { homeId = pair.Key, style = pair.Value });
            }
        }
        NotifyPlayerInfoChanged();
        return true;
    }

    /// <summary>判断指定家具是否已解锁</summary>
    public bool IsHomeUnlocked(int homeId)
    {
        return homeId > 0 && _data.unlockedHomeIds.Contains(homeId);
    }

    /// <summary>解锁指定家具; 已解锁时不重复通知</summary>
    public bool UnlockHome(int homeId)
    {
        if (homeId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(homeId));
        }

        if (_data.unlockedHomeIds.Contains(homeId))
        {
            return false;
        }

        _data.unlockedHomeIds.Add(homeId);
        AchievementProgress.Check("HomeUnlockCount", _data.unlockedHomeIds.Count);
        AchievementProgress.Check("HomeSatisfaction", Mathf.FloorToInt(Satisfaction));
        NotifyPlayerInfoChanged();
        return true;
    }

    /// <summary>将本回合打工状态标记为已完成; 同一回合不能重复打工</summary>
    /// <returns>首次成功标记时返回 true, 已经打工时返回 false</returns>
    public bool TryMarkWorkedThisTurn()
    {
        if (_data.workedThisTurn)
        {
            return false;
        }

        _data.workedThisTurn = true;
        AchievementProgress.Check("WorkCount", Career.work + ++_data.achievementTotals.work);
        NotifyPlayerInfoChanged();
        return true;
    }

    /// <summary>推进至下一回合, 重置本回合状态、更新月份并发放时间币; 跨年时年龄增加一岁</summary>
    public void AdvanceTurn()
    {
        TurnEnding?.Invoke();
        _data.workedThisTurn = false;
        _data.examinedThisTurn = false;
        _data.treatedThisTurn = false;
        _data.purchasedClinicItemThisTurn = false;
        _data.currentMonth++;

        if (_data.currentMonth > MonthsPerYear)
        {
            _data.currentMonth = 1;
            _data.currentAge++;
        }

        _data.fishSpeciesThisMonth.Clear();
        _data.kitchen.burnedThisMonth = false;
        AchievementProgress.Check("AgeReached", _data.currentAge);
        _data.turnRandomSeed = CreateNextTurnRandomSeed(_data.turnRandomSeed);
        _data.vendingMachineRefreshAge = _data.currentAge;
        _data.vendingMachineRefreshMonth = _data.currentMonth;
        _data.vendingMachineHasStock = true;
        GrantMonthlyRewards();

        cfg.Tables tables = DataTableMananger.GetInstance().Tables;
        if (tables != null)
        {
            RefreshFishStoreOffers(tables.FishStoreTable.DataList);
        }

        RefreshKitchenOrdersForCurrentTurn();

        TurnAdvanced?.Invoke();
        NotifyPlayerInfoChanged();
        RefreshLanternRiddlesForCurrentTurn();
        TurnCompleted?.Invoke();
    }

    // 只在实际进入新月份时结算，读档和打开面板不会重复发放。
    private void GrantMonthlyRewards()
    {
        Grow2TalentEffectSystem talents = Grow2TalentEffectSystem.GetInstance();
        int timeCoins = Math.Min(MonthlyTimeCoinReward, int.MaxValue - _data.timeCoins);
        int health = Math.Min(talents.MonthlyHealth, _data.maxHealth - _data.health);
        int coins = _data.currentMonth == MonthsPerYear
            ? Math.Min(talents.AnnualCoins, int.MaxValue - _data.simulationCoins)
            : 0;
        List<CommonRewardItemData> rewards = new List<CommonRewardItemData>(3);
        if (timeCoins > 0)
        {
            _data.timeCoins += timeCoins;
            rewards.Add(new CommonRewardItemData { itemId = BasePropertyId.TimeCoin, itemCount = timeCoins });
        }
        if (health > 0)
        {
            _data.health += health;
            rewards.Add(new CommonRewardItemData { itemId = BasePropertyId.Health, itemCount = health });
            MissionAPI.Broadcast(new MissionMessage(MissionEventType.Health, _data.health));
        }
        if (coins > 0)
        {
            RecordIncome(coins);
            _data.simulationCoins += coins;
            rewards.Add(new CommonRewardItemData { itemId = BasePropertyId.SimulationCoin, itemCount = coins });
            MissionAPI.Broadcast(new MissionMessage(MissionEventType.Coin, coins));
        }
        if (rewards.Count > 0)
        {
            UIManager.GetInstance().QueueRewardPanel(new OpenUIParam
            {
                data = rewards,
                rewardsAlreadyGranted = true
            });
        }
    }

    /// <summary>当整数值发生变化时写入新值并通知订阅者</summary>
    /// <param name="target">要更新的目标数值</param>
    /// <param name="value">更新后的数值</param>
    private void SetValue(ref int target, int value)
    {
        if (target == value)
        {
            return;
        }

        target = value;
        NotifyPlayerInfoChanged();
    }

    /// <summary>尝试从指定货币余额中扣除数值</summary>
    /// <param name="coins">要扣除的货币余额</param>
    /// <param name="amount">要扣除的数量</param>
    /// <returns>扣除成功时返回 true, 否则返回 false</returns>
    private bool TrySpendCoins(ref int coins, int amount)
    {
        if (amount < 0 || coins < amount)
        {
            return false;
        }

        coins -= amount;
        NotifyPlayerInfoChanged();
        return true;
    }

    private bool AreAllCommunityCentreNeedsSubmitted()
    {
        if (_data.communityCentreNeeds == null || _data.communityCentreNeeds.Count == 0)
        {
            return false;
        }

        for (int i = 0; i < _data.communityCentreNeeds.Count; i++)
        {
            if (_data.communityCentreNeeds[i] == null ||
                !_data.communityCentreNeeds[i].submitted)
            {
                return false;
            }
        }

        return true;
    }

    private static int GetCommunityCentreExperienceRequired(int communityCentreLevel)
    {
        int requirementIndex = communityCentreLevel - MinCommunityCentreLevel;
        return requirementIndex >= 0 &&
            requirementIndex < CommunityCentreExperienceRequirements.Length
            ? CommunityCentreExperienceRequirements[requirementIndex]
            : 0;
    }

    private static bool TryGetCommunityCentreNeedExperience(
        int itemLevel,
        out int experience)
    {
        switch (itemLevel)
        {
            case 1:
                experience = TurnRandom.Range("Community.NeedExperience.Level1", 10, 15);
                return true;
            case 2:
                experience = TurnRandom.Range("Community.NeedExperience.Level2", 16, 19);
                return true;
            case 3:
                experience = TurnRandom.Range("Community.NeedExperience.Level3", 20, 27);
                return true;
            case 4:
                experience = TurnRandom.Range("Community.NeedExperience.Level4", 50, 61);
                return true;
            case 5:
                experience = TurnRandom.Range("Community.NeedExperience.Level5", 100, 121);
                return true;
            default:
                experience = 0;
                return false;
        }
    }

    private static int IncreaseClinicServicePrice(int price, int increase)
    {
        return (int)Math.Min(int.MaxValue, (long)price + increase);
    }

    private static int CreateInitialTurnRandomSeed()
    {
        long ticks = DateTime.UtcNow.Ticks;
        return unchecked((int)(ticks ^ (ticks >> 32) ^ Environment.TickCount));
    }

    private static int CreateNextTurnRandomSeed(int currentSeed)
    {
        unchecked
        {
            uint value = (uint)currentSeed + 0x9e3779b9;
            value = (value ^ (value >> 16)) * 0x85ebca6b;
            value = (value ^ (value >> 13)) * 0xc2b2ae35;
            return (int)(value ^ (value >> 16));
        }
    }

    private static int MigrateFishHookItemId(int itemId)
    {
        switch (itemId)
        {
            case 6020: return 6021;
            case 6021: return 6022;
            case 6022: return 6023;
            case 6023: return 6024;
            case 6024: return 6025;
            case 6025: return 6020;
            default: return itemId;
        }
    }

    /// <summary>修正初始化数据中的无效值, 确保内部状态始终处于合法范围</summary>
    private void NormalizeData()
    {
        if (_data.fishHookItemIdVersion < FishHookItemIdVersion)
        {
            if (_data.inventory != null)
            {
                for (int i = 0; i < _data.inventory.Count; i++)
                {
                    if (_data.inventory[i] != null)
                    {
                        _data.inventory[i].itemId = MigrateFishHookItemId(
                            _data.inventory[i].itemId);
                    }
                }
            }

            _data.equippedFishHookItemId = MigrateFishHookItemId(
                _data.equippedFishHookItemId);
            _data.fishHookItemIdVersion = FishHookItemIdVersion;
        }

        _data.currentAge = Mathf.Max(0, _data.currentAge);
        _data.currentMonth = Mathf.Clamp(_data.currentMonth, 1, MonthsPerYear);
        _data.maxHealth = Mathf.Max(1, _data.maxHealth);
        _data.health = Mathf.Clamp(_data.health, 0, _data.maxHealth);
        _data.simulationCoins = Mathf.Max(0, _data.simulationCoins);
        _data.timeCoins = Mathf.Max(0, _data.timeCoins);
        _data.wheelCoins = Mathf.Max(0, _data.wheelCoins);
        _data.boxCoins = Mathf.Max(0, _data.boxCoins);
        _data.cardCoins = Mathf.Max(0, _data.cardCoins);
        _data.fishCatchCount = Mathf.Max(0, _data.fishCatchCount);
        _data.boxLotteryRound = Mathf.Max(0, _data.boxLotteryRound);
        _data.openedBoxMask &= (1 << SpecialLottery.BoxCount) - 1;
        _data.boxLotteryRewards ??= new List<CommonRewardItemData>();
        _data.hasObtainedWheelCoin |= _data.wheelCoins > 0;
        _data.hasObtainedBoxCoin |= _data.boxCoins > 0;
        _data.hasObtainedCardCoin |= _data.cardCoins > 0 || _data.cardLotteryItems?.Count > 0;
        _data.hasObtainedScratchTicket |= HasStoredScratchTicket(_data) ||
            (_data.completedMissionIds != null &&
             _data.completedMissionIds.Contains("3006"));
        _data.communityCentreLevel = Mathf.Clamp(
            _data.communityCentreLevel,
            MinCommunityCentreLevel,
            MaxCommunityCentreLevel);
        _data.communityCentreExperience = Mathf.Max(0, _data.communityCentreExperience);
        _data.communityCentreProposalChoiceCount = Mathf.Max(
            0,
            _data.communityCentreProposalChoiceCount);
        if (_data.communityCentreProposalOfferIds == null)
        {
            _data.communityCentreProposalOfferIds = new List<int>();
        }

        HashSet<int> communityCentreProposalOfferIds = new HashSet<int>();
        for (int i = _data.communityCentreProposalOfferIds.Count - 1; i >= 0; i--)
        {
            if (_data.communityCentreProposalOfferIds[i] <= 0 ||
                !communityCentreProposalOfferIds.Add(_data.communityCentreProposalOfferIds[i]))
            {
                _data.communityCentreProposalOfferIds.RemoveAt(i);
            }
        }

        if (_data.communityCentreLevel >= MaxCommunityCentreLevel)
        {
            _data.communityCentreExperience = 0;
        }
        if (_data.communityCentreNeeds == null)
        {
            _data.communityCentreNeeds = new List<PlayerCommunityCentreNeed>();
        }

        if (_data.trashCanChildIndices == null)
        {
            _data.trashCanChildIndices = new List<int>();
        }

        HashSet<int> communityCentreNeedItemIds = new HashSet<int>();
        for (int i = _data.communityCentreNeeds.Count - 1; i >= 0; i--)
        {
            PlayerCommunityCentreNeed need = _data.communityCentreNeeds[i];
            if (need == null || need.itemId <= 0 ||
                !communityCentreNeedItemIds.Add(need.itemId))
            {
                _data.communityCentreNeeds.RemoveAt(i);
            }
        }
        _data.cureService1Price = Mathf.Max(100, _data.cureService1Price);
        _data.cureService2Price = Mathf.Max(300, _data.cureService2Price);
        if (_data.inventory == null)
        {
            _data.inventory = new List<PlayerInventoryItem>();
        }

        _data.inventory.RemoveAll(item => item == null || item.itemId <= 0 || item.amount <= 0);

        if (GetItemCount(_data.equippedFishHookItemId) <= 0)
        {
            _data.equippedFishHookItemId = 0;
        }

        if (_data.equippedFishBaitItemId < 0 ||
            GetItemCount(_data.equippedFishBaitItemId) <= 0)
        {
            _data.equippedFishBaitItemId = 0;
        }

        if (_data.unlockedHomeIds == null)
        {
            _data.unlockedHomeIds = new List<int>();
        }

        _data.unlockedHomeIds.RemoveAll(homeId => homeId <= 0);
        _data.unlockedHomeIds.Sort();
        for (int i = _data.unlockedHomeIds.Count - 1; i > 0; i--)
        {
            if (_data.unlockedHomeIds[i] == _data.unlockedHomeIds[i - 1])
            {
                _data.unlockedHomeIds.RemoveAt(i);
            }
        }

        FurnitureSkin.Normalize(_data.furnitureSkins, _data.unlockedHomeIds);

        if (_data.activeBuffs == null)
        {
            _data.activeBuffs = new List<ActiveBuffData>();
        }

        _data.activeBuffs.RemoveAll(buff => buff == null || buff.buffId <= 0 ||
            buff.remainingTurns == 0 || buff.remainingTurns < -1);

        if (_data.workProgresses == null)
        {
            _data.workProgresses = new List<PlayerWorkProgress>();
        }

        HashSet<string> workTypes = new HashSet<string>();
        for (int i = _data.workProgresses.Count - 1; i >= 0; i--)
        {
            PlayerWorkProgress progress = _data.workProgresses[i];
            if (progress == null || string.IsNullOrWhiteSpace(progress.workType) ||
                !workTypes.Add(progress.workType))
            {
                _data.workProgresses.RemoveAt(i);
                continue;
            }

            progress.level = Mathf.Clamp(progress.level, 1, MaxWorkLevel);
            int requiredExperience = GetWorkExperienceRequired(progress.level);
            progress.experience = requiredExperience == 0
                ? 0
                : Mathf.Clamp(progress.experience, 0, requiredExperience - 1);
        }

        if (_data.convenienceOffers == null)
        {
            _data.convenienceOffers = new List<PlayerConvenienceOffer>();
        }

        HashSet<int> convenienceIds = new HashSet<int>();
        for (int i = _data.convenienceOffers.Count - 1; i >= 0; i--)
        {
            PlayerConvenienceOffer offer = _data.convenienceOffers[i];
            if (offer == null ||
                offer.convenienceId <= 0 ||
                offer.remainingCount < 0 ||
                !convenienceIds.Add(offer.convenienceId))
            {
                _data.convenienceOffers.RemoveAt(i);
            }
        }

        if (_data.fishStoreOffers == null)
        {
            _data.fishStoreOffers = new List<PlayerFishStoreOffer>();
        }

        HashSet<int> fishStoreIds = new HashSet<int>();
        for (int i = _data.fishStoreOffers.Count - 1; i >= 0; i--)
        {
            PlayerFishStoreOffer offer = _data.fishStoreOffers[i];
            if (offer == null ||
                offer.fishStoreId < 1 ||
                offer.fishStoreId > 11 ||
                offer.remainingCount < 0 ||
                !fishStoreIds.Add(offer.fishStoreId))
            {
                _data.fishStoreOffers.RemoveAt(i);
            }
        }

        if (_data.mysteryWheelRewards == null)
        {
            _data.mysteryWheelRewards = new List<PlayerMysteryWheelReward>();
        }

        if (_data.lotteryGrandPrizeProgressList == null)
        {
            _data.lotteryGrandPrizeProgressList = new List<PlayerLotteryGrandPrizeProgress>();
        }

        for (int i = _data.lotteryGrandPrizeProgressList.Count - 1; i >= 0; i--)
        {
            PlayerLotteryGrandPrizeProgress entry = _data.lotteryGrandPrizeProgressList[i];
            if (entry == null || entry.lotteryPoolId <= 0 || entry.progress < 0)
            {
                _data.lotteryGrandPrizeProgressList.RemoveAt(i);
            }
        }

        for (int i = _data.mysteryWheelRewards.Count - 1; i >= 0; i--)
        {
            PlayerMysteryWheelReward reward = _data.mysteryWheelRewards[i];
            if (reward == null || reward.itemId <= 0 || reward.amount <= 0)
            {
                _data.mysteryWheelRewards.RemoveAt(i);
            }
        }

        if (_data.cardLotteryItems == null)
        {
            _data.cardLotteryItems = new List<PlayerCardLotteryItem>();
        }

        HashSet<int> cardLotteryIndices = new HashSet<int>();
        _data.cardLotteryItems.RemoveAll(cardItem => cardItem == null ||
            cardItem.index < 0 || cardItem.index >= 16 || cardItem.itemId <= 0 ||
            cardItem.amount <= 0 || !cardLotteryIndices.Add(cardItem.index));

        if (_data.cardLotteryAdditionRewards == null)
        {
            _data.cardLotteryAdditionRewards = new List<PlayerCardLotteryAdditionReward>();
        }

        _data.cardLotteryAdditionRewards.RemoveAll(reward => reward == null ||
            reward.itemId <= 0 || reward.amount <= 0);

        if (_data.claimedCardLotteryAdditionIndices == null)
        {
            _data.claimedCardLotteryAdditionIndices = new List<int>();
        }

        HashSet<int> claimedCardAdditionIndices = new HashSet<int>();
        _data.claimedCardLotteryAdditionIndices.RemoveAll(index => index < 0 ||
            index >= _data.cardLotteryAdditionRewards.Count ||
            !claimedCardAdditionIndices.Add(index));

        if (_data.augustLanternRiddleIds == null)
        {
            _data.augustLanternRiddleIds = new List<int>();
        }

        if (_data.augustLanternRiddleAnswerStates == null)
        {
            _data.augustLanternRiddleAnswerStates = new List<int>();
        }

        _data.augustLanternRiddleIds.RemoveAll(id => id <= 0);
        for (int i = _data.augustLanternRiddleAnswerStates.Count - 1; i >= 0; i--)
        {
            int state = _data.augustLanternRiddleAnswerStates[i];
            if (state != (int)AugustLanternRiddleAnswerState.Correct &&
                state != (int)AugustLanternRiddleAnswerState.Wrong &&
                state != (int)AugustLanternRiddleAnswerState.Unanswered)
            {
                _data.augustLanternRiddleAnswerStates[i] =
                    (int)AugustLanternRiddleAnswerState.Unanswered;
            }
        }
    }

    /// <summary>通知所有订阅者玩家数据已更新</summary>
    private void NotifyPlayerInfoChanged()
    {
        PlayerInfoChanged?.Invoke(this);
    }

    /// <summary>创建玩家数据的独立副本</summary>
    /// <param name="source">要复制的源数据</param>
    /// <returns>与源数据内容相同的新对象</returns>
    private static PlayerInfoData CreateCopy(PlayerInfoData source)
    {
        return new PlayerInfoData
        {
            currentAge = source.currentAge,
            currentMonth = source.currentMonth,
            turnRandomSeed = source.turnRandomSeed,
            health = source.health,
            maxHealth = source.maxHealth,
            simulationCoins = source.simulationCoins,
            timeCoins = source.timeCoins,
            normalLotteryDrawSerial = source.normalLotteryDrawSerial,
            lotteryGrandPrizeProgressList = CreateLotteryGrandPrizeProgressCopy(
                source.lotteryGrandPrizeProgressList),
            mysteryWheelDrawSerial = source.mysteryWheelDrawSerial,
            communityCentrePrimaryGiftBoxRollSerial =
                source.communityCentrePrimaryGiftBoxRollSerial,
            inventoryUseEffectSerial = source.inventoryUseEffectSerial,
            wheelCoins = source.wheelCoins,
            boxCoins = source.boxCoins,
            cardCoins = source.cardCoins,
            hasObtainedWheelCoin = source.hasObtainedWheelCoin,
            hasObtainedBoxCoin = source.hasObtainedBoxCoin,
            hasObtainedCardCoin = source.hasObtainedCardCoin,
            hasObtainedScratchTicket = source.hasObtainedScratchTicket,
            communityCentreLevel = source.communityCentreLevel,
            communityCentreExperience = source.communityCentreExperience,
            communityCentreProposalChoiceCount = source.communityCentreProposalChoiceCount,
            communityCentreProposalOfferIds = new List<int>(source.communityCentreProposalOfferIds),
            communityCentreNeedAge = source.communityCentreNeedAge,
            communityCentreNeedMonth = source.communityCentreNeedMonth,
            communityCentreNeeds = CreateCommunityCentreNeedCopies(source.communityCentreNeeds),
            communityCentreAllNeedsBonusGranted = source.communityCentreAllNeedsBonusGranted,
            trashCanRefreshAge = source.trashCanRefreshAge,
            trashCanRefreshMonth = source.trashCanRefreshMonth,
            trashCanChildIndices = source.trashCanChildIndices == null
                ? new List<int>()
                : new List<int>(source.trashCanChildIndices),
            vendingMachineRefreshAge = source.vendingMachineRefreshAge,
            vendingMachineRefreshMonth = source.vendingMachineRefreshMonth,
            vendingMachineHasStock = source.vendingMachineHasStock,
            lostWalletRefreshAge = source.lostWalletRefreshAge,
            lostWalletRefreshMonth = source.lostWalletRefreshMonth,
            lostWalletPointIndex = source.lostWalletPointIndex,
            strayCatFoodBowlRefreshAge = source.strayCatFoodBowlRefreshAge,
            strayCatFoodBowlRefreshMonth = source.strayCatFoodBowlRefreshMonth,
            strayCatFoodBowlPointIndex = source.strayCatFoodBowlPointIndex,
            donationRefreshAge = source.donationRefreshAge,
            donationRefreshMonth = source.donationRefreshMonth,
            donationAvailable = source.donationAvailable,
            portContainerRefreshAge = source.portContainerRefreshAge,
            portContainerRefreshMonth = source.portContainerRefreshMonth,
            portContainerOffers = CreatePortContainerOfferCopies(source.portContainerOffers),
            kitchenOrderRefreshAge = source.kitchenOrderRefreshAge,
            kitchenOrderRefreshMonth = source.kitchenOrderRefreshMonth,
            kitchenOrders = CreateKitchenOrderCopies(source.kitchenOrders),
            workedThisTurn = source.workedThisTurn,
            examinedThisTurn = source.examinedThisTurn,
            treatedThisTurn = source.treatedThisTurn,
            purchasedClinicItemThisTurn = source.purchasedClinicItemThisTurn,
            cureService1Price = source.cureService1Price,
            cureService2Price = source.cureService2Price,
            inventory = CreateInventoryCopy(source.inventory),
            fishHookItemIdVersion = source.fishHookItemIdVersion,
            equippedFishHookItemId = source.equippedFishHookItemId,
            equippedFishBaitItemId = source.equippedFishBaitItemId,
            fishRecords = CreateFishRecordCopy(source.fishRecords),
            unlockedHomeIds = CreateHomeIdCopy(source.unlockedHomeIds),
            furnitureSkins = source.furnitureSkins == null
                ? new List<FurnitureSkin>()
                : new List<FurnitureSkin>(source.furnitureSkins),
            activeBuffs = CreateActiveBuffCopy(source.activeBuffs),
            activeMissions = CreateMissionCopy(source.activeMissions),
            completedMissionIds = CreateMissionIdCopy(source.completedMissionIds),
            achievementTotals = source.achievementTotals?.Copy() ?? new AchievementTotals(),
            fishSpeciesThisMonth = source.fishSpeciesThisMonth == null
                ? new List<int>() : new List<int>(source.fishSpeciesThisMonth),
            kitchen = source.kitchen?.Copy() ?? new KitchenProgress(),
            nextStoryMonth = source.nextStoryMonth,
            completedMissionSelectOutcomes =
                CreateMissionSelectOutcomeCopy(source.completedMissionSelectOutcomes),
            randomMissionOfferGenerated = source.randomMissionOfferGenerated,
            hasRandomMissionOffer = source.hasRandomMissionOffer,
            randomMissionOfferId = source.randomMissionOfferId,
            randomMissionOfferAge = source.randomMissionOfferAge,
            randomMissionOfferMonth = source.randomMissionOfferMonth,
            randomMissionTargetItemId = source.randomMissionTargetItemId,
            randomMissionTargetCount = source.randomMissionTargetCount,
            workProgresses = CreateWorkProgressCopy(source.workProgresses),
            convenienceOfferAge = source.convenienceOfferAge,
            convenienceOfferMonth = source.convenienceOfferMonth,
            convenienceOffers = CreateConvenienceOfferCopy(source.convenienceOffers),
            convenienceSuperMarketRefreshAge = source.convenienceSuperMarketRefreshAge,
            convenienceSuperMarketRefreshMonth = source.convenienceSuperMarketRefreshMonth,
            convenienceSuperMarketTriggered = source.convenienceSuperMarketTriggered,
            convenienceSuperMarketConsumed = source.convenienceSuperMarketConsumed,
            convenienceSuperMarketDiscountAge = source.convenienceSuperMarketDiscountAge,
            convenienceSuperMarketDiscountMonth = source.convenienceSuperMarketDiscountMonth,
            fishStoreOffers = CreateFishStoreOfferCopy(source.fishStoreOffers),
            fishStoreBaitRefreshAge = source.fishStoreBaitRefreshAge,
            fishStoreBaitRefreshMonth = source.fishStoreBaitRefreshMonth,
            mysteryWheelAge = source.mysteryWheelAge,
            mysteryWheelMonth = source.mysteryWheelMonth,
            boxLotteryRewards = CopyBoxRewards(source.boxLotteryRewards),
            boxLotteryRound = source.boxLotteryRound,
            openedBoxMask = source.openedBoxMask,
            fishCatchCount = source.fishCatchCount,
            starBoardVersion = source.starBoardVersion,
            mysteryWheelRewards = CreateMysteryWheelRewardCopy(source.mysteryWheelRewards),
            cardLotteryItems = CreateCardLotteryItemCopy(source.cardLotteryItems),
            cardLotteryAdditionRewards = CreateCardLotteryAdditionRewardCopy(
                source.cardLotteryAdditionRewards),
            claimedCardLotteryAdditionIndices =
                source.claimedCardLotteryAdditionIndices == null
                    ? new List<int>()
                    : new List<int>(source.claimedCardLotteryAdditionIndices),
            springFestivalCompletedAge = source.springFestivalCompletedAge,
            augustLanternRiddleAge = source.augustLanternRiddleAge,
            augustLanternRiddleMonth = source.augustLanternRiddleMonth,
            augustLanternRiddleIds = source.augustLanternRiddleIds == null
                ? new List<int>()
                : new List<int>(source.augustLanternRiddleIds),
            augustLanternRiddleAnswerStates = source.augustLanternRiddleAnswerStates == null
                ? new List<int>()
                : new List<int>(source.augustLanternRiddleAnswerStates),
            augustLanternCompletionRewardGranted = source.augustLanternCompletionRewardGranted
        };
    }

    private static List<PlayerMissionSelectOutcome> CreateMissionSelectOutcomeCopy(
        List<PlayerMissionSelectOutcome> source)
    {
        List<PlayerMissionSelectOutcome> copy = new List<PlayerMissionSelectOutcome>();
        if (source == null)
        {
            return copy;
        }

        for (int i = 0; i < source.Count; i++)
        {
            PlayerMissionSelectOutcome outcome = source[i];
            if (outcome == null || string.IsNullOrEmpty(outcome.missionId))
            {
                continue;
            }

            copy.Add(new PlayerMissionSelectOutcome
            {
                missionId = outcome.missionId,
                selectTargetIndex = outcome.selectTargetIndex
            });
        }

        return copy;
    }

    /// <summary>创建背包数据的深拷贝, 避免快照被外部修改</summary>
    /// <param name="source">要复制的源背包列表</param>
    /// <returns>与源背包内容相同的新列表</returns>
    private static List<PlayerInventoryItem> CreateInventoryCopy(List<PlayerInventoryItem> source)
    {
        List<PlayerInventoryItem> copy = new List<PlayerInventoryItem>();
        if (source == null)
        {
            return copy;
        }

        for (int i = 0; i < source.Count; i++)
        {
            PlayerInventoryItem item = source[i];
            if (item == null)
            {
                continue;
            }

            copy.Add(new PlayerInventoryItem
            {
                itemId = item.itemId,
                amount = item.amount
            });
        }

        return copy;
    }

    private static List<PlayerPortContainerOffer> CreatePortContainerOfferCopies(
        IReadOnlyList<PlayerPortContainerOffer> source)
    {
        List<PlayerPortContainerOffer> copy = new List<PlayerPortContainerOffer>();
        if (source == null)
        {
            return copy;
        }

        for (int i = 0; i < source.Count; i++)
        {
            PlayerPortContainerOffer offer = source[i];
            if (offer == null)
            {
                continue;
            }

            copy.Add(new PlayerPortContainerOffer
            {
                lotteryPoolId = offer.lotteryPoolId,
                price = offer.price,
                rewardCount = offer.rewardCount,
                purchased = offer.purchased
            });
        }

        return copy;
    }

    private static List<PlayerKitchenOrder> CreateKitchenOrderCopies(
        IReadOnlyList<PlayerKitchenOrder> source)
    {
        List<PlayerKitchenOrder> copy = new List<PlayerKitchenOrder>();
        if (source == null)
        {
            return copy;
        }

        for (int i = 0; i < source.Count; i++)
        {
            PlayerKitchenOrder order = source[i];
            if (order == null)
            {
                continue;
            }

            PlayerKitchenOrder duplicate = new PlayerKitchenOrder
            {
                orderTypeId = order.orderTypeId,
                avatarIcon = order.avatarIcon,
                deliveredDishCount = order.deliveredDishCount,
                isCompleted = order.isCompleted,
                rewardSimulationCoins = order.rewardSimulationCoins,
                rewardGiftItemId = order.rewardGiftItemId,
                rewardGiftCount = order.rewardGiftCount,
            };
            if (order.requiredDishItemIds != null)
            {
                for (int j = 0; j < order.requiredDishItemIds.Count; j++)
                {
                    duplicate.requiredDishItemIds.Add(order.requiredDishItemIds[j]);
                }
            }

            copy.Add(duplicate);
        }

        return copy;
    }

    private static List<PlayerFishStoreOffer> CreateFishStoreOfferCopy(
        List<PlayerFishStoreOffer> source)
    {
        List<PlayerFishStoreOffer> copy = new List<PlayerFishStoreOffer>();
        if (source == null)
        {
            return copy;
        }

        for (int i = 0; i < source.Count; i++)
        {
            PlayerFishStoreOffer offer = source[i];
            if (offer != null)
            {
                copy.Add(new PlayerFishStoreOffer
                {
                    fishStoreId = offer.fishStoreId,
                    remainingCount = offer.remainingCount
                });
            }
        }

        return copy;
    }

    private static List<PlayerCommunityCentreNeed> CreateCommunityCentreNeedCopies(
        List<PlayerCommunityCentreNeed> source)
    {
        List<PlayerCommunityCentreNeed> copies = new List<PlayerCommunityCentreNeed>();
        if (source == null)
        {
            return copies;
        }

        for (int i = 0; i < source.Count; i++)
        {
            PlayerCommunityCentreNeed need = source[i];
            if (need != null)
            {
                copies.Add(new PlayerCommunityCentreNeed
                {
                    itemId = need.itemId,
                    submitted = need.submitted
                });
            }
        }

        return copies;
    }

    /// <summary>复制已解锁家具 ID 列表, 避免快照修改内部数据</summary>
    private static List<int> CreateHomeIdCopy(List<int> source)
    {
        return source == null ? new List<int>() : new List<int>(source);
    }

    private static List<ActiveBuffData> CreateActiveBuffCopy(List<ActiveBuffData> source)
    {
        List<ActiveBuffData> copy = new List<ActiveBuffData>();
        if (source == null)
        {
            return copy;
        }

        for (int i = 0; i < source.Count; i++)
        {
            ActiveBuffData buff = source[i];
            if (buff != null)
            {
                copy.Add(new ActiveBuffData
                {
                    buffId = buff.buffId,
                    remainingTurns = buff.remainingTurns,
                    sourceId = buff.sourceId
                });
            }
        }

        return copy;
    }

    /// <summary>复制任务存档数据, 避免快照修改内部任务进度</summary>
    private static List<PlayerMissionData> CreateMissionCopy(List<PlayerMissionData> source)
    {
        List<PlayerMissionData> copy = new List<PlayerMissionData>();
        if (source == null)
        {
            return copy;
        }

        for (int i = 0; i < source.Count; i++)
        {
            PlayerMissionData mission = source[i];
            if (mission == null || string.IsNullOrEmpty(mission.missionId))
            {
                continue;
            }

            copy.Add(new PlayerMissionData
            {
                missionId = mission.missionId,
                requirementProgress = mission.requirementProgress == null
                    ? new List<int>()
                    : new List<int>(mission.requirementProgress),
                startedAge = mission.startedAge,
                startedMonth = mission.startedMonth,
                deadlineAge = mission.deadlineAge,
                deadlineMonth = mission.deadlineMonth,
                targetItemId = mission.targetItemId,
                targetItemCount = mission.targetItemCount,
                awaitingSelectTarget = mission.awaitingSelectTarget,
                selectTargetIndex = mission.selectTargetIndex,
                resolvedSelectTarget = mission.resolvedSelectTarget ?? string.Empty
            });
        }

        return copy;
    }

    private static List<PlayerFishRecord> CreateFishRecordCopy(List<PlayerFishRecord> source)
    {
        List<PlayerFishRecord> copy = new List<PlayerFishRecord>();
        if (source == null)
        {
            return copy;
        }

        for (int i = 0; i < source.Count; i++)
        {
            PlayerFishRecord record = source[i];
            if (record == null || record.fishId <= 0)
            {
                continue;
            }

            copy.Add(new PlayerFishRecord
            {
                fishId = record.fishId,
                maxLengthCm = record.maxLengthCm,
                claimedChestMask = record.claimedChestMask & 0xF
            });
        }

        return copy;
    }

    /// <summary>复制已完成任务 ID，过滤空值与重复项。</summary>
    private static List<string> CreateMissionIdCopy(List<string> source)
    {
        List<string> copy = new List<string>();
        if (source == null)
        {
            return copy;
        }

        for (int i = 0; i < source.Count; i++)
        {
            string missionId = source[i];
            if (!string.IsNullOrEmpty(missionId) && !copy.Contains(missionId))
            {
                copy.Add(missionId);
            }
        }

        return copy;
    }

    /// <summary>复制零工进度，避免快照修改内部数据。</summary>
    private static List<PlayerWorkProgress> CreateWorkProgressCopy(List<PlayerWorkProgress> source)
    {
        List<PlayerWorkProgress> copy = new List<PlayerWorkProgress>();
        if (source == null)
        {
            return copy;
        }

        for (int i = 0; i < source.Count; i++)
        {
            PlayerWorkProgress progress = source[i];
            if (progress != null)
            {
                copy.Add(new PlayerWorkProgress
                {
                    workType = progress.workType,
                    level = progress.level,
                    experience = progress.experience
                });
            }
        }

        return copy;
    }

    private static List<PlayerConvenienceOffer> CreateConvenienceOfferCopy(
        List<PlayerConvenienceOffer> source)
    {
        List<PlayerConvenienceOffer> copy = new List<PlayerConvenienceOffer>();
        if (source == null)
        {
            return copy;
        }

        for (int i = 0; i < source.Count; i++)
        {
            PlayerConvenienceOffer offer = source[i];
            if (offer != null)
            {
                copy.Add(new PlayerConvenienceOffer
                {
                    convenienceId = offer.convenienceId,
                    remainingCount = offer.remainingCount
                });
            }
        }

        return copy;
    }

    private static List<PlayerLotteryGrandPrizeProgress> CreateLotteryGrandPrizeProgressCopy(
        List<PlayerLotteryGrandPrizeProgress> source)
    {
        List<PlayerLotteryGrandPrizeProgress> copy = new List<PlayerLotteryGrandPrizeProgress>();
        if (source == null)
        {
            return copy;
        }

        for (int i = 0; i < source.Count; i++)
        {
            PlayerLotteryGrandPrizeProgress entry = source[i];
            if (entry != null && entry.lotteryPoolId > 0 && entry.progress >= 0)
            {
                copy.Add(new PlayerLotteryGrandPrizeProgress
                {
                    lotteryPoolId = entry.lotteryPoolId,
                    progress = entry.progress
                });
            }
        }

        return copy;
    }

    private static List<PlayerMysteryWheelReward> CreateMysteryWheelRewardCopy(
        List<PlayerMysteryWheelReward> source)
    {
        List<PlayerMysteryWheelReward> copy = new List<PlayerMysteryWheelReward>();
        if (source == null)
        {
            return copy;
        }

        for (int i = 0; i < source.Count; i++)
        {
            PlayerMysteryWheelReward reward = source[i];
            if (reward != null)
            {
                copy.Add(new PlayerMysteryWheelReward
                {
                    itemId = reward.itemId,
                    amount = reward.amount
                });
            }
        }

        return copy;
    }

    internal static List<PlayerCardLotteryItem> CreateCardLotteryItemCopy(
        List<PlayerCardLotteryItem> source)
    {
        List<PlayerCardLotteryItem> copy = new List<PlayerCardLotteryItem>();
        if (source == null)
        {
            return copy;
        }

        for (int i = 0; i < source.Count; i++)
        {
            PlayerCardLotteryItem cardItem = source[i];
            if (cardItem != null)
            {
                copy.Add(new PlayerCardLotteryItem
                {
                    index = cardItem.index,
                    itemId = cardItem.itemId,
                    amount = cardItem.amount
                });
            }
        }

        return copy;
    }

    internal static List<PlayerCardLotteryAdditionReward> CreateCardLotteryAdditionRewardCopy(
        List<PlayerCardLotteryAdditionReward> source)
    {
        List<PlayerCardLotteryAdditionReward> copy =
            new List<PlayerCardLotteryAdditionReward>();
        if (source == null)
        {
            return copy;
        }

        for (int i = 0; i < source.Count; i++)
        {
            PlayerCardLotteryAdditionReward reward = source[i];
            if (reward != null)
            {
                copy.Add(new PlayerCardLotteryAdditionReward
                {
                    itemId = reward.itemId,
                    amount = reward.amount
                });
            }
        }

        return copy;
    }

    private static PlayerConvenienceOffer FindConvenienceOffer(
        List<PlayerConvenienceOffer> offers,
        int convenienceId)
    {
        if (offers == null)
        {
            return null;
        }

        for (int i = 0; i < offers.Count; i++)
        {
            PlayerConvenienceOffer offer = offers[i];
            if (offer != null && offer.convenienceId == convenienceId)
            {
                return offer;
            }
        }

        return null;
    }

    private static PlayerFishStoreOffer FindFishStoreOffer(
        List<PlayerFishStoreOffer> offers,
        int fishStoreId)
    {
        if (offers == null)
        {
            return null;
        }

        for (int i = 0; i < offers.Count; i++)
        {
            PlayerFishStoreOffer offer = offers[i];
            if (offer != null && offer.fishStoreId == fishStoreId)
            {
                return offer;
            }
        }

        return null;
    }

    private PlayerCardLotteryItem FindCardLotteryItem(int index)
    {
        if (_data.cardLotteryItems == null)
        {
            return null;
        }

        for (int i = 0; i < _data.cardLotteryItems.Count; i++)
        {
            PlayerCardLotteryItem cardItem = _data.cardLotteryItems[i];
            if (cardItem != null && cardItem.index == index)
            {
                return cardItem;
            }
        }

        return null;
    }

    private static bool IsValidFishStoreOffer(cfg.FishStore offerConfig)
    {
        return offerConfig != null &&
            offerConfig.Id >= 1 &&
            offerConfig.Id <= 11 &&
            offerConfig.ItemId > 0 &&
            offerConfig.Price >= 0 &&
            offerConfig.Num > 0;
    }

    private static bool IsFishBaitOffer(int fishStoreId)
    {
        return fishStoreId >= 6 && fishStoreId <= 11;
    }

    private static int GetReplacementBasePropertyId(int itemId)
    {
        cfg.Tables tables = DataTableMananger.GetInstance().Tables;
        cfg.Item itemConfig = tables.ItemTable.GetOrDefault(itemId);
        if (itemConfig == null || itemConfig.Replace <= 0)
        {
            return 0;
        }

        cfg.Base baseConfig = tables.BaseTable.GetOrDefault(itemConfig.Replace);
        if (baseConfig == null || !IsSupportedBaseProperty(baseConfig.Id))
        {
            throw new InvalidOperationException(
                $"道具替换目标不是受支持的基础属性: [{itemConfig.Id}] -> [{itemConfig.Replace}]");
        }

        return baseConfig.Id;
    }

    private static bool IsSupportedBaseProperty(int basePropertyId)
    {
        return basePropertyId == BasePropertyId.SimulationCoin ||
            basePropertyId == BasePropertyId.TimeCoin ||
            basePropertyId == BasePropertyId.Health ||
            basePropertyId == BasePropertyId.WheelCoin ||
            basePropertyId == BasePropertyId.BoxCoin ||
            basePropertyId == BasePropertyId.CardCoin;
    }

    private void AddBaseProperty(int basePropertyId, int amount = 1)
    {
        switch (basePropertyId)
        {
            case BasePropertyId.SimulationCoin:
                AddSimulationCoins(amount);
                break;
            case BasePropertyId.TimeCoin:
                AddTimeCoins(amount);
                break;
            case BasePropertyId.Health:
                ChangeHealth(amount);
                break;
            case BasePropertyId.WheelCoin:
                AddWheelCoins(amount);
                break;
            case BasePropertyId.BoxCoin:
                AddBoxCoins(amount);
                break;
            case BasePropertyId.CardCoin:
                AddCardCoins(amount);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(basePropertyId));
        }
    }

    private PlayerWorkProgress FindWorkProgress(string workType)
    {
        if (string.IsNullOrWhiteSpace(workType))
        {
            return null;
        }

        for (int i = 0; i < _data.workProgresses.Count; i++)
        {
            PlayerWorkProgress progress = _data.workProgresses[i];
            if (progress != null && progress.workType == workType)
            {
                return progress;
            }
        }

        return null;
    }
}
