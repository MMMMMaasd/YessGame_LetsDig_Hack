using UnityEngine;

public class SimpleLandConfigTest : MonoBehaviour
{
    private void Start()
    {
        // 延迟执行测试
        Invoke("TestLandConfigs", 1f);
    }
    
    private void TestLandConfigs()
    {
        Debug.Log("=== 简单地块配置测试 ===");
        
        // 测试1：检查管理器是否存在
        if (LandConfigManager.Instance == null)
        {
            Debug.LogError("❌ LandConfigManager不存在！");
        }
        else
        {
            Debug.Log("✅ LandConfigManager存在");
            Debug.Log($"已加载的地块配置数量: {LandConfigManager.Instance.loadedLandConfigs.Count}");
        }
        
        if (GameConfigManager.Instance == null)
        {
            Debug.LogError("❌ GameConfigManager不存在！");
        }
        else
        {
            Debug.Log("✅ GameConfigManager存在");
            if (GameConfigManager.Instance.gameConfig != null)
            {
                Debug.Log($"GameConfig中的地块配置数量: {GameConfigManager.Instance.gameConfig.landGradeConfigs.Count}");
            }
            else
            {
                Debug.LogError("❌ GameConfig为空！");
            }
        }
        
        if (DigManager.Instance == null)
        {
            Debug.LogError("❌ DigManager不存在！");
        }
        else
        {
            Debug.Log("✅ DigManager存在");
            Debug.Log($"当前地块类型: {DigManager.Instance.CurrentLandGradeID}");
        }
        
        // 测试2：尝试生成网格
        string testLandID = "land_001";
        var gridLayout = TreasureLand.GenerateGridLayout(testLandID);
        if (gridLayout != null)
        {
            Debug.Log($"✅ 成功生成网格: {testLandID} - {gridLayout.GetLength(0)}x{gridLayout.GetLength(1)}");
        }
        else
        {
            Debug.LogError($"❌ 生成网格失败: {testLandID}");
        }
        
        Debug.Log("=== 测试完成 ===");
    }
    
    [ContextMenu("手动测试")]
    public void ManualTest()
    {
        TestLandConfigs();
    }
}









