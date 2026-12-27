using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>在小屋上试搭，只有确认时才改动本局存档。</summary>
public sealed class FurnitureSkinView : UIBasePanel
{
    [Serializable]
    private sealed class Choice
    {
        public FurnitureStyle style;
        public Button button;
        public Image thumbnail;
        public GameObject selected;
    }

    [Serializable]
    private sealed class Row
    {
        public int homeId;
        public Text title;
        public GameObject missing;
        public Choice[] choices;
    }

    [SerializeField] private Row[] _rows;
    [SerializeField] private Button _closeButton;
    [SerializeField] private Button _outfitButton;
    [SerializeField] private Text _outfitLabel;
    [SerializeField] private Button _applyButton;
    [SerializeField] private Text _hint;
    [SerializeField] private GameObject _storePath;

    private readonly Dictionary<int, FurnitureStyle> _preview = new Dictionary<int, FurnitureStyle>();
    private HomeView _home;
    private FurnitureStyle _nextOutfit;

    private void Awake()
    {
        _closeButton.onClick.AddListener(Close);
        _applyButton.onClick.AddListener(Apply);
        _outfitButton.onClick.AddListener(TryOutfit);
        foreach (Row row in _rows)
        {
            foreach (Choice choice in row.choices)
            {
                choice.button.onClick.AddListener(() => Select(row.homeId, choice.style));
            }
        }
    }

    protected override void InitHandle(OpenUIParam param)
    {
        _home = param?.data as HomeView;
        PlayerInfoManager player = PlayerInfoManager.GetInstance();
        bool unlocked = _home != null && _home.isActiveAndEnabled && player.HasUnlockedFurnitureSkins;
        _preview.Clear();
        foreach (Row row in _rows)
        {
            row.title.text = DataTableMananger.GetInstance().Tables.HomeTable.GetOrDefault(row.homeId)?.Name;
            bool owned = unlocked && player.IsHomeUnlocked(row.homeId);
            row.missing.SetActive(!owned);
            if (owned)
            {
                _preview.Add(row.homeId, player.GetFurnitureStyle(row.homeId));
            }
            foreach (Choice choice in row.choices)
            {
                Sprite sprite = _home != null ? _home.GetStyleSprite(row.homeId, choice.style) : null;
                choice.thumbnail.sprite = sprite;
                choice.thumbnail.enabled = sprite != null;
                choice.thumbnail.color = owned ? Color.white : new Color(1f, 1f, 1f, 0.55f);
                choice.button.interactable = owned && sprite != null;
            }
        }
        RefreshPreview();
    }

    private void Select(int homeId, FurnitureStyle style)
    {
        if (!_preview.ContainsKey(homeId) || _preview[homeId] == style)
        {
            return;
        }
        GameManager.Audio.Play(AudioDefine.SFXClick);
        _preview[homeId] = style;
        RefreshPreview();
    }

    private void TryOutfit()
    {
        GameManager.Audio.Play(AudioDefine.SFXClick);
        foreach (Row row in _rows)
        {
            if (_preview.ContainsKey(row.homeId) && _home.GetStyleSprite(row.homeId, _nextOutfit) != null)
            {
                _preview[row.homeId] = _nextOutfit;
            }
        }
        RefreshPreview();
    }

    private void RefreshPreview()
    {
        PlayerInfoManager player = PlayerInfoManager.GetInstance();
        bool changed = false;
        bool allOrange = true;
        foreach (Row row in _rows)
        {
            bool owned = _preview.TryGetValue(row.homeId, out FurnitureStyle style);
            if (owned)
            {
                changed |= style != player.GetFurnitureStyle(row.homeId);
                allOrange &= style == FurnitureStyle.OrangeSoda;
            }
            foreach (Choice choice in row.choices)
            {
                choice.selected.SetActive(owned && choice.style == style);
            }
        }

        _nextOutfit = allOrange ? FurnitureStyle.Original : FurnitureStyle.OrangeSoda;
        bool hasFurniture = _preview.Count > 0;
        _outfitLabel.text = allOrange ? "全换原款" : "一键试搭";
        _outfitButton.gameObject.SetActive(hasFurniture);
        _applyButton.gameObject.SetActive(hasFurniture);
        _storePath.SetActive(!hasFurniture);
        _applyButton.interactable = changed;
        _hint.text = !hasFurniture ? "买下三人沙发或中央地毯，就能免费换装啦！"
            : _preview.Count < _rows.Length ? "已购家具可单独换装，另一件在家具店的客厅区"
            : "点选款式预览，随时免费换回原款";
        if (_home != null)
        {
            _home.PreviewFurnitureSkins(_preview);
        }
    }

    private void Apply()
    {
        if (_home == null || !_home.isActiveAndEnabled ||
            !PlayerInfoManager.GetInstance().TryApplyFurnitureSkins(_preview))
        {
            return;
        }

        GameManager.Audio.Play(AudioDefine.SFXClick);
        Launcher.Instance?.SaveCurrentGame();
        Close();
    }

    protected override void HideHandle()
    {
        if (_home != null)
        {
            _home.PreviewFurnitureSkins(null);
        }
        _home = null;
        _preview.Clear();
    }

    protected override void CloseHandle()
    {
        GameManager.Audio.Play(AudioDefine.SFXClose);
    }

    public override string GetPanelName()
    {
        return GlobalDefine.FurnitureSkinView;
    }
}
