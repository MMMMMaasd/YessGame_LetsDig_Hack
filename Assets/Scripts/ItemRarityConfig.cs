using System.Collections.Generic;
using UnityEngine;
using ItemSystem;

/// <summary>
/// 单个物品稀有度的显示配置
/// </summary>
[System.Serializable]
public class ItemRarityDisplayData
{
    [Header("物品稀有度显示配置")]
    public ItemRarity rarity;           // 稀有度枚举
    public Color backgroundColor = Color.white;  // 背景颜色
    public string displayName;          // 显示名称
    
    public ItemRarityDisplayData(ItemRarity rarity)
    {
        this.rarity = rarity;
        this.backgroundColor = Color.white;
        this.displayName = rarity.ToString();
    }
}

/// <summary>
/// 物品稀有度配置资产 - ScriptableObject
/// </summary>
[CreateAssetMenu(fileName = "ItemRarityConfig", menuName = "Game/Item Rarity Config", order = 2)]
public class ItemRarityConfig : ScriptableObject
{
    [Header("物品稀有度配置列表")]
    [SerializeField] private List<ItemRarityDisplayData> rarityConfigs = new List<ItemRarityDisplayData>();
    
    /// <summary>
    /// 初始化配置列表 - 在Inspector中可以调用
    /// </summary>
    [ContextMenu("Initialize Item Rarity Configs")]
    public void InitializeConfigs()
    {
        rarityConfigs.Clear();
        
        // 自动添加所有稀有度枚举值并设置默认颜色
        foreach (ItemRarity rarity in System.Enum.GetValues(typeof(ItemRarity)))
        {
            var config = new ItemRarityDisplayData(rarity);
            
            // 设置默认颜色 - 按照用户要求的颜色标准
            switch (rarity)
            {
                case ItemRarity.Common:
                    config.backgroundColor = Color.white; // 普通 - 白色
                    config.displayName = "普通";
                    break;
                case ItemRarity.Rare:
                    config.backgroundColor = new Color(0.38f, 0.64f, 1f, 1f); // 稀有/下品 - 蓝色  
                    config.displayName = "稀有";
                    break;
                case ItemRarity.Epic:
                    config.backgroundColor = new Color(0.5f, 0.3f, 1f, 1f); // 史诗/中品 - 紫色
                    config.displayName = "史诗";
                    break;
                case ItemRarity.Legendary:
                    config.backgroundColor = new Color(1f, 0.87f, 0.14f, 1f); // 传说/上品 - 橙色
                    config.displayName = "传说";
                    break;
                case ItemRarity.Mythic:
                    config.backgroundColor = new Color(1f, 0.35f, 0.35f, 1f); // 无双/极品 - 红色
                    config.displayName = "无双";
                    break;
            }
            
            rarityConfigs.Add(config);
        }
        
        Debug.Log($"已初始化 {rarityConfigs.Count} 个物品稀有度配置");
    }
    
    /// <summary>
    /// 根据稀有度获取配置数据
    /// </summary>
    public ItemRarityDisplayData GetRarityConfig(ItemRarity rarity)
    {
        // Debug.Log($"[ItemRarityConfig] 查找稀有度配置: {rarity}, 配置数量: {rarityConfigs.Count}");
        
        foreach (var config in rarityConfigs)
        {
            if (config.rarity == rarity)
            {
                // Debug.Log($"[ItemRarityConfig] 找到配置: {rarity} -> 颜色: {config.backgroundColor}");
                return config;
            }
        }
        
        Debug.LogWarning($"[ItemRarityConfig] 未找到稀有度配置: {rarity}，返回默认配置");
        return new ItemRarityDisplayData(rarity);
    }
    
    /// <summary>
    /// 根据稀有度获取背景颜色
    /// </summary>
    public Color GetRarityColor(ItemRarity rarity)
    {
        var config = GetRarityConfig(rarity);
        return config.backgroundColor;
    }
    
    /// <summary>
    /// 根据稀有度获取显示名称
    /// </summary>
    public string GetRarityDisplayName(ItemRarity rarity)
    {
        var config = GetRarityConfig(rarity);
        return config.displayName;
    }
}
