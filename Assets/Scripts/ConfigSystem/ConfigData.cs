using System;
using System.Collections.Generic;
using UnityEngine;

namespace ConfigSystem
{
    // 配置数据基类
    [Serializable]
    public abstract class ConfigDataBase
    {
        public int ID;
        public string Name;
        public string DisplayName;
        public string Description;
    }

    // 资源配置
    [Serializable]
    public class ResourceConfig : ConfigDataBase
    {
        public int MaxValue;
        public int InitialValue;
        public string IconPath;
        public string Type;
    }

    // 建筑配置
    [Serializable]
    public class BuildingConfig : ConfigDataBase
    {
        public int Level;
        public int CostGold;
        public int CostWood;
        public int CostStone;
        public int CostIron;
        public int UpgradeTimeSec;
        public int ProduceResourceID;
        public int ProduceAmount;
        public int ProduceIntervalSec;
        public int UnlockLevel;
        public int MaxLevel;
        public string BuildingType;

        // 获取建筑成本
        public Dictionary<int, int> GetCosts()
        {
            var costs = new Dictionary<int, int>();
            if (CostGold > 0) costs[1] = CostGold;  // 金币ID=1
            if (CostWood > 0) costs[4] = CostWood;  // 木材ID=4
            if (CostStone > 0) costs[5] = CostStone; // 石头ID=5
            if (CostIron > 0) costs[6] = CostIron;  // 铁矿ID=6
            return costs;
        }
    }

    // 装备配置
    [Serializable]
    public class EquipmentConfig : ConfigDataBase
    {
        public string Type;
        public string Rarity;
        public int Level;
        public int PriceGold;
        public int PriceDiamond;
        public int AttackPower;
        public int DefensePower;
        public string SpecialEffect;
        public string IconPath;
        public int UnlockLevel;
        public int EffectValue;

        // 获取装备价格
        public Dictionary<int, int> GetPrices()
        {
            var prices = new Dictionary<int, int>();
            if (PriceGold > 0) prices[1] = PriceGold;     // 金币ID=1
            if (PriceDiamond > 0) prices[2] = PriceDiamond; // 钻石ID=2
            return prices;
        }
    }

    // 掉落物品
    [Serializable]
    public class DropItem
    {
        public int ItemID;
        public int MinAmount;
        public int MaxAmount;
        public int DropRate;
    }

    // 掉落表配置
    [Serializable]
    public class DropTableConfig : ConfigDataBase
    {
        public List<DropItem> DropItems;
        public int MinPlayerLevel;
        public int MaxPlayerLevel;
        public string LandType;
        public string Rarity;

        // 根据概率获取掉落物品
        public List<(int itemId, int amount)> RollDrops()
        {
            var drops = new List<(int, int)>();
            foreach (var item in DropItems)
            {
                if (UnityEngine.Random.Range(0, 100) < item.DropRate)
                {
                    int amount = UnityEngine.Random.Range(item.MinAmount, item.MaxAmount + 1);
                    drops.Add((item.ItemID, amount));
                }
            }
            return drops;
        }
    }

    // 任务奖励物品
    [Serializable]
    public class QuestRewardItem
    {
        public int ItemID;
        public int Amount;
    }

    // 任务配置
    [Serializable]
    public class QuestConfig : ConfigDataBase
    {
        public string Type;
        public string TargetType;
        public int TargetID;
        public int TargetAmount;
        public int RewardGold;
        public int RewardDiamond;
        public List<QuestRewardItem> RewardItems;
        public int UnlockLevel;
        public int PrerequisiteQuest;
        public bool IsRepeatable;
        public int CooldownHours;

        // 获取奖励资源
        public Dictionary<int, int> GetRewards()
        {
            var rewards = new Dictionary<int, int>();
            if (RewardGold > 0) rewards[1] = RewardGold;     // 金币ID=1
            if (RewardDiamond > 0) rewards[2] = RewardDiamond; // 钻石ID=2
            
            if (RewardItems != null)
            {
                foreach (var item in RewardItems)
                {
                    if (rewards.ContainsKey(item.ItemID))
                        rewards[item.ItemID] += item.Amount;
                    else
                        rewards[item.ItemID] = item.Amount;
                }
            }
            
            return rewards;
        }
    }

    // 玩家等级配置
    [Serializable]
    public class PlayerLevelConfig
    {
        public int Level;
        public int RequiredExp;
        public int RewardGold;
        public int RewardDiamond;
        public string UnlockFeatures;
        public int MaxEnergy;
        public int MaxBuildingSlots;
        public int DigPowerBonus;

