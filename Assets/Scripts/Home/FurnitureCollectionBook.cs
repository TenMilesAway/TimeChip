using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static KitchenUi;

/// <summary>钓鱼图鉴、喵家食谱与小屋共用一份奖励册。查看进度不会写入存档或触发领奖。</summary>
public sealed class FurnitureCollectionBook : UIBasePanel
{
    [SerializeField] private FurnitureSkinCatalog _catalog;
    [SerializeField] private Sprite _sample;
    [SerializeField] private Font _font;
    [SerializeField] private Sprite _closeIcon;

    private const int PageSize = 5;
    private const float Pitch = 119f;
    private readonly List<FurnitureSkinCatalog.Design> _rewards = new List<FurnitureSkinCatalog.Design>();
    private readonly Row[] _rows = new Row[PageSize];
    private RectTransform _cover, _page, _header, _footer;
    private KitchenCard _fish, _recipes;
    private Text _fishText, _recipeText, _pageText, _tip;
    private Button _previous, _next;
    private int _index;

    private sealed class Row
    {
        internal KitchenCard Card, Badge;
        internal Text Name, Use, Requirement, State;
        internal Image Preview;
    }

    internal static void AddEntry(Transform parent, Font font, float x, float y, string source)
    {
        var entry = Card(parent, "Furniture Rewards", x, y, 132, 54, 23,
            Rgb(0x47AF9B), Rgb(0x19786E), Rgb(0x146256));
        Label(entry.transform, font, "换装奖励", 0, 1, 124, 42, 23, Color.white);
        Tap(entry, () => Open(source));
    }

    internal static void Open(string source)
    {
        UiButtonAudio.PlayClick();
        UIManager.GetInstance().OpenPanel(GlobalDefine.FurnitureCollectionBook,
            param: new OpenUIParam { data = source });
    }

    private void Awake()
    {
        _cover = Card(transform, "Cover", 0, 0, 675, 940, 42, Rgb(0xCE8145), Rgb(0x994724), Cocoa).rectTransform;
        _page = Card(_cover, "Page", 0, 2, 655, 920, 34, Rgb(0xFFF8E6), Rgb(0xFFEFD6), Rgb(0xE8BC7C)).rectTransform;
        _header = Rect(_page, "Header", 0, 0, 635, 198);
        Label(_header, _font, "家具换装奖励", 0, 42, 434, 61, 38, Cocoa);
        Label(_header, _font, "本局达标自动解锁，新一局重新收集", 0, -6, 570, 42, 22, Copper);
        var close = Icon(_header, "Close", 266, 37, 65);
        close.sprite = _closeIcon;
        close.enabled = true;
        Tap(close, Close);
        _fish = Card(_header, "Fish", -149, -65, 283, 62, 22, Paper, Paper);
        _fishText = Label(_fish.transform, _font, "", 0, 1, 271, 46, 25, Cocoa);
        Tap(_fish, () => SelectSource(FurnitureSkinProgress.Fish));
        _recipes = Card(_header, "Recipes", 149, -65, 283, 62, 22, Paper, Paper);
        _recipeText = Label(_recipes.transform, _font, "", 0, 1, 271, 46, 25, Cocoa);
        Tap(_recipes, () => SelectSource(FurnitureSkinProgress.Recipe));
        for (int i = 0; i < _rows.Length; i++)
        {
            var row = _rows[i] = new Row();
            row.Card = Card(_page, "Reward", 0, 0, 590, 108, 22, Paper, Paper);
            Transform card = row.Card.transform;
            var picture = Card(card, "Sample", -229, 0, 107, 90, 17,
                Rgb(0xFFF8DB), Rgb(0xFFE4AD), Rgb(0xEABE7B));
            row.Preview = Icon(picture.transform, "Preview", 0, 0, 84);
            row.Preview.enabled = true;
            row.Name = Label(card, _font, "", -96, 21, 127, 43, 27, Cocoa, TextAnchor.MiddleLeft);
            row.Use = Label(card, _font, "", 54, 20, 175, 35, 18, Copper, TextAnchor.MiddleLeft);
            row.Requirement = Label(card, _font, "", -1, -21, 316, 41, 22, Cocoa, TextAnchor.MiddleLeft);
            row.Badge = Card(card, "Progress", 215, 0, 124, 52, 23, Paper, Paper);
            row.State = Label(row.Badge.transform, _font, "", 0, 1, 119, 44, 22, Cocoa);
        }
        _footer = Rect(_page, "Footer", 0, 0, 600, 88);
        _tip = Label(_footer, _font, "", 0, 0, 588, 52, 21, Copper);
        _previous = Pager("上一页", -171, -1);
        _next = Pager("下一页", 171, 1);
        _pageText = Label(_footer, _font, "", 0, 0, 135, 44, 23, Cocoa);
    }

    private Button Pager(string title, float x, int step)
    {
        var face = Card(_footer, title, x, 0, 132, 52, 18,
            Rgb(0xFFF1C2), Rgb(0xFFD083), Rgb(0xC47B38));
        Label(face.transform, _font, title, 0, 1, 120, 44, 22, Cocoa);
        return Tap(face, () => { UiButtonAudio.PlayClick(); ShowPage(_index + step); });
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

    private static void SetTab(KitchenCard tab, Text text, bool selected)
    {
        if (selected) tab.Paint(22, Rgb(0x43AC96), Rgb(0x1E806D), Rgb(0x156256));
        else tab.Paint(22, Rgb(0xFFEFBA), Rgb(0xFFD598), Rgb(0xD29756));
        text.color = selected ? Color.white : Cocoa;
    }

    private void ShowPage(int index)
    {
        int pages = Mathf.Max(1, (_rewards.Count + PageSize - 1) / PageSize);
        _index = Mathf.Clamp(index, 0, pages - 1);
        // 各页尽量等量，避免新增第六个奖励后第二页只剩一张卡。
        int extra = _rewards.Count % pages;
        int perPage = _rewards.Count / pages;
        int start = _index * perPage + Mathf.Min(_index, extra);
        int visible = perPage + (_index < extra ? 1 : 0);
        int slots = perPage + (extra > 0 ? 1 : 0);
        float height = 302 + Pitch * slots;
        _cover.sizeDelta = new Vector2(675, height + 20);
        _page.sizeDelta = new Vector2(655, height);
        FitCover();
        _header.anchoredPosition = new Vector2(0, height / 2 - 108);
        _footer.anchoredPosition = new Vector2(0, 46 - height / 2);
        for (int i = 0; i < _rows.Length; i++)
        {
            var row = _rows[i];
            row.Card.gameObject.SetActive(i < visible);
            if (!row.Card.gameObject.activeSelf) continue;
            row.Card.rectTransform.anchoredPosition = new Vector2(0, height / 2 - 274 - i * Pitch);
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
        row.Card.Paint(22, earned ? Rgb(0xF0FFF3) : Rgb(0xFFFDF3), earned ? Rgb(0xD5F1DF) : Rgb(0xFFF3DC),
            earned ? Rgb(0x75BA9C) : Rgb(0xE9C48F));
        row.Badge.Paint(23, earned ? Rgb(0x48B08F) : Rgb(0xFCE5BC), earned ? Jade : Rgb(0xF8D89C), default);
        row.State.color = earned ? Color.white : Cocoa;
        row.State.text = earned ? "已解锁" : $"{PlayerInfoManager.GetInstance().GetFurnitureSkinProgress(rule)} / {rule.NeedCount}";
    }

    protected override void CloseHandle() => GameManager.Audio.Play(AudioDefine.SFXClose);

    public override string GetPanelName() => GlobalDefine.FurnitureCollectionBook;
}
