using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class ExpLevelConfig
{
    [Header("等级阶段配置")]
    public int startLevel; // 开始等级
    public int endLevel;   // 结束等级
    public int expPerLevel; // 每级所需经验值
    public string stageName; // 阶段名称（用于调试）
}

[CreateAssetMenu(fileName = "TreasureExpConfig", menuName = "Game/Treasure Exp Config")]
public class TreasureExpConfig : ScriptableObject
{
    [System.Serializable]
    public class RarityExpConfig
    {
        [Header("稀有度配置")]
        public TreasureRarity rarity;
        [Tooltip("该稀有度的升级曲线配置")]
        public List<ExpLevelConfig> expLevelConfigs = new List<ExpLevelConfig>();
        [Tooltip("如果某个等级没有配置，使用这个默认经验值")]
        public int defaultExpPerLevel = 100;
    }
    
    [Header("按稀有度配置经验值")]
    [Tooltip("每个稀有度的独立升级曲线配置")]
    public List<RarityExpConfig> rarityExpConfigs = new List<RarityExpConfig>();
    
    [Header("默认配置")]
    [Tooltip("如果某个稀有度没有配置，使用这个默认经验值")]
    public int globalDefaultExpPerLevel = 100;
    
    /// <summary>
    /// 获取指定稀有度和等级所需的经验值
    /// </summary>
    /// <param name="rarity">宝物稀有度</param>
    /// <param name="level">目标等级</param>
    /// <returns>所需经验值</returns>
    public int GetExpRequiredForLevel(TreasureRarity rarity, int level)
    {
        if (level <= 1) return 0; // 1级不需要经验
        
        // 查找对应稀有度的配置
        var rarityConfig = GetRarityConfig(rarity);
        if (rarityConfig != null)
        {
            // 查找包含该等级的配置
            foreach (var config in rarityConfig.expLevelConfigs)
            {
                if (level >= config.startLevel && level <= config.endLevel)
                {
                    Debug.Log($"[TreasureExpConfig] 找到配置: 稀有度={rarity}, 等级={level}, 所需经验={config.expPerLevel}");
                    return config.expPerLevel;
                }
            }
            
            // 如果没有找到配置，使用该稀有度的默认值
            Debug.Log($"[TreasureExpConfig] 使用默认配置: 稀有度={rarity}, 等级={level}, 默认经验={rarityConfig.defaultExpPerLevel}");
            return rarityConfig.defaultExpPerLevel;
        }
        
        // 如果没有找到稀有度配置，使用全局默认值
        Debug.Log($"[TreasureExpConfig] 使用全局默认: 稀有度={rarity}, 等级={level}, 全局默认={globalDefaultExpPerLevel}");
        return globalDefaultExpPerLevel;
    }
    
    /// <summary>
    /// 获取指定等级所需的经验值（向后兼容，使用凡品稀有度）
    /// </summary>
    /// <param name="level">目标等级</param>
    /// <returns>所需经验值</returns>
    public int GetExpRequiredForLevel(int level)
    {
        return GetExpRequiredForLevel(TreasureRarity.凡品, level);
    }
    
    /// <summary>
    /// 获取从当前等级升级到下一级所需的总经验值
    /// </summary>
    /// <param name="rarity">宝物稀有度</param>
    /// <param name="currentLevel">当前等级</param>
    /// <returns>升级所需总经验值</returns>
    public int GetTotalExpRequiredForNextLevel(TreasureRarity rarity, int currentLevel)
    {
        int totalExp = 0;
        for (int level = 2; level <= currentLevel + 1; level++)
        {
            totalExp += GetExpRequiredForLevel(rarity, level);
        }
        return totalExp;
    }
    
    /// <summary>
    /// 获取从当前等级升级到下一级所需的总经验值（向后兼容）
    /// </summary>
    /// <param name="currentLevel">当前等级</param>
    /// <returns>升级所需总经验值</returns>
    public int GetTotalExpRequiredForNextLevel(int currentLevel)
    {
        return GetTotalExpRequiredForNextLevel(TreasureRarity.凡品, currentLevel);
    }
    
