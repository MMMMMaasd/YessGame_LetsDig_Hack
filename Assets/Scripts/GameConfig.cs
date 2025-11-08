using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "GameConfig", menuName = "Game/GameConfig")]
public class GameConfig : ScriptableObject
{
    [Header("玩家初始设置")]
    public int initialGold = 50000; // 初始金币
    public int initialStamina = 10; // 初始体力
    // initialNetWorth已移除 - 身价现在只基于宝物价值实时计算
    public int initialVisitorCount = 1; // 初始访客数量
    
    [Header("被动收入设置")]
    public float passiveIncomeInterval = 5f; // 访客计算间隔（秒）- 访客多久来一次
    public float visitorIncomeMultiplier = 1f; // 访客收入倍数
    
    [Header("UI刷新设置")]
    public float uiRefreshInterval = 1f; // UI刷新间隔（秒）- 金币显示多久刷新一次
    
    [Header("幸运值系统设置")]
    public List<LuckBonusThreshold> luckBonusThresholds = new List<LuckBonusThreshold>
    {
        new LuckBonusThreshold { threshold = 10, bonus = 0.05f },
        new LuckBonusThreshold { threshold = 20, bonus = 0.10f }
    };
    
    [System.Serializable]
    public class LuckBonusThreshold
    {
        public int threshold; // 幸运值阈值
        public float bonus;   // 概率提升值
    }
    
    [System.Serializable]
    public class TreasureBowlBonusRateTier
    {
        public int maxLevel;      // 最高等级（包含）
        public float bonusRate;   // 收益率
    }
    
    [Header("聚宝盆设置")]
    public int treasureBowlInitialCapacity = 10000; // 聚宝盆初始容量（优化：500→10000，约1小时离线收益）
    public int treasureBowlUpgradeCost = 1000; // 聚宝盆升级基础费用
    public int treasureBowlCapacityIncrease = 3000; // 每级增加的容量（优化：300→3000，随等级指数增长）
    public float treasureBowlBonusRate = 0.2f; // 聚宝盆基础奖励比例（动态调整，见bonusRateTiers）
    
    [Header("聚宝盆等级收益率")]
    [Tooltip("聚宝盆收益率随等级提升而增加")]
    public List<TreasureBowlBonusRateTier> treasureBowlBonusRateTiers = new List<TreasureBowlBonusRateTier>
    {
        new TreasureBowlBonusRateTier { maxLevel = 5, bonusRate = 0.20f },   // 1-5级：20%
        new TreasureBowlBonusRateTier { maxLevel = 10, bonusRate = 0.25f },  // 6-10级：25%
        new TreasureBowlBonusRateTier { maxLevel = 15, bonusRate = 0.30f },  // 11-15级：30%
        new TreasureBowlBonusRateTier { maxLevel = 20, bonusRate = 0.35f },  // 16-20级：35%
        new TreasureBowlBonusRateTier { maxLevel = 25, bonusRate = 0.40f },  // 21-25级：40%
        new TreasureBowlBonusRateTier { maxLevel = int.MaxValue, bonusRate = 0.50f } // 26级+：50%
    };
    
    [Header("展台设置")]
    public int showcaseCount = 10; // 展台数量
    public int pickaxeSlotCount = 9; // 锄头格子数量
    public int defaultPickaxeSlot = 4; // 默认解锁的锄头格子索引
    
    [Header("初始装备设置")]
    public int defaultWallID = 102; // 默认墙体ID
    public int defaultWellID = 101; // 默认井ID
    public int defaultAltarID = 103; // 默认祭坛ID
    public int defaultGateID = 107; // 默认门ID
    
    // 物品掉落配置
    [System.Serializable]
    public class ItemDropConfig
    {
        [Header("物品配置")]
        public int itemID;             // 物品ID (表驱动)
        public float probability;      // 掉落概率 (0.0 - 1.0)
        
        [Header("Debug Info (只读)")]
        public string itemName = "";   // 物品名称 (运行时填充，仅供调试显示)
        public string itemRarity = "";// 物品稀有度 (运行时填充，仅供调试显示)
        
