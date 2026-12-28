using UnityEngine;
using UnityEngine.UI;

/// <summary>一条购买记录对应一件家具，可以由多张图组成。实景、缩略图共用同一套部件。</summary>
internal sealed class FurnitureVisual
{
    private readonly struct Part
    {
        public readonly Image source;
        public readonly Material originalMaterial;
        public readonly Vector2 center;
        public readonly Vector2 size;
        public readonly Quaternion rotation;
        public readonly Vector3 scale;

        public Part(Image image, Transform space, Vector3[] corners, ref Bounds bounds)
        {
            source = image;
            originalMaterial = image.material == image.defaultMaterial ? null : image.material;
            image.rectTransform.GetWorldCorners(corners);
            for (int i = 0; i < corners.Length; i++)
            {
                corners[i] = space.InverseTransformPoint(corners[i]);
                bounds.Encapsulate(corners[i]);
            }

            Vector3 x = corners[3] - corners[0];
            Vector3 y = corners[1] - corners[0];
            center = (corners[0] + corners[2]) * 0.5f;
            size = new Vector2(x.magnitude, y.magnitude);
            rotation = Quaternion.Euler(0, 0, Mathf.Atan2(x.y, x.x) * Mathf.Rad2Deg);
            scale = new Vector3(1, Vector3.Cross(x, y).z < 0f ? -1 : 1, 1);
        }
    }

    private readonly Part[] _parts;
    private readonly Bounds _bounds;
    private readonly Transform _root;
    private readonly Vector3 _localCenter;
    private int _shownId = FurnitureSkin.Original;

    public int Id { get; }
    public int Room => Id / 1000;
    public string Name { get; }
    public Vector3 WorldCenter => _root.TransformPoint(_localCenter);
    public float Height => _bounds.size.y;

    public FurnitureVisual(int homeId, string name, Transform root, Transform space, Image[] images)
    {
        Id = homeId;
        Name = name;
        _root = root;
        _parts = new Part[images.Length];
        var corners = new Vector3[4];
        var bounds = new Bounds(space.InverseTransformPoint(images[0].rectTransform.TransformPoint(
            images[0].rectTransform.rect.center)), Vector3.zero);
        for (int i = 0; i < images.Length; i++)
        {
            _parts[i] = new Part(images[i], space, corners, ref bounds);
        }
        _bounds = bounds;
        _localCenter = root.InverseTransformPoint(space.TransformPoint(bounds.center));
    }

    public void Show(FurnitureSkinCatalog.Design design)
    {
        int id = design?.id ?? FurnitureSkin.Original;
        if (_shownId == id) return;
        _shownId = id;
        foreach (Part part in _parts)
        {
            // 原图不变，换回原款时连同材质一起还原。
            part.source.overrideSprite = design?.GetReplacement(Id, part.source.sprite, _parts.Length == 1);
            part.source.material = design != null && design.palette != null ? design.palette : part.originalMaterial;
        }
    }

    public void DrawThumbnail(RectTransform slot, FurnitureSkinCatalog.Design design, bool owned)
    {
        float fit = Mathf.Min(slot.rect.width / Mathf.Max(1f, _bounds.size.x),
            slot.rect.height / Mathf.Max(1f, _bounds.size.y));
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

            copy.sprite = design?.GetReplacement(Id, part.source.sprite, _parts.Length == 1) ?? part.source.sprite;
            copy.material = design != null && design.palette != null ? design.palette : part.originalMaterial;
            copy.color = owned ? part.source.color : new Color(1f, 1f, 1f, 0.48f);
            RectTransform rect = copy.rectTransform;
            rect.sizeDelta = part.size * fit;
            rect.anchoredPosition = (part.center - (Vector2)_bounds.center) * fit;
            rect.localRotation = part.rotation;
            rect.localScale = part.scale;
        }
        for (int i = _parts.Length; i < slot.childCount; i++)
        {
            slot.GetChild(i).gameObject.SetActive(false);
        }
    }
}
