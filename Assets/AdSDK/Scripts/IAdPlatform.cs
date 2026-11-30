using System;

public abstract class IAdPlatform
{
    /* 调起侧边栏 */
    public abstract void NavigateToScene(Action onSuccess, Action<string> onFail);

    /* 激励视频广告 */
    public abstract void ShowRewardedVideoAd(string adId, Action onSuccess, Action<string> onFail);

    /* 插屏广告：返回 true 表示广告真的展示出来了（未加载/被限流时返回 false），
       onClose 在广告被关闭时回调，用来恢复被暂停的游戏 */
    public abstract bool ShowInterstitialAd(string adId, Action onClose = null);

    /** 游戏分享 */
    public abstract void ShareGame(Action<bool> callBack);
}