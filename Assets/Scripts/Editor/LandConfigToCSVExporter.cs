using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Text;

/// <summary>
/// 将现有的LandConfig ScriptableObject导出为CSV表
/// 这是从ScriptableObject迁移到表驱动的第一步
/// </summary>
public class LandConfigToCSVExporter : EditorWindow
{
    [MenuItem("Tools/数值母盘/导出LandConfig到CSV")]
    public static void ShowWindow()
    {
        GetWindow<LandConfigToCSVExporter>("LandConfig导出器");
    }

    private string outputFolder = "ConfigTables";
    private string logText = "";

    private void OnGUI()
    {
        GUILayout.Label("LandConfig → CSV 导出工具", EditorStyles.boldLabel);
        GUILayout.Space(10);

        GUILayout.Label("功能：将所有.asset文件的数据导出为CSV表");
        GUILayout.Label("这是转换为表驱动架构的第一步");
        GUILayout.Space(10);
        
        outputFolder = EditorGUILayout.TextField("输出文件夹:", outputFolder);
        GUILayout.Space(10);

        if (GUILayout.Button("🚀 导出所有LandConfig到CSV", GUILayout.Height(40)))
        {
            ExportAllLandConfigs();
        }

        GUILayout.Space(10);
        
        if (!string.IsNullOrEmpty(logText))
        {
            GUILayout.Label("导出日志:", EditorStyles.boldLabel);
            EditorGUILayout.TextArea(logText, GUILayout.Height(300));
        }
    }

    private void ExportAllLandConfigs()
    {
        logText = "";
        Log("开始导出LandConfig...\n");

        // 加载所有LandConfig
        string[] guids = AssetDatabase.FindAssets("t:LandConfig", new[] { "Assets/Resources/Data/LandConfigs" });
        
        if (guids.Length == 0)
        {
            LogError("未找到任何LandConfig文件！");
            return;
        }

        var landConfigs = new List<LandConfig>();
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            LandConfig config = AssetDatabase.LoadAssetAtPath<LandConfig>(path);
            if (config != null)
            {
                landConfigs.Add(config);
            }
        }

        Log($"找到 {landConfigs.Count} 个LandConfig\n");

        // 导出到6个CSV文件
        ExportLandConfigCSV(landConfigs);
        ExportTreasureDropsCSV(landConfigs);
        ExportItemDropsCSV(landConfigs);
        ExportLevelDataCSV(landConfigs);
        ExportLandUnitsCSV();
        ExportLandUnitGridCSV(landConfigs);

