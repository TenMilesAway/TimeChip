using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class GameLanternItem : MonoBehaviour
{
    private const float FloatDistanceMin = 8f;
    private const float FloatDistanceMax = 16f;
    private const float FloatDurationMin = 1.2f;
    private const float FloatDurationMax = 2.4f;
    private const float RestDurationMin = 0.4f;
    private const float RestDurationMax = 2.8f;

    [SerializeField] private Text _txtName;
    [SerializeField] private Button _btnLantern;
    [SerializeField] private GameObject _goName;
    [SerializeField] private GameObject _goPass;
    [SerializeField] private GameObject _goWrong;

    private int _slotIndex = -1;
    private Action<int> _onLanternClicked;
    private RectTransform _floatRect;
    private Vector2 _floatOrigin;
    private bool _hasFloatOrigin;
    private Sequence _floatSequence;

    private void Awake()
    {
        if (_btnLantern != null)
        {
            _btnLantern.onClick.AddListener(OnLanternButtonClicked);
        }
    }

    private void OnEnable()
    {
        PlayFloatAnimation();
    }

    private void OnDisable()
    {
        StopFloatAnimation();
    }

    private void OnDestroy()
    {
        StopFloatAnimation();
        if (_btnLantern != null)
        {
            _btnLantern.onClick.RemoveListener(OnLanternButtonClicked);
        }
    }

    public void Configure(int slotIndex, Action<int> onLanternClicked)
    {
        _slotIndex = slotIndex;
        _onLanternClicked = onLanternClicked;
    }

    public void ApplyDisplay(string lanternName, AugustLanternRiddleAnswerState answerState)
    {
        if (_txtName != null)
        {
            _txtName.text = lanternName ?? string.Empty;
        }

        bool answered = answerState != AugustLanternRiddleAnswerState.Unanswered;
        if (_goName != null)
        {
            _goName.SetActive(!answered);
        }

        if (_goPass != null)
        {
            _goPass.SetActive(answerState == AugustLanternRiddleAnswerState.Correct);
        }

        if (_goWrong != null)
        {
            _goWrong.SetActive(answerState == AugustLanternRiddleAnswerState.Wrong);
        }

        if (_btnLantern != null)
        {
            _btnLantern.interactable = !answered;
        }
    }

    public void ShowAnswerResult(bool isCorrect)
    {
        if (_goName != null)
        {
            _goName.SetActive(false);
        }

        if (_goPass != null)
        {
            _goPass.SetActive(isCorrect);
        }

        if (_goWrong != null)
        {
            _goWrong.SetActive(!isCorrect);
        }

        if (_btnLantern != null)
        {
            _btnLantern.interactable = false;
        }
    }

    private void OnLanternButtonClicked()
    {
        if (_slotIndex < 0)
        {
            return;
        }

        _onLanternClicked?.Invoke(_slotIndex);
    }

    private void PlayFloatAnimation()
    {
        if (!isActiveAndEnabled)
        {
            return;
        }

        if (_floatRect == null)
        {
            _floatRect = transform as RectTransform;
        }

        if (_floatRect == null)
        {
            return;
        }

        if (!_hasFloatOrigin)
        {
            _floatOrigin = _floatRect.anchoredPosition;
            _hasFloatOrigin = true;
        }

        float distance = UnityEngine.Random.Range(FloatDistanceMin, FloatDistanceMax);
        float duration = UnityEngine.Random.Range(FloatDurationMin, FloatDurationMax);
        float restDuration = UnityEngine.Random.Range(RestDurationMin, RestDurationMax);
        float startDelay = _floatSequence == null ? UnityEngine.Random.Range(0f, 1.5f) : 0f;

        _floatSequence = DOTween.Sequence();
        _floatSequence.SetLink(gameObject, LinkBehaviour.KillOnDisable);
        _floatSequence.SetDelay(startDelay);
        _floatSequence.Append(
            _floatRect.DOAnchorPosY(_floatOrigin.y + distance, duration).SetEase(Ease.InOutSine));
        _floatSequence.Append(
            _floatRect.DOAnchorPosY(_floatOrigin.y, duration).SetEase(Ease.InOutSine));
        _floatSequence.AppendInterval(restDuration);
        _floatSequence.OnComplete(() =>
        {
            if (this == null || !isActiveAndEnabled)
            {
                return;
            }

            PlayFloatAnimation();
        });
    }

    private void StopFloatAnimation()
    {
        if (_floatSequence != null)
        {
            _floatSequence.Kill(false);
            _floatSequence = null;
        }

        if (_floatRect == null)
        {
            return;
        }

        _floatRect.DOKill(false);
        if (_hasFloatOrigin)
        {
            _floatRect.anchoredPosition = _floatOrigin;
        }
    }
}
