using UnityEngine;
using System.Collections.Generic;

public class LandConfigTest : MonoBehaviour
{
    [Header("测试设置")]
    public bool runTestOnStart = true;
    public bool showDetailedLogs = true;
    
    private void Start()
    {
        if (runTestOnStart)
        {
            // 延迟一帧确保所有管理器都已初始化
            Invoke("RunLandConfigTest", 0.1f);
        }
    }
    
    [ContextMenu("运行地块配置测试")]
    public void RunLandConfigTest()
    {
        Debug.Log("=== 开始地块配置测试 ===");
        
        // 测试1：检查LandConfigManager
        TestLandConfigManager();
        
        // 测试2：检查GameConfigManager
        TestGameConfigManager();
        
        // 测试3：检查配置转换
        TestConfigConversion();
        
        // 测试4：检查网格生成
        TestGridGeneration();
        
        Debug.Log("=== 地块配置测试完成 ===");
    }
    
    private void TestLandConfigManager()
    {
        Debug.Log("--- 测试LandConfigManager ---");
        
        if (LandConfigManager.Instance == null)
        {
            Debug.LogError("❌ LandConfigManager实例未找到！");
            return;
        }
        
        Debug.Log("✅ LandConfigManager实例已找到");
        
        var loadedConfigs = LandConfigManager.Instance.loadedLandConfigs;
        Debug.Log($"📁 已加载的地块配置数量: {loadedConfigs.Count}");
        
        foreach (var config in loadedConfigs)
        {
            if (config != null)
            {
                Debug.Log($"  📋 {config.landName} (ID: {config.landID}) - {config.rows}x{config.cols}, 价格: {config.price}");
                
                if (showDetailedLogs)
                {
                    Debug.Log($"    宝物数量: {config.maxObjectCount}");
                    Debug.Log($"    宝物抽取配置: {config.treasureDrops?.Count ?? 0} 个");
                    
                    if (config.treasureDrops != null)
                    {
                        foreach (var drop in config.treasureDrops)
                        {
                            Debug.Log($"      - {drop.treasure.Treasure_ID}: {drop.probability:P0}");
                        }
                    }
                }
            }
            else
            {
                Debug.LogError("  ❌ 发现空的配置项！");
            }
        }
    }
    
    private void TestGameConfigManager()
    {
        Debug.Log("--- 测试GameConfigManager ---");
        
        if (GameConfigManager.Instance == null)
        {
            Debug.LogError("❌ GameConfigManager实例未找到！");
            return;
        }
        
        Debug.Log("✅ GameConfigManager实例已找到");
        
        var gameConfig = GameConfigManager.Instance.gameConfig;
        if (gameConfig == null)
        {
            Debug.LogError("❌ GameConfig未找到！");
            return;
        }
        
        Debug.Log("✅ GameConfig已找到");
        
        var landGradeConfigs = gameConfig.landGradeConfigs;
        Debug.Log($"🎯 GameConfig中的地块配置数量: {landGradeConfigs.Count}");
        
        foreach (var config in landGradeConfigs)
        {
            if (config != null)
            {
                Debug.Log($"  🎯 {config.landID} - {config.rows}x{config.cols}, 价格: {config.price}");
                
                if (showDetailedLogs)
                {
                    Debug.Log($"    宝物数量: {config.maxObjectCount}");
                    Debug.Log($"    宝物抽取配置: {config.treasureDrops?.Count ?? 0} 个");
                    Debug.Log($"    使用自定义布局: {config.useCustomLayout}");
                    
                    if (config.useCustomLayout)
                    {
                        var customLayout = config.GetCustomLayout();
                        if (customLayout != null)
                        {
                            Debug.Log($"    自定义布局尺寸: {customLayout.GetLength(0)}x{customLayout.GetLength(1)}");
                        }
                    }
                }
            }
            else
            {
                Debug.LogError("  ❌ 发现空的GameConfig地块配置！");
            }
        }
    }
    
    private void TestConfigConversion()
    {
        Debug.Log("--- 测试配置转换 ---");
        
        if (LandConfigManager.Instance == null || GameConfigManager.Instance == null)
        {
            Debug.LogError("❌ 管理器未找到，无法测试配置转换");
            return;
        }
        
        var landConfigs = LandConfigManager.Instance.loadedLandConfigs;
        var gameConfig = GameConfigManager.Instance.gameConfig;
        
        foreach (var landConfig in landConfigs)
        {
            if (landConfig != null)
            {
                Debug.Log($"🔄 测试转换: {landConfig.landName} ({landConfig.landID})");
                
                var converted = landConfig.ToLandGradeConfig();
                Debug.Log($"    转换结果: {converted.landID} - {converted.rows}x{converted.cols}");
                
                // 检查转换后的配置是否正确
                var gameConfigMatch = gameConfig.GetLandGradeConfig(converted.landID);
                if (gameConfigMatch != null)
                {
                    Debug.Log($"    ✅ 在GameConfig中找到匹配项");
                }
                else
                {
                    Debug.LogWarning($"    ⚠️ 在GameConfig中未找到匹配项");
                }
            }
        }
    }
    
    private void TestGridGeneration()
    {
        Debug.Log("--- 测试网格生成 ---");
        
        if (GameConfigManager.Instance == null)
        {
            Debug.LogError("❌ GameConfigManager未找到，无法测试网格生成");
            return;
        }
        
        // 测试几个地块ID
        string[] testLandIDs = { "land_001", "land_002", "land_D", "land_C" };
        
        foreach (var landID in testLandIDs)
        {
            Debug.Log($"🔲 测试网格生成: {landID}");
            
            var gridLayout = TreasureLand.GenerateGridLayout(landID);
            if (gridLayout != null)
            {
                int cols = gridLayout.GetLength(0);
                int rows = gridLayout.GetLength(1);
                Debug.Log($"    网格尺寸: {cols}x{rows}");
                
                // 检查几个格子的值
                if (cols > 0 && rows > 0)
                {
                    Debug.Log($"    左上角格子值: {gridLayout[0, 0]}");
                    Debug.Log($"    右下角格子值: {gridLayout[cols-1, rows-1]}");
                }
            }
            else
            {
                Debug.LogError($"    ❌ 网格生成失败");
            }
        }
    }
    
    [ContextMenu("刷新配置")]
    public void RefreshConfigs()
    {
        if (LandConfigManager.Instance != null)
        {
            LandConfigManager.Instance.RefreshLandConfigs();
            Debug.Log("配置已刷新！");
        }
        
        if (GameConfigManager.Instance != null)
        {
            // 手动触发更新
            StartCoroutine(RefreshGameConfig());
        }
    }
    
    private System.Collections.IEnumerator RefreshGameConfig()
    {
        yield return null;
        
        if (LandConfigManager.Instance != null)
        {
            LandConfigManager.Instance.UpdateGameConfigWithLandConfigs();
            Debug.Log("GameConfig已更新！");
        }
    }
}


