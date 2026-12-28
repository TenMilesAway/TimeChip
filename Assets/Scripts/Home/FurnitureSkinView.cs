using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>单件试搭与家具总览共用一个待保存列表。切换目标不会提交或丢弃试搭。</summary>
public sealed class FurnitureSkinView : UIBasePanel, IPointerClickHandler
{
    internal sealed class Request
    {
        public HomeView home;
        public FurnitureVisual focus;
    }

    private const int PageSize = 16;
    // 与家具店相同的分类，homeId / 1000。
    private static readonly string[] RoomNames =
        { "全部", "玄关", "游戏屋", "卫生间", "厨房", "客厅", "主卧", "次卧", "阳台" };

    [Header("家具总览")]
    [SerializeField] private GameObject _gallery;
    [SerializeField] private Text _summary;
    [SerializeField] private Button[] _roomButtons;
    [SerializeField] private FurnitureSkinCard _itemTemplate;
    [SerializeField] private Button _previous;
    [SerializeField] private Button _next;
    [SerializeField] private Text _pageLabel;
    [SerializeField] private Button _closeGallery;
    [SerializeField] private Button _collection;
    [SerializeField] private Button _saveGallery;
    [SerializeField] private Text _saveGalleryLabel;

    [Header("看全屋")]
    [SerializeField] private Button _peekGallery;
    [SerializeField] private Button _peekSheet;
    [SerializeField] private GameObject _toolbar;
    [SerializeField] private Button _returnGallery;
    [SerializeField] private Button _closePreview;
    [SerializeField] private Button _savePreview;
    [SerializeField] private Text _savePreviewLabel;

    [Header("单件换装")]
    [SerializeField] private Image _backdrop;
    [SerializeField] private RectTransform _sheet;
    [SerializeField] private RectTransform _pointer;
    [SerializeField] private Text _title;
    [SerializeField] private Text _hint;
    [SerializeField] private ScrollRect _stylesScroll;
    [SerializeField] private Button _previousStyles;
    [SerializeField] private Button _nextStyles;
    [SerializeField] private FurnitureSkinCard _styleTemplate;
    [SerializeField] private Button _showGallery;
    [SerializeField] private Button _closeButton;
    [SerializeField] private Button _outfitButton;
    [SerializeField] private Text _outfitLabel;
    [SerializeField] private Button _applyButton;
    [SerializeField] private Text _applyLabel;

    private readonly List<FurnitureVisual> _filtered = new List<FurnitureVisual>();
    private readonly List<FurnitureSkinCard> _items = new List<FurnitureSkinCard>();
    private readonly List<FurnitureSkinCard> _options = new List<FurnitureSkinCard>();
    private readonly List<FurnitureSkinCatalog.Design> _styles = new List<FurnitureSkinCatalog.Design>();
    private readonly Dictionary<int, int> _changes = new Dictionary<int, int>();
    private HomeView _home;
    private MainMenuView _menu;
    private FurnitureVisual _focus;
    private int _room;
    private int _page;

    private static PlayerInfoManager Player => PlayerInfoManager.GetInstance();
    private static string RoomName(int room) => room > 0 && room < RoomNames.Length ? RoomNames[room] : "小屋";

    private void Awake()
    {
        _closeButton.onClick.AddListener(Close);
        _closeGallery.onClick.AddListener(Close);
        _collection.onClick.AddListener(() => FurnitureCollectionBook.Open(FurnitureSkinProgress.Fish));
        _showGallery.onClick.AddListener(ReturnToGallery);
        _returnGallery.onClick.AddListener(ReturnToGallery);
        _peekGallery.onClick.AddListener(ShowHouse);
        _peekSheet.onClick.AddListener(ShowHouse);
        _savePreview.onClick.AddListener(Apply);
        _closePreview.onClick.AddListener(Close);
        _applyButton.onClick.AddListener(Apply);
        _saveGallery.onClick.AddListener(Apply);
        _outfitButton.onClick.AddListener(TryOutfit);
        _previousStyles.onClick.AddListener(() => PageStyles(-1));
        _nextStyles.onClick.AddListener(() => PageStyles(1));
        _stylesScroll.onValueChanged.AddListener(position => RefreshArrows());
        _previous.onClick.AddListener(() => ShowGallery(_room, _page - 1));
        _next.onClick.AddListener(() => ShowGallery(_room, _page + 1));

        for (int i = 0; i < _roomButtons.Length; i++)
        {
            int room = i;
            _roomButtons[i].onClick.AddListener(() => ShowGallery(room, 0));
        }
    }

