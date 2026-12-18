using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public readonly struct ContainerLotteryOffer
{
    public ContainerLotteryOffer(
        int lotteryPoolId,
        int price,
        int rewardCount,
        string iconPath)
    {
        LotteryPoolId = lotteryPoolId;
        Price = price;
        RewardCount = rewardCount;
        IconPath = iconPath;
    }

    public int LotteryPoolId { get; }
    public int Price { get; }
    public int RewardCount { get; }
    public string IconPath { get; }
}

public class LotteryView : UIBasePanel
{
    [Header("抽奖界面")]
    [SerializeField] private Button _btnChangeLottery;  // 切换抽奖类型按钮
    [SerializeField] private GameObject _selection; // 切换抽奖类型界面
    [SerializeField] private GameObject _normal;  // 普通抽奖
    [SerializeField] private GameObject _mys;     // 神秘转盘
    [SerializeField] private GameObject _box;     // 时光秘匣
    [SerializeField] private GameObject _card;    // 时光星阵
    [SerializeField] private Button _btnChangeNormal;  // 切换至普通抽奖
    [SerializeField] private Button _btnChangeMys;     // 切换至神秘转盘
    [SerializeField] private Button _btnChangeBox;     // 切换至时光秘匣
    [SerializeField] private Button _btnChangeCard;    // 切换至时光星阵
    [SerializeField] private Button _btnCloseChangeLottery; // 关闭切换抽奖类型界面按钮
    [SerializeField] private Button _btnViewRewardPool;     // 查看奖池


    [Header("普通抽奖")]
    [FormerlySerializedAs("lotteryBox")]
    [SerializeField] private RectTransform _lotteryBox;     // 抽奖盒子
    [FormerlySerializedAs("bubbles")]
    [SerializeField] private RectTransform[] _bubbles;      // 气泡
    [FormerlySerializedAs("lotteryButton")]
    [SerializeField] private Button _normalButton;          // 抽奖按钮
    [SerializeField] private Button _normalFiveButton;      // 抽奖按钮，五连抽
    [SerializeField] private Text _timeCoinText;            // 剩余时间币文本

    [Header("神秘转盘")]
    [SerializeField] private MysLotteryItem[] _mysLotteryItems; // 神秘转盘奖品列表, 共 12 个
    [SerializeField] private Button _mysButton;             // 抽奖按钮
    [SerializeField] private Button _mysFiveButton;         // 抽奖按钮，五连抽
    [SerializeField] private Text _wheelCoinText;           // 剩余转盘币文本
    [SerializeField] private Transform _mysIcon;            // 转盘图标

    [Header("时光秘匣")]
    [SerializeField] private BoxLotteryItem[] _boxLotteryItem;  // 时光秘匣奖品列表, 共 6 个
    [SerializeField] private Button _boxButton;             // 抽奖按钮
    [SerializeField] private Text _boxCoinText;             // 剩余秘匣币文本

    [Header("时光星阵")]
    [SerializeField] private CardLotteryItem[] _cardLotteryItems;  // 时光星阵奖品列表, 共 16 个
    [SerializeField] private CardLotteryAdditionItem[] _cardLotteryRightAdditionItems; // 时光星阵右侧附加奖励列表, 共 4 个
    [SerializeField] private CardLotteryAdditionItem[] _cardLotteryBottomAdditionItems; // 时光星阵底部附加奖励列表, 共 4 个
    [SerializeField] private Button _cardButton;            // 抽奖按钮
    [SerializeField] private Text _cardCoinTest;            // 剩余星阵币文本

    private Vector3 _lotteryBoxScale;                       // 奖池盒子缩放
    private Vector3 _lotteryButtonScale;                    // 抽奖按钮缩放
    private Vector3 _mysButtonScale;                        // 转盘按钮缩放
    private Vector3 _mysIconScale;                          // 转盘中心图标缩放
    private Vector2[] _bubblePositions;                     // 气泡位置
    private Vector3[] _bubbleScales;                        // 气泡缩放
    private float _lotteryBoxRotation;                      // 奖池盒子旋转
    private bool _hasCachedAnimationState;                  // 是否缓存动画状态
    private bool _hasRegisteredButtonListener;              // 是否注册按钮监听
    private bool _isLotteryInProgress;                      // 是否正在抽奖
    private Coroutine _rewardPresentationCoroutine;         // 延迟显示奖励的协程
    private List<CommonRewardItemData> _pendingRewards;     // 待展示的已结算奖励
    private int _pendingGrandPrizeSplitLotteryPoolId;       // 待展示奖励的大奖拆分奖池 ID（0 表示不拆分）
    private int? _pendingSimulationCoinDisplayStart;        // 待展示奖励的模拟币动画起始数量
    private readonly List<CommonRewardItemData> _mysteryWheelRewards =
        new List<CommonRewardItemData>(MysteryWheelRewardCount);
    private readonly List<CommonRewardItemData> _boxRewards =
        new List<CommonRewardItemData>(BoxRewardCount);
    private int _selectedBoxIndex = -1;
    private static bool presentingRewardPanel;

    private const int FirstScratchTicketItemId = 8001;
    private const int LastScratchTicketItemId = 8005;

    private const int LotteryPoolId = 1;                    // 奖池 ID
    private const string NormalLotteryGrandPrizeProbabilityId = "Lottery.Normal.GrandPrize";
    private const int MysteryWheelPoolId = 2;               // 神秘转盘奖池 ID
    private const int BoxLotteryPoolId = 3;                 // 时光秘匣奖池 ID
    private const int CardLotteryPoolId = 4;                // 时光星阵奖池 ID
    private const int BoxCoinItemId = BasePropertyId.BoxCoin; // 秘匣币道具 ID
    private const int FiveDrawCount = 5;                    // 五连抽次数
    private const float LotteryDuration = 1f;               // 奖池抽奖间隔
    private const int MysteryWheelRewardCount = 12;         // 转盘奖品数量
    private const int BoxRewardCount = 6;                   // 秘匣盒子数量
    private const int CardLotteryItemCount = 16;            // 星阵卡牌数量
    private const int CardLotteryAdditionRewardCount = 8;   // 星阵附加奖励数量
    private const int CardLotteryLineLength = 4;            // 星阵每行、每列卡牌数量
    private const int MysteryWheelMinimumSteps = 24;        // 至少转两圈
    private const float MysteryWheelSlowInterval = 0.16f;   // 转盘最慢间隔
    private const float MysteryWheelFastInterval = 0.035f;  // 转盘最快间隔
    private const float IdleButtonScaleMultiplier = 1.035f; // 待机按钮最大缩放
    private const float IdleButtonBreathDuration = 0.25f;   // 待机按钮单程时长
    private const float IdleButtonInterval = 1.5f;          // 待机按钮呼吸间隔
    private const float LotteryBoxIdleScaleMultiplier = 1.038f;   // 礼盒待机最大缩放
    private const float LotteryBoxIdleHalfCycleDuration = 2.2f; // 礼盒待机半周期（放大或缩小）
    private const float MysIconIdleScaleMultiplier = 1.06f;       // 转盘中心图标待机最大缩放
    private const float MysIconIdleHalfCycleDuration = 1.75f;   // 转盘中心图标呼吸半周期
    private const float LotteryRevealDuration = 0.38f;      // 开箱揭晓演出时长
    private const float MysteryWheelRevealDuration = 0.38f; // 转盘结果揭晓时长
    private const float BoxRevealDuration = 0.52f;          // 秘匣结果揭晓时长
    private const float CardRevealDuration = 0.36f;         // 星阵翻牌时长

    protected override void InitHandle(OpenUIParam param)
    {
        base.InitHandle(param);
    }

    protected override void ShowHandle()
    {
        base.ShowHandle();

        CacheAnimationState();
        RestoreAnimationState();
        RegisterButtonListener();

        PlayerInfoManager playerInfoManager = PlayerInfoManager.GetInstance();
        playerInfoManager.PlayerInfoChanged -= RefreshTimeCoins;
        playerInfoManager.PlayerInfoChanged += RefreshTimeCoins;
        playerInfoManager.TurnAdvanced -= RefreshMysteryWheelRewards;
        playerInfoManager.TurnAdvanced += RefreshMysteryWheelRewards;
        RefreshTimeCoins(playerInfoManager);
        _selection.SetActive(false);

        if (!_normal.activeSelf && !_mys.activeSelf && !_box.activeSelf && !_card.activeSelf)
        {
            _normal.SetActive(true);
        }

        LotteryMode activeLotteryMode = GetActiveLotteryMode();
        SwitchLotteryMode(
            IsLotteryModeUnlocked(activeLotteryMode)
                ? activeLotteryMode
                : LotteryMode.Normal,
            playClick: false);
    }

    protected override void HideHandle()
    {
        PresentPendingRewards();
        base.HideHandle();

        _isLotteryInProgress = false;
        DOTween.Kill(this);
        StopBubbleIdleAnimations();
        StopMysIconIdleAnimations();
        RestoreAnimationState();
        PlayerInfoManager playerInfoManager = PlayerInfoManager.GetInstance();
        playerInfoManager.PlayerInfoChanged -= RefreshTimeCoins;
        playerInfoManager.TurnAdvanced -= RefreshMysteryWheelRewards;

        if (_normalButton != null)
        {
            _normalButton.interactable = true;
        }

        if (_normalFiveButton != null)
        {
            _normalFiveButton.interactable = true;
        }

        if (_mysButton != null)
        {
            _mysButton.interactable = true;
        }

        if (_mysFiveButton != null)
        {
            _mysFiveButton.interactable = true;
        }

        ResetBoxSelection();
        ClearMysteryWheelHighlights();
    }

