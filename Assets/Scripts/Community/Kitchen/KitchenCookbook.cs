using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static KitchenUi;

/// <summary>食谱、解锁预览、备料清单。复用十个菜格和四个备料位，切菜时不反复创建物体。</summary>
internal sealed class KitchenCookbook
{
    private sealed class Dish
    {
        internal KitchenCard Card;
        internal Image Icon;
        internal Text Name;
        internal Text Badge;
        internal KitchenCard Tag;
    }

    private sealed class Ingredient
    {
        internal KitchenCard Card;
        internal Image Icon;
        internal Text Name;
        internal Text Status;
    }

    private readonly Dish[] _dishes = new Dish[KitchenProgress.Menu.Length];
    private readonly Ingredient[] _slots = new Ingredient[KitchenBackgroundWork.HearthMaterialSlotCount];
    private readonly Dictionary<Image, LotteryPresentation> _art = new Dictionary<Image, LotteryPresentation>();
    private readonly GameObject _overlay;
    private readonly RectTransform _page;
    private readonly Action<cfg.Kitchen, KitchenPreparation> _prepare;
    private readonly Text _caption, _experience, _dishName, _flavor, _status, _hint, _actionText, _balance;
    private readonly KitchenCard _actionFace;
    private readonly Button _action;
    private readonly Image _preview;
    private int _selected;
    private int _price;
    private readonly PlayerInfoManager _player = PlayerInfoManager.GetInstance();

    internal bool Visible => _overlay.activeSelf;

    internal KitchenCookbook(Transform root, Font font,
        Action<cfg.Kitchen, KitchenPreparation> prepare, Action<Image> chef)
    {
        _prepare = prepare;
        var backdrop = Rect(root, "RecipeBook", 0, 0, 0, 0);
        backdrop.anchorMin = Vector2.zero;
        backdrop.anchorMax = Vector2.one;
        var shade = backdrop.gameObject.AddComponent<Image>();
        shade.color = new Color(0.13f, 0.075f, 0.035f, 0.66f);
        _overlay = backdrop.gameObject;
        Tap(shade, Hide);
        var cover = Card(backdrop, "Cover", 0, -12, 694, 1080, 42, Rgb(0xBD683C), Rgb(0xA14B2A), Cocoa);
        cover.raycastTarget = true;
        // 接住纸面空白位置的点击，点纸面外才合上食谱。
        cover.gameObject.AddComponent<Button>().transition = Selectable.Transition.None;
        _page = Card(cover.transform, "Page", 0, 3, 670, 1054, 35,
            Rgb(0xFFF9E6), Rgb(0xFFEAC4), Rgb(0xE2AD66)).rectTransform;
        chef(Icon(_page, "Chef", -265, 457, 108));
        _caption = Label(_page, font, "喵家食谱", -74, 477, 262, 53, 35, Cocoa, TextAnchor.MiddleLeft);
        FurnitureCollectionBook.AddEntry(_page, font, 126, 477, FurnitureSkinProgress.Recipe);
        _experience = Label(_page, font, "", 2, 435, 412, 37, 21, Jade, TextAnchor.MiddleLeft);
        var close = Card(_page, "CloseBook", 258, 466, 104, 59, 26,
            Rgb(0xFFE9BC), Rgb(0xFFD18B), Rgb(0xC98548));
        Label(close.transform, font, "合上", 0, 1, 90, 44, 23, Cocoa);
        Tap(close, () => { UiButtonAudio.PlayClick(); Hide(); });

        for (int i = 0; i < _dishes.Length; i++)
        {
            int id = KitchenProgress.Menu[i];
            var it = _dishes[i] = new Dish();
            it.Card = Card(_page, "Dish" + id, (i % 5 - 2) * 124, 326 - i / 5 * 148,
                117, 139, 18, Paper, Paper, Copper);
            it.Icon = Icon(it.Card.transform, "Dish", 0, 11, 98);
            it.Name = Label(it.Card.transform, font, KitchenProgress.Name(id), 0, -46, 113, 30, 18, Cocoa);
            it.Tag = Card(it.Card.transform, "Tier", -31, 52, 52, 27, 13, Jade, Jade);
            it.Badge = Label(it.Tag.transform, font, "", 0, 0, 50, 26, 15, Color.white);
            Tap(it.Card, () =>
            {
                UiButtonAudio.PlayClick();
                _selected = id;
                Refresh();
            });
        }

        var pad = Card(_page, "Recipe", 0, -133, 618, 439, 23,
            Rgb(0xFFFDF4), Rgb(0xFFF7E5), Rgb(0xE2BC80));
        _preview = Icon(pad.transform, "Dish", -216, 126, 159);
        _dishName = Label(pad.transform, font, "", 47, 162, 350, 51, 32, Cocoa, TextAnchor.MiddleLeft);
        _status = Label(pad.transform, font, "", 72, 119, 398, 38, 21, Jade, TextAnchor.MiddleLeft);
        _flavor = Label(pad.transform, font, "", 84, 72, 424, 61, 18, Rgb(0x946047), TextAnchor.MiddleLeft);
        for (int i = 0; i < _slots.Length; i++)
        {
            var slot = _slots[i] = new Ingredient();
            slot.Card = Card(pad.transform, "Ingredient" + i, 0, -47, 135, 154, 17,
                Paper, Paper, Rgb(0xEBC787));
            slot.Icon = Icon(slot.Card.transform, "Ingredient", 0, 26, 82);
            slot.Name = Label(slot.Card.transform, font, "", 0, -23, 130, 32, 20, Cocoa);
            slot.Status = Label(slot.Card.transform, font, "", 0, -53, 126, 32, 17, Jade);
        }

        _hint = Label(pad.transform, font, "", 0, -168, 585, 64, 20, Cocoa);
        _balance = Label(_page, font, "", -159, -405, 283, 76, 21, Copper, TextAnchor.MiddleLeft);
        _actionFace = Card(_page, "Prepare", 142, -404, 321, 76, 30, Jade, Jade);
        _actionText = Label(_actionFace.transform, font, "", 0, 2, 293, 56, 26, Color.white);
        _action = Tap(_actionFace, PrepareSelected);
        Label(_page, font, "上菜 +1 经验   ·   完美菜额外 +1   ·   整桌完成再 +2", 0, -484, 625, 42, 19, Rgb(0x945E3D));
        Hide();
    }

