using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class FishCollectItem : MonoBehaviour
{
    private const string MedalAtlasPrefix =
        "Assets/Art/Community/SpriteAtlas1.spriteatlasv2[";
    private const string BronzeMedalPath = MedalAtlasPrefix + "fish_rank_medal_bronze_128]";
    private const string SilverMedalPath = MedalAtlasPrefix + "fish_rank_medal_silver_128]";
    private const string GoldMedalPath = MedalAtlasPrefix + "fish_rank_medal_gold_128]";
    private const string PerfectMedalPath = MedalAtlasPrefix + "fish_rank_medal_purple_gold_128]";

    private static readonly Color RareLevelColor = new Color(0.2f, 0.6f, 1f);
    private static readonly Color EpicLevelColor = new Color(0.7f, 0.3f, 1f);
    private static readonly Color LegendaryLevelColor = new Color(1f, 0.75f, 0.1f);
    private static readonly Color MythicLevelColor = new Color(1f, 0.25f, 0.25f);

    [SerializeField] private Text _txtName;
    [SerializeField] private Text _txtType;
    [SerializeField] private Text _txtLength;
    [SerializeField] private Text _txtMaxLength;
    [SerializeField] private Image _imgIcon;
    [SerializeField] private Image _imgIconDark;
    [SerializeField] private Image _imgLevel;

    [SerializeField] private Button[] _btnChests;         // 共 4 个, 按铜 / 银 / 金 / 紫金排序
    [SerializeField] private GameObject[] _goChestsGot;   // 共 4 个, 按铜 / 银 / 金 / 紫金排序

    private int _loadVersion;
    private int _fishId;
    private bool _unlocked;
    private int _maxLengthCm;
    private cfg.Fish _fishConfig;

    private void Awake()
    {
        BindChestButtons();
        RefreshChests();
    }

    private void OnDestroy()
    {
        UnbindChestButtons();
    }

    public void SetData(cfg.Fish fishConfig, bool unlocked, int maxLengthCm)
    {
        _loadVersion++;
        int loadVersion = _loadVersion;
        _fishConfig = fishConfig;
        _fishId = fishConfig == null ? 0 : fishConfig.Id;
        _unlocked = unlocked && fishConfig != null;
        _maxLengthCm = _unlocked ? maxLengthCm : 0;
        gameObject.SetActive(fishConfig != null);
        if (fishConfig == null)
        {
            RefreshChests();
            return;
        }

        if (_unlocked)
        {
            _txtName.text = fishConfig.Name;
            SetQuality(fishConfig.Rarity);
            _txtLength.text = $"{fishConfig.SizeMinCm} ~ {fishConfig.SizeMaxCm} cm";
            _txtMaxLength.text = $"{maxLengthCm} cm";
            _imgIconDark.gameObject.SetActive(false);
            ApplyMedal(fishConfig, maxLengthCm, loadVersion);
        }
        else
        {
            _txtName.text = "???";
            _txtType.text = "???";
            _txtType.color = Color.black;
            _txtLength.text = "?? ~ ?? cm";
            _txtMaxLength.text = "0 cm";
            _imgIconDark.gameObject.SetActive(true);
            _imgLevel.gameObject.SetActive(false);
            _imgLevel.sprite = null;
        }

        RefreshChests();
        LoadIcon(fishConfig.Icon, loadVersion);
    }

    private void BindChestButtons()
    {
        if (_btnChests == null)
        {
            return;
        }

        for (int i = 0; i < _btnChests.Length; i++)
        {
            Button button = _btnChests[i];
            if (button == null)
            {
                continue;
            }

            int chestIndex = i;
            button.onClick.AddListener(() => OnClickChest(chestIndex));
        }
    }

    private void UnbindChestButtons()
    {
        if (_btnChests == null)
        {
            return;
        }

        for (int i = 0; i < _btnChests.Length; i++)
        {
            if (_btnChests[i] != null)
            {
                _btnChests[i].onClick.RemoveAllListeners();
            }
        }
    }

    private void OnClickChest(int chestIndex)
    {
        PlayerInfoManager playerInfo = PlayerInfoManager.GetInstance();
        if (playerInfo == null ||
            !playerInfo.TryClaimFishCollectChest(_fishId, chestIndex, out int chestItemId))
        {
            RefreshChests();
            return;
        }

        UiButtonAudio.PlayClick();
        RefreshChests();
        UIManager.GetInstance().QueueRewardPanel(new OpenUIParam
        {
            data = new List<CommonRewardItemData>
            {
                new CommonRewardItemData
                {
                    itemId = chestItemId,
                    itemCount = 1
                }
            },
            rewardsAlreadyGranted = true
        });
    }

    private void RefreshChests()
    {
        int medalLevel = _unlocked
            ? PlayerInfoManager.GetFishMedalLevel(_fishConfig, _maxLengthCm)
            : 0;
        PlayerInfoManager playerInfo = PlayerInfoManager.GetInstance();
        for (int i = 0; i < PlayerInfoManager.FishCollectChestCount; i++)
        {
            bool claimed = playerInfo != null &&
                playerInfo.IsFishCollectChestClaimed(_fishId, i);
            bool canClaim = _unlocked && medalLevel > i && !claimed;
            if (_btnChests != null && i < _btnChests.Length && _btnChests[i] != null)
            {
                _btnChests[i].interactable = canClaim;
            }

            if (_goChestsGot != null && i < _goChestsGot.Length && _goChestsGot[i] != null)
            {
                _goChestsGot[i].SetActive(claimed);
            }
        }
    }

    private async void LoadIcon(string iconPath, int loadVersion)
    {
        _imgIcon.sprite = null;
        if (string.IsNullOrEmpty(iconPath) || GameManager.Resource == null)
        {
            return;
        }

        Sprite icon = await GameManager.Resource.LoadResource<Sprite>(
            iconPath,
            GetInstanceID().ToString());
        if (loadVersion != _loadVersion || icon == null)
        {
            return;
        }

        _imgIcon.sprite = icon;
        if (_imgIconDark != null)
        {
            _imgIconDark.sprite = icon;
        }
    }

    private async void ApplyMedal(cfg.Fish fishConfig, int maxLengthCm, int loadVersion)
    {
        string medalPath = GetMedalPath(fishConfig, maxLengthCm);
        if (string.IsNullOrEmpty(medalPath))
        {
            _imgLevel.sprite = null;
            _imgLevel.gameObject.SetActive(false);
            return;
        }

        _imgLevel.gameObject.SetActive(true);
        _imgLevel.sprite = null;
        if (GameManager.Resource == null)
        {
            return;
        }

        Sprite medal = await GameManager.Resource.LoadResource<Sprite>(
            medalPath,
            GetInstanceID().ToString());
        if (loadVersion != _loadVersion || medal == null)
        {
            return;
        }

        _imgLevel.sprite = medal;
    }

    private static string GetMedalPath(cfg.Fish fishConfig, int maxLengthCm)
    {
        if (fishConfig.PerfectSizeCm > 0 && maxLengthCm >= fishConfig.PerfectSizeCm)
        {
            return PerfectMedalPath;
        }

        if (fishConfig.GoldSizeCm > 0 && maxLengthCm >= fishConfig.GoldSizeCm)
        {
            return GoldMedalPath;
        }

        if (fishConfig.SilverSizeCm > 0 && maxLengthCm >= fishConfig.SilverSizeCm)
        {
            return SilverMedalPath;
        }

        if (fishConfig.BronzeSizeCm > 0 && maxLengthCm >= fishConfig.BronzeSizeCm)
        {
            return BronzeMedalPath;
        }

        return string.Empty;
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
