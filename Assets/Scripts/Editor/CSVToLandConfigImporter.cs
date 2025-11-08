using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Linq;

/// <summary>
/// CSV → ScriptableObject 导入工具
/// 从CSV数据创建或更新ScriptableObject（用于可视化编辑）
/// </summary>
public class CSVToLandConfigImporter : EditorWindow
{
    [MenuItem("Tools/数值母盘/从CSV导入到ScriptableObject")]
    public static void ShowWindow()
    {
        GetWindow<CSVToLandConfigImporter>("CSV导入器");
    }

    private string csvFolder = "ConfigTables";
    private string outputFolder = "Assets/Resources/Data/LandConfigs"; // 🆕 修复：直接更新实际使用的文件夹
    private string logText = "";
    private bool createNewAssets = true;

    private void OnGUI()
    {
        GUILayout.Label("CSV → ScriptableObject 导入工具", EditorStyles.boldLabel);
        GUILayout.Space(10);

        GUILayout.Label("功能：从CSV创建ScriptableObject（用于可视化编辑）");
        GUILayout.Label("注意：游戏运行时不使用这些.asset，只用于编辑！");
        GUILayout.Space(10);
        
        csvFolder = EditorGUILayout.TextField("CSV文件夹:", csvFolder);
        outputFolder = EditorGUILayout.TextField("输出文件夹:", outputFolder);
        createNewAssets = EditorGUILayout.Toggle("创建新文件（vs更新现有）", createNewAssets);
        GUILayout.Space(10);

        if (GUILayout.Button("🔄 从CSV导入LandConfig", GUILayout.Height(40)))
        {
            ImportLandConfigsFromCSV();
        }

        GUILayout.Space(5);

        if (GUILayout.Button("🔄 从CSV导入LandUnit", GUILayout.Height(40)))
        {
            ImportLandUnitsFromCSV();
        }

        GUILayout.Space(10);
        
        if (!string.IsNullOrEmpty(logText))
        {
            GUILayout.Label("导入日志:", EditorStyles.boldLabel);
            EditorGUILayout.TextArea(logText, GUILayout.Height(250));
        }
    }

