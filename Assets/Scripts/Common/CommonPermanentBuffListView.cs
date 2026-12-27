using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CommonPermanentBuffListView : UIBasePanel
{
    [SerializeField] private Text _txtTitle;
    [SerializeField] private RectTransform _entryParent;
    [SerializeField] private Button _btnClose;
    [SerializeField] private CommonPermanentBuffListEntry _entryTemplate;
    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private RectTransform _background;

    private readonly List<CommonPermanentBuffListEntry> _entries = new List<CommonPermanentBuffListEntry>();

    private sealed class Display
    {
        public IReadOnlyList<PermanentBuffLine> Lines;
        public bool TalentsOnly;
    }

    public static void Open(IReadOnlyList<PermanentBuffLine> lines, bool talentsOnly)
    {
        UiButtonAudio.PlayClick();
        UIManager.GetInstance().OpenPanel(GlobalDefine.CommonPermanentBuffListView, UILayer.System,
            new OpenUIParam { data = new Display { Lines = lines, TalentsOnly = talentsOnly } });
    }

    private void Awake()
    {
        _btnClose.onClick.AddListener(ClosePanel);
    }

    protected override void InitHandle(OpenUIParam param)
    {
        base.InitHandle(param);
        var display = param?.data as Display;
        bool talentsOnly = display?.TalentsOnly == true;
        _txtTitle.text = talentsOnly ? "天赋增益" : "永久增益";
        IReadOnlyList<PermanentBuffLine> lines = display?.Lines;
        if (lines == null || lines.Count == 0)
        {
            string text = talentsOnly ? "还没有点亮天赋" : "暂无生效的永久增益";
            lines = new[] { new PermanentBuffLine(text, string.Empty) };
        }

        while (_entries.Count < lines.Count)
            _entries.Add(Instantiate(_entryTemplate, _entryParent));
        for (int i = 0; i < _entries.Count; i++)
        {
            if (i < lines.Count) _entries[i].SetData(lines[i]);
            else _entries[i].gameObject.SetActive(false);
        }
    }

    protected override void ShowHandle()
    {
        // 复用面板时重新按本次行数计算高度，从第一条开始滚动。
        LayoutRebuilder.ForceRebuildLayoutImmediate(_entryParent);
        // 预制体的上下留白共 154，最多完整展示 10 行（每行 58，间距 8）。
        float height = Mathf.Clamp(LayoutUtility.GetPreferredHeight(_entryParent) + 154f, 290f, 816f);
        _background.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        _scroll.enabled = false;
        _entryParent.anchoredPosition = Vector2.zero;
        StartCoroutine(ResetScrollPosition());
    }

    private IEnumerator ResetScrollPosition()
    {
        // 弹出动画首帧缩放为零，此时 ScrollRect 会把内容误判为超出边界。
        while (Mathf.Abs(_entryParent.lossyScale.y) < 0.001f) yield return null;
        _scroll.enabled = true;
        _scroll.StopMovement();
        _scroll.verticalNormalizedPosition = 1f;
    }

    private void ClosePanel()
    {
        GameManager.Audio.Play(AudioDefine.SFXClose);
        Close();
    }

    public override string GetPanelName()
    {
        return GlobalDefine.CommonPermanentBuffListView;
    }
}
