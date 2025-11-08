using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using ConfigSystem;

namespace GuildSystem
{
    /// <summary>
    /// 公会矿山管理器
    /// 负责矿山生成、体力系统、掉落计算等核心逻辑
    /// </summary>
    public class GuildMineManager : MonoBehaviour
    {
        public static GuildMineManager Instance { get; private set; }
        
        // 配置数据
        private Dictionary<string, string> mineConfig = new Dictionary<string, string>();
        private List<GuildMineLevelConfigData> mineLevelConfigs = new List<GuildMineLevelConfigData>();
        private List<GuildMineDropConfigData> mineDropConfigs = new List<GuildMineDropConfigData>();
        private List<GuildMineRewardConfigData> mineRewardConfigs = new List<GuildMineRewardConfigData>();
        private List<GuildMineLayerConfigData> mineLayerConfigs = new List<GuildMineLayerConfigData>();
        private List<GuildMineSpawnPoolData> mineSpawnPool = new List<GuildMineSpawnPoolData>();  // 🆕 统一掉落池（宝物+物品）
        
        // 当前矿山数据（由IGuildDataProvider管理）
        private GuildMineInfo _currentMine;
        
        // 事件
        public event Action<GuildMineInfo> OnMineRefreshed;
        public event Action<GuildMineTreasure> OnTreasureFound;
        public event Action<GuildMineItem> OnItemFound;
        #pragma warning disable 0067
        public event Action<int> OnStaminaChanged;
        #pragma warning restore 0067
        
        private bool isLoaded = false;
        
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
        
        private async void Start()
        {
            await LoadConfigsAsync();
        }
        
        /// <summary>
        /// 加载配置数据
        /// </summary>
        private async Task LoadConfigsAsync()
        {
            // 等待ConfigManager加载完成
            while (ConfigManager.Instance == null || !ConfigManager.Instance.IsLoaded)
            {
                await Task.Yield();
            }
            
            try
            {
                // 加载基础配置
                var configList = LoadConfigArray<GuildMineConfigData>("GuildMineConfig.json");
                foreach (var config in configList)
                {
                    mineConfig[config.ConfigName] = config.ConfigValue;
                }
                
                // 加载等级配置
                var levelConfigArray = LoadConfigArray<GuildMineLevelConfigData>("GuildMineLevelConfig.json");
                mineLevelConfigs = levelConfigArray.OrderBy(c => c.Level).ToList();
                
                // 加载掉落配置
                mineDropConfigs = LoadConfigArray<GuildMineDropConfigData>("GuildMineDropConfig.json").ToList();
                
                // 加载奖励配置
                mineRewardConfigs = LoadConfigArray<GuildMineRewardConfigData>("GuildMineRewardConfig.json").ToList();
                
                // 🆕 加载矿层配置
                mineLayerConfigs = LoadConfigArray<GuildMineLayerConfigData>("GuildMineLayerConfig.json").OrderBy(c => c.Layer).ToList();
                
                // 🆕 加载统一掉落池配置（宝物+物品）
                mineSpawnPool = LoadConfigArray<GuildMineSpawnPoolData>("GuildMineSpawnPool.json").ToList();
                
                isLoaded = true;
                Debug.Log($"[GuildMineManager] 配置加载完成！基础配置:{mineConfig.Count}, 等级配置:{mineLevelConfigs.Count}, 掉落配置:{mineDropConfigs.Count}, 奖励配置:{mineRewardConfigs.Count}, 矿层配置:{mineLayerConfigs.Count}, 掉落池:{mineSpawnPool.Count}条");
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildMineManager] 配置加载失败: {e.Message}");
            }
        }
        
        public bool IsLoaded() => isLoaded;
        
        /// <summary>
        /// 获取配置值
        /// </summary>
        public int GetConfigValue(string configName, int defaultValue)
        {
            if (mineConfig.TryGetValue(configName, out string value))
            {
                if (int.TryParse(value, out int intValue))
                    return intValue;
            }
            return defaultValue;
        }
        