    private void ImportLandConfigsFromCSV()
    {
        logText = "";
        Log("开始从CSV导入LandConfig...\n");

        // 确保输出文件夹存在
        if (!Directory.Exists(outputFolder))
        {
            Directory.CreateDirectory(outputFolder);
        }

        // 读取LandConfig.csv
        string csvPath = Path.Combine(csvFolder, "LandConfig.csv");
        if (!File.Exists(csvPath))
        {
            LogError($"找不到文件: {csvPath}");
            return;
        }

        var lines = File.ReadAllLines(csvPath);
        if (lines.Length <= 1)
        {
            LogError("CSV文件为空！");
            return;
        }

        // 🆕 读取宝物掉落CSV
        string treasureDropsPath = Path.Combine(csvFolder, "LandTreasureDrops.csv");
        Dictionary<string, List<GameConfig.TreasureDropConfig>> treasureDropsDict = LoadTreasureDrops(treasureDropsPath);
        
        // 🆕 读取道具掉落CSV
        string itemDropsPath = Path.Combine(csvFolder, "LandItemDrops.csv");
        Dictionary<string, List<GameConfig.ItemDropConfig>> itemDropsDict = LoadItemDrops(itemDropsPath);
        
        // 🆕 读取地块单元布局CSV
        string unitGridPath = Path.Combine(csvFolder, "LandUnitGrid.csv");
        Dictionary<string, List<LandUnitGridCell>> unitGridDict = LoadLandUnitGrids(unitGridPath);

        int createdCount = 0;
        int updatedCount = 0;

        // 跳过表头，从第2行开始
        for (int i = 1; i < lines.Length; i++)
        {
            var parts = ParseCSVLine(lines[i]);
            if (parts.Length < 15) continue;

            string landID = parts[1];
            string landName = parts[2];

            // 🆕 智能查找现有的.asset文件（通过landID匹配，而不是文件名）
            LandConfig config = FindExistingConfigByLandID(landID);
            
            if (config == null && createNewAssets)
            {
                // 如果找不到现有文件，创建新文件
                string assetPath = Path.Combine(outputFolder, $"{landID}_{landName}.asset");
                config = ScriptableObject.CreateInstance<LandConfig>();
                AssetDatabase.CreateAsset(config, assetPath);
                createdCount++;
                Log($"✅ 创建: {landName} ({landID})");
            }
            else if (config != null)
            {
                updatedCount++;
                Log($"🔄 更新: {landName} ({landID})");
            }
            else
            {
                continue;
            }

            // 设置属性（使用反射）
            SetFieldValue(config, "landID", landID);
            SetFieldValue(config, "landName", landName);
            SetFieldValue(config, "rows", int.Parse(parts[5]));
            SetFieldValue(config, "cols", int.Parse(parts[6]));
            SetFieldValue(config, "price", int.Parse(parts[7]));
            SetFieldValue(config, "minObjectCount", int.Parse(parts[8]));
            SetFieldValue(config, "maxObjectCount", int.Parse(parts[9]));
            SetFieldValue(config, "description", parts[10]);
            SetFieldValue(config, "baseExpPerDig", int.Parse(parts[13]));
            SetFieldValue(config, "maxLevel", int.Parse(parts[14]));

            // 🆕 设置宝物掉落
            if (treasureDropsDict.ContainsKey(landID))
            {
                SetFieldValue(config, "treasureDrops", treasureDropsDict[landID]);
                Log($"   宝物掉落: {treasureDropsDict[landID].Count} 个");
            }
            else
            {
                SetFieldValue(config, "treasureDrops", new List<GameConfig.TreasureDropConfig>());
                LogError($"   ⚠️ {landID} 没有宝物掉落配置！");
            }

            // 🆕 设置道具掉落
            if (itemDropsDict.ContainsKey(landID))
            {
                SetFieldValue(config, "itemDrops", itemDropsDict[landID]);
                Log($"   道具掉落: {itemDropsDict[landID].Count} 个");
            }
            else
            {
                SetFieldValue(config, "itemDrops", new List<GameConfig.ItemDropConfig>());
                LogError($"   ⚠️ {landID} 没有道具掉落配置！");
            }
            
            // 🆕 设置地块单元布局
            if (unitGridDict.ContainsKey(landID))
            {
                SetFieldValue(config, "landUnitGridCells", unitGridDict[landID]);
                int rows = int.Parse(parts[5]);
                int cols = int.Parse(parts[6]);
                Log($"   地块单元: {unitGridDict[landID].Count} 个（{rows}x{cols} 网格）");
            }
            else
            {
                SetFieldValue(config, "landUnitGridCells", new List<LandUnitGridCell>());
                LogError($"   ⚠️ {landID} 没有地块单元布局配置！");
            }

            EditorUtility.SetDirty(config);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Log($"\n========================================");
        Log($"✅ 导入完成！");
        Log($"   创建: {createdCount} 个");
        Log($"   更新: {updatedCount} 个");
        Log($"========================================");

        EditorUtility.DisplayDialog("导入完成", 
            $"从CSV导入完成！\n创建: {createdCount}\n更新: {updatedCount}", "确定");
    }

    /// <summary>
    /// 通过landID查找现有的LandConfig.asset文件
    /// </summary>
    private LandConfig FindExistingConfigByLandID(string landID)
    {
        if (!Directory.Exists(outputFolder))
        {
            return null;
        }

        // 获取文件夹中所有的.asset文件
        string[] assetFiles = Directory.GetFiles(outputFolder, "*.asset", SearchOption.TopDirectoryOnly);
        
        foreach (string assetFile in assetFiles)
        {
            // 转换为Unity资源路径
            string relativePath = assetFile.Replace(Application.dataPath, "Assets");
            LandConfig config = AssetDatabase.LoadAssetAtPath<LandConfig>(relativePath);
            
            if (config != null)
            {
                // 使用反射获取landID字段
                var landIDField = config.GetType().GetField("landID", 
                    System.Reflection.BindingFlags.Public | 
                    System.Reflection.BindingFlags.NonPublic | 
                    System.Reflection.BindingFlags.Instance);
                
                if (landIDField != null)
                {
                    string existingLandID = landIDField.GetValue(config) as string;
                    if (existingLandID == landID)
                    {
                        return config;
                    }
                }
            }
        }
        
        return null;
    }

    /// <summary>
    /// 从CSV加载宝物掉落配置
    /// </summary>
    private Dictionary<string, List<GameConfig.TreasureDropConfig>> LoadTreasureDrops(string csvPath)
    {
        var result = new Dictionary<string, List<GameConfig.TreasureDropConfig>>();
        
        if (!File.Exists(csvPath))
        {
            LogError($"找不到文件: {csvPath}");
            return result;
        }

        var lines = File.ReadAllLines(csvPath);
        if (lines.Length <= 1)
        {
            LogError($"CSV文件为空: {csvPath}");
            return result;
        }

        // 跳过表头
        for (int i = 1; i < lines.Length; i++)
        {
            var parts = ParseCSVLine(lines[i]);
            if (parts.Length < 4) continue;

            string landID = parts[1];
            string treasureID = parts[2];
            float probability = float.Parse(parts[3]);

            if (!result.ContainsKey(landID))
            {
                result[landID] = new List<GameConfig.TreasureDropConfig>();
            }

            result[landID].Add(new GameConfig.TreasureDropConfig
            {
                treasureID = treasureID,
                treasure = null,
                probability = probability
            });
        }

        Log($"✅ 加载宝物掉落: {result.Count} 个地块");
        return result;
    }

    /// <summary>
    /// 从CSV加载道具掉落配置
    /// </summary>
    private Dictionary<string, List<GameConfig.ItemDropConfig>> LoadItemDrops(string csvPath)
    {
        var result = new Dictionary<string, List<GameConfig.ItemDropConfig>>();
        
        if (!File.Exists(csvPath))
        {
            LogError($"找不到文件: {csvPath}");
            return result;
        }

        var lines = File.ReadAllLines(csvPath);
        if (lines.Length <= 1)
        {
            LogError($"CSV文件为空: {csvPath}");
            return result;
        }

        // 跳过表头
        for (int i = 1; i < lines.Length; i++)
        {
            var parts = ParseCSVLine(lines[i]);
            if (parts.Length < 4) continue;

            string landID = parts[1];
            int itemID = int.Parse(parts[2]);
            float probability = float.Parse(parts[3]);

            if (!result.ContainsKey(landID))
            {
                result[landID] = new List<GameConfig.ItemDropConfig>();
            }

            result[landID].Add(new GameConfig.ItemDropConfig
            {
                itemID = itemID,
                probability = probability
            });
        }

        Log($"✅ 加载道具掉落: {result.Count} 个地块");
        return result;
    }

    /// <summary>
    /// 从CSV加载地块单元布局配置
    /// </summary>
    private Dictionary<string, List<LandUnitGridCell>> LoadLandUnitGrids(string csvPath)
    {
        var result = new Dictionary<string, List<LandUnitGridCell>>();
        
        if (!File.Exists(csvPath))
        {
            LogError($"找不到文件: {csvPath}");
            return result;
        }

        var lines = File.ReadAllLines(csvPath);
        if (lines.Length <= 1)
        {
            LogError($"CSV文件为空: {csvPath}");
            return result;
        }

        // 预加载所有LandUnit ScriptableObject
        Dictionary<string, LandUnit> landUnitCache = LoadAllLandUnits();

        // 跳过表头
        for (int i = 1; i < lines.Length; i++)
        {
            var parts = ParseCSVLine(lines[i]);
            if (parts.Length < 5) continue;

            string landID = parts[1];
            int rows = int.Parse(parts[2]);
            int cols = int.Parse(parts[3]);
            string gridLayout = parts[4];

            // 解析GridLayout（格式：unit_dirt,unit_rock,...;unit_dirt,...）
            List<LandUnitGridCell> cells = ParseGridLayout(gridLayout, rows, cols, landUnitCache);

            result[landID] = cells;
        }

        Log($"✅ 加载地块单元布局: {result.Count} 个地块");
        return result;
    }

    /// <summary>
    /// 解析GridLayout字符串，生成LandUnitGridCell列表
    /// </summary>
    private List<LandUnitGridCell> ParseGridLayout(string gridLayout, int rows, int cols, Dictionary<string, LandUnit> landUnitCache)
    {
        var cells = new List<LandUnitGridCell>();
        
        if (string.IsNullOrEmpty(gridLayout))
        {
            return cells;
        }

        // 按行分割（分号分隔）
        string[] rowStrings = gridLayout.Split(';');
        
        for (int y = 0; y < rowStrings.Length && y < rows; y++)
        {
            // 按列分割（逗号分隔）
            string[] cellStrings = rowStrings[y].Split(',');
            
            for (int x = 0; x < cellStrings.Length && x < cols; x++)
            {
                string unitID = cellStrings[x].Trim();
                
                // 查找对应的LandUnit
                if (landUnitCache.ContainsKey(unitID))
                {
                    cells.Add(new LandUnitGridCell
                    {
                        x_in_land = x,
                        y_in_land = y,
                        landUnit = landUnitCache[unitID]
                    });
                }
                else
                {
                    LogError($"找不到LandUnit: {unitID}");
                }
            }
        }

        return cells;
    }

    /// <summary>
    /// 加载所有LandUnit ScriptableObject到缓存
    /// </summary>
    private Dictionary<string, LandUnit> LoadAllLandUnits()
    {
        var cache = new Dictionary<string, LandUnit>();
        
        // 查找所有LandUnit资源
        string[] guids = AssetDatabase.FindAssets("t:LandUnit");
        
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            LandUnit unit = AssetDatabase.LoadAssetAtPath<LandUnit>(path);
            
            if (unit != null && !string.IsNullOrEmpty(unit.unitID))
            {
                cache[unit.unitID] = unit;
            }
        }
        
        Log($"   预加载 {cache.Count} 个LandUnit ScriptableObject");
        return cache;
    }

