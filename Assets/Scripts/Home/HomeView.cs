using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public sealed class HomeFurnitureBinding
{
    [Tooltip("home.xlsx 中家具的 id")]
    public int homeId;

    [Tooltip("购买该家具后显示的场景对象")]
    public GameObject furniture;
}

public class HomeView : UIBasePanel
{
    [Serializable]
    private sealed class SkinBinding
    {
        public int homeId;
        public FurnitureStyle style;
        public Sprite sprite;
    }

    [SerializeField] private HomeFurnitureBinding[] _furnitureBindings;
    [SerializeField] private SkinBinding[] _skinBindings;
    [SerializeField] private Button _skinButton;

    private IReadOnlyDictionary<int, FurnitureStyle> _preview;

    private readonly Dictionary<int, GameObject> _furnitureByHomeId =
        new Dictionary<int, GameObject>();

    private void Awake()
    {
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

    private void OnPlayerInfoChanged(PlayerInfoManager playerInfoManager)
    {
        RefreshFurnitureVisibility();
    }

    /// <summary>
    /// 按玩家已购买的 home.xlsx 家具 ID 同步场景家具的显示状态
    /// </summary>
    private void RefreshFurnitureVisibility()
    {
        PlayerInfoManager playerInfoManager = PlayerInfoManager.GetInstance();
        foreach (KeyValuePair<int, GameObject> binding in _furnitureByHomeId)
        {
            binding.Value.SetActive(playerInfoManager.IsHomeUnlocked(binding.Key));
        }

        RefreshSkins(playerInfoManager);
    }

    public void OpenFurnitureSkins()
    {
        if (!isActiveAndEnabled || !PlayerInfoManager.GetInstance().HasUnlockedFurnitureSkins)
        {
            return;
        }

        GameManager.Audio.Play(AudioDefine.SFXClick);
        UIManager.GetInstance().OpenPanel(GlobalDefine.FurnitureSkinView, param: new OpenUIParam { data = this });
    }

    public Sprite GetStyleSprite(int homeId, FurnitureStyle style)
    {
        if (style == FurnitureStyle.Original)
        {
            return _furnitureByHomeId.TryGetValue(homeId, out GameObject furniture)
                ? furniture.GetComponent<Image>()?.sprite : null;
        }

        foreach (SkinBinding binding in _skinBindings)
        {
            if (binding.homeId == homeId && binding.style == style)
            {
                return binding.sprite;
            }
        }
        return null;
    }

    public void PreviewFurnitureSkins(IReadOnlyDictionary<int, FurnitureStyle> choices)
    {
        _preview = choices;
        RefreshSkins(PlayerInfoManager.GetInstance());
    }

    private void RefreshSkins(PlayerInfoManager player)
    {
        bool unlocked = player.HasUnlockedFurnitureSkins;
        _skinButton.gameObject.SetActive(unlocked);
        foreach (SkinBinding skin in _skinBindings)
        {
            if (!_furnitureByHomeId.TryGetValue(skin.homeId, out GameObject furniture) ||
                !furniture.TryGetComponent(out Image image))
            {
                continue;
            }

            FurnitureStyle style = FurnitureStyle.Original;
            if (unlocked && player.IsHomeUnlocked(skin.homeId))
            {
                style = _preview != null && _preview.TryGetValue(skin.homeId, out FurnitureStyle preview)
                    ? preview : player.GetFurnitureStyle(skin.homeId);
            }
            // 用 overrideSprite 保留预制体原图和家具原有布局。
            image.overrideSprite = style == FurnitureStyle.Original ? null : GetStyleSprite(skin.homeId, style);
        }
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