        /// <summary>
        /// 加载配置数组（从StreamingAssets）
        /// </summary>
        private T[] LoadConfigArray<T>(string fileName)
        {
            string path = System.IO.Path.Combine(Application.streamingAssetsPath, "Config", fileName);
            
            if (!System.IO.File.Exists(path))
            {
                Debug.LogError($"[GuildMineManager] 配置文件不存在: {path}");
                return new T[0];
            }
            
            string json = System.IO.File.ReadAllText(path);
            var wrapper = JsonUtility.FromJson<ConfigArrayWrapper<T>>("{\"items\":" + json + "}");
            return wrapper.items;
        }
        
        /// <summary>
        /// 获取配置值
        /// </summary>
        private int GetConfigInt(string key, int defaultValue = 0)
        {
            if (mineConfig.TryGetValue(key, out string value))
            {
                if (int.TryParse(value, out int result))
                    return result;
            }
            return defaultValue;
        }
        
        [Serializable]
        private class ConfigArrayWrapper<T>
        {
            public T[] items;
        }
        
        /// <summary>
        /// 生成新矿山（每日刷新）
        /// </summary>
        public GuildMineInfo GenerateNewMine(string guildID, int currentMineLevel, int currentMineExp)
        {
            int width = GetConfigInt("MineWidth", 20);
            int height = GetConfigInt("MineHeight", 20);
            int layers = GetConfigInt("MineLayers", 5);
            int refreshHour = GetConfigInt("RefreshHour", 0);
            
            // 计算下次刷新时间（明天的refreshHour点）
            DateTime now = DateTime.Now;
            DateTime nextRefresh = new DateTime(now.Year, now.Month, now.Day, refreshHour, 0, 0).AddDays(1);
            
            var mineInfo = new GuildMineInfo
            {
                guildID = guildID,
                mineID = $"mine_{guildID}_{DateTime.Now:yyyyMMdd}",
                createTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                refreshTime = ((DateTimeOffset)nextRefresh).ToUnixTimeSeconds(),
                width = width,
                height = height,
                totalLayers = layers,
                mineLevel = currentMineLevel,
                mineExp = currentMineExp,
                totalCellsDug = 0,
                dugCellsByLayer = new Dictionary<int, List<Vector2Int>>(),
                treasurePool = new List<GuildMineTreasure>(),
                itemPool = new List<GuildMineItem>(),
                layerConfigs = new List<MineLayerConfig>(),
                spawnedTreasures = new List<MineTreasureSpawn>(),
                spawnedItems = new List<MineItemSpawn>()
            };
            
            // 初始化每层的挖掘记录
            for (int i = 1; i <= layers; i++)
            {
                mineInfo.dugCellsByLayer[i] = new List<Vector2Int>();
            }
            
            // 🆕 预生成每层的配置、宝物位置、物品位置
            GenerateLayerConfigs(mineInfo);
            GenerateSpawnedObjects(mineInfo);  // 🆕 从统一掉落池生成
            
            Debug.Log($"[GuildMineManager] 生成新矿山: {mineInfo.mineID}, 尺寸:{width}x{height}x{layers}, 等级:{currentMineLevel}, 经验:{currentMineExp}");
            Debug.Log($"[GuildMineManager] 预生成宝物: {mineInfo.spawnedTreasures.Count}个, 物品: {mineInfo.spawnedItems.Count}个");
            
            OnMineRefreshed?.Invoke(mineInfo);
            return mineInfo;
        }
        
