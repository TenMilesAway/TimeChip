using System;
using System.Collections.Generic;

/// <summary>旧存档用数字保存枚举，仍保留原字段及编号。0 为原款，其他编号来自 homeSkin 表。</summary>
[Serializable]
public struct FurnitureSkin
{
    public int homeId;
    public int style;

    public const int Original = 0;

    public const string UnlockEffect = "UnlockFurnitureSkins";

    // 满意度 BUFF 只保留最高档，换肤资格则在达到门槛后一直有效。
    public static bool IsUnlocked(cfg.Tables tables, float satisfaction) =>
        RequiredSatisfaction(tables) is float required && satisfaction >= required;

    // 奖励册与小屋入口共用表中的门槛。
    internal static float? RequiredSatisfaction(cfg.Tables tables)
    {
        if (tables == null) return null;
        float? required = null;
        foreach (var tier in tables.HomeSatisfactionBuffTable.DataList)
        {
            if (tables.BuffConfigTable.GetOrDefault(tier.BuffId)?.EffectType != UnlockEffect) continue;
            if (!required.HasValue || tier.MinSatisfaction < required.Value) required = tier.MinSatisfaction;
        }
        return required;
    }

    // 读档时小屋的资源包可能尚未加载，未知款式在展示时回退到原款。
    public static void Normalize(List<FurnitureSkin> skins, List<int> owned)
    {
        var seen = new HashSet<int>();
        for (int i = skins.Count - 1; i >= 0; i--)
        {
            FurnitureSkin skin = skins[i];
            if (skin.style < 0 || !owned.Contains(skin.homeId) ||
                !seen.Add(skin.homeId) || skin.style == Original)
            {
                skins.RemoveAt(i);
            }
        }
    }
}
