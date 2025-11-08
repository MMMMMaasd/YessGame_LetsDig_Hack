using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace ConfigSystem
{
    /// <summary>
    /// 玩家数据管理器 - 基石框架版本
    /// 使用基础数据类型，确保稳定性和可扩展性
    /// </summary>
    public class PlayerDataManager : MonoBehaviour
    {
        [Header("数据存储设置")]
        [SerializeField] private bool autoSave = true;
        [SerializeField] private float autoSaveInterval = 30f;

        // 单例
        private static PlayerDataManager _instance;
        public static PlayerDataManager Instance
        {
            get
            {
                if (_instance == null && Application.isPlaying)
                {
                    GameObject go = new GameObject("PlayerDataManager");
                    _instance = go.AddComponent<PlayerDataManager>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        // 玩家数据
        private PlayerGameData _playerData;
        public PlayerGameData PlayerData => _playerData;

        // 自动保存计时器
        private float _autoSaveTimer;
        private bool _dataChanged = false;

        // 事件
        public event Action<int, int> OnResourceChanged;
        public event Action<int> OnPlayerLevelUp;
        public event Action OnDataSaved;
        public event Action OnDataLoaded;

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
                DontDestroyOnLoad(gameObject);
                LoadPlayerData();
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void Update()
        {
            if (autoSave && _dataChanged)
            {
                _autoSaveTimer += Time.deltaTime;
                if (_autoSaveTimer >= autoSaveInterval)
                {
                    SavePlayerData();
                    _autoSaveTimer = 0f;
                }
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) SavePlayerData();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) SavePlayerData();
        }

        /// <summary>
        /// 初始化新玩家数据
        /// </summary>
        private void InitializeNewPlayerData()
        {
            _playerData = new PlayerGameData();
            
            // 初始资源
            _playerData.Gold = 1000;
            _playerData.Diamond = 0;
            _playerData.Energy = 50;
            _playerData.Wood = 100;
            _playerData.Stone = 50;
            _playerData.Iron = 10;
            _playerData.Experience = 0;

            // 初始装备
            _playerData.EquippedPickaxe = 10001; // 基础镐子

            MarkDataChanged();
            Debug.Log("初始化新玩家数据完成");
        }

        /// <summary>
        /// 加载玩家数据
        /// </summary>
        public void LoadPlayerData()
        {
            try
            {
                string filePath = Path.Combine(Application.persistentDataPath, "PlayerData.json");
                
                if (File.Exists(filePath))
                {
                    string jsonData = File.ReadAllText(filePath);
                    _playerData = JsonUtility.FromJson<PlayerGameData>(jsonData);
                    Debug.Log("玩家数据加载完成");
                }
                else
                {
                    InitializeNewPlayerData();
                }

                OnDataLoaded?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogError($"加载玩家数据失败: {e.Message}");
                InitializeNewPlayerData();
            }
        }

        /// <summary>
        /// 保存玩家数据
        /// </summary>
        public void SavePlayerData()
        {
            if (_playerData == null || !_dataChanged) return;

            try
            {
                _playerData.LastSaveTime = DateTime.Now.ToBinary();
                string filePath = Path.Combine(Application.persistentDataPath, "PlayerData.json");
                string jsonData = JsonUtility.ToJson(_playerData, true);
                File.WriteAllText(filePath, jsonData);

                _dataChanged = false;
                _autoSaveTimer = 0f;
                Debug.Log("玩家数据保存完成");
                OnDataSaved?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogError($"保存玩家数据失败: {e.Message}");
            }
        }

        private void MarkDataChanged()
        {
            _dataChanged = true;
        }

        // ================== 资源管理 ==================

        public int GetResourceAmount(int resourceId)
        {
            return resourceId switch
            {
                1 => _playerData.Gold,
                2 => _playerData.Diamond,
                3 => _playerData.Energy,
                4 => _playerData.Wood,
                5 => _playerData.Stone,
                6 => _playerData.Iron,
                7 => _playerData.Experience,
                _ => 0
            };
        }

        public void AddResource(int resourceId, int amount)
        {
            if (amount <= 0) return;

            int currentAmount = GetResourceAmount(resourceId);
            int newAmount = currentAmount + amount;

            // 检查资源上限
            var resourceConfig = ConfigManager.Instance.GetResourceConfig(resourceId);
            if (resourceConfig != null && newAmount > resourceConfig.MaxValue)
            {
                newAmount = resourceConfig.MaxValue;
            }

            SetResourceAmount(resourceId, newAmount);
            MarkDataChanged();
            OnResourceChanged?.Invoke(resourceId, newAmount);

            Debug.Log($"添加资源 {resourceId}: +{amount} (总计: {newAmount})");
        }

        public bool ConsumeResource(int resourceId, int amount)
        {
            if (amount <= 0) return true;

            int currentAmount = GetResourceAmount(resourceId);
            if (currentAmount < amount)
            {
                Debug.LogWarning($"资源不足! 需要 {amount}，当前只有 {currentAmount}");
                return false;
            }

            int newAmount = currentAmount - amount;
            SetResourceAmount(resourceId, newAmount);
            MarkDataChanged();
            OnResourceChanged?.Invoke(resourceId, newAmount);

            Debug.Log($"消耗资源 {resourceId}: -{amount} (剩余: {newAmount})");
            return true;
        }

        public bool HasEnoughResource(int resourceId, int amount)
        {
            return GetResourceAmount(resourceId) >= amount;
        }

        public bool HasEnoughResources(Dictionary<int, int> resources)
        {
            foreach (var kvp in resources)
            {
                if (!HasEnoughResource(kvp.Key, kvp.Value))
                    return false;
            }
            return true;
        }

        public bool ConsumeResources(Dictionary<int, int> resources)
        {
            if (!HasEnoughResources(resources))
                return false;

            foreach (var kvp in resources)
            {
                ConsumeResource(kvp.Key, kvp.Value);
            }
            return true;
        }

        public void AddResources(Dictionary<int, int> resources)
        {
            foreach (var kvp in resources)
            {
                AddResource(kvp.Key, kvp.Value);
            }
        }

        private void SetResourceAmount(int resourceId, int amount)
        {
            switch (resourceId)
            {
                case 1: _playerData.Gold = amount; break;
                case 2: _playerData.Diamond = amount; break;
                case 3: _playerData.Energy = amount; break;
                case 4: _playerData.Wood = amount; break;
                case 5: _playerData.Stone = amount; break;
                case 6: _playerData.Iron = amount; break;
                case 7: _playerData.Experience = amount; break;
            }
        }

        // ================== 等级和经验管理 ==================

        public int GetPlayerLevel()
        {
            int exp = GetResourceAmount(7); // 经验值ID=7
            return ConfigManager.Instance.GetPlayerLevelByExp(exp);
        }

        public void AddExperience(int amount)
        {
            int oldLevel = GetPlayerLevel();
            AddResource(7, amount); // 经验值ID=7
            int newLevel = GetPlayerLevel();

            if (newLevel > oldLevel)
            {
                OnPlayerLevelUp?.Invoke(newLevel);
                
                // 发放升级奖励
                var levelConfig = ConfigManager.Instance.GetPlayerLevelConfig(newLevel);
                if (levelConfig != null)
                {
                    var rewards = levelConfig.GetLevelUpRewards();
                    AddResources(rewards);
                    Debug.Log($"玩家升级到 {newLevel} 级! 获得奖励: {string.Join(", ", rewards.Select(kvp => $"{kvp.Key}x{kvp.Value}"))}");
                }
            }
        }

        public int GetExpToNextLevel()
        {
            int currentLevel = GetPlayerLevel();
            int maxLevel = ConfigManager.Instance.GetMaxLevel();
            
            if (currentLevel >= maxLevel)
                return 0;

            int currentExp = GetResourceAmount(7);
            int nextLevelExp = ConfigManager.Instance.GetRequiredExpForLevel(currentLevel + 1);
            return Mathf.Max(0, nextLevelExp - currentExp);
        }

        // ================== 简化的建筑管理 ==================

        public int AddBuilding(int buildingConfigId)
        {
            var config = ConfigManager.Instance.GetBuildingConfig(buildingConfigId);
            if (config == null)
            {
                Debug.LogError($"建筑配置不存在: {buildingConfigId}");
                return -1;
            }

            _playerData.BuildingCount++;
            MarkDataChanged();

            Debug.Log($"添加建筑: {config.DisplayName}");
            return _playerData.BuildingCount;
        }

        public bool UpgradeBuilding(int buildingInstanceId)
        {
            // 简化实现，只是演示
            Debug.Log($"升级建筑: {buildingInstanceId}");
            MarkDataChanged();
            return true;
        }

        public void CollectBuildingProduction(int buildingInstanceId)
        {
            // 简化实现，添加一些金币
            AddResource(1, 10);
            Debug.Log($"收集建筑产出: {buildingInstanceId}");
        }

        // ================== 简化的装备管理 ==================

        public bool HasEquipment(int equipmentId)
        {
            return _playerData.OwnedEquipmentIds.Contains(equipmentId.ToString());
        }

        public void AcquireEquipment(int equipmentId)
        {
            if (!HasEquipment(equipmentId))
            {
                _playerData.OwnedEquipmentIds += $",{equipmentId}";
                MarkDataChanged();

                var config = ConfigManager.Instance.GetEquipmentConfig(equipmentId);
                Debug.Log($"获得装备: {config?.DisplayName ?? equipmentId.ToString()}");
            }
        }

        public bool EquipItem(int equipmentId)
        {
            if (!HasEquipment(equipmentId))
                return false;

            var config = ConfigManager.Instance.GetEquipmentConfig(equipmentId);
            if (config == null)
                return false;

            switch (config.Type.ToLower())
            {
                case "pickaxe":
                    _playerData.EquippedPickaxe = equipmentId;
                    break;
                case "armor":
                    _playerData.EquippedArmor = equipmentId;
                    break;
                case "accessory":
                    _playerData.EquippedAccessory = equipmentId;
                    break;
            }

            MarkDataChanged();
            Debug.Log($"装备物品: {config.DisplayName}");
            return true;
        }

        public int GetEquippedItem(string slotType)
        {
            return slotType.ToLower() switch
            {
                "pickaxe" => _playerData.EquippedPickaxe,
                "armor" => _playerData.EquippedArmor,
                "accessory" => _playerData.EquippedAccessory,
                _ => 0
            };
        }

        // ================== 调试接口 ==================

        [ContextMenu("保存数据")]
        public void SaveDataFromMenu()
        {
            SavePlayerData();
        }

        [ContextMenu("重新加载数据")]
        public void LoadDataFromMenu()
        {
            LoadPlayerData();
        }

        [ContextMenu("重置玩家数据")]
        public void ResetPlayerData()
        {
            InitializeNewPlayerData();
            SavePlayerData();
        }

        [ContextMenu("添加测试资源")]
        public void AddTestResources()
        {
            AddResource(1, 10000); // 金币
            AddResource(2, 100);   // 钻石
            AddResource(7, 1000);  // 经验
        }
    }

    // ================== 简化的数据结构 ==================

    [Serializable]
    public class PlayerGameData
    {
        // 基础资源
        public int Gold = 1000;
        public int Diamond = 0;
        public int Energy = 50;
        public int Wood = 100;
        public int Stone = 50;
        public int Iron = 10;
        public int Experience = 0;

        // 建筑（简化）
        public int BuildingCount = 0;

        // 装备（简化）
        public string OwnedEquipmentIds = "10001"; // 逗号分隔的ID列表
        public int EquippedPickaxe = 10001;
        public int EquippedArmor = 0;
        public int EquippedAccessory = 0;

        // 元数据
        public long LastSaveTime = 0;
        public long FirstPlayTime = 0;

        public PlayerGameData()
        {
            FirstPlayTime = DateTime.Now.ToBinary();
        }
    }
}
