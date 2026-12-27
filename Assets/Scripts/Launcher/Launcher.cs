using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using TimeChip.Save;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.ResourceProviders;
using UnityEngine.UI;

/// <summary>
/// 控制启动菜单、加载流程及主菜单切换
/// </summary>
public class Launcher : SingletonMono<Launcher>
{
    /// <summary>
    /// 唯一玩家存档使用的固定槽位编号
    /// </summary>
    private const int PlayerSaveSlotId = 0;
    private const string PreloadGameContentLabel = "preload-game-content";
    private const string PreloadLauncherContentLabel = "preload-launcher";

    [SerializeField] private Button _newGameButton;               // 新游戏按钮
    [SerializeField] private Button _loadSaveButton;              // 读取存档按钮
    [SerializeField] private Button _growButton;                  // 时光藏馆按钮
    [SerializeField] private Button _achievementButton;           // 成就按钮
    [SerializeField] private Button _settingButton;               // 设置按钮
    [SerializeField] private GameObject _menuRoot;                // 启动菜单根节点
    [SerializeField] private GameObject _loadingRoot;             // 加载界面根节点
    [SerializeField] private Text _txtLoad;                       // 加载进度文本
    [SerializeField] private bool _enableGmPanel;                 // 是否启用 GM 面板
    private LauncherProcess _process = LauncherProcess.None;      // 当前 Launcher 状态
    private bool _isInitializingData;                             // 是否正在初始化数据
    private bool _isInitializingTables;                           // 是否正在初始化数据表
    private bool _isPreloadingGameContent;                        // 是否正在下载进入游戏所需的 AA 资源
    private Task<bool> _gameContentDownloadTask;                  // 启动菜单提前发起的游戏资源下载
    private bool _isOpeningMenuPanel;                             // 是否正在通过转场打开启动菜单面板
    private bool _isNewGame;                                      // 本次启动是否来自新建存档
    private GameSaveData _gameSaveData;                           // 当前加载的唯一存档
    private GMPanel _gmPanel;                                     // 运行时 GM 面板

    protected override void Awake()
    {
        base.Awake();

        InitializeGameManager();
        MissionAPI.GameOverRequested += ShowGameOverPanel;
    }

    private void Start()
    {
        _loadingRoot.SetActive(false);
        if (_newGameButton == null ||
            _loadSaveButton == null ||
            _growButton == null ||
            _achievementButton == null ||
            _settingButton == null)
        {
            Debug.LogError("请在 Launcher 的 Inspector 中绑定新游戏、读取存档、时光藏馆、成就和设置按钮", this);
            return;
        }

        _newGameButton.onClick.AddListener(CreateNewGame);
        _loadSaveButton.onClick.AddListener(LoadSavedGame);
        _growButton.onClick.AddListener(OpenGrowView);
        _achievementButton.onClick.AddListener(OpenAchievementView);
        _settingButton.onClick.AddListener(OpenSettingView);
        _growButton.interactable = false;
        _achievementButton.interactable = false;
        _loadSaveButton.interactable = PlayerPrefsSaveSystem.Exists(PlayerSaveSlotId);

        InitializeTablesForGrowButtonAsync();
    }

    private async void InitializeTablesForGrowButtonAsync()
    {
        if (_isInitializingTables)
        {
            return;
        }

        _isInitializingTables = true;
        await DataTableMananger.GetInstance().Init();
        bool isTableReady = DataTableMananger.GetInstance().Tables != null;
        bool isLauncherContentReady = await DownloadAddressablesLabelAsync(
            PreloadLauncherContentLabel,
            "启动菜单");
        _isInitializingTables = false;
        if (this == null)
        {
            return;
        }

        bool canOpenLauncherContent = isTableReady && isLauncherContentReady;
        if (_growButton != null)
        {
            _growButton.interactable = canOpenLauncherContent;
        }

        if (_achievementButton != null)
        {
            _achievementButton.interactable = canOpenLauncherContent;
        }

        if (!isTableReady)
        {
            Debug.LogError("数据表初始化失败，时光藏馆和成就按钮保持禁用", this);
        }
        else if (!isLauncherContentReady)
        {
            Debug.LogError(
                $"下载 Addressables 标签 \"{PreloadLauncherContentLabel}\" 失败，时光藏馆和成就按钮保持禁用",
                this);
        }

        DownloadGameContentInBackground();
    }

