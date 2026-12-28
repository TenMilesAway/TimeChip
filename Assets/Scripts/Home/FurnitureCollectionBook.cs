using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static KitchenUi;

/// <summary>钓鱼图鉴、喵家食谱与小屋共用一份奖励册。查看进度不会写入存档或触发领奖。</summary>
public sealed class FurnitureCollectionBook : UIBasePanel
{
    [SerializeField] private FurnitureSkinCatalog _catalog;
    [SerializeField] private Sprite _sample;
    [SerializeField] private RectTransform _cover;
    [SerializeField] private Button _close, _fish, _recipes, _previous, _next;
    [SerializeField] private Text _fishText, _recipeText, _pageText, _tip;
    [SerializeField] private Row[] _rows;

    private float _fullHeight, _rowPitch;
    private readonly List<FurnitureSkinCatalog.Design> _rewards = new List<FurnitureSkinCatalog.Design>();
    private int _index;

    [System.Serializable]
    private sealed class Row
    {
        public Image Card, Badge, Preview;
        public Text Name, Use, Requirement, State;
    }

    internal static void Open(string source)
    {
        UiButtonAudio.PlayClick();
        UIManager.GetInstance().OpenPanel(GlobalDefine.FurnitureCollectionBook,
            param: new OpenUIParam { data = source });
    }

    private void Awake()
    {
        _fullHeight = _cover.sizeDelta.y;
        _rowPitch = _rows.Length > 1
            ? _rows[0].Card.rectTransform.anchoredPosition.y - _rows[1].Card.rectTransform.anchoredPosition.y
            : _rows[0].Card.rectTransform.rect.height;
        _close.onClick.AddListener(Close);
        _fish.onClick.AddListener(() => SelectSource(FurnitureSkinProgress.Fish));
        _recipes.onClick.AddListener(() => SelectSource(FurnitureSkinProgress.Recipe));
        _previous.onClick.AddListener(() => { UiButtonAudio.PlayClick(); ShowPage(_index - 1); });
        _next.onClick.AddListener(() => { UiButtonAudio.PlayClick(); ShowPage(_index + 1); });
    }

    protected override void InitHandle(OpenUIParam param)
    {
        _catalog.Load(DataTableMananger.GetInstance().Tables);
        string source = param?.data as string;
        SelectSource(source == FurnitureSkinProgress.Recipe ? source : FurnitureSkinProgress.Fish, false);
    }

    private void SelectSource(string source, bool click = true)
    {
        if (click) UiButtonAudio.PlayClick();
        _rewards.Clear();
        int fish = 0, dishes = 0, gotFish = 0, gotDishes = 0;
        foreach (var design in _catalog.Designs)
        {
            if (design.Rule.UnlockType == FurnitureSkinProgress.Free) continue;
            bool earned = PlayerInfoManager.GetInstance().HasFurnitureSkin(design.id);
            if (design.Rule.UnlockType == FurnitureSkinProgress.Fish)
            {
                fish++;
                if (earned) gotFish++;
            }
            else
            {
                dishes++;
                if (earned) gotDishes++;
            }
            if (design.Rule.UnlockType == source) _rewards.Add(design);
        }
        _fishText.text = $"钓鱼图鉴   {gotFish}/{fish}";
        _recipeText.text = $"喵家食谱   {gotDishes}/{dishes}";
        SetTab(_fish, _fishText, source == FurnitureSkinProgress.Fish);
        SetTab(_recipes, _recipeText, source == FurnitureSkinProgress.Recipe);
        ShowPage(0);
    }

    private static void SetTab(Button tab, Text text, bool selected)
    {
        tab.targetGraphic.color = selected ? Rgb(0x268A75) : Rgb(0xFFDD9D);
        text.color = selected ? Color.white : Cocoa;
    }

    private void ShowPage(int index)
    {
        int pages = Mathf.Max(1, (_rewards.Count + _rows.Length - 1) / _rows.Length);
        _index = Mathf.Clamp(index, 0, pages - 1);
        // 各页尽量等量，避免新增第六个奖励后第二页只剩一张卡。
        int extra = _rewards.Count % pages;
        int perPage = _rewards.Count / pages;
        int start = _index * perPage + Mathf.Min(_index, extra);
        int visible = perPage + (_index < extra ? 1 : 0);
        int slots = perPage + (extra > 0 ? 1 : 0);
        _cover.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, _fullHeight - (_rows.Length - slots) * _rowPitch);
        FitCover();
        for (int i = 0; i < _rows.Length; i++)
        {
            var row = _rows[i];
            row.Card.gameObject.SetActive(i < visible);
            if (!row.Card.gameObject.activeSelf) continue;
            Display(row, _rewards[start + i]);
        }
        _tip.gameObject.SetActive(pages == 1);
        var required = FurnitureSkin.RequiredSatisfaction(DataTableMananger.GetInstance().Tables);
        if (_rewards.Count == 0) _tip.text = "暂时没有可收集的款式";
        else if (PlayerInfoManager.GetInstance().HasUnlockedFurnitureSkins)
            _tip.text = "回到小屋，点已购家具即可换装";
        else _tip.text = required.HasValue ? $"满意度达到 {required.Value:0.##}% 后，在小屋里点已购家具换装" : "小屋换装暂未开放";
        _previous.gameObject.SetActive(pages > 1);
        _next.gameObject.SetActive(pages > 1);
        _pageText.gameObject.SetActive(pages > 1);
        _previous.interactable = _index > 0;
        _next.interactable = _index < pages - 1;
        _pageText.text = $"{_index + 1} / {pages}";
    }

    private void OnRectTransformDimensionsChange()
    {
        if (_cover != null) FitCover();
    }

    private void FitCover()
    {
        Rect space = ((RectTransform)transform).rect;
        if (space.width <= 26 || space.height <= 80) return;
        float fit = Mathf.Min((space.width - 26f) / _cover.sizeDelta.x, (space.height - 80) / _cover.sizeDelta.y);
        _cover.localScale = Vector3.one * Mathf.Min(fit, 1f);
    }

    private void Display(Row row, FurnitureSkinCatalog.Design design)
    {
        var rule = design.Rule;
        var home = DataTableMananger.GetInstance().Tables.HomeTable;
        bool earned = PlayerInfoManager.GetInstance().HasFurnitureSkin(rule.Id);
        row.Preview.sprite = design.palette != null ? _sample : design.parts[0].replacement;
        row.Preview.material = design.palette;
        row.Name.text = rule.Name;
        if (design.palette != null) row.Use.text = "全屋通用";
        else
        {
            var names = new List<string>();
            foreach (var part in design.parts)
            {
                string name = home.Get(part.homeId).Name;
                if (!names.Contains(name)) names.Add(name);
            }
            row.Use.text = names.Count > 2 ? $"专属套装 · {names.Count} 件" : string.Join("、", names);
        }
        row.Requirement.text = FurnitureSkinProgress.Requirement(rule);
        row.Card.color = earned ? Rgb(0xDBF6E4) : Rgb(0xFFFAEF);
        row.Badge.color = earned ? Jade : Rgb(0xF8D89C);
        row.State.color = earned ? Color.white : Cocoa;
        row.State.text = earned ? "已解锁" : $"{PlayerInfoManager.GetInstance().GetFurnitureSkinProgress(rule)} / {rule.NeedCount}";
    }

    protected override void CloseHandle() => GameManager.Audio.Play(AudioDefine.SFXClose);

    public override string GetPanelName() => GlobalDefine.FurnitureCollectionBook;
}