        public ItemDropConfig() { }
        
        public ItemDropConfig(int itemID, float probability)
        {
            this.itemID = itemID;
            this.probability = probability;
        }
        
        /// <summary>
        /// 运行时解析物品信息（用于调试显示）
        /// </summary>
        public void ResolveItemInfo()
        {
            if (itemID <= 0) return;
            
            // 优先从ConfigManager获取
            if (ConfigSystem.ConfigManager.Instance != null && ConfigSystem.ConfigManager.Instance.IsLoaded)
            {
                var itemConfig = ConfigSystem.ConfigManager.Instance.GetItemConfig(itemID);
                if (itemConfig != null)
                {
                    itemName = itemConfig.DisplayName;
                    itemRarity = itemConfig.Rarity;
                    return;
                }
            }
            
            // 回退处理
            itemName = $"物品ID:{itemID}";
            itemRarity = "未知";
        }
        
        /// <summary>
        /// 获取掉落数量（默认为1）
        /// </summary>
        public int GetDropAmount()
        {
            return 1; // 简化为固定掉落1个
        }
    }

    [System.Serializable]
    public class TreasureDropConfig   // 用于抽取宝物的 "宝物"壳子
    {
        [Header("宝物配置")]
        public string treasureID;      // 宝物ID（表驱动）
        [HideInInspector]
        public Treasure treasure;      // 可抽取的宝物（运行时自动设置，不在Inspector显示）
        public float probability;      // 抽取概率 (0.0 - 1.0)
        
        public TreasureDropConfig(string treasureID, float probability)
        {
            this.treasureID = treasureID;
            this.probability = probability;
            ResolveTreasure();
        }

        public TreasureDropConfig(Treasure treasure, float probability)
        {
            this.treasure = treasure;
            this.treasureID = treasure?.Treasure_ID ?? "";
            this.probability = probability;
        }
        
        public TreasureDropConfig() { }
        
        /// <summary>
        /// 通过ID解析宝物实例（表驱动）
        /// </summary>
        public void ResolveTreasure()
        {
            if (!string.IsNullOrEmpty(treasureID))
            {
                // 优先使用TreasureDatabase（运行时）
                if (TreasureDatabase.Instance != null)
                {
                    treasure = TreasureDatabase.Instance.GetTreasureByID(treasureID);
                    if (treasure == null)
                    {
                        Debug.LogWarning($"[TreasureDropConfig] 未找到ID为 {treasureID} 的宝物");
                    }
                    return;
                }
                
                // Editor模式下的回退方案：直接从配置创建Treasure实例
                #if UNITY_EDITOR
                try
                {
                    string jsonPath = System.IO.Path.Combine(UnityEngine.Application.streamingAssetsPath, "Config", "Treasure.json");
                    if (System.IO.File.Exists(jsonPath))
                    {
                        string jsonContent = System.IO.File.ReadAllText(jsonPath);
                        var treasureConfigs = UnityEngine.JsonUtility.FromJson<ConfigSystem.JsonArrayWrapper<ConfigSystem.TreasureConfig>>("{\"items\":" + jsonContent + "}");
                        
                        if (treasureConfigs != null && treasureConfigs.items != null)
                        {
                            var treasureConfig = System.Array.Find(treasureConfigs.items, config => config.Name == treasureID);
                            if (treasureConfig != null)
                            {
                                // 创建临时Treasure实例用于Editor预览
                                treasure = UnityEngine.ScriptableObject.CreateInstance<Treasure>();
                                treasure.Treasure_ID = treasureConfig.Name;
                                treasure.treasureName = treasureConfig.DisplayName;
                                treasure.Description = treasureConfig.Description;
                                treasure.BaseValue = treasureConfig.BaseValue;
                                treasure.PassiveIncome = treasureConfig.PassiveIncome;
                                treasure.Rarity = treasureConfig.GetRarity();
                                treasure.Level = 1;
                                treasure.Shape = treasureConfig.GetShape();
                                treasure.IsInLand = false;
                                treasure.IsInInventory = false;
                                return;
                            }
                        }
                    }
                }
                catch (System.Exception e)
                {
                    UnityEngine.Debug.LogError($"[TreasureDropConfig] Editor模式下解析宝物失败: {e.Message}");
                }
                #endif
                
                Debug.LogWarning($"[TreasureDropConfig] 未找到ID为 {treasureID} 的宝物");
            }
        }
    }
    
