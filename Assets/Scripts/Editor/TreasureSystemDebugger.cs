using UnityEngine;
using UnityEditor;
using System.Linq;

public class TreasureSystemDebugger : EditorWindow
{
    [MenuItem("Tools/宝物系统调试器")]
    public static void ShowWindow()
    {
        GetWindow<TreasureSystemDebugger>("宝物系统调试器");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("宝物系统调试工具", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        if (GUILayout.Button("检查CSV宝物配置"))
        {
            CheckCSVTreasureConfig();
        }

        if (GUILayout.Button("检查LandConfig宝物配置"))
        {
            CheckLandConfigTreasureConfig();
        }

        if (GUILayout.Button("检查GameConfig宝物配置"))
        {
            CheckGameConfigTreasureConfig();
        }

        if (GUILayout.Button("完整系统验证"))
        {
            FullSystemValidation();
        }
    }

    private void CheckCSVTreasureConfig()
    {
        Debug.Log("=== 检查CSV宝物配置 ===");
        
        try
        {
            string jsonPath = System.IO.Path.Combine(Application.streamingAssetsPath, "Config", "Treasure.json");
            if (System.IO.File.Exists(jsonPath))
            {
                string jsonContent = System.IO.File.ReadAllText(jsonPath);
                var treasureConfigs = JsonUtility.FromJson<ConfigSystem.JsonArrayWrapper<ConfigSystem.TreasureConfig>>("{\"items\":" + jsonContent + "}");
                
                if (treasureConfigs != null && treasureConfigs.items != null)
                {
                    Debug.Log($"CSV中共有 {treasureConfigs.items.Length} 个宝物配置:");
                    foreach (var config in treasureConfigs.items.Take(10)) // 只显示前10个
                    {
                        Debug.Log($"  ID: {config.ID}, Name: {config.Name}, DisplayName: {config.DisplayName}, Rarity: {config.Rarity}");
                    }
                    if (treasureConfigs.items.Length > 10)
                    {
                        Debug.Log($"  ... 还有 {treasureConfigs.items.Length - 10} 个宝物");
                    }
                }
                else
                {
                    Debug.LogError("CSV解析失败");
                }
            }
            else
            {
                Debug.LogError($"找不到CSV文件: {jsonPath}");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"检查CSV配置失败: {e.Message}");
        }
    }

    private void CheckLandConfigTreasureConfig()
    {
        Debug.Log("=== 检查LandConfig宝物配置 ===");
        
        // 查找所有LandConfig
        string[] guids = AssetDatabase.FindAssets("t:LandConfig");
        Debug.Log($"找到 {guids.Length} 个LandConfig:");
        
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            LandConfig landConfig = AssetDatabase.LoadAssetAtPath<LandConfig>(path);
            
            if (landConfig != null)
            {
                Debug.Log($"  地块: {landConfig.landName} ({landConfig.landID})");
                Debug.Log($"    宝物配置数量: {landConfig.treasureDrops?.Count ?? 0}");
                
                if (landConfig.treasureDrops != null)
                {
                    foreach (var drop in landConfig.treasureDrops)
                    {
                        Debug.Log($"      宝物ID: {drop.treasureID}, 概率: {drop.probability:F3}");
                    }
                }
            }
        }
    }

    private void CheckGameConfigTreasureConfig()
    {
        Debug.Log("=== 检查GameConfig宝物配置 ===");
        
        if (GameConfigManager.Instance == null)
        {
            Debug.LogError("GameConfigManager未初始化");
            return;
        }

        var gameConfig = GameConfigManager.Instance.gameConfig;
        if (gameConfig == null)
        {
            Debug.LogError("GameConfig未加载");
            return;
        }

        Debug.Log($"GameConfig中共有 {gameConfig.landGradeConfigs.Count} 个地块配置:");
        
        foreach (var landGradeConfig in gameConfig.landGradeConfigs)
        {
            Debug.Log($"  地块: {landGradeConfig.landName} ({landGradeConfig.landID})");
            Debug.Log($"    宝物配置数量: {landGradeConfig.treasureDrops?.Count ?? 0}");
            
            if (landGradeConfig.treasureDrops != null)
            {
                foreach (var drop in landGradeConfig.treasureDrops)
                {
                    // 尝试解析宝物
                    if (drop.treasure == null && !string.IsNullOrEmpty(drop.treasureID))
                    {
                        drop.ResolveTreasure();
                    }
                    
                    string treasureName = drop.treasure?.treasureName ?? "未解析";
                    Debug.Log($"      宝物ID: {drop.treasureID}, 概率: {drop.probability:F3}, 解析状态: {treasureName}");
                }
            }
        }
    }

    private void FullSystemValidation()
    {
        Debug.Log("=== 完整系统验证 ===");
        
        // 1. 检查CSV
        CheckCSVTreasureConfig();
        
        // 2. 强制更新LandConfig到GameConfig
        if (LandConfigManager.Instance != null)
        {
            Debug.Log("强制更新LandConfig到GameConfig...");
            LandConfigManager.Instance.RefreshLandConfigs();
            LandConfigManager.Instance.UpdateGameConfigWithLandConfigs();
        }
        
        // 3. 检查GameConfig
        CheckGameConfigTreasureConfig();
        
        // 4. 验证TreasureAdapter
        if (Application.isPlaying)
        {
            if (TreasureAdapter.IsInitialized)
            {
                var allTreasureIDs = TreasureAdapter.GetAllTreasureIDs();
                Debug.Log($"TreasureAdapter中有 {allTreasureIDs.Length} 个宝物ID");
            }
            else
            {
                Debug.LogWarning("TreasureAdapter未初始化");
            }
        }
        else
        {
            Debug.Log("非运行模式，跳过TreasureAdapter检查");
        }
        
        Debug.Log("=== 系统验证完成 ===");
    }
}
