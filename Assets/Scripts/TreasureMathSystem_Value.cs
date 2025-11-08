using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 宝物数学系统 - 价值计算（配置驱动版）
/// 负责所有与宝物价值（身价NetWorth）相关的计算
/// 所有参数从 MasterParams.json 加载
/// </summary>
public static class TreasureMathSystem_Value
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
                Debug.LogError($"[TreasureMathSystem_Value] MasterParams.json不存在: {jsonPath}");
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
                    if (param.Category == "TreasureValueCaps" ||
                        param.Category == "TreasureValueFormula")
                    {
                        _params[param.ParamKey] = param.ParamValue;
                    }
                }
                
                _isLoaded = true;
                Debug.Log($"[TreasureMathSystem_Value] 加载了{_params.Count}个配置参数");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[TreasureMathSystem_Value] 加载MasterParams失败: {e.Message}");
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
        
        Debug.LogWarning($"[TreasureMathSystem_Value] 参数{key}未找到，使用默认值{defaultValue}");
        return defaultValue;
    }
    
    // ========================================
    // 等级/品质/星级上限
    // ========================================
    
    /// <summary>
    /// 获取稀有度对应的等级上限（从配置读取）
    /// </summary>
    public static int GetLevelCap(TreasureRarity rarity)
    {
        string key = $"levelCap_{rarity}";
        return Mathf.RoundToInt(GetParam(key, 50.0f));
    }
    
    /// <summary>
    /// 获取稀有度对应的品质上限（从配置读取）
    /// </summary>
    public static int GetQualityCap(TreasureRarity rarity)
    {
        string key = $"qualityCap_{rarity}";
        return Mathf.RoundToInt(GetParam(key, 30.0f));
    }
    
    /// <summary>
    /// 星级上限（从配置读取）
    /// </summary>
    public static int MAX_STAR
    {
        get
        {
            return Mathf.RoundToInt(GetParam("starCap_max", 20.0f));
        }
    }
    
    // ========================================
    // 协同加成系统
    // ========================================
    
    /// <summary>
    /// 计算协同加成（等级、品质、星级互相增强）
    /// </summary>
    public static float CalculateSynergyBonus(int level, int quality, int star, TreasureRarity rarity)
    {
        int levelCap = GetLevelCap(rarity);
        int qualityCap = GetQualityCap(rarity);
        int maxStar = MAX_STAR;
        
        // 计算归一化值（0-1之间）
        float levelRatio = Mathf.Clamp01((float)level / levelCap);
        float qualityRatio = Mathf.Clamp01((float)quality / qualityCap);
        float starRatio = Mathf.Clamp01((float)star / maxStar);
        
        // 协同系数（从配置读取）
        float synergyCoeff = GetParam("synergyCoeff", 1.0f);
        float synergyBonus = levelRatio * qualityRatio * starRatio * synergyCoeff;
        
        return synergyBonus;
    }
    
    // ========================================
    // 递减系数系统
    // ========================================
    
    /// <summary>
    /// 计算递减系数（等级越高，每级增益越小）
    /// </summary>
    public static float GetDiminishingFactor(int currentValue, int maxValue)
    {
        if (maxValue <= 0) return 1.0f;
        
        float progress = Mathf.Clamp01((float)currentValue / maxValue);
        
        // 对数递减（前期快，后期慢）
        float factor = 1.0f - Mathf.Log(1.0f + progress * 9.0f) / Mathf.Log(10.0f);
        
        // 从配置读取最小保留系数
        float minFactor = GetParam("diminishMinFactor", 0.2f);
        return Mathf.Max(minFactor, factor);
    }
    
    /// <summary>
    /// 计算等级的递减收益（品质会影响增长率）
    /// </summary>
    public static float CalculateLevelGrowth(int level, int quality, TreasureRarity rarity)
    {
        int levelCap = GetLevelCap(rarity);
        float baseGrowthRate = GetParam("levelGrowthRate", 0.02f);
        float diminishingFactor = GetDiminishingFactor(level, levelCap);
        
        // 品质影响系数：品质越高，等级增长率的斜率越陡
        float qualityInfluence = GetParam("qualityInfluenceOnLevel", 0.0005f);
        float qualityBoost = 1.0f + (quality * qualityInfluence);
        
        float growth = level * baseGrowthRate * diminishingFactor * qualityBoost;
        
        return growth;
    }
    
    /// <summary>
    /// 计算品质的递减收益
    /// </summary>
    public static float CalculateQualityGrowth(int quality, TreasureRarity rarity)
    {
        int qualityCap = GetQualityCap(rarity);
        float baseGrowthRate = GetParam("qualityGrowthRate", 0.015f);
        float diminishingFactor = GetDiminishingFactor(quality, qualityCap);
        float growth = quality * baseGrowthRate * diminishingFactor;
        
        return growth;
    }
    
    /// <summary>
    /// 计算星级的递减收益
    /// </summary>
    public static float CalculateStarGrowth(int star)
    {
        float baseGrowthRate = GetParam("starGrowthRate", 0.08f);
        float diminishingFactor = GetDiminishingFactor(star, MAX_STAR);
        float growth = star * baseGrowthRate * diminishingFactor;
        
        return growth;
    }
    
    // ========================================
    // 核心：宝物价值计算
    // ========================================
    
    /// <summary>
    /// 计算宝物实际价值（用于身价NetWorth）
    /// </summary>
    public static int CalculateActualValue(
        int baseValue, 
        int level, 
        int quality, 
        int star, 
        TreasureRarity rarity)
    {
        // 1. 检查上限
        level = Mathf.Min(level, GetLevelCap(rarity));
        quality = Mathf.Min(quality, GetQualityCap(rarity));
        star = Mathf.Min(star, MAX_STAR);
        
        // 2. 计算递减增长（品质会影响等级增长率）
        float levelGrowth = CalculateLevelGrowth(level, quality, rarity);
        float qualityGrowth = CalculateQualityGrowth(quality, rarity);
        float starGrowth = CalculateStarGrowth(star);
        
        // 3. 计算协同加成
        float synergyBonus = CalculateSynergyBonus(level, quality, star, rarity);
        
        // 4. 稀有度基础倍率（从配置读取）
        float rarityMultiplier = GetRarityMultiplier(rarity);
        
        // 5. 最终公式
        float totalGrowth = 1.0f + (levelGrowth + qualityGrowth + starGrowth) * (1.0f + synergyBonus);
        float finalValue = baseValue * rarityMultiplier * totalGrowth;
        
        return Mathf.Max(1, Mathf.RoundToInt(finalValue));
    }
    
    /// <summary>
    /// 获取稀有度基础倍率（从配置读取）
    /// </summary>
    public static float GetRarityMultiplier(TreasureRarity rarity)
    {
        string key = $"valueRarity_{rarity}";
        return GetParam(key, 1.0f);
    }
    
    // ========================================
    // 工具方法
    // ========================================
    
    /// <summary>
    /// 获取升级效率百分比（用于UI显示）
    /// </summary>
    public static float GetUpgradeEfficiency(int currentValue, int maxValue)
    {
        return GetDiminishingFactor(currentValue, maxValue) * 100f;
    }
    
    /// <summary>
    /// 预测下一级的价值增长
    /// </summary>
    public static int PredictNextLevelValue(
        int baseValue,
        int currentLevel,
        int quality,
        int star,
        TreasureRarity rarity)
    {
        int currentValue = CalculateActualValue(baseValue, currentLevel, quality, star, rarity);
        int nextValue = CalculateActualValue(baseValue, currentLevel + 1, quality, star, rarity);
        return nextValue - currentValue;
    }
    
    /// <summary>
    /// 获取到达上限还需多少级/品质/星级
    /// </summary>
    public static (int levelsToGo, int qualityToGo, int starsToGo) GetRemainingToMax(
        int level, int quality, int star, TreasureRarity rarity)
    {
        int levelCap = GetLevelCap(rarity);
        int qualityCap = GetQualityCap(rarity);
        int maxStar = MAX_STAR;
        
        return (
            Mathf.Max(0, levelCap - level),
            Mathf.Max(0, qualityCap - quality),
            Mathf.Max(0, maxStar - star)
        );
    }
    
    /// <summary>
    /// 格式化数字显示（通用工具）
    /// </summary>
    public static string FormatNumber(float number)
    {
        if (number >= 1000000f)
        {
            return $"{number / 1000000f:F1}M";
        }
        else if (number >= 1000f)
        {
            return $"{number / 1000f:F1}K";
        }
        else
        {
            return $"{number:F0}";
        }
    }
    
    /// <summary>
    /// 格式化数字显示（long版本）
    /// </summary>
    public static string FormatNumber(long number)
    {
        if (number >= 1000000L)
        {
            return $"{number / 1000000f:F1}M";
        }
        else if (number >= 1000L)
        {
            return $"{number / 1000f:F1}K";
        }
        else
        {
            return number.ToString();
        }
    }
}
