using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Linq;

/// <summary>
/// 批量挖掘管理器 - 一键开启所有地块
/// </summary>
public class BatchDigManager : MonoBehaviour
{
    public static BatchDigManager Instance { get; private set; }
    
    // 🔧 批量挖掘单次最大数量（固定为10个）
    private const int MAX_BATCH_DIG_COUNT = 10;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 获取所有可以批量挖掘的地块
    /// </summary>
    public List<string> GetBatchDiggableLands()
    {
        var player = DigManager.Instance?.Player;
        if (player == null)
        {
            Debug.LogWarning("[BatchDigManager] Player数据为空");
            return new List<string>();
        }

        var result = new List<string>();

        // 🔍 遍历所有已解锁的地块
        if (player.UnlockedLandIDs == null || player.UnlockedLandIDs.Count == 0)
        {
            Debug.LogWarning("[BatchDigManager] 玩家没有解锁任何地块");
            return result;
        }

        Debug.Log($"[BatchDigManager] 开始检查地块，玩家已解锁地块数量: {player.UnlockedLandIDs.Count}");

        // 遍历所有已解锁的地块
        foreach (string landID in player.UnlockedLandIDs)
        {
            // 获取地块拥有数量
            int ownedCount = player.GetLandCount(landID);

            Debug.Log($"[BatchDigManager] 🔍 检查地块 {landID}: 拥有 {ownedCount} 个");

            // 条件1：拥有数量 >= 10个（每次最多开启10个）
            if (ownedCount < 10)
            {
                Debug.Log($"[BatchDigManager] ❌ {landID} 不满足条件1: 拥有{ownedCount}个 (需要>=10)");
                continue;
            }

            // 条件2：已经统治（可以自动挖掘）
            bool canAutoDig = AutoDigManager.Instance != null && AutoDigManager.Instance.CanAutoDig(landID);
            if (!canAutoDig)
            {
                Debug.Log($"[BatchDigManager] ❌ {landID} 不满足条件2: 未统治（不可自动挖掘）");
                continue;
            }

            Debug.Log($"[BatchDigManager] ✅ {landID} 满足条件: 拥有{ownedCount}个，已统治");
            result.Add(landID);
        }

        Debug.Log($"[BatchDigManager] 🎯 最终找到 {result.Count} 个可批量挖掘的地块");
        return result;
    }

    /// <summary>
    /// 获取某地块的可批量挖掘数量（固定最多10个）
    /// </summary>
    public int GetBatchDigCount(string landID)
    {
        var player = DigManager.Instance?.Player;
        if (player == null) return 0;

        int ownedCount = player.GetLandCount(landID);
        
        // 🔧 每个地块最多一键开启10个
        return Mathf.Min(ownedCount, MAX_BATCH_DIG_COUNT);
    }

    // 🔥 配置缓存（避免重复查询）
    private Dictionary<string, Treasure> _treasureCache = new Dictionary<string, Treasure>();
    private Dictionary<string, ConfigSystem.TreasureConfig> _treasureConfigCache = new Dictionary<string, ConfigSystem.TreasureConfig>();
    private Dictionary<int, ConfigSystem.ItemConfig> _itemConfigCache = new Dictionary<int, ConfigSystem.ItemConfig>();

    /// <summary>
    /// 执行批量挖掘（优化版）
    /// </summary>
    /// <param name="landID">地块ID</param>
    /// <param name="count">挖掘数量</param>
    /// <returns>奖励列表</returns>
    public List<BatchDigReward> PerformBatchDig(string landID, int count)
    {
        var player = DigManager.Instance?.Player;
        if (player == null)
        {
            Debug.LogError("[BatchDigManager] Player数据为空");
            return new List<BatchDigReward>();
        }

        // 获取地块配置（转换为GameConfig.LandGradeConfig）
        var landConfig = ConfigSystem.ConfigManager.Instance?.ConvertToLandGradeConfig(landID);
        if (landConfig == null)
        {
            Debug.LogError($"[BatchDigManager] 找不到地块配置: {landID}");
            return new List<BatchDigReward>();
        }

        // 扣除地块数量
        int currentCount = player.GetLandCount(landID);
        if (currentCount < count)
        {
            Debug.LogError($"[BatchDigManager] 地块数量不足: {landID}, 拥有{currentCount}个, 需要{count}个");
            return new List<BatchDigReward>();
        }

        player.SetLandCount(landID, currentCount - count);

        // 🔥 预缓存所有可能用到的配置（一次性查询，避免重复）
        PreCacheConfigs(landConfig);

        // 生成奖励
        var rewards = new List<BatchDigReward>();
        
        // ⚡ 一键开启：每个地块固定生成1个对象（不管MinObjectCount和MaxObjectCount）
        // 正常挖地：使用MinObjectCount和MaxObjectCount随机生成
        // 例如：10个地块 = 10个对象（不是10×25=250个）
        int totalIterations = count;

        // 🔥 批量生成（减少方法调用开销）
        for (int i = 0; i < totalIterations; i++)
        {
            GenerateCellRewardsFast(landConfig, rewards, player);
        }

        // 保存玩家数据
        DigManager.Instance?.SavePlayerData();

        return rewards;
    }
    
