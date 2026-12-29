using System;
using RedSaw.MissionSystem;
using UnityEngine;
using UnityEngine.UI;

public class MissionItem : MonoBehaviour
{
    private const float ScaleDivisor = 10000f;

    [SerializeField] private Image _imgIcon;
    [SerializeField] private Text _txtTitle;
    [SerializeField] private Text _txtTime;       // 剩余期限，格式: "剩余期限：{0}个月"
    [SerializeField] private Text _txtDetail;
    [SerializeField] private Text _txtProgress;
    [SerializeField] private GameObject _memoryBadge;
    [SerializeField] private Text _txtMemoryPoints;
    [SerializeField] private Button _btnGet;
    [SerializeField] private Button _btnGo;
    [SerializeField] private Slider _sliderProgress;
    [SerializeField] private MissionRewardItem[] _rewardItems;

    private int _requestVersion;

    public void SetData(cfg.Mission missionConfig, Mission<MissionMessage> mission, Action claimAction)
    {
        _requestVersion++;
        gameObject.SetActive(false);
        // 剧情没有期限，较长的篇名可以用到右侧的日期位置。
        _txtTitle.horizontalOverflow = missionConfig.Message == StoryMissions.Message
            ? HorizontalWrapMode.Overflow : HorizontalWrapMode.Wrap;
        _txtTitle.text = missionConfig.Name;
        // 同一委托本局只记一次时光点数，再次接取时不显示额外奖励。
        int points = missionConfig.SettlementMemoryPoint;
        bool grantsPoints = points > 0 && !PlayerInfoManager.GetInstance().HasCompletedMission(missionConfig.Id);
        _memoryBadge.SetActive(grantsPoints);
        if (grantsPoints)
        {
            _txtMemoryPoints.text = $"结算 +{points}";
        }

        string missionDescription = MissionAPI.ResolveMissionDescription(missionConfig, mission.id);
        _txtDetail.text = missionDescription;

        MissionProgress[] progresses = mission.Progresses;
        int target = progresses.Length > 0
            ? Mathf.Max(1, progresses[0].targetCount)
            : Mathf.Max(1, int.TryParse(missionConfig.Target, out int value) ? value : 1);
        int current = progresses.Length == 0 ? 0 : Mathf.Clamp(progresses[0].currentCount, 0, target);
        if (MissionAPI.TryGetMissionTarget(
                mission.id,
                out int targetItemId,
                out int targetItemCount))
        {
            cfg.Item targetItem = DataTableMananger.GetInstance()
                .Tables
                .ItemTable
                .GetOrDefault(targetItemId);
            if (targetItem != null)
            {
                _txtDetail.text = string.Format(
                    missionDescription,
                    targetItem.Name,
                    targetItemCount);
            }
        }
        else if (missionConfig.Message == "FishCatch")
        {
            if (TryGetFishCatchSummary(
                    missionDescription,
                    missionConfig,
                    progresses,
                    out string description,
                    out int fishCurrent,
                    out int fishTarget))
            {
                _txtDetail.text = description;
                target = fishTarget;
                current = fishCurrent;
            }
            else
            {
                Debug.LogError($"鱼获任务目标配置无效: [{missionConfig.Id}]", this);
            }
        }

        _sliderProgress.minValue = 0f;
        _sliderProgress.maxValue = target;
        _sliderProgress.value = current;
        _txtProgress.text = $"{current} / {target}";

        _btnGet.onClick.RemoveAllListeners();
        _btnGet.interactable = mission.IsFinished;
        if (mission.IsFinished)
        {
            _btnGet.onClick.AddListener(() =>
            {
                UiButtonAudio.PlayClick();
                claimAction();
            });
        }

        if (_btnGo != null)
        {
            _btnGo.onClick.RemoveAllListeners();
            bool showGoButton = MissionGoActions.ShouldShowGoButton(missionConfig, mission);
            _btnGo.gameObject.SetActive(showGoButton);
            if (showGoButton)
            {
                _btnGo.onClick.AddListener(() => MissionGoActions.TryRunGoAction(missionConfig));
            }
        }

        if (_txtTime != null)
        {
            bool hasDeadline = MissionAPI.TryGetRemainingDeadlineMonths(mission.id, out int remainingMonths);
            _txtTime.gameObject.SetActive(hasDeadline);
            if (hasDeadline)
            {
                _txtTime.text = string.Format("<color=white>剩余期限：</color>{0}<color=white>个月</color>", remainingMonths);
            }
        }

        gameObject.SetActive(true);
        SetIconAsync(missionConfig, _requestVersion);
        SetRewardsAsync(missionConfig, _requestVersion);
    }

    public void Clear()
    {
        _requestVersion++;
        _imgIcon.sprite = null;
        _memoryBadge.SetActive(false);
        _btnGet.onClick.RemoveAllListeners();
        if (_btnGo != null)
        {
            _btnGo.onClick.RemoveAllListeners();
            _btnGo.gameObject.SetActive(false);
        }

        if (_txtTime != null)
        {
            _txtTime.text = string.Empty;
            _txtTime.gameObject.SetActive(false);
        }

        for (int i = 0; i < _rewardItems.Length; i++)
        {
            _rewardItems[i].Clear();
        }

        gameObject.SetActive(false);
    }

    public bool TryGetClaimButton(out Button claimButton)
    {
        if (_btnGet != null &&
            _btnGet.interactable &&
            _btnGet.gameObject.activeInHierarchy)
        {
            claimButton = _btnGet;
            return true;
        }

        claimButton = null;
        return false;
    }

    public bool TryGetGoButton(out Button goButton)
    {
        if (_btnGo != null &&
            _btnGo.gameObject.activeInHierarchy)
        {
            goButton = _btnGo;
            return true;
        }

        goButton = null;
        return false;
    }

