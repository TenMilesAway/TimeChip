using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 根据 grow2 DAG 在 Content 坐标系下绘制 GrowItem2 之间的连线。
/// </summary>
[DisallowMultipleComponent]
public sealed class GrowView2TalentLines : MonoBehaviour
{
    private const string LineRootName = "TalentLines";

    [SerializeField] private float _lineThickness = 5f;
    [SerializeField] private float _nodeLinkRadius = 49f;
    [SerializeField] private Color _lineColor = new Color32(162, 179, 148, 255);
    [SerializeField] private Color _activeLineColor = new Color32(44, 163, 132, 255);

    private RectTransform _lineRoot;
    private readonly List<(int fromId, Image image)> _lines = new List<(int, Image)>();
    private readonly List<(int fromId, int toId)> _edgeBuffer = new List<(int fromId, int toId)>();

    public void Rebuild(Grow2TalentGraph graph, IReadOnlyDictionary<int, GrowItem2> items)
    {
        if (graph == null || items == null || items.Count == 0)
        {
            ClearLines();
            return;
        }

        RectTransform content = transform as RectTransform;
        if (content == null)
        {
            return;
        }

        EnsureLineRoot(content);
        ClearLines();
        Canvas.ForceUpdateCanvases();

        graph.CollectEdges(_edgeBuffer);
        for (int index = 0; index < _edgeBuffer.Count; index++)
        {
            (int fromId, int toId) = _edgeBuffer[index];
            if (!items.TryGetValue(fromId, out GrowItem2 fromItem) ||
                !items.TryGetValue(toId, out GrowItem2 toItem) ||
                fromItem == null ||
                toItem == null)
            {
                continue;
            }

            Vector2 fromCenter = GetCenterInSpace(fromItem.RectTransform, content);
            Vector2 toCenter = GetCenterInSpace(toItem.RectTransform, content);
            Vector2 start = fromCenter + Vector2.down * _nodeLinkRadius;
            Vector2 end = toCenter + Vector2.up * _nodeLinkRadius;
            if (Mathf.Abs(fromCenter.x - toCenter.x) > 1f)
            {
                // 分支在两层中间转弯，避开天赋名称和价格。
                float forkY = (start.y + end.y) * 0.5f - 12f;
                Vector2 fork = new Vector2(start.x, forkY);
                Vector2 corner = new Vector2(end.x, forkY);
                CreateStraightLine(fromId, start, fork);
                CreateStraightLine(fromId, fork, corner);
                start = corner;
            }
            CreateStraightLine(fromId, start, end);
        }
    }

    public void RefreshColors(HashSet<int> unlocked)
    {
        foreach ((int fromId, Image image) in _lines)
        {
            image.color = unlocked.Contains(fromId) ? _activeLineColor : _lineColor;
        }
    }

    private void EnsureLineRoot(RectTransform content)
    {
        if (_lineRoot != null)
        {
            _lineRoot.SetAsFirstSibling();
            return;
        }

        GameObject rootObject = new GameObject(LineRootName, typeof(RectTransform));
        _lineRoot = rootObject.GetComponent<RectTransform>();
        _lineRoot.SetParent(content, false);
        _lineRoot.anchorMin = _lineRoot.anchorMax = content.pivot;
        _lineRoot.pivot = new Vector2(0.5f, 0.5f);
        _lineRoot.anchoredPosition = Vector2.zero;
        _lineRoot.sizeDelta = Vector2.zero;
        _lineRoot.SetAsFirstSibling();
    }

    private void CreateStraightLine(int fromId, Vector2 from, Vector2 to)
    {
        GameObject lineObject = new GameObject("Line", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        lineObject.transform.SetParent(_lineRoot, false);

        Image image = lineObject.GetComponent<Image>();
        image.raycastTarget = false;
        image.color = _lineColor;

        RectTransform lineRect = lineObject.GetComponent<RectTransform>();
        lineRect.anchorMin = new Vector2(0.5f, 0.5f);
        lineRect.anchorMax = new Vector2(0.5f, 0.5f);
        lineRect.pivot = new Vector2(0.5f, 0.5f);
        LayoutLine(lineRect, from, to, _lineThickness);
        _lines.Add((fromId, image));
    }

    private static void LayoutLine(RectTransform lineRect, Vector2 from, Vector2 to, float thickness)
    {
        Vector2 delta = to - from;
        float length = delta.magnitude;
        if (length < 0.5f)
        {
            lineRect.sizeDelta = Vector2.zero;
            return;
        }

        lineRect.anchoredPosition = from + delta * 0.5f;
        lineRect.sizeDelta = new Vector2(length, thickness);
        float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
        lineRect.localEulerAngles = new Vector3(0f, 0f, angle);
    }

    private static Vector2 GetCenterInSpace(RectTransform target, RectTransform space)
    {
        Vector3 worldCenter = target.TransformPoint(target.rect.center);
        return space.InverseTransformPoint(worldCenter);
    }

    private void ClearLines()
    {
        foreach (var line in _lines)
        {
            if (line.image != null)
            {
                Destroy(line.image.gameObject);
            }
        }

        _lines.Clear();
    }
}
