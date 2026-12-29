using System.Collections;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public partial class KitchenView
{
    [Header("食堂等级")]
    [SerializeField] private Button _levelButton;
    [SerializeField] private Text _levelLabel;
    [SerializeField] private Text _experienceLabel;
    [SerializeField] private Slider _experienceSlider;
    [SerializeField] private RectTransform _interior;
    [SerializeField] private Text _tableCount;

    [Header("升级提示")]
    [SerializeField] private RectTransform _lesson;
    [SerializeField] private Text _lessonTitle;
    [SerializeField] private Button[] _lessonButtons;
    [SerializeField] private Image[] _lessonArt;
    [SerializeField] private Text[] _lessonNames;

    private int _newLevel;
    private bool _preparing;
    private int _workFlags = -1;

    private void BindCanteen()
    {
        _book.Bind(PrepareFromBook);
        _experienceSlider.interactable = false;
        FitKitchen();
        UiButtonAudio.Bind(_levelButton, OpenCookbook);
        for (int i = 0; i < _lessonButtons.Length; i++)
        {
            int slot = i;
            _lessonButtons[i].onClick.AddListener(() =>
            {
                UiButtonAudio.PlayClick();
                OpenDish(KitchenProgress.Menu[(_newLevel - 1) * 2 + slot]);
            });
        }
        _lesson.gameObject.SetActive(false);
    }

    private void OnRectTransformDimensionsChange()
    {
        if (_interior != null && _tableCount != null) FitKitchen();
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

    private void RefreshStationBackdrop()
    {
        bool kitchen = !_isInventoryViewVisible && !_isCuttingViewVisible && !_isHearthViewVisible;
        _levelButton.gameObject.SetActive(kitchen);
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
        _book.Show(dish);
    }

    private void RefreshKitchenSign()
    {
        KitchenProgress progress = PlayerInfoManager.GetInstance().Kitchen;
        _levelLabel.text = $"喵家食堂   {KitchenUi.LevelText(progress.Level)}";
        _experienceLabel.text = progress.ExperienceText;
        _experienceSlider.SetValueWithoutNotify(progress.Fraction);
        _book.Refresh();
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

    private void PrepareFromBook(KitchenPreparation plan)
    {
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
        else if (step == KitchenPreparation.Step.Cut)
        {
            _book.Hide();
            OnClickCutting();
            OnSelectCuttingInventoryItem(plan.Chicken);
        }
        else if (step == KitchenPreparation.Step.Place)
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
