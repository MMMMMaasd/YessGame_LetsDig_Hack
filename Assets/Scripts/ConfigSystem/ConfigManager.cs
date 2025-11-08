using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
// using Newtonsoft.Json; // 改用Unity内置JsonUtility

namespace ConfigSystem
{
    /// <summary>
    /// 配置管理器 - 负责加载和管理所有配置表数据
    /// 支持热更新、数据缓存、快速查询
    /// </summary>
    public class ConfigManager : MonoBehaviour
    {
        [Header("配置设置")]
        [SerializeField] private bool loadFromStreamingAssets = true;
        [SerializeField] private bool enableHotUpdate = true;
        [SerializeField] private string configPath = "Config";
        
        // 单例
        private static ConfigManager _instance;
        public static ConfigManager Instance
        {
            get
            {
                if (_instance == null && Application.isPlaying)
                {
                    GameObject go = new GameObject("ConfigManager");
                    _instance = go.AddComponent<ConfigManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        // 配置数据缓存
        private Dictionary<int, ResourceConfig> _resourceConfigs = new Dictionary<int, ResourceConfig>();
        private Dictionary<int, BuildingConfig> _buildingConfigs = new Dictionary<int, BuildingConfig>();
        private Dictionary<int, EquipmentConfig> _equipmentConfigs = new Dictionary<int, EquipmentConfig>();
        private Dictionary<int, DropTableConfig> _dropTableConfigs = new Dictionary<int, DropTableConfig>();
        private Dictionary<int, QuestConfig> _questConfigs = new Dictionary<int, QuestConfig>();
        private Dictionary<int, PlayerLevelConfig> _playerLevelConfigs = new Dictionary<int, PlayerLevelConfig>();
        private Dictionary<int, ItemConfig> _itemConfigs = new Dictionary<int, ItemConfig>();
        private Dictionary<int, TreasureConfig> _treasureConfigs = new Dictionary<int, TreasureConfig>();
        private Dictionary<int, TreasureSkillConfig> _treasureSkillConfigs = new Dictionary<int, TreasureSkillConfig>();  // 🆕 宝物技能配置
        private Dictionary<int, Game2048RewardConfig> _game2048RewardConfigs = new Dictionary<int, Game2048RewardConfig>();  // 🆕 墓局2048奖励配置
        private Dictionary<int, AdventureSystem.LevelConfig> _levelConfigs = new Dictionary<int, AdventureSystem.LevelConfig>();
        private Dictionary<int, RankSystem.RankConfig> _rankConfigs = new Dictionary<int, RankSystem.RankConfig>();
        private Dictionary<int, ExponentialProbabilityConfigData> _exponentialProbabilityConfigs = new Dictionary<int, ExponentialProbabilityConfigData>();
        private Dictionary<int, RarityCoefficientData> _rarityCoefficientConfigs = new Dictionary<int, RarityCoefficientData>();
        private Dictionary<string, GlobalConfigData> _globalConfigs = new Dictionary<string, GlobalConfigData>();
        private Dictionary<int, GuildBargainMerchantConfig> _guildBargainMerchantConfigs = new Dictionary<int, GuildBargainMerchantConfig>();
        
        // 🆕 LandConfig相关配置缓存
        private Dictionary<string, LandConfigData> _landConfigs = new Dictionary<string, LandConfigData>();
        private Dictionary<string, List<LandTreasureDropData>> _landTreasureDrops = new Dictionary<string, List<LandTreasureDropData>>();
        private Dictionary<string, List<LandItemDropData>> _landItemDrops = new Dictionary<string, List<LandItemDropData>>();
        private Dictionary<string, List<LandLevelConfigData>> _landLevelData = new Dictionary<string, List<LandLevelConfigData>>();
        private Dictionary<string, LandUnitData> _landUnits = new Dictionary<string, LandUnitData>();
        private Dictionary<string, List<LandUnitGridData>> _landUnitGrids = new Dictionary<string, List<LandUnitGridData>>();

        // 配置索引
        private ConfigIndex _configIndex;
        
        // 加载状态
        private bool _isLoaded = false;
        public bool IsLoaded => _isLoaded;

        // 事件
        public event System.Action OnConfigLoaded;
        public event System.Action OnConfigLoadFailed;

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
                DontDestroyOnLoad(gameObject);
                LoadAllConfigs();
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            // 🆕 清理单例引用，避免场景切换时的清理警告
            if (_instance == this)
            {
                _instance = null;
                Debug.Log("[ConfigManager] 单例已清理");
            }
        }

        /// <summary>
        /// 加载所有配置表
        /// </summary>
        public void LoadAllConfigs()
        {
            try
            {
                Debug.Log("开始加载配置表...");
                
                // 首先加载配置索引
                LoadConfigIndex();
                
                // 加载各个配置表
            LoadResourceConfigs();
            LoadBuildingConfigs();
            LoadEquipmentConfigs();
            LoadDropTableConfigs();
            LoadQuestConfigs();
            LoadPlayerLevelConfigs();
            LoadItemConfigs();
            LoadTreasureConfigs();
            LoadTreasureSkillConfigs();  // 🆕 加载宝物技能配置
            LoadGame2048RewardConfigs();  // 🆕 加载墓局2048奖励配置
            LoadLevelConfigs();
                LoadRankConfigs();
                LoadExponentialProbabilityConfigs();
                LoadRarityCoefficientConfigs();
                LoadGlobalConfigs();
                LoadGuildBargainMerchantConfigs();
                
                // 🆕 加载Land相关配置
                LoadLandUnits();
                LoadLandUnitGrids();
                LoadLandConfigs();
                LoadLandTreasureDrops();
                LoadLandItemDrops();
                LoadLandLevelData();
                
                _isLoaded = true;
                Debug.Log($"配置表加载完成! 共加载 {GetTotalConfigCount()} 条配置数据");
                OnConfigLoaded?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogError($"配置表加载失败: {e.Message}");
                _isLoaded = false;
                OnConfigLoadFailed?.Invoke();
            }
        }

        /// <summary>
        /// 重新加载配置表（热更新）
        /// </summary>
        public void ReloadConfigs()
        {
            if (!enableHotUpdate)
            {
                Debug.LogWarning("热更新功能已禁用");
                return;
            }
            
            _isLoaded = false;
            ClearAllConfigs();
            LoadAllConfigs();
        }

        /// <summary>
        /// 清空所有配置缓存
        /// </summary>
        private void ClearAllConfigs()
        {
            _resourceConfigs.Clear();
            _buildingConfigs.Clear();
            _equipmentConfigs.Clear();
            _dropTableConfigs.Clear();
            _questConfigs.Clear();
            _playerLevelConfigs.Clear();
            _itemConfigs.Clear();
            _treasureConfigs.Clear();
        }

        /// <summary>
        /// 获取配置文件路径
        /// </summary>
        private string GetConfigFilePath(string fileName)
        {
            if (loadFromStreamingAssets)
            {
                return Path.Combine(Application.streamingAssetsPath, configPath, fileName);
            }
            else
            {
                return Path.Combine(Application.persistentDataPath, configPath, fileName);
            }
        }

        /// <summary>
        /// 加载JSON文件
        /// </summary>
        private T[] LoadJsonArray<T>(string fileName)
        {
            string filePath = GetConfigFilePath(fileName);
            
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException($"配置文件不存在: {filePath}");
            }

            string jsonContent = File.ReadAllText(filePath);
            
            // 使用Unity内置JsonUtility (需要包装成对象)
            var wrapper = JsonUtility.FromJson<JsonArrayWrapper<T>>("{\"items\":" + jsonContent + "}");
            return wrapper.items;
        }

        /// <summary>
        /// 加载配置索引
        /// </summary>
        private void LoadConfigIndex()
        {
            try
            {
                string filePath = GetConfigFilePath("ConfigIndex.json");
                if (File.Exists(filePath))
                {
                    string jsonContent = File.ReadAllText(filePath);
                    _configIndex = JsonUtility.FromJson<ConfigIndex>(jsonContent);
                    Debug.Log($"配置索引加载成功，版本: {_configIndex.version}, 导出时间: {_configIndex.export_time}");
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"配置索引加载失败: {e.Message}");
            }
        }

        /// <summary>
        /// 加载资源配置
        /// </summary>
        private void LoadResourceConfigs()
        {
            var configs = LoadJsonArray<ResourceConfig>("Resource.json");
            foreach (var config in configs)
            {
                _resourceConfigs[config.ID] = config;
            }
            Debug.Log($"资源配置加载完成，共 {configs.Length} 条");
        }

        /// <summary>
        /// 加载建筑配置
        /// </summary>
        private void LoadBuildingConfigs()
        {
            var configs = LoadJsonArray<BuildingConfig>("Building.json");
            foreach (var config in configs)
            {
                _buildingConfigs[config.ID] = config;
            }
            Debug.Log($"建筑配置加载完成，共 {configs.Length} 条");
        }

        /// <summary>
        /// 加载装备配置
        /// </summary>
        private void LoadEquipmentConfigs()
        {
            var configs = LoadJsonArray<EquipmentConfig>("Equipment.json");
            foreach (var config in configs)
            {
                _equipmentConfigs[config.ID] = config;
            }
            Debug.Log($"装备配置加载完成，共 {configs.Length} 条");
        }

        /// <summary>
        /// 加载掉落表配置
        /// </summary>
        private void LoadDropTableConfigs()
        {
            var configs = LoadJsonArray<DropTableConfig>("DropTable.json");
            foreach (var config in configs)
            {
                _dropTableConfigs[config.ID] = config;
            }
            Debug.Log($"掉落表配置加载完成，共 {configs.Length} 条");
        }

        /// <summary>
        /// 加载任务配置
        /// </summary>
        private void LoadQuestConfigs()
        {
            var configs = LoadJsonArray<QuestConfig>("Quest.json");
            foreach (var config in configs)
            {
                _questConfigs[config.ID] = config;
            }
            Debug.Log($"任务配置加载完成，共 {configs.Length} 条");
        }

        /// <summary>
        /// 加载玩家等级配置
        /// </summary>
        private void LoadPlayerLevelConfigs()
        {
            var configs = LoadJsonArray<PlayerLevelConfig>("PlayerLevel.json");
            foreach (var config in configs)
            {
                _playerLevelConfigs[config.Level] = config;
            }
            Debug.Log($"玩家等级配置加载完成，共 {configs.Length} 条");
        }

        // ================== 查询接口 ==================

        /// <summary>
        /// 获取资源配置
        /// </summary>
        public ResourceConfig GetResourceConfig(int resourceId)
        {
            return _resourceConfigs.TryGetValue(resourceId, out var config) ? config : null;
        }

        /// <summary>
        /// 获取所有资源配置
        /// </summary>
        public IEnumerable<ResourceConfig> GetAllResourceConfigs()
        {
            return _resourceConfigs.Values;
        }

        /// <summary>
        /// 根据类型获取资源配置
        /// </summary>
        public IEnumerable<ResourceConfig> GetResourceConfigsByType(string type)
        {
            return _resourceConfigs.Values.Where(c => c.Type == type);
        }

        /// <summary>
        /// 获取建筑配置
        /// </summary>
        public BuildingConfig GetBuildingConfig(int buildingId)
        {
            return _buildingConfigs.TryGetValue(buildingId, out var config) ? config : null;
        }

        /// <summary>
        /// 获取建筑配置（按名称和等级）
        /// </summary>
        public BuildingConfig GetBuildingConfig(string buildingName, int level)
        {
            return _buildingConfigs.Values.FirstOrDefault(c => c.Name == buildingName && c.Level == level);
        }

        /// <summary>
        /// 获取建筑的下一级配置
        /// </summary>
        public BuildingConfig GetNextLevelBuildingConfig(string buildingName, int currentLevel)
        {
            return GetBuildingConfig(buildingName, currentLevel + 1);
        }

        /// <summary>
        /// 获取建筑的所有等级配置
        /// </summary>
        public IEnumerable<BuildingConfig> GetBuildingConfigsByName(string buildingName)
        {
            return _buildingConfigs.Values.Where(c => c.Name == buildingName).OrderBy(c => c.Level);
        }

        /// <summary>
        /// 获取装备配置
        /// </summary>
        public EquipmentConfig GetEquipmentConfig(int equipmentId)
        {
            return _equipmentConfigs.TryGetValue(equipmentId, out var config) ? config : null;
        }

        /// <summary>
        /// 根据类型获取装备配置
        /// </summary>
        public IEnumerable<EquipmentConfig> GetEquipmentConfigsByType(string type)
        {
            return _equipmentConfigs.Values.Where(c => c.Type == type);
        }

        /// <summary>
        /// 根据稀有度获取装备配置
        /// </summary>
        public IEnumerable<EquipmentConfig> GetEquipmentConfigsByRarity(string rarity)
        {
            return _equipmentConfigs.Values.Where(c => c.Rarity == rarity);
        }

        /// <summary>
        /// 获取玩家等级可解锁的装备
        /// </summary>
        public IEnumerable<EquipmentConfig> GetUnlockedEquipments(int playerLevel)
        {
            return _equipmentConfigs.Values.Where(c => c.UnlockLevel <= playerLevel);
        }

        /// <summary>
        /// 获取掉落表配置
        /// </summary>
        public DropTableConfig GetDropTableConfig(int dropTableId)
        {
            return _dropTableConfigs.TryGetValue(dropTableId, out var config) ? config : null;
        }

        /// <summary>
        /// 根据土地类型获取掉落表
        /// </summary>
        public IEnumerable<DropTableConfig> GetDropTableConfigsByLandType(string landType)
        {
            return _dropTableConfigs.Values.Where(c => c.LandType == landType);
        }

        /// <summary>
        /// 获取任务配置
        /// </summary>
        public QuestConfig GetQuestConfig(int questId)
        {
            return _questConfigs.TryGetValue(questId, out var config) ? config : null;
        }

        /// <summary>
        /// 根据类型获取任务配置
        /// </summary>
        public IEnumerable<QuestConfig> GetQuestConfigsByType(string type)
        {
            return _questConfigs.Values.Where(c => c.Type == type);
        }

        /// <summary>
        /// 获取玩家等级可解锁的任务
        /// </summary>
        public IEnumerable<QuestConfig> GetUnlockedQuests(int playerLevel)
        {
            return _questConfigs.Values.Where(c => c.UnlockLevel <= playerLevel);
        }

        /// <summary>
        /// 获取玩家等级配置
        /// </summary>
        public PlayerLevelConfig GetPlayerLevelConfig(int level)
        {
            return _playerLevelConfigs.TryGetValue(level, out var config) ? config : null;
        }

        /// <summary>
        /// 根据经验值获取玩家等级
        /// </summary>
        public int GetPlayerLevelByExp(int currentExp)
        {
            int level = 1;
            foreach (var config in _playerLevelConfigs.Values.OrderBy(c => c.Level))
            {
                if (currentExp >= config.RequiredExp)
                    level = config.Level;
                else
                    break;
            }
            return level;
        }

        /// <summary>
        /// 获取升级到指定等级需要的经验
        /// </summary>
        public int GetRequiredExpForLevel(int targetLevel)
        {
            var config = GetPlayerLevelConfig(targetLevel);
            return config?.RequiredExp ?? 0;
        }

        /// <summary>
        /// 获取最大等级
        /// </summary>
        public int GetMaxLevel()
        {
            return _playerLevelConfigs.Keys.Max();
        }

        /// <summary>
        /// 加载物品配置
        /// </summary>
        private void LoadItemConfigs()
        {
            var configs = LoadJsonArray<ItemConfig>("Item.json");
            foreach (var config in configs)
            {
                _itemConfigs[config.ID] = config;
            }
            Debug.Log($"物品配置加载完成，共 {configs.Length} 条");
        }

        /// <summary>
        /// 获取物品配置
        /// </summary>
        public ItemConfig GetItemConfig(int itemId)
        {
            return _itemConfigs.TryGetValue(itemId, out var config) ? config : null;
        }

        /// <summary>
        /// 获取所有物品配置
        /// </summary>
        public IEnumerable<ItemConfig> GetAllItemConfigs()
        {
            return _itemConfigs.Values;
        }

        /// <summary>
        /// 根据类型获取物品配置
        /// </summary>
        public IEnumerable<ItemConfig> GetItemConfigsByType(string type)
        {
            return _itemConfigs.Values.Where(c => c.Type == type);
        }

        /// <summary>
        /// 根据名称获取物品配置
        /// </summary>
        public ItemConfig GetItemConfigByName(string itemName)
        {
            return _itemConfigs.Values.FirstOrDefault(c => c.Name == itemName || c.DisplayName == itemName);
        }

        /// <summary>
        /// 获取可使用的物品配置
        /// </summary>
        public IEnumerable<ItemConfig> GetUsableItemConfigs()
        {
            return _itemConfigs.Values.Where(c => c.CanUse);
        }

        /// <summary>
        /// 获取配置总数
        /// </summary>
        private int GetTotalConfigCount()
        {
            return _resourceConfigs.Count + _buildingConfigs.Count + _equipmentConfigs.Count + 
                   _dropTableConfigs.Count + _questConfigs.Count + _playerLevelConfigs.Count + 
                   _itemConfigs.Count + _treasureConfigs.Count + _treasureSkillConfigs.Count +
                   _levelConfigs.Count + _rankConfigs.Count;
        }
        
        /// <summary>
        /// 加载官爵配置
        /// </summary>
        private void LoadRankConfigs()
        {
            var configs = LoadJsonArray<RankSystem.RankConfig>("Rank.json");
            foreach (var config in configs)
            {
                _rankConfigs[config.ID] = config;
            }
            Debug.Log($"官爵配置加载完成，共 {_rankConfigs.Count} 条");
        }
        
        /// <summary>
        /// 加载指数概率配置
        /// </summary>
        private void LoadExponentialProbabilityConfigs()
        {
            try
            {
                var configs = LoadJsonArray<ExponentialProbabilityConfigData>("ExponentialProbabilityConfig.json");
                foreach (var config in configs)
                {
                    _exponentialProbabilityConfigs[config.ID] = config;
                }
                Debug.Log($"指数概率配置加载完成，共 {_exponentialProbabilityConfigs.Count} 条");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"指数概率配置加载失败: {e.Message}，将使用默认配置");
            }
        }
        
