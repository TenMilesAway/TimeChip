using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GlobalDefine
{
    // View
    public const string LotteryView = "Assets/Art/Lottery/Prefab/LotteryView.prefab";                      // Mid+
    public const string CommunityView = "Assets/Art/Community/Prefab/CommunityView.prefab";                // Mid+
    public const string BlockView = "Assets/Art/Community/Prefab/BlockView.prefab";                        // Mid+
    public const string LotteryStoreView = "Assets/Art/Community/Prefab/Other/LotteryStoreView.prefab";    // Mid+
    public const string HomeView = "Assets/Art/Home/Prefab/HomeView.prefab";                               // Mid+
    public const string MissionView = "Assets/Art/Mission/Prefabs/MissionView.prefab";                     // Mid+
    public const string GrowView = "Assets/Art/Grow/Prefab/GrowView.prefab";                               // Mid+
    public const string GrowView2 = "Assets/Art/Grow/Prefab/GrowView2.prefab";                             // Mid+
    public const string AchievementView = "Assets/Art/Achievement/Prefab/AchievementView.prefab";         // Mid+
    public const string SubwayView = "Assets/Art/Community/Prefab/SubwayView.prefab";                      // Mid+
    public const string FishView = "Assets/Art/Community/Prefab/FishView.prefab";                          // Mid+
    public const string PortView = "Assets/Art/Community/Prefab/PortView.prefab";                          // Mid+

    public const string MainMenuView = "Assets/Art/MainMenu/Prefab/MainMenuView.prefab";                   // Super
    public const string WorkView = "Assets/Art/Community/Prefab/WorkView.prefab";                          // Super+
    public const string HomeStoreView = "Assets/Art/Community/Prefab/HomeStoreView.prefab";                // Super+
    public const string InventoryView = "Assets/Art/MainMenu/Prefab/InventoryView.prefab";                 // Super+
    public const string FishInventoryView = "Assets/Art/Community/Prefab/FishInventoryView.prefab";        // Super+
    public const string ConvenienceStoreView = "Assets/Art/Community/Prefab/ConvenienceStoreView.prefab";  // Super+
    public const string HomeDetailView = "Assets/Art/Home/Prefab/HomeDetailView.prefab";                   // Super+
    public const string FurnitureSkinView = "Assets/Art/Home/Prefab/FurnitureSkinView.prefab";             // Super+
    public const string FurnitureCollectionBook = "Assets/Art/Home/Prefab/FurnitureCollectionBook.prefab"; // Super++, 20
    public const string ClinicView = "Assets/Art/Community/Prefab/ClinicView.prefab";                      // Super+
    public const string KitchenView = "Assets/Art/Community/Prefab/KitchenView.prefab";                    // Super+, 10
    public const string CommunityCentreView = "Assets/Art/Community/Prefab/CommunityCentreView.prefab";    // Super+
    public const string PortContainerView = "Assets/Art/Community/Prefab/PortContainerView.prefab";        // Super+
    public const string HomeItemDetail = "Assets/Art/Community/Prefab/HomeItemDetail.prefab";              // Super++
    public const string DialogueView = "Assets/Art/Dialogue/Prefabs/DialoguePanel.prefab";                 // Super++

    public const string CommonTipView = "Assets/Art/Common/Prefab/CommonTipView.prefab";                   // System, 999
    public const string CommonRewardPanel = "Assets/Art/Common/Prefab/CommonRewardPanel.prefab";           // System, 998
    public const string CommonOverPanel = "Assets/Art/Common/Prefab/CommonOverPanel.prefab";               // System
    public const string CommonMessageView = "Assets/Art/Common/Prefab/CommonMessageView.prefab";           // System, 10
    public const string SettingView = "Assets/Art/Setting/Prefab/SettingView.prefab";                      // System
    public const string CommonItemDetailView = "Assets/Art/Common/Prefab/CommonItemDetailView.prefab";     // System
    public const string CommonPermanentBuffListView = "Assets/Art/Common/Prefab/CommonPermanentBuffListView.prefab"; // System
    public const string CommonConfirmPanel = "Assets/Art/Common/Prefab/CommonConfirmPanel.prefab";         // System
    public const string CommonChoosePanel = "Assets/Art/Common/Prefab/CommonChoosePanel.prefab";           // System
    public const string CommonUsePanel = "Assets/Art/Common/Prefab/CommonUsePanel.prefab";                 // System
    public const string GameStamp = "Assets/Art/LittleGame/Prefab/GameStamp.prefab";                       // System
    public const string GameSuperMarket = "Assets/Art/LittleGame/Prefab/GameSuperMarket.prefab";           // System
    public const string CommonExchangePanel = "Assets/Art/Common/Prefab/CommonExchangePanel.prefab";       // System
    public const string GameSpringFestival = "Assets/Art/LittleGame/Prefab/GameSpringFestival.prefab";     // System
    public const string GameLantern = "Assets/Art/LittleGame/Prefab/GameLantern.prefab";                   // System
    public const string CommonOptionalPanel = "Assets/Art/Common/Prefab/CommonOptionalPanel.prefab";       // System
    public const string CommonRewardPoolPanel = "Assets/Art/Common/Prefab/CommonRewardPoolPanel.prefab";   // System


    // Item
    public const string CommonRewardItem = "Assets/Art/Common/Prefab/CommonRewardItem.prefab";
    public const string CommonTip = "Assets/Art/Common/Prefab/CommonTip.prefab";
    public const string HomeItem = "Assets/Art/Community/Prefab/HomeItem.prefab";
    public const string BuffItem = "Assets/Art/MainMenu/Prefab/BuffItem.prefab";
    public const string CommonPermanentBuffListEntry = "Assets/Art/Common/Prefab/CommonPermanentBuffListEntry.prefab";
    public const string MainMenuMissionItem = "Assets/Art/MainMenu/Prefab/MainMenuMissionItem.prefab";
    public const string ContainerItem = "Assets/Art/Community/Prefab/ContainerItem.prefab";
    public const string PortContainerItem = "Assets/Art/Community/Prefab/PortContainerItem.prefab";
    public const string KitchenOrderReward = "Assets/Art/Community/Prefab/KitchenOrderReward.prefab";
    public const string GameStampFile = "Assets/Art/LittleGame/Prefab/GameStampFile.prefab";
    public const string GameSuperMarketItem = "Assets/Art/LittleGame/Prefab/GameSuperMarketItem.prefab";
    public const string GameSuperMarketTarget = "Assets/Art/LittleGame/Prefab/GameSuperMarketTarget.prefab";
    public const string CommonExchangeGroup = "Assets/Art/Common/Prefab/CommonExchangeGroup.prefab";
    public const string GameSpringFestivalItem = "Assets/Art/LittleGame/Prefab/GameSpringFestivalItem.prefab";
    public const string CommonOptionalItem = "Assets/Art/Common/Prefab/CommonOptionalItem.prefab";
    public const string CommonRewardPoolItem = "Assets/Art/Common/Prefab/CommonRewardPoolItem.prefab";
    public const string FishSellItem = "Assets/Art/Community/Prefab/FishSellItem.prefab";
}
