using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TTSDK;
using TTSDK.UNBridgeLib.LitJson;

public class cebian : MonoBehaviour
{
    //前往按钮
    public Button btn_Go;

    [Tooltip("关闭按钮节点名（预制体 cebianPanel 里叫 close）")]
    public string closeNodeName = "close";


    private void Start()
    {
        //检查是否支持侧边栏功能
        //CheckSideBarSupport();
        btn_Go.onClick.AddListener(NavigateToSideBar);
        EnsureCloseButton();
    }

    /// <summary>
    /// 运行期兜底：Main 场景把预制体里的 close 节点覆盖成了 m_IsActive=0（点了看不见也没法点），
    /// 这里把它找回来点亮并补上关闭逻辑，避免玩家打开面板后只能点「前往侧边栏」。
    /// </summary>
    private void EnsureCloseButton()
    {
        Transform target = null;
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
        {
            if (t.name == closeNodeName)
            {
                target = t;
                break;
            }
        }

        if (target == null)
        {
            Debug.LogWarning("[侧边栏] 没找到关闭按钮节点：" + closeNodeName);
            return;
        }

        if (!target.gameObject.activeSelf)
        {
            target.gameObject.SetActive(true);
            Debug.Log("[侧边栏] close 节点原本是隐藏的，已由代码打开");
        }

        Button closeBtn = target.GetComponent<Button>();
        if (closeBtn != null)
        {
            closeBtn.onClick.AddListener(ClosePanel);
        }
        else
        {
            Debug.LogWarning("[侧边栏] close 节点上没有 Button 组件，点击不会有反应");
        }
    }

    /// <summary>
    /// 关闭侧边栏面板
    /// </summary>
    public void ClosePanel()
    {
        gameObject.SetActive(false);
    }

    /// <summary>
    /// 跳转到侧边栏
    /// </summary>
    public void NavigateToSideBar()
    {
        try
        {
            var data = new JsonData
            {
                ["scene"] = "sidebar",
            };
            TT.NavigateToScene(data, () =>
            {
                Debug.Log("navigate to scene success");
            }, () =>
            {
                Debug.Log("navigate to scene complete");
            }, (errCode, errMsg) =>
            {
                Debug.Log($"navigate to scene error, errCode:{errCode}, errMsg:{errMsg}");
            });
        }
        catch (System.Exception e)
        {
            Debug.LogError("跳转到侧边栏异常: " + e.Message);
        }
    }
}
