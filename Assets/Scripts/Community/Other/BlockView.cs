using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class BlockView : UIBasePanel
{
    [SerializeField] private Button _btnLotteryStore;          // 刮刮乐店

    private void Awake()
    {
        if (_btnLotteryStore == null)
        {
            Debug.LogError("BlockView 未绑定刮刮乐店按钮", this);
            return;
        }

        _btnLotteryStore.onClick.AddListener(OnClickLotteryStore);
    }

    protected override void OnDestroy()
    {
        if (_btnLotteryStore != null)
        {
            _btnLotteryStore.onClick.RemoveListener(OnClickLotteryStore);
        }

        base.OnDestroy();
    }

    public bool TryGetLotteryStoreButton(out Button lotteryStoreButton)
    {
        if (_btnLotteryStore != null)
        {
            lotteryStoreButton = _btnLotteryStore;
            return true;
        }

        lotteryStoreButton = null;
        Debug.LogError("BlockView 未绑定刮刮乐店按钮", this);
        return false;
    }

    public override string GetPanelName()
    {
        return GlobalDefine.BlockView;
    }

    private void OnClickLotteryStore()
    {
        UiButtonAudio.PlayClick();
        UIManager.GetInstance().ClosePanel(GetPanelName());
        UIManager.GetInstance().OpenPanel(GlobalDefine.LotteryStoreView);
    }
}
