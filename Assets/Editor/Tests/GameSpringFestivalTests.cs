#if UNITY_INCLUDE_TESTS
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class GameSpringFestivalTests
{
    [Test]
    public void CompletionSurvivesSaveAndOnlyBlocksTheSameYear()
    {
        var player = new PlayerInfoManager();
        player.Init(JsonUtility.FromJson<PlayerInfoData>("{\"currentAge\":22,\"currentMonth\":1}"));

        Assert.IsFalse(player.IsSpringFestivalMonth, "第一年一月隐藏两个入口");
        Assert.IsFalse(player.CanPlaySpringFestival());
        Assert.IsFalse(player.TryCompleteSpringFestival(22));
        player.SetCurrentAge(23);
        Assert.IsTrue(player.IsSpringFestivalMonth);
        Assert.IsTrue(player.CanPlaySpringFestival());
        Assert.IsTrue(player.TryCompleteSpringFestival(23));
        Assert.IsFalse(player.TryCompleteSpringFestival(23));

        string save = JsonUtility.ToJson(player.GetSnapshot());
        var restored = new PlayerInfoManager();
        restored.Init(JsonUtility.FromJson<PlayerInfoData>(save));
        Assert.IsFalse(restored.CanPlaySpringFestival());
        restored.SetCurrentAge(24);
        Assert.IsFalse(restored.TryCompleteSpringFestival(23), "上一年的回调不能消耗今年的机会");
        Assert.IsTrue(restored.TryCompleteSpringFestival(24));
    }

    [Test]
    public void NonJanuaryCannotStartOrSettle()
    {
        var player = new PlayerInfoManager();
        player.Init(new PlayerInfoData { currentAge = 23, currentMonth = 2 });
        Assert.IsFalse(player.CanPlaySpringFestival());
        Assert.IsFalse(player.TryCompleteSpringFestival(23));
        player.SetCurrentMonth(1);
        Assert.IsTrue(player.CanPlaySpringFestival());
    }

    [Test]
    public void JanuaryEntrancesHaveButtonsAndNonBlockingReminders()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GlobalDefine.CommunityView);
        var community = new SerializedObject(prefab.GetComponent<CommunityView>());
        var reminders = community.FindProperty("_springFestivalRedPoints");
        Assert.AreEqual(2, reminders.arraySize);
        for (int i = 0; i < reminders.arraySize; i++)
        {
            var entry = (GameObject)community.FindProperty($"_january{i + 1}").objectReferenceValue;
            var reminder = (GameObject)reminders.GetArrayElementAtIndex(i).objectReferenceValue;
            Assert.IsNotNull(entry.GetComponent<Button>());
            Assert.IsTrue(entry.GetComponent<Image>().raycastTarget);
            Assert.AreEqual(entry.transform, reminder.transform.parent);
            Assert.IsFalse(reminder.GetComponent<Image>().raycastTarget);
        }
    }

    [Test]
    public void PlayfieldCoversTheScreenAndReceivesDragEvents()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GlobalDefine.GameSpringFestival);
        var panel = new SerializedObject(prefab.GetComponent<GameSpringFestival>());
        var area = (RectTransform)panel.FindProperty("_game").objectReferenceValue;
        Assert.AreEqual(Vector2.zero, area.anchorMin);
        Assert.AreEqual(Vector2.one, area.anchorMax);
        Assert.IsTrue(area.GetComponent<Image>().raycastTarget);
        Assert.IsNotNull(panel.FindProperty("_itemPrefab").objectReferenceValue);
    }

    [TestCase(GameSpringFestivalItemKind.LuckyPouch)]
    [TestCase(GameSpringFestivalItemKind.RedEnvelope)]
    [TestCase(GameSpringFestivalItemKind.Firecrackers)]
    public void FastDropCrossingBasketIsCaughtAndMissCanBeReused(GameSpringFestivalItemKind kind)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GlobalDefine.GameSpringFestivalItem);
        var instance = Object.Instantiate(prefab);
        try
        {
            var item = instance.GetComponent<GameSpringFestivalItem>();
            var mouth = new Rect(-100f, -10f, 200f, 20f);
            item.Configure(kind, new Vector2(200f, 100f), 1000f, 0f);
            Assert.IsFalse(item.Tick(0.3f, mouth));
            Assert.IsFalse(item.IsActive);

            item.Configure(kind, new Vector2(0f, 100f), 1000f, 1f);
            Assert.IsTrue(item.IsActive);
            Assert.IsNotNull(instance.GetComponent<Image>().sprite);
            Assert.IsFalse(item.Tick(1f, mouth));
            Assert.IsTrue(item.Tick(1.2f, mouth), "一帧越过整个篮口也应接住");
        }
        finally
        {
            Object.DestroyImmediate(instance);
        }
    }
}
#endif