    internal void Show(int dish)
    {
        _selected = KitchenProgress.RequiredLevel(dish) > 0 ? dish : KitchenProgress.Menu[0];
        _overlay.SetActive(true);
        _overlay.transform.SetAsLastSibling();
        Fit();
        Refresh();
        MissionAPI.Broadcast(new MissionMessage(MissionEventType.KitchenMenu));
    }

    internal void Fit()
    {
        if (!Visible) return;
        Rect rect = ((RectTransform)_overlay.transform.parent).rect;
        float scale = Mathf.Min(1f, Mathf.Min((rect.width - 22f) / 694f, (rect.height - 172f) / 1080f));
        _page.parent.localScale = Vector3.one * Mathf.Max(0.1f, scale);
    }

    internal void Hide() => _overlay.SetActive(false);

    internal void SetIcon(Image image, int item)
    {
        if (!_art.TryGetValue(image, out var art))
        {
            art = new LotteryPresentation();
            _art.Add(image, art);
        }
        art.ShowIcon(image, item, image.rectTransform.sizeDelta.x);
    }

    internal void Refresh()
    {
        if (!Visible) return;
        KitchenProgress p = _player.Kitchen;
        _caption.text = $"喵家食谱    {p.Level} 级";
        _experience.text = p.IsMax ? "招牌食堂    全部菜谱已解锁" :
            $"{p.ExperienceText}    下一级再学两道";
        _player.TryGetCurrentTurnKitchenOrders(out var orders);
        int waiting = 0;
        if (orders != null)
            foreach (var order in orders)
                if (!order.isCompleted && order.TryGetCurrentRequiredDish(out int next) && next == _selected) waiting++;

        for (int i = 0; i < _dishes.Length; i++)
        {
            int id = KitchenProgress.Menu[i];
            var tile = _dishes[i];
            bool open = p.CanMake(id);
            bool current = _selected == id;
            tile.Card.Paint(18, current ? Rgb(0xFFF5B1) : open ? Color.white : Rgb(0xF2E8D4),
                current ? Rgb(0xFFD27C) : open ? Rgb(0xFFEDBE) : Rgb(0xE1D5C0),
                current ? Rgb(0xC05A25) : open ? Rgb(0xDEB572) : Rgb(0xCDBDA1));
            SetIcon(tile.Icon, id);
            tile.Name.color = open ? Cocoa : Rgb(0x897C6A);
            tile.Icon.color = open ? Color.white : new Color(0.78f, 0.75f, 0.7f, 0.55f);
            tile.Badge.text = !open ? $"{KitchenProgress.RequiredLevel(id)} 级" : p.HasCooked(id) ? "做过" : "新";
            var ink = open ? (p.HasCooked(id) ? Jade : Red) : Rgb(0x907A68);
            tile.Tag.Paint(13, ink, ink, default);
        }

        cfg.Kitchen recipe = KitchenProgress.Recipe(_selected);
        if (recipe == null) return;
        var prep = new KitchenPreparation(recipe, _player);
        _price = prep.Price;
        bool unlocked = p.CanMake(_selected);
        _dishName.text = recipe.Name;
        _flavor.text = DataTableMananger.GetInstance().Tables.ItemTable.Get(_selected).Desc;
        SetIcon(_preview, _selected);
        _status.text = !unlocked ? $"食堂 {KitchenProgress.RequiredLevel(_selected)} 级可学" :
            $"完美率 {prep.PerfectRate:P0}    " + (waiting > 0 ? $"{waiting} 桌正等这道菜" : "今日可试做");
        for (int i = 0; i < _slots.Length; i++)
        {
            var slot = _slots[i];
            slot.Card.gameObject.SetActive(i < prep.Slots.Count);
            if (i >= prep.Slots.Count) continue;
            var info = prep.Slots[i];
            slot.Card.rectTransform.anchoredPosition = new Vector2((i - (prep.Slots.Count - 1) * 0.5f) * 145, -47);
            slot.Card.Paint(17, Rgb(0xFFFAEA), info.Missing ? Rgb(0xFFE4C9) : Rgb(0xEBF6DE),
                info.Missing ? Rgb(0xE39C71) : Rgb(0xA8C998));
            SetIcon(slot.Icon, info.Item);
            string ingredient = KitchenProgress.Name(info.Item);
            slot.Name.text = ingredient;
            bool raw = info.Item == 7100 || info.Item == 7101;
            slot.Status.color = info.Missing ? Red : Jade;
            slot.Status.text = info.Missing ? "还缺 1 份" : raw ? "先切块" : $"有 {_player.GetItemCount(info.Item)} 份";
        }

        _balance.text = $"手头有 {_player.SimulationCoins} 模拟币\n" +
            (_player.GetItemCount(_selected) + _player.GetItemCount(_selected + 1) > 0 ? "冰箱里已有成品" : "按一份菜备料");
        var step = prep.NextStep;
        string nextStep;
        if (!unlocked)
        {
            nextStep = "尚未解锁";
            _hint.text = "按客人点的菜上桌，积攒经验学新菜。";
        }
        else if (step == KitchenPreparation.Step.WaitForStove)
        {
            nextStep = "去看灶台";
            _hint.text = "灶台上还有一道菜，出锅后记得及时收好。";
        }
        else if (step == KitchenPreparation.Step.WaitForBoard)
        {
            nextStep = "去看砧板";
            _hint.text = "砧板上还有食材，先取出来再配菜吧。";
        }
        else if (step == KitchenPreparation.Step.Purchase)
        {
            nextStep = $"补齐 · {_price} 模拟币";
            _hint.text = prep.NeedsKnife ? "只补缺少的普通食材，鸡肉买回来要先切块。" :
                prep.Slots.Exists(slot => slot.Missing && slot.Item == 7106) ?
                    "也可以先去砧板处理渔获，一条鱼能切出三份优质鲜鱼。" :
                    $"还缺 {prep.Slots.FindAll(s => s.Missing).Count} 份食材，只补普通品质。";
        }
        else if (step == KitchenPreparation.Step.Cut)
        {
            nextStep = "鸡肉上砧板";
            _hint.text = "切好后取出鸡肉块，再回到食谱配菜。";
        }
        else
        {
            nextStep = "配好上灶";
            _hint.text = prep.QualityCount > 0 ? $"本次会用到 {prep.QualityCount} 份优质食材，已计入完美率。" :
                "优先用普通食材。放好后可换成优质食材，提高完美率。";
        }
        bool buy = unlocked && step == KitchenPreparation.Step.Purchase;
        _actionText.text = nextStep;
        _action.interactable = unlocked && (!buy || _player.SimulationCoins >= _price);
        if (buy && !_action.interactable) _hint.text = $"还差 {_price - _player.SimulationCoins} 模拟币。";
        _actionFace.Paint(30, buy ? Rgb(0xF9AC43) : Rgb(0x53B78B),
            buy ? Rgb(0xD66C26) : Jade, buy ? Rgb(0x9C5029) : Rgb(0x20553E));
    }

    private void PrepareSelected()
    {
        if (!Visible || !_player.Kitchen.CanMake(_selected)) return;
        cfg.Kitchen recipe = KitchenProgress.Recipe(_selected);
        KitchenPreparation plan = new KitchenPreparation(recipe, _player);
        if (plan.Price != _price)
        {
            Refresh();
            return;
        }
        UiButtonAudio.PlayClick();
        _prepare(recipe, plan);
    }

    public void Dispose()
    {
        foreach (var image in _art.Values) image.Clear();
        _art.Clear();
    }
}
