using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 宝物配置验证工具 - 确保所有地块配置都使用表驱动的宝物ID
/// </summary>
public class TreasureConfigValidator : EditorWindow
{
    private Vector2 scrollPosition;
    private bool showDetails = true;
    
    [MenuItem("Tools/宝物配置验证器")]
    public static void ShowWindow()
    {
        GetWindow<TreasureConfigValidator>("宝物配置验证器");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("宝物配置验证器", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("验证所有地块配置是否正确使用表驱动的宝物ID", EditorStyles.helpBox);
        
        EditorGUILayout.Space();
        
        if (GUILayout.Button("验证所有地块配置"))
        {
            ValidateAllLandConfigs();
        }
        
        EditorGUILayout.Space();
        
        showDetails = EditorGUILayout.Toggle("显示详细信息", showDetails);
        
        EditorGUILayout.Space();
        
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
        
        // 显示验证结果
        DisplayValidationResults();
        
        EditorGUILayout.EndScrollView();
    }

    private void ValidateAllLandConfigs()
    {
        Debug.Log("=== 开始验证地块宝物配置 ===");
        
        // 验证LandConfig文件
        ValidateLandConfigFiles();
        
        // 验证GameConfig中的配置
        ValidateGameConfigLands();
        
        Debug.Log("=== 地块宝物配置验证完成 ===");
    }

    private void ValidateLandConfigFiles()
    {
        Debug.Log("--- 验证LandConfig文件 ---");
        
        // 查找所有LandConfig资源
        string[] guids = AssetDatabase.FindAssets("t:LandConfig");
        
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            LandConfig landConfig = AssetDatabase.LoadAssetAtPath<LandConfig>(path);
            
            if (landConfig != null)
            {
                ValidateLandConfig(landConfig, path);
            }
        }
    }

    private void ValidateLandConfig(LandConfig landConfig, string path)
    {
        Debug.Log($"🔍 验证地块: {landConfig.landName} ({path})");
        
        if (landConfig.treasureDrops == null || landConfig.treasureDrops.Count == 0)
        {
            Debug.LogWarning($"⚠️ {landConfig.landName}: 未配置宝物抽取列表");
            return;
        }
        
        int validCount = 0;
        int totalCount = landConfig.treasureDrops.Count;
        
        foreach (var drop in landConfig.treasureDrops)
        {
            if (!string.IsNullOrEmpty(drop.treasureID))
            {
                validCount++;
                
                // 检查宝物ID是否存在于表驱动系统中
                if (IsValidTreasureID(drop.treasureID))
                {
                    Debug.Log($"    ✅ 宝物ID: {drop.treasureID} (概率: {drop.probability:P1})");
                }
                else
                {
                    Debug.LogError($"    ❌ 无效宝物ID: {drop.treasureID}");
                }
            }
            else
            {
                Debug.LogError($"    ❌ 空的宝物ID");
            }
        }
        
        Debug.Log($"📊 {landConfig.landName}: {validCount}/{totalCount} 个有效宝物配置");
    }

    private void ValidateGameConfigLands()
    {
        Debug.Log("--- 验证GameConfig中的地块配置 ---");
        
        if (GameConfigManager.Instance == null || GameConfigManager.Instance.gameConfig == null)
        {
            Debug.LogError("❌ GameConfigManager未初始化");
            return;
        }
        
        var gameConfig = GameConfigManager.Instance.gameConfig;
        
        foreach (var landGradeConfig in gameConfig.landGradeConfigs)
        {
            Debug.Log($"🔍 验证GameConfig地块: {landGradeConfig.landName} ({landGradeConfig.landID})");
            
            if (landGradeConfig.treasureDrops == null || landGradeConfig.treasureDrops.Count == 0)
            {
                Debug.LogWarning($"⚠️ {landGradeConfig.landName}: 未配置宝物抽取列表");
                continue;
            }
            
            foreach (var drop in landGradeConfig.treasureDrops)
            {
                if (!string.IsNullOrEmpty(drop.treasureID))
                {
                    if (IsValidTreasureID(drop.treasureID))
                    {
                        Debug.Log($"    ✅ 宝物ID: {drop.treasureID}");
                    }
                    else
                    {
                        Debug.LogError($"    ❌ 无效宝物ID: {drop.treasureID}");
                    }
                }
                else
                {
                    Debug.LogError($"    ❌ 空的宝物ID");
                }
            }
        }
    }

    private bool IsValidTreasureID(string treasureID)
    {
        // 检查表驱动系统中是否存在该宝物ID
        if (ConfigSystem.ConfigManager.Instance != null && ConfigSystem.ConfigManager.Instance.IsLoaded)
        {
            var treasureConfig = ConfigSystem.ConfigManager.Instance.GetTreasureConfigByName(treasureID);
            return treasureConfig != null;
        }
        
        // 回退检查TreasureDatabase
        if (TreasureDatabase.Instance != null)
        {
            var treasure = TreasureDatabase.Instance.GetTreasureByID(treasureID);
            return treasure != null;
        }
        
        return false;
    }

    private void DisplayValidationResults()
    {
        if (!showDetails) return;
        
        EditorGUILayout.LabelField("验证说明:", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("• 绿色✅: 宝物ID有效，可以在表驱动系统中找到");
        EditorGUILayout.LabelField("• 红色❌: 宝物ID无效或为空");
        EditorGUILayout.LabelField("• 黄色⚠️: 警告信息");
        
        EditorGUILayout.Space();
        
        EditorGUILayout.LabelField("表驱动架构说明:", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("• LandConfig使用treasureID字段（字符串）");
        EditorGUILayout.LabelField("• 不再需要拖拽Treasure ScriptableObject");
        EditorGUILayout.LabelField("• 运行时自动从CSV配置解析宝物");
        EditorGUILayout.LabelField("• Inspector显示宝物ID下拉选择器");
    }
}