    private void OnDestroy()
    {
        if (_newGameButton != null)
        {
            _newGameButton.onClick.RemoveListener(CreateNewGame);
        }

        if (_loadSaveButton != null)
        {
            _loadSaveButton.onClick.RemoveListener(LoadSavedGame);
        }

        if (_growButton != null)
        {
            _growButton.onClick.RemoveListener(OpenGrowView);
        }

        if (_achievementButton != null)
        {
            _achievementButton.onClick.RemoveListener(OpenAchievementView);
        }

        if (_settingButton != null)
        {
            _settingButton.onClick.RemoveListener(OpenSettingView);
        }

        PlayerInfoManager.GetInstance().TurnCompleted -= SaveAfterTurnCompleted;
        MissionAPI.GameOverRequested -= ShowGameOverPanel;
        DestroyGmPanel();
    }

    private void Update()
    {
        switch (_process)
        {
            case LauncherProcess.PreloadBegin:
                SetProcessState(LauncherProcess.PreloadIng);
                break;
            case LauncherProcess.PreloadIng:
                if (!_isPreloadingGameContent)
                {
                    PreloadGameContentAsync();
                }
                break;
            case LauncherProcess.PreloadEnd:
                SetProcessState(LauncherProcess.ConnectBegin);
                break;
            case LauncherProcess.ConnectBegin:
                SetProcessState(LauncherProcess.ConnectIng);
                break;
            case LauncherProcess.ConnectIng:
                SetProcessState(LauncherProcess.ConnectEnd);
                break;
            case LauncherProcess.ConnectEnd:
                SetProcessState(LauncherProcess.InitProgressBegin);
                break;
            case LauncherProcess.InitProgressBegin:
                SetProcessState(LauncherProcess.InitProgressIng);
                break;
            case LauncherProcess.InitProgressIng:
                SetProcessState(LauncherProcess.InitProgressEnd);
                break;
            case LauncherProcess.InitProgressEnd:
                SetProcessState(LauncherProcess.InitDataBegin);
                break;
            case LauncherProcess.InitDataBegin:
                SetProcessState(LauncherProcess.InitDataIng);
                break;
            case LauncherProcess.InitDataIng:
                if (!_isInitializingData)
                {
                    InitializeDataAsync();
                }
                break;
            case LauncherProcess.InitDataEnd:
                SetProcessState(LauncherProcess.SwitchSceneBegin);
                break;
            case LauncherProcess.SwitchSceneBegin:
                SetProcessState(LauncherProcess.SwitchSceneIng);
                break;
            case LauncherProcess.SwitchSceneIng:
                OpenMainMenu();
                SetProcessState(LauncherProcess.SwitchSceneEnd);
                break;
            case LauncherProcess.SwitchSceneEnd:
                _loadingRoot.SetActive(false);
                gameObject.SetActive(false);
                SetProcessState(LauncherProcess.None);
                break;
        }
    }

    /// <summary>
    /// 下载进入游戏所需的 Addressables 依赖，下载完成后才继续加载流程
    /// </summary>
    private async void PreloadGameContentAsync()
    {
        _isPreloadingGameContent = true;
        bool downloadSucceeded = await DownloadGameContentOnceAsync();
        _isPreloadingGameContent = false;

        if (!downloadSucceeded)
        {
            Debug.LogError(
                $"下载 Addressables 标签 \"{PreloadGameContentLabel}\" 的游戏资源失败，已取消进入游戏。",
                this);
            ReturnToStartMenuInternal(deleteSave: false);
            return;
        }

        SetProcessState(LauncherProcess.PreloadEnd);
    }

    /// <summary>
    /// 将 Addressables 的实际下载字节进度显示到加载界面
    /// </summary>
    private void UpdateDownloadProgress(AsyncOperationHandle downloadHandle, string resourceName)
    {
        if (_txtLoad == null)
        {
            return;
        }

        DownloadStatus downloadStatus = downloadHandle.GetDownloadStatus();
        int progressPercent = Mathf.FloorToInt(
            Mathf.Clamp01(downloadStatus.Percent) * 100f);
        _txtLoad.text = $"正在下载{resourceName}资源... {progressPercent}%";
    }

