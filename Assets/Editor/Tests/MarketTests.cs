#if UNITY_INCLUDE_TESTS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class MarketTests
{
    private static JArray Rows(string name) =>
        JArray.Parse(File.ReadAllText($"Assets/TableDatas/{name}.json"));

    [TestCase(0, 1)]
    [TestCase(5, 1)]
    [TestCase(6, 2)]
    [TestCase(15, 2)]
    [TestCase(16, 3)]
    [TestCase(29, 3)]
    [TestCase(30, 4)]
    [TestCase(47, 4)]
    [TestCase(48, 5)]
    [TestCase(90, 5)]
    public void EachLevelUnlocksTwoMoreDishes(int total, int level)
    {
        var progress = new KitchenProgress { experience = total };
        Assert.AreEqual(level, progress.Level);
        Assert.That(progress.Fraction, Is.InRange(0f, 1f));
        Assert.AreEqual(level == 5, progress.IsMax);
        var recipes = Rows("kitchen").Select(row => new cfg.Kitchen(row)).Where(r => r.RecipeType == "Cook");
        Assert.AreEqual(level * 2, recipes.Count(recipe => KitchenProgress.RequiredLevel(recipe.OutputItemId) <= progress.Level));
    }

    [Test]
    public void AllOrdersCanBeFilledAndAllDishesCanBeOrdered()
    {
        var menu = Rows("kitchen").Select(row => new cfg.Kitchen(row))
            .Where(recipe => recipe.RecipeType == "Cook").ToDictionary(recipe => recipe.OutputItemId);
        var types = Rows("kitchenOrder").Select(row => new cfg.KitchenOrder(row)).ToList();
        for (int level = 1; level <= 5; level++)
        {
            var available = new HashSet<int>();
            foreach (var orderType in types.Where(t => t.Id <= level + 1 && t.SpawnWeight > 0))
            {
                int count = 0;
                foreach (int id in orderType.DishPool.Split(';').Select(int.Parse).Distinct())
                {
                    Assert.IsTrue(menu.ContainsKey(id), $"Missing recipe {id}");
                    if (KitchenProgress.RequiredLevel(id) > level) continue;
                    available.Add(id);
                    count++;
                }
                Assert.GreaterOrEqual(count, orderType.DishCountMin, orderType.Name);
                Assert.LessOrEqual(orderType.DishCountMax, 3, orderType.Name);
            }
            CollectionAssert.AreEquivalent(menu.Keys.Where(id => KitchenProgress.RequiredLevel(id) <= level), available);
        }
    }

    [Test]
    public void RecipesAreDistinctAndProductsWorkWithServingAndSpoilage()
    {
        var items = Rows("item").Select(row => new cfg.Item(row)).ToDictionary(item => item.Id);
        var combinations = new HashSet<string>();
        foreach (var recipe in Rows("kitchen").Select(row => new cfg.Kitchen(row)).Where(r => r.RecipeType == "Cook"))
        {
            string title = recipe.Name;
            Assert.IsTrue(KitchenMaterialsParser.TryParse(recipe.Materials, out var costs, out var error), error);
            Assert.That(costs.Count, Is.InRange(2, KitchenBackgroundWork.HearthMaterialSlotCount), title);
            Assert.IsTrue(combinations.Add(string.Join(",", costs.Select(c => c.ItemId).OrderBy(i => i))), title);
            foreach (var cost in costs)
            {
                int id = cost.ItemId;
                Assert.AreEqual(3, items[id].InventoryType, title);
                Assert.AreEqual(3, items[id + 1].InventoryType, title);
                Assert.IsTrue(KitchenIngredientRules.MatchesCookMaterialSlot(id, id + 1), title);
            }
            Assert.That(KitchenProgress.RequiredLevel(recipe.OutputItemId), Is.InRange(1, 5), title);
            Assert.AreEqual(0, KitchenProgress.RequiredLevel(recipe.PerfectOutputItemId), title);
            foreach (int id in new[] { recipe.OutputItemId, recipe.PerfectOutputItemId })
            {
                Assert.AreEqual(4, items[id].InventoryType, title);
                Assert.IsNotEmpty(items[id].Icon, title);
                Assert.IsTrue(KitchenDishMatchRules.MatchesRequiredDish(recipe.OutputItemId, id), title);
                Assert.IsTrue(KitchenDishFreshnessRules.CanSpoilOnHearth(id), title);
            }
            Assert.IsFalse(KitchenDishMatchRules.MatchesRequiredDish(recipe.OutputItemId,
                KitchenCookRecipeCatalog.MishmashDishItemId), title);
        }
        Assert.IsFalse(KitchenDishFreshnessRules.CanSpoilOnHearth(KitchenDishFreshnessRules.StaleDishItemId));
    }

    [Test]
    public void AllRiverFishCanBeCutButCannotStandInForPreparedFillets()
    {
        var cuts = Rows("kitchen").Select(row => new cfg.Kitchen(row)).Where(r => r.RecipeType == "Cut")
            .ToDictionary(r => int.Parse(r.Materials.Split(',')[0]));
        foreach (var fish in Rows("fish").Select(row => new cfg.Fish(row)))
        {
            var cut = cuts[fish.RewardItemId];
            Assert.That(cut.OutputItemId, Is.EqualTo(7106).Or.EqualTo(7107), fish.Name);
            Assert.Greater(cut.CutOutputCount, 0, fish.Name);
            Assert.IsFalse(KitchenIngredientRules.MatchesCookMaterialSlot(7106, fish.RewardItemId));
        }
    }

    [Test]
    public void KitchenPrefabContainsTheEntireCookbook()
    {
        var kitchen = AssetDatabase.LoadAssetAtPath<GameObject>(GlobalDefine.KitchenView);
        var view = new SerializedObject(kitchen.GetComponent<KitchenView>());
        var book = view.FindProperty("_book");
        var root = (RectTransform)book.FindPropertyRelative("_root").objectReferenceValue;
        Assert.NotNull(root);
        Assert.NotNull(view.FindProperty("_experienceSlider").objectReferenceValue);
        foreach (string field in new[] { "_close", "_previous", "_next", "_action", "_preview" })
            Assert.NotNull(book.FindPropertyRelative(field).objectReferenceValue, field);

        var dishes = book.FindPropertyRelative("_dishes");
        Assert.AreEqual(8, dishes.arraySize);
        var tiles = new HashSet<DishItem>();
        for (int i = 0; i < dishes.arraySize; i++)
        {
            var tile = (DishItem)dishes.GetArrayElementAtIndex(i).objectReferenceValue;
            Assert.NotNull(tile);
            Assert.IsTrue(tiles.Add(tile));
            Assert.AreEqual(i, tile.transform.GetSiblingIndex());
            var binding = new SerializedObject(tile);
            foreach (string field in new[] { "_button", "_icon", "_name", "_badge" })
                Assert.NotNull(binding.FindProperty(field).objectReferenceValue, tile.name + "." + field);
        }

        var slots = book.FindPropertyRelative("_slots");
        Assert.AreEqual(KitchenBackgroundWork.HearthMaterialSlotCount, slots.arraySize);
        for (int i = 0; i < slots.arraySize; i++)
            foreach (string field in new[] { "Card", "Icon", "Name", "Status" })
                Assert.NotNull(slots.GetArrayElementAtIndex(i).FindPropertyRelative(field).objectReferenceValue, field);
    }

    [Test]
    public void NewDishesAndChefHaveNamedSprites()
    {
        const string folder = "Assets/Art/Community/Sprites/Subway/Kitchen/Food/";
        const string prefix = "Assets/Art/Community/SpriteAtlas1.spriteatlasv2[";
        var names = new HashSet<string> { "host_harbor_chef" };
        foreach (var item in Rows("item").Select(row => new cfg.Item(row)).Where(i => i.Id >= 7012 && i.Id <= 7021))
        {
            StringAssert.StartsWith(prefix, item.Icon, item.Name);
            names.Add(item.Icon.Substring(prefix.Length).TrimEnd(']'));
        }
        Assert.AreEqual(6, names.Count);
        foreach (string name in names)
        {
            string path = folder + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Assert.NotNull(importer, path);
            Assert.AreEqual(SpriteImportMode.Single, importer.spriteImportMode, path);
            Assert.AreEqual(name, AssetDatabase.LoadAssetAtPath<Sprite>(path).name);
        }
    }

    [Test]
    public void DiscoveriesOnlyRenderAfterTheyAreEarned()
    {
        var list = Rows("achievement").Select(row => new cfg.Achievement(row)).Where(row => row.Condition == "Discovery").ToList();
        Assert.IsNotEmpty(list);
        Assert.AreEqual(list.Count, list.Select(row => row.Target).Distinct().Count());
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Achievement/Prefab/AchievementView.prefab");
        Assert.IsNotNull(prefab);
        var instance = UnityEngine.Object.Instantiate(prefab);
        try
        {
            var item = instance.GetComponentInChildren<AchievementItem>(true);
            Assert.IsNotNull(item);
            foreach (var badge in list)
            {
                Assert.IsTrue(string.IsNullOrEmpty(badge.LockDes));
                Assert.Greater(badge.TimePoint, 0);
                item.SetData(badge, false);
                Assert.IsFalse(item.gameObject.activeSelf, badge.Name);
                item.SetData(badge, true);
                Assert.IsTrue(item.gameObject.activeSelf, badge.Name);
            }
        }
        finally { UnityEngine.Object.DestroyImmediate(instance); }
    }
}
#endif
