using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 宝物数学系统 - 赚金速度计算（配置驱动版）
/// 负责所有与金币赚取速度相关的计算
/// 所有参数从 MasterParams.json 加载
/// </summary>
public static class TreasureMathSystem_GoldSpeed
{
    // ========================================
    // 配置参数缓存
    // ========================================
    
    private static Dictionary<string, float> _params = new Dictionary<string, float>();
    private static bool _isLoaded = false;
    
    /// <summary>
    /// 加载配置参数
    /// </summary>
    private static void LoadParams()
    {
        if (_isLoaded) return;
        
        _params.Clear();
        
        try
        {
            string jsonPath = System.IO.Path.Combine(Application.streamingAssetsPath, "Config", "MasterParams.json");
            if (!System.IO.File.Exists(jsonPath))
            {
                Debug.LogError($"[TreasureMathSystem_GoldSpeed] MasterParams.json不存在: {jsonPath}");
                return;
            }
            
            string jsonText = System.IO.File.ReadAllText(jsonPath);
            string wrappedJson = "{\"items\":" + jsonText + "}";
            var wrapper = JsonUtility.FromJson<MasterParamsWrapper>(wrappedJson);
            
            if (wrapper != null && wrapper.items != null)
            {
                foreach (var param in wrapper.items)
                {
                    // 加载相关类别的参数
                    if (param.Category == "TreasureGoldLevelUpgrade" ||
                        param.Category == "TreasureGoldIncome" ||
                        param.Category == "Showcase" ||
                        param.Category == "Prosperity")
                    {
                        _params[param.ParamKey] = param.ParamValue;
                    }
                }
                
                _isLoaded = true;
                Debug.Log($"[TreasureMathSystem_GoldSpeed] 加载了{_params.Count}个配置参数");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[TreasureMathSystem_GoldSpeed] 加载MasterParams失败: {e.Message}");
        }
    }
    
    /// <summary>
    /// 获取参数（带默认值）
    /// </summary>
    private static float GetParam(string key, float defaultValue)
    {
        LoadParams();
        
        if (_params.TryGetValue(key, out float value))
        {
            return value;
        }
        
        Debug.LogWarning($"[TreasureMathSystem_GoldSpeed] 参数{key}未找到，使用默认值{defaultValue}");
        return defaultValue;
    }
    
    // ========================================
    // 赚金等级曲线（f(等级) = 赚金速度）
    // ========================================
    
    /// <summary>
    /// 计算宝物赚金等级对应的基础赚金速度
    /// </summary>
    public static float CalculateGoldLevelIncome(int goldLevel, TreasureRarity rarity)
    {
        // 基础速度（不同品阶的起点不同）
        float baseIncome = GetRarityBaseIncome(rarity);
        
        // 等级增长系数（指数型，带递减）
        float levelPower = GetParam("goldIncome_levelPower", 1.15f);
        float diminishDivisor = GetParam("goldIncome_diminishDivisor", 10.0f);
        float minDiminish = GetParam("goldIncome_minDiminish", 0.3f);
        
        float levelFactor = Mathf.Pow(goldLevel, levelPower);
        float diminishing = 1f - Mathf.Log(goldLevel + 1) / diminishDivisor;
        diminishing = Mathf.Max(minDiminish, diminishing);
        
        return baseIncome * levelFactor * diminishing;
    }
    
    /// <summary>
    /// 获取稀有度基础收入（从配置读取）
    /// </summary>
    private static float GetRarityBaseIncome(TreasureRarity rarity)
    {
        string key = $"goldIncome_{rarity}_base";
        return GetParam(key, 1.0f);
    }
    
    // ========================================
    // 星级速度增加曲线（f(星级) = 速度增加值）
    // ========================================
    
    /// <summary>
    /// 计算星级对应的赚金速度增加
    /// </summary>
    public static float CalculateStarIncome(int star)
    {
        if (star <= 0) return 0f;
        
        float starPower = GetParam("goldIncome_starPower", 1.8f);
        float lateBonusDivisor = GetParam("goldIncome_starLateBonusDivisor", 10.0f);
        
        float starPowerValue = Mathf.Pow(star, starPower);
        float lateBonus = 1f + star / lateBonusDivisor;
        
        return starPowerValue * lateBonus;
    }
    
    // ========================================
    // 展台系统
    // ========================================
    
    /// <summary>
    /// 计算展台固定赚金速度（加法）
    /// </summary>
    public static float CalculateShowcaseBaseIncome(int showcaseLevel)
    {
        if (showcaseLevel <= 1) return 0f;
        
        float power = GetParam("showcase_baseIncomePower", 1.1f);
        float multiplier = GetParam("showcase_baseIncomeMultiplier", 5.0f);
        
        return Mathf.Pow(showcaseLevel - 1, power) * multiplier;
    }
    
    /// <summary>
    /// 计算展台倍率加成（乘法）
    /// </summary>
    public static float CalculateShowcaseMultiplier(int showcaseLevel)
    {
        float increment = GetParam("showcase_multiplierIncrement", 0.05f);
        return 1f + (showcaseLevel * increment);
    }
    
    /// <summary>
    /// 获取展台升级消耗（金币）
    /// </summary>
    public static long GetShowcaseUpgradeCost(int currentLevel)
    {
        float baseCost = GetParam("showcase_upgradeBaseCost", 1000.0f);
        float growthRate = GetParam("showcase_upgradeGrowthRate", 1.2f);
        
        return (long)(baseCost * Mathf.Pow(growthRate, currentLevel));
    }
    
    // ========================================
    // 繁荣度系统
    // ========================================
    
    /// <summary>
    /// 计算繁荣度倍率（院子加成）
    /// </summary>
    public static float CalculateProsperityMultiplier(float prosperity)
    {
        float coeff = GetParam("prosperity_multiplierCoeff", 0.001f);
        return 1f + (prosperity * coeff);
    }
    
    // ========================================
    // 核心计算：单个宝物赚金速度
    // ========================================
    
    /// <summary>
    /// 计算宝物自身基础赚金速度（不含展台倍率）
    /// </summary>
    public static float CalculateTreasureBaseIncome(TreasureInstance treasure)
    {
        if (treasure == null || treasure.Template == null)
            return 0f;
        
        // 1. 赚金等级速度
        float goldLevelIncome = CalculateGoldLevelIncome(
            treasure.GoldLevel,
            treasure.GetCurrentRarity()
        );
        
        // 2. 星级速度
        float starIncome = CalculateStarIncome(treasure.Star);
        
        // 3. 价值加成
        float valueCoeff = GetParam("goldIncome_valueCoeff", 0.001f);
        float valueIncome = treasure.GetActualValue() * valueCoeff;
        
        return goldLevelIncome + starIncome + valueIncome;
    }
    
    /// <summary>
    /// 计算宝物总赚金速度（含展台倍率）
    /// </summary>
    public static float CalculateTreasureIncomeWithShowcase(
        TreasureInstance treasure,
        int showcaseLevel)
    {
        if (treasure == null || treasure.Template == null)
            return 0f;
        
        float baseIncome = CalculateTreasureBaseIncome(treasure);
        float showcaseMultiplier = CalculateShowcaseMultiplier(showcaseLevel);
        
        return baseIncome * showcaseMultiplier;
    }
    
    // ========================================
    // 核心计算：玩家总赚金速度
    // ========================================
    
    // 🔥 性能优化：缓存机制
    private static float _cachedTotalIncome = 0f;
    private static bool _isDirty = true;
    private static PlayerData _lastPlayer = null;
    private static Dictionary<TreasureInstance, int> _showcaseIndexCache = null;
    
    /// <summary>
    /// 标记缓存为脏（需要重新计算）
    /// 在玩家数据变化时调用
    /// </summary>
    public static void MarkDirty()
    {
        _isDirty = true;
        _showcaseIndexCache = null;
    }
    
    /// <summary>
    /// 计算玩家总赚金速度（每秒）- 带缓存优化
    /// </summary>
    public static float CalculatePlayerTotalIncome(PlayerData player)
    {
        if (player == null)
            return 0f;
        
        // 🔥 优化1：如果玩家对象变化，标记为脏
        if (_lastPlayer != player)
        {
            _isDirty = true;
            _lastPlayer = player;
            _showcaseIndexCache = null;
        }
        
        // 🔥 优化2：如果缓存有效，直接返回
        if (!_isDirty)
        {
            return _cachedTotalIncome;
        }
        
        // 🔥 优化3：构建展台索引映射（避免IndexOf的O(n)查找）
        if (_showcaseIndexCache == null)
        {
            BuildShowcaseIndexCache(player);
        }
        
        float treasureIncome = 0f;
        float showcaseBaseIncome = 0f;
        
        // 1. 计算所有库存宝物的速度（使用缓存的索引映射）
        if (player.Inventory != null)
        {
            for (int i = 0; i < player.Inventory.Count; i++)
            {
                var treasure = player.Inventory[i];
                if (treasure != null)
                {
                    // 🔥 使用缓存的索引映射，避免IndexOf（从O(n)降到O(1)）
                    int showcaseLevel = 1;
                    
                    if (_showcaseIndexCache != null && _showcaseIndexCache.TryGetValue(treasure, out int showcaseIndex))
                    {
                        if (player.ShowcaseLevels != null && showcaseIndex < player.ShowcaseLevels.Count)
                        {
                            showcaseLevel = player.ShowcaseLevels[showcaseIndex];
                        }
                    }
                    
                    treasureIncome += CalculateTreasureIncomeWithShowcase(treasure, showcaseLevel);
                }
            }
        }
        
        // 2. 计算展台固定速度
        if (player.ShowcaseLevels != null)
        {
            foreach (int level in player.ShowcaseLevels)
            {
                showcaseBaseIncome += CalculateShowcaseBaseIncome(level);
            }
        }
        
        // 3. 应用繁荣度倍率
        float prosperity = player.GetTotalAttraction();
        float prosperityMultiplier = CalculateProsperityMultiplier(prosperity);
        
        float totalIncome = (treasureIncome + showcaseBaseIncome) * prosperityMultiplier;
        
        // 🔥 保存到缓存
        _cachedTotalIncome = totalIncome;
        _isDirty = false;
        
        return totalIncome;
    }
    
    /// <summary>
    /// 🔥 构建展台索引缓存（一次性O(n)操作，后续O(1)查找）
    /// </summary>
    private static void BuildShowcaseIndexCache(PlayerData player)
    {
        _showcaseIndexCache = new Dictionary<TreasureInstance, int>();
        
        if (player.Showcases != null)
        {
            for (int i = 0; i < player.Showcases.Count; i++)
            {
                var treasure = player.Showcases[i];
                if (treasure != null)
                {
                    _showcaseIndexCache[treasure] = i;
                }
            }
        }
    }
    
    // ========================================
    // 升级消耗计算
    // ========================================
    
    /// <summary>
    /// 获取宝物赚金等级升级消耗（从配置读取）
    /// </summary>
    public static long GetGoldLevelUpgradeCost(int currentLevel, TreasureRarity rarity)
    {
        // 从配置读取基础消耗
        string baseKey = $"goldUpgrade_{rarity}_base";
        float baseCost = GetParam(baseKey, 100.0f);
        
        // 从配置读取增长率
        float growthRate = GetParam("goldUpgrade_growthRate", 1.15f);
        
        return (long)(baseCost * Mathf.Pow(growthRate, currentLevel));
    }
    
    // ========================================
    // 工具方法
    // ========================================
    
    /// <summary>
    /// 格式化收入显示（/秒）
    /// </summary>
    public static string FormatIncomePerSecond(float income)
    {
        if (income >= 100000000f)
            return $"{income / 100000000f:F2}亿/秒";
        else if (income >= 10000f)
            return $"{income / 10000f:F2}万/秒";
        else
            return $"{income:F2}/秒";
    }
}
