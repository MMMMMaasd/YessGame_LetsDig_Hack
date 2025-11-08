using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using ConfigSystem;

/// <summary>
/// 宝物适配器 - 将表驱动的宝物配置转换为兼容的Treasure对象
/// 确保现有代码无缝迁移到新的表驱动系统
/// 创建运行时Treasure实例（非ScriptableObject持久化）
/// </summary>
public static class TreasureAdapter
{
    private static Dictionary<int, Treasure> _treasureCache = new Dictionary<int, Treasure>();
    private static Dictionary<string, Treasure> _treasureIDCache = new Dictionary<string, Treasure>();
    private static bool _isInitialized = false;

    /// <summary>
    /// 初始化适配器，将表驱动配置转换为Treasure对象
    /// </summary>
    public static void Initialize()
    {
        if (_isInitialized) return;

        Debug.Log("[TreasureAdapter] 开始初始化宝物适配器...");

        if (ConfigManager.Instance == null || !ConfigManager.Instance.IsLoaded)
        {
            Debug.LogError("[TreasureAdapter] ConfigManager未初始化或未加载，延迟初始化");
            return;
        }

        var treasureConfigs = ConfigManager.Instance.GetAllTreasureConfigs();
        
        foreach (var config in treasureConfigs)
        {
            var treasure = CreateTreasureFromConfig(config);
            _treasureCache[config.ID] = treasure;
            _treasureIDCache[config.Name] = treasure;
            Debug.Log($"[TreasureAdapter] 转换宝物: {config.DisplayName} (ID: {config.ID})");
        }

        _isInitialized = true;
        Debug.Log($"[TreasureAdapter] 宝物适配器初始化完成，转换了 {_treasureCache.Count} 个宝物");
    }

    /// <summary>
    /// 从TreasureConfig创建运行时Treasure实例
    /// 使用ScriptableObject.CreateInstance但不持久化到磁盘
    /// </summary>
    private static Treasure CreateTreasureFromConfig(TreasureConfig config)
    {
        var treasure = ScriptableObject.CreateInstance<Treasure>();
        
        // 基本信息
        treasure.Treasure_ID = config.Name;
        treasure.treasureName = config.DisplayName;
        treasure.Description = config.Description;
        treasure.BaseValue = config.BaseValue;
        treasure.PassiveIncome = config.PassiveIncome;
        treasure.RequiredFragments = config.RequiredFragments;
        treasure.Rarity = config.GetRarity();
        treasure.Level = 1; // 默认等级
        
        // 🔧 修复：设置品质值从配置中读取
        treasure.Quality = config.Quality;
        
        // 形状信息
        treasure.Shape = config.GetShape();
        
        // 设置默认的运行时状态
        treasure.IsInLand = false;
        treasure.IsInInventory = false;
        
        // 图标和精灵通过Addressables同步加载（确保立即可用）
        treasure.PartSprites = new List<Sprite>();
        treasure.FullSprite = null;
        
        // 同步加载FullSprite
        LoadTreasureSpritesSynchronously(treasure, config);

        return treasure;
    }

