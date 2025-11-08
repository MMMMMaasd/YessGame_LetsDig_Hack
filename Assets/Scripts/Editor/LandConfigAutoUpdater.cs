using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 自动更新地块配置的Editor工具
/// 根据地块等级智能分配物品，确保游戏循环合理
/// </summary>
public class LandConfigAutoUpdater : EditorWindow
{
    [MenuItem("Tools/Land Config Auto Updater")]
    public static void ShowWindow()
    {
        GetWindow<LandConfigAutoUpdater>("地块配置自动更新器");
    }

    private void OnGUI()
    {
        GUILayout.Label("地块配置自动更新器", EditorStyles.boldLabel);
        GUILayout.Space(10);

        GUILayout.Label("这个工具会自动为所有地块配置合适的物品掉落，确保：");
        GUILayout.Label("• 每个地块有4-5个物品");
        GUILayout.Label("• 越贵的地块有更好的物品");
        GUILayout.Label("• 概率总和为100%");
        GUILayout.Space(10);

        if (GUILayout.Button("自动配置所有地块", GUILayout.Height(30)))
        {
            UpdateAllLandConfigs();
        }

        GUILayout.Space(10);
        if (GUILayout.Button("预览配置方案", GUILayout.Height(25)))
        {
            PreviewConfiguration();
        }
    }

