using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using static KitchenUi;

public partial class KitchenView
{
    private Text _levelLabel, _experienceLabel, _nextDishes;
    private RectTransform _experienceBar;
    private RectTransform _interior;
    private Text _tableCount;
    private Image _chef;
    private Image _bookChef;
    private int _selectedRecipe;
    private int _newLevel;
    private bool _preparing;
    private RectTransform _lesson;
    private Text _lessonTitle;
    private readonly Image[] _lessonArt = new Image[2];
    private readonly Text[] _lessonNames = new Text[2];
    private int _workFlags = -1;
    private StationFooter _stoveFooter, _boardFooter;

    private sealed class StationFooter
    {
        internal Text Hint, Action;
        internal int Seconds;
        internal void Set(string text, Color color, string action = "翻菜谱")
        {
            Hint.text = text;
            Hint.color = color;
            Action.text = action;
        }
    }

    private void BuildCanteen()
    {
        Font font = _txtMatLeft.font;
        // 厨房原画固定为 750 × 1334，外围只延展墙面，避免长屏点到背后的主菜单。
        var wall = Card(transform, "KitchenWall", 0, 0, 0, 0, 0, Rgb(0xFFEBBC), Rgb(0x924526));
        wall.raycastTarget = true;
        wall.rectTransform.anchorMin = Vector2.zero;
        wall.rectTransform.anchorMax = Vector2.one;
        wall.rectTransform.SetAsFirstSibling();
        _interior = (RectTransform)transform.Find("Bg");
        _tableCount = Label(transform, font, "", 0, 0, 614, 50, 23, Paper);
        FitKitchen();
        Transform kitchen = _btnMenu.transform.parent;
        _chef = Icon(kitchen, "WindowChef", 10, 201, 128);
        AddStationName(_btnInventory, "冰箱", 116, font);
        AddStationName(_btnCutting, "砧板", 65, font);
        AddStationName(_btnHearth, "灶台", 79, font);
        AddStationName(_btnMenu, "菜谱", -49, font);

        var plate = Card(kitchen, "KitchenLevel", 0, -371, 421, 109, 25, Paper, Rgb(0xFFDB9C), Copper);
        Tap(plate, () => { UiButtonAudio.PlayClick(); OpenCookbook(); });
        _levelLabel = Label(plate.transform, font, "", -77, 28, 221, 44, 26, Cocoa, TextAnchor.MiddleLeft);
        _experienceLabel = Label(plate.transform, font, "", 116, 28, 140, 39, 20, Jade, TextAnchor.MiddleRight);
        var track = Card(plate.transform, "Track", 0, 1, 377, 15, 7,
            Rgb(0xD4A065), Rgb(0xECC68A), Rgb(0xC79159));
        _experienceBar = Card(track.transform, "Experience", 2, 0, 373, 11, 5,
            Rgb(0x71D89C), Jade).rectTransform;
        _experienceBar.anchorMin = _experienceBar.anchorMax = _experienceBar.pivot = new Vector2(0, 0.5f);
        _nextDishes = Label(plate.transform, font, "", 0, -26, 391, 39, 21, Cocoa);

        AddStationFooter(_inventoryView, "轻点食材查看详情，按菜谱可补齐缺料。", font, OnClickCloseInventory);
        _boardFooter = AddStationFooter(_cuttingView, "", font, OnClickCloseCutting);
        _stoveFooter = AddStationFooter(_hearthView, "", font, OnClickCloseHearth);

        _book = new KitchenCookbook(transform, font, PrepareFromBook, img => _bookChef = img);
        BuildLesson(kitchen, font);
        LoadChef();
    }

    private void OnRectTransformDimensionsChange()
    {
        if (_tableCount != null) FitKitchen();
    }

    private void FitKitchen()
    {
        var size = ((RectTransform)transform).rect.size;
        if (size.x <= 0 || size.y <= 0) return;
        float scale = Mathf.Min(size.x / 750, size.y / 1334);
        _interior.localScale = Vector3.one * scale;
        float lowerMargin = (size.y - 1334 * scale) * 0.5f;
        _tableCount.gameObject.SetActive(lowerMargin > 85 * scale);
        _tableCount.rectTransform.localScale = Vector3.one * scale;
        _tableCount.rectTransform.anchoredPosition = Vector2.down * (size.y * 0.5f - lowerMargin * 0.55f);
        _book?.Fit();
    }

