using UnityEngine;
using UnityEngine.UI;

/// <summary>总览和单件款式列表共用，翻页或切换家具时重复使用。</summary>
[RequireComponent(typeof(Button))]
public sealed class FurnitureSkinCard : MonoBehaviour
{
    [SerializeField] private RectTransform _preview;
    [SerializeField] private Text _title;
    [SerializeField] private Text _subtitle;
    [SerializeField] private GameObject _selected;
    [SerializeField] private GameObject _locked;

    public Button Button => GetComponent<Button>();

    internal void Display(FurnitureVisual item, FurnitureSkinCatalog.Design design, bool owned,
        bool selected, string title, string subtitle = null, bool locked = false)
    {
        gameObject.SetActive(true);
        _title.text = title;
        if (_subtitle != null) _subtitle.text = subtitle;
        _selected.SetActive(selected);
        if (_locked != null) _locked.SetActive(locked);
        item.DrawThumbnail(_preview, design, owned && !locked);
        Button.interactable = owned;
    }
}
