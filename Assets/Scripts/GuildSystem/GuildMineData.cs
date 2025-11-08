using System;
using System.Collections.Generic;
using UnityEngine;

namespace GuildSystem
{
    /// <summary>
    /// 公会矿山信息（每日刷新）
    /// </summary>
    [Serializable]
    public class GuildMineInfo
    {
        public string guildID;                          // 公会ID
        public string mineID;                           // 矿山ID（每日唯一）
        public long createTime;                         // 创建时间（Unix时间戳）
        public long refreshTime;                        // 下次刷新时间
        
        public int width = 20;                          // 地块宽度
        public int height = 20;                         // 地块高度
        public int totalLayers = 5;                     // 总层数
        
        public int mineLevel = 1;                       // 挖掘等级
        public int mineExp = 0;                         // 挖掘经验值
        
        public int totalCellsDug = 0;                   // 已挖格子数
        public int totalCells => width * height * totalLayers;  // 总格子数
        
        // 🆕 每层的格子配置（层索引 -> 格子硬度）
        [SerializeField]
        public List<MineLayerConfig> layerConfigs = new List<MineLayerConfig>();
        
        // 🆕 每层预生成的宝物位置（序列化用）
        [SerializeField]
        public List<MineTreasureSpawn> spawnedTreasures = new List<MineTreasureSpawn>();
        
        // 🆕 每层预生成的物品位置（序列化用）
        [SerializeField]
        public List<MineItemSpawn> spawnedItems = new List<MineItemSpawn>();
        
        // 🆕 待领取的宝物列表（所有公会成员共享，挖出后添加到这里）
        [SerializeField]
        public List<UncollectedMineTreasure> uncollectedTreasures = new List<UncollectedMineTreasure>();
        
        // 🆕 待领取的物品列表（所有公会成员共享，挖出后添加到这里）
        [SerializeField]
        public List<UncollectedMineItem> uncollectedItems = new List<UncollectedMineItem>();
        
        // 每层的挖掘状态（层索引 -> 已挖格子列表）- 运行时使用
        [System.NonSerialized]
        public Dictionary<int, List<Vector2Int>> dugCellsByLayer = new Dictionary<int, List<Vector2Int>>();
        
        // 🆕 每个格子的挖掘进度（Key: "layer_x_y", Value: currentDig）
        [System.NonSerialized]
        public Dictionary<string, int> cellDigProgress = new Dictionary<string, int>();
        
        // 🆕 序列化用的已挖格子列表
        [SerializeField]
        public List<SerializedDugCell> serializedDugCells = new List<SerializedDugCell>();
        
        // 宝物池（所有成员共享）
        public List<GuildMineTreasure> treasurePool = new List<GuildMineTreasure>();
        
        // 物品池
        public List<GuildMineItem> itemPool = new List<GuildMineItem>();
        
        /// <summary>
        /// 序列化前准备（Dictionary → List）
        /// </summary>
        public void OnBeforeSerialize()
        {
            serializedDugCells.Clear();
            
            // 保存所有格子的挖掘进度（包括未完全挖完的）
            foreach (var kvp in cellDigProgress)
            {
                var parts = kvp.Key.Split('_');
                if (parts.Length == 3)
                {
                    serializedDugCells.Add(new SerializedDugCell 
                    { 
                        layer = int.Parse(parts[0]), 
                        x = int.Parse(parts[1]), 
                        y = int.Parse(parts[2]),
                        currentDig = kvp.Value
                    });
                }
            }
        }
        
        /// <summary>
        /// 反序列化后处理（List → Dictionary）
        /// </summary>
        public void OnAfterDeserialize()
        {
            dugCellsByLayer.Clear();
            cellDigProgress.Clear();
            
            foreach (var cell in serializedDugCells)
            {
                string key = $"{cell.layer}_{cell.x}_{cell.y}";
                cellDigProgress[key] = cell.currentDig;
                
                // 如果格子已完全挖完（根据hardness判断），添加到dugCellsByLayer
                // 这里简化处理，如果currentDig > 0就认为有挖掘记录
                if (cell.currentDig > 0)
                {
                    if (!dugCellsByLayer.ContainsKey(cell.layer))
                    {
                        dugCellsByLayer[cell.layer] = new List<Vector2Int>();
                    }
                    
                    var pos = new Vector2Int(cell.x, cell.y);
                    if (!dugCellsByLayer[cell.layer].Contains(pos))
                    {
                        dugCellsByLayer[cell.layer].Add(pos);
                    }
                }
            }
        }
        
