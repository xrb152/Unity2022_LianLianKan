using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using TTSDK;
#endif

// 广告平台枚举
public enum AdPlatformType
{
    [InspectorName("抖音小游戏")]
    TickTok,
    [InspectorName("TopOn聚合")]
    TopOn,
    [InspectorName("微信小游戏")]
    WebChat,
}


/// <summary>
/// 广告管理
/// </summary>
public class AdManager : MonoBehaviour
{
   // public GameObject aaa;

    private static AdManager instance;

    /// <summary>
    /// 全局唯一实例。
    /// 这里用属性而不是裸静态字段：初始场景 Loadscreen 是「additive 加载 Master → 再卸载自己」的流程，
    /// 一旦静态字段指向的物体被场景卸载销毁，属性会自动重新找一个，避免 Instance 悄悄变成 null。
    /// </summary>
    public static AdManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<AdManager>();
            }

            return instance;
        }
    }

    [Header("平台")]
    public AdPlatformType adPlatformType = AdPlatformType.TickTok;
    [Header("小游戏ID")]
    public string AppId = "tt356d43d0ab278cec07";
    [Header("激励视频广告位")]
    public List<string> videoAdIdList = new() { "cehffkckg1542ftqto" };
    [Header("插屏广告位")]
    public List<string> interAdIdList = new() { "587ja3f61hc47bg9mj" };

    [Header("插屏广告策略")]
    [Tooltip("两次插屏之间的最小间隔（秒）。抖音本身要求 ≥30s，这里更保守一些")]
    public float interMinInterval = 45f;
    [Tooltip("累计多少次触发机会才真正弹一次。触发点：关卡成功、关卡失败、打开设置、重开/下一关")]
    public int interTriggerGap = 3;
    [Tooltip("触发后延时多久再展示，避开结算/弹窗动画")]
    public float interDelay = 0.8f;
    [Tooltip("同一瞬间的多次触发（比如结算后马上点下一关）只算一次机会")]
    public float interMergeWindow = 1.5f;

    private IAdPlatform platFormIns = null;
    private float lastAdClickTime;

    // 插屏频控状态
    private int interTriggerCount;
    private float lastInterShowRealtime = -9999f;
    private float lastTriggerRealtime = -9999f;
    private Coroutine interPending;
    private bool adPausedGame;
    private float adSavedTimeScale = 1f;
    private float adPauseDeadline;

     void Awake()
    {
        if (instance != null && instance != this)
        {
            // 已经有一个实例了（通常是初始场景里的那个），本场景内的重复实例直接销毁，
            // 避免广告平台被初始化两次。
            // 先 enabled=false：Destroy 是延迟到帧末执行的，不禁用的话本帧 Start() 仍会跑，
            // 会把 TT.InitSDK 和广告平台再初始化一遍。
            enabled = false;
            Destroy(gameObject);
            return;
        }

        instance = this;

        // 关键：LoadscreenScene 用 LoadSceneAsync(1, Additive) 加载 Master，随后 UnloadSceneAsync(0)
        // 卸载初始场景。AdManager 如果留在初始场景里，会跟着一起被销毁，静态 Instance 变成
        // 「已销毁对象」（Unity 里 == null 为 true），点广告时就报「场景里没有 AdManager」。
        // 所以这里把它移到根节点并设为跨场景常驻。
        if (transform.parent != null)
        {
            transform.SetParent(null, true);
        }

        if (transform.root == transform)
        {
            DontDestroyOnLoad(gameObject);
            Debug.Log("[广告] AdManager 已设为跨场景常驻");
        }
        else
        {
            Debug.LogWarning("[广告] AdManager 不在根节点，无法跨场景常驻，切换场景后广告可能失效");
        }
    }

    private void Start()
    {
        // 抖音小游戏 SDK 初始化（WebGL 真机环境；编辑器下 TTSDK 为 mock，不需要初始化）
        InitTTSdk();

        if (this.AppId == "")
        {
            Debug.LogWarning("请填写APPID");
        }
        
        if (this.videoAdIdList == null || this.videoAdIdList.Count == 0)
        {
            Debug.LogWarning("视频广告位ID列表为空, 将使用默认广告位");
        }

        if (this.interAdIdList == null || this.interAdIdList.Count == 0)
        {
            Debug.LogWarning("插屏广告位ID列表为空, 将使用默认广告位");
        }

        switch (adPlatformType)
        {
            case AdPlatformType.TickTok:
                platFormIns = new TikTokPlatform(this.AppId, this.GetRandVideoAdId(), this.GetRandScreenAdId());

                break;
            case AdPlatformType.TopOn:
                Debug.LogWarning("TopOn广告平台尚未实现");
                break;
        }
        
        // 添加广告平台初始化检查
        if (this.platFormIns == null)
        {
            Debug.LogError($"未初始化广告平台：{this.adPlatformType}");
        }
        else
        {
            Debug.Log($"[广告] 平台已就绪：抖音小游戏，激励视频={this.GetRandVideoAdId()}，插屏={this.GetRandScreenAdId()}");
        }
        
        this.lastAdClickTime = Time.time;
    }

    private void InitTTSdk()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            // OnTTContainerInitCallback 的签名是 void Invoke(int code, ContainerEnv env)
            TT.InitSDK((code, env) =>
            {
                if (code == 0)
                {
                    Debug.Log("[抖音SDK] 初始化完成");
                }
                else
                {
                    // 1 = SDK 版本不支持，2 = 引擎版本不支持
                    Debug.LogWarning($"[抖音SDK] 初始化失败，错误码 {code}");
                }
            });
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[抖音SDK] 初始化异常（不影响广告接口调用）：{e.Message}");
        }
