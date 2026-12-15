using DG.Tweening;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public class ItemPopAnimation : MonoBehaviour
{
    [Header("Animation")]
    [SerializeField, Min(0f)] private float _overshootScale = 1.15f;
    [SerializeField, Min(0f)] private float _popDuration = 0.2f;
    [SerializeField, Min(0f)] private float _settleDuration = 0.12f;

    private Vector3 _originalScale = Vector3.one;

#if UNITY_EDITOR
    private static bool _editorUpdateHooked;
    private static double _lastEditorTime;
#endif

    private void OnEnable()
    {
        if (transform.localScale.sqrMagnitude > 0.0001f)
        {
            _originalScale = transform.localScale;
        }

        DOTween.Kill(this);
        transform.localScale = Vector3.zero;

        Sequence pop = DOTween.Sequence()
            .Append(transform.DOScale(_originalScale * _overshootScale, _popDuration).SetEase(Ease.OutBack))
            .Append(transform.DOScale(_originalScale, _settleDuration).SetEase(Ease.OutQuad))
            .SetTarget(this);

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            pop.SetUpdate(UpdateType.Manual);
            EnsureEditorUpdate();
        }
#endif
    }

    private void OnDisable()
    {
        DOTween.Kill(this);
        transform.localScale = _originalScale;
    }

#if UNITY_EDITOR
    private static void EnsureEditorUpdate()
    {
        if (_editorUpdateHooked)
        {
            return;
        }

        _editorUpdateHooked = true;
        _lastEditorTime = EditorApplication.timeSinceStartup;
        EditorApplication.update += UpdateEditorTweens;
    }

    private static void UpdateEditorTweens()
    {
        if (Application.isPlaying)
        {
            return;
        }

        double now = EditorApplication.timeSinceStartup;
        float deltaTime = (float)(now - _lastEditorTime);
        _lastEditorTime = now;
        if (deltaTime <= 0f || deltaTime > 0.1f)
        {
            deltaTime = 0.016f;
        }

        DOTween.ManualUpdate(deltaTime, deltaTime);
    }
#endif
}