        /// <summary>
        /// 检查是否需要刷新（每日重置）
        /// </summary>
        public bool NeedsRefresh()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= refreshTime;
        }
        
        /// <summary>
        /// 获取当前层已挖格子数
        /// </summary>
        public int GetLayerDugCount(int layer)
        {
            if (dugCellsByLayer.ContainsKey(layer))
                return dugCellsByLayer[layer].Count;
            return 0;
        }
        
        /// <summary>
        /// 检查格子是否已挖
        /// </summary>
        public bool IsCellDug(int layer, Vector2Int pos)
        {
            if (!dugCellsByLayer.ContainsKey(layer))
                return false;
            return dugCellsByLayer[layer].Contains(pos);
        }
        
        /// <summary>
        /// 标记格子为已挖
        /// </summary>
        public void MarkCellDug(int layer, Vector2Int pos)
        {
            if (!dugCellsByLayer.ContainsKey(layer))
                dugCellsByLayer[layer] = new List<Vector2Int>();
                
            if (!dugCellsByLayer[layer].Contains(pos))
            {
                dugCellsByLayer[layer].Add(pos);
                totalCellsDug++;
            }
        }
        
        /// <summary>
        /// 获取格子的挖掘进度
        /// </summary>
        public int GetCellDigProgress(int layer, int x, int y)
        {
            string key = $"{layer}_{x}_{y}";
            return cellDigProgress.ContainsKey(key) ? cellDigProgress[key] : 0;
        }
        
