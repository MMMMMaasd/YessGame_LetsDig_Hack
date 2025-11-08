using System;
using System.Collections.Generic;
using UnityEngine;

namespace ItemSystem
{
    /// <summary>
    /// 物品配置数据 - ItemSystem内部使用的物品配置
    /// </summary>
    [Serializable]
    public class ItemConfig
    {
        public int ID;
        public string Name;
        public string DisplayName;
        public string Description;
        public ItemType Type;
        public string SubType;
        public ItemRarity Rarity;
        public int MaxStack;
        public bool CanUse;
        public ItemUseType UseType;
        public string UseTarget;
        public string IconPath;
        public int SellPrice;
        public int BuyPrice;
        public int EffectValue;
        public string EffectData; // JSON格式的效果数据

        // 解析效果数据（简化版，使用Unity JsonUtility）
        public Dictionary<string, string> GetEffectData()
        {
            var result = new Dictionary<string, string>();
            
            if (string.IsNullOrEmpty(EffectData))
                return result;

            try
            {
                // 简化的JSON解析，支持基本的key-value对
                var cleanJson = EffectData.Replace("\"", "").Replace("{", "").Replace("}", "");
                var pairs = cleanJson.Split(',');
                
                foreach (var pair in pairs)
                {
                    var keyValue = pair.Split(':');
                    if (keyValue.Length == 2)
                    {
                        result[keyValue[0].Trim()] = keyValue[1].Trim();
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"解析物品效果数据失败: {Name}, 错误: {e.Message}");
            }
            
            return result;
        }
    }

    /// <summary>
    /// 玩家物品实例 - 玩家背包中的具体物品
    /// </summary>
    [Serializable]
    public class PlayerItem
    {
        public int ItemID;
        public int Quantity;
        public long ObtainTime; // 获得时间
        public string CustomDataJson; // 自定义数据的JSON字符串

        public PlayerItem(int itemId, int quantity)
        {
            ItemID = itemId;
            Quantity = quantity;
            ObtainTime = DateTime.Now.ToBinary();
            CustomDataJson = "{}";
        }
    }

    /// <summary>
    /// 物品使用结果
    /// </summary>
    [Serializable]
    public class ItemUseResult
    {
        public bool Success;
        public string Message;
        public List<ItemReward> Rewards; // 使用后获得的奖励
        public string EffectDataJson; // 效果数据的JSON字符串

        public ItemUseResult()
        {
            Rewards = new List<ItemReward>();
            EffectDataJson = "{}";
        }
    }

    /// <summary>
    /// 物品奖励
    /// </summary>
    [Serializable]
    public class ItemReward
    {
        public int ItemID;
        public int Amount;
        public string Description;

        public ItemReward(int itemId, int amount, string description = "")
        {
            ItemID = itemId;
            Amount = amount;
            Description = description;
        }
    }

    // 枚举定义
    public enum ItemType
    {
        Currency,    // 货币类（金币、钻石、体力）
        Material,    // 材料类（木材、石头，不包括碎片）
        Fragment,    // 碎片合成类（各种宝物碎片）
        Consumable,  // 消耗品（药水、宝箱、卡片）
        Equipment,   // 装备类（武器、防具）
        Special      // 特殊类（VIP卡、特权道具）
    }

    public enum ItemRarity
    {
        Common,      // 普通（白色）
        Rare,        // 稀有/下品（蓝色）
        Epic,        // 史诗/中品（紫色）
        Legendary,   // 传说/上品（橙色）
        Mythic       // 无双/极品（红色）
    }

    public enum ItemUseType
    {
        None,        // 不可使用
        Immediate,   // 立即使用（直接生效）
        SpecialUI,   // 特定界面使用
        Synthesis    // 用于合成
    }

    /// <summary>
    /// 物品效果类型
    /// </summary>
    public enum ItemEffectType
    {
        AddResource,      // 添加资源
        AddBuff,          // 添加增益效果
        UnlockFeature,    // 解锁功能
        RandomReward,     // 随机奖励
        Enhancement,      // 强化效果
        Synthesis         // 合成效果
    }
}

/// <summary>
/// 合成效果数据（用于解析EffectData JSON）
/// </summary>
[System.Serializable]
public class SynthesisEffectData
{
    public int requiredAmount;     // 需要的碎片数量
    public string resultTreasureID; // 合成结果宝物ID
    public string resultName;      // 合成结果宝物名称
}

/// <summary>
/// 功德簿效果数据（用于解析EffectData JSON）
/// </summary>
[System.Serializable]
public class MeritBookEffectData
{
    public int meritPoints;        // 提供的功德点数
}

/// <summary>
/// 锄头图纸效果数据（用于解析EffectData JSON）
/// </summary>
[System.Serializable]
public class PickaxeBlueprintEffectData
{
    public int requiredAmount;     // 需要的图纸数量
    public int resultPickaxeID;    // 合成结果锄头ID
    public string resultName;      // 合成结果锄头名称
}

/// <summary>
/// 物品合成效果数据（用于解析EffectData JSON，如锄头图纸残页 -> 锄头图纸）
/// </summary>
[System.Serializable]
public class ItemSynthesisEffectData
{
    public int requiredAmount;     // 需要的材料数量
    public int resultItemID;       // 合成结果物品ID
    public string resultName;      // 合成结果物品名称
}

/// <summary>
/// 通用宝箱效果数据（用于解析EffectData JSON）
/// </summary>
[System.Serializable]
public class BoxEffectData
{
    public string boxType;                    // 宝箱类型（可选，用于特殊处理）
    public BoxPossibleItem[] possibleItems;   // 可能获得的物品列表
}

/// <summary>
/// 宝箱可能获得的物品配置
/// </summary>
[System.Serializable]
public class BoxPossibleItem
{
    public int itemID;        // 物品ID
    public int minAmount;     // 最小数量
    public int maxAmount;     // 最大数量
    public float probability; // 抽中概率（百分比，如33.33表示33.33%）
    
    // 构造函数，支持固定数量（minAmount = maxAmount = amount）
    public BoxPossibleItem(int itemID, int amount, float probability)
    {
        this.itemID = itemID;
        this.minAmount = amount;
        this.maxAmount = amount;
        this.probability = probability;
    }
    
    public BoxPossibleItem(int itemID, int minAmount, int maxAmount, float probability)
    {
        this.itemID = itemID;
        this.minAmount = minAmount;
        this.maxAmount = maxAmount;
        this.probability = probability;
    }
}

/// <summary>
/// 金币包效果数据（用于解析EffectData JSON）
/// </summary>
[System.Serializable]
public class GoldPackEffectData
{
    public int goldAmount;  // 提供的金币数量
}
