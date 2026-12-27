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
    public void OnlyTheLastValidChoiceForOwnedFurnitureSurvivesLoading()
    {
        var owned = new List<int> { 5001, 5002, 5003 };
        var skins = new List<FurnitureSkin>
        {
            new FurnitureSkin { homeId = 5001, style = FurnitureStyle.OrangeSoda },
            new FurnitureSkin { homeId = 5001, style = FurnitureStyle.Original },
            new FurnitureSkin { homeId = 5002, style = FurnitureStyle.OrangeSoda },
            new FurnitureSkin { homeId = 5002, style = (FurnitureStyle)999 },
            new FurnitureSkin { homeId = 5003, style = FurnitureStyle.OrangeSoda }
        };
        FurnitureSkin.Normalize(skins, owned);
        var saved = JsonUtility.ToJson(new PlayerInfoData { furnitureSkins = skins });
        var loaded = JsonUtility.FromJson<PlayerInfoData>(saved).furnitureSkins;
        Assert.AreEqual(5002, loaded.Single().homeId);
        Assert.AreEqual(FurnitureStyle.OrangeSoda, loaded.Single().style);
        FurnitureSkin.Normalize(loaded, new List<int>());
        Assert.IsEmpty(loaded);
    }

    [Test]
    public void BothEntrancesAndThePreviewCanvasAreWired()
    {
        var home = AssetDatabase.LoadAssetAtPath<GameObject>(GlobalDefine.HomeView);
        var detail = AssetDatabase.LoadAssetAtPath<GameObject>(GlobalDefine.HomeDetailView);
        var picker = AssetDatabase.LoadAssetAtPath<GameObject>(GlobalDefine.FurnitureSkinView);
        foreach (var panel in new UIBasePanel[] { home.GetComponent<HomeView>(), detail.GetComponent<HomeDetailView>() })
        {
            var entry = new SerializedObject(panel).FindProperty("_skinButton").objectReferenceValue as Button;
            Assert.NotNull(entry);
            Assert.IsFalse(entry.gameObject.activeSelf);
        }

        var canvas = picker.GetComponent<Canvas>();
        Assert.IsTrue(canvas.overrideSorting);
        Assert.AreEqual(detail.GetComponent<Canvas>().sortingLayerID, canvas.sortingLayerID);
        Assert.NotNull(picker.GetComponent<GraphicRaycaster>());
        var view = new SerializedObject(picker.GetComponent<FurnitureSkinView>());
        foreach (var field in new[] { "_closeButton", "_applyButton", "_outfitButton", "_outfitLabel", "_hint", "_storePath" })
            Assert.NotNull(view.FindProperty(field).objectReferenceValue, field);
    }

    [Test]
    public void PreviewOptionsMatchHomeSpritesAndSupportedSaveIds()
    {
        var home = AssetDatabase.LoadAssetAtPath<GameObject>(GlobalDefine.HomeView);
        var data = new SerializedObject(home.GetComponent<HomeView>());
        var furniture = data.FindProperty("_furnitureBindings");
        var bindings = data.FindProperty("_skinBindings");
        var picker = AssetDatabase.LoadAssetAtPath<GameObject>(GlobalDefine.FurnitureSkinView);
        var rows = new SerializedObject(picker.GetComponent<FurnitureSkinView>()).FindProperty("_rows");
        var styles = new HashSet<(int, FurnitureStyle)>();
        for (int i = 0; i < bindings.arraySize; i++)
        {
            var item = bindings.GetArrayElementAtIndex(i);
            int id = item.FindPropertyRelative("homeId").intValue;
            var style = (FurnitureStyle)item.FindPropertyRelative("style").intValue;
            var sprite = item.FindPropertyRelative("sprite").objectReferenceValue as Sprite;
            Assert.NotNull(sprite);
            Assert.IsTrue(styles.Add((id, style)));
            var binding = Enumerable.Range(0, furniture.arraySize).Select(furniture.GetArrayElementAtIndex)
                .Single(f => f.FindPropertyRelative("homeId").intValue == id);
            var target = (GameObject)binding.FindPropertyRelative("furniture").objectReferenceValue;
            var original = target.GetComponent<Image>().sprite;
            Assert.NotNull(original);
            Assert.AreNotSame(original, sprite);
            Assert.AreEqual(original.rect.width / original.rect.height, sprite.rect.width / sprite.rect.height, 0.04f);
        }

        Assert.IsTrue(styles.Contains((5001, FurnitureStyle.OrangeSoda)));
        Assert.IsTrue(styles.Contains((5002, FurnitureStyle.OrangeSoda)));
        for (int i = 0; i < rows.arraySize; i++)
        {
            var row = rows.GetArrayElementAtIndex(i);
            int id = row.FindPropertyRelative("homeId").intValue;
            var options = row.FindPropertyRelative("choices");
            int originals = 0;
            for (int j = 0; j < options.arraySize; j++)
            {
                var choice = options.GetArrayElementAtIndex(j);
                var style = (FurnitureStyle)choice.FindPropertyRelative("style").intValue;
                Assert.IsTrue(FurnitureSkin.Supports(id, style));
                if (style == FurnitureStyle.Original) originals++;
                else Assert.IsTrue(styles.Remove((id, style)));
                foreach (var field in new[] { "button", "thumbnail", "selected" })
                    Assert.NotNull(choice.FindPropertyRelative(field).objectReferenceValue, field);
            }
            Assert.AreEqual(1, originals);
        }
        Assert.IsEmpty(styles);
    }
}
#endif
