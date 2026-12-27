using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class CardLotteryItem : MonoBehaviour, IPointerClickHandler
{
    private System.Action _onSelect;
    private int _itemId;
    private Vector3 _defaultScale;
    private Image _back;

    private readonly LotteryPresentation _prize = new LotteryPresentation();

    [SerializeField] private Image _icon;
    [SerializeField] private Text _num;

    [SerializeField] private GameObject _goCardBg;     // 未翻牌时的 GO
    [SerializeField] private GameObject _goSelectedBg; // 翻牌后的 GO

    private Vector3 _defaultRotation;

    private void Awake()
    {
        _defaultRotation = transform.localEulerAngles;
        _defaultScale = transform.localScale;
        _back = _goCardBg.GetComponent<Image>();
    }

    private void OnDestroy()
    {
        _prize.Clear();
        DOTween.Kill(this);
    }

    public void Bind(System.Action onSelect)
    {
        _onSelect = onSelect;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (_itemId > 0) LotteryPresentation.OpenDetail(_itemId);
        else
        {
            UiButtonAudio.PlayClick();
            _onSelect?.Invoke();
        }
    }

    public void SetSelected(bool selected)
    {
        _back.color = selected ? new Color(1f, 0.75f, 0.28f) : Color.white;
        transform.localScale = _defaultScale * (selected ? 1.09f : 1f);
    }

    public void PlayLinePulse(int offset)
    {
        DOTween.Kill(this);
        transform.localScale = _defaultScale;
        transform.DOScale(_defaultScale * 1.11f, 0.15f).SetDelay(offset * 0.075f)
            .SetLoops(2, LoopType.Yoyo).SetUpdate(true).SetTarget(this);
    }

    public void SetUnopened()
    {
        DOTween.Kill(this);
        transform.localEulerAngles = _defaultRotation;
        _prize.Clear();
        _icon.enabled = false;
        _num.text = string.Empty;
        _itemId = 0;
        _goCardBg.SetActive(true);
        _goSelectedBg.SetActive(false);
    }

    public void SetOpened(CommonRewardItemData reward)
    {
        DOTween.Kill(this);
        transform.localEulerAngles = _defaultRotation;
        _goCardBg.SetActive(false);
        _goSelectedBg.SetActive(true);
        SetRewardPresentation(reward);
    }

    public void PlayRevealAnimation(CommonRewardItemData reward)
    {
        DOTween.Kill(this);
        _prize.Clear();
        _icon.enabled = false;
        _num.text = string.Empty;
        _goCardBg.SetActive(true);
        _goSelectedBg.SetActive(false);
        transform.localEulerAngles = _defaultRotation;

        DOTween.Sequence()
            .Append(transform.DOLocalRotate(
                _defaultRotation + new Vector3(0f, 90f, 0f),
                0.18f,
                RotateMode.FastBeyond360))
            .AppendCallback(() =>
            {
                _goCardBg.SetActive(false);
                _goSelectedBg.SetActive(true);
                SetRewardPresentation(reward);
            })
            .Append(transform.DOLocalRotate(
                _defaultRotation,
                0.18f,
                RotateMode.Fast))
            .SetUpdate(true)
            .SetTarget(this);
    }

    private void SetRewardPresentation(CommonRewardItemData reward)
    {
        _itemId = reward.itemId;
        _num.text = $"×{reward.itemCount}";
        _num.raycastTarget = false;
        _prize.ShowIcon(_icon, _itemId, 72f);
    }
}