    protected override void OnDestroy()
    {
        DOTween.Kill(this);
        CancelRewardPresentation();

        if (_hasRegisteredButtonListener)
        {
            _normalButton.onClick.RemoveListener(StartLottery);
            _normalFiveButton.onClick.RemoveListener(StartNormalFiveLottery);
            _mysButton.onClick.RemoveListener(StartMysteryWheelLottery);
            _mysFiveButton.onClick.RemoveListener(StartMysteryWheelFiveLottery);
            _btnChangeLottery.onClick.RemoveListener(OpenLotterySelection);
            _btnCloseChangeLottery.onClick.RemoveListener(CloseLotterySelection);
            _btnChangeNormal.onClick.RemoveListener(SwitchToNormalLottery);
            _btnChangeMys.onClick.RemoveListener(SwitchToMysteryWheelLottery);
            _btnChangeBox.onClick.RemoveListener(SwitchToBoxLottery);
            _btnChangeCard.onClick.RemoveListener(SwitchToCardLottery);
            if (_btnViewRewardPool != null)
            {
                _btnViewRewardPool.onClick.RemoveListener(OpenRewardPoolPanel);
            }

            _boxButton.onClick.RemoveListener(StartBoxLottery);
            _cardButton.onClick.RemoveListener(StartCardLottery);

            for (int i = 0; i < _boxLotteryItem.Length; i++)
            {
                _boxLotteryItem[i].Selected -= SelectBox;
            }
        }

        PlayerInfoManager playerInfoManager = PlayerInfoManager.GetInstance();
        playerInfoManager.PlayerInfoChanged -= RefreshTimeCoins;
        playerInfoManager.TurnAdvanced -= RefreshMysteryWheelRewards;
        base.OnDestroy();
    }

    public override string GetPanelName()
    {
        return GlobalDefine.LotteryView;
    }

    public bool TryGetSingleLotteryButton(out Button lotteryButton)
    {
        if (_normalButton != null && _normalButton.gameObject.activeInHierarchy)
        {
            lotteryButton = _normalButton;
            return true;
        }

        lotteryButton = null;
        Debug.LogError("LotteryView 未绑定开启一次按钮。", this);
        return false;
    }

    public bool TryGetLotteryPoolSwitchButton(out Button lotteryButton)
    {
        if (_btnChangeLottery != null && _btnChangeLottery.gameObject.activeInHierarchy)
        {
            lotteryButton = _btnChangeLottery;
            return true;
        }

        lotteryButton = null;
        Debug.LogError("LotteryView 未绑定切换奖池按钮。", this);
        return false;
    }

    public bool TryGetMysteryWheelPoolButton(out Button lotteryButton)
    {
        if (_btnChangeMys != null && _btnChangeMys.gameObject.activeInHierarchy)
        {
            lotteryButton = _btnChangeMys;
            return true;
        }

        lotteryButton = null;
        Debug.LogError("LotteryView 未绑定神秘转盘奖池按钮。", this);
        return false;
    }

    private void RegisterButtonListener()
    {
        if (_hasRegisteredButtonListener) return;

        _normalButton.onClick.AddListener(StartLottery);
        _normalFiveButton.onClick.AddListener(StartNormalFiveLottery);
        _mysButton.onClick.AddListener(StartMysteryWheelLottery);
        _mysFiveButton.onClick.AddListener(StartMysteryWheelFiveLottery);
        _btnChangeLottery.onClick.AddListener(OpenLotterySelection);
        _btnCloseChangeLottery.onClick.AddListener(CloseLotterySelection);
        _btnChangeNormal.onClick.AddListener(SwitchToNormalLottery);
        _btnChangeMys.onClick.AddListener(SwitchToMysteryWheelLottery);
        _btnChangeBox.onClick.AddListener(SwitchToBoxLottery);
        _btnChangeCard.onClick.AddListener(SwitchToCardLottery);
        if (_btnViewRewardPool != null)
        {
            UiButtonAudio.Bind(_btnViewRewardPool, OpenRewardPoolPanel);
        }

        _boxButton.onClick.AddListener(StartBoxLottery);
        _cardButton.onClick.AddListener(StartCardLottery);
        for (int i = 0; i < _boxLotteryItem.Length; i++)
        {
            _boxLotteryItem[i].Selected += SelectBox;
        }

        _hasRegisteredButtonListener = true;
    }

    private void StartLottery()
    {
        StartLottery(1);
    }

    private void StartNormalFiveLottery()
    {
        StartLottery(FiveDrawCount);
    }

    private void StartLottery(int drawCount)
    {
        UiButtonAudio.PlayClick();
        if (_isLotteryInProgress) return;

        PlayerInfoManager playerInfoManager = PlayerInfoManager.GetInstance();
        string drawKey = $"Lottery.Normal.{playerInfoManager.NormalLotteryDrawSerial}";
        int grandPrizeProgress = playerInfoManager.GetLotteryGrandPrizeProgress(LotteryPoolId);
        if (!TryDrawRewardsWithGrandPrize(
                LotteryPoolId,
                drawCount,
                drawKey,
                ref grandPrizeProgress,
                out List<CommonRewardItemData> rewards))
        {
            Debug.LogError($"抽奖奖励配置无效: [{LotteryPoolId}]", this);
            return;
        }

        if (!TrySpendLotteryCost(LotteryPoolId, drawCount))
        {
            return;
        }

        playerInfoManager.SetLotteryGrandPrizeProgress(LotteryPoolId, grandPrizeProgress);
        playerInfoManager.AdvanceNormalLotteryDrawSerial();

        MissionAPI.Broadcast(new MissionMessage(MissionEventType.NormalLottery));
        presentingRewardPanel = true;
        int? simulationCoinDisplayStart = ApplyRewards(rewards);
        presentingRewardPanel = false;
        PreserveSimulationCoinDisplay(simulationCoinDisplayStart);
        ScheduleRewardPresentation(
            rewards,
            LotteryDuration + LotteryRevealDuration + 0.01f,
            simulationCoinDisplayStart,
            LotteryPoolId);

        _isLotteryInProgress = true;
        _normalButton.interactable = false;
        _normalFiveButton.interactable = false;

        DOTween.Kill(this);
        StopBubbleIdleAnimations();
        PlayLotteryButtonClickAnimation();
        PlayLotteryBoxAnimation();
        PlayBubbleAnimations();
        PlayLotteryHapticFeedback();

        DOVirtual.DelayedCall(LotteryDuration, CompleteLottery)
            .SetUpdate(true)
            .SetTarget(this);
    }

    private void CompleteLottery()
    {
        if (!_isLotteryInProgress) return;

        DOTween.Kill(this);
        RestoreAnimationState();
        PlayLotteryRevealAnimation();

        DOVirtual.DelayedCall(LotteryRevealDuration, CompleteLotteryReward)
            .SetUpdate(true)
            .SetTarget(this);
    }

    private void CompleteLotteryReward()
    {
        if (!_isLotteryInProgress) return;

        _isLotteryInProgress = false;
        _normalButton.interactable = true;
        _normalFiveButton.interactable = true;
        _mysButton.interactable = true;
        _mysFiveButton.interactable = true;
        PlayIdleAnimationsForActiveMode();
    }

    private void OpenLotterySelection()
    {
        UiButtonAudio.PlayClick();
        if (!_isLotteryInProgress)
        {
            RefreshLotteryModeAvailability();
            _selection.SetActive(true);
        }
    }

    private void CloseLotterySelection()
    {
        UiButtonAudio.PlayClick();
        _selection.SetActive(false);
    }

    private void SwitchToNormalLottery()
    {
        SwitchLotteryMode(LotteryMode.Normal);
    }

    private void SwitchToMysteryWheelLottery()
    {
        SwitchLotteryMode(LotteryMode.MysteryWheel);
    }

    private void SwitchToBoxLottery()
    {
        SwitchLotteryMode(LotteryMode.Box);
    }

    private void SwitchToCardLottery()
    {
        SwitchLotteryMode(LotteryMode.Card);
    }

    private void OpenRewardPoolPanel()
    {
        if (!TryCreateCurrentRewardPoolPanelData(out CommonRewardPoolPanelData panelData))
        {
            Debug.LogError("无法构建当前奖池展示数据。", this);
            return;
        }

        UIManager.GetInstance().OpenPanel(
            GlobalDefine.CommonRewardPoolPanel,
            param: new OpenUIParam { data = panelData });
    }

    private bool TryCreateCurrentRewardPoolPanelData(out CommonRewardPoolPanelData panelData)
    {
        panelData = null;
        LotteryMode lotteryMode = GetActiveLotteryMode();
        int lotteryPoolId = GetLotteryPoolIdForMode(lotteryMode);
        bool applyGrow2TalentWeights = lotteryMode != LotteryMode.Box;
        return TryCreateWeightedRewardPoolPanelData(
            lotteryPoolId,
            applyGrow2TalentWeights,
            out panelData);
    }

    public static bool TryCreateWeightedRewardPoolPanelData(
        int lotteryPoolId,
        bool applyGrow2TalentWeights,
        out CommonRewardPoolPanelData panelData)
    {
        panelData = null;

        cfg.Lottery lotteryConfig = DataTableMananger.GetInstance().Tables.LotteryTable
            .GetOrDefault(lotteryPoolId);
        if (lotteryConfig == null || string.IsNullOrWhiteSpace(lotteryConfig.Rewards))
        {
            return false;
        }

        List<LotteryReward> rewards = ParseRewards(lotteryConfig.Rewards);
        if (rewards.Count == 0)
        {
            return false;
        }

        long totalWeight = 0;
        long[] adjustedWeights = new long[rewards.Count];
        Grow2TalentEffectSystem grow2Effects = Grow2TalentEffectSystem.GetInstance();
        for (int i = 0; i < rewards.Count; i++)
        {
            LotteryReward reward = rewards[i];
            adjustedWeights[i] = applyGrow2TalentWeights
                ? grow2Effects.GetLotteryRewardWeight(
                    reward.ItemId,
                    reward.ItemCount,
                    reward.Weight)
                : reward.Weight;
            totalWeight += adjustedWeights[i];
        }

        if (totalWeight <= 0)
        {
            return false;
        }

        bool hasGrandPrizeEntry = false;
        TryParseGrandPrize(
            lotteryConfig.GrandPrize,
            out int grandItemId,
            out int grandItemCount,
            out int _);

        List<CommonRewardPoolEntry> entries = new List<CommonRewardPoolEntry>(rewards.Count);
        for (int i = 0; i < rewards.Count; i++)
        {
            LotteryReward reward = rewards[i];
            double probabilityPercent = adjustedWeights[i] * 100.0 / totalWeight;
            bool isGrandPrize = grandItemId > 0 &&
                reward.ItemId == grandItemId &&
                reward.ItemCount == grandItemCount;
            if (isGrandPrize)
            {
                hasGrandPrizeEntry = true;
            }

            entries.Add(new CommonRewardPoolEntry(
                reward.ItemId,
                reward.ItemCount,
                probabilityPercent,
                isGrandPrize));
        }

        if (grandItemId > 0 && grandItemCount > 0 && !hasGrandPrizeEntry)
        {
            double grandPrizeProbabilityPercent = lotteryPoolId == LotteryPoolId
                ? GameProbability.Get(NormalLotteryGrandPrizeProbabilityId) * 100.0
                : 0;
            entries.Insert(0, new CommonRewardPoolEntry(
                grandItemId,
                grandItemCount,
                grandPrizeProbabilityPercent,
                isGrandPrize: true));
        }
        else
        {
            MoveGrandPrizeEntryToFront(entries);
        }

        panelData = new CommonRewardPoolPanelData(lotteryConfig.Name, entries);
        return true;
    }