    private async void LoadChef()
    {
        Sprite chef = await GameManager.Resource.LoadResource<Sprite>(
            "Assets/Art/Community/SpriteAtlas.spriteatlasv2[host_harbor_chef]", GetInstanceID().ToString());
        if (this == null || chef == null) return;
        _chef.sprite = _bookChef.sprite = chef;
        _chef.enabled = _bookChef.enabled = true;
    }

    private static void AddStationName(Button station, string title, int y, Font font)
    {
        Transform old = station.transform.Find("Button");
        if (old != null) old.gameObject.SetActive(false);
        var tag = Card(station.transform, "StationName", 0, y, 100, 39, 19, Rgb(0x399B83), Jade, Rgb(0x135442));
        Label(tag.transform, font, title, 0, 2, 90, 34, 22, Paper);
    }

    private StationFooter AddStationFooter(GameObject panel, string hint, Font font, UnityEngine.Events.UnityAction close)
    {
        var pad = Card(panel.transform, "Instructions", 0, -333, 601, 158, 30, Paper, Rgb(0xFFECC7), Copper);
        var footer = new StationFooter { Hint = Label(pad.transform, font, hint, 0, 39, 551, 53, 22, Cocoa) };
        var back = Card(pad.transform, "BackToKitchen", -135, -25, 247, 66, 26,
            Rgb(0xFFEAB1), Rgb(0xFFC671), Rgb(0xBC733D));
        Label(back.transform, font, "返回厨房", 0, 1, 224, 51, 25, Cocoa);
        Tap(back, close);
        var menu = Card(pad.transform, "OpenBook", 135, -25, 247, 66, 26,
            Rgb(0x4CB890), Jade, Rgb(0x185944));
        footer.Action = Label(menu.transform, font, "翻菜谱", 0, 1, 224, 51, 25, Paper);
        Tap(menu, () =>
        {
            UiButtonAudio.PlayClick();
            if (panel == _hearthView && Workstation.HearthDishItemId > 0) OnClickCollectHearthDish();
            else if (panel == _cuttingView && Workstation.CutMatRightItemId > 0) OnClickCollectMatRight();
            else if (_selectedRecipe > 0) OpenDish(_selectedRecipe);
            else OpenCookbook();
        });
        return footer;
    }

    private void RefreshBoardHint(bool force)
    {
        if (!_isCuttingViewVisible) return;
        if (IsCuttingInProgress)
        {
            int seconds = Mathf.CeilToInt(KitchenBackgroundWork.CutDurationSeconds - KitchenBackgroundWork.CuttingElapsedSeconds);
            if (force || seconds != _boardFooter.Seconds)
                _boardFooter.Set($"正在切配，还要 {Mathf.Max(1, seconds)} 秒", Jade);
            _boardFooter.Seconds = seconds;
        }
        else if (Workstation.CutMatRightItemId > 0)
        {
            string output = KitchenProgress.Name(Workstation.CutMatRightItemId);
            _boardFooter.Set(output + (Workstation.CutMatRightItemId == 7107 ? " ×3" : "") + " 切好了！", Jade, "取出食材");
        }
        else if (Workstation.CutMatLeftItemId > 0)
        {
            var fish = DataTableMananger.GetInstance().Tables.FishTable.GetOrDefault(Workstation.CutMatLeftItemId);
            if (fish != null)
                _boardFooter.Set($"消耗一条{fish.Name}（原价 {fish.Price}），切成三份优质鲜鱼。", fish.Rarity > 1 ? Red : Copper);
            else _boardFooter.Set("点切菜，把鸡肉切成小块。", Cocoa);
        }
        else _boardFooter.Set("鸡肉切成块，整条渔获可切出三份优质鲜鱼。", Cocoa);
    }

