using UnityEngine;
using UnityEngine.UI;

public class AchievementItem : MonoBehaviour
{
    [SerializeField] private Text _txtName;           // 成就名
    [SerializeField] private Text _txtDes;            // 成就描述，未完成时使用 LockDes
    [SerializeField] private Text _txtPoint;          // 时光点数
    [SerializeField] private GameObject[] _goLevels;  // 成就等级：未完成索引为 0, 等级 1 对应 1, 以此类推, 共 3 级

    public void SetData(cfg.Achievement achievement, bool isFinished)
    {
        if (achievement == null)
        {
            Clear();
            return;
        }

        gameObject.SetActive(true);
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
        gameObject.SetActive(false);
    }
}