    private static void MoveGrandPrizeEntryToFront(List<CommonRewardPoolEntry> entries)
    {
        for (int i = 0; i < entries.Count; i++)
        {
            if (!entries[i].IsGrandPrize)
            {
                continue;
            }

            if (i == 0)
            {
                return;
            }

            CommonRewardPoolEntry grandPrizeEntry = entries[i];
            entries.RemoveAt(i);
            entries.Insert(0, grandPrizeEntry);
            return;
        }
    }

    private static int GetLotteryPoolIdForMode(LotteryMode lotteryMode)
    {
        switch (lotteryMode)
        {
            case LotteryMode.MysteryWheel:
                return MysteryWheelPoolId;
            case LotteryMode.Box:
                return BoxLotteryPoolId;
            case LotteryMode.Card:
                return CardLotteryPoolId;
            default:
                return LotteryPoolId;
        }
    }

    private LotteryMode GetActiveLotteryMode()
    {
        if (_box.activeSelf)
        {
            return LotteryMode.Box;
        }

        if (_card.activeSelf)
        {
            return LotteryMode.Card;
        }

        return _mys.activeSelf ? LotteryMode.MysteryWheel : LotteryMode.Normal;
    }

    private void SwitchLotteryMode(LotteryMode lotteryMode, bool playClick = true)
    {
        if (playClick)
        {
            UiButtonAudio.PlayClick();
        }
        if (_isLotteryInProgress)
        {
            return;
        }

        if (!IsLotteryModeUnlocked(lotteryMode))
        {
            CommonTipView.Show("提升小屋满意度可解锁该高级抽奖");
            return;
        }

        PresentPendingRewards();
        DOTween.Kill(this);
        StopBubbleIdleAnimations();
        StopMysIconIdleAnimations();
        RestoreAnimationState();
        _normal.SetActive(lotteryMode == LotteryMode.Normal);
        _mys.SetActive(lotteryMode == LotteryMode.MysteryWheel);
        _box.SetActive(lotteryMode == LotteryMode.Box);
        _card.SetActive(lotteryMode == LotteryMode.Card);
        _selection.SetActive(false);

        if (lotteryMode == LotteryMode.MysteryWheel)
        {
            RefreshMysteryWheelRewards();
            PlayIdleAnimationsForActiveMode();
        }

        else if (lotteryMode == LotteryMode.Box)
        {
            RefreshBoxLotteryRewards();
        }
        else if (lotteryMode == LotteryMode.Card)
        {
            RefreshCardLottery();
        }
        else
        {
            PlayIdleAnimationsForActiveMode();
        }
    }

    private void RefreshLotteryModeAvailability()
    {
        _btnChangeNormal.interactable = true;
        _btnChangeMys.interactable = IsLotteryModeUnlocked(LotteryMode.MysteryWheel);
        _btnChangeBox.interactable = IsLotteryModeUnlocked(LotteryMode.Box);
        _btnChangeCard.interactable = IsLotteryModeUnlocked(LotteryMode.Card);
    }

    private static bool IsLotteryModeUnlocked(LotteryMode lotteryMode)
    {
        PlayerInfoManager playerInfoManager = PlayerInfoManager.GetInstance();
        switch (lotteryMode)
        {
            case LotteryMode.MysteryWheel:
                return playerInfoManager.HasUnlockedMysteryWheelLottery;
            case LotteryMode.Box:
                return playerInfoManager.HasUnlockedBoxLottery;
            case LotteryMode.Card:
                return playerInfoManager.HasUnlockedCardLottery;
            default:
                return true;
        }
    }

    private static bool IsScratchTicket(int itemId)
    {
        return itemId >= FirstScratchTicketItemId && itemId <= LastScratchTicketItemId;
    }

    private static int? ApplyReward(CommonRewardItemData reward)
    {
        PlayerInfoManager playerInfoManager = PlayerInfoManager.GetInstance();
        int? simulationCoinDisplayStart = reward.itemId == BasePropertyId.SimulationCoin
            ? playerInfoManager.SimulationCoins
            : null;
        switch (reward.itemId)
        {
            case BasePropertyId.SimulationCoin:
                playerInfoManager.AddSimulationCoins(reward.itemCount);
                break;
            case BasePropertyId.TimeCoin:
                playerInfoManager.AddTimeCoins(reward.itemCount);
                break;
            case BasePropertyId.Health:
                playerInfoManager.ChangeHealth(reward.itemCount);
                break;
            case BasePropertyId.WheelCoin:
                playerInfoManager.AddWheelCoins(reward.itemCount);
                break;
            case BasePropertyId.BoxCoin:
                playerInfoManager.AddBoxCoins(reward.itemCount);
                break;
            case BasePropertyId.CardCoin:
                playerInfoManager.AddCardCoins(reward.itemCount);
                break;
            default:
                if (presentingRewardPanel && IsScratchTicket(reward.itemId))
                {
                    MissionDialogueService.PrepareDeferredScratchGuide();
                }

                playerInfoManager.AddItem(reward.itemId, reward.itemCount);
                if (presentingRewardPanel && IsScratchTicket(reward.itemId))
                {
                    MissionDialogueService.CancelUnusedDeferredScratchGuide();
                }

                break;
        }

        return simulationCoinDisplayStart;
    }

    private static int? ApplyRewards(List<CommonRewardItemData> rewards)
    {
        int? simulationCoinDisplayStart = null;
        for (int i = 0; i < rewards.Count; i++)
        {
            int? rewardSimulationCoinDisplayStart = ApplyReward(rewards[i]);
            if (!simulationCoinDisplayStart.HasValue &&
                rewardSimulationCoinDisplayStart.HasValue)
            {
                simulationCoinDisplayStart = rewardSimulationCoinDisplayStart;
            }
        }

        return simulationCoinDisplayStart;
    }

    public static void GrantAndPresentReward(CommonRewardItemData reward)
    {
        if (reward == null)
        {
            Debug.LogError("无法发放空的抽奖奖励。");
            return;
        }

        presentingRewardPanel = true;
        int? simulationCoinDisplayStart = ApplyReward(reward);
        presentingRewardPanel = false;
        PreserveSimulationCoinDisplay(simulationCoinDisplayStart);
        PresentRewards(
            new List<CommonRewardItemData> { reward },
            simulationCoinDisplayStart);
    }

    public static void GrantRewards(List<CommonRewardItemData> rewards)
    {
        if (rewards == null || rewards.Count == 0)
        {
            Debug.LogError("无法发放空的奖励列表。");
            return;
        }

        for (int i = 0; i < rewards.Count; i++)
        {
            if (rewards[i] == null)
            {
                Debug.LogError("奖励列表包含空奖励。");
                return;
            }
        }

        ApplyRewards(rewards);
    }

    /// <summary>
    /// 将玩家当前持有的时间币数量显示在抽奖界面
    /// </summary>
    /// <param name="playerInfoManager">提供最新玩家数据的管理器</param>
    private void RefreshTimeCoins(PlayerInfoManager playerInfoManager)
    {
        _timeCoinText.text = $"{playerInfoManager.TimeCoins}";
        _wheelCoinText.text = $"{playerInfoManager.WheelCoins}";
        _boxCoinText.text = $"{playerInfoManager.GetConsumableCount(BoxCoinItemId)}";
        _cardCoinTest.text = $"{playerInfoManager.CardCoins}";
        RefreshLotteryModeAvailability();
        RefreshIdleAnimations(playerInfoManager);
    }

    private void RefreshBoxLotteryRewards()
    {
        if (_boxLotteryItem == null || _boxLotteryItem.Length != BoxRewardCount)
        {
            Debug.LogError($"时光秘匣必须配置 {BoxRewardCount} 个盒子。", this);
            _boxButton.interactable = false;
            return;
        }

        if (!TryDrawUniqueRewards(BoxLotteryPoolId, BoxRewardCount, out List<CommonRewardItemData> rewards))
        {
            Debug.LogError($"时光秘匣可用奖励少于 {BoxRewardCount} 个。", this);
            _boxButton.interactable = false;
            return;
        }

        _boxRewards.Clear();
        _boxRewards.AddRange(rewards);
        ResetBoxSelection();
    }

    private void SelectBox(BoxLotteryItem selectedBox)
    {
        if (_isLotteryInProgress || _boxRewards.Count != BoxRewardCount)
        {
            return;
        }

        for (int i = 0; i < _boxLotteryItem.Length; i++)
        {
            bool selected = _boxLotteryItem[i] == selectedBox;
            _boxLotteryItem[i].SetSelected(selected);
            if (selected)
            {
                _selectedBoxIndex = i;
            }
        }

        _boxButton.interactable = true;
        UiButtonAudio.PlayClick();
    }

    private void StartBoxLottery()
    {
        UiButtonAudio.PlayClick();
        if (_isLotteryInProgress || _selectedBoxIndex < 0 ||
            _selectedBoxIndex >= _boxRewards.Count)
        {
            return;
        }

        if (!TrySpendLotteryCost(BoxLotteryPoolId))
        {
            return;
        }

        CommonRewardItemData reward = _boxRewards[_selectedBoxIndex];
        presentingRewardPanel = true;
        int? simulationCoinDisplayStart = ApplyReward(reward);
        presentingRewardPanel = false;
        PreserveSimulationCoinDisplay(simulationCoinDisplayStart);
        ScheduleRewardPresentation(
            new List<CommonRewardItemData> { reward },
            BoxRevealDuration + 0.01f,
            simulationCoinDisplayStart);

        _isLotteryInProgress = true;
        _boxButton.interactable = false;

        _boxLotteryItem[_selectedBoxIndex].PlayDrawAnimation();
        GameManager.Audio.Vibrate();

        DOVirtual.DelayedCall(BoxRevealDuration, CompleteBoxLottery)
            .SetUpdate(true)
            .SetTarget(this);
    }

