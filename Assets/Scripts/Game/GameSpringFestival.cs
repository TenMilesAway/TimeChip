using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class GameSpringFestival : UIBasePanel
{
    private const int LuckyPouchItemId = 3102;
    private const int RedEnvelopeItemId = 3103;

    // 每组六件，第一件固定为福袋，避免开场和连续出现鞭炮。
    private static readonly GameSpringFestivalItemKind[] Wave =
    {
        GameSpringFestivalItemKind.LuckyPouch,
        GameSpringFestivalItemKind.LuckyPouch,
        GameSpringFestivalItemKind.LuckyPouch,
        GameSpringFestivalItemKind.RedEnvelope,
        GameSpringFestivalItemKind.RedEnvelope,
        GameSpringFestivalItemKind.Firecrackers
    };

    [SerializeField] private RectTransform _generator;
    [SerializeField] private RectTransform _basket;
    [SerializeField] private RectTransform _basketCollider;
    [SerializeField] private RectTransform _game;
    [SerializeField] private GameSpringFestivalItem _itemPrefab;
    [SerializeField] private GameObject _goStart;
    [SerializeField] private Button _btnStart;
    [SerializeField] private Button _btnClose;
    [SerializeField] private Text _txtPouchNum;
    [SerializeField] private Text _txtRedEnvelopeMNum;
    [SerializeField] private Text _txtTime;
    [SerializeField] private Text _txtHazard;
    [SerializeField] private Text _txtStun;
    [SerializeField, Min(1f)] private float _gameDuration = 20f;
    [SerializeField, Min(1)] private int _waveCount = 4;
    [SerializeField, Min(1f)] private float _itemFallSpeedMin = 320f;
    [SerializeField, Min(1f)] private float _itemFallSpeedMax = 440f;
    [SerializeField, Min(0f)] private float _firecrackerStunDuration = 1f;

    private readonly List<GameSpringFestivalItem> _items = new List<GameSpringFestivalItem>();
    private readonly GameSpringFestivalItemKind[] _wave = new GameSpringFestivalItemKind[Wave.Length];
    private Image _basketImage;
    private bool _isGameStarted;
    private int _startAge;
    private int _spawnSerial;
    private int _pouchCount;
    private int _envelopeCount;
    private int _displayedSeconds;
    private float _elapsed;
    private float _spawnInterval;
    private float _stunRemaining;

    private int TotalDrops => _waveCount * Wave.Length;

    private void Awake()
    {
        _basketImage = _basket.GetComponent<Image>();
        _game.gameObject.AddComponent<GameSpringFestivalBasket>().Configure(
            _basket, () => _isGameStarted && _stunRemaining <= 0f);
        _btnStart.onClick.AddListener(OnStartButtonClicked);
        _btnClose.onClick.AddListener(ClosePanel);
    }

    protected override void InitHandle(OpenUIParam param)
    {
        base.InitHandle(param);
        ResetGameState();
    }

    protected override void HideHandle()
    {
        _isGameStarted = false;
        ClearActiveItems();
        base.HideHandle();
    }

    protected override void OnDestroy()
    {
        _btnStart.onClick.RemoveListener(OnStartButtonClicked);
        _btnClose.onClick.RemoveListener(ClosePanel);
        base.OnDestroy();
    }

    public override string GetPanelName()
    {
        return GlobalDefine.GameSpringFestival;
    }

    private void ResetGameState()
    {
        _isGameStarted = false;
        ClearActiveItems();
        _spawnSerial = 0;
        _pouchCount = 0;
        _envelopeCount = 0;
        _elapsed = 0f;
        _displayedSeconds = -1;
        _basket.anchoredPosition = new Vector2(0f, _basket.anchoredPosition.y);
        _txtHazard.text = $"接到爆竹会定住{_firecrackerStunDuration:0.##}秒";
        SetStun(0f);
        RefreshCountTexts();
        RefreshTimeText();
        SetStartUiVisible(true);
    }

    private void OnStartButtonClicked()
    {
        if (_isGameStarted)
        {
            return;
        }

        PlayerInfoManager player = PlayerInfoManager.GetInstance();
        if (!player.CanPlaySpringFestival())
        {
            Close();
            CommonTipView.Show("本次新春接福已结束，明年一月再来吧！");
            return;
        }

        UiButtonAudio.PlayClick();
        _startAge = player.CurrentAge;
        SetStartUiVisible(false);

        // 按最后一件的飞行时间预留接取窗口，避免在倒计时结束前生成接不到的奖励。
        float fallDistance = _generator.anchoredPosition.y - GetBasketMouth().center.y;
        float lastFallTime = fallDistance / _itemFallSpeedMax;
        _spawnInterval = Mathf.Max(0.1f, (_gameDuration - lastFallTime - 0.25f) / (TotalDrops - 1));
        _isGameStarted = true;
        SpawnItem();
    }

    private void Update()
    {
        if (!_isGameStarted)
        {
            return;
        }

        float deltaTime = Mathf.Min(Time.deltaTime, _gameDuration - _elapsed);
        _elapsed += deltaTime;
        if (_stunRemaining > 0f)
        {
            _stunRemaining -= deltaTime;
            if (_stunRemaining <= 0f)
            {
                SetStun(0f);
            }
        }

        // 使用开局后的绝对时间调度，低帧率不会逐件累积等待误差。
        while (_spawnSerial < TotalDrops && _elapsed >= _spawnSerial * _spawnInterval)
        {
            SpawnItem();
        }

        Rect mouth = GetBasketMouth();
        for (int i = 0; i < _items.Count; i++)
        {
            GameSpringFestivalItem item = _items[i];
            if (!item.IsActive)
            {
                continue;
            }

            if (item.Tick(_elapsed, mouth))
            {
                Pickup(item.Kind);
                item.Deactivate();
            }
        }

        RefreshTimeText();
        if (_elapsed >= _gameDuration)
        {
            EndGameAndGrantRewards();
        }
    }

    private Rect GetBasketMouth()
    {
        // 统一用游戏区域的局部坐标，避免屏幕缩放影响碰撞和回收距离。
        Rect mouth = _basketCollider.rect;
        mouth.position += _basket.anchoredPosition + _basketCollider.anchoredPosition;
        return mouth;
    }

    private void SpawnItem()
    {
        int waveIndex = _spawnSerial % Wave.Length;
        if (waveIndex == 0)
        {
            Wave.CopyTo(_wave, 0);
            for (int i = _wave.Length - 1; i > 1; i--)
            {
                int j = TurnRandom.Range($"GameSpringFestival.Wave.{_spawnSerial}.{i}", 1, i + 1);
                (_wave[i], _wave[j]) = (_wave[j], _wave[i]);
            }
        }

        // 掉落物随面板加载并在本局循环复用，开始计时后无需再等待异步资源。
        GameSpringFestivalItem item = _items.Find(candidate => !candidate.IsActive);
        if (item == null)
        {
            item = Instantiate(_itemPrefab, _game);
            _items.Add(item);
            _basket.SetAsLastSibling();
        }

        float halfWidth = Mathf.Max(0f, (_generator.rect.width - item.RectTransform.rect.width) * 0.5f);
        float x = TurnRandom.Range($"GameSpringFestival.SpawnX.{_spawnSerial}", -halfWidth, halfWidth);
        float speed = Mathf.Lerp(_itemFallSpeedMin, _itemFallSpeedMax, (float)_spawnSerial / (TotalDrops - 1));
        item.Configure(_wave[waveIndex], new Vector2(x, _generator.anchoredPosition.y),
            speed, _spawnSerial * _spawnInterval);
        _spawnSerial++;
    }

    private void Pickup(GameSpringFestivalItemKind kind)
    {
        switch (kind)
        {
            case GameSpringFestivalItemKind.LuckyPouch:
                _pouchCount++;
                break;
            case GameSpringFestivalItemKind.RedEnvelope:
                _envelopeCount++;
                break;
            case GameSpringFestivalItemKind.Firecrackers:
                SetStun(_firecrackerStunDuration);
                GameManager.Audio.Play(AudioDefine.SFXClickFail);
                return;
        }

        RefreshCountTexts();
        GameManager.Audio.Play(AudioDefine.SFXClick);
    }

    private void SetStun(float seconds)
    {
        _stunRemaining = seconds;
        _basketImage.color = seconds > 0f ? new Color(1f, 0.5f, 0.5f) : Color.white;
        _txtStun.gameObject.SetActive(seconds > 0f);
    }

    private void EndGameAndGrantRewards()
    {
        if (!_isGameStarted)
        {
            return;
        }

        _isGameStarted = false;
        if (!PlayerInfoManager.GetInstance().TryCompleteSpringFestival(_startAge))
        {
            Close();
            return;
        }

        List<CommonRewardItemData> rewards = new List<CommonRewardItemData>(2);
        if (_pouchCount > 0)
        {
            rewards.Add(new CommonRewardItemData { itemId = LuckyPouchItemId, itemCount = _pouchCount });
        }

        if (_envelopeCount > 0)
        {
            rewards.Add(new CommonRewardItemData { itemId = RedEnvelopeItemId, itemCount = _envelopeCount });
        }

        Close();
        if (rewards.Count == 0)
        {
            CommonTipView.Show("这次没接到福袋或红包，明年再试试吧！");
            return;
        }

        UIManager ui = UIManager.GetInstance();
        ui.GrantRewardsImmediately(rewards);
        ui.QueueRewardPanel(new OpenUIParam { data = rewards, rewardsAlreadyGranted = true });
    }

    private void ClosePanel()
    {
        if (!_isGameStarted)
        {
            GameManager.Audio.Play(AudioDefine.SFXClose);
            Close();
        }
    }

    private void ClearActiveItems()
    {
        foreach (GameSpringFestivalItem item in _items)
        {
            item.Deactivate();
        }
    }

    private void SetStartUiVisible(bool visible)
    {
        _game.gameObject.SetActive(!visible);
        _btnStart.gameObject.SetActive(visible);
        _btnClose.gameObject.SetActive(visible);
        _goStart.SetActive(visible);
    }

    private void RefreshCountTexts()
    {
        _txtPouchNum.text = _pouchCount.ToString();
        _txtRedEnvelopeMNum.text = _envelopeCount.ToString();
    }

    private void RefreshTimeText()
    {
        int seconds = Mathf.CeilToInt(_gameDuration - _elapsed);
        if (_displayedSeconds != seconds)
        {
            _displayedSeconds = seconds;
            _txtTime.text = $"{seconds / 60:00}:{seconds % 60:00}";
        }
    }
}
