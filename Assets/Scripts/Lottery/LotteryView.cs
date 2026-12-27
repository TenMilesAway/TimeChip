using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;
using static SpecialLottery;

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

    [Header("特殊奖池进度")]
    [SerializeField] private Text _wheelPreview;
    [SerializeField] private Text _wheelProgress;
    [SerializeField] private Text _boxTip;
    [SerializeField] private Text _boxProgress;
    [SerializeField] private Text _boxHint;
    [SerializeField] private Text _starHint;
    [SerializeField] private Text _starProgress;
    [SerializeField] private Text _starAction;
    [SerializeField] private Text _modeHint;
    [SerializeField] private Text _starModeHint;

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
        new List<CommonRewardItemData>(WheelSize);
    private readonly List<CommonRewardItemData> _boxRewards =
        new List<CommonRewardItemData>(BoxCount);
    private int _selectedBoxIndex = -1;
    private int _selectedCardIndex = -1;
    private List<CommonRewardItemData> _wheelGold;
    private List<CommonRewardItemData> _boxTreasures;
    private bool _pendingSpecialPrize;
    private static bool presentingRewardPanel;

    private const int LotteryPoolId = 1;                    // 奖池 ID
    private const string NormalLotteryGrandPrizeProbabilityId = "Lottery.Normal.GrandPrize";
    private const int MysteryWheelPoolId = 2;               // 神秘转盘奖池 ID
    private const int BoxLotteryPoolId = 3;                 // 时光秘匣奖池 ID
    private const int CardLotteryPoolId = 4;                // 时光星阵奖池 ID
    private const int BoxCoinItemId = BasePropertyId.BoxCoin; // 秘匣币道具 ID
    private const int FiveDrawCount = 5;                    // 五连抽次数
    private const float LotteryDuration = 1f;               // 奖池抽奖间隔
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
    private const float BoxRevealDuration = 0.85f;          // 秘匣结果揭晓时长
    private const float CardRevealDuration = 0.48f;         // 星阵翻牌时长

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
        if (_lotteryBox != null) DOTween.Kill(_lotteryBox);
        StopBubbleIdleAnimations();
        StopMysIconIdleAnimations();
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

        for (int i = 0; i < _cardLotteryItems.Length; i++)
        {
            int index = i;
            _cardLotteryItems[i].Bind(() => SelectCard(index));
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
        if (_isLotteryInProgress) return;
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
        switch (GetActiveLotteryMode())
        {
            case LotteryMode.MysteryWheel:
                panelData = WheelPreview();
                break;
            case LotteryMode.Box:
                panelData = BoxPreview();
                break;
            case LotteryMode.Card:
                panelData = CardPreview();
                break;
            default:
                return TryCreateWeightedRewardPoolPanelData(LotteryPoolId, true, out panelData);
        }
        return panelData != null && panelData.Entries.Count > 0;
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
        rewards.RemoveAll(item => !IsUnlockedCurrency(item.ItemId));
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
            CommonTipView.Show(lotteryMode == LotteryMode.MysteryWheel
                ? "获得转盘币后解锁" : "去河边钓鱼，获得对应的抽奖币后解锁");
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
        PlayerInfoManager player = PlayerInfoManager.GetInstance();
        int caught = player.FishCatchCount;
        if (_btnChangeBox.interactable)
        {
            string wheel = _btnChangeMys.interactable ? $"转盘币 {player.WheelCoins} 枚" : "礼盒可得转盘币";
            _modeHint.text = $"{wheel}    秘匣币 {player.BoxCoins} 枚（再钓 {FishUntilBox(caught)} 条 +1）";
        }
        else
        {
            _modeHint.text = _btnChangeMys.interactable
                ? $"转盘币 {player.WheelCoins} 枚    每月轮换两格金奖" : "从时光礼盒获得转盘币，解锁神秘转盘";
        }

        _starModeHint.text = _btnChangeCard.interactable
            ? $"已点亮 {player.OpenedCardCount}/{CardCount} 格    星阵币 {player.CardCoins} 枚（再钓 {FishUntilStar(caught)} 条 +1）"
            : caught == 0 ? "钓到首条鱼得秘匣币，第 10 条得星阵币" :
                $"再钓 {FishUntilStar(caught)} 条鱼可获得星阵币";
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

    private static bool ShouldExcludeScratchTicketsFromDraw()
    {
        PlayerInfoManager playerInfo = PlayerInfoManager.GetInstance();
        return playerInfo != null && playerInfo.IsFirstTurn;
    }

    private static void RemoveScratchTicketRewards(List<LotteryReward> rewards)
    {
        if (rewards == null)
        {
            return;
        }

        for (int i = rewards.Count - 1; i >= 0; i--)
        {
            if (IsScratchTicket(rewards[i].ItemId))
            {
                rewards.RemoveAt(i);
            }
        }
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
        _boxButton.interactable = false;
        cfg.Lottery config = DataTableMananger.GetInstance().Tables.LotteryTable.GetOrDefault(BoxLotteryPoolId);
        if (_boxLotteryItem == null || _boxLotteryItem.Length != BoxCount ||
            !TryGetFeatured(config, out _boxTreasures))
        {
            Debug.LogError("时光秘匣需要六个盒子及有效的珍藏奖励", this);
            return;
        }

        PlayerInfoManager player = PlayerInfoManager.GetInstance();
        List<CommonRewardItemData> board = player.GetBoxLotteryRewards();
        if (!IsBoardValid(board, _boxTreasures, BoxCount, 1) ||
            player.IsBoxOpen(board.FindIndex(p => Matches(_boxTreasures, p))))
        {
            if (!TryBuildBoard(config, _boxTreasures, BoxCount, 1,
                $"Lottery.Box.{player.BoxLotteryRound}", applyLuck: true, out board))
            {
                Debug.LogError("时光秘匣可用奖品不足", this);
                return;
            }
            player.SetBoxLotteryRewards(board);
        }

        _boxRewards.Clear();
        _boxRewards.AddRange(board);
        _selectedBoxIndex = -1;
        int remaining = 0;
        for (int i = 0; i < BoxCount; i++)
        {
            if (player.IsBoxOpen(i))
            {
                _boxLotteryItem[i].ShowOpened(board[i]);
            }
            else
            {
                _boxLotteryItem[i].ResetPresentation();
                remaining++;
            }
        }

        CommonRewardItemData treasure = board.Find(p => Matches(_boxTreasures, p));
        _boxTip.text = $"本轮珍藏   <color=#B54A13>{LotteryPresentation.Name(treasure)}</color>";
        _boxProgress.text = $"第 {player.BoxLotteryRound + 1} 轮     剩余 {remaining} 匣     珍藏概率 " +
            $"<color=#AB4814>{100f / remaining:0.##}%</color>";
        _boxHint.text = remaining == 1 ? "最后一匣，必得珍藏！" : "任选一匣，找到珍藏后换新一轮";
    }

    private CommonRewardPoolPanelData BoxPreview()
    {
        // 只展示本轮剩余奖品，不按盒子位置泄露结果。
        var remaining = new List<CommonRewardItemData>();
        for (int i = 0; i < _boxRewards.Count; i++)
        {
            if (!PlayerInfoManager.GetInstance().IsBoxOpen(i)) remaining.Add(_boxRewards[i]);
        }

        remaining.Sort((a, b) => a.itemId.CompareTo(b.itemId));
        var entries = new List<CommonRewardPoolEntry>();
        foreach (CommonRewardItemData item in remaining)
        {
            double probability = 100.0 / remaining.Count;
            bool treasure = Matches(_boxTreasures, item);
            var entry = new CommonRewardPoolEntry(item.itemId, item.itemCount, probability,
                label: treasure ? $"珍藏 {probability:F2}%" : null);
            if (treasure) entries.Insert(0, entry);
            else entries.Add(entry);
        }
        return new CommonRewardPoolPanelData("剩余秘匣", entries);
    }

    private void SelectBox(BoxLotteryItem selectedBox)
    {
        if (_isLotteryInProgress || _boxRewards.Count != BoxCount) return;
        int index = Array.IndexOf(_boxLotteryItem, selectedBox);
        if (index < 0 || PlayerInfoManager.GetInstance().IsBoxOpen(index)) return;
        _selectedBoxIndex = index;
        for (int i = 0; i < BoxCount; i++)
        {
            _boxLotteryItem[i].SetSelected(i == index);
        }

        _boxHint.text = $"已选第 {index + 1} 匣，开启前可以重新选择";
        _boxButton.interactable = true;
    }

    private void StartBoxLottery()
    {
        UiButtonAudio.PlayClick();
        PlayerInfoManager player = PlayerInfoManager.GetInstance();
        int index = _selectedBoxIndex;
        if (!_box.activeInHierarchy || _isLotteryInProgress || index < 0 || index >= _boxRewards.Count ||
            player.IsBoxOpen(index) || !TrySpendLotteryCost(BoxLotteryPoolId)) return;

        _isLotteryInProgress = true;
        _boxButton.interactable = false;
        CommonRewardItemData reward = _boxRewards[index];
        bool treasure = Matches(_boxTreasures, reward);
        player.OpenBox(index, treasure);
        SettleSpecialDraw(new List<CommonRewardItemData> { reward }, treasure);
        GameManager.Audio.Vibrate();
        _boxLotteryItem[index].PlayDrawAnimation(reward);
        DOVirtual.DelayedCall(BoxRevealDuration, () =>
        {
            if (!_isLotteryInProgress) return;
            _isLotteryInProgress = false;
            RefreshBoxLotteryRewards();
            if (treasure) _boxHint.text = "珍藏已到手，新一轮秘匣已就位";
            PresentPendingRewards();
        }).SetUpdate(true).SetTarget(this);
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
            }
        }

        if (_boxButton != null)
        {
            _boxButton.interactable = false;
        }
    }

    private void RefreshCardLottery()
    {
        _cardButton.interactable = false;
        _selectedCardIndex = -1;
        PlayerInfoManager player = PlayerInfoManager.GetInstance();
        if (_cardLotteryItems.Length != CardCount || _cardLotteryRightAdditionItems.Length != Side ||
            _cardLotteryBottomAdditionItems.Length != Side)
        {
            Debug.LogError("时光星阵需要十六张卡和八个连线奖", this);
            return;
        }

        if (!player.HasCardLotteryAdditionRewards(LineCount))
        {
            cfg.Lottery config = DataTableMananger.GetInstance().Tables.LotteryTable.GetOrDefault(CardLotteryPoolId);
            if (!TryGetFeatured(config, out List<CommonRewardItemData> lines) || lines.Count != LineCount)
            {
                Debug.LogError("时光星阵连线奖配置无效", this);
                return;
            }

            Shuffle(lines, "Lottery.Card.Lines");
            player.SetCardLotteryAdditionRewards(lines);
            Launcher.Instance?.SaveCurrentGame();
        }

        for (int i = 0; i < CardCount; i++)
        {
            if (player.TryGetCardLotteryItemAt(i, out int itemId, out int amount))
            {
                _cardLotteryItems[i].SetOpened(new CommonRewardItemData { itemId = itemId, itemCount = amount });
            }
            else _cardLotteryItems[i].SetUnopened();
        }

        for (int i = 0; i < LineCount; i++)
        {
            if (!player.TryGetCardLotteryAdditionRewardAt(i, out int id, out int amount) ||
                !HasRewardPresentation(id))
            {
                Debug.LogError($"星阵第 {i + 1} 个连线奖无效", this);
                return;
            }

            GetLineItem(i).SetData(new CommonRewardItemData { itemId = id, itemCount = amount },
                player.HasClaimedCardLotteryAdditionReward(i));
        }

        // 兼容更新前已点亮全盘的存档。
        if (player.OpenedCardCount == CardCount &&
            GlobalInfoManager.GetInstance().TryCompleteStarAchievement() > 0)
        {
            Launcher.Instance?.SaveCurrentGame();
        }

        RefreshStarStatus();
    }

    private CardLotteryAdditionItem GetLineItem(int line)
    {
        return line < Side ? _cardLotteryRightAdditionItems[line] : _cardLotteryBottomAdditionItems[line - Side];
    }

    private void SelectCard(int index)
    {
        if (_isLotteryInProgress ||
            PlayerInfoManager.GetInstance().TryGetCardLotteryItemAt(index, out _, out _)) return;

        _selectedCardIndex = _selectedCardIndex == index ? -1 : index;
        RefreshStarStatus();
    }

    private void RefreshStarStatus()
    {
        PlayerInfoManager player = PlayerInfoManager.GetInstance();
        bool full = player.OpenedCardCount == CardCount;
        bool selected = _selectedCardIndex >= 0;
        for (int i = 0; i < CardCount; i++)
        {
            _cardLotteryItems[i].SetSelected(i == _selectedCardIndex);
        }

        int lines = 0;
        int ready = 0;
        for (int i = 0; i < LineCount; i++)
        {
            if (player.HasClaimedCardLotteryAdditionReward(i)) lines++;
            bool highlighted = selected &&
                (i == _selectedCardIndex / Side || i == Side + _selectedCardIndex % Side);
            GetLineItem(i).SetHighlighted(highlighted);
            if (!highlighted) continue;

            int missing = 0;
            for (int offset = 0; offset < Side; offset++)
            {
                if (!player.TryGetCardLotteryItemAt(CardOnLine(i, offset), out _, out _)) missing++;
            }
            if (missing == 1) ready++;
        }

        int points = FullBoardAchievement?.TimePoint ?? 0;
        _starProgress.text = $"已点亮\n<size=30>{player.OpenedCardCount}/{CardCount}</size>\n连线 {lines}/{LineCount}\n" +
            (full ? "满天星光" : $"全开 +{points} 点");
        _starAction.text = full ? "×1 兑换秘匣币" : selected ? "×1 点亮此格" : "×1 随机点亮";
        _starAction.fontSize = full ? 26 : 30;
        _starHint.text = full ? "星阵已点亮，可用 1 枚星阵币兑换 2 枚秘匣币" :
            ready == 2 ? "这一格可以同时连成两条线！" :
            ready == 1 ? "点亮这一格，即可领取连线奖！" :
            selected ? "已选中此格，再点一次取消" : "任选一格，横竖连线有奖，进度跨局保留";
        _cardButton.interactable = true;
    }

    private List<LotteryReward> GetRemainingStars()
    {
        cfg.Lottery config = DataTableMananger.GetInstance().Tables.LotteryTable.GetOrDefault(CardLotteryPoolId);
        return RemainingStars(config, PlayerInfoManager.GetInstance());
    }

    private CommonRewardPoolPanelData CardPreview()
    {
        PlayerInfoManager player = PlayerInfoManager.GetInstance();
        var entries = new List<CommonRewardPoolEntry>();
        if (player.OpenedCardCount < CardCount)
        {
            List<LotteryReward> prizes = GetRemainingStars();
            long[] weights = GetWeights(prizes, true);
            long total = Total(weights);
            for (int i = 0; i < prizes.Count; i++)
            {
                entries.Add(new CommonRewardPoolEntry(prizes[i].ItemId, prizes[i].ItemCount,
                    weights[i] * 100.0 / total));
            }
        }

        for (int i = 0; i < LineCount; i++)
        {
            if (!player.TryGetCardLotteryAdditionRewardAt(i, out int id, out int count)) continue;
            string line = i < Side ? $"第{i + 1}行" : $"第{i - Side + 1}列";
            if (player.HasClaimedCardLotteryAdditionReward(i)) line += " 已领";
            entries.Add(new CommonRewardPoolEntry(id, count, 0, label: line));
        }

        return new CommonRewardPoolPanelData("星阵与连线奖", entries);
    }

    private void StartCardLottery()
    {
        UiButtonAudio.PlayClick();
        if (!_card.activeInHierarchy || _isLotteryInProgress) return;
        PlayerInfoManager player = PlayerInfoManager.GetInstance();
        if (player.OpenedCardCount == CardCount)
        {
            if (UIManager.GetInstance().HasActiveOrQueuedRewardPanel ||
                !TrySpendLotteryCost(CardLotteryPoolId)) return;
            SettleSpecialDraw(new List<CommonRewardItemData>
            {
                new CommonRewardItemData { itemId = BasePropertyId.BoxCoin, itemCount = 2 }
            }, false);
            PresentPendingRewards();
            return;
        }

        int index = _selectedCardIndex;
        if (index < 0)
        {
            var unopened = new List<int>();
            for (int i = 0; i < CardCount; i++)
            {
                if (!player.TryGetCardLotteryItemAt(i, out _, out _)) unopened.Add(i);
            }

            index = unopened[TurnRandom.Range($"Lottery.Card.Select.{unopened.Count}", 0, unopened.Count)];
        }

        if (player.TryGetCardLotteryItemAt(index, out _, out _)) return;
        List<LotteryReward> prizes = GetRemainingStars();
        if (prizes.Count < CardCount - player.OpenedCardCount)
        {
            Debug.LogError("时光星阵剩余奖品不足", this);
            return;
        }

        int roll = Pick(GetWeights(prizes, true), $"Lottery.Card.{player.OpenedCardCount}.{index}");
        var prize = new CommonRewardItemData { itemId = prizes[roll].ItemId, itemCount = prizes[roll].ItemCount };
        if (!TrySpendLotteryCost(CardLotteryPoolId)) return;
        if (!player.TrySetCardLotteryItem(index, prize, CardCount))
        {
            player.AddCardCoins(1);
            return;
        }

        _isLotteryInProgress = true;
        _cardButton.interactable = false;
        var rewards = new List<CommonRewardItemData> { prize };
        var lines = new List<int>();
        for (int line = 0; line < LineCount; line++)
        {
            if (!player.TryClaimCardLotteryAdditionReward(line, out int id, out int amount)) continue;
            rewards.Add(new CommonRewardItemData { itemId = id, itemCount = amount });
            lines.Add(line);
        }

        int points = GlobalInfoManager.GetInstance().TryCompleteStarAchievement();
        SettleSpecialDraw(rewards, lines.Count > 0);
        _cardLotteryItems[index].PlayRevealAnimation(prize);
        GameManager.Audio.Vibrate();
        Sequence reveal = DOTween.Sequence().SetUpdate(true).SetTarget(this);
        reveal.AppendInterval(CardRevealDuration);
        if (lines.Count > 0)
        {
            reveal.AppendCallback(() =>
            {
                _starHint.text = points > 0 ? $"达成「满天星光」  时光点数 +{points}" :
                    lines.Count == 2 ? "双线点亮！获得两份连线奖" : "连线成功！获得额外奖励";
                foreach (int line in lines)
                {
                    GetLineItem(line).SetObtained(true);
                    for (int i = 0; i < Side; i++)
                    {
                        _cardLotteryItems[CardOnLine(line, i)].PlayLinePulse(i);
                    }
                }
                GameManager.Audio.Vibrate();
            });
            reveal.AppendInterval(0.7f);
        }
        reveal.OnComplete(() =>
        {
            _isLotteryInProgress = false;
            _selectedCardIndex = -1;
            RefreshStarStatus();
            if (points > 0) CommonTipView.Show($"达成「满天星光」，时光点数 +{points}");
            PresentPendingRewards();
        });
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
        rewards.RemoveAll(item => !IsUnlockedCurrency(item.ItemId));
        if (ShouldExcludeScratchTicketsFromDraw())
        {
            RemoveScratchTicketRewards(rewards);
        }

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

    private void RefreshMysteryWheelRewards()
    {
        if (!_mys.activeSelf || _isLotteryInProgress) return;
        if (_mysLotteryItems == null || _mysLotteryItems.Length != WheelSize ||
            !TryLoadMonthlyMysteryWheelRewards())
        {
            Debug.LogError("神秘转盘需要十二格奖品，其中两格为金奖", this);
            _mysButton.interactable = _mysFiveButton.interactable = false;
            return;
        }

        var names = new List<string>();
        for (int i = 0; i < WheelSize; i++)
        {
            CommonRewardItemData reward = _mysteryWheelRewards[i];
            bool gold = Matches(_wheelGold, reward);
            if (gold) names.Add(LotteryPresentation.Name(reward));
            _mysLotteryItems[i].gameObject.SetActive(true);
            _mysLotteryItems[i].SetData(reward, gold);
        }

        _wheelPreview.text = "本月金奖    " + string.Join("  /  ", names);
        RefreshWheelProgress();
        ClearMysteryWheelHighlights();
        _mysButton.interactable = _mysFiveButton.interactable = !_isLotteryInProgress;
    }

    private void RefreshWheelProgress()
    {
        PlayerInfoManager player = PlayerInfoManager.GetInstance();
        int misses = player.GetLotteryGrandPrizeProgress(MysteryWheelPoolId);
        _wheelProgress.text = misses >= Guarantee - 1
            ? "<color=#A64710>下一抽必得金奖</color>    本月两格随机出一份"
            : $"最多再转 <color=#B24911>{Guarantee - misses}</color> 次必得金奖    保底跨月保留";
    }

    private bool TryLoadMonthlyMysteryWheelRewards()
    {
        cfg.Lottery config = DataTableMananger.GetInstance().Tables.LotteryTable.GetOrDefault(MysteryWheelPoolId);
        if (!TryGetFeatured(config, out _wheelGold)) return false;
        PlayerInfoManager player = PlayerInfoManager.GetInstance();
        var board = new List<CommonRewardItemData>();
        if (player.HasMonthlyMysteryWheelRewards(WheelSize))
        {
            for (int i = 0; i < WheelSize; i++)
            {
                if (!player.TryGetMonthlyMysteryWheelRewardAt(i, out int id, out int count)) break;
                board.Add(new CommonRewardItemData { itemId = id, itemCount = count });
            }
        }

        if (!IsBoardValid(board, _wheelGold, WheelSize, GoldCount))
        {
            if (!TryBuildBoard(config, _wheelGold, WheelSize, GoldCount, "Lottery.Wheel", applyLuck: false, out board))
                return false;
            player.SetMonthlyMysteryWheelRewards(board);
        }

        _mysteryWheelRewards.Clear();
        _mysteryWheelRewards.AddRange(board);
        return true;
    }

    private CommonRewardPoolPanelData WheelPreview()
    {
        PlayerInfoManager player = PlayerInfoManager.GetInstance();
        int misses = player.GetLotteryGrandPrizeProgress(MysteryWheelPoolId);
        long[] weights = WheelWeights(_mysteryWheelRewards, _wheelGold, misses);
        long total = Total(weights);
        var entries = new List<CommonRewardPoolEntry>();
        for (int i = 0; i < weights.Length; i++)
        {
            if (weights[i] == 0) continue;
            CommonRewardItemData prize = _mysteryWheelRewards[i];
            double probability = 100.0 * weights[i] / total;
            bool gold = Matches(_wheelGold, prize);
            var entry = new CommonRewardPoolEntry(prize.itemId, prize.itemCount, probability,
                label: gold ? $"金奖 {probability:F2}%" : null);
            if (gold) entries.Insert(0, entry);
            else entries.Add(entry);
        }

        return new CommonRewardPoolPanelData("本次转盘概率", entries);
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
        if (!_mys.activeInHierarchy || _isLotteryInProgress || _mysteryWheelRewards.Count != WheelSize ||
            (drawCount != 1 && drawCount != FiveDrawCount)) return;

        PlayerInfoManager player = PlayerInfoManager.GetInstance();
        int misses = player.GetLotteryGrandPrizeProgress(MysteryWheelPoolId);
        var rewards = new List<CommonRewardItemData>(drawCount);
        int selectedIndex = 0;
        bool wonGold = false;
        // 单抽与五连使用相同序列。五连里每一抽都可能触发或重置保底。
        for (int i = 0; i < drawCount; i++)
        {
            int serial = player.MysteryWheelDrawSerial + i;
            long[] weights = WheelWeights(_mysteryWheelRewards, _wheelGold, misses);
            int index = Pick(weights, $"Lottery.Wheel.Draw.{serial}");
            CommonRewardItemData reward = _mysteryWheelRewards[index];
            rewards.Add(reward);
            bool gold = Matches(_wheelGold, reward);
            misses = gold ? 0 : misses + 1;
            if (!wonGold || gold) selectedIndex = index;
            wonGold |= gold;
        }

        if (!TrySpendLotteryCost(MysteryWheelPoolId, drawCount)) return;
        _isLotteryInProgress = true;
        _mysButton.interactable = _mysFiveButton.interactable = false;
        player.AdvanceMysteryWheelDrawSerial(drawCount);
        player.SetLotteryGrandPrizeProgress(MysteryWheelPoolId, misses);
        MissionAPI.Broadcast(new MissionMessage(MissionEventType.MysteryWheelLottery));
        DOTween.Kill(this);
        StopMysIconIdleAnimations();
        ClearMysteryWheelHighlights();
        PlayMysteryWheelButtonClickAnimation();
        GameManager.Audio.Vibrate();

        if (drawCount == FiveDrawCount)
        {
            // 五连同时展示全部落点，按实际奖品次数结算。
            for (int i = 0; i < WheelSize; i++)
            {
                if (rewards.Contains(_mysteryWheelRewards[i])) _mysLotteryItems[i].PlayRewardRevealAnimation();
            }
            _wheelProgress.text = $"五连抽中 {rewards.FindAll(p => Matches(_wheelGold, p)).Count} 份金奖";
            SettleSpecialDraw(rewards, wonGold);
            DOVirtual.DelayedCall(0.9f, CompleteMysteryWheelReward).SetUpdate(true).SetTarget(this);
            return;
        }

        SettleSpecialDraw(rewards, wonGold);
        PlayMysteryWheelAnimation(selectedIndex);
    }

    private void PlayMysteryWheelAnimation(int selectedIndex)
    {
        int stepCount = MysteryWheelMinimumSteps + selectedIndex + 1;
        Sequence sequence = DOTween.Sequence().SetUpdate(true).SetTarget(this);
        for (int i = 0; i < stepCount; i++)
        {
            int currentIndex = i % WheelSize;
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
        if (PlayerInfoManager.GetInstance().HasMonthlyMysteryWheelRewards(WheelSize))
            RefreshWheelProgress();
        else
            RefreshMysteryWheelRewards();
        PlayMysteryWheelIdleAnimation();
        PresentPendingRewards();
    }

    // 扣币、标记进度与发奖在演出前一起落盘。切页、跳过或读档都不会再次发奖。
    private void SettleSpecialDraw(List<CommonRewardItemData> rewards, bool special)
    {
        int? start;
        presentingRewardPanel = true;
        try
        {
            start = ApplyRewards(rewards);
        }
        finally
        {
            presentingRewardPanel = false;
        }

        Launcher.Instance?.SaveCurrentGame();
        PreserveSimulationCoinDisplay(start);
        _pendingSpecialPrize = special;
        _pendingRewards = rewards;
        _pendingSimulationCoinDisplayStart = start;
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

        bool special = _pendingSpecialPrize;
        _pendingSpecialPrize = false;
        PresentRewards(rewards, simulationCoinDisplayStart, grandPrizeSplitLotteryPoolId, special);
    }

    private void CancelRewardPresentation()
    {
        _pendingSpecialPrize = false;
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
        int grandPrizeSplitLotteryPoolId = 0,
        bool specialPrize = false)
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
            isGrandPrizePresentation = specialPrize || isGrandPrizePresentation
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
        DOTween.Kill(_lotteryBox);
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
