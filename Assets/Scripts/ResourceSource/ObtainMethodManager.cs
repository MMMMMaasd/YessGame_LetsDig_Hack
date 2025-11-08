using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace ResourceSource
{
    /// <summary>
    /// 获取途径方法管理器
    /// 管理"获取方式名称→跳转目标UI"的映射关系
    /// </summary>
    public class ObtainMethodManager : MonoBehaviour
    {
        private static ObtainMethodManager _instance;
        public static ObtainMethodManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("ObtainMethodManager");
                    _instance = go.AddComponent<ObtainMethodManager>();
                    DontDestroyOnLoad(go);
                    _instance.LoadConfig();
                }
                return _instance;
            }
        }

        // 配置数据：获取方式名称 → 配置
        private Dictionary<string, ObtainMethodConfig> _methodConfigs = new Dictionary<string, ObtainMethodConfig>();

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            
            _instance = this;
            DontDestroyOnLoad(gameObject);
            LoadConfig();
        }

        /// <summary>
        /// 加载配置
        /// </summary>
        private void LoadConfig()
        {
            string configPath = Path.Combine(Application.streamingAssetsPath, "Config/ObtainMethodConfig.json");

            if (!File.Exists(configPath))
            {
                Debug.LogError($"[ObtainMethodManager] 配置文件不存在: {configPath}");
                return;
            }

            try
            {
                string json = File.ReadAllText(configPath);
                
                _methodConfigs.Clear();

                // 🎯 尝试两种JSON格式
                // 格式1: 直接数组 [...]
                // 格式2: 包装对象 {"Data": [...]}
                
                List<ObtainMethodConfig> configs = null;
                
                // 先尝试直接数组格式（config_exporter.py默认导出格式）
                if (json.TrimStart().StartsWith("["))
                {
                    // 直接数组格式
                    var arrayWrapper = JsonUtility.FromJson<ObtainMethodConfigArrayWrapper>("{\"items\":" + json + "}");
                    if (arrayWrapper != null && arrayWrapper.items != null)
                    {
                        configs = arrayWrapper.items;
                        Debug.Log($"[ObtainMethodManager] 使用直接数组格式加载");
                    }
                }
                else
                {
                    // 包装对象格式
                    var wrapper = JsonUtility.FromJson<ObtainMethodConfigWrapper>(json);
                    if (wrapper != null && wrapper.Data != null)
                    {
                        configs = wrapper.Data;
                        Debug.Log($"[ObtainMethodManager] 使用包装对象格式加载");
                    }
                }

                if (configs != null)
                {
                    foreach (var config in configs)
                    {
                        if (!string.IsNullOrEmpty(config.ObtainMethodName))
                        {
                            _methodConfigs[config.ObtainMethodName] = config;
                        }
                    }

                    Debug.Log($"[ObtainMethodManager] ✅ 加载配置成功，共 {_methodConfigs.Count} 个获取方式");
                }
                else
                {
                    Debug.LogError("[ObtainMethodManager] ❌ 无法解析配置文件（格式不支持）");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[ObtainMethodManager] 加载配置失败: {e.Message}\n{e.StackTrace}");
            }
        }

        /// <summary>
        /// 根据获取方式名称获取配置
        /// </summary>
        public ObtainMethodConfig GetMethodConfig(string methodName)
        {
            if (string.IsNullOrEmpty(methodName))
            {
                return null;
            }

            if (_methodConfigs.TryGetValue(methodName, out var config))
            {
                return config;
            }

            Debug.LogWarning($"[ObtainMethodManager] 未找到获取方式配置: {methodName}");
            return null;
        }

        /// <summary>
        /// 解析物品的获取途径列表
        /// </summary>
        /// <param name="obtainMethods">获取途径字符串（分号分隔）</param>
        /// <returns>获取途径配置列表</returns>
        public List<ObtainMethodConfig> ParseObtainMethods(string obtainMethods)
        {
            var result = new List<ObtainMethodConfig>();

            if (string.IsNullOrEmpty(obtainMethods))
            {
                return result;
            }

            // 用分号分割
            var methodNames = obtainMethods.Split(';');

            foreach (var methodName in methodNames)
            {
                var trimmedName = methodName.Trim();
                if (string.IsNullOrEmpty(trimmedName))
                {
                    continue;
                }

                var config = GetMethodConfig(trimmedName);
                if (config != null && config.IsEnabled)
                {
                    result.Add(config);
                }
            }

            // 按优先级排序
            result = result.OrderBy(c => c.Priority).ToList();

            return result;
        }

        /// <summary>
        /// 检查配置是否已加载
        /// </summary>
        public bool IsConfigLoaded()
        {
            return _methodConfigs.Count > 0;
        }
    }

    /// <summary>
    /// 获取方式配置
    /// </summary>
    [System.Serializable]
    public class ObtainMethodConfig
    {
        public string ObtainMethodName;     // 获取方式名称（如"商店购买"）
        public string TargetUI;             // 跳转目标UI（如"ShopUI"）
        public string Description;          // 描述
        public int Priority;                // 优先级（数字越小越靠前）
        public bool IsEnabled;              // 是否启用
        public bool RequiresMaterial;       // 是否需要材料
        public int MaterialItemID;          // 材料ItemID
    }

    /// <summary>
    /// JSON包装类（包装对象格式）
    /// </summary>
    [System.Serializable]
    public class ObtainMethodConfigWrapper
    {
        public List<ObtainMethodConfig> Data;
    }

    /// <summary>
    /// JSON包装类（直接数组格式）
    /// </summary>
    [System.Serializable]
    public class ObtainMethodConfigArrayWrapper
    {
        public List<ObtainMethodConfig> items;
    }
}