    private void CompleteBoxLottery()
    {
        if (!_isLotteryInProgress)
        {
            return;
        }

        _isLotteryInProgress = false;
        RefreshBoxLotteryRewards();
    }

    private void ResetBoxSelection()
    {
        _selectedBoxIndex = -1;
        if (_boxLotteryItem == null)
        {
            return;
        }

        for (int i = 0; i < _boxLotteryItem.Length; i++)
        {
            if (_boxLotteryItem[i] != null)
            {
                _boxLotteryItem[i].ResetPresentation();
                _boxLotteryItem[i].SetInteractable(true);
            }
        }

        if (_boxButton != null)
        {
            _boxButton.interactable = false;
        }
    }

    private void RefreshCardLottery()
        {
            if (_cardLotteryItems == null || _cardLotteryItems.Length != CardLotteryItemCount ||
                _cardLotteryRightAdditionItems == null ||
                _cardLotteryRightAdditionItems.Length != CardLotteryLineLength ||
                _cardLotteryBottomAdditionItems == null ||
                _cardLotteryBottomAdditionItems.Length != CardLotteryLineLength)
            {
                Debug.LogError("时光星阵卡牌或附加奖励栏配置不完整", this);
                _cardButton.interactable = false;
                return;
            }

            if (!TryLoadCardLotteryAdditionRewards())
            {
                _cardButton.interactable = false;
                return;
            }

            PlayerInfoManager playerInfoManager = PlayerInfoManager.GetInstance();
            for (int i = 0; i < _cardLotteryItems.Length; i++)
            {
                if (_cardLotteryItems[i] == null)
                {
                    Debug.LogError($"时光星阵第 {i + 1} 张卡牌未配置", this);
                    _cardButton.interactable = false;
                    return;
                }

                if (playerInfoManager.TryGetCardLotteryItemAt(i, out int itemId, out int amount))
                {
                    _cardLotteryItems[i].SetOpened(new CommonRewardItemData
                    {
                        itemId = itemId,
                        itemCount = amount
                    });
                }
                else
                {
                    _cardLotteryItems[i].SetUnopened();
                }
            }

            for (int i = 0; i < CardLotteryLineLength; i++)
            {
                if (_cardLotteryRightAdditionItems[i] == null ||
                    _cardLotteryBottomAdditionItems[i] == null)
                {
                    Debug.LogError($"时光星阵第 {i + 1} 个附加奖励栏未配置", this);
                    _cardButton.interactable = false;
                    return;
                }

                if (!TryGetCardLotteryAdditionReward(i, out CommonRewardItemData rightReward) ||
                    !TryGetCardLotteryAdditionReward(
                        CardLotteryLineLength + i,
                        out CommonRewardItemData bottomReward))
                {
                    _cardButton.interactable = false;
                    return;
                }

                _cardLotteryRightAdditionItems[i].SetData(
                    rightReward,
                    playerInfoManager.HasClaimedCardLotteryAdditionReward(i));
                _cardLotteryBottomAdditionItems[i].SetData(
                    bottomReward,
                    playerInfoManager.HasClaimedCardLotteryAdditionReward(
                        CardLotteryLineLength + i));
            }

            _cardButton.interactable = HasUnopenedCardLotteryItem();
        }

        private bool TryLoadCardLotteryAdditionRewards()
        {
            PlayerInfoManager playerInfoManager = PlayerInfoManager.GetInstance();
            if (!playerInfoManager.HasCardLotteryAdditionRewards(CardLotteryAdditionRewardCount))
            {
                cfg.Lottery lotteryConfig = DataTableMananger.GetInstance().Tables.LotteryTable
                    .GetOrDefault(CardLotteryPoolId);
                if (lotteryConfig == null ||
                    !TryParseAdditionRewards(
                        lotteryConfig.AdditionRewards,
                        out List<CommonRewardItemData> additionRewards) ||
                    additionRewards.Count != CardLotteryAdditionRewardCount)
                {
                    Debug.LogError($"时光星阵附加奖励配置无效: [{CardLotteryPoolId}]", this);
                    return false;
                }

                ShuffleCardLotteryAdditionRewards(additionRewards);
                playerInfoManager.SetCardLotteryAdditionRewards(additionRewards);
            }

            return true;
        }

        private static void ShuffleCardLotteryAdditionRewards(List<CommonRewardItemData> rewards)
        {
            for (int i = rewards.Count - 1; i > 0; i--)
            {
                int randomIndex = TurnRandom.Range(
                    $"Lottery.Card.AdditionShuffle.{i}",
                    0,
                    i + 1);
                CommonRewardItemData temporaryReward = rewards[i];
                rewards[i] = rewards[randomIndex];
                rewards[randomIndex] = temporaryReward;
            }
        }

        private bool TryGetCardLotteryAdditionReward(
            int index,
            out CommonRewardItemData reward)
        {
            reward = null;
            if (!PlayerInfoManager.GetInstance().TryGetCardLotteryAdditionRewardAt(
                    index,
                    out int itemId,
                    out int amount))
            {
                Debug.LogError($"时光星阵附加奖励不存在: [{index}]", this);
                return false;
            }

            reward = new CommonRewardItemData { itemId = itemId, itemCount = amount };
            return true;
        }

        private void StartCardLottery()
        {
            UiButtonAudio.PlayClick();
            if (_isLotteryInProgress || !TryGetRandomUnopenedCardIndex(out int cardIndex))
            {
                return;
            }

            if (!TryDrawReward(
                    CardLotteryPoolId,
                    $"Lottery.Card.{cardIndex}",
                    out CommonRewardItemData cardReward))
            {
                Debug.LogError($"时光星阵奖励配置无效: [{CardLotteryPoolId}]", this);
                return;
            }

            if (!TrySpendLotteryCost(CardLotteryPoolId) ||
                !PlayerInfoManager.GetInstance().TrySetCardLotteryItem(
                    cardIndex,
                    cardReward,
                    CardLotteryItemCount))
            {
                return;
            }

            List<CommonRewardItemData> rewards = new List<CommonRewardItemData> { cardReward };
            rewards.AddRange(ClaimCompletedCardLotteryAdditionRewards());
            presentingRewardPanel = true;
            int? simulationCoinDisplayStart = ApplyRewards(rewards);
            presentingRewardPanel = false;
            PreserveSimulationCoinDisplay(simulationCoinDisplayStart);
            ScheduleRewardPresentation(
                rewards,
                CardRevealDuration + 0.01f,
                simulationCoinDisplayStart);

            _isLotteryInProgress = true;
            _cardButton.interactable = false;
            _cardLotteryItems[cardIndex].PlayRevealAnimation(cardReward);
            GameManager.Audio.Vibrate();

            DOVirtual.DelayedCall(CardRevealDuration, CompleteCardLottery)
                .SetUpdate(true)
                .SetTarget(this);
        }

        private bool TryGetRandomUnopenedCardIndex(out int cardIndex)
        {
            List<int> unopenedIndices = new List<int>();
            PlayerInfoManager playerInfoManager = PlayerInfoManager.GetInstance();
            for (int i = 0; i < CardLotteryItemCount; i++)
            {
                if (!playerInfoManager.TryGetCardLotteryItemAt(i, out _, out _))
                {
                    unopenedIndices.Add(i);
                }
            }

            if (unopenedIndices.Count == 0)
            {
                cardIndex = -1;
                return false;
            }

            cardIndex = unopenedIndices[TurnRandom.Range(
                $"Lottery.Card.Select.{unopenedIndices.Count}",
                0,
                unopenedIndices.Count)];
            return true;
        }

        private List<CommonRewardItemData> ClaimCompletedCardLotteryAdditionRewards()
        {
            List<CommonRewardItemData> claimedRewards = new List<CommonRewardItemData>();
            for (int row = 0; row < CardLotteryLineLength; row++)
            {
                if (IsCardLotteryLineComplete(row, true))
                {
                    TryClaimCardLotteryAdditionReward(row, claimedRewards);
                }
            }

            for (int column = 0; column < CardLotteryLineLength; column++)
            {
                if (IsCardLotteryLineComplete(column, false))
                {
                    TryClaimCardLotteryAdditionReward(
                        CardLotteryLineLength + column,
                        claimedRewards);
                }
            }

            return claimedRewards;
        }

        private bool IsCardLotteryLineComplete(int lineIndex, bool isRow)
        {
            PlayerInfoManager playerInfoManager = PlayerInfoManager.GetInstance();
            for (int offset = 0; offset < CardLotteryLineLength; offset++)
            {
                int cardIndex = isRow
                    ? lineIndex * CardLotteryLineLength + offset
                    : offset * CardLotteryLineLength + lineIndex;
                if (!playerInfoManager.TryGetCardLotteryItemAt(cardIndex, out _, out _))
                {
                    return false;
                }
            }

            return true;
        }

        private void TryClaimCardLotteryAdditionReward(
            int additionIndex,
            List<CommonRewardItemData> claimedRewards)
        {
            if (PlayerInfoManager.GetInstance().TryClaimCardLotteryAdditionReward(
                    additionIndex,
                    out int itemId,
                    out int amount))
            {
                SetCardLotteryAdditionObtained(additionIndex);
                claimedRewards.Add(new CommonRewardItemData
                {
                    itemId = itemId,
                    itemCount = amount
                });
            }
        }

        private void SetCardLotteryAdditionObtained(int additionIndex)
        {
            if (additionIndex < CardLotteryLineLength)
            {
                _cardLotteryRightAdditionItems[additionIndex].SetObtained(true);
                return;
            }

            _cardLotteryBottomAdditionItems[additionIndex - CardLotteryLineLength]
                .SetObtained(true);
        }

        private bool HasUnopenedCardLotteryItem()
        {
            for (int i = 0; i < CardLotteryItemCount; i++)
            {
                if (!PlayerInfoManager.GetInstance().TryGetCardLotteryItemAt(i, out _, out _))
                {
                    return true;
                }
            }

            return false;
        }

        private void CompleteCardLottery()
        {
            if (!_isLotteryInProgress)
            {
                return;
            }

            _isLotteryInProgress = false;
            _cardButton.interactable = HasUnopenedCardLotteryItem();
        }

