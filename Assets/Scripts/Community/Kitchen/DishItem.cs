using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>菜谱的一格。翻页时复用同一个按钮，点击始终读取当前菜品。</summary>
public sealed class DishItem : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private Image _icon;
    [SerializeField] private Text _name;
    [SerializeField] private Text _badge;

    private Action<int> _select;
    private Action<Image, int> _showIcon;
    private int _itemId;

    internal void Bind(Action<int> select, Action<Image, int> showIcon)
    {
        _select = select;
        _showIcon = showIcon;
        _button.onClick.AddListener(OnClick);
    }

    internal void SetData(int id, KitchenProgress progress)
    {
        _itemId = id;
        gameObject.SetActive(id > 0);
        if (id <= 0) return;

        _name.text = KitchenProgress.Name(id);
        _badge.text = !progress.CanMake(id)
            ? KitchenUi.LevelText(KitchenProgress.RequiredLevel(id))
            : progress.HasCooked(id) ? "<color=#48DBAA>做过</color>" : "<color=#FF893D>新</color>";
        _showIcon(_icon, id);
    }

    private void OnClick()
    {
        if (_itemId <= 0) return;
        UiButtonAudio.PlayClick();
        _select(_itemId);
    }

    private void OnDestroy()
    {
        if (_button != null) _button.onClick.RemoveListener(OnClick);
    }
}