        /// <summary>
        /// 生成每层的配置
        /// </summary>
        private void GenerateLayerConfigs(GuildMineInfo mineInfo)
        {
            mineInfo.layerConfigs.Clear();
            
            for (int layer = 1; layer <= mineInfo.totalLayers; layer++)
            {
                var layerConfig = mineLayerConfigs?.FirstOrDefault(c => c.Layer == layer);
                if (layerConfig != null)
                {
                    mineInfo.layerConfigs.Add(new MineLayerConfig
                    {
                        layer = layer,
                        unitHardness = layerConfig.UnitHardness,
                        defaultUnitID = layerConfig.DefaultUnitID
                    });
                }
            }
            
            Debug.Log($"[GuildMineManager] 生成了{mineInfo.layerConfigs.Count}层配置");
        }
        
        /// <summary>
        /// 🆕 从统一掉落池生成宝物和物品（每层5-8个）
        /// </summary>
        private void GenerateSpawnedObjects(GuildMineInfo mineInfo)
        {
            mineInfo.spawnedTreasures.Clear();
            mineInfo.spawnedItems.Clear();
            System.Random random = new System.Random();
            
            Debug.Log($"[GuildMineManager] 开始从统一掉落池生成，配置数量: {mineSpawnPool?.Count ?? 0}");
            
            // 🆕 获取公会挖掘等级加成
            float mineLevelBonus = GetMineLevelBonus(mineInfo.mineLevel);
            Debug.Log($"[GuildMineManager] 📊 公会挖掘等级: {mineInfo.mineLevel}, 概率加成参数(b): {mineLevelBonus:F3}");
            
            // 对每一层进行生成
            for (int layer = 1; layer <= mineInfo.totalLayers; layer++)
            {
                // 获取这一层的掉落池
                var poolForLayer = mineSpawnPool?.Where(p => p.Layer == layer).ToList();
                Debug.Log($"[GuildMineManager] 第{layer}层掉落池: {poolForLayer?.Count ?? 0}个配置");
                
                if (poolForLayer == null || poolForLayer.Count == 0)
                    continue;
                
                // 🆕 应用挖掘等级加成到掉落池
                var adjustedPool = ApplyMineLevelBonus(poolForLayer, mineLevelBonus);
                
                // 计算总权重（应该是100）
                float totalWeight = adjustedPool.Sum(p => p.adjustedWeight);
                Debug.Log($"[GuildMineManager] 第{layer}层调整后总权重: {totalWeight:F2}");
                
                if (totalWeight <= 0)
                    continue;
                
                // 每层生成5-8个对象（宝物或物品）
                int objectCount = random.Next(5, 9);
                HashSet<Vector2Int> usedPositions = new HashSet<Vector2Int>();
                
                for (int i = 0; i < objectCount; i++)
                {
                    // 🆕 使用float随机数，按调整后的权重选择
                    float roll = (float)(random.NextDouble() * totalWeight);
                    float accumulatedWeight = 0f;
                    GuildMineSpawnPoolData selected = null;
                    
                    foreach (var adjustedData in adjustedPool)
                    {
                        accumulatedWeight += adjustedData.adjustedWeight;
                        if (roll < accumulatedWeight)
                        {
                            selected = adjustedData.originalData;
                            break;
                        }
                    }
                    
                    if (selected == null)
                        continue;
                    
                    // 根据类型生成宝物或物品
                    if (selected.SpawnType == "Treasure")
                    {
                        GenerateSingleTreasure(mineInfo, layer, selected.SpawnID, ref usedPositions, random);
                    }
                    else if (selected.SpawnType == "Item")
                    {
                        GenerateSingleItem(mineInfo, layer, selected.SpawnID, selected.MinCount, selected.MaxCount, ref usedPositions, random);
                    }
                }
            }
            
            Debug.Log($"[GuildMineManager] 预生成完成: 宝物{mineInfo.spawnedTreasures.Count}个, 物品{mineInfo.spawnedItems.Count}个");
        }
        
