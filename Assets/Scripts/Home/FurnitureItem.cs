using UnityEngine;
using UnityEngine.UI;

/// <summary>家具总览的固定格子，翻页时只更新绑定的家具和显示内容。</summary>
[RequireComponent(typeof(Button))]
public sealed class FurnitureItem : MonoBehaviour
{
    [SerializeField] private RectTransform _preview;
    [SerializeField] private Text _title;
    [SerializeField] private Text _subtitle;
    [SerializeField] private GameObject _selected;

    internal FurnitureVisual Item { get; private set; }

    internal void Display(FurnitureVisual item, FurnitureSkinCatalog.Design design, bool owned,
        bool selected, string subtitle)
    {
        Item = item;
        gameObject.SetActive(true);
        _title.text = item.Name;
        _subtitle.text = subtitle;
        _selected.SetActive(selected);
        item.DrawThumbnail(_preview, design, owned);
        GetComponent<Button>().interactable = owned;
    }
}