    /// <summary>
    /// 创建默认玩家数据并覆盖唯一存档后开始游戏
    /// </summary>
    private async void CreateNewGame()
    {
        if (_process != LauncherProcess.None || _isOpeningMenuPanel)
        {
            return;
        }

        MissionAPI.Shutdown();
        _gameSaveData = CreateDefaultGameSaveData();
        GlobalInfoManager.GetInstance().RestoreStarBoard(_gameSaveData.playerInfo);
        SaveGameData();
        BeginLaunch(_gameSaveData, true);
    }

    /// <summary>
    /// 读取唯一存档并使用其中的玩家数据开始游戏
    /// </summary>
    private void LoadSavedGame()
    {
        if (_process != LauncherProcess.None || _isOpeningMenuPanel)
        {
            return;
        }

        if (!PlayerPrefsSaveSystem.TryLoad(
                PlayerSaveSlotId,
                out GameSaveData saveData,
                out int schemaVersion))
        {
            Debug.LogWarning("未找到可读取的玩家存档", this);
            _loadSaveButton.interactable = false;
            return;
        }

        if (saveData.playerInfo == null)
        {
            Debug.LogWarning("玩家存档缺少玩家数据, 无法读取", this);
            return;
        }

        GlobalInfoManager.GetInstance().RestoreStarBoard(saveData.playerInfo);
        _gameSaveData = saveData;
        BeginLaunch(_gameSaveData, false);
    }

    /// <summary>
    /// 使用指定存档初始化玩家数据并进入加载流程
    /// </summary>
    /// <param name="saveData">要用于本次游戏的存档数据</param>
    /// <param name="isNewGame">是否由本次操作新建存档</param>
    private void BeginLaunch(GameSaveData saveData, bool isNewGame)
    {
        InitializePlayerInfo(saveData, isNewGame);
        if (_txtLoad != null)
        {
            _txtLoad.text = "正在检查游戏资源...";
        }
        _menuRoot.SetActive(false);
        _loadingRoot.SetActive(true);
        SetProcessState(LauncherProcess.PreloadBegin);
    }

    /// <summary>
    /// 异步初始化数据
    /// </summary>
    private async void InitializeDataAsync()
    {
        _isInitializingData = true;
        if (_txtLoad != null)
        {
            _txtLoad.text = "正在初始化游戏数据...";
        }

        // 先让加载界面完成一帧渲染，再执行后续异步加载任务
        await Task.Yield();
        await LoadRequiredDataAsync();

        _isInitializingData = false;
        SetProcessState(LauncherProcess.InitDataEnd);
    }

    /// <summary>
    /// 加载数据
    /// </summary>
    private async Task LoadRequiredDataAsync()
    {
        await DataTableMananger.GetInstance().Init();
        cfg.Tables tables = DataTableMananger.GetInstance().Tables;
        if (tables == null)
        {
            Debug.LogError("数据表初始化失败，无法继续加载流程", this);
            return;
        }

        GlobalInfoManager.GetInstance().Init();
        GlobalInfoManager.GetInstance().EnsureGrowCards(
            tables.GrowTable.DataMap.Keys);
        bool isNewGame = _isNewGame;
        PlayerInfoManager player = PlayerInfoManager.GetInstance();
        Grow2TalentEffectSystem talents = Grow2TalentEffectSystem.GetInstance();
        talents.ApplyForCurrentRun();
        if (isNewGame && talents.StartingHealth > 0)
        {
            player.SetMaxHealth(player.MaxHealth + talents.StartingHealth);
            player.ChangeHealth(talents.StartingHealth);
        }

        BuffSystem.GetInstance().Initialize(player);
        MissionAPI.Initialize(player, isNewGame);
        int beforeAchievements = GlobalInfoManager.GetInstance().MemoryPoints;
        player.CheckAchievements();
        // 旧版满盘玩家在首次读档时即可看到成就，不用再打开星阵。
        bool awardedStars = player.OpenedCardCount == SpecialLottery.CardCount &&
            GlobalInfoManager.GetInstance().TryCompleteStarAchievement() > 0;
        if (isNewGame || awardedStars || GlobalInfoManager.GetInstance().MemoryPoints != beforeAchievements)
        {
            _gameSaveData.playerInfo = PlayerInfoManager.GetInstance().GetSnapshot();
            SaveAllGameData();
        }

        _isNewGame = false;
    }

    /// <summary>
    /// 打开主界面及其他面板
    /// </summary>
    private void OpenMainMenu()
    {
        GameManager.Audio.Play(AudioDefine.SFXClick);
        UIManager.GetInstance().OpenPanel(GlobalDefine.MainMenuView);
        UIManager.GetInstance().OpenPanel(GlobalDefine.CommunityView);
        EnsureGmPanel();
    }