        /// <summary>
        /// 生成单个宝物（和正常地块逻辑完全一致）
        /// </summary>
        private void GenerateSingleTreasure(GuildMineInfo mineInfo, int layer, int treasureID, ref HashSet<Vector2Int> usedPositions, System.Random random)
        {
            // 🔄 从TreasureAdapter获取宝物对象（和正常地块一样）
            var treasureObj = TreasureAdapter.GetTreasureByID(treasureID);
            if (treasureObj == null || treasureObj.Shape == null || treasureObj.Shape.Count == 0)
            {
                Debug.LogWarning($"[GuildMineManager] 宝物ID={treasureID} 没有有效的Shape");
                return;
            }
            
            // 随机位置（尝试放置宝物）
            Vector2Int startPos = Vector2Int.zero;
            bool placed = false;
            int attempts = 0;
            
            while (!placed && attempts < 100)
            {
                startPos = new Vector2Int(random.Next(0, mineInfo.width), random.Next(0, mineInfo.height));
                
                // 检查宝物所有格子是否都在范围内且不重叠
                bool canPlace = true;
                foreach (var shapePos in treasureObj.Shape)
                {
                    int absX = startPos.x + shapePos.x;
                    int absY = startPos.y + shapePos.y;
                    
                    // 检查是否超出边界
                    if (absX < 0 || absX >= mineInfo.width || absY < 0 || absY >= mineInfo.height)
                    {
                        canPlace = false;
                        break;
                    }
                    
                    // 检查是否与已有对象重叠
                    if (usedPositions.Contains(new Vector2Int(absX, absY)))
                    {
                        canPlace = false;
                        break;
                    }
                }
                
                if (canPlace)
                {
                    placed = true;
                    
                    // 标记所有格子为已占用
                    foreach (var shapePos in treasureObj.Shape)
                    {
                        int absX = startPos.x + shapePos.x;
                        int absY = startPos.y + shapePos.y;
                        usedPositions.Add(new Vector2Int(absX, absY));
                    }
                }
                
                attempts++;
            }
            
            if (!placed)
            {
                Debug.LogWarning($"[GuildMineManager] 第{layer}层无法放置宝物ID={treasureID}，尝试了{attempts}次");
                return;
            }
            
            // 🆕 创建宝物spawn，包含完整shape
            var treasureSpawn = new MineTreasureSpawn
            {
                layer = layer,
                position = startPos,
                treasureID = treasureID,
                isCollected = false,
                shape = new List<MineTreasureSpawn.ShapeCell>()
            };
            
            // 🆕 为每个格子记录绝对位置和partIndex（和BoardSpawner一样）
            for (int partIdx = 0; partIdx < treasureObj.Shape.Count; partIdx++)
            {
                var shapePos = treasureObj.Shape[partIdx];
                treasureSpawn.shape.Add(new MineTreasureSpawn.ShapeCell
                {
                    x = startPos.x + shapePos.x,
                    y = startPos.y + shapePos.y,
                    partIndex = partIdx
                });
            }
            
            mineInfo.spawnedTreasures.Add(treasureSpawn);
            Debug.Log($"[GuildMineManager] ✅ 第{layer}层放置宝物: {treasureObj.treasureName} 起始位置({startPos.x},{startPos.y}) 共{treasureSpawn.shape.Count}格");
        }
        
        /// <summary>
        /// 生成单个物品
        /// </summary>
        private void GenerateSingleItem(GuildMineInfo mineInfo, int layer, int itemID, int minCount, int maxCount, ref HashSet<Vector2Int> usedPositions, System.Random random)
        {
            // 获取物品配置
            var itemConfig = ItemSystem.ItemManager.Instance?.GetItemConfig(itemID);
            if (itemConfig == null)
            {
                Debug.LogWarning($"[GuildMineManager] 物品ID={itemID} 没有有效的配置");
                return;
            }
            
            // 随机位置（避免重复）
            Vector2Int pos;
            int attempts = 0;
            do
            {
                pos = new Vector2Int(random.Next(0, mineInfo.width), random.Next(0, mineInfo.height));
                attempts++;
            } while (usedPositions.Contains(pos) && attempts < 100);
            
            if (attempts >= 100)
            {
                Debug.LogWarning($"[GuildMineManager] 第{layer}层无法放置物品ID={itemID}，尝试了{attempts}次");
                return;
            }
            
            usedPositions.Add(pos);
            
            // 随机数量
            int amount = random.Next(minCount, maxCount + 1);
            
            mineInfo.spawnedItems.Add(new MineItemSpawn
            {
                layer = layer,
                position = pos,
                itemID = itemID,
                count = amount,
                isCollected = false
            });
            
            Debug.Log($"[GuildMineManager] ✅ 第{layer}层放置物品: {itemConfig.DisplayName} x{amount} 位置:({pos.x},{pos.y})");
        }
        
