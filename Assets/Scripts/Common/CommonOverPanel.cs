using UnityEngine;
using UnityEngine.UI;

public sealed class CommonOverPanelData
{
    public int MemoryPoints { get; }
    public bool IsVoluntarySettlement { get; }

    public CommonOverPanelData(int memoryPoints, bool isVoluntarySettlement)
    {
        MemoryPoints = memoryPoints;
        IsVoluntarySettlement = isVoluntarySettlement;
    }
}

public class CommonOverPanel : UIBasePanel
{
    [SerializeField] private Text _txtTitle;
    [SerializeField] private Text _txtDetail;
    [SerializeField] private Text _txtMemoryPoints;

    private System.Action _returnToLauncher;

    protected override void InitHandle(OpenUIParam param)
    {
        _returnToLauncher = param?.callback;

        if (param?.data is CommonOverPanelData panelData)
        {
            if (_txtMemoryPoints != null)
            {
                _txtMemoryPoints.text = panelData.MemoryPoints.ToString();
            }

            if (_txtTitle != null)
            {
                _txtTitle.text = panelData.IsVoluntarySettlement ? "主动结档" : "游戏结束";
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

        const int firstPotMissionId = 100;
        PlayerInfoManager player = PlayerInfoManager.GetInstance();
        cfg.Tables tables = DataTableMananger.GetInstance().Tables;
        cfg.Mission mission = tables.MissionTable.GetOrDefault(firstPotMissionId);
        if (player.HasCompletedMission(firstPotMissionId) || mission == null ||
            !int.TryParse(mission.Target, out int target) || player.SimulationCoins >= target)
        {
            return "阶段任务失败，游戏结束\n时光点数可在天赋树中使用";
        }

        GlobalInfoManager global = GlobalInfoManager.GetInstance();
        cfg.Grow2 talent = tables.Grow2Table.GetOrDefault(Grow2TalentEffectSystem.TimeEchoTalentId);
        bool canUnlock = talent != null && !global.IsGrow2TalentUnlocked(talent.Id) &&
            global.MemoryPoints + settlement.MemoryPoints >= talent.MemoryPointCost;
        string hint = canUnlock ? $"去天赋树点亮<color=#FDDB68>{talent.Name}</color>" : "时光点数可在天赋树中使用";
        return $"离地铁卡还差{target - player.SimulationCoins}模拟币\n{hint}";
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
