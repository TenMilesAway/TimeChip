#if UNITY_INCLUDE_TESTS
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class SpecialLotteryTests
{
    private static PlayerInfoManager Load(PlayerInfoData data)
    {
        var player = new PlayerInfoManager();
        player.Init(JsonUtility.FromJson<PlayerInfoData>(JsonUtility.ToJson(data)));
        return player;
    }

    private static List<CommonRewardItemData> Prizes(int count)
    {
        var rewards = new List<CommonRewardItemData>();
        for (int i = 0; i < count; i++)
        {
            rewards.Add(new CommonRewardItemData { itemId = 1001 + i, itemCount = i + 1 });
        }
        return rewards;
    }

    [Test]
    public void MonthChangeReplacesWheelButPreservesPityAndDrawSerial()
    {
        var player = Load(new PlayerInfoData { currentAge = 22, currentMonth = 2 });
        player.SetMonthlyMysteryWheelRewards(Prizes(12));
        player.SetLotteryGrandPrizeProgress(2, 3);
        player.AdvanceMysteryWheelDrawSerial(5);
        player = Load(player.GetSnapshot());
        Assert.IsTrue(player.HasMonthlyMysteryWheelRewards(12));
        player.SetCurrentMonth(3);
        Assert.IsFalse(player.HasMonthlyMysteryWheelRewards(12));
        Assert.AreEqual(3, player.GetLotteryGrandPrizeProgress(2));
        Assert.AreEqual(5, player.MysteryWheelDrawSerial);
    }

    [Test]
    public void OnlyTreasureResetsBoxesAndOnlyOnce()
    {
        var player = Load(new PlayerInfoData { currentAge = 22, currentMonth = 2 });
        var rewards = Prizes(6);
        player.SetBoxLotteryRewards(rewards);
        rewards[1].itemCount = 90;
        player.OpenBox(1, false);
        player.SetCurrentMonth(3);
        player = Load(player.GetSnapshot());
        Assert.AreEqual(2, player.GetBoxLotteryRewards()[1].itemCount);
        Assert.IsTrue(player.IsBoxOpen(1));
        Assert.IsFalse(player.IsBoxOpen(33));
        player.OpenBox(1, true);
        Assert.AreEqual(0, player.BoxLotteryRound);
        player.OpenBox(2, true);
        player.OpenBox(2, true);
        Assert.AreEqual(1, player.BoxLotteryRound);
        Assert.IsFalse(player.IsBoxOpen(1));
        Assert.IsEmpty(player.GetBoxLotteryRewards());
    }

    [Test]
    public void RepeatedCatchesCountWithoutBreakingTheSizeRecord()
    {
        var player = Load(new PlayerInfoData());
        player.RecordCaughtFish(6000, 16);
        player.RecordCaughtFish(6000, 16);
        player.RecordCaughtFish(6000, 15);
        player.RecordCaughtFish(6000, 0);
        player = Load(player.GetSnapshot());
        Assert.AreEqual(3, player.FishCatchCount);
        Assert.AreEqual(16, player.GetSnapshot().fishRecords[0].maxLengthCm);
    }

    [Test]
    public void LastCellCanClaimBothLinesAndNeitherCanBeClaimedTwice()
    {
        var player = Load(new PlayerInfoData());
        var prizes = Prizes(16);
        player.SetCardLotteryAdditionRewards(Prizes(8));
        for (int i = 0; i < 15; i++)
        {
            Assert.IsTrue(player.TrySetCardLotteryItem(i, prizes[i], 16));
        }

        Assert.IsFalse(player.TryClaimCardLotteryAdditionReward(3, out _, out _));
        Assert.IsFalse(player.TryClaimCardLotteryAdditionReward(7, out _, out _));
        Assert.IsTrue(player.TrySetCardLotteryItem(15, prizes[15], 16));
        Assert.IsFalse(player.TrySetCardLotteryItem(15, prizes[15], 16));
        for (int line = 0; line < 8; line++)
        {
            Assert.IsTrue(player.TryClaimCardLotteryAdditionReward(line, out _, out int count));
            Assert.AreEqual(line + 1, count);
        }

        player = Load(player.GetSnapshot());
        Assert.AreEqual(16, player.OpenedCardCount);
        for (int line = 0; line < 8; line++)
        {
            Assert.IsFalse(player.TryClaimCardLotteryAdditionReward(line, out _, out _));
        }
    }

    [Test]
    public void LotteryPrefabHasAllPrizeSlotsAndHints()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(GlobalDefine.LotteryView);
        var view = new SerializedObject(prefab.GetComponent<LotteryView>());
        foreach (var pair in new Dictionary<string, int>
        {
            { "_mysLotteryItems", 12 }, { "_boxLotteryItem", 6 }, { "_cardLotteryItems", 16 },
            { "_cardLotteryRightAdditionItems", 4 }, { "_cardLotteryBottomAdditionItems", 4 }
        })
        {
            var slots = view.FindProperty(pair.Key);
            Assert.AreEqual(pair.Value, slots.arraySize);
            for (int i = 0; i < slots.arraySize; i++)
            {
                Assert.IsNotNull(slots.GetArrayElementAtIndex(i).objectReferenceValue, pair.Key);
            }
        }

        foreach (string name in new[] { "_wheelPreview", "_wheelProgress", "_boxTip", "_boxProgress",
            "_boxHint", "_starHint", "_starProgress", "_starAction", "_modeHint", "_starModeHint" })
        {
            Assert.IsNotNull(view.FindProperty(name).objectReferenceValue, name);
        }
    }
}
#endif
