/// <summary>灶台成品新鲜度：超时未取则变为糊掉的餐品（道具 7010）。</summary>
public static class KitchenDishFreshnessRules
{
    public const int StaleDishItemId = 7010;
    public const float SpoilDelaySeconds = 15f;

    public static bool CanSpoilOnHearth(int itemId)
    {
        return KitchenProgress.IsDish(itemId);
    }
}
