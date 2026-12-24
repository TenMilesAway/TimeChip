using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class GrowItem2 : MonoBehaviour
{
    [SerializeField] private Image _imgIconUnlock;
    [SerializeField] private Image _imgIconLock;
    [SerializeField] private Image _imgBGUnlock;
    [SerializeField] private Image _imgCheck;
    [SerializeField] private Image _imgLabel;
    [SerializeField] private Text _txtLabel;
    [SerializeField] private Sprite _selectedLabel;
    [SerializeField] private Button _btnDetail;
    [SerializeField] private int _growID;

    private RectTransform _rectTransform;
    private Vector3 _baseScale;
    private Sprite _normalLabel;
    private Sequence _juiceSequence;
    private bool _isUnlockAnimating;

    public int GrowId => _growID;
    public RectTransform RectTransform => _rectTransform;

    private void Awake()
    {
        _rectTransform = transform as RectTransform;
        _normalLabel = _imgLabel.sprite;
        _baseScale = _rectTransform != null ? _rectTransform.localScale : Vector3.one;
        if (_btnDetail == null)
        {
            _btnDetail = GetComponent<Button>();
        }

        if (_imgBGUnlock != null)
        {
            _imgBGUnlock.fillAmount = 0f;
        }
    }

    private void OnDisable()
    {
        _isUnlockAnimating = false;
        KillJuiceTween();
        if (_rectTransform != null)
        {
            _rectTransform.localScale = _baseScale;
            _rectTransform.localRotation = Quaternion.identity;
        }
    }

    public void BindDetailClick(Action<GrowItem2> onDetail)
    {
        if (_btnDetail == null)
        {
            return;
        }

        _btnDetail.onClick.RemoveAllListeners();
        _btnDetail.onClick.AddListener(() => onDetail?.Invoke(this));
    }

    public void RefreshVisual(cfg.Grow2 node, bool unlocked, bool prerequisiteMet, bool selected)
    {
        if (_isUnlockAnimating)
        {
            return;
        }

        // 锁定时也保留图标和价格，让玩家能提前挑选下一条路线。
        bool locked = !unlocked && !prerequisiteMet;
        _imgIconLock.gameObject.SetActive(locked);
        _imgCheck.gameObject.SetActive(unlocked);
        _imgIconUnlock.color = locked ? new Color(0.78f, 0.78f, 0.78f, 0.78f) : Color.white;
        _imgBGUnlock.fillAmount = unlocked ? 1f : 0f;
        _imgLabel.sprite = selected ? _selectedLabel : _normalLabel;
        _imgLabel.pixelsPerUnitMultiplier = selected ? 0.9f : 1.8f;
        _txtLabel.color = selected ? new Color32(92, 49, 12, 255)
            : unlocked ? new Color32(31, 106, 79, 255)
            : locked ? new Color32(103, 103, 102, 255) : new Color32(88, 61, 41, 255);
        _txtLabel.text = unlocked ? node.Name : $"{node.Name}  <color=#28668C>{node.MemoryPointCost}</color>";
    }

    public void ApplyUnlockHoldProgress(float progress)
    {
        if (_imgBGUnlock != null)
        {
            _imgBGUnlock.fillAmount = progress;
        }

        if (progress <= 0f)
        {
            return;
        }

        if (_juiceSequence == null || !_juiceSequence.IsActive())
        {
            StartJuiceTween();
        }
    }

    public void BeginUnlockHold()
    {
        _isUnlockAnimating = true;
        if (_imgBGUnlock != null)
        {
            _imgBGUnlock.fillAmount = 0f;
        }

        StartJuiceTween();
    }

    public void CancelUnlockHold()
    {
        _isUnlockAnimating = false;
        KillJuiceTween();
        if (_imgBGUnlock != null)
        {
            _imgBGUnlock.fillAmount = 0f;
        }

        if (_rectTransform != null)
        {
            _rectTransform.localScale = _baseScale;
            _rectTransform.localRotation = Quaternion.identity;
        }
    }

    public void CompleteUnlockVisual()
    {
        _isUnlockAnimating = false;
        KillJuiceTween();
        if (_imgBGUnlock != null)
        {
            _imgBGUnlock.fillAmount = 1f;
        }

        if (_imgIconLock != null)
        {
            _imgIconLock.gameObject.SetActive(false);
        }

        if (_imgIconUnlock != null)
        {
            _imgIconUnlock.gameObject.SetActive(true);
        }

        if (_rectTransform != null)
        {
            _rectTransform.localScale = _baseScale;
            _rectTransform.localRotation = Quaternion.identity;
            _rectTransform.DOPunchScale(Vector3.one * 0.18f, 0.35f, 8, 0.8f).SetUpdate(true);
        }
    }

    private void StartJuiceTween()
    {
        KillJuiceTween();
        if (_rectTransform == null)
        {
            return;
        }

        _rectTransform.localScale = _baseScale;
        _juiceSequence = DOTween.Sequence().SetUpdate(true).SetTarget(_rectTransform);
        _juiceSequence.Append(
            _rectTransform.DOScale(_baseScale * 1.08f, 0.12f).SetEase(Ease.OutQuad));
        _juiceSequence.Append(
            _rectTransform.DOScale(_baseScale * 0.96f, 0.1f).SetEase(Ease.InOutSine));
        _juiceSequence.SetLoops(-1, LoopType.Yoyo);
        _rectTransform.DORotate(new Vector3(0f, 0f, 6f), 0.18f, RotateMode.Fast)
            .SetEase(Ease.InOutSine)
            .SetLoops(-1, LoopType.Yoyo)
            .SetUpdate(true)
            .SetTarget(_rectTransform);
    }

    private void KillJuiceTween()
    {
        if (_rectTransform != null)
        {
            DOTween.Kill(_rectTransform);
        }

        if (_juiceSequence != null && _juiceSequence.IsActive())
        {
            _juiceSequence.Kill();
        }

        _juiceSequence = null;
    }
}