    private async void OpenSettingView()
    {
        if (!TryBeginMenuPanelTransition("设置"))
        {
            return;
        }

        GameManager.Audio.Play(AudioDefine.SFXClick);
        if (!await DownloadMenuPanelDependenciesAsync(GlobalDefine.SettingView, "设置"))
        {
            CancelMenuPanelTransition();
            return;
        }

        UIManager.GetInstance().OpenPanel(
            GlobalDefine.SettingView,
            param: new OpenUIParam
            {
                data = new SettingViewOpenParam
                {
                    ShowBackButton = false,
                    ShowVoluntaryEndButton = false,
                    ShowTips = false
                }
            },
            action: CompleteMenuPanelTransition);
    }

    private async void OpenGrowView()
    {
        if (!TryBeginMenuPanelTransition("时光藏馆"))
        {
            return;
        }

        await DataTableMananger.GetInstance().Init();
        if (DataTableMananger.GetInstance().Tables == null)
        {
            Debug.LogError("数据表初始化失败，无法打开成长界面", this);
            CancelMenuPanelTransition();
            return;
        }

        GlobalInfoManager.GetInstance().Init();
        GameManager.Audio.Play(AudioDefine.SFXClick);
        UIManager.GetInstance().OpenPanel(
            GlobalDefine.GrowView2,
            action: CompleteMenuPanelTransition);
    }

    private async void OpenAchievementView()
    {
        if (!TryBeginMenuPanelTransition("成就"))
        {
            return;
        }

        await DataTableMananger.GetInstance().Init();
        if (DataTableMananger.GetInstance().Tables?.AchievementTable == null)
        {
            Debug.LogError("数据表初始化失败，无法打开成就界面", this);
            CancelMenuPanelTransition();
            return;
        }

        // 主菜单只查看存档里的进度，不初始化游戏或触发奖励。
        PlayerInfoData run = null;
        if (PlayerPrefsSaveSystem.Exists(PlayerSaveSlotId) &&
            PlayerPrefsSaveSystem.TryLoad(PlayerSaveSlotId, out GameSaveData save, out _))
            run = save?.playerInfo;
        GameManager.Audio.Play(AudioDefine.SFXClick);
        UIManager.GetInstance().OpenPanel(
            GlobalDefine.AchievementView,
            param: new OpenUIParam { data = run },
            action: CompleteMenuPanelTransition);
    }

    /// <summary>
    /// 显示启动菜单中的转场界面并防止重复打开面板
    /// </summary>
    private bool TryBeginMenuPanelTransition(string panelName)
    {
        if (_process != LauncherProcess.None || _isOpeningMenuPanel)
        {
            return false;
        }

        _isOpeningMenuPanel = true;
        if (_txtLoad != null)
        {
            _txtLoad.text = $"正在检查{panelName}资源...";
        }
        _menuRoot.SetActive(false);
        _loadingRoot.SetActive(true);
        return true;
    }

    /// <summary>
    /// 启动菜单资源下载完成后，在后台继续下载进入游戏所需的资源
    /// </summary>
    private async void DownloadGameContentInBackground()
    {
        bool downloadSucceeded = await DownloadGameContentOnceAsync();
        if (this == null || downloadSucceeded || _isPreloadingGameContent)
        {
            return;
        }

        Debug.LogError(
            $"下载 Addressables 标签 \"{PreloadGameContentLabel}\" 的游戏资源失败。",
            this);
    }

    /// <summary>
    /// 保证同一时间只有一次进入游戏资源的下载
    /// </summary>
    private Task<bool> DownloadGameContentOnceAsync()
    {
        if (_gameContentDownloadTask == null || IsFailedDownload(_gameContentDownloadTask))
        {
            _gameContentDownloadTask = DownloadAddressablesLabelAsync(
                PreloadGameContentLabel,
                "游戏");
        }

        return _gameContentDownloadTask;
    }

    private static bool IsFailedDownload(Task<bool> downloadTask)
    {
        if (!downloadTask.IsCompleted || downloadTask.IsFaulted || downloadTask.IsCanceled)
        {
            return downloadTask.IsCompleted;
        }

        return !downloadTask.Result;
    }