    // 在游戏中使用的地块实例
    // 会从 Resources/Data/LandConfigs 中的地块实例 <LandConfig> 转换为 => <LandGradeConfig>
    // 转换方法是 LandConfig 里的 ToLandGradeConfig()
    // 货币类型枚举
    public enum CurrencyType
    {
        Gold,      // 金币
        LandDeed   // 地契
    }
    
    [System.Serializable]
    public class LandGradeConfig
    {
        public string landID = "land_001"; // 地块唯一标识符
        public string landName = "";
        public int rows = 8;
        public int cols = 8;
        public int price = 100;
        public CurrencyType currencyType = CurrencyType.Gold; // 购买货币类型
        
        [Header("宝物抽取配置")]
        public List<TreasureDropConfig> treasureDrops = new List<TreasureDropConfig>();  // 该地块可抽取的宝物列表
        
        [Header("物品掉落配置")]
        public List<ItemDropConfig> itemDrops = new List<ItemDropConfig>();  // 该地块可掉落的物品列表
        // 🚫 已移除 minTreasureCount/maxTreasureCount，使用 minObjectCount/maxObjectCount
        
        [Header("🆕 统一对象池配置")]
        public int minObjectCount = 1;    // 最小对象数量（宝物+物品）
        public int maxObjectCount = 2;    // 最大对象数量（宝物+物品）
        
        /// <summary>
        /// 获取统一对象池（将宝物池和物品池合并）
        /// </summary>
        public List<UnifiedObjectDropConfig> GetUnifiedObjectPool()
        {
            var unifiedPool = new List<UnifiedObjectDropConfig>();
            
            // 添加宝物到统一池
            foreach (var treasure in treasureDrops)
            {
                if (treasure.treasure != null || !string.IsNullOrEmpty(treasure.treasureID))
                {
                    unifiedPool.Add(new UnifiedObjectDropConfig
                    {
                        objectType = "treasure",
                        objectID = treasure.treasureID ?? treasure.treasure?.Treasure_ID,
                        probability = treasure.probability,
                        treasureRef = treasure.treasure
                    });
                }
            }
            
            // 添加物品到统一池
            foreach (var item in itemDrops)
            {
                unifiedPool.Add(new UnifiedObjectDropConfig
                {
                    objectType = "item",
                    objectID = item.itemID.ToString(),
                    probability = item.probability,
                    itemID = item.itemID
                });
            }
            
            return unifiedPool;
        }
        
        // [Header("UI显示")]
        public Sprite landIcon;        // 地块图标
        public Sprite landBackground;  // 地块修饰背景图（可选）
        
        // 自定义布局设置
        public bool useCustomLayout = false;
        public int[] customLayoutArray; // 序列化为一维数组
        public int layoutWidth = 8;
        public int layoutHeight = 8;
        
        // 地块单元布局（新增）
        [Header("地块单元布局")]
        public LandUnit[] landUnitLayoutArray; // 序列化为一维数组
        public int landUnitLayoutWidth = 8;
        public int landUnitLayoutHeight = 8;
        
        // 获取二维数组
        public int[,] GetCustomLayout()
        {
            if (!useCustomLayout || customLayoutArray == null || customLayoutArray.Length == 0)
                return null;
                
            int[,] layout = new int[layoutWidth, layoutHeight];
            for (int x = 0; x < layoutWidth; x++)
            {
                for (int y = 0; y < layoutHeight; y++)
                {
                    int index = x * layoutHeight + y;
                    if (index < customLayoutArray.Length)
                    {
                        layout[x, y] = customLayoutArray[index];
                    }
                    else
                    {
                        layout[x, y] = 1; // 默认值
                    }
                }
            }
            return layout;
        }
        
