using UnityEngine;
using System.Collections;
using UnityEngine.UI;

/// <summary>
/// 通用消息弹窗（复活、奖励提示、通用警示）。
/// 显示/隐藏统一走 <see cref="PanelFx"/>，不再依赖 Animator 把面板从屏幕外搬回来。
/// </summary>
public class MessagePopup : MonoBehaviour {
	public Text text;
	public RectTransform hidePos;
	public RectTransform showPos;
	RectTransform rect;
	//public GameObject back;
	public GameObject yes;
	public GameObject no;
	public GameObject confirm;

	public Text numHint;
	public Text numRandom;
	public Text numCoin;
	//public GameObject rubyInfo;
	void Start(){
		rect = GetComponent<RectTransform> ();
	}
	public void showPopup(){
		_moveUp ();
		if (no != null) no.SetActive (true);
		if (yes != null) yes.SetActive (true);
		if (confirm != null) confirm.SetActive (false);
		if (numHint != null) numHint.text = "+" + GameConfig.num_hint_bonus;
		if (numRandom != null) numRandom.text = "+" + GameConfig.num_random_bonus;
		if (numCoin != null) numCoin.text = GameStatic.getCoinNeedToRecover () + "";
		GameStatic.coin_need_to_recover = GameStatic.getCoinNeedToRecover ();
		//back.SetActive (true);
		//rubyInfo.SetActive (true);
	}
	public void showPopup(string mes){
		_moveUp ();
		if (text != null) text.text = mes;
		//back.SetActive (true);
		if (no != null) no.SetActive (false);
		if (yes != null) yes.SetActive (false);
		if (confirm != null) confirm.SetActive (true);
	}
	public void showYesNo(string mes){
		_moveUp ();
		if (text != null) text.text = mes;
		//back.SetActive (true);
		if (no != null) no.SetActive (true);
		if (yes != null) yes.SetActive (true);
		if (confirm != null) confirm.SetActive (false);
	}

	void _moveUp(){
        if (rect == null)
            rect = GetComponent<RectTransform> ();

        GameObject container = transform.parent != null ? transform.parent.gameObject : gameObject;
        PanelFx.Show (this, rect, container, "showpause");
    }

	public void MoveGuiElement(Vector2 position){
		if (rect != null)
			rect.anchoredPosition3D = position;
	}

	public void hidePopup(){
        if (rect == null)
            rect = GetComponent<RectTransform> ();

        GameObject container = transform.parent != null ? transform.parent.gameObject : gameObject;
        PanelFx.Hide (this, rect, container, "hidepause");
	}

    void hideParent()
    {
        if (transform.parent != null)
            transform.parent.gameObject.SetActive(false);
        else
            gameObject.SetActive(false);
    }
}