    /// <summary>
    /// 同步加载宝物的精灵图片（确保立即可用）
    /// </summary>
    private static void LoadTreasureSpritesSynchronously(Treasure treasure, TreasureConfig config)
    {
        try
        {
            // 同步加载FullSprite - 直接使用DisplayName作为Addressable Key
            if (!string.IsNullOrEmpty(config.DisplayName))
            {
                // 直接使用宝物显示名称作为Addressable Key（在Treasures组中）
                string addressableKey = config.DisplayName;
                
                try
                {
                    var fullSpriteHandle = UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(addressableKey);
                    var fullSprite = fullSpriteHandle.WaitForCompletion();
                    if (fullSprite != null)
                    {
                        treasure.FullSprite = fullSprite;
                        Debug.Log($"[TreasureAdapter] 成功加载宝物完整图片: {addressableKey}");
                    }
                    else
                    {
                        Debug.LogWarning($"[TreasureAdapter] 未找到宝物完整图片: {addressableKey}");
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[TreasureAdapter] 加载宝物完整图片失败: {addressableKey}, 错误: {e.Message}");
                }
            }

            // 同步加载PartSprites（用于挖掘粒子效果）
            var partSpritePaths = config.GetPartSpritePaths();
            treasure.PartSprites = new List<Sprite>();
            
            if (partSpritePaths != null && partSpritePaths.Length > 0)
            {
                // 按照索引顺序加载每个部分图片
                for (int i = 0; i < partSpritePaths.Length; i++)
                {
                    var partPath = partSpritePaths[i];
                    if (!string.IsNullOrEmpty(partPath))
                    {
                        // 直接使用宝物显示名称_part索引作为Addressable Key（在TreasureParts组中）
                        string partAddressableKey = $"{config.DisplayName}_part{i + 1}";
                        
                        Sprite loadedSprite = null;
                        try
                        {
                            var partSpriteHandle = UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(partAddressableKey);
                            var partSprite = partSpriteHandle.WaitForCompletion();
                            if (partSprite != null)
                            {
                                loadedSprite = partSprite;
                                Debug.Log($"[TreasureAdapter] 成功加载宝物部分图片: {partAddressableKey}");
                            }
                            else
                            {
                                Debug.LogWarning($"[TreasureAdapter] 未找到宝物部分图片: {partAddressableKey}");
                            }
                        }
                        catch (System.Exception e)
                        {
                            Debug.LogError($"[TreasureAdapter] 加载宝物部分图片失败: {partAddressableKey}, 错误: {e.Message}");
                        }
                        
                        // 确保PartSprites数组按照正确的索引顺序
                        treasure.PartSprites.Add(loadedSprite); // 即使为null也要添加，保持索引对应
                    }
                    else
                    {
                        treasure.PartSprites.Add(null); // 空路径也要占位
                    }
                }
            }
        }
        catch
        {
            // 静默忽略所有加载异常
        }
    }

    /// <summary>
    /// 异步加载宝物的精灵图片
    /// </summary>
    private static async void LoadTreasureSprites(Treasure treasure, TreasureConfig config)
    {
        try
        {
            // 加载FullSprite
            if (!string.IsNullOrEmpty(config.IconPath))
            {
                var fullSpriteHandle = UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(config.IconPath);
                var fullSprite = await fullSpriteHandle.Task;
                if (fullSprite != null)
                {
                    treasure.FullSprite = fullSprite;
                    Debug.Log($"[TreasureAdapter] 成功加载宝物图标: {config.DisplayName} -> {config.IconPath}");
                }
                else
                {
                    Debug.LogWarning($"[TreasureAdapter] 无法加载宝物图标: {config.DisplayName} -> {config.IconPath}");
                }
            }

            // 加载PartSprites
            var partSpritePaths = config.GetPartSpritePaths();
            if (partSpritePaths != null && partSpritePaths.Length > 0)
            {
                treasure.PartSprites = new List<Sprite>();
                foreach (var partPath in partSpritePaths)
                {
                    if (!string.IsNullOrEmpty(partPath))
                    {
                        var partSpriteHandle = UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(partPath);
                        var partSprite = await partSpriteHandle.Task;
                        if (partSprite != null)
                        {
                            treasure.PartSprites.Add(partSprite);
                            Debug.Log($"[TreasureAdapter] 成功加载宝物部分图片: {config.DisplayName} -> {partPath}");
                        }
                        else
                        {
                            Debug.LogWarning($"[TreasureAdapter] 无法加载宝物部分图片: {config.DisplayName} -> {partPath}");
                        }
                    }
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[TreasureAdapter] 加载宝物图片失败: {config.DisplayName} - {e.Message}");
        }
    }

    /// <summary>
    /// 根据ID获取宝物（兼容旧的字符串ID系统）
    /// </summary>
    public static Treasure GetTreasureByID(string treasureID)
    {
        if (!_isInitialized)
        {
            Initialize();
        }

        // 先尝试从Name缓存中查找（兼容旧系统，如"T_SilverBracelet"）
        if (_treasureIDCache.TryGetValue(treasureID, out var treasure))
        {
            return treasure;
        }

        // 如果Name缓存中没有，尝试解析为数字ID（兼容PVP系统，如"1002"）
        if (int.TryParse(treasureID, out int numericID))
        {
            return GetTreasureByID(numericID); // 调用int版本的方法
        }

        Debug.LogWarning($"[TreasureAdapter] 未找到宝物: {treasureID}（既不是Name也不是有效的数字ID）");
        return null;
    }

    /// <summary>
    /// 根据数字ID获取宝物
    /// </summary>
    public static Treasure GetTreasureByID(int treasureID)
    {
        if (!_isInitialized)
        {
            Initialize();
        }

        if (_treasureCache.TryGetValue(treasureID, out var treasure))
        {
            return treasure;
        }

        Debug.LogWarning($"[TreasureAdapter] 未找到ID为 {treasureID} 的宝物");
        return null;
    }

    /// <summary>
    /// 获取所有宝物的ID列表（兼容旧系统）
    /// </summary>
    public static string[] GetAllTreasureIDs()
    {
        if (!_isInitialized)
        {
            Initialize();
        }

        return _treasureIDCache.Keys.ToArray();
    }

    /// <summary>
    /// 获取所有宝物列表
    /// </summary>
    public static List<Treasure> GetAllTreasures()
    {
        if (!_isInitialized)
        {
            Initialize();
        }

        return _treasureCache.Values.ToList();
    }

    /// <summary>
    /// 根据稀有度获取宝物列表
    /// </summary>
    public static List<Treasure> GetTreasuresByRarity(TreasureRarity rarity)
    {
        if (!_isInitialized)
        {
            Initialize();
        }

        return _treasureCache.Values.Where(t => t.Rarity == rarity).ToList();
    }

    /// <summary>
    /// 清理缓存（用于重新加载配置）
    /// </summary>
    public static void ClearCache()
    {
        _treasureCache.Clear();
        _treasureIDCache.Clear();
        _isInitialized = false;
        Debug.Log("[TreasureAdapter] 缓存已清理");
    }

    /// <summary>
    /// 检查适配器是否已初始化
    /// </summary>
    public static bool IsInitialized => _isInitialized;
}
