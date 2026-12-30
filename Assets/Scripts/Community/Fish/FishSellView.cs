using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class FishSellView : MonoBehaviour
{
    private const int SpecialPriceBonusMin = 30;
    private const int SpecialPriceBonusMax = 50;

    [SerializeField] private Button _btnClose;

    [Header("今日特价")]
    [SerializeField] private Text _txtTodaySpec;
    [SerializeField] private Text _txtOriPrice;
    [SerializeField] private Text _txtNowPrice;
    [SerializeField] private Image _imgIconTodaySpec;

    [Header("出售列表")]
    [SerializeField] private Transform _itemParent;

    [Header("下方信息统计")]
    [SerializeField] private Text _txtTypeNum;
    [SerializeField] private Text _txtNum;
    [SerializeField] private Text _txtAllCoin;
    [SerializeField] private Button _btnChooseAll;
    [SerializeField] private Button _btnClearAll;
    [SerializeField] private Button _btnSellAll;

    private readonly List<FishSellItem> _items = new List<FishSellItem>();
    private int _specialFishId;
    private int _specialBonus;
    private int _iconVersion;
    private bool _isSelling;
    private Action _onClose;

    private void Awake()
    {
        _btnClose.onClick.AddListener(OnClickClose);
        _btnChooseAll.onClick.AddListener(OnClickChooseAll);
        _btnClearAll.onClick.AddListener(OnClickClearAll);
        _btnSellAll.onClick.AddListener(OnClickSellAll);
    }

    private void OnDestroy()
    {
        if (_btnClose != null)
        {
            _btnClose.onClick.RemoveListener(OnClickClose);
        }

        if (_btnChooseAll != null)
        {
            _btnChooseAll.onClick.RemoveListener(OnClickChooseAll);
        }

        if (_btnClearAll != null)
        {
            _btnClearAll.onClick.RemoveListener(OnClickClearAll);
        }

        if (_btnSellAll != null)
        {
            _btnSellAll.onClick.RemoveListener(OnClickSellAll);
        }

        ReleaseItems();
    }

    public void Open(Action onClose)
    {
        _onClose = onClose;
        RefreshOffer();
        RebuildItems(keepSellCounts: false);
    }

    private void OnClickClose()
    {
        UiButtonAudio.PlayClick();
        _onClose?.Invoke();
    }

    private void OnClickChooseAll()
    {
        UiButtonAudio.PlayClick();
        for (int i = 0; i < _items.Count; i++)
        {
            if (!_items[i].gameObject.activeSelf)
            {
                continue;
            }

            int ownedCount = PlayerInfoManager.GetInstance().GetItemCount(_items[i].FishId);
            _items[i].SetSellCount(ownedCount);
        }
    }

    private void OnClickClearAll()
    {
        UiButtonAudio.PlayClick();
        for (int i = 0; i < _items.Count; i++)
        {
            _items[i].SetSellCount(0);
        }
    }

    private void OnClickSellAll()
    {
        if (_isSelling)
        {
            return;
        }

        int totalCount = 0;
        int totalCoin = 0;
        for (int i = 0; i < _items.Count; i++)
        {
            FishSellItem item = _items[i];
            if (!item.gameObject.activeSelf || item.SellCount <= 0)
            {
                continue;
            }

            totalCount += item.SellCount;
            totalCoin += item.SellCount * item.UnitPrice;
        }

        if (totalCount <= 0)
        {
            CommonTipView.Show("还没有选择要出售的鱼");
            return;
        }

        UiButtonAudio.PlayClick();
        PlayerInfoManager playerInfo = PlayerInfoManager.GetInstance();
        _isSelling = true;
        try
        {
            for (int i = 0; i < _items.Count; i++)
            {
                FishSellItem item = _items[i];
                if (!item.gameObject.activeSelf || item.SellCount <= 0)
                {
                    continue;
                }

                if (!playerInfo.TryConsumeItem(item.FishId, item.SellCount))
                {
                    CommonTipView.Show("出售失败，鱼的数量已经变化");
                    RebuildItems(keepSellCounts: false);
                    return;
                }
            }

            int simulationCoinDisplayStart = playerInfo.SimulationCoins;
            playerInfo.AddSimulationCoins(totalCoin);
            MissionAPI.Broadcast(new MissionMessage(MissionEventType.FishSale, totalCount));
            MainMenuView mainMenuView = UIManager.GetInstance()
                .GetOpeningPanel(GlobalDefine.MainMenuView) as MainMenuView;
            if (mainMenuView != null)
            {
                mainMenuView.SetSimulationCoinDisplay(simulationCoinDisplayStart);
            }

            UIManager.GetInstance().QueueRewardPanel(new OpenUIParam
            {
                data = new List<CommonRewardItemData>
                {
                    new CommonRewardItemData
                    {
                        itemId = BasePropertyId.SimulationCoin,
                        itemCount = totalCoin
                    }
                },
                rewardsAlreadyGranted = true,
                simulationCoinDisplayStart = simulationCoinDisplayStart
            });
            RebuildItems(keepSellCounts: false);
        }
        finally
        {
            _isSelling = false;
        }
    }

    private void RefreshOffer()
    {
        cfg.Tables tables = DataTableMananger.GetInstance().Tables;
        IReadOnlyList<cfg.Fish> fishConfigs = tables.FishTable.DataList;
        if (fishConfigs == null || fishConfigs.Count == 0)
        {
            _specialFishId = 0;
            _specialBonus = 0;
            _txtTodaySpec.text = string.Empty;
            _txtOriPrice.text = "0";
            _txtNowPrice.text = "0";
            _imgIconTodaySpec.sprite = null;
            return;
        }

        UnityEngine.Random.State previousState = UnityEngine.Random.state;
        UnityEngine.Random.InitState(PlayerInfoManager.GetInstance().TurnRandomSeed);
        cfg.Fish specialFish = fishConfigs[UnityEngine.Random.Range(0, fishConfigs.Count)];
        _specialBonus = UnityEngine.Random.Range(SpecialPriceBonusMin, SpecialPriceBonusMax + 1);
        UnityEngine.Random.state = previousState;

        _specialFishId = specialFish.Id;
        int basePrice = Grow2TalentEffectSystem.GetInstance().ApplyFishSalePrice(specialFish.Price);
        int currentPrice = basePrice + _specialBonus;
        _txtTodaySpec.text = specialFish.Name;
        _txtOriPrice.text = basePrice.ToString();
        _txtNowPrice.text = currentPrice.ToString();
        LoadSpecialIcon(specialFish.Icon);
    }

    private async void RebuildItems(bool keepSellCounts)
    {
        Dictionary<int, int> previousCounts = new Dictionary<int, int>();
        if (keepSellCounts)
        {
            for (int i = 0; i < _items.Count; i++)
            {
                previousCounts[_items[i].FishId] = _items[i].SellCount;
            }
        }

        cfg.Tables tables = DataTableMananger.GetInstance().Tables;
        PlayerInfoManager playerInfo = PlayerInfoManager.GetInstance();
        IReadOnlyList<cfg.Fish> fishConfigs = tables.FishTable.DataList;
        int visibleCount = 0;
        for (int i = 0; i < fishConfigs.Count; i++)
        {
            cfg.Fish fishConfig = fishConfigs[i];
            int ownedCount = playerInfo.GetItemCount(fishConfig.Id);
            if (ownedCount <= 0)
            {
                continue;
            }

            cfg.Item itemConfig = tables.ItemTable.GetOrDefault(fishConfig.Id);
            if (itemConfig == null)
            {
                continue;
            }

            FishSellItem sellItem = await GetItem(visibleCount);
            if (sellItem == null)
            {
                break;
            }

            int sellCount = 0;
            if (previousCounts.TryGetValue(fishConfig.Id, out int previousCount))
            {
                sellCount = previousCount;
            }

            bool isSpecial = fishConfig.Id == _specialFishId;
            int unitPrice = Grow2TalentEffectSystem.GetInstance().ApplyFishSalePrice(fishConfig.Price)
                + (isSpecial ? _specialBonus : 0);
            sellItem.gameObject.SetActive(true);
            sellItem.SetData(
                fishConfig,
                itemConfig,
                ownedCount,
                unitPrice,
                isSpecial,
                sellCount,
                RefreshSummary);
            visibleCount++;
        }

        for (int i = visibleCount; i < _items.Count; i++)
        {
            _items[i].gameObject.SetActive(false);
            _items[i].SetSellCount(0);
        }

        RefreshSummary();
    }

    private async System.Threading.Tasks.Task<FishSellItem> GetItem(int index)
    {
        if (index < _items.Count)
        {
            return _items[index];
        }

        GameObject itemObject = await UnityObjectPoolFactory.GetInstance()
            .GetItem<GameObject>(GlobalDefine.FishSellItem, GetInstanceID().ToString());
        if (itemObject == null)
        {
            Debug.LogError("收购条目预制体加载失败", this);
            return null;
        }

        itemObject.transform.SetParent(_itemParent, false);
        FishSellItem sellItem = itemObject.GetComponent<FishSellItem>();
        if (sellItem == null)
        {
            UnityObjectPoolFactory.GetInstance().PutItem(GlobalDefine.FishSellItem, itemObject);
            Debug.LogError("收购条目缺少 FishSellItem", this);
            return null;
        }

        _items.Add(sellItem);
        return sellItem;
    }

    private void RefreshSummary()
    {
        int typeCount = 0;
        int fishCount = 0;
        int coinCount = 0;
        for (int i = 0; i < _items.Count; i++)
        {
            FishSellItem item = _items[i];
            if (!item.gameObject.activeSelf || item.SellCount <= 0)
            {
                continue;
            }

            typeCount++;
            fishCount += item.SellCount;
            coinCount += item.SellCount * item.UnitPrice;
        }

        _txtTypeNum.text = typeCount.ToString();
        _txtNum.text = fishCount.ToString();
        _txtAllCoin.text = coinCount.ToString();
    }

    private async void LoadSpecialIcon(string iconPath)
    {
        _iconVersion++;
        int iconVersion = _iconVersion;
        _imgIconTodaySpec.sprite = null;
        if (string.IsNullOrEmpty(iconPath) || GameManager.Resource == null)
        {
            return;
        }

        Sprite icon = await GameManager.Resource.LoadResource<Sprite>(
            iconPath,
            GetInstanceID().ToString());
        if (iconVersion != _iconVersion || icon == null)
        {
            return;
        }

        _imgIconTodaySpec.sprite = icon;
    }

    private void ReleaseItems()
    {
        for (int i = 0; i < _items.Count; i++)
        {
            if (_items[i] != null)
            {
                UnityObjectPoolFactory.GetInstance().PutItem(
                    GlobalDefine.FishSellItem,
                    _items[i].gameObject);
            }
        }

        _items.Clear();
    }
}
