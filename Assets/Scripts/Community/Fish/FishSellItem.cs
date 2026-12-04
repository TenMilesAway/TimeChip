using System;
using UnityEngine;
using UnityEngine.UI;

public class FishSellItem : MonoBehaviour
{
    private static readonly Color RareLevelColor = new Color(0.2f, 0.6f, 1f);
    private static readonly Color EpicLevelColor = new Color(0.7f, 0.3f, 1f);
    private static readonly Color LegendaryLevelColor = new Color(1f, 0.75f, 0.1f);
    private static readonly Color MythicLevelColor = new Color(1f, 0.25f, 0.25f);

    [SerializeField] private Text _txtName;
    [SerializeField] private Text _txtType;
    [SerializeField] private Text _txtNum;
    [SerializeField] private Text _txtSinglePrice;
    [SerializeField] private Text _txtSellNum;
    [SerializeField] private Text _txtSellPrice;
    [SerializeField] private Image _imgIcon;
    [SerializeField] private Button _btnLeft;
    [SerializeField] private Button _btnRight;
    [SerializeField] private GameObject _goSpec;

    private int _ownedCount;
    private int _sellCount;
    private int _unitPrice;
    private int _presentationVersion;
    private Action _onSellCountChanged;

    private void Awake()
    {
        _btnLeft.onClick.AddListener(OnClickLeft);
        _btnRight.onClick.AddListener(OnClickRight);
    }

    private void OnDestroy()
    {
        if (_btnLeft != null)
        {
            _btnLeft.onClick.RemoveListener(OnClickLeft);
        }

        if (_btnRight != null)
        {
            _btnRight.onClick.RemoveListener(OnClickRight);
        }
    }

    public int FishId { get; private set; }

    public int SellCount { get { return _sellCount; } }

    public int UnitPrice { get { return _unitPrice; } }

    public void SetData(
        cfg.Fish fishConfig,
        cfg.Item itemConfig,
        int ownedCount,
        int unitPrice,
        bool isSpecial,
        int sellCount,
        Action onSellCountChanged)
    {
        _presentationVersion++;
        FishId = fishConfig.Id;
        _ownedCount = Mathf.Max(0, ownedCount);
        _unitPrice = Mathf.Max(0, unitPrice);
        _sellCount = Mathf.Clamp(sellCount, 0, _ownedCount);
        _onSellCountChanged = onSellCountChanged;
        _txtName.text = fishConfig.Name;
        _txtNum.text = $"× {_ownedCount}";
        _txtSinglePrice.text = _unitPrice.ToString();
        SetQuality(itemConfig.Level);
        _goSpec.SetActive(isSpecial);
        RefreshSellTexts();
        LoadIcon(itemConfig.Icon, _presentationVersion);
    }

    public void SetSellCount(int sellCount)
    {
        int nextCount = Mathf.Clamp(sellCount, 0, _ownedCount);
        if (nextCount == _sellCount)
        {
            RefreshSellTexts();
            return;
        }

        _sellCount = nextCount;
        RefreshSellTexts();
        _onSellCountChanged?.Invoke();
    }

    private void OnClickLeft()
    {
        if (_sellCount <= 0)
        {
            return;
        }

        UiButtonAudio.PlayClick();
        SetSellCount(_sellCount - 1);
    }

    private void OnClickRight()
    {
        if (_sellCount >= _ownedCount)
        {
            return;
        }

        UiButtonAudio.PlayClick();
        SetSellCount(_sellCount + 1);
    }

    private void RefreshSellTexts()
    {
        _txtSellNum.text = _sellCount.ToString();
        _txtSellPrice.text = (_sellCount * _unitPrice).ToString();
        _btnLeft.interactable = _sellCount > 0;
        _btnRight.interactable = _sellCount < _ownedCount;
    }

    private async void LoadIcon(string iconPath, int presentationVersion)
    {
        _imgIcon.sprite = null;
        if (string.IsNullOrEmpty(iconPath) || GameManager.Resource == null)
        {
            return;
        }

        Sprite icon = await GameManager.Resource.LoadResource<Sprite>(
            iconPath,
            GetInstanceID().ToString());
        if (presentationVersion != _presentationVersion || icon == null)
        {
            return;
        }

        _imgIcon.sprite = icon;
    }

    private void SetQuality(int rarity)
    {
        switch (rarity)
        {
            case 2:
                _txtType.text = "稀有";
                _txtType.color = RareLevelColor;
                break;
            case 3:
                _txtType.text = "史诗";
                _txtType.color = EpicLevelColor;
                break;
            case 4:
                _txtType.text = "传说";
                _txtType.color = LegendaryLevelColor;
                break;
            case 5:
                _txtType.text = "神话";
                _txtType.color = MythicLevelColor;
                break;
            default:
                _txtType.text = "普通";
                _txtType.color = Color.white;
                break;
        }
    }
}
