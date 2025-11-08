using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;
using System.Linq;

/// <summary>
/// WorshipCaishenUI的自定义Inspector编辑器
/// 添加自动导入物品的按钮
/// </summary>
[CustomEditor(typeof(WorshipCaishenUI))]
public class WorshipCaishenUIEditor : Editor
{
    public override void OnInspectorGUI()
    {
        // 绘制默认的Inspector
        DrawDefaultInspector();
        
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("自动配置工具", EditorStyles.boldLabel);
        
        WorshipCaishenUI caishenUI = (WorshipCaishenUI)target;
        
        // 添加自动导入按钮
        if (GUILayout.Button("🎰 自动导入所有物品并分配概率", GUILayout.Height(30)))
        {
            if (EditorUtility.DisplayDialog("自动导入物品", 
                "这将清空现有的抽奖池并重新导入所有物品。\n\n概率分配：\n• 史诗物品：3%（平均分配）\n• 传说物品：1%（平均分配）\n• 无双物品：0.1%（平均分配）\n• 普通物品：剩余概率\n\n确定要继续吗？", 
                "确定", "取消"))
            {
                // 在Editor中立即导入，不需要运行时
                ImportAllItemsInEditor(caishenUI);
                EditorUtility.SetDirty(caishenUI);
            }
        }
        
        EditorGUILayout.Space();
        
        // 显示当前抽奖池统计信息
        if (caishenUI.itemPool != null && caishenUI.itemPool.Count > 0)
        {
            EditorGUILayout.LabelField("当前抽奖池统计", EditorStyles.boldLabel);
            
            float totalProb = 0f;
            int commonCount = 0, rareCount = 0, epicCount = 0, legendaryCount = 0, mythicCount = 0;
            float commonProb = 0f, rareProb = 0f, epicProb = 0f, legendaryProb = 0f, mythicProb = 0f;
            
            foreach (var item in caishenUI.itemPool)
            {
                totalProb += item.probability;
                
                // 获取物品稀有度（需要ConfigManager）
                if (Application.isPlaying && ConfigSystem.ConfigManager.Instance != null)
                {
                    var config = ConfigSystem.ConfigManager.Instance.GetItemConfig(item.itemID);
                    if (config != null)
                    {
                        var rarity = config.GetRarity();
                        switch (rarity)
                        {
                            case ItemSystem.ItemRarity.Common:
                                commonCount++;
                                commonProb += item.probability;
                                break;
                            case ItemSystem.ItemRarity.Rare:
                                rareCount++;
                                rareProb += item.probability;
                                break;
                            case ItemSystem.ItemRarity.Epic:
                                epicCount++;
                                epicProb += item.probability;
                                break;
                            case ItemSystem.ItemRarity.Legendary:
                                legendaryCount++;
                                legendaryProb += item.probability;
                                break;
                            case ItemSystem.ItemRarity.Mythic:
                                mythicCount++;
                                mythicProb += item.probability;
                                break;
                        }
                    }
                }
            }
            
            EditorGUILayout.LabelField($"总物品数量: {caishenUI.itemPool.Count}");
            EditorGUILayout.LabelField($"总概率: {totalProb:F3}%");
            
            if (Application.isPlaying)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("稀有度分布:", EditorStyles.miniBoldLabel);
                EditorGUILayout.LabelField($"• 普通: {commonCount}个, {commonProb:F3}%");
                EditorGUILayout.LabelField($"• 稀有: {rareCount}个, {rareProb:F3}%");
                EditorGUILayout.LabelField($"• 史诗: {epicCount}个, {epicProb:F3}%");
                EditorGUILayout.LabelField($"• 传说: {legendaryCount}个, {legendaryProb:F3}%");
                EditorGUILayout.LabelField($"• 无双: {mythicCount}个, {mythicProb:F3}%");
            }
            else
            {
                EditorGUILayout.HelpBox("运行游戏后可查看详细的稀有度分布统计", MessageType.Info);
            }
        }
        else
        {
            EditorGUILayout.HelpBox("抽奖池为空，点击上方按钮自动导入物品", MessageType.Warning);
        }
        
