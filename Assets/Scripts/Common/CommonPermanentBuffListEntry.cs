using UnityEngine;
using UnityEngine.UI;

public class CommonPermanentBuffListEntry : MonoBehaviour
{
    [SerializeField] private Text _txtName;
    [SerializeField] private Text _txtDetail;

    public void SetData(PermanentBuffLine line)
    {
        _txtName.text = line.Label;
        _txtDetail.text = line.Value;
        bool plain = string.IsNullOrEmpty(line.Value);
        _txtName.alignment = plain ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
        _txtName.rectTransform.anchorMax = new Vector2(plain ? 1f : 0.5f, 1f);
        gameObject.SetActive(true);
    }
}
