using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class BoxLotteryItem : MonoBehaviour
{
    private readonly LotteryPresentation _prize = new LotteryPresentation();

    [SerializeField] private GameObject _goSelected; // 选中后展示的 GO
    [SerializeField] private Button _btnSelect;      // 选中按钮
    [SerializeField, Min(0f)] private float _selectedRiseOffset = 20f;
    [SerializeField] private Image _openedIcon;
    [SerializeField] private Text _openedName;
    private Image _lid;
    private int _openedId;

    private RectTransform _rectTransform;
    private Vector2 _defaultAnchoredPosition;
    private Vector3 _defaultScale;

    public event Action<BoxLotteryItem> Selected;

    private void Awake()
    {
        CachePresentationState();
        _btnSelect.onClick.AddListener(Select);
    }

    private void OnDestroy()
    {
        _prize.Clear();
        DOTween.Kill(this);

        if (_btnSelect != null)
        {
            _btnSelect.onClick.RemoveListener(Select);
        }
    }

    public void SetSelected(bool selected)
    {
        if (_openedId > 0) return;
        DOTween.Kill(this);
        _goSelected.SetActive(selected);

        Vector2 targetPosition = _defaultAnchoredPosition +
            (selected ? Vector2.up * _selectedRiseOffset : Vector2.zero);
        Vector3 targetScale = _defaultScale * (selected ? 1.08f : 1f);

        DOTween.Sequence()
            .Append(_rectTransform.DOAnchorPos(targetPosition, 0.2f).SetEase(Ease.OutBack))
            .Join(transform.DOScale(targetScale, 0.2f).SetEase(Ease.OutBack))
            .SetUpdate(true)
            .SetTarget(this);
    }

    public void PlayDrawAnimation(CommonRewardItemData reward)
    {
        DOTween.Kill(this);
        DOTween.Sequence()
            .Append(transform.DOScale(_defaultScale * 0.91f, 0.1f))
            .Append(transform.DOScale(_defaultScale * 1.12f, 0.15f).SetEase(Ease.OutBack))
            .Append(transform.DOScaleX(0f, 0.12f))
            .AppendCallback(() => Reveal(reward))
            .Append(transform.DOScale(_defaultScale, 0.22f).SetEase(Ease.OutBack))
            .Join(_rectTransform.DOAnchorPos(_defaultAnchoredPosition, 0.2f))
            .SetUpdate(true)
            .SetTarget(this);
    }

    public void ShowOpened(CommonRewardItemData reward)
    {
        DOTween.Kill(this);
        CachePresentationState();
        _rectTransform.anchoredPosition = _defaultAnchoredPosition;
        transform.localScale = _defaultScale;
        Reveal(reward);
    }

    private void Reveal(CommonRewardItemData reward)
    {
        _openedId = reward.itemId;
        _goSelected.SetActive(false);
        _lid.color = new Color(1f, 1f, 1f, 0.12f);
        _openedName.text = LotteryPresentation.Name(reward);
        _openedName.gameObject.SetActive(true);
        _prize.ShowIcon(_openedIcon, reward.itemId, 108f);
    }

    public void ResetPresentation()
    {
        DOTween.Kill(this);
        CachePresentationState();
        _openedId = 0;
        _prize.Clear();
        _openedIcon.enabled = false;
        _openedName.gameObject.SetActive(false);
        _lid.color = Color.white;
        _goSelected.SetActive(false);
        _rectTransform.anchoredPosition = _defaultAnchoredPosition;
        transform.localScale = _defaultScale;
    }

    private void CachePresentationState()
    {
        if (_rectTransform != null)
        {
            return;
        }

        _lid = GetComponent<Image>();
        _rectTransform = transform as RectTransform;
        _defaultAnchoredPosition = _rectTransform.anchoredPosition;
        _defaultScale = transform.localScale;
    }

    private void Select()
    {
        if (_openedId > 0)
        {
            LotteryPresentation.OpenDetail(_openedId);
            return;
        }
        UiButtonAudio.PlayClick();
        Selected?.Invoke(this);
    }
}
