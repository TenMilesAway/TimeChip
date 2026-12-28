using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class KitchenOrderItem : MonoBehaviour
{
    [SerializeField] private Text _txtOrderName;
    [SerializeField] private Text _txtProgress;
    [SerializeField] private Image _imgAvatar;
    [SerializeField] private Image _imgFood;
    [SerializeField] private Button _btnRecipe;
    [SerializeField] private Button _btnComplete;
    [SerializeField] private Button _btnCompleteNowFood;
    [SerializeField] private GameObject _goCompleteNowFood;
    [SerializeField] private GameObject _goOrder;
    [SerializeField] private GameObject _goCompleted;
    [SerializeField] private Transform _transRewards;

    private readonly List<KitchenOrderReward> _rewardItems = new List<KitchenOrderReward>();
    private int _orderIndex = -1;
    private int _presentationVersion;
    private Action<int> _deliverHandler;
    private Action<int> _recipeHandler;
    private int _currentDish;
    private bool _canServe;
    private bool _isComplete;
    private PlayerKitchenOrder _shown;

    private void Awake()
    {
        _btnRecipe.onClick.AddListener(() =>
        {
            if (_currentDish > 0) _recipeHandler?.Invoke(_currentDish);
        });

        if (_btnCompleteNowFood != null)
        {
            UiButtonAudio.Bind(_btnCompleteNowFood, OnClickDeliverCurrentDish);
        }

        if (_btnComplete != null)
        {
            UiButtonAudio.Bind(_btnComplete, OnClickDeliverCurrentDish);
        }
    }

    private void OnDestroy()
    {
        if (_btnCompleteNowFood != null)
        {
            _btnCompleteNowFood.onClick.RemoveListener(OnClickDeliverCurrentDish);
        }

        if (_btnComplete != null)
        {
            _btnComplete.onClick.RemoveListener(OnClickDeliverCurrentDish);
        }

        ClearRewardItems();
    }

    public void Bind(int orderIndex, Action<int> deliverHandler, Action<int> recipeHandler)
    {
        _recipeHandler = recipeHandler;
        _txtOrderName.resizeTextMaxSize = _txtOrderName.fontSize;
        _txtOrderName.resizeTextMinSize = 14;
        _txtOrderName.resizeTextForBestFit = true;
        _orderIndex = orderIndex;
        _deliverHandler = deliverHandler;
    }

    public void SetData(PlayerKitchenOrder order, string resourceTag)
    {
        // 库存变化通常只影响能否交菜，同一张订单不用反复加载头像和礼物。
        if (order != null && _shown != null && _shown.orderTypeId == order.orderTypeId &&
            _shown.avatarIcon == order.avatarIcon && _shown.deliveredDishCount == order.deliveredDishCount &&
            _shown.rewardSimulationCoins == order.rewardSimulationCoins &&
            _shown.rewardGiftCount == order.rewardGiftCount && _shown.rewardGiftItemId == order.rewardGiftItemId &&
            _shown.RequiredDishCount == order.RequiredDishCount && _isComplete == order.isCompleted &&
            (order.isCompleted || (order.TryGetCurrentRequiredDish(out int dish) && dish == _currentDish)))
        {
            if (!_isComplete) UpdateAction(order);
            return;
        }
        _shown = order;
        _currentDish = 0;
        _presentationVersion++;
        int presentationVersion = _presentationVersion;
        if (order == null)
        {
            gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(true);
        cfg.KitchenOrder orderType = DataTableMananger.GetInstance().Tables.KitchenOrderTable
            .GetOrDefault(order.orderTypeId);

        bool completed = order.isCompleted;
        _isComplete = completed;
        _goOrder.SetActive(!completed);
        _goCompleted.SetActive(completed);

        if (completed)
        {
            _txtOrderName.text = orderType != null ? orderType.Name : "订单";
            _txtProgress.text = $"{order.RequiredDishCount} / {order.RequiredDishCount}";
            SetActionButtonsVisible(false, false);
            _imgFood.sprite = null;
            LoadAvatarAsync(order.avatarIcon, resourceTag, presentationVersion);
            RefreshRewardsAsync(order, resourceTag, presentationVersion);
            return;
        }

        if (!order.TryGetCurrentRequiredDish(out int requiredDishId))
        {
            gameObject.SetActive(false);
            return;
        }

        cfg.Item dishConfig = DataTableMananger.GetInstance().Tables.ItemTable
            .GetOrDefault(requiredDishId);
        _txtOrderName.text = dishConfig != null ? dishConfig.Name : $"菜品 {requiredDishId}";
        _txtProgress.text =
            $"第 {order.deliveredDishCount + 1} / {order.RequiredDishCount} 道";

        bool isLastDish = order.IsOnLastRequiredDish();
        SetActionButtonsVisible(!isLastDish, isLastDish);

        _currentDish = requiredDishId;
        UpdateAction(order);
        _imgFood.sprite = null;
        LoadAvatarAsync(order.avatarIcon, resourceTag, presentationVersion);
        if (dishConfig != null)
        {
            LoadDishIconAsync(dishConfig, resourceTag, presentationVersion);
        }

        RefreshRewardsAsync(order, resourceTag, presentationVersion);
    }

    private void UpdateAction(PlayerKitchenOrder order)
    {
        _canServe = KitchenDishMatchRules.GetPreferredConsumeItemId(
            _currentDish, PlayerInfoManager.GetInstance()) > 0;
        Button action = order.IsOnLastRequiredDish() ? _btnComplete : _btnCompleteNowFood;
        if (action == null) return;
        action.interactable = true;
        var caption = action.GetComponentInChildren<Text>(true);
        if (caption != null)
            caption.text = _canServe ? (order.IsOnLastRequiredDish() ? "交订单" : "上菜") : "去备菜";
        _txtProgress.color = _canServe ? new Color32(98, 255, 179, 255) : Color.white;
    }

    public void ClearPresentation()
    {
        _shown = null;
        _presentationVersion++;
        ClearRewardItems();
    }

    private void SetActionButtonsVisible(bool showNowFood, bool showComplete)
    {
        if (_goCompleteNowFood != null)
        {
            _goCompleteNowFood.SetActive(showNowFood);
        }
        else if (_btnCompleteNowFood != null)
        {
            _btnCompleteNowFood.gameObject.SetActive(showNowFood);
        }

        if (_btnComplete != null)
        {
            _btnComplete.gameObject.SetActive(showComplete);
        }
    }

    private void OnClickDeliverCurrentDish()
    {
        if (_orderIndex < 0)
        {
            return;
        }

        if (_isComplete || _currentDish <= 0) return;
        if (_canServe) _deliverHandler?.Invoke(_orderIndex);
        else _recipeHandler?.Invoke(_currentDish);
    }

    private async void LoadAvatarAsync(
        string avatarIcon,
        string resourceTag,
        int presentationVersion)
    {
        if (string.IsNullOrEmpty(avatarIcon))
        {
            return;
        }

        // 老存档把当月订单头像的完整图集地址保存在订单里。
        avatarIcon = avatarIcon.Replace("Assets/Art/Community/SpriteAtlas.spriteatlasv2[port_avatar_",
            "Assets/Art/Community/SpriteAtlas1.spriteatlasv2[port_avatar_");
        Sprite icon = await GameManager.Resource.LoadResource<Sprite>(avatarIcon, resourceTag);
        if (presentationVersion != _presentationVersion || icon == null)
        {
            if (icon == null)
            {
                Debug.LogError($"厨房订单头像加载失败: [{avatarIcon}]", this);
            }

            return;
        }

        _imgAvatar.sprite = icon;
        _imgAvatar.SetNativeSize();
        if (KitchenOrderUiScale.TryGetScaleMultiplier(
                KitchenOrderUiScale.AvatarScaleId,
                out float avatarScale))
        {
            KitchenOrderUiScale.ApplyIconScale(_imgAvatar.rectTransform, avatarScale);
        }
        else
        {
            Debug.LogError(
                $"厨房订单头像缩放配置不存在: [{KitchenOrderUiScale.AvatarScaleId}]",
                this);
        }
    }

    private async void LoadDishIconAsync(
        cfg.Item dishConfig,
        string resourceTag,
        int presentationVersion)
    {
        Sprite icon = await GameManager.Resource.LoadResource<Sprite>(
            dishConfig.Icon,
            resourceTag);
        if (presentationVersion != _presentationVersion || icon == null)
        {
            if (icon == null)
            {
                Debug.LogError(
                    $"厨房订单菜品图标加载失败: [{dishConfig.Id}], [{dishConfig.Icon}]",
                    this);
            }

            return;
        }

        _imgFood.sprite = icon;
        _imgFood.SetNativeSize();
        if (KitchenOrderUiScale.TryGetScaleMultiplier(
                KitchenOrderUiScale.DishScaleId,
                out float dishScale))
        {
            KitchenOrderUiScale.ApplyIconScale(_imgFood.rectTransform, dishScale);
        }
        else
        {
            Debug.LogError(
                $"厨房订单菜品缩放配置不存在: [{KitchenOrderUiScale.DishScaleId}]",
                this);
        }
    }

    private async void RefreshRewardsAsync(
        PlayerKitchenOrder order,
        string resourceTag,
        int presentationVersion)
    {
        ClearRewardItems();
        List<(int itemId, int count)> rewards = new List<(int, int)>(2);
        if (order.rewardSimulationCoins > 0)
        {
            rewards.Add((BasePropertyId.SimulationCoin, order.rewardSimulationCoins));
        }

        if (order.rewardGiftItemId > 0 && order.rewardGiftCount > 0)
        {
            rewards.Add((order.rewardGiftItemId, order.rewardGiftCount));
        }

        for (int i = 0; i < rewards.Count; i++)
        {
            (int itemId, int count) = rewards[i];
            GameObject rewardObject = await UnityObjectPoolFactory.GetInstance()
                .GetItem<GameObject>(GlobalDefine.KitchenOrderReward, resourceTag);
            if (presentationVersion != _presentationVersion)
            {
                UnityObjectPoolFactory.GetInstance().PutItem(
                    GlobalDefine.KitchenOrderReward,
                    rewardObject);
                return;
            }

            rewardObject.transform.SetParent(_transRewards, false);
            KitchenOrderReward rewardItem = rewardObject.GetComponent<KitchenOrderReward>();
            if (rewardItem == null ||
                !await rewardItem.SetDataAsync(itemId, count, resourceTag))
            {
                UnityObjectPoolFactory.GetInstance().PutItem(
                    GlobalDefine.KitchenOrderReward,
                    rewardObject);
                continue;
            }

            if (presentationVersion != _presentationVersion)
            {
                UnityObjectPoolFactory.GetInstance().PutItem(
                    GlobalDefine.KitchenOrderReward,
                    rewardObject);
                return;
            }

            _rewardItems.Add(rewardItem);
        }
    }

    private void ClearRewardItems()
    {
        for (int i = 0; i < _rewardItems.Count; i++)
        {
            KitchenOrderReward rewardItem = _rewardItems[i];
            if (rewardItem == null)
            {
                continue;
            }

            rewardItem.Clear();
            UnityObjectPoolFactory.GetInstance().PutItem(
                GlobalDefine.KitchenOrderReward,
                rewardItem.gameObject);
        }

        _rewardItems.Clear();
    }
}
