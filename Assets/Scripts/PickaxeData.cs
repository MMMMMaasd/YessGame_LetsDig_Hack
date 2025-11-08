using System;
using UnityEngine;

// 使用统一的稀有度枚举
// public enum PickaxeRarity { 普通, 稀有, 史诗, 传说 }

[System.Serializable]
public class PickaxeData
{
    [Header("基础信息")]
    [Tooltip("锄头的唯一标识符，不能重复")]
    public int PickaxeID;
    
    [Tooltip("锄头实例的唯一标识符，用于区分相同ID的不同实例")]
    public int InstanceID;
    
    [Tooltip("锄头的显示名称")]
    public string Name;
    
    [TextArea(2, 4)]
    [Tooltip("锄头的描述信息")]
    public string Desc;
    
    [Header("属性设置")]
    [Tooltip("锄头的稀有度等级")]
    public TreasureRarity Rarity;
    
    [Min(0)]
    [Tooltip("购买所需的锄头图纸数量，通常等于挖掘力数值，最小值为0")]
    public int Price;
    
    [Min(1)]
    [Tooltip("挖掘力，影响挖掘效果，最小值为1")]
    public int Power;
    
    [Min(0)]
    [Tooltip("锄头价值，用于身价系统计算")]
    public int Value; // 锄头价值（用于身价系统）
    
    [Header("视觉设置")]
    [Tooltip("锄头的图标，用于UI显示")]
    public Sprite Icon;
    
    [Header("运行时数据 - 请勿手动编辑")]
    [HideInInspector]
    public int OwnedCount = 0; // 玩家拥有数量
    [HideInInspector]
    public int TotalOwnedCount = 0; // 总拥有数量（用于锄头界面）
    [HideInInspector]
    public int EquippedCount = 0; // 已装备数量（用于锄头界面）
}

// 扩展方法，获取稀有度的中文显示名称
// 使用统一的稀有度扩展方法
// public static class PickaxeRarityExtensions
// {
//     public static string GetDisplayName(this PickaxeRarity rarity)
//     {
//         return rarity switch
//         {
//             PickaxeRarity.普通 => "普通",
//             PickaxeRarity.稀有 => "稀有",
//             PickaxeRarity.史诗 => "史诗",
//             PickaxeRarity.传说 => "传说",
//             _ => rarity.ToString()
//         };
//     }
// } 