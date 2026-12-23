using UnityEngine;
using UnityEngine.UI;

public enum GameSpringFestivalItemKind
{
    Firecrackers = 0,
    LuckyPouch = 1,
    RedEnvelope = 2
}

public class GameSpringFestivalItem : MonoBehaviour
{
    [SerializeField] private Image _icon;
    [SerializeField] private Sprite _firecrackers;
    [SerializeField] private Sprite _luckyPouch;
    [SerializeField] private Sprite _redEnvelope;

    private float _fallSpeed;
    private float _spawnTime;
    private Vector2 _spawnPosition;

    public RectTransform RectTransform => _icon.rectTransform;
    public GameSpringFestivalItemKind Kind { get; private set; }
    public bool IsActive => gameObject.activeSelf;

    public void Configure(GameSpringFestivalItemKind kind, Vector2 spawnPosition, float speed, float spawnTime)
    {
        Kind = kind;
        _fallSpeed = speed;
        _spawnTime = spawnTime;
        _spawnPosition = spawnPosition;
        _icon.sprite = kind switch
        {
            GameSpringFestivalItemKind.LuckyPouch => _luckyPouch,
            GameSpringFestivalItemKind.RedEnvelope => _redEnvelope,
            _ => _firecrackers
        };

        _icon.color = Color.white;
        RectTransform.anchoredPosition = spawnPosition;
        gameObject.SetActive(true);
    }

    /// <summary>检测上一帧到当前帧扫过的区域，避免卡顿时直接穿过篮口。</summary>
    public bool Tick(float elapsed, Rect mouth)
    {
        RectTransform rect = RectTransform;
        float lastY = rect.anchoredPosition.y;
        Vector2 position = _spawnPosition + Vector2.down * (_fallSpeed * (elapsed - _spawnTime));
        rect.anchoredPosition = position;

        Rect bounds = rect.rect;
        bounds.position += position;
        Rect swept = bounds;
        swept.yMax += lastY - position.y;
        if (mouth.Overlaps(swept))
        {
            return true;
        }

        // 错过篮口后淡出，避免掉落物与屏幕下方的计数图标重叠。
        if (bounds.yMax < mouth.yMin)
        {
            float alpha = 1f - (mouth.yMin - bounds.yMax) / bounds.height;
            if (alpha <= 0f)
            {
                Deactivate();
            }
            else
            {
                _icon.color = new Color(1f, 1f, 1f, alpha);
            }
        }

        return false;
    }

    public void Deactivate()
    {
        gameObject.SetActive(false);
    }
}