    public static bool TryDrawReward(
        int lotteryPoolId,
        string randomKey,
        out CommonRewardItemData reward)
    {
        reward = null;

        cfg.Lottery lotteryConfig = DataTableMananger.GetInstance().Tables.LotteryTable
            .GetOrDefault(lotteryPoolId);
        if (lotteryConfig == null)
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(lotteryConfig.Rewards))
        {
            return false;
        }

        List<LotteryReward> rewards = ParseRewards(lotteryConfig.Rewards);
        if (rewards.Count == 0)
        {
            return false;
        }

        long totalWeight = 0;
        long[] adjustedWeights = new long[rewards.Count];
        Grow2TalentEffectSystem grow2Effects = Grow2TalentEffectSystem.GetInstance();
        for (int i = 0; i < rewards.Count; i++)
        {
            adjustedWeights[i] = grow2Effects.GetLotteryRewardWeight(
                rewards[i].ItemId,
                rewards[i].ItemCount,
                rewards[i].Weight);
            totalWeight += adjustedWeights[i];
        }

        long randomValue = TurnRandom.Range(randomKey, totalWeight);
        long accumulatedWeight = 0;

        for (int i = 0; i < rewards.Count; i++)
        {
            LotteryReward lotteryReward = rewards[i];
            accumulatedWeight += adjustedWeights[i];

            if (randomValue < accumulatedWeight || i == rewards.Count - 1)
            {
                reward = new CommonRewardItemData
                {
                    itemId = lotteryReward.ItemId,
                    itemCount = lotteryReward.ItemCount
                };
                return true;
            }
        }

