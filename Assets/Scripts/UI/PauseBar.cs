using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// 暂停面板。显示/隐藏统一走 <see cref="PanelFx"/>：
/// 面板容器（PausePanel）先激活，面板自身复位到记录的位置，再播动画。
/// </summary>
public class PauseBar : MonoBehaviour {
	public Transform posEnergyBar;
	public Transform energyBar;
	public Text levelText;
	public Text scoreText;
	void Start () {
	}

	public void showResult(){
        PanelFx.Show (this, transform as RectTransform,
            transform.parent != null ? transform.parent.gameObject : gameObject, "showpause");

		if (SoundSystem.ins != null) SoundSystem.ins.pause();
		if (GameStatic.map != null) GameStatic.map.changeState (Map.MapState.pause);
		if (GameStatic.timeBar != null) GameStatic.timeBar.pause ();
		// energyBar.SetParent (posEnergyBar);
		// energyBar.localPosition = new Vector3 (0, 0, 0);
		//transform.Find ("BackBlack").gameObject.SetActive (true);
		if (levelText != null) levelText.text = "关卡：" + GameStatic.currentLevel;
		if (scoreText != null) scoreText.text = "分数：" + GameStatic.currentScore;

        //StartCoroutine(showFullAds());
	}

    //IEnumerator showFullAds()
    //{
    //    yield return new WaitForSeconds(0.2f);
    //    GameStatic.ShowAds();
    //}

    public void hideResult(){
        PanelFx.Hide (this, transform as RectTransform,
            transform.parent != null ? transform.parent.gameObject : gameObject, "hidepause");

        if (SoundSystem.ins != null) SoundSystem.ins.play();
		//transform.Find ("BackBlack").gameObject.SetActive (false);
		if (GameStatic.timeBar != null) GameStatic.timeBar.continueRun ();
		if (GameStatic.map != null) GameStatic.map.changeState (Map.MapState.playing);
	}

    void hideParent()
    {
        if (transform.parent != null)
            transform.parent.gameObject.SetActive(false);
        else
            gameObject.SetActive(false);
    }
}
