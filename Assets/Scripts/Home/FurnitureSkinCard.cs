using UnityEngine;
using UnityEngine.UI;

/// <summary>单件家具的款式选项。</summary>
[RequireComponent(typeof(Button))]
public sealed class FurnitureSkinCard : MonoBehaviour
{
    [SerializeField] private RectTransform _preview;
    [SerializeField] private Text _title;
    [SerializeField] private GameObject _selected;
    [SerializeField] private GameObject _locked;

    public Button Button => GetComponent<Button>();

    internal void Display(FurnitureVisual item, FurnitureSkinCatalog.Design design, bool owned,
        bool selected, string title, bool locked = false)
    {
        gameObject.SetActive(true);
        _title.text = title;
        _selected.SetActive(selected);
        if (_locked != null) _locked.SetActive(locked);
        item.DrawThumbnail(_preview, design, owned && !locked);
        Button.interactable = owned;
    }
}
