using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 物品实例类，类似TreasureInstance，用于在地块中生成和显示物品
/// </summary>
[System.Serializable]
public class ItemInstance
{
    [Header("基本信息")]
    public int ItemID; // 物品ID
    public int Amount = 1; // 物品数量，默认为1
    
    [Header("状态信息")]
    public List<Vector2Int> AbsoluteShape; // 放置在地块上的绝对坐标（通常是1x1）
    public bool IsInLand; // 是否在地块中
    public bool IsInInventory; // 是否在玩家仓库中
    public bool IsDug; // 是否已被挖出
    
    [Header("显示信息")]
    public string DisplayName; // 显示名称（运行时填充）
    public string Rarity; // 稀有度信息（运行时填充）
    
    /// <summary>
    /// 动态获取物品配置（从表驱动系统）
    /// </summary>
    public ConfigSystem.ItemConfig Config 
    { 
        get 
        {
            if (ItemID <= 0)
                return null;
                
            // 通过ConfigManager获取物品配置
            var config = ConfigSystem.ConfigManager.Instance?.GetItemConfig(ItemID);
            if (config == null)
            {
                Debug.LogWarning($"[ItemInstance] 无法找到物品配置: {ItemID}");
            }
            return config;
        }
    }
    
    /// <summary>
    /// 默认构造函数（用于序列化）
    /// </summary>
    public ItemInstance()
    {
        AbsoluteShape = new List<Vector2Int>();
    }
    
    /// <summary>
    /// 构造函数
    /// </summary>
    /// <param name="itemID">物品ID</param>
    /// <param name="amount">数量</param>
    public ItemInstance(int itemID, int amount = 1)
    {
        ItemID = itemID;
        Amount = amount;
        IsInLand = false;
        IsInInventory = true;
        IsDug = true;
        AbsoluteShape = new List<Vector2Int>();
        
        // 初始化显示信息
        ResolveItemInfo();
    }
    
    /// <summary>
    /// 解析物品信息（运行时填充显示数据）
    /// </summary>
    public void ResolveItemInfo()
    {
        if (ItemID <= 0) 
        {
            DisplayName = "未知物品";
            Rarity = "未知";
            return;
        }
        
        var config = Config;
        if (config != null)
        {
            DisplayName = config.DisplayName;
            Rarity = config.Rarity;
        }
        else
        {
            DisplayName = $"物品ID:{ItemID}";
            Rarity = "未知";
        }
    }
    
    /// <summary>
    /// 获取物品形状（物品默认为1x1）
    /// </summary>
    public List<Vector2Int> GetShape()
    {
        // 物品默认为1x1大小
        return new List<Vector2Int> { Vector2Int.zero };
    }
    
    /// <summary>
    /// 获取物品颜色（根据稀有度）
    /// </summary>
    public Color GetRarityColor()
    {
        // 使用新的物品稀有度配置系统
        if (GameConfigManager.Instance != null && GameConfigManager.Instance.IsItemRarityConfigInitialized())
        {
            var config = Config;
            if (config != null)
            {
                ItemSystem.ItemRarity itemRarity = config.GetRarity();
                return GameConfigManager.Instance.GetItemRarityColor(itemRarity);
            }
        }
        
        // 回退到硬编码颜色系统 - 兼容多种稀有度名称
        return Rarity?.ToLower() switch
        {
            "common" or "普通" => Color.white, // 普通 - 白色
            "rare" or "稀有" or "下品" => Color.blue, // 稀有/下品 - 蓝色
            "epic" or "史诗" or "中品" => Color.magenta, // 史诗/中品 - 紫色
            "legendary" or "传说" or "上品" => new Color(1f, 0.5f, 0f, 1f), // 传说/上品 - 橙色
            "mythic" or "神话" or "无双" or "极品" => Color.red, // 无双/极品 - 红色
            _ => Color.white // 默认白色
        };
    }
    
    /// <summary>
    /// 设置在地块中的位置
    /// </summary>
    /// <param name="position">地块中的位置</param>
    public void SetLandPosition(Vector2Int position)
    {
        AbsoluteShape.Clear();
        AbsoluteShape.Add(position);
        IsInLand = true;
        IsInInventory = false;
        IsDug = false;
    }
    
    /// <summary>
    /// 标记为已挖出
    /// </summary>
    public void MarkAsDug()
    {
        IsDug = true;
        IsInLand = false;
        IsInInventory = true;
    }
    
    /// <summary>
    /// 调试信息
    /// </summary>
    public override string ToString()
    {
        string posStr = AbsoluteShape != null && AbsoluteShape.Count > 0 
            ? string.Join("|", AbsoluteShape) 
            : "无位置";
        return $"{DisplayName}({ItemID}) x{Amount} 位置:{posStr} 状态:{(IsDug ? "已挖" : "未挖")}";
    }
}