        // 设置二维数组
        public void SetCustomLayout(int[,] layout)
        {
            if (layout == null)
            {
                customLayoutArray = null;
                return;
            }
            
            layoutWidth = layout.GetLength(0);
            layoutHeight = layout.GetLength(1);
            customLayoutArray = new int[layoutWidth * layoutHeight];
            
            for (int x = 0; x < layoutWidth; x++)
            {
                for (int y = 0; y < layoutHeight; y++)
                {
                    int index = x * layoutHeight + y;
                    customLayoutArray[index] = layout[x, y];
                }
            }
        }
        
        // 获取地块单元二维数组
        public LandUnit[,] GetLandUnitLayout()
        {
            if (landUnitLayoutArray == null || landUnitLayoutArray.Length == 0)
                return null;
                
            LandUnit[,] layout = new LandUnit[landUnitLayoutWidth, landUnitLayoutHeight];
            for (int x = 0; x < landUnitLayoutWidth; x++)
            {
                for (int y = 0; y < landUnitLayoutHeight; y++)
                {
                    int index = x * landUnitLayoutHeight + y;
                    if (index < landUnitLayoutArray.Length)
                    {
                        layout[x, y] = landUnitLayoutArray[index];
                    }
                    else
                    {
                        layout[x, y] = null;
                    }
                }
            }
            return layout;
        }
        
        // 设置地块单元二维数组
        public void SetLandUnitLayout(LandUnit[,] layout)
        {
            if (layout == null)
            {
                landUnitLayoutArray = null;
                return;
            }
            
            landUnitLayoutWidth = layout.GetLength(0);
            landUnitLayoutHeight = layout.GetLength(1);
            landUnitLayoutArray = new LandUnit[landUnitLayoutWidth * landUnitLayoutHeight];
            
            for (int x = 0; x < landUnitLayoutWidth; x++)
            {
                for (int y = 0; y < landUnitLayoutHeight; y++)
                {
                    int index = x * landUnitLayoutHeight + y;
                    landUnitLayoutArray[index] = layout[x, y];
                }
            }
        }
    }
    
    public List<LandGradeConfig> landGradeConfigs = new List<LandGradeConfig>();
    
    [Header("财神爷设置")]
    public int worshipSinglePrice = 100; // 拜一次的价格
    public int worshipTenPrice = 900; // 拜十次的价格
    
    [Header("锄头解锁设置")]
    public int pickaxeSlotUnlockPrice = 500; // 锄头格子解锁价格
    
    [Header("玩家初始装备设置")]
    public bool startWithNoEquipment = false; // 是否从零开始（无装备）
    public int[] initialEquipIDs = { 1 }; // 初始装备ID列表
    public int[] initialYardDecorIDs = { 1, 101, 102, 103, 107 }; // 初始院子装饰ID列表
    public int[] initialPickaxeIDs = { 1 }; // 初始锄头ID列表
    

    
    // 获取地块配置
    public LandGradeConfig GetLandGradeConfig(string landID)
    {
        foreach (var config in landGradeConfigs)
        {
            if (config.landID == landID)
                return config;
        }
        return null;
    }
    

    
    // 获取默认地块尺寸
    public (int rows, int cols) GetDefaultLandSize(string landID)
    {
        switch (landID)
        {
            case "land_D": return (5, 5);
            case "land_C": return (6, 6);
            case "land_B": return (7, 7);
            case "land_A": return (8, 8);
            case "land_S": return (9, 9);
            case "land_SSS": return (10, 10);
            default: return (5, 5);
        }
    }
    
    // 获取默认挖掘层数
    public int GetDefaultLayers(string landID)
    {
        switch (landID)
        {
            case "land_D": return 1;
            case "land_C": return 2;
            case "land_B": return 3;
            case "land_A": return 4;
            case "land_S": return 5;
            case "land_SSS": return 6;
            default: return 1;
        }
    }
    
