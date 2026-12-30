using UnityEngine;
using UnityEngine.UI;

public sealed class AchievementToast : UIBasePanel
{
    internal const string Path = "Assets/Art/Achievement/Prefab/AchievementToast.prefab";
    internal static bool IsOpening { get; private set; }

    [SerializeField] private CanvasGroup _card;
    [SerializeField] private Image _badge;
    [SerializeField] private Sprite[] _levels;
    [SerializeField] private Text _title;
    [SerializeField] private Text _points;
    [SerializeField, Min(0.01f)] private float _fadeIn = 0.32f;
    [SerializeField, Min(0)] private float _hold = 2.1f;
    [SerializeField, Min(0.01f)] private float _fadeOut = 0.42f;

    private RectTransform _rect;
    private Vector2 _origin;
    private float _elapsed;

    internal static async void Show(cfg.Achievement entry)
    {
        IsOpening = true;
        try
        {
            var panel = await UIManager.GetInstance().OpenPanelAsync(
                Path, UILayer.System, new OpenUIParam { data = entry });
            if (panel != null) return;
        }
        catch (System.Exception error)
        {
            Debug.LogException(error);
        }
        finally
        {
            IsOpening = false;
        }

        CommonTipView.Show($"达成「{entry.Name}」  时光点数 +{entry.TimePoint}");
    }

    private void Awake()
    {
        _isBlockingWindow = false;
        _rect = (RectTransform)_card.transform;
        _origin = _rect.anchoredPosition;
    }

    protected override void InitHandle(OpenUIParam param)
    {
        var entry = (cfg.Achievement)param.data;
        _title.text = entry.Name;
        _points.text = $"+{entry.TimePoint}";
        _badge.sprite = _levels[Mathf.Clamp(entry.Level - 1, 0, _levels.Length - 1)];
    }

    protected override void ShowHandle()
    {
        _elapsed = 0f;
        _card.alpha = 0f;
        _rect.anchoredPosition = _origin + Vector2.down * 48f;
        GameManager.Audio.Play(AudioDefine.SFXMessageOpen);
    }

    private void Update()
    {
        _elapsed += Time.unscaledDeltaTime;
        float enter = Mathf.Clamp01(_elapsed / _fadeIn);
        float exit = Mathf.Clamp01((_elapsed - _fadeIn - _hold) / _fadeOut);
        _card.alpha = enter * (1f - exit);
        float remaining = 1f - enter;
        _rect.anchoredPosition = _origin + Vector2.up *
            (32f * exit * exit - 48f * remaining * remaining * remaining);
        if (exit >= 1f) Close();
    }

    public override string GetPanelName() => Path;
}
