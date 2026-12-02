using UnityEngine;
using System.Collections;
using UnityEngine.UI;

/// <summary>
/// 结算面板（成功 / 失败共用）。显示隐藏统一走 <see cref="PanelFx"/>，
/// 保证「只出现遮罩、面板停在屏幕外」的情况不会再发生。
/// </summary>
public class ResultBar : MonoBehaviour
{
    public GameObject starBar;
    public Text txtTime;
    public Text txtLevel;
    public Text txtBest;
    //public Text txtReason;

    public Text txtRandom;
    public Text txtHint;
    //public Text txtEnergy;
    //public Text txtResult;

    //public Transform posEnergyBar;
    //public Transform energyBar;

    //public GameObject btnRank;
    public GameObject btnNext;

    GameObject Container
    {
        get { return transform.parent != null ? transform.parent.gameObject : gameObject; }
    }

    void SetStars(bool one, bool two, bool three)
    {
        if (starBar == null) return;
        Animator anim = starBar.GetComponent<Animator>();
        if (anim == null) return;
        anim.SetBool("OneStar", one);
        anim.SetBool("TwoStar", two);
        anim.SetBool("ThreeStar", three);
    }

    public void showFail(string reason, int score)
    {
        PanelFx.Show(this, transform as RectTransform, Container, "showpause");

        if (GameStatic.timeBar != null) GameStatic.timeBar.pause();
        if (GameStatic.map != null) GameStatic.map.changeState(Map.MapState.result);

        //txtReason.text = reason;
        if (txtLevel != null) txtLevel.text = "关卡：" + GameStatic.currentLevel;
        if (txtTime != null) txtTime.text = "分数：" + score;
        if (txtBest != null) txtBest.text = "最高分：" + Save.getHighScore();
        //		energyBar.SetParent (posEnergyBar);
        //		energyBar.localPosition = new Vector3 (0, 0, 0);
        //stop sound
        if (SoundSystem.ins != null)
        {
            SoundSystem.ins.stop();
            //play sound game over
            SoundSystem.ins.playSoundGameOver();
            SoundSystem.ins.play_music_back();
        }
        // 关卡失败：结算界面弹出的动画播完后再请求插屏，避免盖住面板
        AdManager.TryShowInterstitial("关卡失败");
    }

    public void showResult(int star, int score, int level, bool isVictory)
    {
        PanelFx.Show(this, transform as RectTransform, Container, "showpause");

        if (star > 0 && level + 2 > PlayerPrefs.GetInt(StringUtils.level_lock))
            PlayerPrefs.SetInt(StringUtils.level_lock, level + 2);

        if (GameStatic.map != null) GameStatic.map.changeState(Map.MapState.result);
        if (GameStatic.timeBar != null) GameStatic.timeBar.pause();
        //transform.Find ("BackBlack").gameObject.SetActive (true);
        SetStars(false, false, false);

        if (star >= 1) SetStars(true, star >= 2, star >= 3);

        Save.saveScore(score, star, level);
        if (txtTime != null) txtTime.text = "分数：" + score;
        if (txtLevel != null) txtLevel.text = "关卡：" + level;
        if (txtBest != null) txtBest.text = "最高分：" + Save.getHighScore();
        //stop soundback
        if (SoundSystem.ins != null)
        {
            SoundSystem.ins.stop();
            //play sound win
            SoundSystem.ins.playSoundGameWin();
            SoundSystem.ins.play_music_back();
        }
        //
        if (btnNext != null)
            btnNext.SetActive(GameStatic.currentLevel != GameStatic.maxLevel);

        // 通关结算：和失败一样记一次插屏机会，真正弹不弹由频控决定
        AdManager.TryShowInterstitial("关卡成功");
    }

    public void hideResult()
    {
        PanelFx.Hide(this, transform as RectTransform, Container, "hidepause");

        SetStars(false, false, false);
        if (starBar != null)
        {
            Animator starAnim = starBar.GetComponent<Animator>();
            if (starAnim != null) starAnim.SetTrigger("Reset");
        }
        GameStatic.ShowAds();
    }

    void hideParent()
    {
        if (transform.parent != null)
            transform.parent.gameObject.SetActive(false);
        else
            gameObject.SetActive(false);
    }
}
