using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class AchievementView : UIBasePanel
{
    private const int ItemsPerPage = 6;

    [SerializeField] private Text _txtFinished;      // 已完成文本, 格式: "已完成：{0} / {1}"
    [SerializeField] private Text _txtCurrentPage;   // 当前页码
    [SerializeField] private Text _txtMaxPage;       // 最大页码
    [SerializeField] private Button _btnLeft;        // 上一页
    [SerializeField] private Button _btnRight;       // 下一页

    [SerializeField] private AchievementItem[] _items;   // 共 6 个

    private readonly List<cfg.Achievement> _achievements = new List<cfg.Achievement>();
    private int _currentPage = 1;
    private int _finishedCount;
    private bool _isUiReady;
    private PlayerInfoData _run;

    private void Awake()
    {
        EnsureItems();
        _isUiReady = HasValidUiReferences();
        if (!_isUiReady)
        {
            enabled = false;
            return;
        }

        _btnLeft.onClick.AddListener(ShowPreviousPage);
        _btnRight.onClick.AddListener(ShowNextPage);
    }

    protected override void InitHandle(OpenUIParam param)
    {
        base.InitHandle(param);
        _run = param?.data as PlayerInfoData;
        _currentPage = 1;
        RefreshAchievements();
    }

    protected override void CloseHandle()
    {
        _run = null;
        base.CloseHandle();
        if (Launcher.Instance != null)
        {
            Launcher.Instance.ReturnToLauncherMenu();
        }
    }

    protected override void OnDestroy()
    {
        if (_btnLeft != null)
        {
            _btnLeft.onClick.RemoveListener(ShowPreviousPage);
        }

        if (_btnRight != null)
        {
            _btnRight.onClick.RemoveListener(ShowNextPage);
        }

        base.OnDestroy();
    }

    public override string GetPanelName()
    {
        return GlobalDefine.AchievementView;
    }

    private void RefreshAchievements()
    {
        if (!_isUiReady)
        {
            return;
        }

        _achievements.Clear();
        _finishedCount = 0;
        cfg.Tables tables = DataTableMananger.GetInstance().Tables;
        if (tables?.AchievementTable == null)
        {
            Debug.LogError("成就配置未加载", this);
            _currentPage = 1;
            RefreshPage();
            return;
        }

        IReadOnlyList<cfg.Achievement> achievements = tables.AchievementTable.DataList;
        for (int i = 0; i < achievements.Count; i++)
        {
            cfg.Achievement achievement = achievements[i];
            if (achievement == null)
            {
                continue;
            }

            // 未发现的成就不占行、不计总数，翻页和点数也不会暗示其存在。
            bool earned = IsFinished(achievement);
            if (!earned && AchievementProgress.IsSecret(achievement)) continue;
            _achievements.Add(achievement);
            if (earned)
            {
                _finishedCount++;
            }
        }

        // 让已发现的隐藏成就排在普通成就前面。
        _achievements.Sort((left, right) =>
        {
            int first = AchievementProgress.IsSecret(right).CompareTo(AchievementProgress.IsSecret(left));
            return first != 0 ? first : left.Id.CompareTo(right.Id);
        });
        _currentPage = Mathf.Clamp(_currentPage, 1, GetMaxPage());
        RefreshPage();
    }

    private void ShowPreviousPage()
    {
        if (_currentPage <= 1)
        {
            return;
        }

        _currentPage--;
        RefreshPage();
    }

    private void ShowNextPage()
    {
        if (_currentPage >= GetMaxPage())
        {
            return;
        }

        _currentPage++;
        RefreshPage();
    }

    private void RefreshPage()
    {
        int firstIndex = (_currentPage - 1) * _items.Length;
        for (int i = 0; i < _items.Length; i++)
        {
            int achievementIndex = firstIndex + i;
            if (achievementIndex >= _achievements.Count)
            {
                _items[i].Clear();
                continue;
            }

            cfg.Achievement achievement = _achievements[achievementIndex];
            bool finished = IsFinished(achievement);
            _items[i].SetData(achievement, finished,
                finished ? null : AchievementProgress.PublicProgress(achievement, _run));
        }

        _txtFinished.text = string.Format("已完成：{0} / {1}", _finishedCount, _achievements.Count);
        _txtCurrentPage.text = _currentPage.ToString();
        _txtMaxPage.text = GetMaxPage().ToString();
        _btnLeft.interactable = _currentPage > 1;
        _btnRight.interactable = _currentPage < GetMaxPage();
    }

    private int GetMaxPage()
    {
        if (_items == null || _items.Length == 0)
        {
            return 1;
        }

        return Mathf.Max(1, Mathf.CeilToInt((float)_achievements.Count / _items.Length));
    }

    private void EnsureItems()
    {
        if (_items != null && _items.Length > 0)
        {
            return;
        }

        _items = GetComponentsInChildren<AchievementItem>(true);
    }

    private bool HasValidUiReferences()
    {
        if (_txtFinished != null &&
            _txtCurrentPage != null &&
            _txtMaxPage != null &&
            _btnLeft != null &&
            _btnRight != null &&
            _items != null &&
            _items.Length == ItemsPerPage)
        {
            return true;
        }

        Debug.LogError("成就界面引用不完整，需要页码文本、左右翻页按钮和 6 个成就条目", this);
        return false;
    }

    private static bool IsFinished(cfg.Achievement achievement)
    {
        if (achievement.Condition == StoryMissions.AchievementCondition)
            return GlobalInfoManager.GetInstance().HasStoryAchievement(achievement.Id);

        if (achievement.Condition == SpecialLottery.AchievementCondition)
            return GlobalInfoManager.GetInstance().StarAchievementGranted;

        return GlobalInfoManager.GetInstance().HasAchievement(achievement.Id);
    }
}
