using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

[Serializable]
public sealed class HomeFurnitureBinding
{
    [Tooltip("home.xlsx 中家具的 id")]
    public int homeId;

    [Tooltip("购买该家具后显示的场景对象")]
    public GameObject furniture;
}

public class HomeView : UIBasePanel, IPointerClickHandler
{
    [SerializeField] private HomeFurnitureBinding[] _furnitureBindings;
    [SerializeField] private FurnitureSkinCatalog _skinCatalog;
    [SerializeField] private Button _skinButton;

    private readonly Dictionary<int, GameObject> _furnitureByHomeId = new Dictionary<int, GameObject>();
    private readonly Dictionary<GameObject, FurnitureVisual> _imageOwners = new Dictionary<GameObject, FurnitureVisual>();
    private readonly List<FurnitureVisual> _visuals = new List<FurnitureVisual>();
    private readonly List<RaycastResult> _hits = new List<RaycastResult>();
    private IReadOnlyDictionary<int, int> _preview;
    private GraphicRaycaster _raycaster;

    internal FurnitureSkinCatalog Catalog => _skinCatalog;
    internal IReadOnlyList<FurnitureVisual> Furniture => _visuals;

    private void Awake()
    {
        _raycaster = GetComponent<GraphicRaycaster>();
        if (_skinCatalog != null) _skinCatalog.Load(DataTableMananger.GetInstance().Tables);
        BuildFurnitureLookup();
        _skinButton.onClick.AddListener(OpenFurnitureSkins);
        PlayerInfoManager.GetInstance().PlayerInfoChanged += OnPlayerInfoChanged;
    }

    private void OnEnable()
    {
        RefreshFurnitureVisibility();
    }

    private void OnDisable()
    {
        _preview = null;
    }

    protected override void OnDestroy()
    {
        PlayerInfoManager.GetInstance().PlayerInfoChanged -= OnPlayerInfoChanged;
        base.OnDestroy();
    }

    private void OnPlayerInfoChanged(PlayerInfoManager player)
    {
        if (isActiveAndEnabled) RefreshFurnitureVisibility();
    }

    private void RefreshFurnitureVisibility()
    {
        PlayerInfoManager player = PlayerInfoManager.GetInstance();
        foreach (KeyValuePair<int, GameObject> binding in _furnitureByHomeId)
        {
            binding.Value.SetActive(player.IsHomeUnlocked(binding.Key));
        }
        bool unlocked = _skinCatalog != null && player.HasUnlockedFurnitureSkins;
        _skinButton.gameObject.SetActive(unlocked);
        foreach (FurnitureVisual item in _visuals)
        {
            item.Show(unlocked && player.IsHomeUnlocked(item.Id) ? GetDesign(item.Id) : null);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!_skinButton.gameObject.activeSelf || eventData.button != PointerEventData.InputButton.Left) return;
        FurnitureVisual item = PickFurniture(eventData);
        if (item != null) OpenSkins(item);
    }

    // 只检查小屋上的实际部件。抽屉打开时也可以隔着背景继续点下一件，底层按钮不会收到点击。
    internal FurnitureVisual PickFurniture(PointerEventData pointer)
    {
        if (pointer.dragging || !isActiveAndEnabled) return null;
        _hits.Clear();
        _raycaster.Raycast(pointer, _hits);
        foreach (RaycastResult hit in _hits)
        {
            if (_imageOwners.TryGetValue(hit.gameObject, out FurnitureVisual item))
            {
                return _skinCatalog.HasExclusive(item.Id) && PlayerInfoManager.GetInstance().IsHomeUnlocked(item.Id) ? item : null;
            }
        }
        return null;
    }

    public void OpenFurnitureSkins()
    {
        OpenSkins(null);
    }

    private void OpenSkins(FurnitureVisual focus)
    {
        if (!isActiveAndEnabled || _skinCatalog == null || !PlayerInfoManager.GetInstance().HasUnlockedFurnitureSkins)
            return;

        GameManager.Audio.Play(AudioDefine.SFXClick);
        UIManager.GetInstance().OpenPanel(GlobalDefine.FurnitureSkinView, param: new OpenUIParam
        {
            data = new FurnitureSkinView.Request { home = this, focus = focus }
        });
    }

    internal FurnitureSkinCatalog.Design GetDesign(int homeId)
    {
        int style = _preview != null && _preview.TryGetValue(homeId, out int value)
            ? value : PlayerInfoManager.GetInstance().GetFurnitureStyle(homeId);
        return PlayerInfoManager.GetInstance().HasFurnitureSkin(style) ? _skinCatalog.Find(homeId, style) : null;
    }

    internal void PreviewFurnitureSkins(IReadOnlyDictionary<int, int> changes)
    {
        _preview = changes;
        RefreshFurnitureVisibility();
    }

    /// <summary>
    /// 构建并校验 Inspector 中的家具 ID 与场景对象映射
    /// </summary>
    private void BuildFurnitureLookup()
    {
        _furnitureByHomeId.Clear();

        if (_furnitureBindings == null || _furnitureBindings.Length == 0)
        {
            Debug.LogError("HomeView 未配置家具绑定。请为 home.xlsx 中的每个家具 ID 配置场景对象。");
            return;
        }

        for (int i = 0; i < _furnitureBindings.Length; i++)
        {
            HomeFurnitureBinding binding = _furnitureBindings[i];
            if (binding == null || binding.homeId <= 0 || binding.furniture == null)
            {
                Debug.LogError($"HomeView 的第 {i + 1} 个家具绑定无效。");
                continue;
            }

            if (_furnitureByHomeId.ContainsKey(binding.homeId))
            {
                Debug.LogError($"HomeView 存在重复的家具 ID: {binding.homeId}。");
                continue;
            }

            _furnitureByHomeId.Add(binding.homeId, binding.furniture);
            Image[] images = binding.furniture.GetComponentsInChildren<Image>(true);
            cfg.Home config = DataTableMananger.GetInstance().Tables.HomeTable.GetOrDefault(binding.homeId);
            if (images.Length == 0 || config == null)
            {
                Debug.LogWarning($"小屋换装缺少家具图像或配置: {binding.homeId}", binding.furniture);
                continue;
            }

            var visual = new FurnitureVisual(binding.homeId, config.Name, transform, images);
            _visuals.Add(visual);
            foreach (Image image in images)
            {
                _imageOwners[image.gameObject] = visual;
            }
        }
    }

    public void OpenHomeDetailView()
    {
        GameManager.Audio.Play(AudioDefine.SFXClick);
        UIManager.GetInstance().OpenPanel(GlobalDefine.HomeDetailView);
        MissionAPI.Broadcast(new MissionMessage(MissionEventType.HomeSatisfactionView));
    }

    public bool TryGetHomeDetailButton(out Button detailButton)
    {
        Button[] buttons = GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];
            if (button == null || !button.gameObject.activeInHierarchy)
            {
                continue;
            }

            for (int eventIndex = 0; eventIndex < button.onClick.GetPersistentEventCount(); eventIndex++)
            {
                if (button.onClick.GetPersistentTarget(eventIndex) == this &&
                    button.onClick.GetPersistentMethodName(eventIndex) ==
                    nameof(OpenHomeDetailView))
                {
                    detailButton = button;
                    return true;
                }
            }
        }

        detailButton = null;
        Debug.LogError("HomeView 未找到用于打开满意度面板的按钮。", this);
        return false;
    }

    public override string GetPanelName()
    {
        return GlobalDefine.HomeView;
    }
}
