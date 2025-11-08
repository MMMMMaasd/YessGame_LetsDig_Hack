using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 单个品阶的显示配置
/// </summary>
[System.Serializable]
public class RarityDisplayData
{
    [Header("品阶显示配置")]
    public TreasureRarity rarity;           // 品阶枚举
    public Sprite backgroundTag;            // 背景标签图片
    public Sprite treasureNameTag;          // 宝物名称品阶标签图片
    public Color color = Color.white;       // 品阶颜色
    
    public RarityDisplayData(TreasureRarity rarity)
    {
        this.rarity = rarity;
        this.backgroundTag = null;
        this.treasureNameTag = null;
        this.color = Color.white;
    }
}

/// <summary>
/// 品阶配置资产 - ScriptableObject
/// </summary>
[CreateAssetMenu(fileName = "RarityConfig", menuName = "Game/Rarity Config", order = 1)]
public class RarityConfig : ScriptableObject
{
    [Header("宝物品阶配置列表")]
    [SerializeField] private List<RarityDisplayData> rarityConfigs = new List<RarityDisplayData>();
    
    /// <summary>
    /// 初始化配置列表 - 在Inspector中可以调用
    /// </summary>
    [ContextMenu("Initialize Rarity Configs")]
    public void InitializeConfigs()
    {
        rarityConfigs.Clear();
        
        // 自动添加所有品阶枚举值
        foreach (TreasureRarity rarity in System.Enum.GetValues(typeof(TreasureRarity)))
        {
            rarityConfigs.Add(new RarityDisplayData(rarity));
        }
        
        Debug.Log($"已初始化 {rarityConfigs.Count} 个品阶配置");
    }
    
    /// <summary>
    /// 根据品阶获取配置数据
    /// </summary>
    public RarityDisplayData GetRarityConfig(TreasureRarity rarity)
    {
        Debug.Log($"[RarityConfig] 查找稀有度配置: {rarity}, 配置数量: {rarityConfigs.Count}");
        
        foreach (var config in rarityConfigs)
        {
            Debug.Log($"[RarityConfig] 检查配置: 配置稀有度={config.rarity}, 目标稀有度={rarity}, 匹配={config.rarity == rarity}");
            if (config.rarity == rarity)
            {
                Debug.Log($"[RarityConfig] 找到匹配配置: {rarity} -> 颜色: {config.color}");
                return config;
            }
        }
        
        // 如果没找到，返回默认配置
        Debug.LogWarning($"未找到品阶 {rarity} 的配置，返回默认配置");
        return new RarityDisplayData(rarity);
    }
    
    /// <summary>
    /// 获取所有配置的只读列表
    /// </summary>
    public IReadOnlyList<RarityDisplayData> GetAllConfigs()
    {
        return rarityConfigs.AsReadOnly();
    }
    
    /// <summary>
    /// 验证配置完整性
    /// </summary>
    public bool ValidateConfigs()
    {
        var allRarities = System.Enum.GetValues(typeof(TreasureRarity));
        
        foreach (TreasureRarity rarity in allRarities)
        {
            bool found = false;
            foreach (var config in rarityConfigs)
            {
                if (config.rarity == rarity)
                {
                    found = true;
                    break;
                }
            }
            
            if (!found)
            {
                Debug.LogError($"缺少品阶 {rarity} 的配置");
                return false;
            }
        }
        
        return true;
    }
}

