using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 关卡内的设置浮层（右侧滑出）。
/// 原实现是靠 iTween 把 anchoredPosition.y 补到 showPos / hidePos 子节点的高度；
/// showPos / hidePos 没绑、或 iTween 没跑起来时，面板就会永远停在屏幕外 —— 点了没反应。
/// 这里补上判空，并在补间结束后兜一次底：位置没到就强制摆过去。
/// </summary>
public class SettingBar : Popup {
    public RectTransform hidePos;
    public RectTransform showPos;

    private bool isOpen =false;
    private RectTransform rect;

    // 提供缺省值：即使 Inspector 里没绑 showPos / hidePos 也能开合
    [Tooltip("showPos / hidePos 未绑定时用的收起高度")]
    public float fallbackShowY = -155.2f;
    public float fallbackHideY = 100f;

    void Start () {
        rect = GetComponent<RectTransform>();
        //init ();
    }

	public void toogle(){
		isOpen = !isOpen;
		if (isOpen) {
            showPopup();
            // 打开设置算一次插屏机会（是否真的展示由 AdManager 里的频控决定）
            AdManager.TryShowInterstitial("打开设置");
        } else {
            hidePopup();
        }
	}
    //public void hide(){
    //	hidePopup ();
    //	isOpen = false;
    //}

    void showPopup()
    {
        float target = showPos != null ? showPos.anchoredPosition.y : fallbackShowY;
        MoveTo(target, "SettingBar_ShowCheck", target);
    }

    public void MoveGuiElement(Vector2 position)
    {
        if (rect != null)
            rect.anchoredPosition3D = position;
    }

    public void hidePopup()
    {
        float target = hidePos != null ? hidePos.anchoredPosition.y : fallbackHideY;
        MoveTo(target, "SettingBar_HideCheck", target);
    }

    /// <summary>补间到 targetY；name 用来在结束时校验，没到位就硬设。</summary>
    void MoveTo(float targetY, string checkMethod, float expectY)
    {
        if (rect == null)
            rect = GetComponent<RectTransform>();
        if (rect == null)
            return;

        Vector2 from = rect.anchoredPosition;
        try
        {
            iTween.Stop(gameObject);
            iTween.ValueTo(gameObject, iTween.Hash(
                "from", from,
                "to", new Vector2(from.x, targetY),
                "time", 0.2f,
                "onupdatetarget", this.gameObject,
                "onupdate", "MoveGuiElement"));
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[SettingBar] 补间异常，直接定位：" + e.Message);
            rect.anchoredPosition = new Vector2(from.x, targetY);
            return;
        }

        CancelInvoke(checkMethod);
        Invoke(checkMethod, 0.35f);
    }

    void SettingBar_ShowCheck()
    {
        SnapIfMissed(showPos != null ? showPos.anchoredPosition.y : fallbackShowY);
    }

    void SettingBar_HideCheck()
    {
        SnapIfMissed(hidePos != null ? hidePos.anchoredPosition.y : fallbackHideY);
    }

    void SnapIfMissed(float expectY)
    {
        if (rect == null) return;
        if (Mathf.Abs(rect.anchoredPosition.y - expectY) > 2f)
        {
            Debug.LogWarning("[SettingBar] 补间没到位（" + rect.anchoredPosition.y + " -> " + expectY + "），强制定位");
            rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, expectY);
        }
    }
}
