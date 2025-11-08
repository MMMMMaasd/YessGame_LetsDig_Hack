using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Linq;

/// <summary>
/// 自动将生成的地块配置注入到LandConfig.asset文件
/// 从 LandConfigsGenerated.json 读取配置并更新所有 .asset
/// </summary>
public class LandConfigInjector : EditorWindow
{
    [MenuItem("Tools/数值母盘/注入地块配置")]
    public static void ShowWindow()
    {
        GetWindow<LandConfigInjector>("地块配置注入器");
    }

    private string jsonPath = "ConfigTables/LandConfigsGenerated.json";
    private string logText = "";

    private void OnGUI()
    {
        GUILayout.Label("地块配置自动注入工具", EditorStyles.boldLabel);
        GUILayout.Space(10);

        GUILayout.Label("功能：从母盘生成的JSON自动更新所有LandConfig.asset");
        GUILayout.Space(5);
        
        jsonPath = EditorGUILayout.TextField("JSON路径:", jsonPath);
        GUILayout.Space(10);

        if (GUILayout.Button("🚀 一键注入所有地块配置", GUILayout.Height(40)))
        {
            InjectAllLandConfigs();
        }

        GUILayout.Space(10);
        
        if (!string.IsNullOrEmpty(logText))
        {
            GUILayout.Label("操作日志:", EditorStyles.boldLabel);
            EditorGUILayout.TextArea(logText, GUILayout.Height(200));
        }
    }

