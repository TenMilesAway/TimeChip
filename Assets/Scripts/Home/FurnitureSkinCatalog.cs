using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>仅序列化导表时收集的美术资源。款式、条件和部件关系一律取自 Luban。</summary>
public sealed class FurnitureSkinCatalog : ScriptableObject
{
    [Serializable]
    private sealed class Art
    {
        public string path = string.Empty;
        public UnityEngine.Object asset = null;
    }

    [SerializeField, HideInInspector] private Art[] _art = Array.Empty<Art>();

    public sealed class Part
    {
        public readonly int homeId;
        public readonly string original;
        public readonly Sprite replacement;

        public readonly Vector2 anchor, pivot, offset;
        private readonly Vector2 _size;

        public Vector2 Size(Vector2 originalSize)
        {
            if (_size == Vector2.zero) return originalSize;
            float aspect = replacement.rect.width / replacement.rect.height;
            return new Vector2(_size.x > 0 ? _size.x : _size.y * aspect,
                _size.y > 0 ? _size.y : _size.x / aspect);
        }

        internal Part(cfg.HomeSkinPart row, Sprite image)
        {
            homeId = row.HomeId;
            original = row.Original;
            replacement = image;
            anchor = new Vector2(row.AnchorX, row.AnchorY);
            pivot = new Vector2(row.PivotX, row.PivotY);
            offset = new Vector2(row.OffsetX, row.OffsetY);
            _size = new Vector2(row.Width, row.Height);
        }

        public bool Matches(Sprite source, bool singleImage) =>
            string.IsNullOrEmpty(original) ? singleImage : source != null && source.name == original;
    }

    public sealed class Design
    {
        public readonly cfg.HomeSkin Rule;
        public int id => Rule.Id;
        public string displayName => Rule.Name;
        public readonly IReadOnlyList<Part> parts;

        internal Design(cfg.HomeSkin rule, List<Part> pieces)
        {
            Rule = rule;
            parts = pieces;
        }

        public bool Supports(int homeId) => parts[0].homeId == homeId;

        public Part FindPart(int homeId, Sprite source, bool singleImage)
        {
            for (int i = 0; i < parts.Count; i++)
            {
                var part = parts[i];
                if (part.homeId == homeId && part.Matches(source, singleImage)) return part;
            }
            return null;
        }
    }

    private cfg.Tables _loaded;
    private readonly List<Design> _designs = new List<Design>();
    private readonly Dictionary<int, Design> _byId = new Dictionary<int, Design>();
    private readonly HashSet<int> _exclusive = new HashSet<int>();
    public IReadOnlyList<Design> Designs => _designs;

    // 小屋复用同一份资源。只在首次使用或配置对象换新时重建索引。
    public void Load(cfg.Tables tables)
    {
        if (tables == null || ReferenceEquals(_loaded, tables)) return;
        _loaded = tables;
        _designs.Clear();
        _byId.Clear();
        _exclusive.Clear();
        var assets = new Dictionary<string, UnityEngine.Object>(StringComparer.Ordinal);
        foreach (var entry in _art)
        {
            if (entry?.asset != null && !string.IsNullOrEmpty(entry.path)) assets[entry.path] = entry.asset;
        }

        foreach (var rule in tables.HomeSkinTable.DataList)
        {
            Design design = Create(rule, tables, assets);
            if (design == null)
            {
                Debug.LogError($"家具换装配置无效，请检查 homeSkin 和 homeSkinPart 的款式 {rule.Id} 及资源引用。", this);
                continue;
            }
            _designs.Add(design);
            _byId.Add(rule.Id, design);
            foreach (var piece in design.parts) _exclusive.Add(piece.homeId);
        }
        _designs.Sort((a, b) => a.Rule.Sort == b.Rule.Sort ? a.id.CompareTo(b.id) : a.Rule.Sort.CompareTo(b.Rule.Sort));
    }

    private static Design Create(cfg.HomeSkin rule, cfg.Tables tables, Dictionary<string, UnityEngine.Object> assets)
    {
        if (!FurnitureSkinProgress.IsValid(rule, tables)) return null;
        var parts = new List<Part>();
        foreach (var row in tables.HomeSkinPartTable.DataList)
        {
            if (row.SkinId != rule.Id) continue;
            if ((parts.Count > 0 && parts[0].homeId != row.HomeId) || tables.HomeTable.GetOrDefault(row.HomeId) == null ||
                string.IsNullOrEmpty(row.Sprite) || !assets.TryGetValue(row.Sprite, out var art) ||
                !(art is Sprite image)) return null;
            foreach (Part existing in parts)
                if (existing.homeId == row.HomeId && existing.original == row.Original) return null;
            parts.Add(new Part(row, image));
        }
        if (parts.Count == 0) return null;
        return new Design(rule, parts);
    }

    public Design Find(int homeId, int id) =>
        id > 0 && _byId.TryGetValue(id, out Design design) && design.Supports(homeId) ? design : null;

    public bool HasExclusive(int homeId) => _exclusive.Contains(homeId);

    public bool Supports(int homeId, int id) =>
        homeId > 0 && (id == FurnitureSkin.Original || Find(homeId, id) != null);
}
