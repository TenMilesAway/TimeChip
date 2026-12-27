using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class MysLotteryItem : MonoBehaviour
{
    private readonly LotteryPresentation _prize = new LotteryPresentation();

    [SerializeField] private Image _bg;
    [SerializeField] private Image _icon;
    [SerializeField] private Text _num;
    [SerializeField] private Button _btnDetail;
    [SerializeField] private Text _goldLabel;

    private Color _defaultBackgroundColor;
    private Vector3 _defaultScale;
    private int _itemId;

    private Color _restingColor;

    private void Awake()
    {
        _defaultBackgroundColor = _bg.color;
        _defaultScale = transform.localScale;
        _btnDetail.onClick.AddListener(OpenItemDetail);
    }

    private void OnDestroy()
    {
        _prize.Clear();
        DOTween.Kill(this);
        if (_btnDetail != null)
        {
            _btnDetail.onClick.RemoveListener(OpenItemDetail);
        }
    }

    public void SetData(CommonRewardItemData reward, bool gold)
    {
        _itemId = reward.itemId;
        _goldLabel.gameObject.SetActive(gold);
        _restingColor = gold ? new Color(1f, 0.78f, 0.34f) : _defaultBackgroundColor;
        _bg.color = _restingColor;
        _num.text = $"×{reward.itemCount}";
        _num.raycastTarget = false;
        _prize.ShowIcon(_icon, reward.itemId, 48f);
        SetHighlighted(false);
    }

    private void OpenItemDetail()
    {
        LotteryPresentation.OpenDetail(_itemId);
    }

    public void SetHighlighted(bool highlighted)
    {
        DOTween.Kill(this);
        if (!gameObject.activeInHierarchy)
        {
            return;
        }

        _bg.DOColor(highlighted ? new Color(1f, 0.57f, 0.27f) : _restingColor, 0.08f)
            .SetTarget(this);
        transform.DOScale(_defaultScale * (highlighted ? 1.08f : 1f), 0.08f)
            .SetEase(Ease.OutQuad)
            .SetTarget(this);
    }

    public void PlayRewardRevealAnimation()
    {
        DOTween.Kill(this);
        _bg.color = Color.yellow;

        DOTween.Sequence()
            .Append(transform.DOScale(_defaultScale * 0.92f, 0.06f))
            .Append(transform.DOScale(_defaultScale * 1.18f, 0.18f).SetEase(Ease.OutBack))
            .Append(transform.DOScale(_defaultScale * 1.08f, 0.14f))
            .SetUpdate(true)
            .SetTarget(this);
    }
}