    protected override void InitHandle(OpenUIParam param)
    {
        var request = (Request)param.data;
        _home = request.home;
        _changes.Clear();
        _room = _page = 0;
        if (request.focus != null) Focus(request.focus);
        else ShowGallery(0, 0);
    }

    protected override void ShowHandle()
    {
        _menu = UIManager.GetInstance().GetOpeningPanel(GlobalDefine.MainMenuView) as MainMenuView;
        if (_menu != null) _menu.SetHomeFittingVisible(true);
    }

    private void ReturnToGallery() => ShowGallery(_room, _page);

    private void ShowHouse()
    {
        _focus = null;
        _sheet.gameObject.SetActive(false);
        _pointer.gameObject.SetActive(false);
        _gallery.SetActive(false);
        _toolbar.SetActive(true);
        _backdrop.color = Color.clear;
        RefreshSaveButton(_savePreview, _savePreviewLabel);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (_gallery.activeSelf || eventData.button != PointerEventData.InputButton.Left ||
            eventData.pointerCurrentRaycast.gameObject != _backdrop.gameObject) return;

        FurnitureVisual next = _home.PickFurniture(eventData);
        if (next != null && next != _focus)
        {
            GameManager.Audio.Play(AudioDefine.SFXClick);
            Focus(next);
        }
    }

    private void ShowGallery(int room, int page)
    {
        _focus = null;
        _sheet.gameObject.SetActive(false);
        _pointer.gameObject.SetActive(false);
        _toolbar.SetActive(false);
        _gallery.SetActive(true);
        _backdrop.color = new Color(0.14f, 0.09f, 0.06f, 0.50f);
        _room = room;
        for (int i = 0; i < _roomButtons.Length; i++)
            _roomButtons[i].interactable = i != room;

        _filtered.Clear();
        int owned = 0;
        foreach (FurnitureVisual item in _home.Furniture)
        {
            if (room != 0 && item.Room != room) continue;
            if (Player.IsHomeUnlocked(item.Id)) owned++;
            _filtered.Add(item);
        }
        _filtered.Sort((a, b) =>
        {
            int order = Player.IsHomeUnlocked(b.Id).CompareTo(Player.IsHomeUnlocked(a.Id));
            if (order == 0 && room == 0)
                order = _home.Catalog.HasExclusive(b.Id).CompareTo(_home.Catalog.HasExclusive(a.Id));
            return order != 0 ? order : a.Id.CompareTo(b.Id);
        });

        string tip = owned == 0 ? "先到家具店购买家具" : "也可直接点小屋里的家具";
        _summary.text = $"已购 {owned}/{_filtered.Count} 件   ·   {tip}";
        int pages = Mathf.Max(1, (_filtered.Count + PageSize - 1) / PageSize);
        _page = Mathf.Clamp(page, 0, pages - 1);
        _pageLabel.text = $"{_page + 1} / {pages}";
        _previous.interactable = _page > 0;
        _next.interactable = _page + 1 < pages;
        int start = _page * PageSize;
        int count = Mathf.Min(PageSize, _filtered.Count - start);
        for (int i = 0; i < count; i++)
        {
            if (i == _items.Count)
            {
                int slot = i;
                FurnitureSkinCard card = Instantiate(_itemTemplate, _itemTemplate.transform.parent);
                card.Button.onClick.AddListener(() => Focus(_filtered[_page * PageSize + slot]));
                _items.Add(card);
            }

            FurnitureVisual item = _filtered[start + i];
            bool purchased = Player.IsHomeUnlocked(item.Id);
            var design = _home.GetDesign(item.Id);
            string caption = purchased ? design?.displayName ?? "原款" : "未购入";
            if (purchased && design == null && _home.Catalog.HasExclusive(item.Id))
                caption = "有专属款";
            _items[i].Display(item, design, purchased, _changes.ContainsKey(item.Id), item.Name,
                $"{RoomName(item.Room)} · {caption}");
        }
        HideRemainder(_items, count);
        RefreshSaveButton(_saveGallery, _saveGalleryLabel);
    }

