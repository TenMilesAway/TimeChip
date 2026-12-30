using RedSaw.MissionSystem;

public static class MissionGoActions
{
    public static bool ShouldShowGoButton(cfg.Mission missionConfig, Mission<MissionMessage> mission)
    {
        if (missionConfig == null || mission == null || mission.IsFinished)
        {
            return false;
        }

        return missionConfig.Message == "GameStamp" || TryGetDestination(missionConfig, out _);
    }

    public static bool TryRunGoAction(cfg.Mission missionConfig)
    {
        if (missionConfig == null)
        {
            return false;
        }

        if (missionConfig.Message == "GameStamp")
        {
            GameManager.Audio.Play(AudioDefine.SFXClick);
            UIManager.GetInstance().OpenPanel(GlobalDefine.GameStamp, UILayer.System);
            return true;
        }

        if (TryGetDestination(missionConfig, out MissionEventType destination) &&
            MissionAPI.IsMissionInProgress(missionConfig.Id) &&
            UIManager.GetInstance().GetOpeningPanel(GlobalDefine.MainMenuView) is MainMenuView menu)
        {
            Visit(menu, destination);
            return true;
        }

        return false;
    }

    // 前往只打开入口，进站、买票、钓鱼、烹饪和推进月份都由玩家自己决定。
    private static bool TryGetDestination(cfg.Mission config, out MissionEventType action)
    {
        return MissionAPI.TryGetStoryAction(config, out action) &&
               (action == MissionEventType.HomeVisit ||
                action == MissionEventType.HomeSatisfactionView ||
                action == MissionEventType.CommunityCentreView ||
                action == MissionEventType.ConvenienceStoreView ||
                action == MissionEventType.ConvenienceStorePurchase ||
                action == MissionEventType.Item ||
                action == MissionEventType.TrashFind ||
                action == MissionEventType.Work ||
                action == MissionEventType.ClinicView ||
                IsKitchen(action) ||
                action == MissionEventType.FishAlbum ||
                action == MissionEventType.FishSale ||
                action == MissionEventType.FishCatch);
    }

    private static bool IsKitchen(MissionEventType action) =>
        action == MissionEventType.KitchenMenu || action == MissionEventType.KitchenCook ||
        action == MissionEventType.KitchenServe || action == MissionEventType.KitchenOrder;

    private static async void Visit(MainMenuView menu, MissionEventType action)
    {
        var ui = UIManager.GetInstance();
        if (IsKitchen(action))
        {
            menu.OpenKitchenView();
            return;
        }
        if (action == MissionEventType.HomeVisit || action == MissionEventType.HomeSatisfactionView)
        {
            await menu.ShowHomePageAsync();
            if (action == MissionEventType.HomeSatisfactionView &&
                ui.GetOpeningPanel(GlobalDefine.HomeView) is HomeView home)
            {
                home.OpenHomeDetailView();
            }
            return;
        }

        await menu.ShowCommunityPageAsync();
        if (!(ui.GetOpeningPanel(GlobalDefine.CommunityView) is CommunityView community)) return;

        switch (action)
        {
            case MissionEventType.CommunityCentreView: community.OnClickCommunityCentre(); break;
            case MissionEventType.Work: community.OnClickWork(); break;
            // 当前支线的收集品均可在便利店购买，或由店里的初级材料礼盒开出。
            case MissionEventType.Item:
            case MissionEventType.ConvenienceStorePurchase:
            case MissionEventType.ConvenienceStoreView: community.OnClickConvenienceStore(); break;
            case MissionEventType.ClinicView: community.OnClickClinic(); break;
            case MissionEventType.FishCatch:
            case MissionEventType.FishAlbum:
            case MissionEventType.FishSale:
                community.OpenSubway(SubwayView.FishLocationId);
                break;
        }
    }
}