        /// <summary>
        /// 加载稀有度系数配置
        /// </summary>
        private void LoadRarityCoefficientConfigs()
        {
            try
            {
                var configs = LoadJsonArray<RarityCoefficientData>("RarityCoefficient.json");
                foreach (var config in configs)
                {
                    _rarityCoefficientConfigs[config.ID] = config;
                }
                Debug.Log($"稀有度系数配置加载完成，共 {_rarityCoefficientConfigs.Count} 条");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"稀有度系数配置加载失败: {e.Message}，将使用默认配置");
            }
        }
        
        /// <summary>
        /// 加载全局配置
        /// </summary>
        private void LoadGlobalConfigs()
        {
            try
            {
                var configs = LoadJsonArray<GlobalConfigData>("GlobalConfig.json");
                foreach (var config in configs)
                {
                    _globalConfigs[config.ConfigKey] = config;
                }
                Debug.Log($"全局配置加载完成，共 {_globalConfigs.Count} 条");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"全局配置加载失败: {e.Message}，将使用默认配置");
            }
        }
        
        /// <summary>
        /// 加载公会砍价商人配置
        /// </summary>
        private void LoadGuildBargainMerchantConfigs()
        {
            try
            {
                var configs = LoadJsonArray<GuildBargainMerchantConfig>("GuildBargainMerchant.json");
                foreach (var config in configs)
                {
                    _guildBargainMerchantConfigs[config.ID] = config;
                }
                Debug.Log($"公会砍价商人配置加载完成，共 {_guildBargainMerchantConfigs.Count} 条");
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"公会砍价商人配置加载失败: {e.Message}");
            }
        }
        
        /// <summary>
        /// 获取全局配置值
        /// </summary>
        public string GetGlobalConfig(string key, string defaultValue = "")
        {
            return _globalConfigs.TryGetValue(key, out var config) ? config.ConfigValue : defaultValue;
        }
        
        /// <summary>
        /// 获取公会砍价商人配置
        /// </summary>
        public GuildBargainMerchantConfig GetGuildBargainMerchantConfig(int id)
        {
            return _guildBargainMerchantConfigs.TryGetValue(id, out var config) ? config : null;
        }
        
        /// <summary>
        /// 获取所有公会砍价商人配置
        /// </summary>
        public List<GuildBargainMerchantConfig> GetAllGuildBargainMerchantConfigs()
        {
            return new List<GuildBargainMerchantConfig>(_guildBargainMerchantConfigs.Values);
        }
        
        /// <summary>
        /// 随机获取一个公会砍价商人配置
        /// </summary>
        public GuildBargainMerchantConfig GetRandomGuildBargainMerchantConfig()
        {
            if (_guildBargainMerchantConfigs.Count == 0)
                return null;
            
            var configs = new List<GuildBargainMerchantConfig>(_guildBargainMerchantConfigs.Values);
            int randomIndex = UnityEngine.Random.Range(0, configs.Count);
            return configs[randomIndex];
        }
        
        /// <summary>
        /// 获取全局配置值（整数）
        /// </summary>
        public int GetGlobalConfigInt(string key, int defaultValue = 0)
        {
            var value = GetGlobalConfig(key);
            return int.TryParse(value, out int result) ? result : defaultValue;
        }
        
        /// <summary>
        /// 获取全局配置值（布尔）
        /// </summary>
        public bool GetGlobalConfigBool(string key, bool defaultValue = false)
        {
            var value = GetGlobalConfig(key);
            return bool.TryParse(value, out bool result) ? result : defaultValue;
        }
        
        /// <summary>
        /// 获取指数概率配置
        /// </summary>
        public ExponentialProbabilityConfigData GetExponentialProbabilityConfig(int configID = 1)
        {
            return _exponentialProbabilityConfigs.TryGetValue(configID, out var config) ? config : null;
        }
        
        /// <summary>
        /// 获取稀有度系数配置
        /// </summary>
        public RarityCoefficientData GetRarityCoefficientConfig(string rarityName, string rarityType)
        {
            return _rarityCoefficientConfigs.Values.FirstOrDefault(c => 
                c.RarityName == rarityName && c.RarityType == rarityType);
        }
        
        /// <summary>
        /// 获取所有稀有度系数配置
        /// </summary>
        public IEnumerable<RarityCoefficientData> GetAllRarityCoefficientConfigs()
        {
            return _rarityCoefficientConfigs.Values;
        }
        
        /// <summary>
        /// 获取官爵配置
        /// </summary>
        public RankSystem.RankConfig GetRankConfig(int rankID)
        {
            return _rankConfigs.TryGetValue(rankID, out var config) ? config : null;
        }
        
        /// <summary>
        /// 获取所有官爵配置
        /// </summary>
        public RankSystem.RankConfig[] GetAllRankConfigs()
        {
            return _rankConfigs.Values.ToArray();
        }

        /// <summary>
        /// 获取配置版本信息
        /// </summary>
        public string GetConfigVersion()
        {
            return _configIndex?.version ?? "Unknown";
        }

        /// <summary>
        /// 获取配置导出时间
        /// </summary>
        public string GetConfigExportTime()
        {
            return _configIndex?.export_time ?? "Unknown";
        }

        // ================== 调试接口 ==================

        [ContextMenu("重新加载配置")]
        public void ReloadConfigsFromMenu()
        {
            ReloadConfigs();
        }

        [ContextMenu("打印配置信息")]
        public void PrintConfigInfo()
        {
            Debug.Log($"配置信息:\n" +
                     $"资源配置: {_resourceConfigs.Count} 条\n" +
                     $"建筑配置: {_buildingConfigs.Count} 条\n" +
                     $"装备配置: {_equipmentConfigs.Count} 条\n" +
                     $"掉落表配置: {_dropTableConfigs.Count} 条\n" +
                     $"任务配置: {_questConfigs.Count} 条\n" +
                     $"等级配置: {_playerLevelConfigs.Count} 条\n" +
                     $"版本: {GetConfigVersion()}\n" +
                     $"导出时间: {GetConfigExportTime()}");
        }

        #region 宝物配置相关方法

        /// <summary>
        /// 加载宝物配置
        /// </summary>
        private void LoadTreasureConfigs()
        {
            var configs = LoadJsonArray<TreasureConfig>("Treasure.json");
            foreach (var config in configs)
            {
                _treasureConfigs[config.ID] = config;
                
                // 🆕 Debug: 检查方天画戟的IsAnimated字段
                if (config.Name == "T_FangTianHuaJi")
                {
                    Debug.Log($"[ConfigManager] 🔍 方天画戟加载:");
                    Debug.Log($"  - ID: {config.ID}");
                    Debug.Log($"  - IsAnimated: {config.IsAnimated}");
                    Debug.Log($"  - AnimatorPath: {config.AnimatorPath ?? "null"}");
                }
            }
            Debug.Log($"宝物配置加载完成，共 {configs.Length} 条");
        }

        /// <summary>
        /// 🆕 加载宝物技能配置
        /// </summary>
        private void LoadTreasureSkillConfigs()
        {
            try
            {
                var configs = LoadJsonArray<TreasureSkillConfig>("TreasureSkill.json");
                foreach (var config in configs)
                {
                    _treasureSkillConfigs[config.SkillID] = config;
                }
                Debug.Log($"宝物技能配置加载完成，共 {configs.Length} 条");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"宝物技能配置加载失败: {e.Message}");
            }
        }

        /// <summary>
        /// 🆕 加载墓局2048奖励配置
        /// </summary>
        private void LoadGame2048RewardConfigs()
        {
            try
            {
                var configs = LoadJsonArray<Game2048RewardConfig>("Game2048Reward.json");
                foreach (var config in configs)
                {
                    _game2048RewardConfigs[config.MergeNumber] = config;
                }
                Debug.Log($"墓局2048奖励配置加载完成，共 {configs.Length} 条");
            }
            catch (Exception e)
            {
                Debug.LogWarning($"墓局2048奖励配置加载失败: {e.Message}");
            }
        }

        /// <summary>
        /// 获取宝物配置
        /// </summary>
        public TreasureConfig GetTreasureConfig(int treasureId)
        {
            return _treasureConfigs.TryGetValue(treasureId, out var config) ? config : null;
        }

        /// <summary>
        /// 🆕 获取宝物技能配置
        /// </summary>
        public TreasureSkillConfig GetTreasureSkillConfig(int skillId)
        {
            return _treasureSkillConfigs.TryGetValue(skillId, out var config) ? config : null;
        }

        /// <summary>
        /// 🆕 获取宝物的所有技能配置
        /// </summary>
        public List<TreasureSkillConfig> GetTreasureSkills(int treasureId)
        {
            var skills = new List<TreasureSkillConfig>();
            var treasureConfig = GetTreasureConfig(treasureId);
            if (treasureConfig != null)
            {
                foreach (var skillID in treasureConfig.GetSkillIDs())
                {
                    var skillConfig = GetTreasureSkillConfig(skillID);
                    if (skillConfig != null)
                    {
                        skills.Add(skillConfig);
                    }
                }
            }
            return skills;
        }

        /// <summary>
        /// 🆕 获取墓局2048奖励配置
        /// </summary>
        public Game2048RewardConfig GetGame2048RewardConfig(int mergeNumber)
        {
            return _game2048RewardConfigs.TryGetValue(mergeNumber, out var config) ? config : null;
        }

        /// <summary>
        /// 根据名称获取宝物配置
        /// </summary>
        public TreasureConfig GetTreasureConfigByName(string treasureName)
        {
            return _treasureConfigs.Values.FirstOrDefault(config => config.Name == treasureName);
        }

        /// <summary>
        /// 获取所有宝物配置
        /// </summary>
        public TreasureConfig[] GetAllTreasureConfigs()
        {
            return _treasureConfigs.Values.ToArray();
        }

        /// <summary>
        /// 根据稀有度获取宝物配置
        /// </summary>
        public TreasureConfig[] GetTreasureConfigsByRarity(TreasureRarity rarity)
        {
            return _treasureConfigs.Values.Where(config => config.GetRarity() == rarity).ToArray();
        }

        /// <summary>
        /// 根据碎片物品ID获取宝物配置
        /// </summary>
        public TreasureConfig GetTreasureConfigByFragmentID(int fragmentItemId)
        {
            return _treasureConfigs.Values.FirstOrDefault(config => config.FragmentItemID == fragmentItemId);
        }

        #endregion

        #region Level配置相关

        /// <summary>
        /// 加载关卡配置
        /// </summary>
        private void LoadLevelConfigs()
        {
            var configs = LoadJsonArray<AdventureSystem.LevelConfig>("Level.json");
            foreach (var config in configs)
            {
                _levelConfigs[config.ID] = config;
            }
            Debug.Log($"加载了 {_levelConfigs.Count} 个关卡配置");
        }

        /// <summary>
        /// 获取关卡配置
        /// </summary>
        public AdventureSystem.LevelConfig GetLevelConfig(int levelId)
        {
            return _levelConfigs.TryGetValue(levelId, out var config) ? config : null;
        }

        /// <summary>
        /// 获取所有关卡配置
        /// </summary>
        public List<AdventureSystem.LevelConfig> GetAllLevelConfigs()
        {
            return _levelConfigs.Values.ToList();
        }

        /// <summary>
        /// 获取指定章节的关卡配置
        /// </summary>
        public List<AdventureSystem.LevelConfig> GetChapterLevelConfigs(int chapterNumber)
        {
            return _levelConfigs.Values.Where(config => config.ChapterNumber == chapterNumber)
                                      .OrderBy(config => config.LevelNumber)
                                      .ToList();
        }

        #endregion
        
        #region 🆕 Land配置加载方法
        
        /// <summary>
        /// 加载LandUnit配置
        /// </summary>
        private void LoadLandUnits()
        {
            string jsonPath = Path.Combine(Application.streamingAssetsPath, configPath, "LandUnit.json");
            if (!File.Exists(jsonPath))
            {
                Debug.LogWarning("LandUnit.json不存在，跳过加载");
                return;
            }

            string jsonData = File.ReadAllText(jsonPath);
            var wrapper = JsonUtility.FromJson<JsonArrayWrapper<LandUnitData>>("{\"items\":" + jsonData + "}");

            _landUnits.Clear();
            foreach (var unit in wrapper.items)
            {
                _landUnits[unit.UnitID] = unit;
            }
            Debug.Log($"地块单元配置加载完成，共 {_landUnits.Count} 条");
        }
        
        /// <summary>
        /// 加载LandUnitGrid配置（压缩格式）
        /// </summary>
        private void LoadLandUnitGrids()
        {
            string jsonPath = Path.Combine(Application.streamingAssetsPath, configPath, "LandUnitGrid.json");
            if (!File.Exists(jsonPath))
            {
                Debug.LogWarning("LandUnitGrid.json不存在，跳过加载");
                return;
            }

            string jsonData = File.ReadAllText(jsonPath);
            var wrapper = JsonUtility.FromJson<JsonArrayWrapper<LandUnitGridData>>("{\"items\":" + jsonData + "}");

            _landUnitGrids.Clear();
            foreach (var gridData in wrapper.items)
            {
                // 🆕 每个LandID只有一条数据（压缩格式）
                _landUnitGrids[gridData.LandID] = new List<LandUnitGridData> { gridData };
            }
            Debug.Log($"地块单元网格配置加载完成，共 {wrapper.items.Length} 个地块");
        }
        
        /// <summary>
        /// 加载Land主配置
        /// </summary>
        private void LoadLandConfigs()
        {
            string jsonPath = Path.Combine(Application.streamingAssetsPath, configPath, "LandConfig.json");
            if (!File.Exists(jsonPath))
            {
                Debug.LogWarning("LandConfig.json不存在，跳过加载");
                return;
            }

            string jsonData = File.ReadAllText(jsonPath);
            var wrapper = JsonUtility.FromJson<JsonArrayWrapper<LandConfigData>>("{\"items\":" + jsonData + "}");

            _landConfigs.Clear();
            foreach (var config in wrapper.items)
            {
                _landConfigs[config.LandID] = config;
            }
            Debug.Log($"地块配置加载完成，共 {_landConfigs.Count} 条");
        }
        
        /// <summary>
        /// 加载宝物掉落配置
        /// </summary>
        private void LoadLandTreasureDrops()
        {
            string jsonPath = Path.Combine(Application.streamingAssetsPath, configPath, "LandTreasureDrops.json");
            if (!File.Exists(jsonPath))
            {
                Debug.LogWarning("LandTreasureDrops.json不存在，跳过加载");
                return;
            }

            string jsonData = File.ReadAllText(jsonPath);
            var wrapper = JsonUtility.FromJson<JsonArrayWrapper<LandTreasureDropData>>("{\"items\":" + jsonData + "}");

            _landTreasureDrops.Clear();
            foreach (var drop in wrapper.items)
            {
                if (!_landTreasureDrops.ContainsKey(drop.LandID))
                {
                    _landTreasureDrops[drop.LandID] = new List<LandTreasureDropData>();
                }
                _landTreasureDrops[drop.LandID].Add(drop);
            }
            Debug.Log($"地块宝物掉落配置加载完成，共 {wrapper.items.Length} 条");
        }
        
        /// <summary>
        /// 加载物品掉落配置
        /// </summary>
        private void LoadLandItemDrops()
        {
            string jsonPath = Path.Combine(Application.streamingAssetsPath, configPath, "LandItemDrops.json");
            if (!File.Exists(jsonPath))
            {
                Debug.LogWarning("LandItemDrops.json不存在，跳过加载");
                return;
            }

            string jsonData = File.ReadAllText(jsonPath);
            var wrapper = JsonUtility.FromJson<JsonArrayWrapper<LandItemDropData>>("{\"items\":" + jsonData + "}");

            _landItemDrops.Clear();
            foreach (var drop in wrapper.items)
            {
                if (!_landItemDrops.ContainsKey(drop.LandID))
                {
                    _landItemDrops[drop.LandID] = new List<LandItemDropData>();
                }
                _landItemDrops[drop.LandID].Add(drop);
            }
            Debug.Log($"地块物品掉落配置加载完成，共 {wrapper.items.Length} 条");
        }
        
        /// <summary>
        /// 加载地块等级配置
        /// </summary>
        private void LoadLandLevelData()
        {
            string jsonPath = Path.Combine(Application.streamingAssetsPath, configPath, "LandLevelData.json");
            if (!File.Exists(jsonPath))
            {
                Debug.LogWarning("LandLevelData.json不存在，跳过加载");
                return;
            }

            string jsonData = File.ReadAllText(jsonPath);
            var wrapper = JsonUtility.FromJson<JsonArrayWrapper<LandLevelConfigData>>("{\"items\":" + jsonData + "}");

            _landLevelData.Clear();
            foreach (var levelData in wrapper.items)
            {
                if (!_landLevelData.ContainsKey(levelData.LandID))
                {
                    _landLevelData[levelData.LandID] = new List<LandLevelConfigData>();
                }
                _landLevelData[levelData.LandID].Add(levelData);
            }
            Debug.Log($"地块等级配置加载完成，共 {wrapper.items.Length} 条");
        }
        
        /// <summary>
        /// 获取地块配置
        /// </summary>
        public LandConfigData GetLandConfig(string landID)
        {
            return _landConfigs.TryGetValue(landID, out var config) ? config : null;
        }
        
        /// <summary>
        /// 获取所有地块配置
        /// </summary>
        public List<LandConfigData> GetAllLandConfigs()
        {
            return _landConfigs.Values.ToList();
        }
        
        /// <summary>
        /// 🆕 获取地块稀有度对应的颜色
        /// </summary>
        public Color GetLandRarityColor(string rarityName)
        {
            if (string.IsNullOrEmpty(rarityName))
                return Color.white;
                
            // 查找Land类型且匹配稀有度名称的配置
            var rarityConfig = _rarityCoefficientConfigs.Values
                .FirstOrDefault(r => r.RarityType == "Land" && r.RarityName == rarityName);
                
            if (rarityConfig != null)
            {
                return rarityConfig.GetColor();
            }
            
            Debug.LogWarning($"[ConfigManager] 未找到地块稀有度颜色配置: {rarityName}");
            return Color.white;
        }
        
        /// <summary>
        /// 获取地块的宝物掉落配置
        /// </summary>
        public List<LandTreasureDropData> GetLandTreasureDrops(string landID)
        {
            return _landTreasureDrops.TryGetValue(landID, out var drops) ? drops : new List<LandTreasureDropData>();
        }
        
        /// <summary>
        /// 获取地块的物品掉落配置
        /// </summary>
        public List<LandItemDropData> GetLandItemDrops(string landID)
        {
            return _landItemDrops.TryGetValue(landID, out var drops) ? drops : new List<LandItemDropData>();
        }
        
        /// <summary>
        /// 获取地块的等级配置
        /// </summary>
        public List<LandLevelConfigData> GetLandLevelData(string landID)
        {
            return _landLevelData.TryGetValue(landID, out var data) ? data : new List<LandLevelConfigData>();
        }
        
        /// <summary>
        /// 获取LandUnit配置
        /// </summary>
        public LandUnitData GetLandUnit(string unitID)
        {
            return _landUnits.TryGetValue(unitID, out var unit) ? unit : null;
        }
        
        /// <summary>
        /// 获取所有LandUnit配置
        /// </summary>
        public List<LandUnitData> GetAllLandUnits()
        {
            return _landUnits.Values.ToList();
        }
        
        /// <summary>
        /// 获取地块的单元网格配置
        /// </summary>
        public List<LandUnitGridData> GetLandUnitGrid(string landID)
        {
            return _landUnitGrids.TryGetValue(landID, out var grids) ? grids : new List<LandUnitGridData>();
        }
        
        /// <summary>
        /// 转换为GameConfig.LandGradeConfig（兼容现有代码）
        /// </summary>
        public GameConfig.LandGradeConfig ConvertToLandGradeConfig(string landID)
        {
            var landConfig = GetLandConfig(landID);
            if (landConfig == null) return null;
            
            // 解析货币类型
            GameConfig.CurrencyType currencyType = GameConfig.CurrencyType.Gold; // 默认金币
            if (!string.IsNullOrEmpty(landConfig.CurrencyType))
            {
                if (System.Enum.TryParse<GameConfig.CurrencyType>(landConfig.CurrencyType, out var parsedType))
                {
                    currencyType = parsedType;
                }
            }
            
            var gradeConfig = new GameConfig.LandGradeConfig
            {
                landID = landConfig.LandID,
                landName = landConfig.LandName,
                rows = landConfig.Rows,
                cols = landConfig.Cols,
                price = landConfig.Price,
                currencyType = currencyType, // 🆕 设置货币类型
                minObjectCount = landConfig.MinObjectCount,
                maxObjectCount = landConfig.MaxObjectCount,
                treasureDrops = new List<GameConfig.TreasureDropConfig>(),
                itemDrops = new List<GameConfig.ItemDropConfig>()
            };
            
            // 转换宝物掉落
            var treasureDrops = GetLandTreasureDrops(landID);
            foreach (var drop in treasureDrops)
            {
                gradeConfig.treasureDrops.Add(new GameConfig.TreasureDropConfig
                {
                    treasureID = drop.TreasureID,
                    treasure = null, // 将在后续解析
                    probability = drop.Probability
                });
            }
            
            // 转换物品掉落
            var itemDrops = GetLandItemDrops(landID);
            foreach (var drop in itemDrops)
            {
                gradeConfig.itemDrops.Add(new GameConfig.ItemDropConfig
                {
                    itemID = drop.ItemID,
                    probability = drop.Probability,
                    itemName = "",
                    itemRarity = ""
                });
            }
            
            return gradeConfig;
        }
        
        #endregion
    }

    // Unity JsonUtility 数组包装器
    [Serializable]
    public class JsonArrayWrapper<T>
    {
        public T[] items;
    }
    
    // ==================== 🆕 Land配置数据结构 ====================
    
    [Serializable]
    public class LandConfigData
    {
        public int ID;
        public string LandID;
        public string LandName;
        public int ChapterNumber;
        public int LandNumber;
        public int Rows;
        public int Cols;
        public int Price;
        public string CurrencyType;     // 🆕 货币类型（"Gold" 或 "LandDeed"）
        public int MinObjectCount;
        public int MaxObjectCount;
        public string Description;
        public string Rarity;            // 🆕 稀有度（凡品、下品、中品等）
        public string IconPath;          // Addressable路径
        public string BackgroundPath;    // Addressable路径
        public int BaseExpPerDig;
        public int MaxLevel;
        public bool UseCustomLevelConfig;
        
        // 🆕 异步加载Icon
        public void LoadIcon(System.Action<Sprite> callback)
        {
            if (string.IsNullOrEmpty(IconPath))
            {
                callback?.Invoke(null);
                return;
            }
            
            UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(IconPath).Completed += (handle) =>
            {
                if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                {
                    callback?.Invoke(handle.Result);
                }
                else
                {
                    Debug.LogWarning($"加载地块Icon失败: {IconPath}");
                    callback?.Invoke(null);
                }
            };
        }
        
        // 🆕 异步加载Background
        public void LoadBackground(System.Action<Sprite> callback)
        {
            if (string.IsNullOrEmpty(BackgroundPath))
            {
                callback?.Invoke(null);
                return;
            }
            
            UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(BackgroundPath).Completed += (handle) =>
            {
                if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                {
                    callback?.Invoke(handle.Result);
                }
                else
                {
                    Debug.LogWarning($"加载地块Background失败: {BackgroundPath}");
                    callback?.Invoke(null);
                }
            };
        }
        
        // 🆕 获取稀有度对应的颜色
        public Color GetRarityColor()
        {
            string rarityToUse = Rarity;
            
            // 🔥 如果Rarity为空，根据ChapterNumber自动推断
            if (string.IsNullOrEmpty(rarityToUse))
            {
                rarityToUse = GetRarityByChapter(ChapterNumber);
            }
                
            return ConfigManager.Instance.GetLandRarityColor(rarityToUse);
        }
        
        // 根据章节号获取稀有度名称
        private string GetRarityByChapter(int chapter)
        {
            switch (chapter)
            {
                case 1: return "凡品";
                case 2: return "下品";
                case 3: return "中品";
                case 4: return "上品";
                case 5: return "极品";
                case 6: return "仙品";
                case 7: return "完美";
                case 8: return "先天";
                default: return "凡品";
            }
        }
    }
    
    [Serializable]
    public class LandTreasureDropData
    {
        public int ID;
        public string LandID;
        public string TreasureID;
        public float Probability;
    }
    
    [Serializable]
    public class LandItemDropData
    {
        public int ID;
        public string LandID;
        public int ItemID;
        public float Probability;
    }
    
    [Serializable]
    public class LandLevelConfigData
    {
        public int ID;
        public string LandID;
        public int Level;
        public int RequiredExp;
        public string DisplayName;
        public float LevelBonus;
    }
    
    [Serializable]
    public class LandUnitData
    {
        public int ID;
        public string UnitID;
        public string UnitName;
        public int LayerCount;
        public string LayerSpritePaths;  // 分号分隔的addressable路径
        public bool IsDiggable;
        public int DigCost;
        public string Description;
        
        // 解析layer sprite路径
        public string[] GetLayerSpritePathsArray()
        {
            if (string.IsNullOrEmpty(LayerSpritePaths))
                return new string[0];
            return LayerSpritePaths.Split(';');
        }
    }
    
    [Serializable]
    public class LandUnitGridData
    {
        public int ID;
        public string LandID;
        public int Rows;
        public int Cols;
        public string GridLayout;  // 压缩格式：行用分号分隔，列用逗号分隔
        
        // 解析GridLayout为二维数组
        public string[,] ParseGridLayout()
        {
            if (string.IsNullOrEmpty(GridLayout))
                return new string[Rows, Cols];
            
            string[,] grid = new string[Rows, Cols];
            string[] rowsData = GridLayout.Split(';');
            
            for (int y = 0; y < Rows && y < rowsData.Length; y++)
            {
                string[] colsData = rowsData[y].Split(',');
                for (int x = 0; x < Cols && x < colsData.Length; x++)
                {
                    grid[y, x] = colsData[x].Trim();
                }
            }
            
            return grid;
        }
    }
}