    private void Focus(FurnitureVisual item)
    {
        if (!Player.IsHomeUnlocked(item.Id)) return;
        _focus = item;
        _toolbar.SetActive(false);
        _gallery.SetActive(false);
        _sheet.gameObject.SetActive(true);
        _pointer.gameObject.SetActive(true);
        _backdrop.color = new Color(0.14f, 0.09f, 0.06f, 0.09f);
        _title.text = $"{RoomName(item.Room)} · {item.Name}";

        _styles.Clear();
        _styles.Add(null); // 原款
        foreach (var design in _home.Catalog.Designs)
        {
            if (design != null && design.Supports(item.Id)) _styles.Add(design);
        }

        _stylesScroll.StopMovement();
        RefreshOptions(centerSelection: true);
    }

    private void LateUpdate()
    {
        if (_focus == null) return;
        // 下半区的家具把面板移到上方，上半区的家具则相反。
        var point = (Vector2)transform.InverseTransformPoint(_focus.WorldCenter);
        bool above = point.y < 0f;
        Vector2 anchor = new Vector2(0.5f, above ? 1f : 0f);
        if (_sheet.anchorMin != anchor)
        {
            _sheet.anchorMin = _sheet.anchorMax = _sheet.pivot = anchor;
            _sheet.anchoredPosition = new Vector2(0f, above ? -90f : 28f);
        }
        _pointer.anchoredPosition = point + Vector2.up * (_focus.Height * 0.5f + 25f);
    }

    private void PageStyles(int direction)
    {
        float width = _stylesScroll.viewport.rect.width;
        float overflow = _stylesScroll.content.rect.width - width;
        if (overflow <= 0f) return;
        _stylesScroll.StopMovement();
        _stylesScroll.horizontalNormalizedPosition = Mathf.Clamp01(
            _stylesScroll.horizontalNormalizedPosition + direction * width / overflow);
        RefreshArrows();
    }

    private void RefreshArrows()
    {
        float position = _stylesScroll.horizontalNormalizedPosition;
        bool scrollable = _stylesScroll.content.rect.width > _stylesScroll.viewport.rect.width;
        _previousStyles.interactable = scrollable && position > 0.001f;
        _nextStyles.interactable = scrollable && position < 0.999f;
    }

    private void RefreshOptions(bool centerSelection = false)
    {
        var current = _home.GetDesign(_focus.Id);
        RectTransform content = _stylesScroll.content;
        float step = _styleTemplate.GetComponent<RectTransform>().rect.width + 10f;
        float viewport = _stylesScroll.viewport.rect.width;
        float width = Mathf.Max(viewport, step * _styles.Count);
        content.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        bool hasLocked = false;

        for (int i = 0; i < _styles.Count; i++)
        {
            if (i == _options.Count)
            {
                int slot = i;
                FurnitureSkinCard card = Instantiate(_styleTemplate, content);
                card.Button.onClick.AddListener(() => Select(_styles[slot]));
                _options.Add(card);
            }

            var design = _styles[i];
            var rect = (RectTransform)_options[i].transform;
            rect.anchoredPosition = new Vector2(width * 0.5f + (i - (_styles.Count - 1) * 0.5f) * step, 0f);
            bool locked = design != null && !Player.HasFurnitureSkin(design.id);
            hasLocked |= locked;
            _options[i].Display(_focus, design, true, design == current, design?.displayName ?? "原款", locked: locked);
        }
        HideRemainder(_options, _styles.Count);
        if (centerSelection)
        {
            // 切换家具时让已选款靠近中间，起点对齐卡片边缘。
            float offset = (_styles.IndexOf(current) - Mathf.FloorToInt(viewport / (2f * step))) * step;
            _stylesScroll.horizontalNormalizedPosition = width > viewport
                ? Mathf.Clamp01(offset / (width - viewport)) : 0f;
        }

        RefreshArrows();
        bool isSet = current != null && current.palette == null;
        _outfitLabel.text = isSet ? "试搭整套" : RoomName(_focus.Room) + (current == null ? "还原" : "同色");
        int matches = 0;
        string partner = null;
        foreach (var item in _home.Furniture)
        {
            if (!CanMatch(item, current)) continue;
            matches++;
            partner = item.Name;
        }
        _outfitButton.interactable = matches > 0;
        if (matches == 0)
        {
            string action = width > viewport ? "左右滑动看更多款式" : "可直接点另一件家具";
            _hint.text = action + (hasLocked ? "，点锁查看条件" : "，继续试搭");
        }
        else if (isSet)
            _hint.text = matches == 1 ? $"也给{partner}换上{current.displayName}吧" : $"另有 {matches} 件家具可以试搭整套";
        else
            _hint.text = current == null ? $"可还原{RoomName(_focus.Room)}另外 {matches} 件家具"
                : $"可为{RoomName(_focus.Room)}另外 {matches} 件家具换上同色";
        RefreshSaveButton(_applyButton, _applyLabel);
    }

