#if UNITY_INCLUDE_TESTS
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DS.Enumerations;
using DS.ScriptableObjects;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEditor;

public class StoryMissionTests
{
    private static cfg.Mission[] Stories()
    {
        return JArray.Parse(File.ReadAllText("Assets/TableDatas/mission.json"))
            .Select(row => new cfg.Mission(row)).Where(m => m.Message == "StoryAction").ToArray();
    }

    private static List<DSDialogueSO> Dialogue(string pointer, int missionId)
    {
        string[] parts = pointer.Split(',');
        string file = parts[0];
        string path = $"Assets/DialogueSystem/Dialogues/{file}/{file}.asset";
        var container = AssetDatabase.LoadAssetAtPath<DSDialogueContainerSO>(path);
        Assert.IsNotNull(container, path);
        var group = container.DialogueGroups.ElementAt(int.Parse(parts[1]));
        StringAssert.StartsWith(missionId + "_", group.Key.GroupName, pointer);
        Assert.IsFalse(group.Value.Any(node => node == null), pointer);

        var pending = new Stack<DSDialogueSO>();
        pending.Push(group.Value.Single(node => node.IsStartingDialogue));
        var visited = new HashSet<DSDialogueSO>();
        while (pending.Count > 0)
        {
            DSDialogueSO node = pending.Pop();
            if (!visited.Add(node)) continue;
            Assert.Contains(node, group.Value, pointer);
            Assert.IsNotEmpty(node.Text, pointer);
            foreach (var option in node.Choices)
            {
                if (option.NextDialogue != null) pending.Push(option.NextDialogue);
            }
        }

        Assert.AreEqual(group.Value.Count, visited.Count, pointer);
        return group.Value;
    }

    [Test]
    public void EveryChoiceBindsToAnActionDescriptionAndFollowUp()
    {
        cfg.Mission[] stories = Stories();
        Assert.IsNotEmpty(stories);
        foreach (cfg.Mission m in stories)
        {
            string id = m.Id.ToString();
            var lines = Dialogue(m.DialogueStart, m.Id);
            if (!string.IsNullOrEmpty(m.DialogueEnd)) Dialogue(m.DialogueEnd, m.Id);
            var decisions = lines.Where(n => n.DialogueType == DSDialogueType.MultipleChoice).ToList();
            if (m.TargetType != "select")
            {
                Assert.IsEmpty(decisions, id);
                Assert.IsTrue(Enum.IsDefined(typeof(MissionEventType), m.Target), id);
                continue;
            }

            var choices = decisions.Single().Choices;
            var actions = m.SelectTarget.Split('&');
            Assert.That(choices.Count, Is.InRange(2, 3));
            Assert.AreEqual(choices.Count, actions.Length, id);
            Assert.AreEqual(choices.Count, m.Desc.Split(';').Length, id);
            for (int i = 0; i < choices.Count; i++)
            {
                Assert.IsNotEmpty(choices[i].Text, id);
                Assert.IsTrue(choices[i].NextDialogue.BindSelectTarget, id);
                Assert.AreEqual(i, choices[i].NextDialogue.SelectTargetIndex, id);
                Assert.IsTrue(Enum.IsDefined(typeof(MissionEventType), actions[i]), id);
                string condition = $"missionSelect:{id},{i}";
                Assert.AreEqual(1, stories.Count(next => next.Condition.Split(';', '&').Contains(condition)),
                    condition);
            }
        }
    }

    [Test]
    public void HiddenAchievementsPointToDistinctFinalChapters()
    {
        var stories = Stories().ToDictionary(m => m.Id);
        var endings = JArray.Parse(File.ReadAllText("Assets/TableDatas/achievement.json"))
            .Select(row => new cfg.Achievement(row)).Where(a => a.Condition == "StoryEnding").ToArray();
        Assert.AreEqual(stories.Values.Count(m => m.Condition.StartsWith("story:")), endings.Length);
        Assert.AreEqual(endings.Length, endings.Select(a => a.Target).Distinct().Count());
        foreach (var ending in endings)
        {
            cfg.Mission chapter = stories[int.Parse(ending.Target)];
            Assert.IsNotEmpty(chapter.DialogueEnd, ending.Name);
            Assert.IsNotEmpty(ending.Name);
            Assert.Greater(ending.TimePoint, 0, ending.Name);
        }
    }

    [Test]
    public void StoryActionCannotFinishOnWrongEventOrMultiplyASingleCatch()
    {
        var requirement = new MissionRequireStoryAction(MissionEventType.FishCatch);
        var handle = new MissionRequireStoryAction.Handle(requirement);
        Assert.IsFalse(handle.SendMessage(new MissionMessage(MissionEventType.Work), out _));
        Assert.IsTrue(handle.SendMessage(new MissionMessage(MissionEventType.FishCatch, 3), out _));
        Assert.AreEqual(1, handle.CurrentCount);
        handle.RestoreProgress(0);
        Assert.AreEqual(0, handle.CurrentCount);
    }
}
#endif