#endif
    }


    private void Update()
    {
        // 兜底：插屏的关闭回调万一没回来（SDK 异常/用户强杀广告页），
        // 不能让游戏一直停在 Time.timeScale = 0。
        if (this.adPausedGame && Time.realtimeSinceStartup > this.adPauseDeadline)
        {
            Debug.LogWarning("[广告] 插屏关闭回调超时，强制恢复游戏");
            this.RestoreGameAfterAd();
        }
    }

    /// <summary>
    /// 播放插屏广告（强制展示，不走频控）。
    /// 保留给旧的 DelayShowInterAd 之类「已经自己控制好时机」的调用方；
    /// 游戏流程里请用 <see cref="RequestInterstitial"/> / <see cref="TryShowInterstitial"/>。
    /// </summary>
    public void ShowInterstitialAd()
    {
        if (this.platFormIns == null)
        {
            Debug.LogWarning("[广告] 广告平台未就绪，跳过插屏");
            return;
        }

        bool shown = this.platFormIns.ShowInterstitialAd(this.GetRandScreenAdId(), this.RestoreGameAfterAd);
        if (shown)
        {
            this.lastInterShowRealtime = Time.realtimeSinceStartup;
            this.PauseGameForAd();
        }
    }

    /// <summary>
    /// 游戏流程里的统一插屏入口（静态便捷版，场景里没挂 AdManager 时安全跳过）。
    /// </summary>
    /// <param name="scene">触发点名称，只用于日志排查</param>
    public static void TryShowInterstitial(string scene)
    {
        AdManager ad = Instance;
        if (ad == null)
        {
            Debug.Log($"[广告] 场景里没有 AdManager，跳过插屏（触发点：{scene}）");
            return;
        }

        ad.RequestInterstitial(scene);
    }

    /// <summary>
    /// 记一次插屏触发机会，满足频控才真正展示。
    /// 规则：距上次展示 ≥ interMinInterval，且累计 interTriggerGap 次机会才弹一次；
    /// 真正弹出来才清零，避免「预加载没好」白白消耗机会。
    /// </summary>
    public void RequestInterstitial(string scene)
    {
        if (this.platFormIns == null)
        {
            Debug.Log($"[广告] 广告平台未就绪，跳过插屏（触发点：{scene}）");
            return;
        }

        // 买了去广告的玩家不弹
        if (!Save.canShowAds())
        {
            Debug.Log($"[广告] 当前处于去广告状态，跳过插屏（触发点：{scene}）");
            return;
        }

        // 已有一次等待展示，不再重复排队
        if (this.interPending != null)
        {
            Debug.Log($"[广告] 已有待展示的插屏，忽略本次触发（触发点：{scene}）");
            return;
        }

        float now = Time.realtimeSinceStartup;

        // 同一次点击链上的多次调用（结算 + 紧接着的下一关）合并成一次机会
        if (now - this.lastTriggerRealtime < this.interMergeWindow)
        {
            Debug.Log($"[广告] 与上次触发间隔过短，合并为一次机会（触发点：{scene}）");
            return;
        }

        if (now - this.lastInterShowRealtime < this.interMinInterval)
        {
            float remain = this.interMinInterval - (now - this.lastInterShowRealtime);
            Debug.Log($"[广告] 插屏冷却中，还需 {remain:F0}s，本次不出（触发点：{scene}）");
            return;
        }

        this.lastTriggerRealtime = now;
        this.interTriggerCount++;

        if (this.interTriggerCount < this.interTriggerGap)
        {
            Debug.Log($"[广告] 插屏机会 {this.interTriggerCount}/{this.interTriggerGap}（触发点：{scene}）");
            return;
        }

        this.interPending = StartCoroutine(this.ShowInterstitialDelayed(scene));
    }

    private IEnumerator ShowInterstitialDelayed(string scene)
    {
        if (this.interDelay > 0f)
        {
            yield return new WaitForSecondsRealtime(this.interDelay);
        }

        bool shown = false;
        try
        {
            shown = this.platFormIns != null &&
                    this.platFormIns.ShowInterstitialAd(this.GetRandScreenAdId(), this.RestoreGameAfterAd);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[广告] 展示插屏异常：{e.Message}");
        }

        if (shown)
        {
            this.lastInterShowRealtime = Time.realtimeSinceStartup;
            this.interTriggerCount = 0;
            this.PauseGameForAd();
            Debug.Log($"[广告] 插屏已展示（触发点：{scene}）");
        }
        else
        {
            Debug.Log($"[广告] 插屏未就绪，本次不出，机会保留（{this.interTriggerCount}/{this.interTriggerGap}，触发点：{scene}）");
        }

        this.interPending = null;
    }

    /// <summary>插屏是全屏覆盖层，展示期间把游戏时间停住，防止玩家看广告时关卡在跑。</summary>
    private void PauseGameForAd()
    {
        if (this.adPausedGame)
        {
            return;
        }

        this.adSavedTimeScale = Time.timeScale;
        this.adPausedGame = true;
        this.adPauseDeadline = Time.realtimeSinceStartup + 60f;
        Time.timeScale = 0f;
    }

    /// <summary>插屏关闭（或加载失败）后恢复游戏。</summary>
    private void RestoreGameAfterAd()
    {
        if (!this.adPausedGame)
        {
            return;
        }

        this.adPausedGame = false;
        Time.timeScale = this.adSavedTimeScale;
        Debug.Log("[广告] 插屏结束，游戏已恢复");
    }

    /// <summary>
    /// 跳转场景
    /// </summary>
    /// <param name="onSuccess">成功回调</param>
    /// <param name="onFail">失败回调</param>
    public void NavigateToScene(Action onSuccess = null, Action<string> onFail = null)
    {
        if (this.platFormIns == null)
        {
            Debug.LogError("广告平台实例未初始化，无法跳转场景");
            onFail?.Invoke("广告平台实例未初始化");
            return;
        }
        
        try
        {
            this.platFormIns.NavigateToScene(onSuccess, onFail);
        }
        catch (Exception e)
        {
            Debug.LogError($"跳转场景时发生异常：{e.Message}");
            onFail?.Invoke($"跳转场景时发生异常：{e.Message}");
        }
    }
    public void ShareGame(Action<bool> callBack = null)
    {
        this.platFormIns?.ShareGame(callBack);
    }

    /// <summary>
    /// 播放激励视频广告
    /// </summary>
    /// <param name="onSuccess">成功回调</param>
    /// <param name="onFail">失败回调</param>
    public void ShowRewardedVideoAd(Action onSuccess, Action<string> onFail)
    {
        if (!this.CheckTimeLimit())
            return;
        
        if (this.platFormIns == null)
        {
            Debug.LogError("广告平台实例未初始化，无法显示广告");
            onFail?.Invoke("广告平台实例未初始化");
            return;
        }
        
        try
        {
            this.platFormIns.ShowRewardedVideoAd(this.GetRandVideoAdId(), onSuccess, onFail);
        }
        catch (Exception e)
        {
            Debug.LogError($"显示广告时发生异常：{e.Message}");
            onFail?.Invoke($"显示广告时发生异常：{e.Message}");
        }
    }


    // 随机取一个激励视频广告位ID
    private string GetRandVideoAdId()
    {
        if (this.videoAdIdList.Count == 0)
        {
            Debug.LogWarning("videoAdIdList is empty, using default ad id");
            return "cehffkckg1542ftqto"; // 默认广告ID，防止空字符串
        }
        int index = UnityEngine.Random.Range(0, this.videoAdIdList.Count);
        return this.videoAdIdList[index];
    }

    // 随机取一个插屏广告位ID
    private string GetRandScreenAdId()
    {
        if (this.interAdIdList.Count == 0)
        {
            Debug.LogWarning("interAdIdList is empty, using default ad id");
            return "587ja3f61hc47bg9mj"; // 默认广告ID，防止空字符串
        }
        int index = UnityEngine.Random.Range(0, this.interAdIdList.Count);
        return this.interAdIdList[index];
    }

    // 限制 0.5 秒内广告只能触发一次
    private bool CheckTimeLimit()
    {
        if (Time.time - lastAdClickTime < 0.5f)
        {
            Debug.LogWarning("广告点击过于频繁，请稍后再试。");
            return false;
        }
        lastAdClickTime = Time.time;
        return true;
    }
}