    private void ImportLandUnitsFromCSV()
    {
        logText = "";
        Log("开始从CSV导入LandUnit...\n");

        string outputPath = "Assets/Resources/Data/LandUnits_FromCSV";
        if (!Directory.Exists(outputPath))
        {
            Directory.CreateDirectory(outputPath);
        }

        // 读取LandUnit.csv
        string csvPath = Path.Combine(csvFolder, "LandUnit.csv");
        if (!File.Exists(csvPath))
        {
            LogError($"找不到文件: {csvPath}");
            return;
        }

        var lines = File.ReadAllLines(csvPath);
        if (lines.Length <= 1)
        {
            LogError("CSV文件为空！");
            return;
        }

        int createdCount = 0;
        int updatedCount = 0;

        for (int i = 1; i < lines.Length; i++)
        {
            var parts = ParseCSVLine(lines[i]);
            if (parts.Length < 8) continue;

            string unitID = parts[1];
            string unitName = parts[2];

            string assetPath = Path.Combine(outputPath, $"{unitID}.asset");
            LandUnit unit = AssetDatabase.LoadAssetAtPath<LandUnit>(assetPath);

            if (unit == null && createNewAssets)
            {
                unit = ScriptableObject.CreateInstance<LandUnit>();
                AssetDatabase.CreateAsset(unit, assetPath);
                createdCount++;
                Log($"✅ 创建: {unitName} ({unitID})");
            }
            else if (unit != null)
            {
                updatedCount++;
                Log($"🔄 更新: {unitName} ({unitID})");
            }
            else
            {
                continue;
            }

            SetFieldValue(unit, "unitID", unitID);
            SetFieldValue(unit, "unitName", unitName);
            SetFieldValue(unit, "layerCount", int.Parse(parts[3]));
            SetFieldValue(unit, "isDiggable", bool.Parse(parts[5]));
            SetFieldValue(unit, "digCost", int.Parse(parts[6]));
            SetFieldValue(unit, "description", parts[7]);

            EditorUtility.SetDirty(unit);
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Log($"\n========================================");
        Log($"✅ 导入完成！");
        Log($"   创建: {createdCount} 个");
        Log($"   更新: {updatedCount} 个");
        Log($"========================================");

        EditorUtility.DisplayDialog("导入完成", 
            $"从CSV导入LandUnit完成！\n创建: {createdCount}\n更新: {updatedCount}", "确定");
    }

    private string[] ParseCSVLine(string line)
    {
        var result = new List<string>();
        bool inQuotes = false;
        string current = "";

        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];

            if (c == '"')
            {
                inQuotes = !inQuotes;
            }
            else if (c == ',' && !inQuotes)
            {
                result.Add(current);
                current = "";
            }
            else
            {
                current += c;
            }
        }

        result.Add(current);
        return result.ToArray();
    }

    private void SetFieldValue(Object obj, string fieldName, object value)
    {
        var field = obj.GetType().GetField(fieldName, 
            System.Reflection.BindingFlags.Public | 
            System.Reflection.BindingFlags.NonPublic | 
            System.Reflection.BindingFlags.Instance);
        
        if (field != null)
        {
            field.SetValue(obj, value);
        }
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