    /// <summary>
    /// 按 Addressables 标签逐个下载资源包，每完成一个包输出一条日志
    /// </summary>
    private async Task<bool> DownloadAddressablesLabelAsync(string label, string resourceName)
    {
        List<IResourceLocation> bundleLocations = await LoadBundleLocationsAsync(label);
        if (bundleLocations.Count == 0)
        {
            bool labelReady = await DownloadAddressablesKeyAsync(label, resourceName);
            if (labelReady)
            {
                Debug.Log($"AA 标签已就绪 [{label}]，未解析到独立资源包。", this);
            }

            return labelReady;
        }

        bool downloadSucceeded = true;
        for (int i = 0; i < bundleLocations.Count; i++)
        {
            IResourceLocation bundleLocation = bundleLocations[i];
            string bundleName = System.IO.Path.GetFileName(bundleLocation.InternalId);
            bool bundleReady = await DownloadAddressablesKeyAsync(bundleLocation, resourceName);
            if (!bundleReady)
            {
                downloadSucceeded = false;
                Debug.LogError($"AA 包下载失败 [{label}]: {bundleName}", this);
                continue;
            }

            Debug.Log(
                $"AA 包下载完成 [{label}]: {bundleName} ({i + 1}/{bundleLocations.Count})",
                this);
        }

        return downloadSucceeded;
    }

    private async Task<List<IResourceLocation>> LoadBundleLocationsAsync(string label)
    {
        AsyncOperationHandle<IList<IResourceLocation>> locationsHandle =
            Addressables.LoadResourceLocationsAsync(label);
        await locationsHandle.Task;
        Dictionary<string, IResourceLocation> bundleLocations =
            new Dictionary<string, IResourceLocation>();
        if (locationsHandle.Status == AsyncOperationStatus.Succeeded)
        {
            CollectBundleLocations(locationsHandle.Result, bundleLocations);
        }

        Addressables.Release(locationsHandle);
        List<IResourceLocation> result = new List<IResourceLocation>(bundleLocations.Values);
        result.Sort((left, right) => string.CompareOrdinal(left.InternalId, right.InternalId));
        return result;
    }

    private static void CollectBundleLocations(
        IList<IResourceLocation> locations,
        Dictionary<string, IResourceLocation> bundleLocations)
    {
        if (locations == null)
        {
            return;
        }

        for (int i = 0; i < locations.Count; i++)
        {
            IResourceLocation location = locations[i];
            if (location == null)
            {
                continue;
            }

            if (location.ResourceType == typeof(IAssetBundleResource) ||
                (!string.IsNullOrEmpty(location.ProviderId) &&
                 location.ProviderId.IndexOf("AssetBundle", StringComparison.Ordinal) >= 0))
            {
                bundleLocations[location.InternalId] = location;
            }

            if (location.HasDependencies)
            {
                CollectBundleLocations(location.Dependencies, bundleLocations);
            }
        }
    }

    private async Task<bool> DownloadAddressablesKeyAsync(object key, string resourceName)
    {
        AsyncOperationHandle downloadHandle = Addressables.DownloadDependenciesAsync(key, false);
        while (!downloadHandle.IsDone)
        {
            UpdateDownloadProgress(downloadHandle, resourceName);
            await Task.Yield();
        }

        UpdateDownloadProgress(downloadHandle, resourceName);
        bool downloadSucceeded = downloadHandle.Status == AsyncOperationStatus.Succeeded;
        Addressables.Release(downloadHandle);
        return downloadSucceeded;
    }

    /// <summary>
    /// 下载启动菜单目标面板的 Addressables 依赖
    /// </summary>
    private async Task<bool> DownloadMenuPanelDependenciesAsync(
        string panelAddress,
        string panelName)
    {
        AsyncOperationHandle downloadHandle =
            Addressables.DownloadDependenciesAsync(panelAddress, false);

        while (!downloadHandle.IsDone)
        {
            UpdateDownloadProgress(downloadHandle, panelName);
            await Task.Yield();
        }

        UpdateDownloadProgress(downloadHandle, panelName);
        bool downloadSucceeded = downloadHandle.Status == AsyncOperationStatus.Succeeded;
        Addressables.Release(downloadHandle);

        if (!downloadSucceeded)
        {
            Debug.LogError(
                $"下载 {panelName} 的 Addressables 资源失败，已取消打开面板。",
                this);
        }

        return downloadSucceeded;
    }