    private void RefreshStoveHint(bool force)
    {
        if (!_isHearthViewVisible) return;
        if (IsCookingInProgress || IsHearthDishSpoilInProgress && Workstation.HearthDishItemId > 0)
        {
            float remaining = IsCookingInProgress ?
                KitchenBackgroundWork.CookDurationSeconds - KitchenBackgroundWork.CookingElapsedSeconds :
                KitchenBackgroundWork.DishSpoilDurationSeconds - KitchenBackgroundWork.DishSpoilElapsedSeconds;
            int seconds = Mathf.Max(1, Mathf.CeilToInt(remaining));
            if (!force && _stoveFooter.Seconds == seconds) return;
            _stoveFooter.Seconds = seconds;
            if (IsCookingInProgress) _stoveFooter.Set($"锅里正香，还有 {seconds} 秒出锅", Jade);
            else _stoveFooter.Set($"出锅啦！还有 {seconds} 秒就要糊了", seconds <= 5 ? Red : Copper, "收菜");
        }
        else if (Workstation.HearthDishItemId > 0)
            _stoveFooter.Set(KitchenProgress.Name(Workstation.HearthDishItemId) + "，先把锅腾出来吧。", Copper, "收菜");
        else if (KitchenCookRecipeCatalog.TryMatchCookRecipe(Workstation.HearthMatSlotItemIds, out var recipe, out var used))
        {
            if (!PlayerInfoManager.GetInstance().Kitchen.CanMake(recipe.OutputItemId))
            {
                _stoveFooter.Set($"{recipe.Name} 要到食堂 {KitchenProgress.RequiredLevel(recipe.OutputItemId)} 级才能做。", Copper);
                return;
            }
            int quality = used.FindAll(KitchenIngredientRules.IsPremiumTierItemId).Count;
            float rate = Mathf.Clamp01(recipe.BasePerfectRate + recipe.PremiumPerfectBonus * quality);
            _stoveFooter.Set($"{recipe.Name}   ·   完美率 {rate:P0}   ·   点烹饪开火", Jade);
        }
        else if (KitchenCookRecipeCatalog.HasMinimumCookMaterials(Workstation.HearthMatSlotItemIds, out _))
            _stoveFooter.Set("这几样搭配不上菜谱，直接开火会做成乱炖。", Red);
        else _stoveFooter.Set("按菜谱放入食材，点灶上的食材可以取回。", Cocoa);
    }

    private void RefreshStationBackdrop()
    {
        bool kitchen = !_isInventoryViewVisible && !_isCuttingViewVisible && !_isHearthViewVisible;
        _levelLabel.transform.parent.gameObject.SetActive(kitchen);
        _btnMenu.gameObject.SetActive(kitchen);
        if (!kitchen) _lesson.gameObject.SetActive(false);
        _btnBack.gameObject.SetActive(kitchen);
    }

    private void OpenCookbook()
    {
        if (PlayerInfoManager.GetInstance().TryGetCurrentTurnKitchenOrders(out var orders))
        {
            foreach (var order in orders)
            {
                if (!order.isCompleted && order.TryGetCurrentRequiredDish(out int next))
                {
                    OpenDish(next);
                    return;
                }
            }
        }
        OpenDish(KitchenProgress.Menu[0]);
    }

    private void OpenDish(int dish)
    {
        SetHearthViewVisible(false);
        SetCuttingViewVisible(false);
        SetInventoryViewVisible(false);
        _lesson.gameObject.SetActive(false);
        _selectedRecipe = dish;
        _book.Show(dish);
    }

    private void RefreshKitchenSign()
    {
        KitchenProgress progress = PlayerInfoManager.GetInstance().Kitchen;
        _levelLabel.text = $"喵家食堂   {progress.Level} 级";
        _experienceLabel.text = progress.ExperienceText;
        _experienceBar.sizeDelta = new Vector2(373 * progress.Fraction, 11);
        int index = (progress.Level - (_newLevel == progress.Level ? 1 : 0)) * 2;
        _nextDishes.text = index >= KitchenProgress.Menu.Length ? "十道招牌菜都学会啦" :
            (_newLevel == progress.Level ? "新学会 · " : "下一级 · ") +
            KitchenProgress.Name(KitchenProgress.Menu[index]) + "、" + KitchenProgress.Name(KitchenProgress.Menu[index + 1]);
        _book.Refresh();
    }