        /// <summary>
        /// 挖掘格子
        /// </summary>
        public async Task<(bool success, string message, GuildMineTreasure treasure, GuildMineItem item)> DigCell(
            GuildMineInfo mine, 
            int layer, 
            Vector2Int cellPos, 
            string playerID, 
            string playerName)
        {
            if (mine == null)
                return (false, "矿山不存在", null, null);
                
            // 检查格子是否已挖
            if (mine.IsCellDug(layer, cellPos))
                return (false, "该格子已被挖掘", null, null);
            
            // 🆕 检查玩家体力
            var player = DigManager.Instance?.Player;
            if (player != null)
            {
                int staminaCost = GetConfigInt("DigStaminaCost", 1);
                if (!player.ConsumeMineStamina(staminaCost))
                {
                    return (false, $"体力不足，需要{staminaCost}体力", null, null);
                }
                Debug.Log($"[GuildMineManager] 玩家 {playerName} 消耗 {staminaCost} 体力，剩余: {player.MineStamina}/{player.MaxMineStamina}");
            }
            
            // 标记格子为已挖
            mine.MarkCellDug(layer, cellPos);
            
            // 计算掉落
            var (treasure, item) = CalculateDrop(mine, layer, playerID, playerName);
            
            // 添加到宝物池/物品池
            if (treasure != null)
            {
                mine.treasurePool.Add(treasure);
                OnTreasureFound?.Invoke(treasure);
                Debug.Log($"[GuildMineManager] 玩家 {playerName} 在第{layer}层挖出宝物: {treasure.treasureName} (稀有度:{treasure.rarity})");
            }
            
            if (item != null)
            {
                mine.itemPool.Add(item);
                OnItemFound?.Invoke(item);
                Debug.Log($"[GuildMineManager] 玩家 {playerName} 在第{layer}层挖出物品: {item.itemName} x{item.count}");
            }
            
            // 🆕 增加玩家个人挖掘贡献点
            if (player != null)
            {
                int contributionPerDig = GetConfigInt("DigContributionGain", 5);
                player.AddMineContribution(contributionPerDig);
                player.TodayMineDigCount++;
                
                // 保存玩家数据
                DigManager.Instance.SavePlayerData();
            }
            
            // 增加公会矿山经验
            int expPerDig = GetConfigInt("DigExpGain", 10);
            mine.mineExp += expPerDig;
            
            // 检查公会矿山是否升级
            CheckAndLevelUp(mine);
            
            // 🆕 保存矿山数据
            await GuildManager.Instance.UpdateGuildMineInfo(mine);
            
            await Task.CompletedTask;
            return (true, "挖掘成功", treasure, item);
        }
        
