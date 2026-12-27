using System;
using System.Collections.Generic;

/// <summary>存档中的款式编号固定，新增款式时不要重排。</summary>
public enum FurnitureStyle
{
    Original = 0,
    OrangeSoda = 1
}

[Serializable]
public struct FurnitureSkin
{
    public int homeId;
    public FurnitureStyle style;

    public const string UnlockEffect = "UnlockFurnitureSkins";

    // 满意度 BUFF 只保留最高档，换肤资格则在达到门槛后一直有效。
    public static bool IsUnlocked(cfg.Tables tables, float satisfaction)
    {
        if (tables == null)
        {
            return false;
        }

        foreach (cfg.HomeSatisfactionBuff tier in tables.HomeSatisfactionBuffTable.DataList)
        {
            if (satisfaction >= tier.MinSatisfaction &&
                tables.BuffConfigTable.GetOrDefault(tier.BuffId)?.EffectType == UnlockEffect)
            {
                return true;
            }
        }
        return false;
    }

    public static bool Supports(int homeId, FurnitureStyle style)
    {
        // 中央地毯、三人沙发。原款不占用存档记录。
        return (homeId == 5001 || homeId == 5002) &&
            (style == FurnitureStyle.Original || style == FurnitureStyle.OrangeSoda);
    }

    public static void Normalize(List<FurnitureSkin> skins, List<int> owned)
    {
        var seen = new HashSet<int>();
        for (int i = skins.Count - 1; i >= 0; i--)
        {
            FurnitureSkin skin = skins[i];
            if (!Supports(skin.homeId, skin.style) || !owned.Contains(skin.homeId) ||
                !seen.Add(skin.homeId) || skin.style == FurnitureStyle.Original)
            {
                skins.RemoveAt(i);
            }
        }
    }
}
