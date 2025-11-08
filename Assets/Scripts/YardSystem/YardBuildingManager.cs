using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace YardSystem
{
    /// <summary>
    /// 院子建筑管理器（CSV表驱动）
    /// 业内标准：配置表驱动，策划直接编辑CSV
    /// </summary>
    public class YardBuildingManager : MonoBehaviour
    {
        public static YardBuildingManager Instance { get; private set; }

        private Dictionary<int, YardBuildingConfig> _buildingConfigs = new Dictionary<int, YardBuildingConfig>();
        private Dictionary<string, List<YardBuildingConfig>> _buildingsByCategory = new Dictionary<string, List<YardBuildingConfig>>();
        private bool _isConfigLoaded = false;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                LoadConfig();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// 加载建筑配置（从StreamingAssets/Config/YardBuilding.json）
        /// </summary>
        private void LoadConfig()
        {
            Debug.Log($"╔════════════════════════════════════════╗");
            Debug.Log($"║  YardBuildingManager - 开始加载配置     ║");
            Debug.Log($"╚════════════════════════════════════════╝");
            
            string configPath = Path.Combine(Application.streamingAssetsPath, "Config", "YardBuilding.json");
            Debug.Log($"[YardBuildingManager] 配置文件路径: {configPath}");
            Debug.Log($"[YardBuildingManager] StreamingAssets路径: {Application.streamingAssetsPath}");

            if (!File.Exists(configPath))
            {
                Debug.LogError($"[YardBuildingManager] ❌ 配置文件不存在: {configPath}");
                Debug.LogError($"[YardBuildingManager] 请确保文件存在于: Assets/StreamingAssets/Config/YardBuilding.json");
                return;
            }
            
            Debug.Log($"[YardBuildingManager] ✅ 配置文件存在");

            try
            {
                string json = File.ReadAllText(configPath);
                Debug.Log($"[YardBuildingManager] JSON文件大小: {json.Length} 字符");
                Debug.Log($"[YardBuildingManager] JSON前100字符: {(json.Length > 100 ? json.Substring(0, 100) : json)}...");
                
                // 🎯 尝试两种JSON格式
                List<YardBuildingConfig> configs = null;
                
                // 格式1: 直接数组 [...]
                if (json.TrimStart().StartsWith("["))
                {
                    Debug.Log($"[YardBuildingManager] 检测到JSON数组格式");
                    var arrayWrapper = JsonUtility.FromJson<YardBuildingConfigArrayWrapper>("{\"items\":" + json + "}");
                    if (arrayWrapper != null && arrayWrapper.items != null)
                    {
                        configs = arrayWrapper.items;
                        Debug.Log($"[YardBuildingManager] 数组格式解析成功，共{configs.Count}个建筑");
                    }
                }
                // 格式2: 包装对象 {"Data": [...]}
                else
                {
                    Debug.Log($"[YardBuildingManager] 检测到JSON对象格式");
                    var wrapper = JsonUtility.FromJson<YardBuildingConfigWrapper>(json);
                    if (wrapper != null && wrapper.Data != null)
                    {
                        configs = wrapper.Data;
                        Debug.Log($"[YardBuildingManager] 对象格式解析成功，共{configs.Count}个建筑");
                    }
                }

                if (configs == null || configs.Count == 0)
                {
                    Debug.LogError($"[YardBuildingManager] ❌ JSON解析失败或数据为空");
                    Debug.LogError($"[YardBuildingManager] JSON内容: {json}");
                    return;
                }

                // 🎯 加载配置到字典
                _buildingConfigs.Clear();
                _buildingsByCategory.Clear();
                
                Debug.Log($"[YardBuildingManager] 开始加载建筑配置...");

                foreach (var config in configs)
                {
                    _buildingConfigs[config.ID] = config;
                    
                    // 🎯 输出每个建筑的关键信息
                    Debug.Log($"[YardBuildingManager]   建筑ID={config.ID}, Name={config.DisplayName}, " +
                              $"MaxLevel={config.MaxLevel}, BaseAttraction={config.BaseAttraction}, " +
                              $"Width={config.Width}, Height={config.Height}");

                    // 🎯 按Category分类
                    if (!string.IsNullOrEmpty(config.Category))
                    {
                        if (!_buildingsByCategory.ContainsKey(config.Category))
                        {
                            _buildingsByCategory[config.Category] = new List<YardBuildingConfig>();
                        }
                        _buildingsByCategory[config.Category].Add(config);
                    }
                }

                _isConfigLoaded = true;
                Debug.Log($"╔════════════════════════════════════════╗");
                Debug.Log($"║  ✅ 成功加载 {_buildingConfigs.Count} 个建筑配置       ║");
                Debug.Log($"║  ✅ {_buildingsByCategory.Count} 个分类                    ║");
                Debug.Log($"╚════════════════════════════════════════╝");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[YardBuildingManager] ❌ 加载配置失败: {e.Message}");
                Debug.LogError($"[YardBuildingManager] 堆栈跟踪: {e.StackTrace}");
            }
        }

        /// <summary>
        /// 根据ID获取建筑配置
        /// </summary>
        public YardBuildingConfig GetBuildingByID(int buildingID)
        {
            return _buildingConfigs.TryGetValue(buildingID, out var config) ? config : null;
        }

        /// <summary>
        /// 根据名称获取建筑配置
        /// </summary>
        public YardBuildingConfig GetBuildingByName(string buildingName)
        {
            return _buildingConfigs.Values.FirstOrDefault(b => b.Name == buildingName);
        }

        /// <summary>
        /// 获取所有建筑配置
        /// </summary>
        public List<YardBuildingConfig> GetAllBuildings()
        {
            return _buildingConfigs.Values.ToList();
        }

        /// <summary>
        /// 根据分类获取建筑（用于filter）
        /// </summary>
        public List<YardBuildingConfig> GetBuildingsByCategory(string category)
        {
            return _buildingsByCategory.TryGetValue(category, out var list) ? list : new List<YardBuildingConfig>();
        }

        /// <summary>
        /// 获取所有分类
        /// </summary>
        public List<string> GetAllCategories()
        {
            return _buildingsByCategory.Keys.ToList();
        }

        /// <summary>
        /// 根据稀有度获取建筑
        /// </summary>
        public List<YardBuildingConfig> GetBuildingsByRarity(TreasureRarity rarity)
        {
            return _buildingConfigs.Values.Where(b => b.GetRarity() == rarity).ToList();
        }

        /// <summary>
        /// 异步加载建筑图标（从Addressables）
        /// Group: YardBuilding_UI
        /// Key: IconPath（如"yard_small_house"）
        /// </summary>
        public async void LoadBuildingIcon(YardBuildingConfig building, System.Action<Sprite> callback)
        {
            if (building.icon != null)
            {
                callback?.Invoke(building.icon);
                return;
            }

            if (string.IsNullOrEmpty(building.IconPath))
            {
                callback?.Invoke(null);
                return;
            }

            try
            {
                // 🎯 Addressables Key = IconPath（Group: YardBuilding_UI）
                var handle = Addressables.LoadAssetAsync<Sprite>(building.IconPath);
                await handle.Task;

                if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                {
                    building.icon = handle.Result;
                    callback?.Invoke(building.icon);
                    Debug.Log($"[YardBuildingManager] ✅ 图标加载成功: {building.IconPath}");
                }
                else
                {
                    Debug.LogWarning($"[YardBuildingManager] ❌ 图标加载失败: {building.IconPath}");
                    callback?.Invoke(null);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[YardBuildingManager] 图标加载异常: {building.IconPath}, {e.Message}");
                callback?.Invoke(null);
            }
        }

        /// <summary>
        /// 配置是否已加载
        /// </summary>
        public bool IsConfigLoaded()
        {
            return _isConfigLoaded;
        }
    }

    /// <summary>
    /// JSON数组包装类（支持直接数组格式）
    /// </summary>
    [Serializable]
    public class YardBuildingConfigArrayWrapper
    {
        public List<YardBuildingConfig> items;
    }
}