    private void InjectAllLandConfigs()
    {
        logText = "";
        Log("开始注入地块配置...\n");

        // 读取JSON
        if (!File.Exists(jsonPath))
        {
            LogError($"JSON文件不存在: {jsonPath}");
            return;
        }

        string jsonContent = File.ReadAllText(jsonPath);
        
        // 🆕 手动解析JSON（不依赖外部库）
        var configDict = ParseLandConfigsJSON(jsonContent);
        
        if (configDict == null || configDict.Count == 0)
        {
            LogError("JSON解析失败或configs为空！");
            return;
        }
        
        Log($"成功加载 {configDict.Count} 个地块配置\n");

        // 遍历所有地块配置
        int successCount = 0;
        int totalCount = 0;

        string[] guids = AssetDatabase.FindAssets("t:LandConfig", new[] { "Assets/Resources/Data/LandConfigs" });
        
        foreach (string guid in guids)
        {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            LandConfig landConfig = AssetDatabase.LoadAssetAtPath<LandConfig>(assetPath);

            if (landConfig == null) continue;

            totalCount++;
            string landID = landConfig.landID;

            // 🆕 从字典中查找配置
            if (configDict.ContainsKey(landID))
            {
                var configData = configDict[landID];
                InjectSingleLandConfig(landConfig, configData);
                EditorUtility.SetDirty(landConfig);
                successCount++;
                Log($"✅ {landConfig.landName} ({landID}) - 注入成功");
            }
            else
            {
                Log($"⚠️  {landConfig.landName} ({landID}) - 未找到生成配置，跳过");
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        Log($"\n========================================");
        Log($"注入完成！成功: {successCount}/{totalCount}");
        Log($"========================================");

        EditorUtility.DisplayDialog("注入完成", 
            $"成功注入 {successCount}/{totalCount} 个地块配置！", "确定");
    }

    private Dictionary<string, LandConfigData> ParseLandConfigsJSON(string jsonContent)
    {
        var result = new Dictionary<string, LandConfigData>();
        
        try
        {
            Debug.Log($"开始解析JSON，内容长度: {jsonContent.Length}");
            
            // 🆕 直接使用手动解析器提取配置块
            var configs = ExtractConfigBlocks(jsonContent);
            
            Debug.Log($"ExtractConfigBlocks返回: {configs.Count} 个配置");
            
            foreach (var kvp in configs)
            {
                result[kvp.Key] = kvp.Value;
                Debug.Log($"添加配置: {kvp.Key}");
            }
            
            Debug.Log($"最终解析结果: {result.Count} 个地块配置");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"JSON解析错误: {e.Message}\n{e.StackTrace}");
        }
        
        return result;
    }
    
    private Dictionary<string, LandConfigData> ExtractConfigBlocks(string jsonContent)
    {
        var result = new Dictionary<string, LandConfigData>();
        
        // 提取configs数组
        int configsStart = jsonContent.IndexOf("\"configs\":");
        Debug.Log($"找到configs标签位置: {configsStart}");
        if (configsStart < 0)
        {
            Debug.LogError("未找到\"configs\":标签");
            return result;
        }
        
        int arrayStart = jsonContent.IndexOf('[', configsStart);
        int arrayEnd = jsonContent.LastIndexOf(']');
        Debug.Log($"数组位置: start={arrayStart}, end={arrayEnd}");
        
        if (arrayStart < 0 || arrayEnd < 0)
        {
            Debug.LogError($"未找到数组边界: arrayStart={arrayStart}, arrayEnd={arrayEnd}");
            return result;
        }
        
        string configsArrayContent = jsonContent.Substring(arrayStart + 1, arrayEnd - arrayStart - 1);
        Debug.Log($"提取数组内容长度: {configsArrayContent.Length}");
        
        // 分割每个配置对象
        var configBlocks = SplitConfigBlocks(configsArrayContent);
        Debug.Log($"分割出 {configBlocks.Count} 个配置块");
        
        foreach (var block in configBlocks)
        {
            var configData = ParseSingleConfig(block);
            if (configData != null && !string.IsNullOrEmpty(configData.landID))
            {
                result[configData.landID] = configData;
                Debug.Log($"解析成功: {configData.landID}, treasures={configData.treasureDrops.Count}, items={configData.itemDrops.Count}");
            }
            else
            {
                Debug.LogWarning("解析配置块失败或landID为空");
            }
        }
        
        return result;
    }
    
    private List<string> SplitConfigBlocks(string content)
    {
        var blocks = new List<string>();
        int depth = 0;
        int start = 0;
        bool inString = false;
        
        for (int i = 0; i < content.Length; i++)
        {
            // 处理字符串内的字符
            if (content[i] == '"' && (i == 0 || content[i-1] != '\\'))
            {
                inString = !inString;
                continue;
            }
            
            if (inString) continue;
            
            if (content[i] == '{')
            {
                if (depth == 0) start = i;
                depth++;
            }
            else if (content[i] == '}')
            {
                depth--;
                if (depth == 0 && i > start)
                {
                    blocks.Add(content.Substring(start, i - start + 1));
                    Debug.Log($"分割配置块: 长度={i - start + 1}");
                }
            }
        }
        
        Debug.Log($"SplitConfigBlocks完成: {blocks.Count} 个块");
        return blocks;
    }
    
    private LandConfigData ParseSingleConfig(string jsonBlock)
    {
        var config = new LandConfigData();
        
        try
        {
            // 提取landID
            config.landID = ExtractStringValue(jsonBlock, "landID");
            config.minObjectCount = ExtractIntValue(jsonBlock, "minObjectCount");
            config.maxObjectCount = ExtractIntValue(jsonBlock, "maxObjectCount");
            
            Debug.Log($"解析配置: {config.landID}, 对象数={config.minObjectCount}-{config.maxObjectCount}");
            
            // 提取treasureDrops
            config.treasureDrops = ExtractTreasureDrops(jsonBlock);
            Debug.Log($"  宝物数量: {config.treasureDrops.Count}");
            
            // 提取itemDrops
            config.itemDrops = ExtractItemDrops(jsonBlock);
            Debug.Log($"  物品数量: {config.itemDrops.Count}");
            
            // 提取levelDataList
            config.levelDataList = ExtractLevelData(jsonBlock);
            Debug.Log($"  等级数量: {config.levelDataList.Count}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"解析单个配置失败: {e.Message}");
        }
        
        return config;
    }
    
    private string ExtractStringValue(string json, string key)
    {
        // 尝试带空格的格式: "key": "value"
        string search = $"\"{key}\": \"";
        int start = json.IndexOf(search);
        
        if (start < 0)
        {
            // 尝试不带空格的格式: "key":"value"
            search = $"\"{key}\":\"";
            start = json.IndexOf(search);
        }
        
        if (start < 0)
        {
            Debug.LogWarning($"未找到键: {key}");
            return "";
        }
        
        start += search.Length;
        int end = json.IndexOf('"', start);
        if (end < 0)
        {
            Debug.LogWarning($"未找到结束引号: {key}");
            return "";
        }
        
        string result = json.Substring(start, end - start);
        // Debug.Log($"提取字符串: {key} = '{result}'");
        return result;
    }
    
    private int ExtractIntValue(string json, string key)
    {
        // 尝试带空格的格式: "key": value
        string search = $"\"{key}\": ";
        int start = json.IndexOf(search);
        
        if (start < 0)
        {
            // 尝试不带空格的格式: "key":value
            search = $"\"{key}\":";
            start = json.IndexOf(search);
        }
        
        if (start < 0) return 0;
        
        start += search.Length;
        // 跳过可能的空格
        while (start < json.Length && json[start] == ' ') start++;
        
        int end = start;
        while (end < json.Length && (char.IsDigit(json[end]) || json[end] == '-'))
            end++;
        
        string numStr = json.Substring(start, end - start);
        int.TryParse(numStr, out int result);
        return result;
    }
    
    private List<TreasureDropData> ExtractTreasureDrops(string json)
    {
        var drops = new List<TreasureDropData>();
        
        int treasureStart = json.IndexOf("\"treasureDrops\":");
        if (treasureStart < 0) return drops;
        
        int arrayStart = json.IndexOf('[', treasureStart);
        int arrayEnd = FindMatchingBracket(json, arrayStart, '[', ']');
        
        if (arrayStart < 0 || arrayEnd < 0) return drops;
        
        string arrayContent = json.Substring(arrayStart + 1, arrayEnd - arrayStart - 1);
        var blocks = SplitArrayBlocks(arrayContent);
        
        foreach (var block in blocks)
        {
            drops.Add(new TreasureDropData
            {
                treasureID = ExtractStringValue(block, "treasureID"),
                probability = ExtractFloatValue(block, "probability")
            });
        }
        
        return drops;
    }
    
    private List<ItemDropData> ExtractItemDrops(string json)
    {
        var drops = new List<ItemDropData>();
        
        int itemStart = json.IndexOf("\"itemDrops\":");
        if (itemStart < 0) return drops;
        
        int arrayStart = json.IndexOf('[', itemStart);
        int arrayEnd = FindMatchingBracket(json, arrayStart, '[', ']');
        
        if (arrayStart < 0 || arrayEnd < 0) return drops;
        
        string arrayContent = json.Substring(arrayStart + 1, arrayEnd - arrayStart - 1);
        var blocks = SplitArrayBlocks(arrayContent);
        
        foreach (var block in blocks)
        {
            drops.Add(new ItemDropData
            {
                itemID = ExtractIntValue(block, "itemID"),
                probability = ExtractFloatValue(block, "probability")
            });
        }
        
        return drops;
    }
    
    private List<LevelData> ExtractLevelData(string json)
    {
        var levels = new List<LevelData>();
        
        int levelStart = json.IndexOf("\"levelDataList\":");
        if (levelStart < 0) return levels;
        
        int arrayStart = json.IndexOf('[', levelStart);
        int arrayEnd = FindMatchingBracket(json, arrayStart, '[', ']');
        
        if (arrayStart < 0 || arrayEnd < 0) return levels;
        
        string arrayContent = json.Substring(arrayStart + 1, arrayEnd - arrayStart - 1);
        var blocks = SplitArrayBlocks(arrayContent);
        
        foreach (var block in blocks)
        {
            levels.Add(new LevelData
            {
                level = ExtractIntValue(block, "level"),
                requiredExp = ExtractIntValue(block, "requiredExp"),
                displayName = ExtractStringValue(block, "displayName"),
                levelBonus = ExtractFloatValue(block, "levelBonus")
            });
        }
        
        return levels;
    }
    
    private float ExtractFloatValue(string json, string key)
    {
        // 尝试带空格的格式: "key": value
        string search = $"\"{key}\": ";
        int start = json.IndexOf(search);
        
        if (start < 0)
        {
            // 尝试不带空格的格式: "key":value  
            search = $"\"{key}\":";
            start = json.IndexOf(search);
        }
        
        if (start < 0) return 0f;
        
        start += search.Length;
        // 跳过可能的空格
        while (start < json.Length && json[start] == ' ') start++;
        
        int end = start;
        while (end < json.Length && (char.IsDigit(json[end]) || json[end] == '.' || json[end] == '-'))
            end++;
        
        string numStr = json.Substring(start, end - start);
        float.TryParse(numStr, out float result);
        return result;
    }
    
    private int FindMatchingBracket(string str, int start, char open, char close)
    {
        int depth = 1;
        for (int i = start + 1; i < str.Length; i++)
        {
            if (str[i] == open) depth++;
            else if (str[i] == close)
            {
                depth--;
                if (depth == 0) return i;
            }
        }
        return -1;
    }
    
    private List<string> SplitArrayBlocks(string content)
    {
        var blocks = new List<string>();
        int depth = 0;
        int start = 0;
        
        for (int i = 0; i < content.Length; i++)
        {
            if (content[i] == '{') depth++;
            else if (content[i] == '}')
            {
                depth--;
                if (depth == 0 && i - start > 0)
                {
                    blocks.Add(content.Substring(start, i - start + 1));
                    start = i + 2;
                }
            }
        }
        
        return blocks;
    }
    
    private void InjectSingleLandConfig(LandConfig landConfig, LandConfigData configData)
    {
        // 注入对象数量
        landConfig.minObjectCount = configData.minObjectCount;
        landConfig.maxObjectCount = configData.maxObjectCount;

        // 注入宝物掉落（保留现有引用，只更新概率）
        foreach (var treasureDrop in configData.treasureDrops)
        {
            // 查找现有配置
            var existingDrop = landConfig.treasureDrops.FirstOrDefault(d => d.treasureID == treasureDrop.treasureID);
            
            if (existingDrop != null)
            {
                // 更新概率
                existingDrop.probability = treasureDrop.probability;
            }
            else
            {
                // 新增
                landConfig.treasureDrops.Add(new GameConfig.TreasureDropConfig
                {
                    treasureID = treasureDrop.treasureID,
                    treasure = null,
                    probability = treasureDrop.probability
                });
            }
        }

        // 注入物品掉落
        landConfig.itemDrops.Clear();
        foreach (var itemDrop in configData.itemDrops)
        {
            landConfig.itemDrops.Add(new GameConfig.ItemDropConfig
            {
                itemID = itemDrop.itemID,
                probability = itemDrop.probability,
                itemName = "",
                itemRarity = ""
            });
        }

        // 注入地块等级数据
        landConfig.useCustomLevelConfig = true;
        landConfig.maxLevel = configData.levelDataList.Count;
        landConfig.levelDataList.Clear();
        
        foreach (var levelData in configData.levelDataList)
        {
            landConfig.levelDataList.Add(new LandLevelData
            {
                level = levelData.level,
                requiredExp = levelData.requiredExp,
                displayName = levelData.displayName,
                levelBonus = levelData.levelBonus
            });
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
    
    // 数据结构
    private class LandConfigData
    {
        public string landID;
        public int minObjectCount;
        public int maxObjectCount;
        public List<TreasureDropData> treasureDrops = new List<TreasureDropData>();
        public List<ItemDropData> itemDrops = new List<ItemDropData>();
        public List<LevelData> levelDataList = new List<LevelData>();
    }
    
    private class TreasureDropData
    {
        public string treasureID;
        public float probability;
    }
    
    private class ItemDropData
    {
        public int itemID;
        public float probability;
    }
    
    private class LevelData
    {
        public int level;
        public int requiredExp;
        public string displayName;
        public float levelBonus;
    }
}

