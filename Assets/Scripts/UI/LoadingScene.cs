using UnityEngine;
using System.Collections;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// 场景切换的统一入口。
/// 原实现的坑：先进背景遮罩、再 LoadSceneAsync；一旦目标场景不在 Build Settings 里
/// （LevelSence / OnlineMenu / OnlinePlay 都不在），LoadSceneAsync 返回 null，
/// 遮罩就永远留在屏幕上 —— 玩家看到的就是整屏半透明黑、没有任何界面。
/// 这里改成先校验场景再开遮罩，失败就把遮罩关掉并写日志。
/// </summary>
public class LoadingScene : MonoBehaviour {
	public GameObject background;
	public Text loadingText;
	public Image fill;
	AsyncOperation async;

	public static LoadingScene loadingScreen;
	// Use this for initialization
	void Start () {
		loadingScreen = this;
	}
	
	// Update is called once per frame
	void Update () {
		if (async != null) {
			if (loadingText != null) loadingText.text = "加载中..." + (int)(async.progress*100) + "%";
			if (fill != null) fill.fillAmount = async.progress;
		}
	}

	/// <summary>
	/// 打开遮罩并异步加载场景。场景名非法 / 不在 Build Settings 里时返回 false，且不会留下遮罩。
	/// </summary>
	bool BeginLoad(string sceneName) {
		if (string.IsNullOrEmpty (sceneName)) {
			Debug.LogWarning ("[LoadingScene] 场景名为空，取消加载");
			HideBackground ();
			return false;
		}
		if (!Application.CanStreamedLevelBeLoaded (sceneName)) {
			Debug.LogWarning ("[LoadingScene] 场景 " + sceneName + " 不在 Build Settings 里，取消加载");
			HideBackground ();
			return false;
		}

		if (background != null) background.SetActive (true);

		async = SceneManager.LoadSceneAsync (sceneName);
		if (async == null) {
			Debug.LogWarning ("[LoadingScene] LoadSceneAsync(" + sceneName + ") 返回 null，已撤销加载遮罩");
			HideBackground ();
			return false;
		}
		return true;
	}

	void HideBackground() {
		if (background != null) background.SetActive (false);
		async = null;
	}

	public void loadLevelMode(){
		if (SceneManager.GetActiveScene ().name.Equals (StringUtils.scene_level))
			return;
		int tutorial = Save.getTutorialStatus ();
		if (tutorial == 0) {
			// Save.setTutorial (1);
			Tutorial.TUTORIAL_MODE = 0;
			if (Application.CanStreamedLevelBeLoaded ("Help")) {
				SceneManager.LoadScene ("Help");
			} else {
				Debug.LogWarning ("[LoadingScene] Help 场景不在 Build Settings 里");
			}
		} else {
			BeginLoad (StringUtils.scene_level);
		}
	}

	public void loadOnlineMenu(){
		if (SceneManager.GetActiveScene ().name.Equals (StringUtils.scene_online_menu))
			return;
		#if ( UNITY_IOS )
		CustomDebug.Log("Version app current: " + GameConfig.APP_VERSION);
		if(GSM.CONFIG != null && GSM.CONFIG.GetInt(GSM.app_version_ios) > GameConfig.APP_VERSION){
			UpdateVersionController.ins.show("");
			return;
		}
		#endif
		#if ( UNITY_ANDROID )
		CustomDebug.Log("Version app current: " + GameConfig.APP_VERSION);
		//if(GSM.CONFIG.GetInt(GSM.app_version_android) > GameConfig.APP_VERSION){
		//	UpdateVersionController.ins.show("");
		//	return;
		//}
		#endif
		BeginLoad (StringUtils.scene_online_menu);
	}


	public void loadMain(){
		if (SceneManager.GetActiveScene ().name.Equals (StringUtils.scene_main))
			return;
		BeginLoad (StringUtils.scene_main);
	}

	public void loadOnlineMode(){
		if (SceneManager.GetActiveScene ().name.Equals (StringUtils.scene_play_on))
			return;
		BeginLoad (StringUtils.scene_play_on);
	}

	public void loadLevelGamplayNormal() {
		// ListLevel.CurrentLevel = GameStatic.currentLevel;
		if (!GameStatic.loadNewGameRegular(0)) {
			GameStatic.handleNotEnoughEnergy ();
			return;
		}
		if (SceneManager.GetActiveScene ().name.Equals (StringUtils.scene_play_off))
			return;
		BeginLoad (StringUtils.scene_play_off);
        //GameStatic.mainMenu.hideBannerView();
    }

	public void loadLevelGamplayHard1() {
		if (!GameStatic.loadNewGameRegular(1)) {
			GameStatic.handleNotEnoughEnergy ();
			return;
		}
		if (SceneManager.GetActiveScene ().name.Equals (StringUtils.scene_play_off))
			return;
		BeginLoad (StringUtils.scene_play_off);
		//GameStatic.mainMenu.hideBannerView ();
	}

	public void loadLevelGamplayHard2() {
		if (!GameStatic.loadNewGameRegular(2)) {
			GameStatic.handleNotEnoughEnergy ();
			return;
		}
		if (SceneManager.GetActiveScene ().name.Equals (StringUtils.scene_play_off))
			return;
		BeginLoad (StringUtils.scene_play_off);
		//GameStatic.mainMenu.hideBannerView ();
	}

	public void loadLevelGamplayEvent() {
		GameStatic.loadNewGameEvent();
		if (SceneManager.GetActiveScene ().name.Equals (StringUtils.scene_play_off))
			return;
		BeginLoad (StringUtils.scene_play_off);
		//GameStatic.mainMenu.hideBannerView ();
	}

	public void loadOldGame() {
		GameStatic.loadOldGameRegular();
		if (SceneManager.GetActiveScene ().name.Equals (StringUtils.scene_play_off))
			return;
		BeginLoad (StringUtils.scene_play_off);
		//GameStatic.mainMenu.hideBannerView ();
	}

	public void loadOldGameEvent() {
		GameStatic.loadOldGameEvent();
		if (SceneManager.GetActiveScene ().name.Equals (StringUtils.scene_play_off))
			return;
		BeginLoad (StringUtils.scene_play_off);
		//GameStatic.mainMenu.hideBannerView ();
	}
}