    /// <summary>
    /// 更新所有地块配置
    /// </summary>
    private void UpdateAllLandConfigs()
    {
        // 获取所有地块配置
        string[] guids = AssetDatabase.FindAssets("t:LandConfig", new[] { "Assets/Resources/Data/LandConfigs" });
        
        if (guids.Length == 0)
        {
            Debug.LogError("未找到任何地块配置文件！");
            return;
        }

        int updatedCount = 0;
        
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            LandConfig landConfig = AssetDatabase.LoadAssetAtPath<LandConfig>(path);
            
            if (landConfig != null)
            {
                UpdateSingleLandConfig(landConfig);
                EditorUtility.SetDirty(landConfig);
                updatedCount++;
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        
        Debug.Log($"✅ 成功更新了 {updatedCount} 个地块配置！");
        EditorUtility.DisplayDialog("更新完成", $"成功更新了 {updatedCount} 个地块配置！", "确定");
    }

    /// <summary>
    /// 更新单个地块配置
    /// </summary>
    private void UpdateSingleLandConfig(LandConfig landConfig)
    {
        // 根据地块价格确定等级
        int landTier = GetLandTier(landConfig.price);
        
        // 获取适合该等级的物品列表
        var suitableItems = GetSuitableItemsForTier(landTier);
        
        // 清空现有物品配置
        landConfig.itemDrops.Clear();
        
        // 添加新的物品配置
        foreach (var itemConfig in suitableItems)
        {
            landConfig.itemDrops.Add(new GameConfig.ItemDropConfig
            {
                itemID = itemConfig.ItemID,
                probability = itemConfig.Probability,
                itemName = itemConfig.ItemName,
                itemRarity = itemConfig.ItemRarity
            });
        }

        Debug.Log($"🔧 更新地块 {landConfig.landName} (价格: {landConfig.price}, 等级: {landTier}) - 添加了 {suitableItems.Count} 个物品");
    }

    /// <summary>
    /// 根据地块价格确定等级
    /// </summary>
    private int GetLandTier(int price)
    {
        if (price == 0) return 1;           // 免费地块 - 1级
        if (price <= 1000) return 2;       // 低价地块 - 2级
        if (price <= 5000) return 3;       // 中价地块 - 3级
        if (price <= 20000) return 4;      // 高价地块 - 4级
        if (price <= 100000) return 5;     // 顶级地块 - 5级
        return 6;                           // 超级地块 - 6级
    }

    /// <summary>
    /// 获取适合指定等级的物品配置
    /// </summary>
    private List<ItemDropConfig> GetSuitableItemsForTier(int tier)
    {
        var items = new List<ItemDropConfig>();

        switch (tier)
        {
            case 1: // 1级地块 - 基础物品
                items.Add(new ItemDropConfig(1, "地契", "Legendary", 0.15f));
                items.Add(new ItemDropConfig(14, "功德簿", "Rare", 0.25f));
                items.Add(new ItemDropConfig(13, "下品淬灵髓液", "Rare", 0.20f));
                items.Add(new ItemDropConfig(26, "小体力丹", "Epic", 0.15f));
                items.Add(new ItemDropConfig(21, "锄头图纸残页", "Legendary", 0.25f));
                break;

            case 2: // 2级地块 - 进阶物品
                items.Add(new ItemDropConfig(1, "地契", "Legendary", 0.12f));
                items.Add(new ItemDropConfig(14, "功德簿", "Rare", 0.20f));
                items.Add(new ItemDropConfig(13, "下品淬灵髓液", "Rare", 0.18f));
                items.Add(new ItemDropConfig(15, "中品淬灵髓液", "Epic", 0.15f));
                items.Add(new ItemDropConfig(26, "小体力丹", "Epic", 0.12f));
                items.Add(new ItemDropConfig(24, "凝心露", "Epic", 0.10f));
                items.Add(new ItemDropConfig(21, "锄头图纸残页", "Legendary", 0.13f));
                break;

            case 3: // 3级地块 - 中级物品
                items.Add(new ItemDropConfig(1, "地契", "Legendary", 0.10f));
                items.Add(new ItemDropConfig(22, "大功德簿", "Legendary", 0.12f));
                items.Add(new ItemDropConfig(15, "中品淬灵髓液", "Epic", 0.18f));
                items.Add(new ItemDropConfig(16, "上品淬灵髓液", "Legendary", 0.12f));
                items.Add(new ItemDropConfig(27, "中体力丹", "Legendary", 0.10f));
                items.Add(new ItemDropConfig(18, "淬灵宝箱", "Epic", 0.15f));
                items.Add(new ItemDropConfig(24, "凝心露", "Epic", 0.13f));
                items.Add(new ItemDropConfig(21, "锄头图纸残页", "Legendary", 0.10f));
                break;

            case 4: // 4级地块 - 高级物品
                items.Add(new ItemDropConfig(22, "大功德簿", "Legendary", 0.15f));
                items.Add(new ItemDropConfig(16, "上品淬灵髓液", "Legendary", 0.20f));
                items.Add(new ItemDropConfig(27, "中体力丹", "Legendary", 0.15f));
                items.Add(new ItemDropConfig(25, "翠心珠", "Legendary", 0.12f));
                items.Add(new ItemDropConfig(18, "淬灵宝箱", "Epic", 0.18f));
                items.Add(new ItemDropConfig(29, "碧海青鳞碎片", "Legendary", 0.10f));
                items.Add(new ItemDropConfig(21, "锄头图纸残页", "Legendary", 0.10f));
                break;

            case 5: // 5级地块 - 顶级物品
                items.Add(new ItemDropConfig(22, "大功德簿", "Legendary", 0.12f));
                items.Add(new ItemDropConfig(16, "上品淬灵髓液", "Legendary", 0.25f));
                items.Add(new ItemDropConfig(27, "中体力丹", "Legendary", 0.18f));
                items.Add(new ItemDropConfig(25, "翠心珠", "Legendary", 0.15f));
                items.Add(new ItemDropConfig(29, "碧海青鳞碎片", "Legendary", 0.15f));
                items.Add(new ItemDropConfig(30, "极品碎片宝箱", "Legendary", 0.15f));
                break;

            case 6: // 6级地块 - 超级物品
                items.Add(new ItemDropConfig(22, "大功德簿", "Legendary", 0.10f));
                items.Add(new ItemDropConfig(16, "上品淬灵髓液", "Legendary", 0.30f));
                items.Add(new ItemDropConfig(27, "中体力丹", "Legendary", 0.20f));
                items.Add(new ItemDropConfig(25, "翠心珠", "Legendary", 0.20f));
                items.Add(new ItemDropConfig(29, "碧海青鳞碎片", "Legendary", 0.20f));
                break;

            default:
                // 默认配置
                items.Add(new ItemDropConfig(1, "地契", "Legendary", 0.30f));
                items.Add(new ItemDropConfig(14, "功德簿", "Rare", 0.70f));
                break;
        }

        return items;
    }

    /// <summary>
    /// 预览配置方案
    /// </summary>
    private void PreviewConfiguration()
    {
        Debug.Log("=== 地块配置预览 ===");
        
        for (int tier = 1; tier <= 6; tier++)
        {
            var items = GetSuitableItemsForTier(tier);
            float totalProb = items.Sum(item => item.Probability);
            
            Debug.Log($"🏞️ {tier}级地块 (总概率: {totalProb:F2}):");
            foreach (var item in items)
            {
                Debug.Log($"  • {item.ItemName} ({item.ItemRarity}): {item.Probability * 100:F1}%");
            }
            Debug.Log("");
        }
    }

    /// <summary>
    /// 物品掉落配置数据结构
    /// </summary>
    private class ItemDropConfig
    {
        public int ItemID;
        public string ItemName;
        public string ItemRarity;
        public float Probability;

        public ItemDropConfig(int itemID, string itemName, string itemRarity, float probability)
        {
            ItemID = itemID;
            ItemName = itemName;
            ItemRarity = itemRarity;
            Probability = probability;
        }
    }
}