    private async void SetIconAsync(cfg.Mission missionConfig, int requestVersion)
    {
        cfg.Item itemConfig = DataTableMananger.GetInstance().Tables.ItemTable.GetOrDefault(missionConfig.Icon);
        cfg.Scale scaleConfig = GetScale("missionIcon");
        if (itemConfig == null || scaleConfig == null)
        {
            _imgIcon.sprite = null;
            gameObject.SetActive(true);
            return;
        }

        string portrait = StoryMissions.Portrait(missionConfig);
        string iconPath = portrait == null ? itemConfig.Icon : DialogueView.NormalizeExpressionReference(portrait);
        Sprite icon = await GameManager.Resource.LoadResource<Sprite>(iconPath, GetInstanceID().ToString());
        if (requestVersion != _requestVersion)
        {
            return;
        }

        if (icon == null)
        {
            Debug.LogError($"任务图标加载失败: [{missionConfig.Id}], [{iconPath}]", this);
            gameObject.SetActive(true);
            return;
        }

        _imgIcon.sprite = icon;
        _imgIcon.SetNativeSize();
        float scale = portrait == null
            ? itemConfig.RewardScale / ScaleDivisor * (scaleConfig.ScaleValue / ScaleDivisor)
            : 120f / Mathf.Max(1f, Mathf.Max(_imgIcon.rectTransform.rect.width, _imgIcon.rectTransform.rect.height));
        _imgIcon.rectTransform.localScale = Vector3.one * scale;
        gameObject.SetActive(true);
    }

    private async void SetRewardsAsync(cfg.Mission missionConfig, int requestVersion)
    {
        for (int i = 0; i < _rewardItems.Length; i++)
        {
            _rewardItems[i].Clear();
        }

        cfg.Scale scaleConfig = GetScale("missionReward");
        if (scaleConfig == null || string.IsNullOrEmpty(missionConfig.Reward))
        {
            return;
        }

        if (!MissionRewardCommon.TryParseRewards(
                missionConfig.Reward,
                out System.Collections.Generic.List<CommonRewardItemData> rewards,
                out string errorMessage))
        {
            Debug.LogError($"任务奖励配置无效: [{missionConfig.Id}], {errorMessage}", this);
            return;
        }

        int slotIndex = 0;
        for (int i = 0; i < rewards.Count && slotIndex < _rewardItems.Length; i++)
        {
            CommonRewardItemData reward = rewards[i];
            cfg.Base baseConfig = DataTableMananger.GetInstance().Tables.BaseTable.GetOrDefault(reward.itemId);
            cfg.Item itemConfig = baseConfig == null
                ? DataTableMananger.GetInstance().Tables.ItemTable.GetOrDefault(reward.itemId)
                : null;
            if (baseConfig == null && itemConfig == null)
            {
                Debug.LogError($"任务奖励配置不存在: [{reward.itemId}]", this);
                continue;
            }

            Sprite icon = await GameManager.Resource.LoadResource<Sprite>(
                baseConfig == null ? itemConfig.Icon : baseConfig.Icon,
                GetInstanceID().ToString());
            if (requestVersion != _requestVersion)
            {
                return;
            }

            if (icon == null)
            {
                Debug.LogError($"任务奖励图标加载失败: [{reward.itemId}]", this);
                continue;
            }

            _rewardItems[slotIndex].SetData(
                reward.itemId,
                icon,
                Grow2TalentEffectSystem.GetInstance().GetMissionRewardCount(reward.itemId, reward.itemCount),
                ((baseConfig == null ? itemConfig.RewardScale : baseConfig.RewardScale) / ScaleDivisor) *
                (scaleConfig.ScaleValue / ScaleDivisor));
            slotIndex++;
        }
    }

    private static cfg.Scale GetScale(string scaleName)
    {
        System.Collections.Generic.IReadOnlyList<cfg.Scale> scales =
            DataTableMananger.GetInstance().Tables.ScaleTable.DataList;
        for (int i = 0; i < scales.Count; i++)
        {
            if (scales[i].Name == scaleName)
            {
                return scales[i];
            }
        }

        Debug.LogError($"缩放配置不存在: [{scaleName}]");
        return null;
    }

    private bool TryGetFishCatchSummary(
        string missionDescription,
        cfg.Mission missionConfig,
        MissionProgress[] progresses,
        out string description,
        out int current,
        out int target)
    {
        description = missionDescription;
        current = 0;
        target = 0;
        System.Text.StringBuilder targetText = new System.Text.StringBuilder();
        string[] entries = missionConfig.Target.Split(';');
        for (int i = 0; i < entries.Length; i++)
        {
            string[] values = entries[i].Split(',');
            if (values.Length != 2 ||
                !int.TryParse(values[0], out int itemId) ||
                !int.TryParse(values[1], out int count))
            {
                return false;
            }

            cfg.Item item = DataTableMananger.GetInstance()
                .Tables
                .ItemTable
                .GetOrDefault(itemId);
            if (item == null || item.InventoryType != 2 || count <= 0)
            {
                return false;
            }

            if (i > 0)
            {
                targetText.Append("、");
            }

            targetText.Append("<color=#00FFFA>");
            targetText.Append(item.Name);
            targetText.Append("</color>*<color=#00FFFA>");
            targetText.Append(count);
            targetText.Append("</color>");
            target += count;
            if (i < progresses.Length)
            {
                current += Mathf.Min(progresses[i].currentCount, count);
            }
        }

        if (target <= 0)
        {
            return false;
        }

        description = string.Format(missionDescription, targetText, target);
        return true;
    }
}