        /// <summary>
        /// 计算掉落
        /// </summary>
        private (GuildMineTreasure treasure, GuildMineItem item) CalculateDrop(
            GuildMineInfo mine, 
            int layer, 
            string playerID, 
            string playerName)
        {
            GuildMineTreasure treasure = null;
            GuildMineItem item = null;
            
            // 获取当前挖掘等级的稀有度加成
            int rarityBonus = GetMineRarityBonus(mine.mineLevel);
            
            // 获取该层的掉落配置
            var layerDrops = mineDropConfigs.Where(d => d.Layer == layer).ToList();
            
            foreach (var drop in layerDrops)
            {
                // 应用稀有度加成
                float finalDropRate = drop.BaseDropRate + (rarityBonus * 0.1f); // 每点加成增加0.1%
                
                // 随机判断是否掉落
                float roll = UnityEngine.Random.Range(0f, 100f);
                
                if (roll < finalDropRate)
                {
                    if (drop.DropType == "Treasure")
                    {
                        // 生成宝物
                        treasure = GenerateRandomTreasure(drop.Rarity, playerID, playerName);
                    }
                    else if (drop.DropType == "Item")
                    {
                        // 生成物品
                        item = GenerateRandomItem(drop.Rarity, playerID, playerName);
                    }
                    
                    // 每个格子只掉落一个东西
                    if (treasure != null || item != null)
                        break;
                }
            }
            
            return (treasure, item);
        }
        
        /// <summary>
        /// 生成随机宝物
        /// </summary>
        private GuildMineTreasure GenerateRandomTreasure(string rarityStr, string playerID, string playerName)
        {
            if (!Enum.TryParse<TreasureRarity>(rarityStr, out var rarity))
                return null;
            
            // 从配置中随机选择该稀有度的宝物
            var allTreasures = ConfigManager.Instance.GetAllTreasureConfigs();
            var treasures = allTreasures.Where(t => t.Rarity == rarityStr).ToList();
            
            if (treasures.Count == 0)
            {
                Debug.LogWarning($"[GuildMineManager] 未找到稀有度为 {rarityStr} 的宝物配置");
                return null;
            }
            
            var treasureConfig = treasures[UnityEngine.Random.Range(0, treasures.Count)];
            
            return new GuildMineTreasure
            {
                treasureID = Guid.NewGuid().ToString(),
                treasureConfigID = treasureConfig.ID,
                treasureName = treasureConfig.Name,
                rarity = rarity,
                count = 1,
                dugByPlayerID = playerID,
                dugByPlayerName = playerName,
                dugTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                claimedByPlayers = new List<string>()
            };
        }
        
        /// <summary>
        /// 生成随机物品
        /// </summary>
        private GuildMineItem GenerateRandomItem(string rarityStr, string playerID, string playerName)
        {
            // 从配置中随机选择该稀有度的物品
            var allItems = ConfigManager.Instance.GetAllItemConfigs();
            var items = allItems.Where(i => i.Rarity == rarityStr).ToList();
            
            if (items.Count == 0)
            {
                Debug.LogWarning($"[GuildMineManager] 未找到稀有度为 {rarityStr} 的物品配置");
                return null;
            }
            
            var itemConfig = items[UnityEngine.Random.Range(0, items.Count)];
            int count = UnityEngine.Random.Range(1, 4); // 随机1-3个
            
            return new GuildMineItem
            {
                itemID = itemConfig.ID,
                itemName = itemConfig.Name,
                count = count,
                dugByPlayerID = playerID,
                dugByPlayerName = playerName,
                dugTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                claimedByPlayers = new List<string>()
            };
        }
        
        /// <summary>
        /// 检查并升级
        /// </summary>
        private void CheckAndLevelUp(GuildMineInfo mine)
        {
            var nextLevelConfig = mineLevelConfigs.FirstOrDefault(c => c.Level == mine.mineLevel + 1);
            if (nextLevelConfig != null && mine.mineExp >= nextLevelConfig.RequiredExp)
            {
                mine.mineLevel++;
                Debug.Log($"[GuildMineManager] 🎉 矿山升级！公会 {mine.guildID} 挖掘等级: {mine.mineLevel - 1} → {mine.mineLevel}");
            }
        }
        
        /// <summary>
        /// 获取挖掘等级的稀有度加成
        /// </summary>
        private int GetMineRarityBonus(int level)
        {
            var config = mineLevelConfigs.FirstOrDefault(c => c.Level == level);
            return config?.RarityBonus ?? 0;
        }
        