        Log("\n========================================");
        Log($"✅ 导出完成！共处理 {landConfigs.Count} 个地块");
        Log($"========================================");
        Log("\n输出文件：");
        Log($"- {outputFolder}/LandConfig.csv");
        Log($"- {outputFolder}/LandTreasureDrops.csv");
        Log($"- {outputFolder}/LandItemDrops.csv");
        Log($"- {outputFolder}/LandLevelData.csv");
        Log($"- {outputFolder}/LandUnit.csv");
        Log($"- {outputFolder}/LandUnitGrid.csv");

        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("导出完成", 
            $"成功导出 {landConfigs.Count} 个地块配置到CSV！", "确定");
    }

    private void ExportLandConfigCSV(List<LandConfig> configs)
    {
        string path = Path.Combine(outputFolder, "LandConfig.csv");
        
        using (StreamWriter writer = new StreamWriter(path, false, Encoding.UTF8))
        {
            // 写入表头
            writer.WriteLine("ID,LandID,LandName,ChapterNumber,LandNumber,Rows,Cols,Price,MinObjectCount,MaxObjectCount,Description,IconPath,BackgroundPath,BaseExpPerDig,MaxLevel,UseCustomLevelConfig");
            
            // 写入数据
            int id = 1;
            foreach (var config in configs)
            {
                // 从landID推断章节和序号（Land_X_Y_NAME）
                var parts = config.landID.Split('_');
                int chapter = parts.Length > 1 && int.TryParse(parts[1], out int c) ? c : 1;
                int landNum = parts.Length > 2 && int.TryParse(parts[2], out int n) ? n : 1;
                
                // 🆕 使用addressable key格式（不包含group名称）
                string iconPath = config.landIcon != null ? $"{config.landID}_icon" : "";
                string bgPath = config.landBackground != null ? $"{config.landID}_bg" : "";
                
                writer.WriteLine($"{id},{config.landID},{EscapeCSV(config.landName)},{chapter},{landNum},{config.rows},{config.cols},{config.price},{config.minObjectCount},{config.maxObjectCount},{EscapeCSV(config.description)},{iconPath},{bgPath},{config.baseExpPerDig},{config.maxLevel},{config.useCustomLevelConfig}");
                
                id++;
            }
        }
        
        Log($"✅ 导出 LandConfig.csv ({configs.Count} 行)");
    }

    private void ExportTreasureDropsCSV(List<LandConfig> configs)
    {
        string path = Path.Combine(outputFolder, "LandTreasureDrops.csv");
        
        using (StreamWriter writer = new StreamWriter(path, false, Encoding.UTF8))
        {
            writer.WriteLine("ID,LandID,TreasureID,Probability");
            
            int id = 1;
            foreach (var config in configs)
            {
                foreach (var drop in config.treasureDrops)
                {
                    string treasureID = drop.treasureID ?? (drop.treasure != null ? drop.treasure.Treasure_ID : "");
                    if (!string.IsNullOrEmpty(treasureID))
                    {
                        writer.WriteLine($"{id},{config.landID},{treasureID},{drop.probability}");
                        id++;
                    }
                }
            }
        }
        
        Log($"✅ 导出 LandTreasureDrops.csv");
    }

    private void ExportItemDropsCSV(List<LandConfig> configs)
    {
        string path = Path.Combine(outputFolder, "LandItemDrops.csv");
        
        using (StreamWriter writer = new StreamWriter(path, false, Encoding.UTF8))
        {
            writer.WriteLine("ID,LandID,ItemID,Probability");
            
            int id = 1;
            foreach (var config in configs)
            {
                foreach (var drop in config.itemDrops)
                {
                    writer.WriteLine($"{id},{config.landID},{drop.itemID},{drop.probability}");
                    id++;
                }
            }
        }
        
        Log($"✅ 导出 LandItemDrops.csv");
    }

    private void ExportLevelDataCSV(List<LandConfig> configs)
    {
        string path = Path.Combine(outputFolder, "LandLevelData.csv");
        
        using (StreamWriter writer = new StreamWriter(path, false, Encoding.UTF8))
        {
            writer.WriteLine("ID,LandID,Level,RequiredExp,DisplayName,LevelBonus");
            
            int id = 1;
            foreach (var config in configs)
            {
                if (config.useCustomLevelConfig && config.levelDataList != null)
                {
                    foreach (var levelData in config.levelDataList)
                    {
                        writer.WriteLine($"{id},{config.landID},{levelData.level},{levelData.requiredExp},{EscapeCSV(levelData.displayName)},{levelData.levelBonus}");
                        id++;
                    }
                }
            }
        }
        
        Log($"✅ 导出 LandLevelData.csv");
    }
    
    private void ExportLandUnitsCSV()
    {
        string path = Path.Combine(outputFolder, "LandUnit.csv");
        
        // 加载所有LandUnit
        LandUnit[] units = Resources.LoadAll<LandUnit>("Data/LandUnits");
        
        using (StreamWriter writer = new StreamWriter(path, false, Encoding.UTF8))
        {
            writer.WriteLine("ID,UnitID,UnitName,LayerCount,LayerSpritePaths,IsDiggable,DigCost,Description");
            
            int id = 1;
            foreach (var unit in units)
            {
                // 收集所有layer sprite的路径（简化为addressable key）
                List<string> spritePaths = new List<string>();
                for (int i = 0; i < unit.layerSprites.Count; i++)
                {
                    if (unit.layerSprites[i] != null)
                    {
                        // 🆕 使用addressable key格式（不包含group名称）
                        spritePaths.Add($"{unit.unitID}_layer{i+1}");
                    }
                }
                
                string spritePathsStr = string.Join(";", spritePaths);
                
                writer.WriteLine($"{id},{unit.unitID},{EscapeCSV(unit.unitName)},{unit.layerCount},{spritePathsStr},{unit.isDiggable},{unit.digCost},{EscapeCSV(unit.description)}");
                id++;
            }
        }
        
        Log($"✅ 导出 LandUnit.csv ({units.Length} 行)");
    }
    
    private void ExportLandUnitGridCSV(List<LandConfig> configs)
    {
        string path = Path.Combine(outputFolder, "LandUnitGrid.csv");
        
        using (StreamWriter writer = new StreamWriter(path, false, Encoding.UTF8))
        {
            // 🆕 新格式：每个地块一行，GridLayout用分号和逗号表示二维数组
            writer.WriteLine("ID,LandID,Rows,Cols,GridLayout");
            
            int id = 1;
            foreach (var config in configs)
            {
                // 构建二维grid字符串：行用分号分隔，列用逗号分隔
                var rows = new List<string>();
                
                if (config.landUnitGridCells != null && config.landUnitGridCells.Count > 0)
                {
                    // 创建二维数组
                    string[,] grid = new string[config.rows, config.cols];
                    
                    // 先填充默认值
                    for (int y = 0; y < config.rows; y++)
                    {
                        for (int x = 0; x < config.cols; x++)
                        {
                            grid[y, x] = "unit_dirt";
                        }
                    }
                    
                    // 填充实际配置
                    foreach (var cell in config.landUnitGridCells)
                    {
                        if (cell.x_in_land >= 0 && cell.x_in_land < config.cols &&
                            cell.y_in_land >= 0 && cell.y_in_land < config.rows)
                        {
                            string unitID = cell.landUnit != null ? cell.landUnit.unitID : "unit_dirt";
                            grid[cell.y_in_land, cell.x_in_land] = unitID;
                        }
                    }
                    
                    // 转换为字符串
                    for (int y = 0; y < config.rows; y++)
                    {
                        var cols = new List<string>();
                        for (int x = 0; x < config.cols; x++)
                        {
                            cols.Add(grid[y, x]);
                        }
                        rows.Add(string.Join(",", cols));
                    }
                }
                else
                {
                    // 生成默认grid（全部unit_dirt）
                    for (int y = 0; y < config.rows; y++)
                    {
                        var cols = new List<string>();
                        for (int x = 0; x < config.cols; x++)
                        {
                            cols.Add("unit_dirt");
                        }
                        rows.Add(string.Join(",", cols));
                    }
                }
                
                string gridLayout = string.Join(";", rows);
                writer.WriteLine($"{id},{config.landID},{config.rows},{config.cols},\"{gridLayout}\"");
                id++;
            }
        }
        
        Log($"✅ 导出 LandUnitGrid.csv (压缩格式，每个地块一行)");
    }

    private string EscapeCSV(string value)
    {
        if (string.IsNullOrEmpty(value))
            return "";
        
        if (value.Contains(",") || value.Contains("\"") || value.Contains("\n"))
        {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        
        return value;
    }

    private void Log(string message)
    {
        logText += message + "\n";
        Debug.Log(message);
    }

    private void LogError(string message)
    {
        logText += "❌ " + message + "\n";
        Debug.LogError(message);
    }
}

