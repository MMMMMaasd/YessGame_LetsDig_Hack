using UnityEngine;
using ConfigSystem;

/// <summary>
/// 快速CSV测试脚本 - 验证CSV修改是否立即生效
/// </summary>
public class QuickCSVTest : MonoBehaviour
{
    [ContextMenu("验证当前CSV金币值")]
    public void VerifyCurrentCSVValue()
    {
        Debug.Log("=== 验证当前CSV金币值 ===");
        
        if (ConfigManager.Instance != null && ConfigManager.Instance.IsLoaded)
        {
            var goldConfig = ConfigManager.Instance.GetResourceConfig(1);
            if (goldConfig != null)
            {
                Debug.Log($"✅ 当前CSV金币InitialValue: {goldConfig.InitialValue:N0}");
                Debug.Log($"应该是: 500,000,000 (5亿)");
                
                if (goldConfig.InitialValue == 500000000)
                {
                    Debug.Log("✅ CSV修改成功！");
                }
                else
                {
                    Debug.LogWarning($"⚠️ CSV值不符合预期: {goldConfig.InitialValue:N0}");
                }
            }
        }
        else
        {
            Debug.LogError("❌ ConfigSystem未加载");
        }
    }
    
    [ContextMenu("创建新玩家验证金币")]
    public void CreateNewPlayerToVerify()
    {
        Debug.Log("=== 创建新玩家验证金币 ===");
        
        // 创建测试PlayerData
        var testPlayer = new PlayerData();
        Debug.Log($"构造函数后金币: {testPlayer.Gold:N0}");
        
        // 调用CSV初始化
        testPlayer.InitializeWithConfig();
        Debug.Log($"InitializeWithConfig后金币: {testPlayer.Gold:N0}");
        
        if (testPlayer.Gold == 500000000)
        {
            Debug.Log("✅ 新玩家金币正确！使用了CSV的5亿金币");
        }
        else
        {
            Debug.LogError($"❌ 新玩家金币错误！期望5亿，实际{testPlayer.Gold:N0}");
        }
    }
    
    [ContextMenu("模拟策划修改流程")]
    public void SimulatePlannerWorkflow()
    {
        Debug.Log("=== 模拟策划修改流程 ===");
        Debug.Log("策划想要修改新玩家初始金币为3亿，流程如下：");
        Debug.Log("");
        Debug.Log("1️⃣ 策划打开: ConfigTables/Resource.csv");
        Debug.Log("2️⃣ 找到第2行金币配置:");
        Debug.Log("   1,Gold,金币,游戏内基础货币,999999999,500000000,Icons/gold,Currency");
        Debug.Log("3️⃣ 修改InitialValue: 500000000 → 300000000");
        Debug.Log("4️⃣ 保存文件");
        Debug.Log("5️⃣ 运行导表脚本: Tools/export_config.sh");
        Debug.Log("6️⃣ Unity中重新加载配置（可选）");
        Debug.Log("7️⃣ 创建新玩家 → 初始金币变为3亿！");
        Debug.Log("");
        Debug.Log("✨ 整个过程不需要程序员参与！");
        Debug.Log("✨ 老玩家的金币数量完全不受影响！");
        Debug.Log("✨ 策划可以随时调整，立即生效！");
    }
}