        /// <summary>
        /// 计算玩家当前体力
        /// </summary>
        public int CalculatePlayerStamina(GuildMinePlayerData playerData)
        {
            int staminaPerHour = GetConfigInt("StaminaPerHour", 5);
            return playerData.CalculateCurrentStamina(staminaPerHour);
        }
        
        /// <summary>
        /// 获取矿山奖励配置列表
        /// </summary>
        public List<GuildMineRewardConfigData> GetMineRewardConfigs()
        {
            return mineRewardConfigs;
        }
        
        /// <summary>
        /// 获取指定层的矿层配置
        /// </summary>
        public GuildMineLayerConfigData GetMineLayerConfig(int layer)
        {
            return mineLayerConfigs?.FirstOrDefault(c => c.Layer == layer);
        }
        
        /// <summary>
        /// 🆕 获取挖掘等级加成（从GuildMineLevel.csv）
        /// </summary>
        private float GetMineLevelBonus(int mineLevel)
        {
            // 加载GuildMineLevel配置（如果还没加载）
            if (mineLevelBonusConfig == null || mineLevelBonusConfig.Count == 0)
            {
                try
                {
                    mineLevelBonusConfig = LoadConfigArray<GuildMineLevelBonusData>("GuildMineLevel.json").ToList();
                    Debug.Log($"[GuildMineManager] 加载挖掘等级加成配置: {mineLevelBonusConfig.Count}个等级");
                }
                catch (Exception e)
                {
                    Debug.LogError($"[GuildMineManager] 加载GuildMineLevel.json失败: {e.Message}");
                    return 0f;
                }
            }
            
            // 查找对应等级的加成
            var levelConfig = mineLevelBonusConfig.FirstOrDefault(c => c.Level == mineLevel);
            if (levelConfig != null)
            {
                Debug.Log($"[GuildMineManager] 挖掘等级 {mineLevel} → 加成参数: {levelConfig.RarityBonus:F3}");
                return levelConfig.RarityBonus;
            }
            
            Debug.LogWarning($"[GuildMineManager] 未找到挖掘等级 {mineLevel} 的配置，使用默认加成 0");
            return 0f;
        }
        
        /// <summary>
        /// 🆕 应用挖掘等级加成到掉落池（使用指数模型）
        /// </summary>
        private List<AdjustedSpawnData> ApplyMineLevelBonus(List<GuildMineSpawnPoolData> originalPool, float bonusValue)
        {
            var adjustedPool = new List<AdjustedSpawnData>();
            
            float beta = 1.0f; // 默认调节系数
            
            foreach (var poolData in originalPool)
            {
                float rarityCoefficient = GetRarityCoefficient(poolData);
                float exponent = rarityCoefficient * bonusValue * beta;
                float coefficient = Mathf.Exp(exponent);
                float adjustedWeight = poolData.SpawnWeight * coefficient;
                
                adjustedPool.Add(new AdjustedSpawnData
                {
                    originalData = poolData,
                    adjustedWeight = adjustedWeight
                });
                
                if (bonusValue > 0.01f)
                {
                    Debug.Log($"[GuildMineManager] 📈 {poolData.SpawnType} ID:{poolData.SpawnID} → " +
                              $"原权重:{poolData.SpawnWeight} → 调整后:{adjustedWeight:F2}");
                }
            }
            
            // 重新归一化权重
            float totalAdjusted = adjustedPool.Sum(p => p.adjustedWeight);
            if (totalAdjusted > 0)
            {
                foreach (var adj in adjustedPool)
                {
                    adj.adjustedWeight = (adj.adjustedWeight / totalAdjusted) * 100f;
                }
            }
            
            return adjustedPool;
        }
        