        EditorGUILayout.Space();
        
        // 添加说明
        EditorGUILayout.HelpBox(
            "自动导入功能说明：\n" +
            "• 从Item.csv中读取所有物品\n" +
            "• 按稀有度自动分配概率\n" +
            "• 史诗物品总共3%，传说1%，无双0.1%\n" +
            "• 普通物品获得剩余概率\n" +
            "• 排除测试物品（暂时卡）", 
            MessageType.Info);
    }
    
    /// <summary>
    /// 在Editor中直接导入所有物品（从JSON文件读取）
    /// </summary>
    private void ImportAllItemsInEditor(WorshipCaishenUI caishenUI)
    {
        // 查找Item.json文件
        string[] jsonPaths = {
            "Assets/StreamingAssets/Config/Item.json",
            "Assets/Config/Item.json", 
            "Assets/Resources/Config/Item.json"
        };
        
        string jsonPath = null;
        foreach (string path in jsonPaths)
        {
            if (File.Exists(path))
            {
                jsonPath = path;
                break;
            }
        }
        
        if (string.IsNullOrEmpty(jsonPath))
        {
            EditorUtility.DisplayDialog("错误", 
                "找不到Item.json文件！\n请确保文件位于以下路径之一：\n" +
                "• Assets/StreamingAssets/Config/Item.json\n" +
                "• Assets/Config/Item.json\n" +
                "• Assets/Resources/Config/Item.json", "确定");
            return;
        }
        
        caishenUI.itemPool.Clear();
        
        List<ItemConfigData> itemConfigs = null;
        
        try
        {
            // 读取JSON文件
            string jsonContent = File.ReadAllText(jsonPath);
            if (string.IsNullOrEmpty(jsonContent))
            {
                EditorUtility.DisplayDialog("错误", "Item.json文件为空！", "确定");
                return;
            }
            
            // 解析JSON
            itemConfigs = ParseItemJson(jsonContent);
            if (itemConfigs == null || itemConfigs.Count == 0)
            {
                EditorUtility.DisplayDialog("错误", "Item.json文件解析失败或无有效数据！", "确定");
                return;
            }
            
            Debug.Log($"[WorshipCaishenUIEditor] 成功解析 {itemConfigs.Count} 个物品配置");
        }
        catch (System.Exception e)
        {
            EditorUtility.DisplayDialog("错误", $"读取Item.json文件失败：{e.Message}", "确定");
            return;
        }
        
        // 按稀有度分组
        var commonItems = new List<int>();
        var rareItems = new List<int>();
        var epicItems = new List<int>();
        var legendaryItems = new List<int>();
        var mythicItems = new List<int>();
        
        // 分类物品
        foreach (var item in itemConfigs)
        {
            // 排除测试物品
            if (item.ID == 99) continue; // 暂时卡
            
            string rarity = item.Rarity?.Trim() ?? "";
            
            // 根据稀有度分类
            switch (rarity.ToLower())
            {
                case "common":
                case "普通":
                    commonItems.Add(item.ID);
                    break;
                case "rare":
                case "稀有":
                case "下品":
                    rareItems.Add(item.ID);
                    break;
                case "epic":
                case "史诗":
                case "中品":
                    epicItems.Add(item.ID);
                    break;
                case "legendary":
                case "传说":
                case "上品":
                    legendaryItems.Add(item.ID);
                    break;
                case "mythic":
                case "无双":
                case "极品":
                    mythicItems.Add(item.ID);
                    break;
            }
        }
        
        // 计算概率分配
        float commonTotalProb = 95.9f; // 剩余概率给普通物品
        float rareTotalProb = 0f; // 稀有物品暂时不分配
        float epicTotalProb = 3f;   // 史诗物品总共3%
        float legendaryTotalProb = 1f; // 传说物品总共1%
        float mythicTotalProb = 0.1f;  // 无双物品总共0.1%
        
        // 分配概率并添加到抽奖池
        foreach (int itemID in commonItems)
        {
            float prob = commonItems.Count > 0 ? commonTotalProb / commonItems.Count : 0f;
            caishenUI.itemPool.Add(new CaishenPoolItem { itemID = itemID, probability = prob });
        }
        
        foreach (int itemID in rareItems)
        {
            float prob = rareItems.Count > 0 ? rareTotalProb / rareItems.Count : 0f;
            caishenUI.itemPool.Add(new CaishenPoolItem { itemID = itemID, probability = prob });
        }
        
        foreach (int itemID in epicItems)
        {
            float prob = epicItems.Count > 0 ? epicTotalProb / epicItems.Count : 0f;
            caishenUI.itemPool.Add(new CaishenPoolItem { itemID = itemID, probability = prob });
        }
        
        foreach (int itemID in legendaryItems)
        {
            float prob = legendaryItems.Count > 0 ? legendaryTotalProb / legendaryItems.Count : 0f;
            caishenUI.itemPool.Add(new CaishenPoolItem { itemID = itemID, probability = prob });
        }
        
        foreach (int itemID in mythicItems)
        {
            float prob = mythicItems.Count > 0 ? mythicTotalProb / mythicItems.Count : 0f;
            caishenUI.itemPool.Add(new CaishenPoolItem { itemID = itemID, probability = prob });
        }
        
        Debug.Log($"[WorshipCaishenUIEditor] 自动导入完成！");
        Debug.Log($"[WorshipCaishenUIEditor] 普通物品: {commonItems.Count}个，每个{(commonTotalProb / Mathf.Max(1, commonItems.Count)):F3}%");
        Debug.Log($"[WorshipCaishenUIEditor] 稀有物品: {rareItems.Count}个，每个{(rareTotalProb / Mathf.Max(1, rareItems.Count)):F3}%");
        Debug.Log($"[WorshipCaishenUIEditor] 史诗物品: {epicItems.Count}个，每个{(epicTotalProb / Mathf.Max(1, epicItems.Count)):F3}%");
        Debug.Log($"[WorshipCaishenUIEditor] 传说物品: {legendaryItems.Count}个，每个{(legendaryTotalProb / Mathf.Max(1, legendaryItems.Count)):F3}%");
        Debug.Log($"[WorshipCaishenUIEditor] 无双物品: {mythicItems.Count}个，每个{(mythicTotalProb / Mathf.Max(1, mythicItems.Count)):F3}%");
        
        EditorUtility.DisplayDialog("导入完成", 
            $"成功导入 {caishenUI.itemPool.Count} 个物品！\n\n" +
            $"普通物品: {commonItems.Count}个\n" +
            $"稀有物品: {rareItems.Count}个\n" +
            $"史诗物品: {epicItems.Count}个\n" +
            $"传说物品: {legendaryItems.Count}个\n" +
            $"无双物品: {mythicItems.Count}个", "确定");
    }
    
    /// <summary>
    /// 解析Item.json文件
    /// </summary>
    private List<ItemConfigData> ParseItemJson(string jsonContent)
    {
        try
        {
            // JSON是直接的数组格式
            if (jsonContent.Trim().StartsWith("["))
            {
                // 包装成对象格式以便JsonUtility解析
                string wrappedJson = "{\"items\":" + jsonContent + "}";
                var wrapper = JsonUtility.FromJson<ItemConfigWrapper>(wrappedJson);
                return wrapper.items;
            }
            else
            {
                Debug.LogError("[WorshipCaishenUIEditor] JSON格式不正确，期望数组格式");
                return null;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[WorshipCaishenUIEditor] JSON解析失败: {e.Message}");
            return null;
        }
    }
    
    /// <summary>
    /// JSON数据结构
    /// </summary>
    [System.Serializable]
    private class ItemConfigWrapper
    {
        public List<ItemConfigData> items;
    }
    
    [System.Serializable]
    private class ItemConfigData
    {
        public int ID;
        public string Name;
        public string DisplayName;
        public string Description;
        public string Type;
        public string SubType;
        public string Rarity;
        public int MaxStack;
        public bool CanUse;
        public string UseType;
        public string UseTarget;
        public string IconPath;
        public int SellPrice;
        public int BuyPrice;
        public int EffectValue;
        public string EffectData;
        public string ObtainMethods;
        public string ObtainDescription;
    }
}
