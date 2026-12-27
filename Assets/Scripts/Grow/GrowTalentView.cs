using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GrowTalentView : UIBasePanel
{
    [SerializeField] private Text _txtPoint;
    [SerializeField] private Text _txtProgress;
    [SerializeField] private Button _btnBack;
    [SerializeField] private Button _btnBenefits;
    [SerializeField] private Text _txtPointSources;
    [SerializeField] private GrowItem2[] _items;

    [Header("天赋详情")]
    [SerializeField] private Text _txtName;
    [SerializeField] private Text _txtDetail;
    [SerializeField] private Text _txtNeedPoint;
    [SerializeField] private Button _btnLevelUp;
    [SerializeField] private GameObject _goDetail;

    [SerializeField] private float _unlockHoldDuration = 1.1f;
    [SerializeField] private ScrollRect _scrollRect;

    private Grow2TalentBonuses _bonuses = Grow2TalentBonuses.Empty;
    private Grow2TalentGraph _graph;
    private GrowView2TalentLines _talentLines;
    private readonly Dictionary<int, GrowItem2> _itemMap = new Dictionary<int, GrowItem2>();
    private GrowItem2 _selectedItem;
    private UIButtonLongPressHold _unlockHold;
    private bool _isUnlocking;

    private void Awake()
    {
        if (_items == null || _items.Length == 0)
        {
            _items = GetComponentsInChildren<GrowItem2>(true);
        }

        _btnBenefits.onClick.AddListener(OpenBenefits);
        if (_btnBack != null)
        {
            _btnBack.onClick.AddListener(ClosePanel);
        }

        if (_btnLevelUp != null)
        {
            _unlockHold = _btnLevelUp.GetComponent<UIButtonLongPressHold>();
            if (_unlockHold == null)
            {
                _unlockHold = _btnLevelUp.gameObject.AddComponent<UIButtonLongPressHold>();
            }

            _unlockHold.SetHoldDuration(_unlockHoldDuration);
            _unlockHold.HoldProgressChanged += OnUnlockHoldProgress;
            _unlockHold.HoldCompleted += OnUnlockHoldCompleted;
            _unlockHold.HoldCancelled += OnUnlockHoldCancelled;
        }

        if (_goDetail != null)
        {
            _goDetail.SetActive(false);
        }
    }

    protected override void ShowHandle()
    {
        GlobalInfoManager globalInfoManager = GlobalInfoManager.GetInstance();
        globalInfoManager.GlobalInfoChanged -= OnGlobalInfoChanged;
        globalInfoManager.GlobalInfoChanged += OnGlobalInfoChanged;
        if (_graph == null)
        {
            InitializeItems();
        }

        if (_scrollRect != null)
        {
            _scrollRect.StopMovement();
            _scrollRect.verticalNormalizedPosition = 1f;
        }

        if (_itemMap.TryGetValue(Grow2TalentEffectSystem.TimeEchoTalentId, out GrowItem2 first))
        {
            OnItemDetailClicked(first);
        }
    }

    protected override void HideHandle()
    {
        GlobalInfoManager.GetInstance().GlobalInfoChanged -= OnGlobalInfoChanged;
        CancelUnlockHold();
    }

    protected override void CloseHandle()
    {
        base.CloseHandle();
        if (Launcher.Instance != null)
        {
            Launcher.Instance.ReturnToLauncherMenu();
        }
    }

    protected override void OnDestroy()
    {
        GlobalInfoManager.GetInstance().GlobalInfoChanged -= OnGlobalInfoChanged;
        _btnBenefits.onClick.RemoveListener(OpenBenefits);
        if (_btnBack != null)
        {
            _btnBack.onClick.RemoveListener(ClosePanel);
        }

        if (_unlockHold != null)
        {
            _unlockHold.HoldProgressChanged -= OnUnlockHoldProgress;
            _unlockHold.HoldCompleted -= OnUnlockHoldCompleted;
            _unlockHold.HoldCancelled -= OnUnlockHoldCancelled;
        }

        base.OnDestroy();
    }

    public override string GetPanelName()
    {
        return GlobalDefine.GrowView2;
    }

    private void InitializeItems()
    {
        cfg.Tables tables = DataTableMananger.GetInstance().Tables;
        if (tables?.Grow2Table == null)
        {
            Debug.LogError("Grow2Table 未加载", this);
            return;
        }

        _graph = Grow2TalentGraph.Build(tables.Grow2Table);
        _itemMap.Clear();
        for (int index = 0; index < _items.Length; index++)
        {
            GrowItem2 item = _items[index];
            if (item == null)
            {
                continue;
            }

            int growId = item.GrowId;
            if (!_graph.TryGetNode(growId, out _))
            {
                Debug.LogError($"GrowItem2 配置了表中不存在的 ID：{growId}", item);
                continue;
            }

            if (!_itemMap.TryAdd(growId, item))
            {
                Debug.LogError($"GrowItem2 存在重复 ID：{growId}", item);
                continue;
            }

            item.BindDetailClick(OnItemDetailClicked);
        }

        if (_itemMap.Count != tables.Grow2Table.DataList.Count)
        {
            Debug.LogError("天赋树节点和配置表数量不一致", this);
        }

        RebuildTalentLines();
    }

    private void RebuildTalentLines()
    {
        if (_graph == null || _itemMap.Count == 0)
        {
            return;
        }

        if (_scrollRect == null)
        {
            _scrollRect = GetComponentInChildren<ScrollRect>(true);
        }

        RectTransform content = _scrollRect != null ? _scrollRect.content : null;
        if (content == null)
        {
            return;
        }

        if (_talentLines == null)
        {
            _talentLines = content.GetComponent<GrowView2TalentLines>();
            if (_talentLines == null)
            {
                _talentLines = content.gameObject.AddComponent<GrowView2TalentLines>();
            }
        }

        _talentLines.Rebuild(_graph, _itemMap);
    }

    private void OnGlobalInfoChanged(GlobalInfoManager _)
    {
        RefreshAll();
        RefreshDetail();
    }

    private void RefreshAll()
    {
        GlobalInfoManager globalInfo = GlobalInfoManager.GetInstance();
        if (_txtPoint != null)
        {
            _txtPoint.text = globalInfo.MemoryPoints.ToString();
        }

        HashSet<int> unlocked = globalInfo.GetUnlockedGrow2TalentIdSet();
        _bonuses = Grow2TalentBonuses.Calculate(DataTableMananger.GetInstance().Tables.Grow2Table, unlocked);
        int count = 0;
        foreach (GrowItem2 item in _itemMap.Values)
        {
            if (!_graph.TryGetNode(item.GrowId, out cfg.Grow2 config))
            {
                continue;
            }

            bool active = unlocked.Contains(item.GrowId);
            if (active) count++;
            item.RefreshVisual(config, active, _graph.IsPrerequisiteSatisfied(item.GrowId, unlocked), item == _selectedItem);
        }

        _txtProgress.text = $"已点亮  {count} / {_itemMap.Count}";
        _talentLines?.RefreshColors(unlocked);
    }

    private void OnItemDetailClicked(GrowItem2 item)
    {
        CancelUnlockHold();
        _selectedItem = item;
        _goDetail.SetActive(true);
        RefreshAll();
        RefreshDetail();
    }

    private void RefreshDetail()
    {
        if (_selectedItem == null || !_graph.TryGetNode(_selectedItem.GrowId, out cfg.Grow2 config))
        {
            return;
        }

        GlobalInfoManager global = GlobalInfoManager.GetInstance();
        bool canUnlock = global.CanUnlockGrow2Talent(config.Id, _graph) && !_isUnlocking;
        _txtName.text = config.Name;
        _txtDetail.text = config.EffectDesc;
        _txtPointSources.text = GetCumulativeHint(config, global);
        _btnLevelUp.interactable = canUnlock;
        _unlockHold.enabled = canUnlock;
        if (global.IsGrow2TalentUnlocked(config.Id))
        {
            _txtNeedPoint.text = "已点亮";
        }
        else if (_graph.TryGetNode(config.PrerequisiteId, out cfg.Grow2 parent) &&
                 !global.IsGrow2TalentUnlocked(parent.Id))
        {
            _txtNeedPoint.text = $"先点亮{parent.Name}";
        }
        else
        {
            _txtNeedPoint.text = canUnlock ? $"长按点亮  {config.MemoryPointCost}" :
                $"还差 {Mathf.Max(0, config.MemoryPointCost - global.MemoryPoints)} 点";
        }
    }

    private string GetCumulativeHint(cfg.Grow2 node, GlobalInfoManager global)
    {
        const string sources = "每过 1 个月积累 1 点，和任务奖励一起结算";
        bool active = global.IsGrow2TalentUnlocked(node.Id);
        if (node.Effect == "TimeEcho")
        {
            return active ? $"当前零工报酬累计 +{_bonuses[Grow2Effect.WorkIncome]} 模拟币" : sources;
        }

        if (!System.Enum.TryParse(node.Effect, out Grow2Effect effect) || _bonuses[effect] == 0 ||
            (!active && !global.IsGrow2TalentUnlocked(node.PrerequisiteId)))
            return sources;

        string total = PermanentBuffListPresentation.FormatTalentValue(effect, _bonuses[effect]);
        if (active) return $"同类天赋累计  {total}";
        string next = PermanentBuffListPresentation.FormatTalentValue(effect, _bonuses[effect] + node.EffectValue);
        return $"当前  {total}       点亮后  <color=#237858>{next}</color>";
    }

    private void OpenBenefits()
    {
        CancelUnlockHold();
        RefreshAll();
        RefreshDetail();
        CommonPermanentBuffListView.Open(PermanentBuffListPresentation.BuildStackedDisplayLines(_bonuses), true);
    }

    private void ClosePanel()
    {
        GameManager.Audio.Play(AudioDefine.SFXClose);
        Close();
    }

    private void OnUnlockHoldProgress(float progress)
    {
        if (_selectedItem == null || _isUnlocking)
        {
            return;
        }

        if (!_btnLevelUp.interactable)
        {
            return;
        }

        if (progress <= 0f)
        {
            _selectedItem.BeginUnlockHold();
        }

        _selectedItem.ApplyUnlockHoldProgress(progress);
        _txtNeedPoint.text = $"点亮中  {Mathf.FloorToInt(progress * 100f)}%";
    }

    private void OnUnlockHoldCompleted()
    {
        if (_selectedItem == null)
        {
            return;
        }

        GlobalInfoManager globalInfo = GlobalInfoManager.GetInstance();
        int growId = _selectedItem.GrowId;
        if (!globalInfo.CanUnlockGrow2Talent(growId, _graph))
        {
            _selectedItem.CancelUnlockHold();
            RefreshDetail();
            return;
        }

        _isUnlocking = true;
        _selectedItem.ApplyUnlockHoldProgress(1f);
        bool unlocked = globalInfo.TryUnlockGrow2Talent(growId, _graph);
        _isUnlocking = false;
        if (!unlocked)
        {
            _selectedItem.CancelUnlockHold();
            RefreshDetail();
            return;
        }

        _selectedItem.CompleteUnlockVisual();
        RefreshAll();
        RefreshDetail();
        _unlockHold?.ResetHoldState();
    }

    private void OnUnlockHoldCancelled()
    {
        CancelUnlockHold();
        RefreshAll();
        RefreshDetail();
    }

    private void CancelUnlockHold()
    {
        _isUnlocking = false;
        _selectedItem?.CancelUnlockHold();
        _unlockHold?.ResetHoldState();
    }
}