    // 创建默认自定义布局
    public void CreateDefaultCustomLayout(string landID)
    {
        var config = GetLandGradeConfig(landID);
        if (config != null)
        {
            var (rows, cols) = GetDefaultLandSize(landID);
            int layers = GetDefaultLayers(landID);
            
            config.useCustomLayout = true;
            config.layoutWidth = cols;
            config.layoutHeight = rows;
            
            int[,] layout = new int[cols, rows];
            for (int x = 0; x < cols; x++)
            {
                for (int y = 0; y < rows; y++)
                {
                    layout[x, y] = layers;
                }
            }
            
            config.SetCustomLayout(layout);
        }
    }
    
    // 应用配置到玩家数据
    public void ApplyToPlayerData(PlayerData player)
    {
        player.Gold = initialGold;
        player.Stamina = initialStamina;
        // NetWorth现在是实时计算属性，不需要初始化
        
        // 清空现有装备
        if (startWithNoEquipment)
        {
            player.OwnedEquipIDs.Clear();
            player.OwnedYardDecorIDs.Clear();
            player.OwnedPickaxeIDs.Clear();
            player.Necklace = -1;
            player.Helmet = -1;
            player.Ring = -1;
            player.Clothes = -1;
            player.Belt = -1;
            player.Cape = -1;
            player.Shoes = -1;
            
            player.Roof = -1;
            player.Wall = -1;
            player.Well = -1;
            player.Altar = -1;
            player.Gate = -1;
            
            // 重置锄头格子
            for (int i = 0; i < player.PickaxeSlots.Length; i++)
            {
                player.PickaxeSlots[i] = -1;
            }
        }
        else
        {
            // 添加初始装备
            foreach (int id in initialEquipIDs)
            {
                if (!player.OwnedEquipIDs.Contains(id))
                    player.OwnedEquipIDs.Add(id);
            }
            
            foreach (int id in initialYardDecorIDs)
            {
                if (!player.OwnedYardDecorIDs.Contains(id))
                    player.OwnedYardDecorIDs.Add(id);
            }
            
            foreach (int id in initialPickaxeIDs)
            {
                if (!player.OwnedPickaxeIDs.Contains(id))
                    player.OwnedPickaxeIDs.Add(id);
            }
            
            // 设置默认装备
            if (initialEquipIDs.Length > 0) player.Helmet = initialEquipIDs[0];
            if (initialYardDecorIDs.Length > 0) player.Roof = initialYardDecorIDs[0];
            if (initialYardDecorIDs.Length > 1) player.Well = initialYardDecorIDs[1];
            if (initialYardDecorIDs.Length > 2) player.Wall = initialYardDecorIDs[2];
            if (initialYardDecorIDs.Length > 3) player.Altar = initialYardDecorIDs[3];
            if (initialYardDecorIDs.Length > 4) player.Gate = initialYardDecorIDs[4];
            
            // 设置锄头格子
            for (int i = 0; i < player.PickaxeSlots.Length; i++)
            {
                player.PickaxeSlots[i] = -1; // 默认未解锁
            }
            player.PickaxeSlots[4] = 0; // 中心格子默认解锁但未装备
        }
    }
    
    /// <summary>
    /// 获取聚宝盆当前等级的收益率
    /// </summary>
    public float GetTreasureBowlBonusRate(int level)
    {
        if (treasureBowlBonusRateTiers == null || treasureBowlBonusRateTiers.Count == 0)
        {
            return treasureBowlBonusRate; // 返回默认值
        }
        
        foreach (var tier in treasureBowlBonusRateTiers)
        {
            if (level <= tier.maxLevel)
            {
                return tier.bonusRate;
            }
        }
        return treasureBowlBonusRate; // 默认值
    }
}

/// <summary>
/// 统一对象掉落配置 - 用于将宝物和物品统一到一个概率池中
/// </summary>
[System.Serializable]
public class UnifiedObjectDropConfig
{
    public string objectType;    // "treasure" 或 "item"
    public string objectID;      // 宝物ID或物品ID
    public float probability;    // 真实概率
    
    // 引用数据（用于快速访问）
    public Treasure treasureRef; // 宝物引用（如果是宝物）
    public int itemID;           // 物品ID（如果是物品）
}
