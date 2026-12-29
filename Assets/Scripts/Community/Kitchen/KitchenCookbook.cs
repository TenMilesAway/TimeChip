using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

/// <summary>每页复用八个菜格，菜品顺序和解锁等级由 KitchenProgress.Menu 决定。</summary>
[Serializable]
internal sealed class KitchenCookbook
{
    private const int PageSize = 8;

    [Serializable]
    private sealed class Ingredient
    {
        public Image Card, Icon;
        public Text Name, Status;
    }

    [SerializeField] private Button _close, _rewards, _action, _previous, _next;
    [SerializeField] private RectTransform _root, _page;
    [SerializeField] private Text _caption, _experience, _dishName, _flavor, _actionText;
    [SerializeField] private Image _preview;
    [SerializeField] private Slider _experienceSlider;
    [SerializeField] private DishItem[] _dishes;
    [SerializeField] private Ingredient[] _slots;

    private readonly Dictionary<int, Task<Sprite>> _icons = new Dictionary<int, Task<Sprite>>();
    private readonly Dictionary<Image, int> _shown = new Dictionary<Image, int>();
    private string _resourceTag;
    private Action<KitchenPreparation> _prepare;
    private int _selected;
    private PlayerInfoManager _player;

    internal bool Visible => _root.gameObject.activeSelf;
    private int PageStart => Array.IndexOf(KitchenProgress.Menu, _selected) / PageSize * PageSize;

    internal void Bind(Action<KitchenPreparation> prepare)
    {
        _player = PlayerInfoManager.GetInstance();
        _resourceTag = $"KitchenCookbook.{_root.GetInstanceID()}";
        _prepare = prepare;
        _close.onClick.AddListener(() => { UiButtonAudio.PlayClick(); Hide(); });
        _rewards.onClick.AddListener(() => FurnitureCollectionBook.Open(FurnitureSkinProgress.Recipe));
        _action.onClick.AddListener(PrepareSelected);
        _previous.onClick.AddListener(() => TurnPage(-1));
        _next.onClick.AddListener(() => TurnPage(1));
        foreach (var tile in _dishes) tile.Bind(SelectDish, SetIcon);
        Hide();
    }

    internal void Show(int dish)
    {
        _root.gameObject.SetActive(true);
        Fit();
        SelectDish(KitchenProgress.RequiredLevel(dish) > 0 ? dish : KitchenProgress.Menu[0]);
        MissionAPI.Broadcast(new MissionMessage(MissionEventType.KitchenMenu));
    }

    private void TurnPage(int direction)
    {
        int first = PageStart + direction * PageSize;
        if (first < 0 || first >= KitchenProgress.Menu.Length) return;
        UiButtonAudio.PlayClick();
        SelectDish(KitchenProgress.Menu[first]);
    }

    private void SelectDish(int id)
    {
        _selected = id;
        Refresh();
    }

    internal void Fit()
    {
        if (!Visible) return;
        Rect rect = ((RectTransform)_root.parent).rect;
        var cover = (RectTransform)_page.parent;
        float scale = Mathf.Min((rect.width - 22f) / cover.rect.width, (rect.height - 172f) / cover.rect.height);
        cover.localScale = Vector3.one * Mathf.Clamp(scale, 0.1f, 1f);
    }

    internal void Hide() => _root.gameObject.SetActive(false);

    // 菜格、详情和升级提示共用同一份图标。快速翻页时忽略已经换菜的格子。
    internal async void SetIcon(Image image, int item)
    {
        if (_shown.TryGetValue(image, out int current) && current == item) return;
        _shown[image] = item;
        image.enabled = false;
        if (!_icons.TryGetValue(item, out var task))
        {
            task = LoadIcon(item);
            _icons.Add(item, task);
        }
        Sprite sprite = await task;
        if (image == null || !_shown.TryGetValue(image, out current) || current != item) return;
        image.sprite = sprite;
        image.enabled = sprite != null;
    }

    private async Task<Sprite> LoadIcon(int item)
    {
        string tag = $"{_resourceTag}.{item}";
        string path = DataTableMananger.GetInstance().Tables.ItemTable.Get(item).Icon;
        Sprite sprite = await GameManager.Resource.LoadResource<Sprite>(path, tag);
        if (_resourceTag == null && GameManager.Resource != null) GameManager.Resource.Release(tag);
        return sprite;
    }

    internal void Refresh()
    {
        if (!Visible) return;
        KitchenProgress progress = _player.Kitchen;
        _caption.text = $"喵家食厅    {KitchenUi.LevelText(progress.Level)}";
        _experience.text = progress.ExperienceText;
        _experienceSlider.SetValueWithoutNotify(progress.Fraction);
        int first = PageStart;
        _previous.interactable = first > 0;
        _next.interactable = first + PageSize < KitchenProgress.Menu.Length;
        for (int i = 0; i < PageSize; i++)
        {
            int index = first + i;
            _dishes[i].SetData(index < KitchenProgress.Menu.Length ? KitchenProgress.Menu[index] : 0, progress);
        }

        cfg.Kitchen recipe = KitchenProgress.Recipe(_selected);
        if (recipe == null) return;
        var prep = new KitchenPreparation(recipe, _player);
        _dishName.text = recipe.Name;
        _flavor.text = DataTableMananger.GetInstance().Tables.ItemTable.Get(_selected).Desc;
        SetIcon(_preview, _selected);
        for (int i = 0; i < _slots.Length; i++)
        {
            var slot = _slots[i];
            slot.Card.gameObject.SetActive(i < prep.Slots.Count);
            if (i >= prep.Slots.Count) continue;
            var info = prep.Slots[i];
            SetIcon(slot.Icon, info.Item);
            slot.Name.text = KitchenProgress.Name(info.Item);
            bool raw = info.Item == 7100 || info.Item == 7101;
            slot.Status.color = info.Missing ? KitchenUi.Red : KitchenUi.Jade;
            slot.Status.text = info.Missing ? "还缺 1 份" : raw ? "先切块" : $"有 {_player.GetItemCount(info.Item)} 份";
        }

        bool unlocked = progress.CanMake(_selected);
        var step = prep.NextStep;
        _actionText.text = !unlocked ? "尚未解锁" : step switch
        {
            KitchenPreparation.Step.WaitForStove => "去看灶台",
            KitchenPreparation.Step.WaitForBoard => "去看砧板",
            KitchenPreparation.Step.MissingIngredients => "食材不足",
            KitchenPreparation.Step.Cut => "鸡肉上砧板",
            _ => "配好上灶"
        };
        _action.interactable = unlocked && step != KitchenPreparation.Step.MissingIngredients;
    }

    private void PrepareSelected()
    {
        if (!Visible || !_player.Kitchen.CanMake(_selected)) return;
        cfg.Kitchen recipe = KitchenProgress.Recipe(_selected);
        KitchenPreparation plan = new KitchenPreparation(recipe, _player);
        if (plan.NextStep == KitchenPreparation.Step.MissingIngredients)
        {
            Refresh();
            return;
        }
        UiButtonAudio.PlayClick();
        _prepare(plan);
    }

    public void Dispose()
    {
        // 尚在加载的图标由 LoadIcon 在完成时释放。
        if (GameManager.Resource != null)
        {
            foreach (var entry in _icons)
                if (entry.Value.IsCompleted) GameManager.Resource.Release($"{_resourceTag}.{entry.Key}");
        }
        _resourceTag = null;
        _icons.Clear();
        _shown.Clear();
    }
}
