using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CardLotteryAdditionItem : MonoBehaviour, IPointerClickHandler
{
    private readonly LotteryPresentation _prize = new LotteryPresentation();

    [SerializeField] private Image _icon;
    [SerializeField] private Text _num;
    [SerializeField] private GameObject _got;

    private int _itemId;

    private void OnDestroy()
    {
        _prize.Clear();
    }

    private void Awake()
    {
        _num.raycastTarget = false;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        LotteryPresentation.OpenDetail(_itemId);
    }

    public void SetData(CommonRewardItemData reward, bool obtained)
    {
        _itemId = reward.itemId;
        _num.text = $"×{reward.itemCount}";
        _got.SetActive(obtained);
        _prize.ShowIcon(_icon, reward.itemId, 69f);
    }

    public void SetObtained(bool obtained)
    {
        _got.SetActive(obtained);
        if (!obtained) return;
        _got.transform.localScale = Vector3.zero;
        _got.transform.DOScale(1f, 0.3f).SetEase(Ease.OutBack).SetUpdate(true).SetLink(gameObject);
    }
}
