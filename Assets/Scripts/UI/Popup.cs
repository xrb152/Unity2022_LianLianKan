using UnityEngine;
using System.Collections;
using UnityEngine.UI;

/// <summary>
/// 弹窗基类。真实逻辑在 <see cref="PanelFx"/> 里：
/// 激活容器 → 面板复位到正确位置 → 播 showpause（动画只当动效）。
/// 这样即使 Animator 没初始化、状态被 AnyState 打断，面板也不会停在屏幕外。
/// </summary>
public class Popup : MonoBehaviour {
    //public RectTransform hidePos;
    //public RectTransform showPos;
    //RectTransform rect;
    bool show = false;

    RectTransform rect;

    void Awake() {
        rect = transform as RectTransform;
    }

    public void showPopup(){
        if (rect == null)
            rect = transform as RectTransform;

        // 容器优先用父节点（StorePanel / RatePanel 这类外壳），没有父节点就用自己
        GameObject container = transform.parent != null ? transform.parent.gameObject : gameObject;
        PanelFx.Show(this, rect, container, "showpause");
        show = true;
	}

	//void _moveUp(){
	//	if(rect == null) 
	//		rect = GetComponent<RectTransform> ();
	//	iTween.ValueTo(gameObject, iTween.Hash(
	//		"from",rect.anchoredPosition,
	//		"to", new Vector2(rect.anchoredPosition.x,showPos.anchoredPosition.y),
	//		"time", 0.2f,
	//		"onupdatetarget", this.gameObject, 
	//		"onupdate", "MoveGuiElement"));
	//}
	//public void MoveGuiElement(Vector2 position){
	//	rect.anchoredPosition3D = position;
	//}

	public void hidePopup(){
        if (rect == null)
            rect = transform as RectTransform;

        GameObject container = transform.parent != null ? transform.parent.gameObject : gameObject;
        PanelFx.Hide(this, rect, container, "hidepause");
        show = false;
    }

    // 老代码里用 Invoke("hideParent", 0.2f) 关面板；保留这个方法，
    // 万一还有别的地方调 Invoke("hideParent")，行为不变。
    void hideParent()
    {
        if (transform.parent != null)
            transform.parent.gameObject.SetActive(false);
        else
            gameObject.SetActive(false);
    }

    //public bool isShow(){
    //	return show;
    //}
}
