using UnityEngine;
using UnityEngine.UI;

public sealed class CommonOverPanelData
{
    public MissionSettlementMemory.Result Points { get; }
    public cfg.Mission FailedMission { get; }
    public bool IsVoluntarySettlement => FailedMission == null;

    public CommonOverPanelData(MissionSettlementMemory.Result points, cfg.Mission failedMission)
    {
        Points = points;
        FailedMission = failedMission;
    }
}

public class CommonOverPanel : UIBasePanel
{
    [SerializeField] private Text _txtTitle;
    [SerializeField] private Text _txtDetail;
    [SerializeField] private Text _txtMemoryPoints;
    [SerializeField] private Text _txtBreakdown;

    private System.Action _returnToLauncher;

    protected override void InitHandle(OpenUIParam param)
    {
        _returnToLauncher = param?.callback;

        if (param?.data is CommonOverPanelData panelData)
        {
            if (_txtMemoryPoints != null)
            {
                _txtMemoryPoints.text = panelData.Points.Total.ToString();
            }

            if (_txtBreakdown != null)
            {
                MissionSettlementMemory.Result points = panelData.Points;
                string detail = $"月份 +{points.Months}    任务 +{points.Missions}";
                if (points.TalentBonus > 0) detail += $"    天赋 +{points.TalentBonus}";
                if (points.StarterBonus > 0) detail += $"    新手补足 +{points.StarterBonus}";
                _txtBreakdown.text = detail;
            }

            if (_txtTitle != null)
            {
                _txtTitle.text = panelData.IsVoluntarySettlement ? "主动结档" :
                    panelData.Points.IsFirstIllness ? "游戏结束" :
                    $"第{GlobalInfoManager.GetInstance().CompletedRunCount + 1}局结束";
            }

            if (_txtDetail != null)
            {
                _txtDetail.text = GetSettlementDetail(panelData);
            }

            GameManager.Audio.Play(panelData.IsVoluntarySettlement ? AudioDefine.SFXClick : AudioDefine.SFXFailure);
        }
        else
        {
            GameManager.Audio.Play(AudioDefine.SFXFailure);
        }
    }

    private static string GetSettlementDetail(CommonOverPanelData settlement)
    {
        if (settlement.IsVoluntarySettlement)
        {
            return "本局已结束，当前存档将被删除。";
        }

        cfg.Mission mission = settlement.FailedMission;
        cfg.Tables tables = DataTableMananger.GetInstance().Tables;
        string reason = $"{mission.Name}任务失败";
        if (mission.Message == "Health")
        {
            reason = $"健康未在期限内恢复到{mission.Target}";
            if (settlement.Points.IsFirstIllness)
            {
                return $"{reason}\n<color=#FDDB68>首次因病结档，不计入正式局数</color>";
            }
        }
        else if (mission.Message == "SimulationCoinBalance" && int.TryParse(mission.Target, out int target))
        {
            int gap = target - PlayerInfoManager.GetInstance().SimulationCoins;
            string goal = mission.Id == 100 ? "地铁卡" : mission.Name;
            if (gap > 0) reason = $"离{goal}还差{gap}模拟币";
        }

        GlobalInfoManager global = GlobalInfoManager.GetInstance();
        cfg.Grow2 talent = tables.Grow2Table.GetOrDefault(Grow2TalentEffectSystem.TimeEchoTalentId);
        bool canUnlock = talent != null && !global.IsGrow2TalentUnlocked(talent.Id) &&
            global.MemoryPoints + settlement.Points.Total >= talent.MemoryPointCost;
        string hint = canUnlock ? $"去天赋树点亮<color=#FDDB68>{talent.Name}</color>" : "时光点数可在天赋树中使用";
        return $"{reason}\n{hint}";
    }

    public override string GetPanelName()
    {
        return GlobalDefine.CommonOverPanel;
    }

    public void ReturnToLauncher()
    {
        System.Action onReturn = _returnToLauncher;
        _returnToLauncher = null;
        GameManager.Audio.Play(AudioDefine.SFXClick);
        Close();
        onReturn?.Invoke();
    }
}