    /// <summary>
    /// 获取从1级升级到指定等级所需的总经验值
    /// </summary>
    /// <param name="rarity">宝物稀有度</param>
    /// <param name="targetLevel">目标等级</param>
    /// <returns>总经验值</returns>
    public int GetTotalExpRequiredForLevel(TreasureRarity rarity, int targetLevel)
    {
        int totalExp = 0;
        for (int level = 2; level <= targetLevel; level++)
        {
            totalExp += GetExpRequiredForLevel(rarity, level);
        }
        return totalExp;
    }
    
    /// <summary>
    /// 获取从1级升级到指定等级所需的总经验值（向后兼容）
    /// </summary>
    /// <param name="targetLevel">目标等级</param>
    /// <returns>总经验值</returns>
    public int GetTotalExpRequiredForLevel(int targetLevel)
    {
        return GetTotalExpRequiredForLevel(TreasureRarity.凡品, targetLevel);
    }
    
    /// <summary>
    /// 根据当前经验值计算当前等级
    /// </summary>
    /// <param name="rarity">宝物稀有度</param>
    /// <param name="currentExp">当前经验值</param>
    /// <returns>当前等级</returns>
    public int CalculateLevelFromExp(TreasureRarity rarity, int currentExp)
    {
        if (currentExp <= 0) return 1;
        
        int level = 1;
        int totalExpNeeded = 0;
        
        // 从2级开始计算，因为1级不需要经验
        for (int targetLevel = 2; targetLevel <= 100; targetLevel++) // 假设最大100级
        {
            int expForThisLevel = GetExpRequiredForLevel(rarity, targetLevel);
            if (totalExpNeeded + expForThisLevel > currentExp)
            {
                break;
            }
            totalExpNeeded += expForThisLevel;
            level = targetLevel;
        }
        
        Debug.Log($"[TreasureExpConfig] 计算等级: 稀有度={rarity}, 经验={currentExp}, 结果等级={level}, 总需求={totalExpNeeded}");
        return level;
    }
    
    /// <summary>
    /// 根据当前经验值计算当前等级（向后兼容）
    /// </summary>
    /// <param name="currentExp">当前经验值</param>
    /// <returns>当前等级</returns>
    public int CalculateLevelFromExp(int currentExp)
    {
        return CalculateLevelFromExp(TreasureRarity.凡品, currentExp);
    }
    
    /// <summary>
    /// 获取当前等级的经验值进度
    /// </summary>
    /// <param name="rarity">宝物稀有度</param>
    /// <param name="currentExp">当前经验值</param>
    /// <param name="currentLevel">当前等级</param>
    /// <returns>当前等级的经验值进度 (0-1)</returns>
    public float GetExpProgressForCurrentLevel(TreasureRarity rarity, int currentExp, int currentLevel)
    {
        // 首先确保等级是正确的，基于当前经验重新计算等级
        int actualLevel = CalculateLevelFromExp(rarity, currentExp);
        
        // 使用实际等级进行计算，确保等级与经验匹配
        int useLevel = actualLevel;
        
        int expForCurrentLevel = GetTotalExpRequiredForLevel(rarity, useLevel);
        int expForNextLevel = GetTotalExpRequiredForLevel(rarity, useLevel + 1);
        int expNeededForNextLevel = expForNextLevel - expForCurrentLevel;
        
        int currentLevelExp = currentExp - expForCurrentLevel;
        
        // 计算进度，应该在0-1之间
        float progress = 0f;
        if (expNeededForNextLevel > 0)
        {
            progress = Mathf.Clamp01((float)currentLevelExp / expNeededForNextLevel);
        }
        
        Debug.Log($"[TreasureExpConfig] 进度计算: 传入等级{currentLevel}→实际等级{useLevel}, 经验{currentExp}, 当前级经验{currentLevelExp}/{expNeededForNextLevel}, 进度{progress:F2}");
        
        return progress;
    }
    
    /// <summary>
    /// 获取当前等级的经验值进度（向后兼容）
    /// </summary>
    /// <param name="currentExp">当前经验值</param>
    /// <param name="currentLevel">当前等级</param>
    /// <returns>当前等级的经验值进度 (0-1)</returns>
    public float GetExpProgressForCurrentLevel(int currentExp, int currentLevel)
    {
        return GetExpProgressForCurrentLevel(TreasureRarity.凡品, currentExp, currentLevel);
    }
    
