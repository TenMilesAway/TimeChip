using System.Collections.Generic;

/// <summary>按本局图鉴、菜谱和背包中的珍藏重建资格。</summary>
public static class FurnitureSkinProgress
{
    internal const string Free = "Free";
    internal const string Fish = "Fish";
    internal const string Recipe = "Recipe";
    internal const string Lottery = "Lottery";
    internal const string PrizeType = "家具珍藏";
    private static readonly string[] Medals = { "", "铜牌", "银牌", "金牌", "紫金牌" };

    // 不认识的来源、鱼种、菜单、奖牌和空条件不能被当作免费款。
    public static bool IsValid(cfg.HomeSkin rule, cfg.Tables tables)
    {
        if (rule == null || rule.Id <= 0 || string.IsNullOrWhiteSpace(rule.Name) || tables == null)
            return false;
        if (rule.UnlockType == Free)
            return rule.TargetId == 0 && rule.NeedCount == 0 && rule.Medal == 0;

        if (rule.NeedCount < 1 || rule.TargetId < 0 || (rule.TargetId != 0 && rule.NeedCount != 1))
            return false;
        switch (rule.UnlockType)
        {
            case Lottery:
                return rule.Medal == 0 && rule.NeedCount == 1 && rule.TargetId > 0 &&
                    tables.ItemTable.GetOrDefault(rule.TargetId)?.Type == PrizeType;
            case Fish:
                return rule.Medal >= 0 && rule.Medal < Medals.Length &&
                    (rule.TargetId == 0 ? rule.NeedCount <= tables.FishTable.DataList.Count
                        : tables.FishTable.GetOrDefault(rule.TargetId) != null);
            case Recipe:
                if (rule.Medal != 0) return false;
                int available = 0;
                foreach (int id in KitchenProgress.Menu)
                {
                    if (rule.TargetId != 0 && rule.TargetId != id) continue;
                    if (tables.ItemTable.GetOrDefault(id) == null) continue;
                    foreach (var dish in tables.KitchenTable.DataList)
                    {
                        if (dish.RecipeType != "Cook" || dish.OutputItemId != id) continue;
                        if (++available >= rule.NeedCount) return true;
                        break;
                    }
                }
                return false;
            default:
                return false;
        }
    }

    public static bool TryGetPrize(cfg.Tables tables, int itemId, out int homeId, out int styleId)
    {
        homeId = styleId = 0;
        foreach (var rule in tables.HomeSkinTable.DataList)
        {
            if (rule.UnlockType != Lottery || rule.TargetId != itemId) continue;
            if (styleId != 0 || !IsValid(rule, tables)) return false;
            styleId = rule.Id;
        }
        if (styleId == 0) return false;
        foreach (var part in tables.HomeSkinPartTable.DataList)
        {
            if (part.SkinId != styleId) continue;
            if (homeId != 0 && homeId != part.HomeId) return false;
            homeId = part.HomeId;
        }
        // 不允许通过珍藏跳过前置家具。
        return homeId > 0 && tables.HomeTable.GetOrDefault(homeId)?.UnlockId == 0;
    }

    // 每种鱼只计一次，按图鉴中的最高尺寸判断。卖鱼、开宝箱和交菜均不影响记录。
    public static int Count(cfg.HomeSkin rule, PlayerInfoData run, cfg.Tables tables)
    {
        return run == null || !IsValid(rule, tables) ? 0 : CountRecords(rule, run, tables);
    }

    private static int CountRecords(cfg.HomeSkin rule, PlayerInfoData run, cfg.Tables tables)
    {
        if (rule.UnlockType == Lottery)
            return run.inventory != null && run.inventory.Exists(item =>
                item != null && item.itemId == rule.TargetId && item.amount > 0) ? 1 : 0;
        int count = 0;
        if (rule.UnlockType == Fish && run.fishRecords != null)
        {
            foreach (var fish in tables.FishTable.DataList)
            {
                if (rule.TargetId != 0 && rule.TargetId != fish.Id) continue;
                foreach (var record in run.fishRecords)
                {
                    if (record == null || record.fishId != fish.Id || record.maxLengthCm <= 0) continue;
                    if (PlayerInfoManager.GetFishMedalLevel(fish, record.maxLengthCm) < rule.Medal) continue;
                    count++;
                    break;
                }
            }
        }
        else if (rule.UnlockType == Recipe && run.kitchen != null)
        {
            foreach (int id in KitchenProgress.Menu)
            {
                if ((rule.TargetId == 0 || rule.TargetId == id) && run.kitchen.HasCooked(id)) count++;
            }
        }
        return count;
    }

    // 资格缓存只在本局内使用。每次 Init 都先清空，避免读旧档、结档后再开局时串档。
    internal static void Refresh(PlayerInfoData run, HashSet<int> unlocked, string source = null)
    {
        if (source == null) unlocked.Clear();
        cfg.Tables tables = DataTableMananger.GetInstance().Tables;
        if (run == null || tables == null) return;
        int gained = 0;
        string name = null;
        foreach (var rule in tables.HomeSkinTable.DataList)
        {
            if ((source != null && rule.UnlockType != source) || unlocked.Contains(rule.Id) ||
                !IsValid(rule, tables)) continue;
            if (rule.UnlockType != Free && CountRecords(rule, run, tables) < rule.NeedCount) continue;
            unlocked.Add(rule.Id);
            gained++;
            name = rule.Name;
        }
        if (source != null && gained > 0)
            AchievementProgress.QueueNotice(gained == 1 ? $"本局解锁家具款式「{name}」" : $"本局解锁 {gained} 款家具外观，去小屋看看吧");
    }

    public static string Requirement(cfg.HomeSkin rule)
    {
        var tables = DataTableMananger.GetInstance().Tables;
        if (!IsValid(rule, tables)) return "暂未开放";
        switch (rule.UnlockType)
        {
            case Fish:
                string medal = Medals[rule.Medal];
                if (rule.TargetId != 0)
                {
                    string name = tables.FishTable.Get(rule.TargetId).Name;
                    return rule.Medal == 0 ? $"钓到{name}" : $"{name}达到{medal}";
                }
                return rule.Medal == 0 ? $"收集 {rule.NeedCount} 种鱼" : $"{rule.NeedCount} 种鱼达到{medal}";
            case Lottery:
                return "时光秘匣限定珍藏";
            case Recipe:
                return rule.TargetId == 0 ? $"做出 {rule.NeedCount} 道不同的菜" :
                    $"做出{tables.ItemTable.Get(rule.TargetId).Name}";
            default:
                return "开启家具换装即可使用";
        }
    }
}
