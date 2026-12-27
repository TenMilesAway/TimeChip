using UnityEngine;
using UnityEngine.UI;

/// <summary>食堂木牌、食谱纸张与瓷盘标签使用同一组圆角和描边，不额外生成纹理。</summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class KitchenCard : MaskableGraphic
{
    public override Texture mainTexture => Texture2D.whiteTexture;
    private float _radius;
    private Color _edge;
    private Color _bottom;

    internal void Paint(float radius, Color top, Color bottom, Color edge)
    {
        _radius = radius;
        _bottom = bottom;
        _edge = edge;
        color = top;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        Rect r = GetPixelAdjustedRect();
        if (r.width <= 0 || r.height <= 0) return;
        if (_edge.a > 0)
        {
            Layer(mesh, r, _radius, _edge, _edge);
            r = new Rect(r.xMin + 2, r.yMin + 3, r.width - 4, r.height - 5);
        }
        if (r.width > 0 && r.height > 0) Layer(mesh, r, _radius - 2, color, _bottom);
    }

    private static void Layer(VertexHelper mesh, Rect r, float radius, Color top, Color bottom)
    {
        float curve = Mathf.Clamp(radius, 0f, Mathf.Min(r.width, r.height) * 0.5f);
        int first = mesh.currentVertCount;
        mesh.AddVert(r.center, Color.Lerp(top, bottom, 0.5f), Vector2.zero);
        const int steps = 7;
        for (int corner = 0; corner < 4; corner++)
        {
            Vector2 center = new Vector2(corner == 0 || corner == 3 ? r.xMax - curve : r.xMin + curve,
                corner < 2 ? r.yMax - curve : r.yMin + curve);
            for (int index = 0; index <= steps; index++)
            {
                float angle = (corner + index / (float)steps) * Mathf.PI * 0.5f;
                Vector2 point = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * curve;
                int vertex = mesh.currentVertCount;
                mesh.AddVert(point, Color.Lerp(bottom, top, Mathf.InverseLerp(r.yMin, r.yMax, point.y)), Vector2.zero);
                if (vertex > first + 1) mesh.AddTriangle(first, vertex, vertex - 1);
            }
        }
        mesh.AddTriangle(first, first + 1, mesh.currentVertCount - 1);
    }
}

internal static class KitchenUi
{
    internal static readonly Color Cocoa = Rgb(0x643B29);
    internal static readonly Color Copper = Rgb(0x9C5029);
    internal static readonly Color Paper = Rgb(0xFFF7DD);
    internal static readonly Color Jade = Rgb(0x207565);
    internal static readonly Color Red = Rgb(0xB34128);
    internal static Color Rgb(int n) => new Color32((byte)(n >> 16), (byte)(n >> 8), (byte)n, 255);

    internal static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = parent.gameObject.layer;
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x, y);
        return rt;
    }

    internal static KitchenCard Card(Transform parent, string name, float x, float y, float w, float h,
        float radius, Color top, Color bottom, Color edge = default)
    {
        var graphic = Rect(parent, name, x, y, w, h).gameObject.AddComponent<KitchenCard>();
        graphic.raycastTarget = false;
        graphic.Paint(radius, top, bottom, edge);
        return graphic;
    }

    internal static Button Tap(Graphic face, UnityEngine.Events.UnityAction click)
    {
        face.raycastTarget = true;
        var button = face.gameObject.AddComponent<Button>();
        button.targetGraphic = face;
        var colors = button.colors;
        colors.disabledColor = new Color(0.78f, 0.78f, 0.78f, 1f);
        colors.pressedColor = new Color(0.83f, 0.83f, 0.83f, 1f);
        button.colors = colors;
        button.onClick.AddListener(click);
        return button;
    }

    internal static Image Icon(Transform parent, string name, float x, float y, float size)
    {
        Image image = Rect(parent, name, x, y, size, size).gameObject.AddComponent<Image>();
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.enabled = false;
        return image;
    }

    internal static Text Label(Transform parent, Font font, string text, float x, float y, float w, float h,
        int size, Color color, TextAnchor alignment = TextAnchor.MiddleCenter)
    {
        Text label = Rect(parent, "Label", x, y, w, h).gameObject.AddComponent<Text>();
        label.font = font;
        label.fontSize = size;
        label.alignment = alignment;
        label.color = color;
        label.text = text;
        label.raycastTarget = false;
        label.resizeTextMaxSize = size;
        label.resizeTextMinSize = Mathf.Max(12, size - 6);
        label.resizeTextForBestFit = true;
        return label;
    }
}
