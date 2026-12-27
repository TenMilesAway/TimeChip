using UnityEngine;
using UnityEngine.UI;

/// <summary>奖池中同一奖励的名称、图标与点击详情。</summary>
internal sealed class LotteryPresentation
{
    internal static string Name(CommonRewardItemData prize)
    {
        cfg.Tables tables = DataTableMananger.GetInstance().Tables;
        string name = tables.ItemTable.GetOrDefault(prize.itemId)?.Name ??
            tables.BaseTable.GetOrDefault(prize.itemId)?.Name;
        return prize.itemCount > 1 ? $"{name} ×{prize.itemCount}" : name;
    }

    internal static void OpenDetail(int itemId)
    {
        if (itemId <= 0) return;
        UiButtonAudio.PlayClick();
        UIManager.GetInstance().OpenPanel(GlobalDefine.CommonItemDetailView,
            param: new OpenUIParam { data = itemId });
    }

    private string _tag;
    private int _version;
    private int _itemId;

    // 一个格子只持有当前图标；换奖或销毁后，丢弃并释放迟到的加载结果。
    internal async void ShowIcon(Image image, int id, float size)
    {
        if (id == _itemId && image.sprite != null)
        {
            image.enabled = true;
            return;
        }

        Clear();
        image.enabled = false;
        image.sprite = null;
        cfg.Tables tables = DataTableMananger.GetInstance().Tables;
        string path = tables.ItemTable.GetOrDefault(id)?.Icon ?? tables.BaseTable.GetOrDefault(id)?.Icon;
        if (string.IsNullOrEmpty(path)) return;
        int version = _version;
        string tag = $"LotteryIcon.{image.GetInstanceID()}.{version}";
        Sprite sprite = await GameManager.Resource.LoadResource<Sprite>(path, tag);
        if (image == null || version != _version || sprite == null)
        {
            if (GameManager.Resource != null) GameManager.Resource.Release(tag);
            if (sprite == null) Debug.LogError($"奖品图标加载失败 [{id}] {path}");
            return;
        }

        _tag = tag;
        _itemId = id;
        image.sprite = sprite;
        image.preserveAspect = true;
        image.rectTransform.localScale = Vector3.one;
        image.rectTransform.sizeDelta = new Vector2(size, size);
        image.enabled = true;
    }

    internal void Clear()
    {
        _version++;
        if (_tag != null && GameManager.Resource != null) GameManager.Resource.Release(_tag);
        _tag = null;
        _itemId = 0;
    }
}