    private static void HideRemainder(List<FurnitureSkinCard> cards, int count)
    {
        for (int i = count; i < cards.Count; i++) cards[i].gameObject.SetActive(false);
    }

    private void RefreshSaveButton(Button button, Text label)
    {
        button.interactable = _changes.Count > 0;
        label.text = _changes.Count > 0 ? $"保存 {_changes.Count} 件" : "保存搭配";
    }

    private void Select(FurnitureSkinCatalog.Design design)
    {
        if (design != null && !Player.HasFurnitureSkin(design.id))
        {
            UiButtonAudio.PlayClick();
            var rule = design.Rule;
            string source = rule.UnlockType == FurnitureSkinProgress.Fish ? "钓鱼图鉴" : "喵家食谱";
            _hint.text = $"{source} · {FurnitureSkinProgress.Requirement(rule)}   {Player.GetFurnitureSkinProgress(rule)}/{rule.NeedCount}";
            _outfitButton.interactable = false;
            return;
        }
        if (_home.GetDesign(_focus.Id) == design)
        {
            RefreshOptions();
            return;
        }
        SetChoice(_focus, design);
        Preview();
    }

    private bool CanMatch(FurnitureVisual item, FurnitureSkinCatalog.Design design)
    {
        if (!Player.IsHomeUnlocked(item.Id) || _home.GetDesign(item.Id) == design) return false;
        // 专属款只更换套内家具，通用配色和还原只作用于当前房间。
        return design != null && design.palette == null
            ? design.Supports(item.Id) : _focus.Room == item.Room;
    }

    private void TryOutfit()
    {
        var design = _home.GetDesign(_focus.Id);
        if (design != null && !Player.HasFurnitureSkin(design.id)) return;
        foreach (var item in _home.Furniture)
        {
            if (CanMatch(item, design)) SetChoice(item, design);
        }
        Preview();
    }

    private void SetChoice(FurnitureVisual item, FurnitureSkinCatalog.Design design)
    {
        int id = design?.id ?? FurnitureSkin.Original;
        if (Player.GetFurnitureStyle(item.Id) == id) _changes.Remove(item.Id);
        else _changes[item.Id] = id;
    }

    private void Preview()
    {
        GameManager.Audio.Play(AudioDefine.SFXClick);
        _home.PreviewFurnitureSkins(_changes);
        RefreshOptions();
    }

    private void Apply()
    {
        if (_home == null || !_home.isActiveAndEnabled ||
            !Player.TryApplyFurnitureSkins(_home.Catalog, _changes)) return;

        Launcher.Instance?.SaveCurrentGame();
        Close();
    }

    protected override void HideHandle()
    {
        if (_menu != null) _menu.SetHomeFittingVisible(false);
        _menu = null;
        if (_home != null) _home.PreviewFurnitureSkins(null);
        _focus = null;
        _home = null;
        _filtered.Clear();
        _changes.Clear();
        _styles.Clear();
    }

    protected override void CloseHandle()
    {
        GameManager.Audio.Play(AudioDefine.SFXClose);
    }

    public override string GetPanelName() => GlobalDefine.FurnitureSkinView;
}