    /// <summary>
    /// 获取指定稀有度的配置
    /// </summary>
    /// <param name="rarity">稀有度</param>
    /// <returns>稀有度配置，如果不存在则返回null</returns>
    private RarityExpConfig GetRarityConfig(TreasureRarity rarity)
    {
        foreach (var config in rarityExpConfigs)
        {
            if (config.rarity == rarity)
            {
                return config;
            }
        }
        return null;
    }
    
    /// <summary>
    /// 一键配置所有稀有度使用相同的经验曲线
    /// </summary>
    [ContextMenu("一键配置所有稀有度")]
    public void AutoFillAllRarities()
    {
        Debug.Log("[TreasureExpConfig] 开始一键配置所有稀有度，使用统一经验曲线");
        
        // 清空现有配置
        rarityExpConfigs.Clear();
        
        // 定义统一的经验曲线（从200EXP开始）
        List<ExpLevelConfig> unifiedExpCurve = new List<ExpLevelConfig>
        {
            new ExpLevelConfig { startLevel = 2, endLevel = 5, expPerLevel = 200, stageName = "初期阶段" },
            new ExpLevelConfig { startLevel = 6, endLevel = 10, expPerLevel = 300, stageName = "成长阶段" },
            new ExpLevelConfig { startLevel = 11, endLevel = 15, expPerLevel = 500, stageName = "进阶阶段" },
            new ExpLevelConfig { startLevel = 16, endLevel = 20, expPerLevel = 800, stageName = "高级阶段" },
            new ExpLevelConfig { startLevel = 21, endLevel = 25, expPerLevel = 1200, stageName = "专家阶段" },
            new ExpLevelConfig { startLevel = 26, endLevel = 30, expPerLevel = 1800, stageName = "大师阶段" },
            new ExpLevelConfig { startLevel = 31, endLevel = 35, expPerLevel = 2500, stageName = "宗师阶段" },
            new ExpLevelConfig { startLevel = 36, endLevel = 40, expPerLevel = 3500, stageName = "传奇阶段" },
            new ExpLevelConfig { startLevel = 41, endLevel = 45, expPerLevel = 5000, stageName = "神话阶段" },
            new ExpLevelConfig { startLevel = 46, endLevel = 50, expPerLevel = 7000, stageName = "传说阶段" }
        };
        
        // 为所有稀有度创建相同的配置
        TreasureRarity[] allRarities = {
            TreasureRarity.凡品,
            TreasureRarity.下品,
            TreasureRarity.中品,
            TreasureRarity.上品,
            TreasureRarity.极品,
            TreasureRarity.仙品,
            TreasureRarity.完美,
            TreasureRarity.先天,
            TreasureRarity.至宝
        };
        
        foreach (var rarity in allRarities)
        {
            RarityExpConfig rarityConfig = new RarityExpConfig
            {
                rarity = rarity,
                expLevelConfigs = new List<ExpLevelConfig>(),
                defaultExpPerLevel = 200 // 统一默认经验值
            };
            
            // 复制经验曲线配置
            foreach (var expConfig in unifiedExpCurve)
            {
                rarityConfig.expLevelConfigs.Add(new ExpLevelConfig
                {
                    startLevel = expConfig.startLevel,
                    endLevel = expConfig.endLevel,
                    expPerLevel = expConfig.expPerLevel,
                    stageName = expConfig.stageName
                });
            }
            
            rarityExpConfigs.Add(rarityConfig);
            Debug.Log($"[TreasureExpConfig] 已配置稀有度: {rarity}, 阶段数量: {rarityConfig.expLevelConfigs.Count}");
        }
        
        // 设置全局默认值
        globalDefaultExpPerLevel = 200;
        
        Debug.Log($"[TreasureExpConfig] 一键配置完成！所有稀有度使用统一经验曲线，最低200EXP起");
        
        // 标记为已修改，需要保存
        #if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
        #endif
    }
}