        /// <summary>
        /// 🆕 获取宝物/物品的稀有度系数
        /// </summary>
        private float GetRarityCoefficient(GuildMineSpawnPoolData poolData)
        {
            if (poolData.SpawnType == "Treasure")
            {
                var treasure = TreasureAdapter.GetTreasureByID(poolData.SpawnID);
                if (treasure != null)
                {
                    return (int)treasure.Rarity + 1;
                }
            }
            else if (poolData.SpawnType == "Item")
            {
                var itemConfig = ItemSystem.ItemManager.Instance?.GetItemConfig(poolData.SpawnID);
                if (itemConfig != null)
                {
                    return GetItemRarityValue(itemConfig.Rarity);
                }
            }
            
            return 1f;
        }
        
        /// <summary>
        /// 🆕 将物品稀有度字符串转换为数值系数
        /// </summary>
        private float GetItemRarityValue(string rarityString)
        {
            switch (rarityString?.ToLower())
            {
                case "common": case "普通": return 1f;
                case "rare": case "稀有": case "下品": return 2f;
                case "epic": case "史诗": case "中品": return 3f;
                case "legendary": case "传说": case "上品": return 4f;
                case "mythic": case "无双": case "极品": return 5f;
                default: return 1f;
            }
        }
        
        // 🆕 挖掘等级加成配置缓存
        private List<GuildMineLevelBonusData> mineLevelBonusConfig = new List<GuildMineLevelBonusData>();
    }
    
    // ==================== 配置数据结构 ====================
    
    [Serializable]
    public class GuildMineConfigData
    {
        public int ID;
        public string ConfigName;
        public string ConfigValue;
        public string Description;
    }
    
    [Serializable]
    public class GuildMineLevelConfigData
    {
        public int Level;
        public int RequiredExp;
        public int RarityBonus;
        public string Description;
    }
    
    [Serializable]
    public class GuildMineDropConfigData
    {
        public int ID;
        public int Layer;
        public string DropType;
        public string Rarity;
        public float BaseDropRate;
        public string Description;
    }
    
    [Serializable]
    public class GuildMineRewardConfigData
    {
        public int ID;
        public string ItemName;
        public int ItemID;
        public string ItemType;
        public int Amount;
        public int CostMineContribution;
        public string LimitType;
        public int LimitCount;
        public string IconPath;
        public string Description;
    }
    
    /// <summary>
    /// 矿层配置数据（对应GuildMineLayerConfig.csv）
    /// </summary>
    [Serializable]
    public class GuildMineLayerConfigData
    {
        public int Layer;
        public int Width;
        public int Height;
        public int UnitHardness;
        public string DefaultUnitID;  // 🆕 字符串ID，如"unit_dirt"
        public string Description;
    }
    
    /// <summary>
    /// 🆕 统一掉落池配置数据（对应GuildMineSpawnPool.csv）
    /// 宝物和物品混合在一个池子里，权重总和为100
    /// </summary>
    [Serializable]
    public class GuildMineSpawnPoolData
    {
        public int ID;
        public int Layer;
        public string SpawnType;     // "Treasure" 或 "Item"
        public int SpawnID;          // 宝物ID或物品ID
        public int SpawnWeight;      // 权重（每层总和=100）
        public int MinCount;         // 最小数量（仅物品有效）
        public int MaxCount;         // 最大数量（仅物品有效）
        public string Description;
    }
    
    /// <summary>
    /// 🆕 挖掘等级加成配置（对应GuildMineLevel.csv）
    /// </summary>
    [Serializable]
    public class GuildMineLevelBonusData
    {
        public int Level;
        public int ExpRequired;
        public float RarityBonus;  // 概率加成参数（数学模型的b）
        public string Description;
    }
    
    /// <summary>
    /// 🆕 调整后的掉落数据（应用加成后）
    /// </summary>
    public class AdjustedSpawnData
    {
        public GuildMineSpawnPoolData originalData;
        public float adjustedWeight;
    }
}