    /// <summary>
    /// 预缓存配置（避免批量挖掘时重复查询）
    /// </summary>
    private void PreCacheConfigs(GameConfig.LandGradeConfig landConfig)
    {
        _treasureCache.Clear();
        _treasureConfigCache.Clear();
        _itemConfigCache.Clear();
        
        // 预缓存所有宝物配置
        foreach (var treasureDrop in landConfig.treasureDrops)
        {
            if (!_treasureCache.ContainsKey(treasureDrop.treasureID))
            {
                var treasure = GetTreasureByID(treasureDrop.treasureID);
                if (treasure != null)
                {
                    _treasureCache[treasureDrop.treasureID] = treasure;
                }
            }
            
            if (!_treasureConfigCache.ContainsKey(treasureDrop.treasureID))
            {
                var treasureConfig = ConfigSystem.ConfigManager.Instance?.GetTreasureConfigByName(treasureDrop.treasureID);
                if (treasureConfig != null)
                {
                    _treasureConfigCache[treasureDrop.treasureID] = treasureConfig;
                }
            }
        }
    }

    /// <summary>
    /// 为单个格子生成奖励（优化版，使用缓存）
    /// </summary>
    private void GenerateCellRewardsFast(GameConfig.LandGradeConfig landConfig, List<BatchDigReward> rewards, PlayerData player)
    {
        // 1. 生成宝物
        foreach (var treasureDrop in landConfig.treasureDrops)
        {
            if (Random.value > treasureDrop.probability) continue;
            
            // 🔥 使用缓存的宝物数据
            if (!_treasureCache.TryGetValue(treasureDrop.treasureID, out var treasure)) continue;
            if (!_treasureConfigCache.TryGetValue(treasureDrop.treasureID, out var treasureConfig)) continue;
            
            // 检查是否已拥有或已奖励
            bool alreadyOwned = player.Inventory.Exists(t => t.TreasureID == treasureDrop.treasureID);
            bool alreadyRewardedInBatch = rewards.Any(r => r.type == BatchDigRewardType.Treasure && r.treasureID == treasureDrop.treasureID);

            if (!alreadyOwned && !alreadyRewardedInBatch)
            {
                // 新宝物
                var treasureInstance = new TreasureInstance
                {
                    TreasureID = treasureDrop.treasureID,
                    IsInLand = false,
                    IsInInventory = true,
                    Level = 1,
                    Exp = 0,
                    Star = 0
                };
                player.Inventory.Add(treasureInstance);

                string iconPath = treasureConfig.IconPath ?? "";
                if (iconPath.StartsWith("Treasures/"))
                    iconPath = iconPath.Substring("Treasures/".Length);
                
                rewards.Add(new BatchDigReward
                {
                    type = BatchDigRewardType.Treasure,
                    treasureID = treasureDrop.treasureID,
                    treasureName = treasure.treasureName,
                    iconPath = iconPath,
                    quantity = 1,
                    rarity = treasure.Rarity
                });
            }
            else
            {
                // 转换为灵魄（使用宝物ID计算，无需创建TreasureInstance）
                int essenceItemID = 2000 + (treasureConfig.ID - 1000);
                
                if (essenceItemID > 0)
                {
                    ItemSystem.ItemManager.Instance?.AddItem(essenceItemID, 1);
                    
                    // 缓存查询灵魄配置
                    if (!_itemConfigCache.TryGetValue(essenceItemID, out var itemConfig))
                    {
                        itemConfig = ConfigSystem.ConfigManager.Instance?.GetItemConfig(essenceItemID);
                        if (itemConfig != null)
                            _itemConfigCache[essenceItemID] = itemConfig;
                    }
                    
                    if (itemConfig != null)
                    {
                        string essenceIconPath = itemConfig.IconPath ?? "";
                        if (essenceIconPath.StartsWith("Treasures/"))
                            essenceIconPath = essenceIconPath.Substring("Treasures/".Length);
                        
                        var existingReward = rewards.FirstOrDefault(r => r.type == BatchDigRewardType.Item && r.itemID == essenceItemID);
                        if (existingReward != null)
                        {
                            existingReward.quantity++;
                        }
                        else
                        {
                            rewards.Add(new BatchDigReward
                            {
                                type = BatchDigRewardType.Item,
                                itemID = essenceItemID,
                                itemName = itemConfig.DisplayName,
                                iconPath = essenceIconPath,
                                quantity = 1,
                                rarity = itemConfig.GetRarity()
                            });
                        }
                    }
                }
            }
            break; // 每个格子最多一个宝物
        }

        // 2. 生成道具（ItemDropConfig固定掉落1个）
        foreach (var itemDrop in landConfig.itemDrops)
        {
            if (Random.value <= itemDrop.probability)
            {
                int amount = 1; // ✅ ItemDropConfig固定掉落1个物品
                ItemSystem.ItemManager.Instance?.AddItem(itemDrop.itemID, amount);

                // 缓存查询道具配置
                if (!_itemConfigCache.TryGetValue(itemDrop.itemID, out var itemConfig))
                {
                    itemConfig = ConfigSystem.ConfigManager.Instance?.GetItemConfig(itemDrop.itemID);
                    if (itemConfig != null)
                        _itemConfigCache[itemDrop.itemID] = itemConfig;
                }

                if (itemConfig != null)
                {
                    var existingReward = rewards.FirstOrDefault(r => r.type == BatchDigRewardType.Item && r.itemID == itemDrop.itemID);
                    if (existingReward != null)
                    {
                        existingReward.quantity += amount;
                    }
                    else
                    {
                        rewards.Add(new BatchDigReward
                        {
                            type = BatchDigRewardType.Item,
                            itemID = itemDrop.itemID,
                            itemName = itemConfig.DisplayName,
                            iconPath = itemConfig.IconPath,
                            quantity = amount,
                            rarity = itemConfig.GetRarity()
                        });
                    }
                }
            }
        }
    }
    
