using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 弹窗显示/隐藏的统一兜底。
///
/// 这个工程里的弹窗清一色是「激活父节点 + Animator.Play("showpause")」：
/// showpause 的关键帧把面板从屏幕外 (y=-507) 移到 y=-64，也就是说
/// **面板能不能看见，全靠这段动画播出来**。而对象刚被 SetActive(true) 的同一帧，
/// Animator 有可能还没初始化完，Play 直接不生效；另外 PauseBar.controller 里挂着
/// 无条件的 AnyState 过渡，动画中途被打断也会让面板停在屏幕外。
/// 这两种情况的表现都一样：屏幕上只剩一层半透明黑底，面板不见了 —— 也就是「点了没界面」。
///
/// 这里的做法：
/// 1. 第一次显示时记下面板自己的位置，当作「正确位置」；
/// 2. 每次显示先无条件复位到这个位置，再播动画（动画只当动效，不再承担正确性）；
/// 3. 动画播完再校验一次，位置不对就强制拉回来。
/// </summary>
public static class PanelFx
{
    // 面板 -> 显示时应处的位置。key 用 instanceID，场景重建后旧条目自然失效。
    static readonly Dictionary<int, Vector2> shownPos = new Dictionary<int, Vector2>();

    /// <summary>取面板「显示时」应该待的位置；第一次调用时以当前位置为准。</summary>
    public static Vector2 ShownPosition(RectTransform panel)
    {
        if (panel == null)
            return Vector2.zero;

        int id = panel.GetInstanceID();
        Vector2 p;
        if (!shownPos.TryGetValue(id, out p))
        {
            p = panel.anchoredPosition;
            shownPos[id] = p;
        }
        return p;
    }

    /// <summary>
    /// 打开面板：激活容器（一般是父节点）和面板自身，并复位到正确位置。
    /// container 传 null 时只激活面板自身。
    /// </summary>
    public static void Reveal(RectTransform panel, GameObject container)
    {
        if (container != null && !container.activeSelf)
            container.SetActive(true);

        if (panel == null)
            return;

        if (!panel.gameObject.activeSelf)
            panel.gameObject.SetActive(true);

        Vector2 target = ShownPosition(panel);
        if ((panel.anchoredPosition - target).sqrMagnitude > 0.01f)
            panel.anchoredPosition = target;
    }

    /// <summary>
    /// 安全播动画：没有 Animator、没有控制器、状态名写错都只警告不抛异常。
    /// 返回是否真的下发了播放指令。
    /// </summary>
    public static bool Play(GameObject go, string state)
    {
        if (go == null || string.IsNullOrEmpty(state))
            return false;

        Animator anim = go.GetComponent<Animator>();
        if (anim == null)
        {
            Debug.LogWarning("[PanelFx] " + go.name + " 没有 Animator，跳过动画 " + state);
            return false;
        }
        if (anim.runtimeAnimatorController == null)
        {
            Debug.LogWarning("[PanelFx] " + go.name + " 的 Animator 没有控制器，跳过动画 " + state);
            return false;
        }
        if (!anim.isActiveAndEnabled)
        {
            Debug.LogWarning("[PanelFx] " + go.name + " 的 Animator 未启用，跳过动画 " + state);
            return false;
        }

        try
        {
            anim.Play(state, 0, 0f);
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("[PanelFx] " + go.name + " 播放 " + state + " 失败：" + e.Message);
            return false;
        }
    }

    /// <summary>
    /// 打开面板 + 播 show 动画 + 延时校验位置。
    /// owner 用来起协程，一般是面板上的脚本（它一定是激活的）。
    /// </summary>
    public static void Show(MonoBehaviour owner, RectTransform panel, GameObject container, string state, float verifyDelay)
    {
        // 先取消上一次隐藏挂起的延时，否则「关了立刻再开」会被上一轮的延时关掉
        if (owner != null)
            owner.CancelInvoke();

        Reveal(panel, container);

        if (panel != null)
            Play(panel.gameObject, state);

        if (owner != null && owner.isActiveAndEnabled && panel != null)
        {
            Vector2 target = ShownPosition(panel);
            owner.StartCoroutine(VerifyPosition(panel, target, state, verifyDelay));
        }
    }

    public static void Show(MonoBehaviour owner, RectTransform panel, GameObject container, string state)
    {
        Show(owner, panel, container, state, 0.5f);
    }

    /// <summary>
    /// 关闭面板：播 hide 动画，delay 秒后关掉容器。
    /// 用协程而不是 Invoke，避免「对象被关掉 → Invoke 被取消 → 容器永远不关」。
    /// </summary>
    public static void Hide(MonoBehaviour owner, RectTransform panel, GameObject container, string state, float delay)
    {
        if (owner != null)
            owner.CancelInvoke();

        if (panel != null)
            Play(panel.gameObject, state);

        if (owner != null && owner.isActiveAndEnabled)
            owner.StartCoroutine(DeactivateLater(container, delay));
        else if (container != null)
            container.SetActive(false);
    }

    public static void Hide(MonoBehaviour owner, RectTransform panel, GameObject container, string state)
    {
        Hide(owner, panel, container, state, 0.2f);
    }

    static IEnumerator VerifyPosition(RectTransform panel, Vector2 target, string state, float delay)
    {
        yield return new WaitForSecondsRealtime(delay);

        if (panel == null || !panel.gameObject.activeInHierarchy)
            yield break;

        if ((panel.anchoredPosition - target).sqrMagnitude <= 1f)
            yield break;

        Debug.LogWarning("[PanelFx] " + panel.name + " 动画结束后位置不对（" + panel.anchoredPosition.y
                         + "），强制复位到 " + target.y);

        // 先把动画状态推到最后一帧：否则 Animator 每帧都会重新写位置，手工赋值会被覆盖
        Animator anim = panel.GetComponent<Animator>();
        if (anim != null && anim.runtimeAnimatorController != null && anim.isActiveAndEnabled)
        {
            try { anim.Play(state, 0, 1f); }
            catch (System.Exception) { }
        }

        panel.anchoredPosition = target;
    }

    static IEnumerator DeactivateLater(GameObject container, float delay)
    {
        if (delay > 0f)
            yield return new WaitForSecondsRealtime(delay);

        if (container != null)
            container.SetActive(false);
    }
}