    /// <summary>
    /// 目标面板显示后，关闭启动菜单转场界面
    /// </summary>
    private void CompleteMenuPanelTransition()
    {
        _isOpeningMenuPanel = false;
        _loadingRoot.SetActive(false);
    }

    /// <summary>
    /// 资源加载失败时恢复启动菜单
    /// </summary>
    private void CancelMenuPanelTransition()
    {
        CompleteMenuPanelTransition();
        _menuRoot.SetActive(true);
    }

    /// <summary>
    /// 从启动菜单的子界面返回时恢复启动菜单
    /// </summary>
    public void ReturnToLauncherMenu()
    {
        _isOpeningMenuPanel = false;
        _loadingRoot.SetActive(false);
        _menuRoot.SetActive(true);
        _loadSaveButton.interactable = PlayerPrefsSaveSystem.Exists(PlayerSaveSlotId);
    }

    /// <summary>保存当前存档并返回启动主界面</summary>
    public void SaveAndReturnToMainInterface()
    {
        if (_gameSaveData != null)
        {
            SaveCurrentGame();
        }

        ReturnToStartMenuInternal(deleteSave: false);
    }

    /// <summary>
    /// 保存当前游戏数据但不改变界面状态
    /// </summary>
    /// <returns>存在可保存的游戏数据时返回 true</returns>
    public bool SaveCurrentGame()
    {
        if (_gameSaveData == null)
        {
            return false;
        }

        _gameSaveData.playerInfo = PlayerInfoManager.GetInstance().GetSnapshot();
        SaveAllGameData();
        return true;
    }

    /// <summary>
    /// 使用存档中的玩家数据初始化玩家数据管理器并注册回合保存
    /// </summary>
    /// <param name="saveData">包含玩家数据的当前存档</param>
    /// <param name="isNewGame">是否由本次操作新建存档</param>
    private void InitializePlayerInfo(GameSaveData saveData, bool isNewGame)
    {
        PlayerInfoManager playerInfoManager = PlayerInfoManager.GetInstance();
        playerInfoManager.TurnCompleted -= SaveAfterTurnCompleted;
        playerInfoManager.Init(saveData.playerInfo);
        playerInfoManager.TurnCompleted += SaveAfterTurnCompleted;
        _isNewGame = isNewGame;
    }

    /// <summary>
    /// 创建新游戏所需的默认存档数据
    /// </summary>
    /// <returns>包含默认玩家状态的新存档</returns>
    private static GameSaveData CreateDefaultGameSaveData()
    {
        return new GameSaveData
        {
            playerInfo = CreateDefaultPlayerInfoData()
        };
    }

    /// <summary>
    /// 创建新游戏所需的默认玩家状态
    /// </summary>
    private static PlayerInfoData CreateDefaultPlayerInfoData()
    {
        return new PlayerInfoData
        {
            fishHookItemIdVersion = 1,
            currentAge = PlayerInfoManager.NewGameStartingAge,
            currentMonth = 1,
            health = 100,
            maxHealth = 100,
            simulationCoins = 100,
            workedThisTurn = false,
            activeMissions = new List<PlayerMissionData>(),
            completedMissionIds = new List<string>(),
            inventory = new List<PlayerInventoryItem>
            {
                new PlayerInventoryItem
                {
                    itemId = 6020,
                    amount = 1
                }
            }
        };
    }

    /// <summary>
    /// 推进至下一月后统一保存全部运行数据
    /// </summary>
    private void SaveAfterTurnCompleted()
    {
        if (_gameSaveData == null)
        {
            return;
        }

        _gameSaveData.playerInfo = PlayerInfoManager.GetInstance().GetSnapshot();
        SaveAllGameData();
    }

    /// <summary>
    /// 保存玩家存档及独立的全局成长数据
    /// </summary>
    private void SaveAllGameData()
    {
        GlobalInfoManager global = GlobalInfoManager.GetInstance();
        global.RememberStarBoard(_gameSaveData.playerInfo);
        global.Save();
        SaveGameData();
    }

    /// <summary>
    /// 保存当前唯一游戏存档
    /// </summary>
    private void SaveGameData()
    {
        PlayerPrefsSaveSystem.Save(
            PlayerSaveSlotId,
            "玩家存档",
            _gameSaveData,
            GameSaveData.CurrentSchemaVersion);
    }

    /// <summary>主动结档和任务失败共用同一份结算结果。</summary>
    public void RequestVoluntaryGameOver()
    {
        ShowGameOverPanel(null);
    }