    /// <summary>
    /// 为单个格子生成奖励（旧版，保留以防万一）
    /// </summary>
    private void GenerateCellRewards(GameConfig.LandGradeConfig landConfig, List<BatchDigReward> rewards)
    {
        // 1. 生成宝物
        foreach (var treasureDrop in landConfig.treasureDrops)
        {
            float rand = Random.value;
            if (rand <= treasureDrop.probability)
            {
                // 抽中了这个宝物
                var treasure = GetTreasureByID(treasureDrop.treasureID);
                if (treasure != null)
                {
                    var player = DigManager.Instance?.Player;
                    if (player == null)
                    {
                        Debug.LogError("[BatchDigManager] Player为null");
                        break;
                    }

                    // 🔥 检查玩家是否已拥有这个宝物
                    bool alreadyOwned = player.Inventory.Exists(t => t.TreasureID == treasureDrop.treasureID);
                    
                    // 🔥 检查本次批量挖掘中是否已经获得过这个宝物
                    bool alreadyRewardedInBatch = rewards.Any(r => r.type == BatchDigRewardType.Treasure && r.treasureID == treasureDrop.treasureID);

                    if (!alreadyOwned && !alreadyRewardedInBatch)
                    {
                        // ✅ 第一次获得这个宝物 → 添加宝物实例
                        var treasureInstance = new TreasureInstance
                        {
                            TreasureID = treasureDrop.treasureID,
                            IsInLand = false,
                            IsInInventory = true,
                            Level = 1,
                            Exp = 0,
                            Star = 0
                        };
                        player.Inventory.Add(treasureInstance);

                        // 记录奖励（显示宝物）
                        var treasureConfig = ConfigSystem.ConfigManager.Instance?.GetTreasureConfigByName(treasureDrop.treasureID);
                        string iconPath = treasureConfig != null ? treasureConfig.IconPath : "";
                        
                        // 移除 "Treasures/" 前缀
                        if (!string.IsNullOrEmpty(iconPath) && iconPath.StartsWith("Treasures/"))
                        {
                            iconPath = iconPath.Substring("Treasures/".Length);
                        }
                        
                        rewards.Add(new BatchDigReward
                        {
                            type = BatchDigRewardType.Treasure,
                            treasureID = treasureDrop.treasureID,
                            treasureName = treasure.treasureName,
                            iconPath = iconPath,
                            quantity = 1,
                            rarity = treasure.Rarity
                        });

                        Debug.Log($"[BatchDigManager] ✅ 获得新宝物: {treasure.treasureName}");
                    }
                    else
                    {
                        // ⭐ 已拥有或本次已获得 → 转换为灵魄道具
                        // 创建TreasureInstance以获取灵魄ItemID（灵魄ID = 2000 + 宝物ID - 1000）
                        var treasureInstance = new TreasureInstance(treasureDrop.treasureID);
                        int essenceItemID = treasureInstance.GetEssenceItemID();
                        
                        if (essenceItemID > 0)
                        {
                            // 添加灵魄道具
                            ItemSystem.ItemManager.Instance?.AddItem(essenceItemID, 1);
                            
                            // 获取灵魄道具配置
                            var itemConfig = ConfigSystem.ConfigManager.Instance?.GetItemConfig(essenceItemID);
                            if (itemConfig != null)
                            {
                                // 🔥 移除灵魄IconPath中的 "Treasures/" 前缀（灵魄在Treasures组，但key只是名字）
                                string essenceIconPath = itemConfig.IconPath;
                                if (!string.IsNullOrEmpty(essenceIconPath) && essenceIconPath.StartsWith("Treasures/"))
                                {
                                    essenceIconPath = essenceIconPath.Substring("Treasures/".Length);
                                }
                                
                                // 记录奖励（显示灵魄道具）
                                var existingEssenceReward = rewards.FirstOrDefault(r => r.type == BatchDigRewardType.Item && r.itemID == essenceItemID);
                                if (existingEssenceReward != null)
                                {
                                    existingEssenceReward.quantity++;
                                }
                                else
                                {
                                    rewards.Add(new BatchDigReward
                                    {
                                        type = BatchDigRewardType.Item,
                                        itemID = essenceItemID,
                                        itemName = itemConfig.DisplayName,
                                        iconPath = essenceIconPath, // ✅ 使用移除前缀后的路径
                                        quantity = 1,
                                        rarity = itemConfig.GetRarity() // ✅ 使用 GetRarity() 方法
                                    });
                                }
                                
                                Debug.Log($"[BatchDigManager] ⭐ 获得重复宝物 → 转换为灵魄: {itemConfig.DisplayName} (灵魄ItemID: {essenceItemID}, IconPath: {essenceIconPath})");
                            }
                            else
                            {
                                Debug.LogError($"[BatchDigManager] 灵魄ItemID {essenceItemID} 的配置不存在！请检查Item.csv是否包含此灵魄");
                            }
                        }
                        else
                        {
                            Debug.LogWarning($"[BatchDigManager] 无法获取宝物 {treasureDrop.treasureID} 的灵魄ItemID");
                        }
                    }
                }
                break; // 每个格子最多一个宝物
            }
        }

        // 2. 生成道具
        foreach (var itemDrop in landConfig.itemDrops)
        {
            float rand = Random.value;
            if (rand <= itemDrop.probability)
            {
                // 抽中了这个道具
                var itemConfig = ItemSystem.ItemManager.Instance?.GetItemConfig(itemDrop.itemID);
                if (itemConfig != null)
                {
                    // 添加道具到玩家背包
                    ItemSystem.ItemManager.Instance?.AddItem(itemDrop.itemID, 1);

                    // 记录奖励
                    var existingReward = rewards.FirstOrDefault(r => r.type == BatchDigRewardType.Item && r.itemID == itemDrop.itemID);
                    if (existingReward != null)
                    {
                        existingReward.quantity++;
                    }
                    else
                    {
                        rewards.Add(new BatchDigReward
                        {
                            type = BatchDigRewardType.Item,
                            itemID = itemDrop.itemID,
                            itemName = itemConfig.DisplayName,
                            iconPath = itemConfig.IconPath,
                            quantity = 1
                        });
                    }

                    Debug.Log($"[BatchDigManager] 获得道具: {itemConfig.DisplayName}");
                }
                break; // 每个格子最多一个道具
            }
        }
    }

    /// <summary>
    /// 根据TreasureID获取Treasure配置
    /// </summary>
    private Treasure GetTreasureByID(string treasureID)
    {
        // ✅ 使用项目的TreasureAdapter
        return TreasureAdapter.GetTreasureByID(treasureID);
    }
}

/// <summary>
/// 批量挖掘奖励类型
/// </summary>
public enum BatchDigRewardType
{
    Treasure,  // 宝物
    Item       // 道具
}

/// <summary>
/// 批量挖掘奖励数据
/// </summary>
[System.Serializable]
public class BatchDigReward
{
    public BatchDigRewardType type;
    public string treasureID;      // 宝物ID
    public string treasureName;    // 宝物名称
    public int itemID;            // 道具ID
    public string itemName;       // 道具名称
    public string iconPath;       // 图标路径
    public int quantity;          // 数量
    public object rarity;         // 稀有度（宝物: TreasureRarity, 道具: ItemSystem.ItemRarity）
}

