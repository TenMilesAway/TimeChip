using UnityEngine;
using UnityEngine.UI;

public class AchievementItem : MonoBehaviour
{
    [SerializeField] private Text _txtName;           // 成就名
    [SerializeField] private Text _txtDes;            // 成就描述，未完成时使用 LockDes
    [SerializeField] private Text _txtPoint;          // 时光点数
    [SerializeField] private GameObject[] _goLevels;  // 成就等级：未完成索引为 0, 等级 1 对应 1, 以此类推, 共 3 级

    private Text _progress;

    private void EnsureProgressLabel()
    {
        if (_progress != null) return;
        _progress = Instantiate(_txtPoint, _txtName.transform.parent, false);
        _progress.name = "Progress";
        _progress.raycastTarget = false;
        _progress.alignment = TextAnchor.MiddleRight;
        _progress.rectTransform.anchoredPosition = new Vector2(77, 15);
        _progress.rectTransform.sizeDelta = new Vector2(108, 30);
        _progress.resizeTextForBestFit = true;
        _progress.resizeTextMinSize = 11;
        _progress.resizeTextMaxSize = 17;
        _txtName.rectTransform.anchoredPosition = new Vector2(-52, 15);
        _txtName.rectTransform.sizeDelta = new Vector2(146, 32);
        _txtName.resizeTextForBestFit = true;
        _txtName.resizeTextMinSize = 15;
        _txtName.resizeTextMaxSize = 24;
        _txtDes.rectTransform.sizeDelta = new Vector2(258, 34);
        _txtDes.rectTransform.anchoredPosition = new Vector2(4, -19);
        _txtDes.resizeTextForBestFit = true;
        _txtDes.resizeTextMinSize = 12;
        _txtDes.resizeTextMaxSize = 16;
    }

    public void SetData(cfg.Achievement achievement, bool isFinished, string progress = null)
    {
        if (achievement == null || (!isFinished && AchievementProgress.IsSecret(achievement)))
        {
            Clear();
            return;
        }

        gameObject.SetActive(true);
        EnsureProgressLabel();
        _progress.text = isFinished ? (AchievementProgress.IsSecret(achievement) ? "隐藏成就" : "已达成") : progress;
        _progress.color = isFinished ? new Color32(255, 244, 138, 255) : Color.white;
        _txtName.text = achievement.Name;
        _txtDes.text = isFinished || string.IsNullOrEmpty(achievement.LockDes)
            ? achievement.Desc
            : achievement.LockDes;
        _txtPoint.text = achievement.TimePoint.ToString();

        int activeLevelIndex = 0;
        if (isFinished)
        {
            if (achievement.Level >= 1 && achievement.Level < _goLevels.Length)
            {
                activeLevelIndex = achievement.Level;
            }
            else
            {
                Debug.LogError($"成就等级无效: [{achievement.Id}], [{achievement.Level}]", this);
            }
        }

        for (int i = 0; i < _goLevels.Length; i++)
        {
            if (_goLevels[i] != null)
            {
                _goLevels[i].SetActive(i == activeLevelIndex);
            }
        }
    }

    public void Clear()
    {
        if (_progress != null) _progress.text = string.Empty;
        _txtName.text = _txtDes.text = _txtPoint.text = string.Empty;
        gameObject.SetActive(false);
    }
}
