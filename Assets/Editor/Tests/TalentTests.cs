#if UNITY_INCLUDE_TESTS
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public class TalentTests
{
    private static cfg.Grow2Table LoadTalents() =>
        new cfg.Grow2Table(JArray.Parse(File.ReadAllText("Assets/TableDatas/grow2.json")));

    [Test]
    public void EveryTalentHasOneReachableNodeAndAMatchingIcon()
    {
        var table = LoadTalents();
        Grow2TalentGraph graph = Grow2TalentGraph.Build(table);
        var tree = AssetDatabase.LoadAssetAtPath<GameObject>(GlobalDefine.GrowView2);
        var view = new SerializedObject(tree.GetComponent<GrowTalentView>());
        var items = view.FindProperty("_items");
        var content = tree.GetComponentInChildren<ScrollRect>(true).content;
        var seen = new HashSet<int>();
        Assert.NotNull(view.FindProperty("_btnBenefits").objectReferenceValue);
        Assert.AreEqual(table.DataList.Count, items.arraySize);
        for (int i = 0; i < items.arraySize; i++)
        {
            var item = (GrowItem2)items.GetArrayElementAtIndex(i).objectReferenceValue;
            var node = table.Get(item.GrowId);
            Assert.IsTrue(graph.CanUnlock(node.Id, seen), node.Name);
            Assert.IsTrue(seen.Add(node.Id));
            Assert.Greater(node.MemoryPointCost, 0);
            Assert.Greater(node.EffectValue, 0);
            var icon = (Image)new SerializedObject(item).FindProperty("_imgIconUnlock").objectReferenceValue;
            Assert.NotNull(icon.sprite, node.Name);
            var rect = (RectTransform)item.transform;
            Assert.AreSame(content, rect.parent);
            Assert.That(-rect.anchoredPosition.y, Is.InRange(58f, content.rect.height - 96f), node.Name);
            if (node.PrerequisiteId == 0)
                Assert.AreEqual(Grow2TalentEffectSystem.TimeEchoTalentId, node.Id);
            if (node.Effect == "TimeEcho" || node.Effect == "WorkIncome")
                Assert.LessOrEqual(node.EffectValue, 20, node.Name);
        }
        var panel = AssetDatabase.LoadAssetAtPath<GameObject>(GlobalDefine.CommonPermanentBuffListView);
        var scroll = panel.GetComponentInChildren<ScrollRect>(true);
        Assert.IsTrue(scroll.vertical);
        Assert.NotNull(scroll.content);
        Assert.NotNull(new SerializedObject(panel.GetComponent<CommonPermanentBuffListView>())
            .FindProperty("_entryTemplate").objectReferenceValue);
    }

    [Test]
    public void SmallFirstStepsAndCompositeTalentAreCountedOnce()
    {
        var table = LoadTalents();
        var graph = Grow2TalentGraph.Build(table);
        var ids = new HashSet<int>();
        Assert.IsEmpty(PermanentBuffListPresentation.BuildStackedDisplayLines(Grow2TalentBonuses.Empty));
        Assert.IsFalse(graph.CanUnlock(1024, ids));
        int cost = 0;
        foreach (int id in new[] { 1001, 1003, 1024, 1002 })
        {
            Assert.IsTrue(graph.CanUnlock(id, ids));
            cost += table[id].MemoryPointCost;
            ids.Add(id);
            Assert.IsFalse(graph.CanUnlock(id, ids));
            var snapshot = Grow2TalentBonuses.Calculate(table, ids);
            Assert.AreEqual(20 * Mathf.Min(ids.Count, 3), snapshot[Grow2Effect.WorkIncome]);
            Assert.AreEqual(2, snapshot[Grow2Effect.MemoryGainPct]);
        }

        Assert.AreEqual(34, cost);
        var lines = PermanentBuffListPresentation.BuildStackedDisplayLines(Grow2TalentBonuses.Calculate(table, ids));
        Assert.AreEqual(3, lines.Count);
        Assert.AreEqual("+60 模拟币", lines.Single(row => row.Label == "零工报酬").Value);
        Assert.AreEqual("-1 点", lines.Single(row => row.Label == "零工及翻找健康消耗").Value);
    }

    [Test]
    public void FullTreeCombinesLikeEffectsAndKeepsDifferentUnits()
    {
        var table = LoadTalents();
        var talents = Grow2TalentBonuses.Calculate(table, new HashSet<int>(table.DataMap.Keys));
        Assert.AreEqual(120, talents[Grow2Effect.WorkIncome]);
        Assert.AreEqual(20, talents[Grow2Effect.MemoryGainPct]);
        Assert.AreEqual(2, talents[Grow2Effect.Health]);
        Assert.AreEqual(20, talents[Grow2Effect.HealthFree]);
        Assert.AreEqual(15, talents[Grow2Effect.StartingHealth]);
        Assert.AreEqual(2, talents[Grow2Effect.MonthlyHealth]);
        Assert.AreEqual(400, talents[Grow2Effect.AnnualCoins]);
        var buffs = JArray.Parse(File.ReadAllText("Assets/TableDatas/buffConfig.json"))
            .Select(row => new cfg.BuffConfig(row)).ToDictionary(b => b.Id);
        var permanent = new[] { buffs[2001], buffs[2002], buffs[2004], buffs[2011], buffs[2016], buffs[3001], buffs[3002] };
        var lines = PermanentBuffListPresentation.BuildStackedDisplayLines(talents, permanent);
        var values = lines.ToDictionary(x => x.Label, x => x.Value);
        Assert.AreEqual(18, values.Count);
        Assert.AreEqual("+12.2%  再 +120 模拟币", values["零工报酬"]);
        Assert.AreEqual("-1%  再 -10 模拟币", values["商品及治疗价格"]);
        Assert.AreEqual("+38.6%", values["社区中心经验"]);
        Assert.AreEqual("×1.242", values["抽奖高品质权重"]);
        Assert.AreEqual("+20%", values["结算时光点数"]);
        Assert.AreEqual("+4 个百分点", values["社区事件概率"]);
        Assert.AreEqual("-2 点", values["零工及翻找健康消耗"]);
        Assert.AreEqual("+20%", values["零工及翻找免消耗率"]);
        Assert.IsFalse(values.Keys.Any(key => key.StartsWith("解锁")));
    }

    [Test]
    public void LegacyPurchasesKeepAllBranchesAndGetExactlyOneRefund()
    {
        var table = LoadTalents();
        var graph = Grow2TalentGraph.Build(table);
        // 每个分支都有 0 至 7 个旧节点，覆盖旧树全部可达组合。
        for (int a = 0; a <= 7; a++)
        for (int b = 0; b <= 7; b++)
        for (int c = 0; c <= 7; c++)
        {
            var data = new GlobalInfoData { memoryPoints = 5 };
            int spent = 24;
            data.unlockedGrow2TalentIds.Add(1001);
            int[] depth = { a, b, c };
            for (int col = 0; col < depth.Length; col++)
            for (int row = 0; row < depth[col]; row++)
            {
                data.unlockedGrow2TalentIds.Add(1002 + col + row * 3);
                spent += 30 + 10 * row;
            }

            var original = data.unlockedGrow2TalentIds.ToArray();
            Assert.IsFalse(Grow2TalentGraph.UpgradeLegacyTalents(data, null));
            Assert.IsTrue(Grow2TalentGraph.UpgradeLegacyTalents(data, table));
            var upgraded = new HashSet<int>(data.unlockedGrow2TalentIds);
            Assert.AreEqual(data.unlockedGrow2TalentIds.Count, upgraded.Count);
            Assert.IsTrue(upgraded.IsSupersetOf(original));
            Assert.IsTrue(upgraded.All(id => graph.IsPrerequisiteSatisfied(id, upgraded)));
            Assert.GreaterOrEqual(data.memoryPoints, 5);
            Assert.AreEqual(5 + spent, data.memoryPoints + upgraded.Sum(id => table[id].MemoryPointCost));
            int balance = data.memoryPoints;
            Assert.IsFalse(Grow2TalentGraph.UpgradeLegacyTalents(data, table));
            Assert.AreEqual(balance, data.memoryPoints);
        }
    }
}
#endif
