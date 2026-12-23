using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class GameSpringFestivalBasket : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private RectTransform _basket;
    private RectTransform _bounds;
    private Func<bool> _canMove;
    private int? _pointerId;
    private float _lastPointerX;

    public void Configure(RectTransform basket, Func<bool> canMove)
    {
        _basket = basket;
        _bounds = transform as RectTransform;
        _canMove = canMove;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (_pointerId.HasValue || !TryGetLocalX(eventData, eventData.pressPosition, out _lastPointerX))
        {
            return;
        }

        _pointerId = eventData.pointerId;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (_pointerId != eventData.pointerId || !TryGetLocalX(eventData, eventData.position, out float x))
        {
            return;
        }

        // 被鞭炮定住时也跟踪手指，恢复移动后不会突然跳到另一侧。
        float movement = x - _lastPointerX;
        _lastPointerX = x;
        if (!_canMove())
        {
            return;
        }

        float limit = Mathf.Max(0f, (_bounds.rect.width - _basket.rect.width) * 0.5f);
        Vector2 position = _basket.anchoredPosition;
        position.x = Mathf.Clamp(position.x + movement, -limit, limit);
        _basket.anchoredPosition = position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (_pointerId == eventData.pointerId)
        {
            _pointerId = null;
        }
    }

    private void OnDisable()
    {
        _pointerId = null;
    }

    private bool TryGetLocalX(PointerEventData eventData, Vector2 point, out float x)
    {
        bool success = RectTransformUtility.ScreenPointToLocalPointInRectangle(
            _bounds, point, eventData.pressEventCamera, out Vector2 localPoint);
        x = localPoint.x;
        return success;
    }
}
