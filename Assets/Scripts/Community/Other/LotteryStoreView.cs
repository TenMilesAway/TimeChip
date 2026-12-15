using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class LotteryStoreView : UIBasePanel
{
    private const int TicketCount = 5;
    private const int FirstTicketItemId = 8001;
    private const int FirstLotteryPoolId = 22;
    private const float DialogueDelaySeconds = 1f;
    private const float TypewriterSecondsPerChar = 0.05f;
    private const float MinimumScratchSeconds = 0.5f;

    private static readonly string[] OwnedDialogueLines =
    {
        "来张刮刮卡吧，开启今天的好运！",
        "你今天的运势看起来不错，来张？",
        "昨天有人在这刮出了一百万模拟币，命真好~"
    };

    private const string NoTicketDialogueLine = "你好像没有刮刮卡呢，去别处看看吧";

    private static readonly string[] ThanksDialogueLines =
    {
        "不要气馁，再来一张",
        "我有预感，下张一定中",
        "我就说应该选刚才那张"
    };
    private const string AnimReward = "LotteryAnim1";
    private const string AnimBigReward = "LotteryAnim2";

    [SerializeField] private Text _txtDialogue;              // 对话
    [SerializeField] private Text _txtThanksDialogue;        // 谢谢惠顾对话
    [SerializeField] private Text[] _txtTicketsHas;          // 格式："拥有：{0}"
    [SerializeField] private Button _btnCloseThanks;         // 关闭谢谢惠顾界面
    [SerializeField] private Button[] _btnTickets;           // 共 5 个, 0 ~ 4 分别对应 1 ~ 5 Level 的刮刮乐
    [SerializeField] private GameObject _goLotteryAnim;      // 刮奖时的动画
    [SerializeField] private GameObject _goLotteryThanks;    // 谢谢惠顾
    [SerializeField] private GameObject _goDialogue;         // 对话

    private Coroutine _dialogueCoroutine;
    private Coroutine _scratchCoroutine;
    private Tween _typewriterTween;
    private Tween _thanksTypewriterTween;
    private bool _isScratching;
    private int _scratchSerial;
    private int _dialogueSerial;
    private CommonRewardItemData _pendingReward;

    private void Awake()
    {
        if (_goLotteryAnim != null)
        {
            _goLotteryAnim.SetActive(false);
        }

        if (_goDialogue != null)
        {
            _goDialogue.SetActive(false);
        }

        if (_goLotteryThanks != null)
        {
            _goLotteryThanks.SetActive(false);
        }

        if (_btnCloseThanks != null)
        {
            _btnCloseThanks.onClick.AddListener(OnClickCloseThanks);
        }

        if (_btnTickets == null)
        {
            return;
        }

        for (int i = 0; i < _btnTickets.Length; i++)
        {
            int ticketIndex = i;
            Button ticketButton = _btnTickets[i];
            if (ticketButton == null)
            {
                continue;
            }

            ticketButton.onClick.AddListener(() => OnClickTicket(ticketIndex));
        }
    }

    protected override void ShowHandle()
    {
        base.ShowHandle();
        PlayerInfoManager.GetInstance().PlayerInfoChanged -= RefreshTickets;
        PlayerInfoManager.GetInstance().PlayerInfoChanged += RefreshTickets;
        RefreshTickets(PlayerInfoManager.GetInstance());
        MissionAPI.Broadcast(new MissionMessage(MissionEventType.LotteryStoreView));
        StartDialogue();
    }

    protected override void HideHandle()
    {
        PlayerInfoManager.GetInstance().PlayerInfoChanged -= RefreshTickets;
        StopDialogue();
        StopScratch(grantPendingReward: true);
        base.HideHandle();
    }

    protected override void OnDestroy()
    {
        if (_btnTickets != null)
        {
            for (int i = 0; i < _btnTickets.Length; i++)
            {
                if (_btnTickets[i] != null)
                {
                    _btnTickets[i].onClick.RemoveAllListeners();
                }
            }
        }

        if (_btnCloseThanks != null)
        {
            _btnCloseThanks.onClick.RemoveListener(OnClickCloseThanks);
        }

        PlayerInfoManager.GetInstance().PlayerInfoChanged -= RefreshTickets;
        StopDialogue();
        StopScratch(grantPendingReward: true);
        base.OnDestroy();
    }

    public override string GetPanelName()
    {
        return GlobalDefine.LotteryStoreView;
    }

    private void OnClickTicket(int ticketIndex)
    {
        if (_isScratching || ticketIndex < 0 || ticketIndex >= TicketCount)
        {
            return;
        }

        PlayerInfoManager playerInfoManager = PlayerInfoManager.GetInstance();
        int ticketItemId = FirstTicketItemId + ticketIndex;
        if (playerInfoManager.GetItemCount(ticketItemId) <= 0 ||
            !playerInfoManager.TryConsumeItem(ticketItemId))
        {
            RefreshTickets(playerInfoManager);
            return;
        }

        HideThanks();
        UiButtonAudio.PlayClick();
        int lotteryPoolId = FirstLotteryPoolId + ticketIndex;
        int grandPrizeProgress = playerInfoManager.GetLotteryGrandPrizeProgress(lotteryPoolId);
        _scratchSerial++;
        if (!TryScratch(
                lotteryPoolId,
                $"LotteryStore.{lotteryPoolId}.{_scratchSerial}",
                ref grandPrizeProgress,
                out CommonRewardItemData reward,
                out bool isGrandPrize))
        {
            playerInfoManager.AddItem(ticketItemId, 1);
            RefreshTickets(playerInfoManager);
            Debug.LogError($"刮刮乐奖池配置无效: [{lotteryPoolId}]", this);
            return;
        }

        playerInfoManager.SetLotteryGrandPrizeProgress(lotteryPoolId, grandPrizeProgress);
        _pendingReward = reward;
        _isScratching = true;
        RefreshTickets(playerInfoManager);
        _scratchCoroutine = StartCoroutine(PlayScratchAnimation(isGrandPrize));
    }

    private IEnumerator PlayScratchAnimation(bool isGrandPrize)
    {
        float duration = MinimumScratchSeconds;
        if (_goLotteryAnim != null)
        {
            _goLotteryAnim.SetActive(true);
            Animator animator = _goLotteryAnim.GetComponentInChildren<Animator>(true);
            if (animator != null)
            {
                string animationName = isGrandPrize ? AnimBigReward : AnimReward;
                animator.Play(animationName, 0, 0f);
                animator.Update(0f);
                AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
                if (stateInfo.length > 0f)
                {
                    duration = Mathf.Max(MinimumScratchSeconds, stateInfo.length);
                }
            }
        }

        yield return new WaitForSeconds(duration);
        _scratchCoroutine = null;
        FinishScratch();
    }

    private void FinishScratch()
    {
        if (_goLotteryAnim != null)
        {
            _goLotteryAnim.SetActive(false);
        }

        _isScratching = false;
        CommonRewardItemData reward = _pendingReward;
        _pendingReward = null;
        RefreshTickets(PlayerInfoManager.GetInstance());
        PresentScratchReward(reward);
    }

    private void StopScratch(bool grantPendingReward)
    {
        if (_scratchCoroutine != null)
        {
            StopCoroutine(_scratchCoroutine);
            _scratchCoroutine = null;
        }

        if (_goLotteryAnim != null)
        {
            _goLotteryAnim.SetActive(false);
        }

        _isScratching = false;
        CommonRewardItemData reward = _pendingReward;
        _pendingReward = null;
        if (grantPendingReward)
        {
            PresentScratchReward(reward);
        }
    }

    private void PresentScratchReward(CommonRewardItemData reward)
    {
        if (reward == null)
        {
            return;
        }

        if (reward.itemId <= 0)
        {
            ShowThanks();
            return;
        }

        LotteryView.GrantAndPresentReward(reward);
    }

    private void RefreshTickets(PlayerInfoManager playerInfoManager)
    {
        if (_txtTicketsHas == null || _btnTickets == null || playerInfoManager == null)
        {
            return;
        }

        int count = Mathf.Min(_txtTicketsHas.Length, _btnTickets.Length);
        for (int i = 0; i < count; i++)
        {
            int ownedCount = playerInfoManager.GetItemCount(FirstTicketItemId + i);
            bool owned = ownedCount > 0;
            if (_txtTicketsHas[i] != null)
            {
                _txtTicketsHas[i].gameObject.SetActive(owned);
                if (owned)
                {
                    _txtTicketsHas[i].text = string.Format("拥有：{0}", ownedCount);
                }
            }

            if (_btnTickets[i] != null)
            {
                _btnTickets[i].interactable = owned && !_isScratching;
            }
        }
    }

    private void StartDialogue()
    {
        StopDialogue();
        if (_goDialogue != null)
        {
            _goDialogue.SetActive(false);
        }

        _dialogueCoroutine = StartCoroutine(ShowDialogueAfterDelay());
    }

    private IEnumerator ShowDialogueAfterDelay()
    {
        yield return new WaitForSeconds(DialogueDelaySeconds);
        _dialogueCoroutine = null;
        if (_goDialogue != null)
        {
            _goDialogue.SetActive(true);
        }

        bool hasTicket = false;
        PlayerInfoManager playerInfoManager = PlayerInfoManager.GetInstance();
        for (int i = 0; i < TicketCount; i++)
        {
            if (playerInfoManager.GetItemCount(FirstTicketItemId + i) > 0)
            {
                hasTicket = true;
                break;
            }
        }

        string line = NoTicketDialogueLine;
        if (hasTicket)
        {
            int lineIndex = TurnRandom.Range(
                NextDialogueRandomKey("LotteryStore.Greeting"),
                0,
                OwnedDialogueLines.Length);
            line = OwnedDialogueLines[lineIndex];
        }

        PlayTypewriter(_txtDialogue, line, ref _typewriterTween);
    }

    private void ShowThanks()
    {
        if (_goLotteryThanks != null)
        {
            _goLotteryThanks.SetActive(true);
        }

        int lineIndex = TurnRandom.Range(
            NextDialogueRandomKey("LotteryStore.Thanks"),
            0,
            ThanksDialogueLines.Length);
        PlayTypewriter(_txtThanksDialogue, ThanksDialogueLines[lineIndex], ref _thanksTypewriterTween);
    }

    private string NextDialogueRandomKey(string keyPrefix)
    {
        _dialogueSerial++;
        return keyPrefix + "." + _dialogueSerial;
    }

    private void OnClickCloseThanks()
    {
        UiButtonAudio.PlayClick();
        HideThanks();
    }

    private void HideThanks()
    {
        if (_thanksTypewriterTween != null)
        {
            _thanksTypewriterTween.Kill();
            _thanksTypewriterTween = null;
        }

        if (_goLotteryThanks != null)
        {
            _goLotteryThanks.SetActive(false);
        }
    }

    private static void PlayTypewriter(Text dialogueText, string fullText, ref Tween typewriterTween)
    {
        if (typewriterTween != null)
        {
            typewriterTween.Kill();
            typewriterTween = null;
        }

        if (dialogueText == null)
        {
            return;
        }

        dialogueText.text = string.Empty;
        if (string.IsNullOrEmpty(fullText))
        {
            return;
        }

        int visibleCharacters = 0;
        Text targetText = dialogueText;
        float duration = Mathf.Max(TypewriterSecondsPerChar, TypewriterSecondsPerChar * fullText.Length);
        typewriterTween = DOTween
            .To(() => visibleCharacters, value =>
            {
                visibleCharacters = value;
                int length = Mathf.Clamp(value, 0, fullText.Length);
                targetText.text = fullText.Substring(0, length);
            }, fullText.Length, duration)
            .SetEase(Ease.Linear)
            .SetTarget(targetText);
    }

    private void StopDialogue()
    {
        if (_dialogueCoroutine != null)
        {
            StopCoroutine(_dialogueCoroutine);
            _dialogueCoroutine = null;
        }

        if (_typewriterTween != null)
        {
            _typewriterTween.Kill();
            _typewriterTween = null;
        }

        HideThanks();
    }

    private static bool TryScratch(
        int lotteryPoolId,
        string randomKey,
        ref int grandPrizeProgress,
        out CommonRewardItemData reward,
        out bool isGrandPrize)
    {
        reward = null;
        isGrandPrize = false;
        cfg.Lottery lotteryConfig = DataTableMananger.GetInstance()
            .Tables
            .LotteryTable
            .GetOrDefault(lotteryPoolId);
        if (lotteryConfig == null)
        {
            return false;
        }

        bool hasGrandPrize = TryParseGrandPrize(
            lotteryConfig.GrandPrize,
            out int grandItemId,
            out int grandItemCount,
            out int pityCount);
        if (hasGrandPrize)
        {
            grandPrizeProgress++;
            if (grandPrizeProgress >= pityCount)
            {
                reward = new CommonRewardItemData
                {
                    itemId = grandItemId,
                    itemCount = grandItemCount
                };
                grandPrizeProgress = 0;
                isGrandPrize = true;
                return true;
            }
        }

        if (!TryDrawSmallReward(lotteryConfig.Rewards, randomKey, out reward))
        {
            return false;
        }

        if (hasGrandPrize &&
            reward.itemId == grandItemId &&
            reward.itemCount == grandItemCount)
        {
            grandPrizeProgress = 0;
            isGrandPrize = true;
        }

        return true;
    }

    private static bool TryDrawSmallReward(
        string rewardConfig,
        string randomKey,
        out CommonRewardItemData reward)
    {
        reward = null;
        string[] rewardEntries = string.IsNullOrWhiteSpace(rewardConfig)
            ? System.Array.Empty<string>()
            : rewardConfig.Split('&');
        int totalWeight = 0;
        int[,] candidates = new int[rewardEntries.Length, 3];
        int candidateCount = 0;
        for (int i = 0; i < rewardEntries.Length; i++)
        {
            string[] values = rewardEntries[i].Split(',');
            if (values.Length != 3 ||
                !int.TryParse(values[0], out int itemId) ||
                !int.TryParse(values[1], out int itemCount) ||
                !int.TryParse(values[2], out int weight) ||
                itemId < 0 ||
                itemCount <= 0 ||
                weight <= 0)
            {
                continue;
            }

            candidates[candidateCount, 0] = itemId;
            candidates[candidateCount, 1] = itemCount;
            candidates[candidateCount, 2] = weight;
            candidateCount++;
            totalWeight += weight;
        }

        if (candidateCount == 0 || totalWeight <= 0)
        {
            return false;
        }

        int roll = TurnRandom.Range(randomKey, 0, totalWeight);
        int accumulatedWeight = 0;
        for (int i = 0; i < candidateCount; i++)
        {
            accumulatedWeight += candidates[i, 2];
            if (roll < accumulatedWeight || i == candidateCount - 1)
            {
                reward = new CommonRewardItemData
                {
                    itemId = candidates[i, 0],
                    itemCount = candidates[i, 1]
                };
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
        return values.Length == 3 &&
            int.TryParse(values[0], out itemId) &&
            int.TryParse(values[1], out itemCount) &&
            int.TryParse(values[2], out pityCount) &&
            itemId > 0 &&
            itemCount > 0 &&
            pityCount > 0;
    }
}