        /// <summary>
        /// 设置格子的挖掘进度
        /// </summary>
        public void SetCellDigProgress(int layer, int x, int y, int currentDig)
        {
            string key = $"{layer}_{x}_{y}";
            cellDigProgress[key] = currentDig;
            
            // 如果有挖掘记录，添加到dugCellsByLayer
            if (currentDig > 0)
            {
                if (!dugCellsByLayer.ContainsKey(layer))
                    dugCellsByLayer[layer] = new List<Vector2Int>();
                    
                var pos = new Vector2Int(x, y);
                if (!dugCellsByLayer[layer].Contains(pos))
                {
                    dugCellsByLayer[layer].Add(pos);
                }
            }
        }
    }
    
    /// <summary>
    /// 矿山宝物（挖出后进入公会宝物池）
    /// </summary>
    [Serializable]
    public class GuildMineTreasure
    {
        public string treasureID;           // 宝物ID
        public int treasureConfigID;        // 宝物配置ID
        public string treasureName;         // 宝物名称
        public TreasureRarity rarity;       // 稀有度
        public int count;                   // 数量
        public string dugByPlayerID;        // 挖出者玩家ID
        public string dugByPlayerName;      // 挖出者玩家名
        public long dugTime;                // 挖出时间
        public List<string> claimedByPlayers = new List<string>();  // 已领取的玩家ID列表
    }
    
    /// <summary>
    /// 矿山物品（挖出后进入公会物品池）
    /// </summary>
    [Serializable]
    public class GuildMineItem
    {
        public int itemID;                  // 物品ID
        public string itemName;             // 物品名称
        public int count;                   // 数量
        public string dugByPlayerID;        // 挖出者玩家ID
        public string dugByPlayerName;      // 挖出者玩家名
        public long dugTime;                // 挖出时间
        public List<string> claimedByPlayers = new List<string>();  // 已领取的玩家ID列表
    }
    
    /// <summary>
    /// 玩家矿山数据（存储在PlayerData中）
    /// </summary>
    [Serializable]
    public class GuildMinePlayerData
    {
        public int currentStamina = 0;              // 当前体力
        public int maxStamina = 100;                // 最大体力
        public long lastStaminaUpdateTime = 0;      // 上次体力更新时间
        
        public int todayDigCount = 0;               // 今日挖掘次数
        public int todayMineContribution = 0;       // 今日挖矿贡献点
        public int totalMineContribution = 0;       // 累计挖矿贡献点
        
        public string lastMineDailyResetDate = "";  // 上次每日重置日期
        
        // 已领取的宝物ID列表（本次矿山）
        public List<string> claimedTreasureIDs = new List<string>();
        
        // 已领取的物品记录（itemID -> count）
        public Dictionary<int, int> claimedItems = new Dictionary<int, int>();
        
        /// <summary>
        /// 检查并重置每日数据
        /// </summary>
        public void CheckAndResetDaily()
        {
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            if (lastMineDailyResetDate != today)
            {
                todayDigCount = 0;
                todayMineContribution = 0;
                lastMineDailyResetDate = today;
                Debug.Log($"[GuildMinePlayerData] 每日挖矿数据已重置: {today}");
            }
        }
        
        /// <summary>
        /// 计算当前体力（考虑时间恢复）
        /// </summary>
        public int CalculateCurrentStamina(int staminaPerHour)
        {
            if (currentStamina >= maxStamina)
                return maxStamina;
                
            long currentTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long timePassed = currentTime - lastStaminaUpdateTime;
            
            // 每小时恢复staminaPerHour点体力
            int hoursPassedInSeconds = 3600; // 1小时 = 3600秒
            int recoveredStamina = (int)(timePassed / hoursPassedInSeconds) * staminaPerHour;
            
            if (recoveredStamina > 0)
            {
                currentStamina = Mathf.Min(currentStamina + recoveredStamina, maxStamina);
                lastStaminaUpdateTime = currentTime;
            }
            
            return currentStamina;
        }
        
        /// <summary>
        /// 消耗体力
        /// </summary>
        public bool ConsumeStamina(int amount)
        {
            if (currentStamina < amount)
                return false;
                
            currentStamina -= amount;
            lastStaminaUpdateTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return true;
        }
    }
    
    /// <summary>
    /// 矿层配置
    /// </summary>
    [Serializable]
    public class MineLayerConfig
    {
        public int layer;               // 层数
        public int unitHardness;        // 格子硬度
        public string defaultUnitID;    // 默认格子类型ID（字符串，如"unit_dirt"）
    }
    
    /// <summary>
    /// 预生成的宝物位置
    /// </summary>
    [Serializable]
    public class MineTreasureSpawn
    {
        public int layer;               // 层数
        public Vector2Int position;     // 起始位置（左上角）
        public int treasureID;          // 宝物ID
        public bool isCollected;        // 是否已被收集
        public bool isFirstPartRevealed; // 🆕 是否已播放过首次发现特效
        
        // 🆕 宝物完整形状（每个格子对应的partSprite索引）
        [System.Serializable]
        public class ShapeCell
        {
            public int x;
            public int y;
            public int partIndex;  // 对应宝物的第几个partSprite
        }
        
        public List<ShapeCell> shape = new List<ShapeCell>();  // 宝物占用的所有格子
    }
    
    /// <summary>
    /// 预生成的物品位置
    /// </summary>
    [Serializable]
    public class MineItemSpawn
    {
        public int layer;               // 层数
        public Vector2Int position;     // 位置
        public int itemID;              // 物品ID
        public int count;               // 数量
        public bool isCollected;        // 是否已被收集
    }
    
    /// <summary>
    /// 序列化用的已挖格子数据（Unity JsonUtility不支持Dictionary序列化）
    /// </summary>
    [Serializable]
    public class SerializedDugCell
    {
        public int layer;
        public int x;
        public int y;
        public int currentDig;  // 🆕 当前挖了几次
    }
    
    /// <summary>
    /// 🆕 待领取的矿山宝物（公会成员共享）
    /// </summary>
    [Serializable]
    public class UncollectedMineTreasure
    {
        public string treasureUniqueID;     // 唯一ID（用于标识和防止重复领取）
        public int treasureID;              // 宝物ID
        public string diggerPlayerID;       // 挖掘者玩家ID
        public string diggerPlayerName;     // 挖掘者姓名
        public long collectTime;            // 收集时间（Unix时间戳）
        public int layer;                   // 在哪一层挖出
    }
    
    /// <summary>
    /// 🆕 待领取的矿山物品（公会成员共享）
    /// </summary>
    [Serializable]
    public class UncollectedMineItem
    {
        public string itemUniqueID;         // 唯一ID（用于标识和防止重复领取）
        public int itemID;                  // 物品ID
        public int count;                   // 数量
        public string diggerPlayerID;       // 挖掘者玩家ID
        public string diggerPlayerName;     // 挖掘者姓名
        public long collectTime;            // 收集时间（Unix时间戳）
        public int layer;                   // 在哪一层挖出
    }
}

