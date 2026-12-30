using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>把表中的美术路径转成随 HomeView 一起打包的引用，不把玩法配置再写回预制体。</summary>
public sealed class FurnitureSkinArtImporter : AssetPostprocessor
{
    private const string ArtPath = "Assets/Art/Home/FurnitureSkinCatalog.asset";
    private const string Data = "Assets/TableDatas/";

    private static bool AffectsSkins(string path)
    {
        if (path == Data + "homeSkin.json" || path == Data + "homeSkinPart.json" ||
            path == Data + "fish.json" || path == Data + "home.json" || path == Data + "item.json" ||
            path == Data + "kitchen.json" || path == GlobalDefine.HomeView) return true;
        return path.StartsWith("Assets/Art/Home/", StringComparison.Ordinal) &&
            path.EndsWith(".png", StringComparison.OrdinalIgnoreCase);
    }

    private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] oldPaths)
    {
        if (!imported.Any(AffectsSkins) && !deleted.Any(AffectsSkins) &&
            !moved.Any(AffectsSkins) && !oldPaths.Any(AffectsSkins)) return;
        // 导表时两份 JSON 和脚本可能同时刷新，等这一轮导入结束后再同步。
        Schedule();
    }

    [InitializeOnLoadMethod]
    private static void Schedule()
    {
        EditorApplication.delayCall -= SyncAfterImport;
        EditorApplication.delayCall += SyncAfterImport;
    }

    private static void SyncAfterImport()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.playModeStateChanged -= SyncOnReturn;
            EditorApplication.playModeStateChanged += SyncOnReturn;
            return;
        }
        if (EditorApplication.isCompiling || !File.Exists(Data + "homeSkin.json") ||
            !File.Exists(Data + "homeSkinPart.json")) return;
        try { Sync(); }
        catch (Exception error) { Debug.LogError($"家具换装资源未同步，{error.Message}"); }
    }

    private static void SyncOnReturn(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode) return;
        EditorApplication.playModeStateChanged -= SyncOnReturn;
        Schedule();
    }

    [MenuItem("TimeChip/家具换装/同步并检查资源")]
    private static void CheckFromMenu()
    {
        try { Debug.Log($"家具换装检查通过，共引用 {Sync()} 份美术资源。"); }
        catch (Exception error) { Debug.LogError($"家具换装资源未同步，{error.Message}"); }
    }

    internal static int Sync()
    {
        var catalog = AssetDatabase.LoadAssetAtPath<FurnitureSkinCatalog>(ArtPath);
        if (catalog == null) throw new InvalidDataException($"找不到资源索引 {ArtPath}");
        var tables = new cfg.Tables(name => name == "homeSkin" || name == "homeSkinPart" ||
            name == "fish" || name == "home" || name == "item" || name == "kitchen"
            ? JArray.Parse(File.ReadAllText(Data + name + ".json")) : new JArray());
        var assets = Collect(tables);
        WriteIndex(catalog, assets);
        return assets.Count;
    }

    internal static SortedDictionary<string, Object> Collect(cfg.Tables tables)
    {
        var assets = new SortedDictionary<string, Object>(StringComparer.Ordinal);
        var home = AssetDatabase.LoadAssetAtPath<GameObject>(GlobalDefine.HomeView).GetComponent<HomeView>();
        var bindings = new SerializedObject(home).FindProperty("_furnitureBindings");
        var pieces = new Dictionary<int, Image[]>();
        for (int i = 0; i < bindings.arraySize; i++)
        {
            var binding = bindings.GetArrayElementAtIndex(i);
            var root = binding.FindPropertyRelative("furniture").objectReferenceValue as GameObject;
            if (root != null)
                pieces.Add(binding.FindPropertyRelative("homeId").intValue, root.GetComponentsInChildren<Image>(true));
        }

        foreach (var rule in tables.HomeSkinTable.DataList)
        {
            if (!FurnitureSkinProgress.IsValid(rule, tables))
                throw new InvalidDataException($"款式 {rule.Id} 名称或解锁条件无效。");
            int owners = tables.HomeSkinPartTable.DataList.Where(p => p.SkinId == rule.Id)
                .Select(p => p.HomeId).Distinct().Count();
            if (owners != 1) throw new InvalidDataException($"款式 {rule.Id} 必须且只能属于一件家具。");
            if (rule.UnlockType == "Lottery" &&
                !FurnitureSkinProgress.TryGetPrize(tables, rule.TargetId, out _, out _))
                throw new InvalidDataException($"珍藏 {rule.TargetId} 只能对应一个款式，且家具不能有前置购买条件。");
        }
        var targets = new HashSet<(int, Image)>();
        foreach (var part in tables.HomeSkinPartTable.DataList)
        {
            string label = $"部件 {part.Id}（款式 {part.SkinId}，家具 {part.HomeId}）";
            if (tables.HomeSkinTable.GetOrDefault(part.SkinId) == null ||
                tables.HomeTable.GetOrDefault(part.HomeId) == null || !pieces.TryGetValue(part.HomeId, out var images))
                throw new InvalidDataException($"{label} 所指的款式或家具不存在。");
            if (part.Id <= 0) throw new InvalidDataException($"{label} 的部件编号需要大于 0。");
            if (part.Width < 0 || part.Height < 0 || part.AnchorX < 0 || part.AnchorX > 1 ||
                part.AnchorY < 0 || part.AnchorY > 1 || part.PivotX < 0 || part.PivotX > 1 ||
                part.PivotY < 0 || part.PivotY > 1)
                throw new InvalidDataException($"{label} 尺寸不能为负，定位点和支点须在 0 到 1 之间。");
            var sprite = Load<Sprite>(part.Sprite, label);
            if (AssetImporter.GetAtPath(part.Sprite) is TextureImporter texture &&
                texture.spriteImportMode != SpriteImportMode.Single)
                throw new InvalidDataException($"{label} 的替换图应为单张 Sprite。");
            bool found = false;
            foreach (Image image in images)
            {
                if (string.IsNullOrEmpty(part.Original) ? images.Length != 1 :
                    image.sprite == null || image.sprite.name != part.Original) continue;
                found = true;
                if (!targets.Add((part.SkinId, image)))
                    throw new InvalidDataException($"{label} 重复替换了 {image.name}。");
            }
            if (!found) throw new InvalidDataException($"{label} 找不到原图。组合家具请填写原图名称。");
            assets[part.Sprite] = sprite;
        }

        return assets;
    }

    // 顺序稳定，调整名称、排序、条件时不重写美术索引。配置有误时保留上次完整索引。
    private static void WriteIndex(FurnitureSkinCatalog catalog, SortedDictionary<string, Object> assets)
    {
        var asset = new SerializedObject(catalog);
        var list = asset.FindProperty("_art");
        list.arraySize = assets.Count;
        int index = 0;
        foreach (var pair in assets)
        {
            var record = list.GetArrayElementAtIndex(index++);
            record.FindPropertyRelative("path").stringValue = pair.Key;
            record.FindPropertyRelative("asset").objectReferenceValue = pair.Value;
        }
        if (asset.ApplyModifiedPropertiesWithoutUndo())
        {
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
        }
    }

    private static T Load<T>(string path, string label) where T : Object
    {
        var asset = string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null || AssetDatabase.GetAssetPath(asset) != path)
            throw new InvalidDataException($"{label} 找不到 {typeof(T).Name}，请检查路径 {path} 和导入类型。");
        return asset;
    }
}
