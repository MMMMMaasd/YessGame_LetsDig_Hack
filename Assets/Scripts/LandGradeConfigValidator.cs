using UnityEngine;

public class LandGradeConfigValidator : MonoBehaviour
{
    [Header("测试设置")]
    public bool runValidationOnStart = true;
    public bool logDetailedInfo = true;
    
    void Start()
    {
        if (runValidationOnStart)
        {
            Invoke("ValidateLandGradeConfigs", 1f); // 延迟1秒确保所有管理器都已初始化
        }
    }
    
    [ContextMenu("验证地块等级配置")]
    public void ValidateLandGradeConfigs()
    {
        Debug.Log("=== 开始验证地块等级配置 ===");
        
        if (GameConfigManager.Instance == null)
        {
            Debug.LogError("❌ GameConfigManager未找到！");
            return;
        }
        
        var config = GameConfigManager.Instance.gameConfig;
        if (config == null)
        {
            Debug.LogError("❌ GameConfig未找到！");
            return;
        }
        
        bool allValid = true;
        string[] landIDs = { "land_D", "land_C", "land_B", "land_A", "land_S", "land_SSS" };
        
        foreach (var landID in landIDs)
        {
            if (!ValidateSingleGrade(config, landID))
            {
                allValid = false;
            }
        }
        
        if (allValid)
        {
            Debug.Log("✅ 所有地块等级配置验证通过！");
        }
        else
        {
            Debug.LogError("❌ 部分地块等级配置验证失败！");
        }
        
        Debug.Log("=== 验证完成 ===");
    }
    
    private bool ValidateSingleGrade(GameConfig config, string landID)
    {
        var landConfig = config.GetLandGradeConfig(landID);
        if (landConfig == null)
        {
            Debug.LogError($"❌ {landID}地块配置未找到！");
            return false;
        }
        
        bool isValid = true;
        
        // 验证默认尺寸
        var (expectedRows, expectedCols) = config.GetDefaultLandSize(landID);
        if (landConfig.rows != expectedRows || landConfig.cols != expectedCols)
        {
            Debug.LogError($"❌ {landID}地块尺寸不匹配！期望: {expectedRows}x{expectedCols}, 实际: {landConfig.rows}x{landConfig.cols}");
            isValid = false;
        }
        else if (logDetailedInfo)
        {
            Debug.Log($"✅ {landID}地块尺寸正确: {landConfig.rows}x{landConfig.cols}");
        }
        
        // 验证自定义布局
        if (landConfig.useCustomLayout)
        {
            var customLayout = landConfig.GetCustomLayout();
            if (customLayout == null)
            {
                Debug.LogError($"❌ {landID}地块自定义布局为空！");
                isValid = false;
            }
            else
            {
                int expectedLayers = config.GetDefaultLayers(landID);
                bool layoutValid = true;
                
                // 检查所有格子是否都是默认层数
                for (int x = 0; x < customLayout.GetLength(0); x++)
                {
                    for (int y = 0; y < customLayout.GetLength(1); y++)
                    {
                        if (customLayout[x, y] != expectedLayers)
                        {
                            Debug.LogWarning($"⚠️ {landID}地块位置({x},{y})的挖掘层数不是默认值！期望: {expectedLayers}, 实际: {customLayout[x, y]}");
                            layoutValid = false;
                        }
                    }
                }
                
                if (layoutValid && logDetailedInfo)
                {
                    Debug.Log($"✅ {landID}地块自定义布局正确: {customLayout.GetLength(0)}x{customLayout.GetLength(1)}, 每格子{expectedLayers}层");
                }
            }
        }
        else
        {
            // 测试默认布局生成
            var defaultLayout = TreasureLand.GenerateGridLayout(landID);
            int expectedLayers = config.GetDefaultLayers(landID);
            
            if (defaultLayout.GetLength(0) != expectedCols || defaultLayout.GetLength(1) != expectedRows)
            {
                Debug.LogError($"❌ {landID}地块默认布局尺寸不匹配！期望: {expectedCols}x{expectedRows}, 实际: {defaultLayout.GetLength(0)}x{defaultLayout.GetLength(1)}");
                isValid = false;
            }
            else if (logDetailedInfo)
            {
                Debug.Log($"✅ {landID}地块默认布局正确: {defaultLayout.GetLength(0)}x{defaultLayout.GetLength(1)}, 每格子{expectedLayers}层");
            }
        }
        
        return isValid;
    }
    
    [ContextMenu("创建所有默认自定义布局")]
    public void CreateAllDefaultCustomLayouts()
    {
        if (GameConfigManager.Instance == null || GameConfigManager.Instance.gameConfig == null)
        {
            Debug.LogError("❌ GameConfigManager或GameConfig未找到！");
            return;
        }
        
        var config = GameConfigManager.Instance.gameConfig;
        string[] landIDs = { "land_D", "land_C", "land_B", "land_A", "land_S", "land_SSS" };
        
        Debug.Log("=== 创建所有默认自定义布局 ===");
        
        foreach (var landID in landIDs)
        {
            config.CreateDefaultCustomLayout(landID);
            Debug.Log($"✅ 已为{landID}地块创建默认自定义布局");
        }
        
        Debug.Log("=== 创建完成 ===");
    }
    
    [ContextMenu("测试布局生成")]
    public void TestLayoutGeneration()
    {
        Debug.Log("=== 测试布局生成 ===");
        
        string[] landIDs = { "land_D", "land_C", "land_B", "land_A", "land_S", "land_SSS" };
        
        foreach (var landID in landIDs)
        {
            var layout = TreasureLand.GenerateGridLayout(landID);
            Debug.Log($"{landID}地块布局: {layout.GetLength(0)}x{layout.GetLength(1)}");
            
            // 显示前3x3的格子值
            string sample = "";
            for (int x = 0; x < Mathf.Min(3, layout.GetLength(0)); x++)
            {
                for (int y = 0; y < Mathf.Min(3, layout.GetLength(1)); y++)
                {
                    sample += layout[x, y] + " ";
                }
            }
            Debug.Log($"  示例格子值: {sample}");
        }
        
        Debug.Log("=== 测试完成 ===");
    }
} 