        // 获取升级奖励
        public Dictionary<int, int> GetLevelUpRewards()
        {
            var rewards = new Dictionary<int, int>();
            if (RewardGold > 0) rewards[1] = RewardGold;     // 金币ID=1
            if (RewardDiamond > 0) rewards[2] = RewardDiamond; // 钻石ID=2
            return rewards;
        }
    }

    // 物品配置
    [Serializable]
    public class ItemConfig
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
        public string ObtainMethods; // 获取途径（分号分隔）
        public string ObtainDescription; // 获取途径详细描述

        // 获取物品类型枚举
        public ItemSystem.ItemType GetItemType()
        {
            return Enum.TryParse<ItemSystem.ItemType>(Type, out var type) ? type : ItemSystem.ItemType.Material;
        }

        // 获取稀有度枚举
        public ItemSystem.ItemRarity GetRarity()
        {
            return Enum.TryParse<ItemSystem.ItemRarity>(Rarity, out var rarity) ? rarity : ItemSystem.ItemRarity.Common;
        }

        // 获取使用类型枚举
        public ItemSystem.ItemUseType GetUseType()
        {
            return Enum.TryParse<ItemSystem.ItemUseType>(UseType, out var useType) ? useType : ItemSystem.ItemUseType.None;
        }
    }

    // 配置索引信息
    [Serializable]
    public class ConfigIndex
    {
        public string version;
        public string export_time;
        public List<string> tables;
        public Dictionary<string, ConfigTableInfo> table_info;
    }

    [Serializable]
    public class ConfigTableInfo
    {
        public int record_count;
        public string file_name;
    }

    [Serializable]
    public class TreasureConfig
    {
        public int ID;
        public string Name;
        public string DisplayName;
        public string Description;
        public string Rarity;
        public int BaseValue;
        public float PassiveIncome;
        public int RequiredFragments;
        public int FragmentItemID;
        public string IconPath;
        public string PartSpritePaths; // 部分精灵路径，用分号分隔
        public string Shape; // JSON格式的形状数据
        public int Quality; // 宝物品质
        public int GoldLevel; // 🆕 赚金等级（影响金币产出速度）
        public int ValueLevel; // 🆕 价值等级（影响宝物身价NetWorth）
        public int Skill1ID; // 技能1 ID
        public int Skill2ID; // 技能2 ID
        public int Skill3ID; // 技能3 ID
        public int Skill4ID; // 技能4 ID
        public int Skill5ID; // 技能5 ID
        public string SpiritIconKey; // 灵魂图标Key（Addressables，Group: TreasureSpirits）
        public bool HasSpirit; // 是否拥有魂灵
        public string BattleType; // 战斗类型（Attack, Defense, Support, Balanced, Agile）
        public bool IsAnimated; // 是否为动态宝物（可动）
        public string AnimatorPath; // Animator控制器路径（Addressables，Group: TreasureAnimators）
        
        // 🆕 宝物图标尺寸配置（针对不同界面）
        public int TreasureUIWidth = 500;   // 宝物界面图标宽度
        public int TreasureUIHeight = 500;  // 宝物界面图标高度
        public int DetailUIWidth = 500;     // 详情界面图标宽度
        public int DetailUIHeight = 500;    // 详情界面图标高度
        public int BattleUIWidth = 500;     // 战斗界面图标宽度
        public int BattleUIHeight = 500;    // 战斗界面图标高度
        public int FormationUIWidth = 120;  // 战斗编队界面图标宽度
        public int FormationUIHeight = 120; // 战斗编队界面图标高度

        // 获取所有技能ID列表
        public List<int> GetSkillIDs()
        {
            var skills = new List<int>();
            if (Skill1ID > 0) skills.Add(Skill1ID);
            if (Skill2ID > 0) skills.Add(Skill2ID);
            if (Skill3ID > 0) skills.Add(Skill3ID);
            if (Skill4ID > 0) skills.Add(Skill4ID);
            if (Skill5ID > 0) skills.Add(Skill5ID);
            return skills;
        }

        // 获取宝物稀有度枚举
        public TreasureRarity GetRarity()
        {
            return System.Enum.TryParse<TreasureRarity>(Rarity, out var rarity) ? rarity : TreasureRarity.凡品;
        }

        // 解析部分精灵路径
        public string[] GetPartSpritePaths()
        {
            if (string.IsNullOrEmpty(PartSpritePaths))
                return new string[0];
            
            return PartSpritePaths.Split(';');
        }

        // 解析形状数据
        public List<Vector2Int> GetShape()
        {
            var shape = new List<Vector2Int>();
            if (!string.IsNullOrEmpty(Shape))
            {
                try
                {
                    // 简化的形状解析，支持 "[(0,0),(1,0)]" 格式
                    var cleanShape = Shape.Replace("[", "").Replace("]", "").Replace("(", "").Replace(")", "");
                    var points = cleanShape.Split(',');
                    
                    for (int i = 0; i < points.Length; i += 2)
                    {
                        if (i + 1 < points.Length)
                        {
                            int x = int.Parse(points[i].Trim());
                            int y = int.Parse(points[i + 1].Trim());
                            shape.Add(new Vector2Int(x, y));
                        }
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"解析宝物形状失败 {Name}: {e.Message}");
                    shape.Add(new Vector2Int(0, 0)); // 默认单格
                }
            }
            else
            {
                shape.Add(new Vector2Int(0, 0)); // 默认单格
            }
            return shape;
        }
    }

    // 指数概率配置
    [Serializable]
    public class ExponentialProbabilityConfigData : ConfigDataBase
    {
        public string ConfigName;
        public float Beta;
        // Description已在基类定义
    }

    // 稀有度系数配置
    [Serializable]
    public class RarityCoefficientData : ConfigDataBase
    {
        public string RarityName;
        public string RarityType; // "Treasure", "Item", "Land"
        public float Coefficient;
        public string ColorHex;   // 🆕 颜色十六进制值，如 #FFD700
        // Description已在基类定义
        
        // 🆕 获取Unity Color
        public Color GetColor()
        {
            if (string.IsNullOrEmpty(ColorHex))
                return Color.white;
                
            Color color;
            if (ColorUtility.TryParseHtmlString(ColorHex, out color))
            {
                return color;
            }
            return Color.white;
        }
    }

    // 全局配置
    [Serializable]
    public class GlobalConfigData : ConfigDataBase
    {
        public string ConfigKey;
        public string ConfigValue;
        // Description已在基类定义
    }
    
    // 公会砍价商人配置
    [Serializable]
    public class GuildBargainMerchantConfig
    {
        public int ID;
        public string GroupName;
        public int Item1ID;
        public int Item1Count;
        public int Item2ID;
        public int Item2Count;
        public int Item3ID;
        public int Item3Count;
        public int Item4ID;
        public int Item4Count;
        public int OriginalPrice;
        public int MinPrice;
        public int MaxBargainers;
        public string Description;
        
        /// <summary>
        /// 获取物品列表
        /// </summary>
        public List<GuildSystem.BargainItemData> GetItems()
        {
            var items = new List<GuildSystem.BargainItemData>();
            
            if (Item1ID > 0 && Item1Count > 0)
                items.Add(new GuildSystem.BargainItemData { itemID = Item1ID, quantity = Item1Count });
            
            if (Item2ID > 0 && Item2Count > 0)
                items.Add(new GuildSystem.BargainItemData { itemID = Item2ID, quantity = Item2Count });
            
            if (Item3ID > 0 && Item3Count > 0)
                items.Add(new GuildSystem.BargainItemData { itemID = Item3ID, quantity = Item3Count });
            
            if (Item4ID > 0 && Item4Count > 0)
                items.Add(new GuildSystem.BargainItemData { itemID = Item4ID, quantity = Item4Count });
            
            return items;
        }
    }
    
    /// <summary>
    /// 宝物技能配置
    /// </summary>
    [Serializable]
    public class TreasureSkillConfig
    {
        public int SkillID;             // 技能ID
        public string SkillName;        // 技能名称
        public string IconKey;          // Addressables图标Key（Group: TreasureSkills）
        public string Description;      // 技能描述
        public string EffectType;       // 效果类型（IncomeBoost, ValueBoost, GoldMultiplier等）
        public float EffectValue1;      // 效果数值1
        public float EffectValue2;      // 效果数值2
    }

    /// <summary>
    /// 墓局2048奖励配置
    /// </summary>
    [Serializable]
    public class Game2048RewardConfig
    {
        public int MergeNumber;         // 合成的数字（128, 256, 512, 1024, 2048）
        public int ItemID;              // 奖励物品ID
        public int Quantity;            // 奖励数量
        public string Description;      // 描述
    }
}
