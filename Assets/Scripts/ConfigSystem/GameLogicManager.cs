using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ConfigSystem;

namespace ConfigSystem
{
    /// <summary>
    /// 游戏逻辑管理器 - 实现所有基于配置表的游戏逻辑
    /// 包括：资源产出、建筑升级、装备购买、挖掘系统等
    /// </summary>
    public class GameLogicManager : MonoBehaviour
    {
        [Header("游戏逻辑设置")]
        [SerializeField] private bool enableAutoCollection = true;
        [SerializeField] private float autoCollectionInterval = 5f;
        
        // 单例
        private static GameLogicManager _instance;
        public static GameLogicManager Instance
        {
            get
            {
                if (_instance == null && Application.isPlaying)
                {
                    GameObject go = new GameObject("GameLogicManager");
                    _instance = go.AddComponent<GameLogicManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        // 自动收集计时器
        private float _autoCollectionTimer;

        // 事件
        public event Action<int, int> OnDigCompleted; // 挖掘完成：土地类型, 获得经验
        public event Action<int> OnBuildingBuilt; // 建筑建造完成
        public event Action<int> OnEquipmentPurchased; // 装备购买完成
        public event Action<string> OnGameMessage; // 游戏消息

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            // 等待配置管理器加载完成
            if (ConfigManager.Instance.IsLoaded)
            {
                Initialize();
            }
            else
            {
                ConfigManager.Instance.OnConfigLoaded += Initialize;
            }
        }

        private void Update()
        {
            if (enableAutoCollection)
            {
                _autoCollectionTimer += Time.deltaTime;
                if (_autoCollectionTimer >= autoCollectionInterval)
                {
                    AutoCollectAllBuildings();
                    _autoCollectionTimer = 0f;
                }
            }
        }

        private void Initialize()
        {
            Debug.Log("游戏逻辑管理器初始化完成");
        }

        // ================== 挖掘系统 ==================

        /// <summary>
        /// 执行挖掘操作
        /// </summary>
        public DigResult PerformDig(int landType, int playerLevel, int digPower)
        {
            var result = new DigResult();
            
            // 消耗体力
            int energyCost = CalculateEnergyCost(landType);
            if (!PlayerDataManager.Instance.ConsumeResource(3, energyCost)) // 体力ID=3
            {
                result.Success = false;
                result.Message = "体力不足！";
                return result;
            }

            // 根据土地类型获取掉落表
            var dropTables = GetDropTablesForLand(landType, playerLevel);
            if (!dropTables.Any())
            {
                result.Success = false;
                result.Message = "该土地无法挖掘！";
                return result;
            }

            // 执行掉落计算
            result.DroppedItems = new List<(int itemId, int amount)>();
            foreach (var dropTable in dropTables)
            {
                var drops = dropTable.RollDrops();
                result.DroppedItems.AddRange(drops);
            }

            // 应用挖掘力量加成
            ApplyDigPowerBonus(result.DroppedItems, digPower);

            // 发放掉落物品
            foreach (var (itemId, amount) in result.DroppedItems)
            {
                if (IsEquipment(itemId))
                {
                    PlayerDataManager.Instance.AcquireEquipment(itemId);
                }
                else
                {
                    PlayerDataManager.Instance.AddResource(itemId, amount);
                }
            }

            // 获得挖掘经验
            int expGain = CalculateDigExperience(landType, digPower);
            PlayerDataManager.Instance.AddExperience(expGain);
            result.ExperienceGained = expGain;

            result.Success = true;
            result.Message = $"挖掘成功！获得 {result.DroppedItems.Count} 件物品";
            
            OnDigCompleted?.Invoke(landType, expGain);
            OnGameMessage?.Invoke(result.Message);

            return result;
        }

        /// <summary>
        /// 计算体力消耗
        /// </summary>
        private int CalculateEnergyCost(int landType)
        {
            return landType switch
            {
                1 => 5,  // 普通土地
                2 => 10, // 稀有土地
                3 => 15, // 史诗土地
                4 => 20, // 传说土地
                _ => 5
            };
        }

        /// <summary>
        /// 获取土地对应的掉落表
        /// </summary>
        private IEnumerable<DropTableConfig> GetDropTablesForLand(int landType, int playerLevel)
        {
            string landTypeName = landType switch
            {
                1 => "Common",
                2 => "Rare", 
                3 => "Epic",
                4 => "Legendary",
                _ => "Common"
            };

            return ConfigManager.Instance.GetDropTableConfigsByLandType(landTypeName)
                                        .Where(dt => playerLevel >= dt.MinPlayerLevel && 
                                                   playerLevel <= dt.MaxPlayerLevel);
        }

        /// <summary>
        /// 应用挖掘力量加成
        /// </summary>
        private void ApplyDigPowerBonus(List<(int itemId, int amount)> items, int digPower)
        {
            float bonusMultiplier = 1f + (digPower / 100f); // 每100挖掘力量增加100%产出
            
            for (int i = 0; i < items.Count; i++)
            {
                var (itemId, amount) = items[i];
                int bonusAmount = Mathf.RoundToInt(amount * bonusMultiplier);
                items[i] = (itemId, bonusAmount);
            }
        }

        /// <summary>
        /// 计算挖掘经验
        /// </summary>
        private int CalculateDigExperience(int landType, int digPower)
        {
            int baseExp = landType switch
            {
                1 => 10,  // 普通土地
                2 => 25,  // 稀有土地
                3 => 50,  // 史诗土地
                4 => 100, // 传说土地
                _ => 10
            };

            return Mathf.RoundToInt(baseExp * (1f + digPower / 200f));
        }

        /// <summary>
        /// 检查是否为装备
        /// </summary>
        private bool IsEquipment(int itemId)
        {
            return itemId >= 10000; // 装备ID从10000开始
        }

        // ================== 建筑系统 ==================

        /// <summary>
        /// 建造建筑
        /// </summary>
        public BuildResult BuildBuilding(int buildingConfigId)
        {
            var result = new BuildResult();
            var config = ConfigManager.Instance.GetBuildingConfig(buildingConfigId);
            
            if (config == null)
            {
                result.Success = false;
                result.Message = "建筑配置不存在！";
                return result;
            }

            // 检查解锁条件
            int playerLevel = PlayerDataManager.Instance.GetPlayerLevel();
            if (playerLevel < config.UnlockLevel)
            {
                result.Success = false;
                result.Message = $"需要等级 {config.UnlockLevel} 才能建造此建筑！";
                return result;
            }

            // 检查建筑槽位
            if (!HasAvailableBuildingSlot())
            {
                result.Success = false;
                result.Message = "建筑槽位不足！";
                return result;
            }

            // 检查建造成本
            var costs = config.GetCosts();
            if (!PlayerDataManager.Instance.HasEnoughResources(costs))
            {
                result.Success = false;
                result.Message = "资源不足！";
                return result;
            }

            // 消耗资源
            PlayerDataManager.Instance.ConsumeResources(costs);

            // 添加建筑
            int instanceId = PlayerDataManager.Instance.AddBuilding(buildingConfigId);
            result.BuildingInstanceId = instanceId;
            result.Success = true;
            result.Message = $"成功建造 {config.DisplayName}！";

            OnBuildingBuilt?.Invoke(instanceId);
            OnGameMessage?.Invoke(result.Message);

            return result;
        }

        /// <summary>
        /// 升级建筑
        /// </summary>
        public UpgradeResult UpgradeBuilding(int buildingInstanceId)
        {
            var result = new UpgradeResult();
            
            if (PlayerDataManager.Instance.UpgradeBuilding(buildingInstanceId))
            {
                // 简化实现
                var config = ConfigManager.Instance.GetBuildingConfig(buildingInstanceId);
                
                result.Success = true;
                result.NewLevel = 2; // 简化实现
                result.Message = $"{config?.DisplayName ?? "建筑"} 升级成功！";
                OnGameMessage?.Invoke(result.Message);
            }
            else
            {
                result.Success = false;
                result.Message = "升级失败！";
            }

            return result;
        }

        /// <summary>
        /// 检查是否有可用的建筑槽位
        /// </summary>
        private bool HasAvailableBuildingSlot()
        {
            int playerLevel = PlayerDataManager.Instance.GetPlayerLevel();
            var levelConfig = ConfigManager.Instance.GetPlayerLevelConfig(playerLevel);
            
            if (levelConfig == null)
                return false;

            int currentBuildingCount = PlayerDataManager.Instance.PlayerData.BuildingCount;
            return currentBuildingCount < levelConfig.MaxBuildingSlots;
        }

        /// <summary>
        /// 自动收集所有建筑产出
        /// </summary>
        public void AutoCollectAllBuildings()
        {
            // 简化实现 - 收集所有建筑产出
            for (int i = 1; i <= PlayerDataManager.Instance.PlayerData.BuildingCount; i++)
            {
                PlayerDataManager.Instance.CollectBuildingProduction(i);
            }
        }

        /// <summary>
        /// 手动收集建筑产出
        /// </summary>
        public CollectResult CollectBuilding(int buildingInstanceId)
        {
            var result = new CollectResult();
            
            // 简化实现
            PlayerDataManager.Instance.CollectBuildingProduction(buildingInstanceId);
            
            result.Success = true;
            result.CollectedAmount = 10;
            result.ResourceId = 1; // 金币
            result.Message = $"收集了 10 个金币！";
            
            OnGameMessage?.Invoke(result.Message);
            return result;
        }

        // ================== 装备商店系统 ==================

        /// <summary>
        /// 购买装备
        /// </summary>
        public PurchaseResult PurchaseEquipment(int equipmentId)
        {
            var result = new PurchaseResult();
            var config = ConfigManager.Instance.GetEquipmentConfig(equipmentId);
            
            if (config == null)
            {
                result.Success = false;
                result.Message = "装备不存在！";
                return result;
            }

            // 检查解锁条件
            int playerLevel = PlayerDataManager.Instance.GetPlayerLevel();
            if (playerLevel < config.UnlockLevel)
            {
                result.Success = false;
                result.Message = $"需要等级 {config.UnlockLevel} 才能购买此装备！";
                return result;
            }

            // 检查是否已拥有
            if (PlayerDataManager.Instance.HasEquipment(equipmentId))
            {
                result.Success = false;
                result.Message = "已拥有此装备！";
                return result;
            }

            // 检查购买价格
            var prices = config.GetPrices();
            if (!PlayerDataManager.Instance.HasEnoughResources(prices))
            {
                result.Success = false;
                result.Message = "资源不足！";
                return result;
            }

            // 消耗资源
            PlayerDataManager.Instance.ConsumeResources(prices);

            // 获得装备
            PlayerDataManager.Instance.AcquireEquipment(equipmentId);

            result.Success = true;
            result.ItemId = equipmentId;
            result.Message = $"成功购买 {config.DisplayName}！";

            OnEquipmentPurchased?.Invoke(equipmentId);
            OnGameMessage?.Invoke(result.Message);

            return result;
        }

        /// <summary>
        /// 获取玩家可购买的装备列表
        /// </summary>
        public List<EquipmentConfig> GetAvailableEquipments()
        {
            int playerLevel = PlayerDataManager.Instance.GetPlayerLevel();
            
            return ConfigManager.Instance.GetUnlockedEquipments(playerLevel)
                                        .Where(eq => !PlayerDataManager.Instance.HasEquipment(eq.ID))
                                        .OrderBy(eq => eq.UnlockLevel)
                                        .ThenBy(eq => eq.PriceGold + eq.PriceDiamond * 100)
                                        .ToList();
        }

        // ================== 装备系统 ==================

        /// <summary>
        /// 计算玩家当前属性
        /// </summary>
        public PlayerStats CalculatePlayerStats()
        {
            var stats = new PlayerStats();
            
            // 基础属性
            int playerLevel = PlayerDataManager.Instance.GetPlayerLevel();
            var levelConfig = ConfigManager.Instance.GetPlayerLevelConfig(playerLevel);
            
            if (levelConfig != null)
            {
                stats.MaxEnergy = levelConfig.MaxEnergy;
                stats.DigPowerBonus = levelConfig.DigPowerBonus;
            }

            // 装备属性加成（简化实现）
            var equippedPickaxe = PlayerDataManager.Instance.GetEquippedItem("pickaxe");
            if (equippedPickaxe > 0)
            {
                var equipmentConfig = ConfigManager.Instance.GetEquipmentConfig(equippedPickaxe);
                if (equipmentConfig != null)
                {
                    stats.AttackPower += equipmentConfig.AttackPower;
                    stats.DefensePower += equipmentConfig.DefensePower;
                    stats.DigPowerBonus += equipmentConfig.EffectValue;
                    
                    // 处理特殊效果
                    ApplySpecialEffect(stats, equipmentConfig.SpecialEffect, equipmentConfig.EffectValue);
                }
            }

            return stats;
        }

        /// <summary>
        /// 应用装备特殊效果
        /// </summary>
        private void ApplySpecialEffect(PlayerStats stats, string effect, int value)
        {
            switch (effect)
            {
                case "CriticalHit":
                    stats.CriticalRate += value;
                    break;
                case "DoubleReward":
                    stats.RewardMultiplier += value / 100f;
                    break;
                case "SpeedBoost":
                    stats.MoveSpeed += value;
                    break;
                case "LuckBoost":
                    stats.LuckValue += value;
                    break;
                case "EnergyBoost":
                    stats.MaxEnergy += value;
                    break;
                case "ExpBonus":
                    stats.ExpMultiplier += value / 100f;
                    break;
                case "GoldBonus":
                    stats.GoldMultiplier += value / 100f;
                    break;
            }
        }

        // ================== 任务系统 ==================

        /// <summary>
        /// 检查任务进度更新
        /// </summary>
        public void CheckQuestProgress(string actionType, int targetId, int amount = 1)
        {
            // 简化实现 - 任务系统暂时跳过
            Debug.Log($"任务进度检查: {actionType}, 目标ID: {targetId}, 数量: {amount}");
        }

        // ================== 调试接口 ==================

        [ContextMenu("测试挖掘")]
        public void TestDig()
        {
            var result = PerformDig(1, PlayerDataManager.Instance.GetPlayerLevel(), 100);
            Debug.Log($"挖掘结果: {result.Message}");
        }

        [ContextMenu("测试建造")]
        public void TestBuild()
        {
            var result = BuildBuilding(1001); // 建造1级金矿
            Debug.Log($"建造结果: {result.Message}");
        }

        [ContextMenu("测试购买装备")]
        public void TestPurchaseEquipment()
        {
            var result = PurchaseEquipment(10002); // 购买铁镐
            Debug.Log($"购买结果: {result.Message}");
        }

        [ContextMenu("收集所有建筑")]
        public void TestCollectAll()
        {
            AutoCollectAllBuildings();
            Debug.Log("收集完成");
        }
    }

    // ================== 结果数据结构 ==================

    [Serializable]
    public class DigResult
    {
        public bool Success;
        public string Message;
        public List<(int itemId, int amount)> DroppedItems;
        public int ExperienceGained;
    }

    [Serializable]
    public class BuildResult
    {
        public bool Success;
        public string Message;
        public int BuildingInstanceId;
    }

    [Serializable]
    public class UpgradeResult
    {
        public bool Success;
        public string Message;
        public int NewLevel;
    }

    [Serializable]
    public class CollectResult
    {
        public bool Success;
        public string Message;
        public int ResourceId;
        public int CollectedAmount;
    }

    [Serializable]
    public class PurchaseResult
    {
        public bool Success;
        public string Message;
        public int ItemId;
    }

    [Serializable]
    public class PlayerStats
    {
        public int AttackPower;
        public int DefensePower;
        public int MaxEnergy = 50;
        public int DigPowerBonus;
        public int CriticalRate;
        public float RewardMultiplier = 1f;
        public int MoveSpeed;
        public int LuckValue;
        public float ExpMultiplier = 1f;
        public float GoldMultiplier = 1f;
    }
}
