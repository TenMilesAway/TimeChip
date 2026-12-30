#if UNITY_INCLUDE_TESTS
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public sealed class FurnitureSkinTests
{
    [Test]
    public void UnlockUsesTheConfiguredTierEvenAfterHigherBuffsReplaceIt()
    {
        var tables = new cfg.Tables(name => name == "homeSatisfactionBuff" || name == "buffConfig"
            ? JArray.Parse(File.ReadAllText($"Assets/TableDatas/{name}.json"))
            : new JArray());
        var tier = tables.HomeSatisfactionBuffTable.DataList.Single(t => t.MinSatisfaction == 70);
        var buff = tables.BuffConfigTable.Get(tier.BuffId);
        Assert.AreEqual(FurnitureSkin.UnlockEffect, buff.EffectType);
        StringAssert.Contains("家具换装", buff.Desc);
        Assert.IsFalse(FurnitureSkin.IsUnlocked(tables, 69.5f));
        foreach (float value in new[] { 70f, 80f, 90f, 100f })
            Assert.IsTrue(FurnitureSkin.IsUnlocked(tables, value));
    }

    [Test]
    public void NumericStylesSurviveSaveAndOriginalRemovesPriorChoice()
    {
        // 早期版本把 OrangeSoda 枚举存成 1。
        var old = JsonUtility.FromJson<PlayerInfoData>("{\"furnitureSkins\":[{\"homeId\":5002,\"style\":1}]}");
        var skins = old.furnitureSkins;
        skins.Add(new FurnitureSkin { homeId = 5001, style = 1 });
        skins.Add(new FurnitureSkin { homeId = 5001, style = FurnitureSkin.Original });
        skins.Add(new FurnitureSkin { homeId = 5002, style = -1 });
        skins.Add(new FurnitureSkin { homeId = 6001, style = 2 });
        FurnitureSkin.Normalize(skins, new List<int> { 5001, 5002 });
        var saved = JsonUtility.FromJson<PlayerInfoData>(JsonUtility.ToJson(old)).furnitureSkins;
        Assert.AreEqual(5002, saved.Single().homeId);
        Assert.AreEqual(3, saved.Single().style);
    }

    private static HomeView Home => AssetDatabase.LoadAssetAtPath<GameObject>(GlobalDefine.HomeView)
        .GetComponent<HomeView>();

    private static cfg.Tables ReadTables(System.Action<string, JArray> adjust = null)
    {
        return new cfg.Tables(name =>
        {
            if (name != "homeSkin" && name != "homeSkinPart" && name != "home" &&
                name != "fish" && name != "item" && name != "kitchen") return new JArray();
            var rows = JArray.Parse(File.ReadAllText($"Assets/TableDatas/{name}.json"));
            adjust?.Invoke(name, rows);
            return rows;
        });
    }

    private static FurnitureSkinCatalog Catalog
    {
        get
        {
            var catalog = (FurnitureSkinCatalog)new SerializedObject(Home).FindProperty("_skinCatalog").objectReferenceValue;
            catalog.Load(ReadTables());
            return catalog;
        }
    }

    [Test]
    public void HomeEntrancesPickerAndRewardBookAreWired()
    {
        var detail = AssetDatabase.LoadAssetAtPath<GameObject>(GlobalDefine.HomeDetailView);
        var picker = AssetDatabase.LoadAssetAtPath<GameObject>(GlobalDefine.FurnitureSkinView);
        foreach (var panel in new UIBasePanel[] { Home, detail.GetComponent<HomeDetailView>() })
        {
            var entry = new SerializedObject(panel).FindProperty("_skinButton").objectReferenceValue as Button;
            Assert.NotNull(entry);
            Assert.IsFalse(entry.gameObject.activeSelf);
        }

        // 有些灯具通过 Y 轴旋转 180 度来镜像，默认的反面过滤会让这些家具点不到。
        Assert.IsFalse(Home.GetComponent<GraphicRaycaster>().ignoreReversedGraphics);
        var canvas = picker.GetComponent<Canvas>();
        Assert.IsTrue(canvas.overrideSorting);
        Assert.AreEqual(detail.GetComponent<Canvas>().sortingLayerID, canvas.sortingLayerID);
        Assert.NotNull(picker.GetComponent<GraphicRaycaster>());
        var view = new SerializedObject(picker.GetComponent<FurnitureSkinView>());
        var it = view.GetIterator();
        while (it.NextVisible(true))
        {
            if (it.propertyType == SerializedPropertyType.ObjectReference)
                Assert.NotNull(it.objectReferenceValue, it.propertyPath);
        }
        var slots = view.FindProperty("_items");
        Assert.AreEqual(16, slots.arraySize);
        for (int i = 0; i < slots.arraySize; i++)
        {
            var slot = (FurnitureItem)slots.GetArrayElementAtIndex(i).objectReferenceValue;
            Assert.AreEqual(i, slot.transform.GetSiblingIndex());
            Assert.AreEqual("Assets/Art/Home/Prefab/Furniture.prefab",
                PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(slot.gameObject));
            Assert.IsNull(slot.GetComponent<FurnitureSkinCard>());
        }
        var template = (FurnitureSkinCard)view.FindProperty("_styleTemplate").objectReferenceValue;
        Assert.IsFalse(template.gameObject.activeSelf);
        Assert.NotNull(new SerializedObject(template).FindProperty("_locked").objectReferenceValue);

        var book = AssetDatabase.LoadAssetAtPath<GameObject>(GlobalDefine.FurnitureCollectionBook);
        Assert.NotNull(book.GetComponent<GraphicRaycaster>());
        var overlay = book.GetComponent<Canvas>();
        Assert.IsTrue(overlay.overrideSorting);
        var fishView = AssetDatabase.LoadAssetAtPath<GameObject>(GlobalDefine.FishView).GetComponent<FishView>();
        var collect = (GameObject)new SerializedObject(fishView).FindProperty("_goCollect").objectReferenceValue;
        var kitchen = AssetDatabase.LoadAssetAtPath<GameObject>(GlobalDefine.KitchenView).GetComponent<Canvas>();
        foreach (var source in new[] { canvas, kitchen, collect.GetComponent<Canvas>() })
        {
            int parentLayer = SortingLayer.GetLayerValueFromID(source.sortingLayerID);
            int bookLayer = SortingLayer.GetLayerValueFromID(overlay.sortingLayerID);
            Assert.IsTrue(bookLayer > parentLayer || bookLayer == parentLayer &&
                overlay.sortingOrder > source.sortingOrder, source.name);
        }
        var rewards = new SerializedObject(book.GetComponent<FurnitureCollectionBook>());
        Assert.AreSame(Catalog, rewards.FindProperty("_catalog").objectReferenceValue);
        foreach (string field in new[] { "_close", "_fish", "_recipes", "_tip", "_previous", "_next" })
            Assert.NotNull(rewards.FindProperty(field).objectReferenceValue, field);
        Assert.Greater(rewards.FindProperty("_rows").arraySize, 0);
        Assert.NotNull(((Button)rewards.FindProperty("_close").objectReferenceValue).image.sprite);
        Assert.NotNull(((Text)rewards.FindProperty("_tip").objectReferenceValue).font);
    }

    private static Dictionary<int, Image[]> Parts()
    {
        var entries = new SerializedObject(Home).FindProperty("_furnitureBindings");
        var parts = new Dictionary<int, Image[]>();
        for (int i = 0; i < entries.arraySize; i++)
        {
            var entry = entries.GetArrayElementAtIndex(i);
            var root = (GameObject)entry.FindPropertyRelative("furniture").objectReferenceValue;
            parts.Add(entry.FindPropertyRelative("homeId").intValue, root.GetComponentsInChildren<Image>(true));
        }
        return parts;
    }

    [Test]
    public void OnlyMappedFurnitureOffersAlternateDesigns()
    {
        var configs = new cfg.HomeTable(JArray.Parse(File.ReadAllText("Assets/TableDatas/home.json")));
        var catalog = Catalog;
        var parts = Parts();
        var picker = AssetDatabase.LoadAssetAtPath<GameObject>(GlobalDefine.FurnitureSkinView);
        var rooms = new SerializedObject(picker.GetComponent<FurnitureSkinView>()).FindProperty("_roomButtons");
        CollectionAssert.AreEquivalent(configs.DataList.Select(x => x.Id), parts.Keys);
        var seen = new HashSet<Image>();
        foreach (var pair in parts)
        {
            Assert.Less(pair.Key / 1000, rooms.arraySize);
            Assert.IsNotEmpty(pair.Value);
            foreach (Image piece in pair.Value)
            {
                Assert.IsTrue(seen.Add(piece), piece.name);
                Assert.NotNull(piece.sprite, piece.name);
                Assert.IsTrue(piece.raycastTarget, piece.name);
            }
            Assert.IsTrue(catalog.Supports(pair.Key, FurnitureSkin.Original));
            Assert.AreEqual(catalog.HasExclusive(pair.Key), catalog.Designs.Any(x => x.Supports(pair.Key)));
        }
    }

    [Test]
    public void SortedDesignsAndArtMatchExportedTables()
    {
        var tables = ReadTables();
        var catalog = Catalog;
        catalog.Load(tables);
        var rules = tables.HomeSkinTable.DataList;
        CollectionAssert.AreEqual(rules.OrderBy(x => x.Sort).ThenBy(x => x.Id).Select(x => x.Id),
            catalog.Designs.Select(x => x.id));
        Assert.IsTrue(rules.Any(x => x.UnlockType == "Free"));
        Assert.IsTrue(rules.Any(x => x.UnlockType == "Fish"));
        Assert.IsTrue(rules.Any(x => x.UnlockType == "Recipe"));
        foreach (var design in catalog.Designs)
        {
            var rule = tables.HomeSkinTable.Get(design.id);
            Assert.IsTrue(FurnitureSkinProgress.IsValid(rule, tables), rule.Name);
            Assert.AreEqual(rule.Name, design.displayName);
            Assert.AreEqual(1, design.parts.Select(p => p.homeId).Distinct().Count());
        }
        var rows = tables.HomeSkinPartTable.DataList;
        Assert.AreEqual(rows.Count, catalog.Designs.Sum(x => x.parts.Count));
        foreach (var row in rows)
        {
            var design = catalog.Find(row.HomeId, row.SkinId);
            Assert.NotNull(design, row.Id.ToString());
            var match = design.parts.Single(x => x.homeId == row.HomeId && x.original == row.Original);
            Assert.AreEqual(row.Sprite, AssetDatabase.GetAssetPath(match.replacement));
        }
    }

    [Test]
    public void ImporterResolvesEveryReferencedPath()
    {
        var tables = ReadTables();
        var art = FurnitureSkinArtImporter.Collect(tables);
        var expected = tables.HomeSkinPartTable.DataList.Select(p => p.Sprite).Distinct();
        CollectionAssert.AreEquivalent(expected, art.Keys);
        Assert.IsTrue(art.All(pair => AssetDatabase.GetAssetPath(pair.Value) == pair.Key));
    }

    [Test]
    public void SofaAlternativesAreIndependentAndFitTheirOwnSprites()
    {
        var catalog = Catalog;
        var sprites = new HashSet<Sprite>();
        foreach (int id in new[] { 101, 102, 103 })
        {
            var design = catalog.Find(5002, id);
            Assert.IsNotNull(design);
            Assert.IsNull(catalog.Find(5001, id));
            var part = design.parts.Single();
            Assert.IsTrue(sprites.Add(part.replacement));
            var size = part.Size(new Vector2(540, 250));
            Assert.AreEqual(part.replacement.rect.width / part.replacement.rect.height,
                size.x / size.y, 0.001f);
        }
    }

    [Test]
    public void RejectsSharedDesignAcrossDifferentFurniture()
    {
        var tables = ReadTables((name, rows) =>
        {
            if (name == "homeSkinPart") rows[1]["skinId"] = 1;
        });
        Assert.Throws<InvalidDataException>(() => FurnitureSkinArtImporter.Collect(tables));
    }

    [Test]
    public void BoxFurnitureHasOneOwnerAndUsesOnlyCurrentInventory()
    {
        var tables = ReadTables();
        var ids = new HashSet<int>();
        var box = JArray.Parse(File.ReadAllText("Assets/TableDatas/lottery.json"))
            .Single(x => (int)x["id"] == 3);
        var featured = ((string)box["additionRewards"]).Split('&');
        foreach (var rule in tables.HomeSkinTable.DataList.Where(r => r.UnlockType == "Lottery"))
        {
            Assert.IsTrue(ids.Add(rule.TargetId));
            CollectionAssert.Contains(featured, $"{rule.TargetId},1");
            Assert.IsTrue(FurnitureSkinProgress.TryGetPrize(tables, rule.TargetId, out int home, out int style));
            Assert.AreEqual(rule.Id, style);
            Assert.AreEqual(0, tables.HomeTable.Get(home).UnlockId);
            var run = new PlayerInfoData();
            run.inventory.Add(new PlayerInventoryItem { itemId = rule.TargetId, amount = 1 });
            var restored = JsonUtility.FromJson<PlayerInfoData>(JsonUtility.ToJson(run));
            Assert.AreEqual(1, FurnitureSkinProgress.Count(rule, restored, tables));
            Assert.AreEqual(0, FurnitureSkinProgress.Count(rule, new PlayerInfoData(), tables));
        }
        Assert.IsNotEmpty(ids);
    }

    [TestCase("anchorX", 2)]
    [TestCase("pivotY", -1)]
    [TestCase("width", -10)]
    [TestCase("homeId", 999999)]
    [TestCase("skinId", 999999)]
    [TestCase("original", "missing_sprite_name")]
    [TestCase("sprite", "Assets/Art/Home/missing_sprite.png")]
    public void InvalidPartsAreRejectedBeforeWritingIndex(string field, object value)
    {
        var tables = ReadTables((name, rows) =>
        {
            if (name == "homeSkinPart") rows[0][field] = JToken.FromObject(value);
        });
        Assert.Throws<InvalidDataException>(() => FurnitureSkinArtImporter.Collect(tables));
    }

    [Test]
    public void ImporterRejectsTwoRowsTargetingTheSamePiece()
    {
        var tables = ReadTables((name, rows) =>
        {
            if (name != "homeSkinPart") return;
            var copy = rows[0].DeepClone();
            copy["id"] = 999999;
            rows.Add(copy);
        });
        StringAssert.Contains("重复", Assert.Throws<InvalidDataException>(() =>
            FurnitureSkinArtImporter.Collect(tables)).Message);
    }

    [Test]
    public void UnavailableRecipeDoesNotCountAsAnObtainableStyle()
    {
        var tables = ReadTables((name, rows) =>
        {
            if (name == "kitchen") rows.Clear();
        });
        Assert.IsFalse(FurnitureSkinProgress.IsValid(Rule("Recipe", 7006, 1), tables));
        Assert.IsFalse(FurnitureSkinProgress.IsValid(Rule("Recipe", 0, 1), tables));
    }

    private static cfg.HomeSkin Rule(string source, int target, int count, int medal = 0)
    {
        return new cfg.HomeSkin(JObject.FromObject(new { id = 100, name = "测试款", sort = 1,
            unlockType = source, targetId = target, needCount = count, medal }));
    }

    [Test]
    public void FishUnlocksUseDistinctSpeciesAndTheirBestMedalEvenAfterClaimingChests()
    {
        var tables = ReadTables();
        var fish = tables.FishTable.DataList;
        var data = new PlayerInfoData
        {
            fishRecords = new List<PlayerFishRecord>
            {
                null,
                new PlayerFishRecord { fishId = fish[0].Id, maxLengthCm = fish[0].GoldSizeCm - 1 },
                new PlayerFishRecord { fishId = fish[0].Id, maxLengthCm = fish[0].GoldSizeCm, claimedChestMask = 15 },
                new PlayerFishRecord { fishId = fish[1].Id, maxLengthCm = fish[1].PerfectSizeCm },
                new PlayerFishRecord { fishId = fish[2].Id, maxLengthCm = fish[2].BronzeSizeCm },
                new PlayerFishRecord { fishId = fish[3].Id, maxLengthCm = 0 },
                new PlayerFishRecord { fishId = 999999, maxLengthCm = 200 }
            }
        };
        Assert.AreEqual(3, FurnitureSkinProgress.Count(Rule("Fish", 0, 3), data, tables));
        Assert.AreEqual(2, FurnitureSkinProgress.Count(Rule("Fish", 0, 3, 3), data, tables));
        Assert.AreEqual(1, FurnitureSkinProgress.Count(Rule("Fish", fish[0].Id, 1, 3), data, tables));
        Assert.AreEqual(0, FurnitureSkinProgress.Count(Rule("Fish", fish[0].Id, 1, 4), data, tables));
        Assert.AreEqual(0, FurnitureSkinProgress.Count(Rule("Fish", 0, 3), new PlayerInfoData(), tables));
    }

    [Test]
    public void RecipeUnlocksUseThisSavesCompletedDishesOnly()
    {
        var tables = ReadTables();
        var data = new PlayerInfoData { kitchen = new KitchenProgress { experience = 48, cookedMask = 3 } };
        var saved = JsonUtility.FromJson<PlayerInfoData>(JsonUtility.ToJson(data));
        Assert.AreEqual(2, FurnitureSkinProgress.Count(Rule("Recipe", 0, 4), saved, tables));
        Assert.AreEqual(1, FurnitureSkinProgress.Count(Rule("Recipe", 7006, 1), saved, tables));
        Assert.AreEqual(0, FurnitureSkinProgress.Count(Rule("Recipe", 7020, 1), saved, tables));
        saved.kitchen = null;
        Assert.AreEqual(0, FurnitureSkinProgress.Count(Rule("Recipe", 0, 4), saved, tables));
    }

    [TestCase("Unknown", 0, 0, 0)]
    [TestCase("Free", 0, 1, 0)]
    [TestCase("Fish", 0, 0, 0)]
    [TestCase("Fish", 0, 1, 5)]
    [TestCase("Fish", 0, 9999, 0)]
    [TestCase("Fish", 6000, 2, 0)]
    [TestCase("Fish", 999999, 1, 0)]
    [TestCase("Recipe", 7007, 1, 0)]
    [TestCase("Recipe", 0, 1, 1)]
    [TestCase("Recipe", 0, 9999, 0)]
    public void InvalidSourcesOrTargetsCannotBecomeFree(string source, int target, int count, int medal)
    {
        var rule = Rule(source, target, count, medal);
        var tables = ReadTables();
        Assert.IsFalse(FurnitureSkinProgress.IsValid(rule, tables));
        Assert.AreEqual(0, FurnitureSkinProgress.Count(rule, new PlayerInfoData(), tables));
    }

    [Test]
    public void DesignIdsAndPartReplacementsAreUnambiguous()
    {
        var catalog = Catalog;
        var parts = Parts();
        var ids = new HashSet<int>();
        Assert.IsTrue(catalog.Supports(5002, 3) && catalog.Supports(5001, 1));
        Assert.IsTrue(catalog.Supports(6001, 2) && catalog.Supports(7000, 4));
        Assert.IsFalse(catalog.Supports(5002, 1) || catalog.Supports(5001, 3));
        Assert.IsFalse(catalog.Supports(5002, 2) || catalog.Supports(6001, 1));
        foreach (int homeId in new[] { 5001, 5002, 6001, 7000 })
            Assert.IsTrue(catalog.HasExclusive(homeId));
        Assert.IsFalse(catalog.Supports(5002, -1) || catalog.Supports(5002, int.MaxValue));
        foreach (var design in catalog.Designs)
        {
            Assert.IsTrue(design.id > 0 && ids.Add(design.id), design.displayName);
            Assert.IsFalse(string.IsNullOrWhiteSpace(design.displayName));
            Assert.IsNotEmpty(design.parts);
            var seen = new HashSet<Image>();
            foreach (var part in design.parts)
            {
                var images = parts[part.homeId];
                Assert.NotNull(part.replacement);
                var targets = images.Where(x => part.Matches(x.sprite, images.Length == 1)).ToArray();
                Assert.IsNotEmpty(targets, design.displayName);
                foreach (var target in targets)
                {
                    Assert.IsTrue(seen.Add(target));
                    var selected = design.FindPart(part.homeId, target.sprite, images.Length == 1);
                    Assert.AreSame(part, selected);
                    Vector2 size = part.Size(target.rectTransform.rect.size);
                    Assert.Greater(size.x, 0);
                    Assert.Greater(size.y, 0);
                }
            }
        }
    }
}
#endif
