using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 运行时检查场景里按钮的点击连线。
///
/// Unity 里常见的一种「死按钮」：Inspector 上看着连了方法，但目标对象被删过，
/// 序列化成 m_Target: {fileID: 0}，点下去什么都不发生（GamePlay 的钻石/体力加号就是这样）。
/// 进场景时统一扫一遍：把坏的连线打到 Console，能认出来的（加号 → 商店）直接补上运行时监听。
/// </summary>
public static class UiBindFix
{
    static readonly string[] StoreEntryNames = { "RubyInfo", "EnergyInfo", "BuyMore", "btnAddcoin", "btnAddCoin" };

    public static void Run(string sceneTag)
    {
        Button[] all = Resources.FindObjectsOfTypeAll<Button>();
        StringBuilder sb = new StringBuilder();
        int broken = 0, fixedCount = 0;

        for (int i = 0; i < all.Length; i++)
        {
            Button btn = all[i];
            if (btn == null || !btn.gameObject.scene.IsValid())
                continue;

            int calls = btn.onClick.GetPersistentEventCount();
            if (calls == 0)
                continue;   // 纯代码绑定的按钮，不算坏

            bool isBroken = false;
            for (int k = 0; k < calls; k++)
            {
                if (btn.onClick.GetPersistentTarget(k) == null)
                {
                    isBroken = true;
                    break;
                }
            }
            if (!isBroken)
                continue;

            broken++;
            string path = PathOf(btn.transform);
            sb.Append("\n  · ").Append(path);

            if (IsStoreEntry(btn.gameObject.name))
            {
                btn.onClick.AddListener(delegate { GameStatic.openStorePanel(); });
                fixedCount++;
                sb.Append("  → 已补绑「打开商店」");
            }
        }

        if (broken > 0)
        {
            Debug.LogWarning("[UI检查] " + sceneTag + " 有 " + broken + " 个按钮的点击目标为空，其中 "
                             + fixedCount + " 个已自动修复：" + sb);
        }
        else
        {
            Debug.Log("[UI检查] " + sceneTag + " 按钮连线正常");
        }
    }

    static bool IsStoreEntry(string name)
    {
        for (int i = 0; i < StoreEntryNames.Length; i++)
        {
            if (name == StoreEntryNames[i])
                return true;
        }
        return false;
    }

    static string PathOf(Transform t)
    {
        if (t == null) return "<null>";
        string p = t.name;
        int guard = 0;
        while (t.parent != null && guard++ < 8)
        {
            t = t.parent;
            p = t.name + "/" + p;
        }
        return p;
    }
}
