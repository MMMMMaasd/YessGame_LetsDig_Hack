using UnityEngine;
using UnityEditor;
using ItemSystem;

/// <summary>
/// 快速添加润灵浆和淬灵髓液工具
/// </summary>
public class QuickAddHeartEssence : EditorWindow
{
    [MenuItem("Tools/快速工具/🔥 添加1000润灵浆（价值等级升级用）")]
    public static void AddSpiritEssenceQuick()
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("错误", "请在Play Mode下运行！", "确定");
            return;
        }

        if (ItemManager.Instance == null)
        {
            EditorUtility.DisplayDialog("错误", "ItemManager未初始化！", "确定");
            return;
        }

        Debug.Log("========== 开始添加润灵浆 ==========");
        
        int amount = 1000;
        
        // 添加润灵浆（ID:43，用于价值等级升级）
        ItemManager.Instance.AddItem(43, amount);
        Debug.Log($"✅ 添加: 润灵浆 (ID:43) x{amount}");

        // 验证
        int total = ItemManager.Instance.GetItemAmount(43);

        string message = $"✅ 润灵浆添加完成！\n\n" +
                        $"润灵浆（价值等级升级用）: {total}";

        Debug.Log("========== 添加完成 ==========");
        Debug.Log(message);
        
        EditorUtility.DisplayDialog("成功", message, "太棒了！");
    }
    
    [MenuItem("Tools/快速工具/🔥 添加1000淬灵髓液（品质提升用）")]
    public static void AddQualityEssenceQuick()
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("错误", "请在Play Mode下运行！", "确定");
            return;
        }

        if (ItemManager.Instance == null)
        {
            EditorUtility.DisplayDialog("错误", "ItemManager未初始化！", "确定");
            return;
        }

        Debug.Log("========== 开始添加淬灵髓液 ==========");
        
        // 添加4种淬灵髓液（用于品质提升）
        int amount = 1000;
        
        ItemManager.Instance.AddItem(13, amount); // 下品淬灵髓液
        Debug.Log($"✅ 添加: 下品淬灵髓液 (ID:13) x{amount}");
        
        ItemManager.Instance.AddItem(15, amount); // 中品淬灵髓液
        Debug.Log($"✅ 添加: 中品淬灵髓液 (ID:15) x{amount}");
        
        ItemManager.Instance.AddItem(16, amount); // 上品淬灵髓液
        Debug.Log($"✅ 添加: 上品淬灵髓液 (ID:16) x{amount}");
        
        ItemManager.Instance.AddItem(17, amount); // 极品淬灵髓液
        Debug.Log($"✅ 添加: 极品淬灵髓液 (ID:17) x{amount}");

        // 验证
        int total13 = ItemManager.Instance.GetItemAmount(13);
        int total15 = ItemManager.Instance.GetItemAmount(15);
        int total16 = ItemManager.Instance.GetItemAmount(16);
        int total17 = ItemManager.Instance.GetItemAmount(17);

        string message = $"✅ 淬灵髓液添加完成！\n\n" +
                        $"下品淬灵髓液: {total13}\n" +
                        $"中品淬灵髓液: {total15}\n" +
                        $"上品淬灵髓液: {total16}\n" +
                        $"极品淬灵髓液: {total17}";

        Debug.Log("========== 添加完成 ==========");
        Debug.Log(message);
        
        EditorUtility.DisplayDialog("成功", message, "太棒了！");
    }
}
