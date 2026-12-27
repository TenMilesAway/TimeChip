using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>跟随当前存档的食堂等级、手艺、备料和炉火。每一级开放两道菜。</summary>
[Serializable]
public sealed class KitchenProgress
{
    internal const int Key = 4029;
    internal static readonly int[] Menu = { 7006, 7008, 7012, 7000, 7002, 7014, 7004, 7016, 7018, 7020 };
    private static readonly int[] Thresholds = { 0, 6, 16, 30, 48 };
    public int experience;
    public int cookSerial;
    public bool opened;
    public int cookedMask;
    public bool burnedThisMonth;
    public int handCutFish;
    public KitchenWorkstationState station = new KitchenWorkstationState();

    public int Level
    {
        get
        {
            for (int i = Thresholds.Length - 1; i > 0; i--)
                if (experience >= Thresholds[i]) return i + 1;
            return 1;
        }
    }

    public int Next => IsMax ? Thresholds[Thresholds.Length - 1] : Thresholds[Level];
    public bool IsMax => Level == Thresholds.Length;
    public float Fraction => IsMax ? 1 : Mathf.InverseLerp(Thresholds[Level - 1], Next, experience);
    internal string ExperienceText
    {
        get
        {
            if (IsMax) return "已满级";
            int start = Thresholds[Level - 1];
            return $"经验 {experience - start}/{Next - start}";
        }
    }
    public bool HasCooked(int dish)
    {
        int index = Array.IndexOf(Menu, dish);
        return index >= 0 && (cookedMask & (1 << index)) != 0;
    }

    public static int RequiredLevel(int dish)
    {
        int index = Array.IndexOf(Menu, dish);
        return index < 0 ? 0 : index / 2 + 1;
    }

    internal static bool IsDish(int itemId) => RequiredLevel(itemId & ~1) > 0;

    internal bool CanMake(int dish)
    {
        int needed = RequiredLevel(dish);
        return needed > 0 && needed <= Level;
    }

    internal static cfg.Kitchen Recipe(int dish)
    {
        foreach (var recipe in DataTableMananger.GetInstance().Tables.KitchenTable.DataList)
            if (recipe.RecipeType == "Cook" && recipe.OutputItemId == dish) return recipe;
        return null;
    }

    internal static string Name(int id) =>
        DataTableMananger.GetInstance().Tables.ItemTable.GetOrDefault(id)?.Name ?? string.Empty;

    internal void Serve(bool complete, bool perfect)
    {
        // 每道菜 1 点，完美菜多 1 点，结清整桌再得 2 点。
        experience = Mathf.Min(Thresholds[Thresholds.Length - 1],
            experience + 1 + (complete ? 2 : 0) + (perfect ? 1 : 0));
    }

    internal void Collect(int dish, bool usedRiverFish)
    {
        if (!IsDish(dish))
        {
            if (dish == KitchenDishFreshnessRules.StaleDishItemId) burnedThisMonth = true;
            return;
        }

        int normal = dish & ~1;
        cookedMask |= 1 << Array.IndexOf(Menu, normal);
        if (cookedMask == (1 << Menu.Length) - 1) AchievementProgress.Discover("ChefCollection");
        if (burnedThisMonth && normal != dish) AchievementProgress.Discover("SecondTry");
        if (normal == 7016 && usedRiverFish) AchievementProgress.Discover("RiverSoup");
        MissionAPI.Broadcast(new MissionMessage(MissionEventType.KitchenCook, 1, normal.ToString()));
    }

    internal KitchenProgress Copy()
    {
        var copy = (KitchenProgress)MemberwiseClone();
        copy.station = station?.Copy() ?? new KitchenWorkstationState();
        return copy;
    }
}

/// <summary>按本次选中的一道菜核对库存。优先用普通食材，河里钓来的整鱼只允许从砧板手动放入。</summary>
internal sealed class KitchenPreparation
{
    internal struct Slot
    {
        internal int Item;
        internal bool Missing;
    }

    internal readonly List<Slot> Slots = new List<Slot>();
    internal int Price { get; private set; }
    internal bool NeedsKnife { get; private set; }
    internal int QualityCount { get; private set; }
    internal int Chicken { get; private set; }
    internal enum Step { WaitForStove, WaitForBoard, Purchase, Cut, Place }
    internal Step NextStep
    {
        get
        {
            var state = KitchenBackgroundWork.Workstation;
            if (state.Cooking || state.HearthDishItemId > 0) return Step.WaitForStove;
            if (NeedsKnife && (state.Cutting || state.CutMatRightItemId > 0)) return Step.WaitForBoard;
            if (Price > 0) return Step.Purchase;
            return NeedsKnife ? Step.Cut : Step.Place;
        }
    }
    internal float PerfectRate { get; private set; }

    // 单份家常菜进货成本低于基础订单收入，不出售整条鱼、优质材料和成品。
    private static int UnitPrice(int id)
    {
        switch (id)
        {
            case 7100: return 5;
            case 7106: return 6;
            case 7118: return 5;
            case 7116: case 7120: return 1;
            default: return 2;
        }
    }

    internal KitchenPreparation(cfg.Kitchen recipe, PlayerInfoManager player)
    {
        if (recipe == null || !KitchenMaterialsParser.TryParse(recipe.Materials, out var materials, out _)) return;
        var used = new Dictionary<int, int>();
        bool Take(int item)
        {
            used.TryGetValue(item, out int count);
            if (player.GetItemCount(item) <= count) return false;
            used[item] = count + 1;
            return true;
        }

        foreach (var cost in materials)
        {
            int id = cost.ItemId;
            bool missing = false;
            if (!Take(id))
            {
                if (Take(id + 1))
                {
                    id++;
                    QualityCount++;
                }
                else if (id == 7102)
                {
                    // 鸡肉块不能直接买，菜谱会引导到砧板。
                    NeedsKnife = true;
                    Chicken = Take(7100) ? 7100 : Take(7101) ? 7101 : 0;
                    id = Chicken > 0 ? Chicken : 7100;
                    missing = Chicken == 0;
                    if (Chicken == 7101) QualityCount++;
                }
                else missing = true;
            }

            if (missing)
            {
                Price += UnitPrice(id);
            }
            Slots.Add(new Slot { Item = id, Missing = missing });
        }
        PerfectRate = Mathf.Clamp01(recipe.BasePerfectRate + QualityCount * recipe.PremiumPerfectBonus);
    }

    internal static bool BuyMissing(cfg.Kitchen recipe, int quotedPrice, PlayerInfoManager player)
    {
        if (recipe == null || !player.Kitchen.CanMake(recipe.OutputItemId) || player.GetItemCount(KitchenProgress.Key) == 0)
            return false;
        var fresh = new KitchenPreparation(recipe, player);
        if (fresh.Price <= 0 || fresh.Price != quotedPrice || !player.TrySpendSimulationCoins(fresh.Price)) return false;
        foreach (var slot in fresh.Slots)
            if (slot.Missing) player.AddItem(slot.Item, 1);
        return true;
    }
}