        return false;
    }

    public static bool TryCreateContainerLotteryOffer(
        int lotteryPoolId,
        string refreshKey,
        out ContainerLotteryOffer offer)
    {
        offer = default;
        if (string.IsNullOrWhiteSpace(refreshKey))
        {
            Debug.LogError("集装箱奖池刷新随机键不能为空。");
            return false;
        }

        cfg.Lottery lotteryConfig = DataTableMananger.GetInstance()
            .Tables
            .LotteryTable
            .GetOrDefault(lotteryPoolId);
        if (lotteryConfig == null ||
            lotteryConfig.MinRewardCount <= 0 ||
            lotteryConfig.MaxRewardCount < lotteryConfig.MinRewardCount ||
            lotteryConfig.MinPrice < 0 ||
            lotteryConfig.MaxPrice < lotteryConfig.MinPrice)
        {
            Debug.LogError($"集装箱奖池配置无效: [{lotteryPoolId}]。");
            return false;
        }

        int price = lotteryConfig.MinPrice == lotteryConfig.MaxPrice
            ? lotteryConfig.MinPrice
            : TurnRandom.Range(
                $"{refreshKey}.Price",
                lotteryConfig.MinPrice,
                lotteryConfig.MaxPrice + 1);
        int rewardCount = lotteryConfig.MinRewardCount == lotteryConfig.MaxRewardCount
            ? lotteryConfig.MinRewardCount
            : TurnRandom.Range(
                $"{refreshKey}.RewardCount",
                lotteryConfig.MinRewardCount,
                lotteryConfig.MaxRewardCount + 1);
        offer = new ContainerLotteryOffer(
            lotteryPoolId,
            price,
            rewardCount,
            lotteryConfig.Icon);
        return true;
    }

    private bool TryDrawRewards(
        int lotteryPoolId,
        int drawCount,
        string drawKey,
        out List<CommonRewardItemData> rewards)
    {
        rewards = new List<CommonRewardItemData>(drawCount);
        for (int i = 0; i < drawCount; i++)
        {
            if (!TryDrawReward(
                    lotteryPoolId,
                    $"{drawKey}.{i}",
                    out CommonRewardItemData reward))
            {
                rewards.Clear();
                return false;
            }

            rewards.Add(reward);
        }

        return true;
    }

    private bool TryDrawRewardsWithGrandPrize(
        int lotteryPoolId,
        int drawCount,
        string drawKey,
        ref int grandPrizeProgress,
        out List<CommonRewardItemData> rewards)
    {
        rewards = null;

        cfg.Lottery lotteryConfig = DataTableMananger.GetInstance().Tables.LotteryTable
            .GetOrDefault(lotteryPoolId);
        if (lotteryConfig == null)
        {
            return false;
        }

        if (!TryParseGrandPrize(
                lotteryConfig.GrandPrize,
                out int grandItemId,
                out int grandItemCount,
                out int pityCount))
        {
            return TryDrawRewards(lotteryPoolId, drawCount, drawKey, out rewards);
        }

        if (LotteryGrandPrizeTestDraw.IsEnabled && lotteryPoolId == LotteryPoolId)
        {
            return LotteryGrandPrizeTestDraw.TryBuildNormalPoolRewards(
                drawCount,
                drawKey,
                grandItemId,
                grandItemCount,
                ref grandPrizeProgress,
                (string rewardDrawKey, out CommonRewardItemData reward) =>
                    TryDrawReward(lotteryPoolId, rewardDrawKey, out reward),
                out rewards);
        }

        rewards = new List<CommonRewardItemData>(drawCount);
        for (int i = 0; i < drawCount; i++)
        {
            grandPrizeProgress++;
            CommonRewardItemData reward;
            if (grandPrizeProgress >= pityCount)
            {
                reward = new CommonRewardItemData
                {
                    itemId = grandItemId,
                    itemCount = grandItemCount
                };
                grandPrizeProgress = 0;
            }
            else if (lotteryPoolId == LotteryPoolId &&
                     TurnRandom.Chance(
                         $"{drawKey}.{i}.GrandPrize",
                         GameProbability.Get(NormalLotteryGrandPrizeProbabilityId)))
            {
                reward = new CommonRewardItemData
                {
                    itemId = grandItemId,
                    itemCount = grandItemCount
                };
                grandPrizeProgress = 0;
            }
            else if (!TryDrawReward(
                         lotteryPoolId,
                         $"{drawKey}.{i}",
                         out reward))
            {
                rewards.Clear();
                return false;
            }
            else if (IsGrandPrizeReward(reward, grandItemId, grandItemCount))
            {
                grandPrizeProgress = 0;
            }

            rewards.Add(reward);
        }

        return true;
    }

    private static bool TrySeparateGrandPrizeRewards(
        int lotteryPoolId,
        List<CommonRewardItemData> rewards,
        out List<CommonRewardItemData> grandPrizeRewards,
        out List<CommonRewardItemData> otherRewards)
    {
        grandPrizeRewards = new List<CommonRewardItemData>();
        otherRewards = new List<CommonRewardItemData>();
        if (rewards == null || rewards.Count == 0)
        {
            return false;
        }

        cfg.Lottery lotteryConfig = DataTableMananger.GetInstance().Tables.LotteryTable
            .GetOrDefault(lotteryPoolId);
        if (lotteryConfig == null ||
            !TryParseGrandPrize(
                lotteryConfig.GrandPrize,
                out int grandItemId,
                out int grandItemCount,
                out _))
        {
            return false;
        }

        for (int i = 0; i < rewards.Count; i++)
        {
            CommonRewardItemData reward = rewards[i];
            if (IsGrandPrizeReward(reward, grandItemId, grandItemCount))
            {
                grandPrizeRewards.Add(reward);
            }
            else
            {
                otherRewards.Add(reward);
            }
        }

        return grandPrizeRewards.Count > 0;
    }

    private static bool ContainsGrandPrizeReward(
        int lotteryPoolId,
        List<CommonRewardItemData> rewards)
    {
        if (rewards == null || rewards.Count == 0)
        {
            return false;
        }

        cfg.Lottery lotteryConfig = DataTableMananger.GetInstance().Tables.LotteryTable
            .GetOrDefault(lotteryPoolId);
        if (lotteryConfig == null ||
            !TryParseGrandPrize(
                lotteryConfig.GrandPrize,
                out int grandItemId,
                out int grandItemCount,
                out _))
        {
            return false;
        }

        for (int i = 0; i < rewards.Count; i++)
        {
            if (IsGrandPrizeReward(rewards[i], grandItemId, grandItemCount))
            {
                return true;
            }
        }

        return false;
    }

    private static bool TryParseGrandPrize(
        string grandPrizeConfig,
        out int itemId,
        out int itemCount,
        out int pityCount)
    {
        itemId = 0;
        itemCount = 0;
        pityCount = 0;
        if (string.IsNullOrWhiteSpace(grandPrizeConfig))
        {
            return false;
        }

        string[] values = grandPrizeConfig.Split(',');
        if (values.Length != 3 ||
            !int.TryParse(values[0], out itemId) ||
            !int.TryParse(values[1], out itemCount) ||
            !int.TryParse(values[2], out pityCount) ||
            itemId <= 0 || itemCount <= 0 || pityCount <= 0)
        {
            return false;
        }

        return true;
    }

    private static bool IsGrandPrizeReward(
        CommonRewardItemData reward,
        int grandItemId,
        int grandItemCount)
    {
        return reward != null &&
            reward.itemId == grandItemId &&
            reward.itemCount == grandItemCount;
    }

    private bool TryDrawUniqueRewards(
        int lotteryPoolId,
        int drawCount,
        out List<CommonRewardItemData> rewards)
    {
        rewards = new List<CommonRewardItemData>(drawCount);

        cfg.Lottery lotteryConfig = DataTableMananger.GetInstance().Tables.LotteryTable
            .GetOrDefault(lotteryPoolId);
        if (lotteryConfig == null)
        {
            return false;
        }

        List<LotteryReward> candidates = ParseRewards(lotteryConfig.Rewards);
        candidates.RemoveAll(reward => !HasRewardPresentation(reward.ItemId));
        if (candidates.Count < drawCount)
        {
            return false;
        }

        for (int i = 0; i < drawCount; i++)
        {
            long totalWeight = 0;
            for (int j = 0; j < candidates.Count; j++)
            {
                totalWeight += candidates[j].Weight;
            }

            long randomValue = TurnRandom.Range(
                $"Lottery.Box.{PlayerInfoManager.GetInstance().CurrentAge}." +
                $"{PlayerInfoManager.GetInstance().CurrentMonth}.{i}",
                totalWeight);
            long accumulatedWeight = 0;
            int selectedIndex = candidates.Count - 1;
            for (int j = 0; j < candidates.Count; j++)
            {
                accumulatedWeight += candidates[j].Weight;
                if (randomValue < accumulatedWeight)
                {
                    selectedIndex = j;
                    break;
                }
            }

            LotteryReward selectedReward = candidates[selectedIndex];
            rewards.Add(new CommonRewardItemData
            {
                itemId = selectedReward.ItemId,
                itemCount = selectedReward.ItemCount
            });
            candidates.RemoveAt(selectedIndex);
        }

        return true;
    }

    private bool TrySpendLotteryCost(int lotteryPoolId, int drawCount = 1)
    {
        if (drawCount <= 0)
        {
            Debug.LogError($"抽奖次数无效: [{drawCount}]", this);
            return false;
        }

        cfg.Lottery lotteryConfig = DataTableMananger.GetInstance().Tables.LotteryTable
            .GetOrDefault(lotteryPoolId);
        if (lotteryConfig == null || !TryParseCosts(lotteryConfig.UseCoin, out List<LotteryCost> costs))
        {
            Debug.LogError($"抽奖消耗配置无效: [{lotteryPoolId}]", this);
            return false;
        }

        PlayerInfoManager playerInfoManager = PlayerInfoManager.GetInstance();
        for (int i = 0; i < costs.Count; i++)
        {
            LotteryCost cost = costs[i];
            if (cost.Amount > int.MaxValue / drawCount)
            {
                Debug.LogError($"抽奖消耗数量溢出: [{cost.ItemId}], [{drawCount}]", this);
                return false;
            }

            int totalAmount = cost.Amount * drawCount;
            if (playerInfoManager.GetConsumableCount(cost.ItemId) < totalAmount)
            {
                CommonTipView.Show("抽奖币不足");
                GameManager.Audio.Play(AudioDefine.SFXClickFail);
                return false;
            }
        }

        for (int i = 0; i < costs.Count; i++)
        {
            LotteryCost cost = costs[i];
            int totalAmount = cost.Amount * drawCount;
            if (!playerInfoManager.TrySpendConsumable(cost.ItemId, totalAmount))
            {
                Debug.LogError($"抽奖消耗失败: [{cost.ItemId}], [{totalAmount}]", this);
                return false;
            }
        }

        return true;
    }

    private static bool TryParseCosts(string costConfig, out List<LotteryCost> costs)
    {
        costs = new List<LotteryCost>();
        if (string.IsNullOrWhiteSpace(costConfig))
        {
            return false;
        }

        Dictionary<int, int> costsByItemId = new Dictionary<int, int>();
        string[] entries = costConfig.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < entries.Length; i++)
        {
            string[] values = entries[i].Split(',');
            if (values.Length != 2 ||
                !int.TryParse(values[0], out int itemId) ||
                !int.TryParse(values[1], out int amount) ||
                itemId <= 0 || amount <= 0)
            {
                return false;
            }

            if (costsByItemId.TryGetValue(itemId, out int existingAmount))
            {
                if (existingAmount > int.MaxValue - amount)
                {
                    return false;
                }

                costsByItemId[itemId] = existingAmount + amount;
            }
            else
            {
                costsByItemId.Add(itemId, amount);
            }
        }

        foreach (KeyValuePair<int, int> entry in costsByItemId)
        {
            costs.Add(new LotteryCost(entry.Key, entry.Value));
        }

        return costs.Count > 0;
    }

    private static bool TryParseAdditionRewards(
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

    private static List<LotteryReward> ParseRewards(string rewardConfig)
    {
        List<LotteryReward> rewards = new List<LotteryReward>();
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

    private void RefreshMysteryWheelRewards()
    {
        if (_mysLotteryItems == null || _mysLotteryItems.Length != MysteryWheelRewardCount)
        {
            Debug.LogError($"神秘转盘必须配置 {MysteryWheelRewardCount} 个奖品格。", this);
            _mysButton.interactable = false;
            _mysFiveButton.interactable = false;
            return;
        }

        if (!TryLoadMonthlyMysteryWheelRewards())
        {
            _mysButton.interactable = false;
            _mysFiveButton.interactable = false;
            return;
        }

        for (int i = 0; i < _mysLotteryItems.Length; i++)
        {
            if (_mysLotteryItems[i] == null)
            {
                Debug.LogError($"神秘转盘第 {i + 1} 个奖品格未配置。", this);
                _mysButton.interactable = false;
                _mysFiveButton.interactable = false;
                return;
            }

            _mysLotteryItems[i].gameObject.SetActive(true);
            _mysLotteryItems[i].SetData(_mysteryWheelRewards[i]);
        }

        ClearMysteryWheelHighlights();
        _mysButton.interactable = true;
        _mysFiveButton.interactable = true;
    }

    private bool TryLoadMonthlyMysteryWheelRewards()
    {
        cfg.Lottery lotteryConfig = DataTableMananger.GetInstance().Tables.LotteryTable
            .GetOrDefault(MysteryWheelPoolId);
        if (lotteryConfig == null)
        {
            Debug.LogError($"神秘转盘配置不存在: [{MysteryWheelPoolId}]", this);
            return false;
        }

        List<LotteryReward> candidates = ParseRewards(lotteryConfig.Rewards);
        candidates.RemoveAll(reward => !HasRewardPresentation(reward.ItemId));
        if (candidates.Count < MysteryWheelRewardCount)
        {
            Debug.LogError($"神秘转盘可用奖励少于 {MysteryWheelRewardCount} 个。", this);
            return false;
        }

        PlayerInfoManager playerInfoManager = PlayerInfoManager.GetInstance();
        List<CommonRewardItemData> rewards = new List<CommonRewardItemData>(MysteryWheelRewardCount);
        if (playerInfoManager.HasMonthlyMysteryWheelRewards(MysteryWheelRewardCount))
        {
            for (int i = 0; i < MysteryWheelRewardCount; i++)
            {
                if (!playerInfoManager.TryGetMonthlyMysteryWheelRewardAt(
                        i, out int itemId, out int itemCount) ||
                    !HasRewardPresentation(itemId))
                {
                    rewards.Clear();
                    break;
                }

                rewards.Add(new CommonRewardItemData { itemId = itemId, itemCount = itemCount });
            }
        }

        if (rewards.Count != MysteryWheelRewardCount)
        {
            rewards = SelectMysteryWheelRewards(candidates);
            playerInfoManager.SetMonthlyMysteryWheelRewards(rewards);
        }

        _mysteryWheelRewards.Clear();
        _mysteryWheelRewards.AddRange(rewards);
        return true;
    }

    private static List<CommonRewardItemData> SelectMysteryWheelRewards(
        List<LotteryReward> candidates)
    {
        List<LotteryReward> pool = new List<LotteryReward>(candidates);
        List<CommonRewardItemData> selectedRewards =
            new List<CommonRewardItemData>(MysteryWheelRewardCount);
        for (int i = 0; i < MysteryWheelRewardCount; i++)
        {
            long totalWeight = 0;
            for (int j = 0; j < pool.Count; j++)
            {
                totalWeight += pool[j].Weight;
            }

            long randomValue = TurnRandom.Range(
                $"Lottery.MysteryWheel.{i}",
                totalWeight);
            long accumulatedWeight = 0;
            int selectedIndex = pool.Count - 1;
            for (int j = 0; j < pool.Count; j++)
            {
                accumulatedWeight += pool[j].Weight;
                if (randomValue < accumulatedWeight)
                {
                    selectedIndex = j;
                    break;
                }
            }

            LotteryReward selectedReward = pool[selectedIndex];
            selectedRewards.Add(new CommonRewardItemData
            {
                itemId = selectedReward.ItemId,
                itemCount = selectedReward.ItemCount
            });
            pool.RemoveAt(selectedIndex);
        }

        return selectedRewards;
    }

    private static bool HasRewardPresentation(int itemId)
    {
        cfg.Tables tables = DataTableMananger.GetInstance().Tables;
        return tables.BaseTable.GetOrDefault(itemId) != null ||
            tables.ItemTable.GetOrDefault(itemId) != null;
    }

    private void StartMysteryWheelLottery()
    {
        StartMysteryWheelLottery(1);
    }

    private void StartMysteryWheelFiveLottery()
    {
        StartMysteryWheelLottery(FiveDrawCount);
    }

    private void StartMysteryWheelLottery(int drawCount)
    {
        UiButtonAudio.PlayClick();
        if (_isLotteryInProgress || _mysteryWheelRewards.Count != MysteryWheelRewardCount)
        {
            return;
        }

        PlayerInfoManager playerInfoManager = PlayerInfoManager.GetInstance();
        List<CommonRewardItemData> rewards = new List<CommonRewardItemData>(drawCount);
        int selectedIndex = 0;
        for (int i = 0; i < drawCount; i++)
        {
            selectedIndex = TurnRandom.Range(
                $"Lottery.MysteryWheel.Draw.{playerInfoManager.MysteryWheelDrawSerial}.{i}",
                0,
                MysteryWheelRewardCount);
            rewards.Add(_mysteryWheelRewards[selectedIndex]);
        }

        if (!TrySpendLotteryCost(MysteryWheelPoolId, drawCount))
        {
            return;
        }

        playerInfoManager.AdvanceMysteryWheelDrawSerial();

        MissionAPI.Broadcast(new MissionMessage(MissionEventType.MysteryWheelLottery));
        presentingRewardPanel = true;
        int? simulationCoinDisplayStart = ApplyRewards(rewards);
        presentingRewardPanel = false;
        PreserveSimulationCoinDisplay(simulationCoinDisplayStart);
        if (drawCount > 1)
        {
            PresentRewards(rewards, simulationCoinDisplayStart);
            return;
        }

        ScheduleRewardPresentation(
            rewards,
            GetMysteryWheelAnimationDuration(selectedIndex) + MysteryWheelRevealDuration + 0.01f,
            simulationCoinDisplayStart);

        _isLotteryInProgress = true;
        _mysButton.interactable = false;
        _mysFiveButton.interactable = false;
        DOTween.Kill(this);
        StopMysIconIdleAnimations();
        ClearMysteryWheelHighlights();
        PlayMysteryWheelButtonClickAnimation();
        GameManager.Audio.Vibrate();

        PlayMysteryWheelAnimation(selectedIndex);
    }

    private void PlayMysteryWheelAnimation(int selectedIndex)
    {
        int stepCount = MysteryWheelMinimumSteps + selectedIndex + 1;
        Sequence sequence = DOTween.Sequence().SetUpdate(true).SetTarget(this);
        for (int i = 0; i < stepCount; i++)
        {
            int currentIndex = i % MysteryWheelRewardCount;
            int stepIndex = i;
            float progress = stepCount <= 1 ? 1f : (float)i / (stepCount - 1);
            float speedMultiplier = Mathf.Sin(progress * Mathf.PI);
            float interval = Mathf.Lerp(
                MysteryWheelSlowInterval,
                MysteryWheelFastInterval,
                speedMultiplier);

            sequence.AppendCallback(() =>
            {
                HighlightMysteryWheelItem(currentIndex);
                PlayMysteryWheelStepHaptic(stepIndex, stepCount);
            });
            sequence.AppendInterval(interval);
        }

        sequence.OnComplete(() => CompleteMysteryWheelLottery(selectedIndex));
    }

    private static float GetMysteryWheelAnimationDuration(int selectedIndex)
    {
        int stepCount = MysteryWheelMinimumSteps + selectedIndex + 1;
        float duration = 0f;
        for (int i = 0; i < stepCount; i++)
        {
            float progress = stepCount <= 1 ? 1f : (float)i / (stepCount - 1);
            float speedMultiplier = Mathf.Sin(progress * Mathf.PI);
            duration += Mathf.Lerp(
                MysteryWheelSlowInterval,
                MysteryWheelFastInterval,
                speedMultiplier);
        }

        return duration;
    }

    private void CompleteMysteryWheelLottery(int selectedIndex)
    {
        if (!_isLotteryInProgress)
        {
            return;
        }

        _mysLotteryItems[selectedIndex].PlayRewardRevealAnimation();
        GameManager.Audio.Vibrate();

        DOVirtual.DelayedCall(
                MysteryWheelRevealDuration,
                CompleteMysteryWheelReward)
            .SetUpdate(true)
            .SetTarget(this);
    }

    private void CompleteMysteryWheelReward()
    {
        if (!_isLotteryInProgress)
        {
            return;
        }

        _isLotteryInProgress = false;
        _mysButton.interactable = true;
        _mysFiveButton.interactable = true;
        PlayMysteryWheelIdleAnimation();
    }

    private void ScheduleRewardPresentation(
        List<CommonRewardItemData> rewards,
        float delay,
        int? simulationCoinDisplayStart,
        int grandPrizeSplitLotteryPoolId = 0)
    {
        CancelRewardPresentation();
        _pendingRewards = new List<CommonRewardItemData>(rewards);
        _pendingSimulationCoinDisplayStart = simulationCoinDisplayStart;
        _pendingGrandPrizeSplitLotteryPoolId = grandPrizeSplitLotteryPoolId;
        _rewardPresentationCoroutine = StartCoroutine(
            PresentRewardsAfterDelay(delay));
    }

    private IEnumerator PresentRewardsAfterDelay(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);

        _rewardPresentationCoroutine = null;
        PresentPendingRewards();
    }

    private void PresentPendingRewards()
    {
        if (_pendingRewards == null)
        {
            return;
        }

        List<CommonRewardItemData> rewards = _pendingRewards;
        int? simulationCoinDisplayStart = _pendingSimulationCoinDisplayStart;
        int grandPrizeSplitLotteryPoolId = _pendingGrandPrizeSplitLotteryPoolId;
        _pendingRewards = null;
        _pendingSimulationCoinDisplayStart = null;
        _pendingGrandPrizeSplitLotteryPoolId = 0;
        if (_rewardPresentationCoroutine != null)
        {
            StopCoroutine(_rewardPresentationCoroutine);
            _rewardPresentationCoroutine = null;
        }

        PresentRewards(rewards, simulationCoinDisplayStart, grandPrizeSplitLotteryPoolId);
    }

    private void CancelRewardPresentation()
    {
        if (_rewardPresentationCoroutine != null)
        {
            StopCoroutine(_rewardPresentationCoroutine);
            _rewardPresentationCoroutine = null;
        }

        _pendingRewards = null;
        _pendingSimulationCoinDisplayStart = null;
        _pendingGrandPrizeSplitLotteryPoolId = 0;
    }

    private static void PreserveSimulationCoinDisplay(int? simulationCoinDisplayStart)
    {
        if (!simulationCoinDisplayStart.HasValue)
        {
            return;
        }

        MainMenuView mainMenuView = UIManager.GetInstance()
            .GetOpeningPanel(GlobalDefine.MainMenuView) as MainMenuView;
        if (mainMenuView != null)
        {
            mainMenuView.SetSimulationCoinDisplay(simulationCoinDisplayStart.Value);
        }
    }

    private static void PresentRewards(
        List<CommonRewardItemData> rewards,
        int? simulationCoinDisplayStart = null,
        int grandPrizeSplitLotteryPoolId = 0)
    {
        if (grandPrizeSplitLotteryPoolId > 0 &&
            TrySeparateGrandPrizeRewards(
                grandPrizeSplitLotteryPoolId,
                rewards,
                out List<CommonRewardItemData> grandPrizeRewards,
                out List<CommonRewardItemData> otherRewards) &&
            grandPrizeRewards.Count > 0 &&
            otherRewards.Count > 0)
        {
            UIManager.GetInstance().QueueRewardPanel(new OpenUIParam
            {
                data = grandPrizeRewards,
                rewardsAlreadyGranted = true,
                isGrandPrizePresentation = true
            });
            UIManager.GetInstance().QueueRewardPanel(new OpenUIParam
            {
                data = otherRewards,
                rewardsAlreadyGranted = true,
                simulationCoinDisplayStart = simulationCoinDisplayStart
            });
            return;
        }

        bool isGrandPrizePresentation = grandPrizeSplitLotteryPoolId > 0 &&
            ContainsGrandPrizeReward(grandPrizeSplitLotteryPoolId, rewards);

        UIManager.GetInstance().QueueRewardPanel(new OpenUIParam
        {
            data = rewards,
            rewardsAlreadyGranted = true,
            simulationCoinDisplayStart = simulationCoinDisplayStart,
            isGrandPrizePresentation = isGrandPrizePresentation
        });
    }

    private void HighlightMysteryWheelItem(int selectedIndex)
    {
        for (int i = 0; i < _mysLotteryItems.Length; i++)
        {
            _mysLotteryItems[i].SetHighlighted(i == selectedIndex);
        }
    }

    private static void PlayMysteryWheelStepHaptic(int stepIndex, int stepCount)
    {
        bool isFinalThreeSteps = stepIndex >= stepCount - 3;
        if (stepIndex == 0 || isFinalThreeSteps || stepIndex % 4 == 0)
        {
            GameManager.Audio.Vibrate();
        }
    }

    private void ClearMysteryWheelHighlights()
    {
        if (_mysLotteryItems == null)
        {
            return;
        }

        for (int i = 0; i < _mysLotteryItems.Length; i++)
        {
            if (_mysLotteryItems[i] != null)
            {
                _mysLotteryItems[i].SetHighlighted(false);
            }
        }
    }

    private void CacheAnimationState()
    {
        if (_hasCachedAnimationState) return;

        _lotteryBoxScale = _lotteryBox.localScale;
        _lotteryButtonScale = _normalButton.transform.localScale;
        _mysButtonScale = _mysButton.transform.localScale;
        if (_mysIcon != null)
        {
            _mysIconScale = _mysIcon.localScale;
        }

        _lotteryBoxRotation = _lotteryBox.localEulerAngles.z;

        _bubblePositions = new Vector2[_bubbles.Length];
        _bubbleScales = new Vector3[_bubbles.Length];

        for (int i = 0; i < _bubbles.Length; i++)
        {
            _bubblePositions[i] = _bubbles[i].anchoredPosition;
            _bubbleScales[i] = _bubbles[i].localScale;
        }

        _hasCachedAnimationState = true;
    }

    private void PlayIdleAnimations()
    {
        if (_normal != null && !_normal.activeInHierarchy)
        {
            return;
        }

        if (HasLotteryCoins(LotteryPoolId))
        {
            PlayButtonIdleAnimation(_normalButton, _lotteryButtonScale);
        }

        EnsureLotteryBoxIdleAnimation();
        EnsureBubbleIdleAnimations();
    }

    private void PlayMysteryWheelIdleAnimation()
    {
        if (_mys == null || !_mys.activeInHierarchy || _mysButton == null)
        {
            return;
        }

        if (_mysButtonScale == Vector3.zero)
        {
            _mysButtonScale = _mysButton.transform.localScale;
        }

        _mysButton.transform.localScale = _mysButtonScale;
        if (HasLotteryCoins(MysteryWheelPoolId))
        {
            PlayButtonIdleAnimation(_mysButton, _mysButtonScale);
        }

        EnsureMysIconIdleAnimation();
    }

    private void PlayIdleAnimationsForActiveMode()
    {
        if (_normal != null && _normal.activeInHierarchy)
        {
            PlayIdleAnimations();
        }
        else if (_mys != null && _mys.activeInHierarchy)
        {
            PlayMysteryWheelIdleAnimation();
        }
    }

    private static bool HasLotteryCoins(int lotteryPoolId, int drawCount = 1)
    {
        if (drawCount <= 0)
        {
            return false;
        }

        cfg.Lottery lotteryConfig = DataTableMananger.GetInstance().Tables.LotteryTable
            .GetOrDefault(lotteryPoolId);
        if (lotteryConfig == null || !TryParseCosts(lotteryConfig.UseCoin, out List<LotteryCost> costs))
        {
            return false;
        }

        PlayerInfoManager playerInfoManager = PlayerInfoManager.GetInstance();
        for (int i = 0; i < costs.Count; i++)
        {
            if (costs[i].Amount > int.MaxValue / drawCount ||
                playerInfoManager.GetConsumableCount(costs[i].ItemId) < costs[i].Amount * drawCount)
            {
                return false;
            }
        }

        return true;
    }

    private void RefreshIdleAnimations(PlayerInfoManager playerInfoManager)
    {
        if (_isLotteryInProgress)
        {
            return;
        }

        RefreshButtonIdleAnimation(
            LotteryPoolId,
            _normal,
            _normalButton,
            _lotteryButtonScale);
        RefreshButtonIdleAnimation(
            MysteryWheelPoolId,
            _mys,
            _mysButton,
            _mysButtonScale);
        EnsureLotteryBoxIdleAnimation();
        EnsureBubbleIdleAnimations();
        EnsureMysIconIdleAnimation();
    }

    private void RefreshButtonIdleAnimation(
        int lotteryPoolId,
        GameObject lotteryMode,
        Button button,
        Vector3 originalScale)
    {
        if (lotteryMode == null || !lotteryMode.activeInHierarchy || button == null)
        {
            return;
        }

        bool shouldPlay = HasLotteryCoins(lotteryPoolId);
        bool isIdleAnimationPlaying = DOTween.IsTweening(button.transform, false);
        if (shouldPlay == isIdleAnimationPlaying)
        {
            return;
        }

        DOTween.Kill(button.transform);
        button.transform.localScale = originalScale;
        if (shouldPlay)
        {
            PlayButtonIdleAnimation(button, originalScale);
        }
    }

    private void EnsureLotteryBoxIdleAnimation()
    {
        if (_isLotteryInProgress ||
            _normal == null ||
            !_normal.activeInHierarchy ||
            _lotteryBox == null)
        {
            return;
        }

        if (DOTween.IsTweening(_lotteryBox, false))
        {
            return;
        }

        if (!_hasCachedAnimationState)
        {
            CacheAnimationState();
        }

        _lotteryBox.localScale = _lotteryBoxScale;
        _lotteryBox
            .DOScale(_lotteryBoxScale * LotteryBoxIdleScaleMultiplier, LotteryBoxIdleHalfCycleDuration)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true)
            .SetTarget(_lotteryBox);
    }

    private void EnsureBubbleIdleAnimations()
    {
        if (_isLotteryInProgress ||
            _bubbles == null ||
            _bubbles.Length == 0 ||
            _normal == null ||
            !_normal.activeInHierarchy)
        {
            return;
        }

        if (!_hasCachedAnimationState)
        {
            CacheAnimationState();
        }

        for (int i = 0; i < _bubbles.Length; i++)
        {
            RectTransform bubble = _bubbles[i];
            if (bubble == null || DOTween.IsTweening(bubble, false))
            {
                continue;
            }

            Vector2 basePosition = _bubblePositions[i];
            float amplitude = TurnRandom.Range($"Lottery.BubbleIdle.Amplitude.{i}", 4f, 16f);
            float halfCycleDuration = TurnRandom.Range($"Lottery.BubbleIdle.HalfCycle.{i}", 0.75f, 2.2f);
            float startDelay = TurnRandom.Range($"Lottery.BubbleIdle.Phase.{i}", 0f, 2.5f);
            Vector2 upperPosition = basePosition + new Vector2(0f, amplitude);

            bubble.anchoredPosition = basePosition;
            bubble.DOAnchorPos(upperPosition, halfCycleDuration)
                .SetEase(Ease.InOutSine)
                .SetLoops(-1, LoopType.Yoyo)
                .SetDelay(startDelay)
                .SetUpdate(true)
                .SetTarget(bubble);
        }
    }

    private void StopBubbleIdleAnimations()
    {
        if (_bubbles == null)
        {
            return;
        }

        for (int i = 0; i < _bubbles.Length; i++)
        {
            if (_bubbles[i] != null)
            {
                DOTween.Kill(_bubbles[i]);
            }
        }
    }

    private void EnsureMysIconIdleAnimation()
    {
        if (_isLotteryInProgress ||
            _mys == null ||
            !_mys.activeInHierarchy ||
            _mysIcon == null)
        {
            return;
        }

        if (DOTween.IsTweening(_mysIcon, false))
        {
            return;
        }

        if (!_hasCachedAnimationState)
        {
            CacheAnimationState();
        }

        _mysIcon.localScale = _mysIconScale;
        _mysIcon
            .DOScale(_mysIconScale * MysIconIdleScaleMultiplier, MysIconIdleHalfCycleDuration)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true)
            .SetTarget(_mysIcon);
    }

    private void StopMysIconIdleAnimations()
    {
        if (_mysIcon == null)
        {
            return;
        }

        DOTween.Kill(_mysIcon);
        if (_hasCachedAnimationState)
        {
            _mysIcon.localScale = _mysIconScale;
        }
    }

    private void PlayButtonIdleAnimation(Button button, Vector3 originalScale)
    {
        if (button == null)
        {
            return;
        }

        DOTween.Sequence()
            .Append(button.transform.DOScale(
                originalScale * IdleButtonScaleMultiplier,
                IdleButtonBreathDuration))
            .Append(button.transform.DOScale(originalScale, IdleButtonBreathDuration))
            .AppendInterval(IdleButtonInterval)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1)
            .SetUpdate(true)
            .SetTarget(this);
    }

    private void PlayLotteryBoxAnimation()
    {
        const float shakeAngle = 8f;
        const float animationDuration = 0.1f;

        DOTween.Sequence()
            .Append(_lotteryBox.DOScale(_lotteryBoxScale * 0.96f, animationDuration))
            .Append(_lotteryBox.DORotate(
                new Vector3(0f, 0f, _lotteryBoxRotation + shakeAngle), animationDuration))
            .Join(_lotteryBox.DOScale(_lotteryBoxScale * 1.04f, animationDuration))
            .Append(_lotteryBox.DORotate(
                new Vector3(0f, 0f, _lotteryBoxRotation - shakeAngle), animationDuration * 1.2f))
            .Join(_lotteryBox.DOScale(_lotteryBoxScale * 0.98f, animationDuration * 1.2f))
            .Append(_lotteryBox.DORotate(
                new Vector3(0f, 0f, _lotteryBoxRotation + shakeAngle), animationDuration * 0.9f))
            .Join(_lotteryBox.DOScale(_lotteryBoxScale * 1.06f, animationDuration * 0.9f))
            .Append(_lotteryBox.DORotate(
                new Vector3(0f, 0f, _lotteryBoxRotation - shakeAngle), animationDuration * 0.8f))
            .Join(_lotteryBox.DOScale(_lotteryBoxScale * 0.97f, animationDuration * 0.8f))
            .Append(_lotteryBox.DORotate(
                new Vector3(0f, 0f, _lotteryBoxRotation), animationDuration))
            .Join(_lotteryBox.DOScale(_lotteryBoxScale, animationDuration))
            .SetEase(Ease.InOutQuad)
            .SetUpdate(true)
            .SetTarget(this);
    }

    private void PlayBubbleAnimations()
    {
        for (int i = 0; i < _bubbles.Length; i++)
        {
            RectTransform bubble = _bubbles[i];
            Vector2 movement = (_bubblePositions[i] - (Vector2)_lotteryBox.anchoredPosition)
                .normalized * 16f;

            DOTween.Sequence()
                .AppendInterval(0.08f + i * 0.06f)
                .Append(bubble.DOAnchorPos(_bubblePositions[i] + movement, 0.16f))
                .Join(bubble.DOScale(_bubbleScales[i] * 1.12f, 0.16f))
                .Append(bubble.DOAnchorPos(_bubblePositions[i], 0.24f))
                .Join(bubble.DOScale(_bubbleScales[i], 0.24f))
                .SetEase(Ease.OutBack)
                .SetUpdate(true)
                .SetTarget(this);
        }
    }

    private void PlayLotteryButtonClickAnimation()
    {
        DOTween.Sequence()
            .Append(_normalButton.transform.DOScale(_lotteryButtonScale * 0.94f, 0.06f))
            .Append(_normalButton.transform.DOScale(_lotteryButtonScale * 1.06f, 0.1f))
            .Append(_normalButton.transform.DOScale(_lotteryButtonScale, 0.12f))
            .SetEase(Ease.OutBack)
            .SetUpdate(true)
            .SetTarget(this);
    }

    private void PlayMysteryWheelButtonClickAnimation()
    {
        DOTween.Sequence()
            .Append(_mysButton.transform.DOScale(_mysButtonScale * 0.94f, 0.06f))
            .Append(_mysButton.transform.DOScale(_mysButtonScale * 1.06f, 0.1f))
            .Append(_mysButton.transform.DOScale(_mysButtonScale, 0.12f))
            .SetEase(Ease.OutBack)
            .SetUpdate(true)
            .SetTarget(this);
    }

    private void PlayLotteryRevealAnimation()
    {
        GameManager.Audio.Vibrate();

        DOTween.Sequence()
            .Append(_lotteryBox.DOScale(_lotteryBoxScale * 0.9f, 0.08f))
            .Append(_lotteryBox.DOScale(_lotteryBoxScale * 1.15f, 0.18f).SetEase(Ease.OutBack))
            .Append(_lotteryBox.DOScale(_lotteryBoxScale, 0.12f))
            .SetUpdate(true)
            .SetTarget(this);
    }

    private void PlayLotteryHapticFeedback()
    {
        GameManager.Audio.Vibrate();

        DOVirtual.DelayedCall(0.26f, () => GameManager.Audio.Vibrate())
            .SetUpdate(true)
            .SetTarget(this);
        DOVirtual.DelayedCall(0.52f, () => GameManager.Audio.Vibrate())
            .SetUpdate(true)
            .SetTarget(this);
    }

    private void RestoreAnimationState()
    {
        if (!_hasCachedAnimationState) return;

        _lotteryBox.localRotation = Quaternion.Euler(0f, 0f, _lotteryBoxRotation);
        _lotteryBox.localScale = _lotteryBoxScale;
        _normalButton.transform.localScale = _lotteryButtonScale;
        _mysButton.transform.localScale = _mysButtonScale;
        if (_mysIcon != null && _hasCachedAnimationState)
        {
            _mysIcon.localScale = _mysIconScale;
        }

        for (int i = 0; i < _bubbles.Length; i++)
        {
            _bubbles[i].anchoredPosition = _bubblePositions[i];
            _bubbles[i].localScale = _bubbleScales[i];
        }
    }

    private enum LotteryMode
    {
        Normal,
        MysteryWheel,
        Box,
        Card
    }

    private readonly struct LotteryReward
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

    private readonly struct LotteryCost
    {
        public readonly int ItemId;
        public readonly int Amount;

        public LotteryCost(int itemId, int amount)
        {
            ItemId = itemId;
            Amount = amount;
        }
    }
}