    private void BuildLesson(Transform kitchen, Font font)
    {
        _lesson = Card(kitchen, "NewDishes", 0, 187, 325, 209, 26,
            Paper, Rgb(0xFFE3A7), Copper).rectTransform;
        var header = Card(_lesson, "Ribbon", 0, 81, 281, 46, 21,
            Rgb(0xE4763F), Red, Rgb(0x823E23));
        _lessonTitle = Label(header.transform, font, "", 0, 1, 262, 39, 23, Color.white);
        for (int i = 0; i < _lessonArt.Length; i++)
        {
            int slot = i;
            var tile = Card(_lesson, "Recipe", (2 * i - 1) * 76, -19, 142, 137, 16,
                Color.white, Paper, Rgb(0xD49D60));
            _lessonArt[i] = Icon(tile.transform, "Dish", 0, 13, 108);
            _lessonNames[i] = Label(tile.transform, font, "", 0, -46, 139, 32, 21, Cocoa);
            Tap(tile, () =>
            {
                UiButtonAudio.PlayClick();
                OpenDish(KitchenProgress.Menu[(_newLevel - 1) * 2 + slot]);
            });
        }
        _lesson.gameObject.SetActive(false);
    }

    private void CelebrateLevelUp()
    {
        _newLevel = PlayerInfoManager.GetInstance().Kitchen.Level;
        RefreshKitchenSign();
        StartCoroutine(ShowLesson(_newLevel));
    }

    private IEnumerator ShowLesson(int level)
    {
        // 先让订单报酬完成展示，再在窗口摆新菜，点任意一道就能试做。
        yield return null;
        var ui = UIManager.GetInstance();
        while (ui.HasActiveOrQueuedRewardPanel || ui.GetOpeningPanel(GlobalDefine.DialogueView) != null)
            yield return null;
        if (_book.Visible || !_btnMenu.gameObject.activeSelf || _newLevel != level) yield break;
        _lessonTitle.text = $"食堂升到 {level} 级啦！";
        for (int i = 0; i < _lessonArt.Length; i++)
        {
            int dish = KitchenProgress.Menu[(level - 1) * 2 + i];
            _book.SetIcon(_lessonArt[i], dish);
            _lessonNames[i].text = KitchenProgress.Name(dish);
        }
        _lesson.DOKill();
        _lesson.localScale = Vector3.one * 0.76f;
        _lesson.gameObject.SetActive(true);
        _lesson.DOScale(1f, 0.27f).SetEase(Ease.OutBack).SetLink(gameObject);
        yield return new WaitForSecondsRealtime(4.5f);
        if (_newLevel == level) _lesson.gameObject.SetActive(false);
    }

    private void PrepareFromBook(cfg.Kitchen recipe, KitchenPreparation plan)
    {
        _selectedRecipe = recipe.OutputItemId;
        var step = plan.NextStep;
        if (step == KitchenPreparation.Step.WaitForStove)
        {
            _book.Hide();
            OnClickHearth();
        }
        else if (step == KitchenPreparation.Step.WaitForBoard)
        {
            _book.Hide();
            OnClickCutting();
        }
        else if (step == KitchenPreparation.Step.Purchase)
        {
            _preparing = true;
            try
            {
                KitchenPreparation.BuyMissing(recipe, plan.Price, PlayerInfoManager.GetInstance());
            }
            finally
            {
                _preparing = false;
                RefreshOrderSection();
            }
        }
        else if (step == KitchenPreparation.Step.Cut)
        {
            _book.Hide();
            OnClickCutting();
            OnSelectCuttingInventoryItem(plan.Chicken);
        }
        else if (plan.Slots.Count > 0)
        {
            // 批量配菜只做一次界面刷新，避免每一份食材都重新加载整个冰箱。
            var player = PlayerInfoManager.GetInstance();
            if (plan.Slots.Count > HearthMaterialSlotCount ||
                System.Array.Exists(Workstation.HearthMatSlotItemIds, id => id > 0)) return;
            _preparing = true;
            try
            {
                for (int i = 0; i < plan.Slots.Count; i++)
                {
                    int id = plan.Slots[i].Item;
                    if (!player.TryConsumeItem(id))
                    {
                        ReturnHearthMaterialsToInventoryIfPresent();
                        return;
                    }
                    Workstation.HearthMatSlotItemIds[i] = id;
                }
                _book.Hide();
                OnClickHearth();
            }
            finally
            {
                _preparing = false;
                RefreshOrderSection();
            }
        }
    }
}