    /// <summary>记录失败任务和本局收益，主动结档没有失败任务。</summary>
    private void ShowGameOverPanel(cfg.Mission failedMission)
    {
        if (_gameSaveData == null)
        {
            return;
        }

        PlayerInfoData player = PlayerInfoManager.GetInstance().GetSnapshot();
        MissionSettlementMemory.Result settlement = MissionSettlementMemory.Calculate(player, failedMission);
        UIManager.GetInstance().OpenPanel(
            GlobalDefine.CommonOverPanel,
            UILayer.System,
            new OpenUIParam
            {
                data = new CommonOverPanelData(settlement, failedMission),
                callback = () => ConfirmSettlement(settlement)
            });
    }

    /// <summary>玩家确认后清除存档并回到启动菜单</summary>
    private void ConfirmSettlement(MissionSettlementMemory.Result settlement)
    {
        if (_gameSaveData == null)
        {
            return;
        }

        GlobalInfoManager global = GlobalInfoManager.GetInstance();
        PlayerInfoData run = PlayerInfoManager.GetInstance().GetSnapshot();
        global.RememberStarBoard(run);
        global.SettledAchievements.Merge(run);
        global.RecordSettlement(settlement);
        ReturnToStartMenuInternal(deleteSave: true);
    }

    private void ReturnToStartMenuInternal(bool deleteSave)
    {
        PlayerInfoManager.GetInstance().TurnCompleted -= SaveAfterTurnCompleted;
        MissionAPI.Shutdown();
        Grow2TalentEffectSystem.GetInstance().Clear();
        AchievementProgress.ResetNotices();
        KitchenBackgroundWork.ResetSession();

        if (deleteSave)
        {
            PlayerPrefsSaveSystem.Delete(PlayerSaveSlotId);
            _gameSaveData = null;
        }

        _isInitializingData = false;
        _isPreloadingGameContent = false;
        _isNewGame = false;
        SetProcessState(LauncherProcess.None);

        UIManager.GetInstance().CloseAllPanels();
        DestroyGmPanel();

        gameObject.SetActive(true);
        _loadingRoot.SetActive(false);
        _menuRoot.SetActive(true);
        _loadSaveButton.interactable = PlayerPrefsSaveSystem.Exists(PlayerSaveSlotId);
    }

    private void EnsureGmPanel()
    {
        if (!_enableGmPanel || _gmPanel != null)
        {
            return;
        }

        _gmPanel = GMPanel.Create();
    }

    private void DestroyGmPanel()
    {
        if (_gmPanel != null)
        {
            Destroy(_gmPanel.gameObject);
            _gmPanel = null;
        }
    }

    /// <summary>
    /// 初始化 UI 资源加载和对象池所需的管理组件
    /// </summary>
    private void InitializeGameManager()
    {
        // 场景中已手动创建 GameManager, 因此 return
        return;

        GameManager gameManager = FindObjectOfType<GameManager>();
        if (gameManager == null)
        {
            GameObject gameManagerObject = new GameObject("GameManager");
            gameManager = gameManagerObject.AddComponent<GameManager>();
        }

        if (gameManager.GetComponent<ResourceComponent>() == null)
        {
            gameManager.gameObject.AddComponent<ResourceComponent>();
        }

        if (gameManager.GetComponent<TimerComponent>() == null)
        {
            gameManager.gameObject.AddComponent<TimerComponent>();
        }

        if (gameManager.GetComponent<AudioComponent>() == null)
        {
            gameManager.gameObject.AddComponent<AudioComponent>();
        }
    }

    /// <summary>
    /// 修改 Launcher 状态
    /// </summary>
    private void SetProcessState(LauncherProcess state)
    {
        _process = state;
    }
}

/// <summary>
/// Launcher 状态枚举
/// </summary>
public enum LauncherProcess
{
    None,

    // 预加载：配置、资源目录及本地配置表等
    PreloadBegin,
    PreloadIng,
    PreloadEnd,

    // 连接服务器
    ConnectBegin,
    ConnectIng,
    ConnectEnd,

    // 初始化进度信息
    InitProgressBegin,
    InitProgressIng,
    InitProgressEnd,

    // 初始化数据
    InitDataBegin,
    InitDataIng,
    InitDataEnd,

    // 切换至主菜单
    SwitchSceneBegin,
    SwitchSceneIng,
    SwitchSceneEnd,
}
