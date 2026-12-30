using UnityEngine;
using UnityEngine.UI;

/// <summary>所有款式从预制体原始矩形定位，实景与缩略图使用相同的部件布局。</summary>
internal sealed class FurnitureVisual
{
    private sealed class Part
    {
        internal readonly Image image;
        private readonly Vector2 _min, _max, _position, _delta, _pivot, _size;
        private readonly Vector2 _center, _x, _y;
        internal readonly Quaternion rotation;
        internal readonly Vector3 scale;

        internal Part(Image source, Transform space)
        {
            image = source;
            RectTransform rect = source.rectTransform;
            _min = rect.anchorMin;
            _max = rect.anchorMax;
            _position = rect.anchoredPosition;
            _delta = rect.sizeDelta;
            _pivot = rect.pivot;
            _size = rect.rect.size;
            Matrix4x4 matrix = space.worldToLocalMatrix * rect.localToWorldMatrix;
            _center = matrix.MultiplyPoint3x4(rect.rect.center);
            _x = matrix.MultiplyVector(Vector3.right);
            _y = matrix.MultiplyVector(Vector3.up);
            rotation = Quaternion.Euler(0, 0, Mathf.Atan2(_x.y, _x.x) * Mathf.Rad2Deg);
            scale = new Vector3(1, Vector3.Cross(_x, _y).z < 0f ? -1 : 1, 1);
        }

        internal void Layout(FurnitureSkinCatalog.Part skin, bool apply,
            out Vector2 center, out Vector2 size, out Vector2 extent)
        {
            Vector2 half = Vector2.one * 0.5f;
            Vector2 dims = skin?.Size(_size) ?? _size;
            Vector2 shift = Vector2.zero;
            if (skin != null)
                shift = Vector2.Scale(skin.anchor - half, _size) + skin.offset
                      + Vector2.Scale(half - skin.pivot, dims);

            center = _center + _x * shift.x + _y * shift.y;
            size = new Vector2(_x.magnitude * dims.x, _y.magnitude * dims.y);
            extent = new Vector2(Mathf.Abs(_x.x) * dims.x + Mathf.Abs(_y.x) * dims.y,
                Mathf.Abs(_x.y) * dims.x + Mathf.Abs(_y.y) * dims.y) * 0.5f;
            if (!apply) return;

            image.overrideSprite = skin?.replacement;
            RectTransform rect = image.rectTransform;
            if (skin == null)
            {
                rect.anchorMin = _min;
                rect.anchorMax = _max;
                rect.pivot = _pivot;
                rect.sizeDelta = _delta;
                rect.anchoredPosition = _position;
                return;
            }

            // 用原锚框的基准点定位，再将原图像素偏移换算到父节点坐标。
            rect.anchorMin = rect.anchorMax = _min + Vector2.Scale(_max - _min, _pivot);
            rect.pivot = skin.pivot;
            rect.sizeDelta = dims;
            Vector2 local = Vector2.Scale(skin.anchor - _pivot, _size) + skin.offset;
            rect.anchoredPosition = _position + (Vector2)(rect.localRotation * Vector3.Scale(local, rect.localScale));
        }
    }

    private readonly Part[] _parts;
    private readonly Transform _space;
    private Bounds _bounds;
    private int _shownId = FurnitureSkin.Original;

    public int Id { get; }
    public int Room => Id / 1000;
    public string Name { get; }
    public Vector3 WorldCenter => _space.TransformPoint(_bounds.center);
    public float Height => _bounds.size.y;

    public FurnitureVisual(int homeId, string name, Transform space, Image[] images)
    {
        Id = homeId;
        Name = name;
        _space = space;
        _parts = new Part[images.Length];
        for (int i = 0; i < images.Length; i++) _parts[i] = new Part(images[i], space);
        _bounds = Measure(null, false);
    }

    private FurnitureSkinCatalog.Part Replacement(FurnitureSkinCatalog.Design design, Part part) =>
        design?.FindPart(Id, part.image.sprite, _parts.Length == 1);

    private Bounds Measure(FurnitureSkinCatalog.Design design, bool apply)
    {
        var bounds = new Bounds();
        for (int i = 0; i < _parts.Length; i++)
        {
            Part part = _parts[i];
            part.Layout(Replacement(design, part), apply, out var center, out _, out var extent);
            if (i == 0) bounds.center = center;
            bounds.Encapsulate(center - extent);
            bounds.Encapsulate(center + extent);
        }
        return bounds;
    }

    public void Show(FurnitureSkinCatalog.Design design)
    {
        int id = design?.id ?? FurnitureSkin.Original;
        if (_shownId == id) return;
        _shownId = id;
        _bounds = Measure(design, true);
    }

    public void DrawThumbnail(RectTransform slot, FurnitureSkinCatalog.Design design, bool owned)
    {
        Bounds bounds = Measure(design, false);
        float fit = Mathf.Min(slot.rect.width / Mathf.Max(1f, bounds.size.x),
            slot.rect.height / Mathf.Max(1f, bounds.size.y));
        for (int i = 0; i < _parts.Length; i++)
        {
            Part part = _parts[i];
            Image copy;
            if (i < slot.childCount)
            {
                copy = slot.GetChild(i).GetComponent<Image>();
                copy.gameObject.SetActive(true);
            }
            else
            {
                var layer = new GameObject("Part", typeof(RectTransform), typeof(Image));
                layer.layer = slot.gameObject.layer;
                layer.transform.SetParent(slot, false);
                copy = layer.GetComponent<Image>();
                copy.raycastTarget = false;
            }

            var skin = Replacement(design, part);
            part.Layout(skin, false, out var center, out var size, out _);
            copy.sprite = skin?.replacement ?? part.image.sprite;
            copy.material = part.image.material;
            copy.color = owned ? part.image.color : new Color(1f, 1f, 1f, 0.48f);
            RectTransform rect = copy.rectTransform;
            rect.sizeDelta = size * fit;
            rect.anchoredPosition = (center - (Vector2)bounds.center) * fit;
            rect.localRotation = part.rotation;
            rect.localScale = part.scale;
        }
        for (int i = _parts.Length; i < slot.childCount; i++)
        {
            slot.GetChild(i).gameObject.SetActive(false);
        }
    }
}
