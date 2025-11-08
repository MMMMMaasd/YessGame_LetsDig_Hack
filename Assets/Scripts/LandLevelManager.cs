using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 地块等级管理器 - 管理地块经验和等级系统
/// </summary>
public class LandLevelManager : MonoBehaviour
{
    [Header("配置")]
    [Tooltip("地块等级配置资源")]
    public LandLevelConfig levelConfig;
    
    [Header("调试信息")]
    [Tooltip("是否启用调试日志")]
    public bool enableDebugLogs = true;
    
    // 单例
    public static LandLevelManager Instance { get; private set; }
    
    // 事件
    public System.Action<string, int> OnLandLevelUp; // 地块升级事件 (landID, newLevel)
    public System.Action<string, int> OnLandExpGained; // 地块获得经验事件 (landID, expGained)
    
    private void Awake()
    {
        // 单例模式
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            // 如果没有配置，尝试加载默认配置
            if (levelConfig == null)
            {
                levelConfig = Resources.Load<LandLevelConfig>("Data/LandLevelConfig");
                if (levelConfig == null)
                {
                    Debug.LogWarning("[LandLevelManager] 未找到地块等级配置，将创建默认配置");
                    CreateDefaultConfig();
                }
            }
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    /// <summary>
    /// 创建默认配置（如果没有配置文件）
    /// </summary>
    private void CreateDefaultConfig()
    {
        levelConfig = ScriptableObject.CreateInstance<LandLevelConfig>();
        levelConfig.baseExpPerDig = 1;
        levelConfig.maxLevel = 10;
        
        // 创建默认等级数据
        levelConfig.levelDataList = new List<LandLevelData>();
        
        for (int i = 1; i <= 10; i++)
        {
            var levelData = new LandLevelData();
            levelData.level = i;
            levelData.requiredExp = (i - 1) * (i - 1) * 50; // 二次增长：0, 50, 200, 450, 800...
            levelData.displayName = $"{i}级地块";
            levelData.levelBonus = (i - 1) * 0.01f; // 每级+1%统一加成
            
            levelConfig.levelDataList.Add(levelData);
        }
        
        Debug.Log("[LandLevelManager] 创建了默认地块等级配置");
    }
    
    /// <summary>
    /// 为指定地块添加经验
    /// </summary>
    /// <param name="landID">地块ID</param>
    /// <param name="expAmount">经验数量（默认为配置中的基础值）</param>
    /// <returns>是否升级了</returns>
    public bool AddLandExperience(string landID, int expAmount = -1)
    {
        if (string.IsNullOrEmpty(landID)) 
            return false;
        
        if (DigManager.Instance?.Player == null) 
            return false;
        
        // 获取地块特定的配置
        var landLevelConfig = GetLandLevelConfig(landID);
        if (landLevelConfig == null)
            return false;
        
        // 如果没有指定经验数量，使用配置中的默认值
        if (expAmount < 0)
            expAmount = landLevelConfig.baseExpPerDig;
        
        // 添加经验并检查是否升级
        bool leveledUp = DigManager.Instance.Player.AddLandExperience(landID, expAmount, landLevelConfig);
        
        if (enableDebugLogs)
        {
            var landExp = DigManager.Instance.Player.GetOrCreateLandExperience(landID);
            Debug.Log($"[LandLevelManager] 地块 {landID} 获得 {expAmount} 经验，当前等级：{landExp.currentLevel}，总经验：{landExp.currentExp}");
        }
        
        // 触发事件
        OnLandExpGained?.Invoke(landID, expAmount);
        
        if (leveledUp)
        {
            var newLevel = DigManager.Instance.Player.GetLandLevel(landID);
            if (enableDebugLogs)
            {
                Debug.Log($"[LandLevelManager] 🎉 地块 {landID} 升级到 {newLevel} 级！");
            }
            
            OnLandLevelUp?.Invoke(landID, newLevel);
        }
        
        return leveledUp;
    }
    
    /// <summary>
    /// 获取地块特定的等级配置
    /// </summary>
    public LandLevelConfig GetLandLevelConfig(string landID)
    {
        // 首先尝试从LandConfigManager获取地块特定配置
        if (LandConfigManager.Instance != null)
        {
            var landConfig = LandConfigManager.Instance.GetLandConfig(landID);
            if (landConfig != null && landConfig.useCustomLevelConfig)
            {
                return landConfig.CreateTempLandLevelConfig();
            }
        }
        
        // 如果没有找到地块特定配置，使用全局默认配置
        return levelConfig;
    }
    
    /// <summary>
    /// 获取地块等级加成数据
    /// </summary>
    public LandLevelData GetLandLevelData(string landID)
    {
        if (string.IsNullOrEmpty(landID)) 
            return new LandLevelData();
        
        if (DigManager.Instance?.Player == null) 
            return new LandLevelData();
        
        // 获取地块特定的配置
        var landLevelConfig = GetLandLevelConfig(landID);
        if (landLevelConfig == null)
            return new LandLevelData();
        
        int currentLevel = DigManager.Instance.Player.GetLandLevel(landID);
        return landLevelConfig.GetLevelData(currentLevel);
    }
    
    /// <summary>
    /// 获取地块经验数据
    /// </summary>
    public LandExperienceData GetLandExperience(string landID)
    {
        if (string.IsNullOrEmpty(landID) || DigManager.Instance?.Player == null) 
            return null;
        
        return DigManager.Instance.Player.GetOrCreateLandExperience(landID);
    }
    
    /// <summary>
    /// 获取地块等级加成效果（用于影响掉落率）
    /// </summary>
    public LandLevelBonus GetLandLevelBonus(string landID)
    {
        var levelData = GetLandLevelData(landID);
        
        return new LandLevelBonus
        {
            levelBonus = levelData.levelBonus
        };
    }
    
    /// <summary>
    /// 检查地块是否可以升级
    /// </summary>
    public bool CanLandLevelUp(string landID)
    {
        if (string.IsNullOrEmpty(landID) || levelConfig == null) 
            return false;
        
        var landExp = GetLandExperience(landID);
        if (landExp == null) return false;
        
        // 已经是最高等级
        if (landExp.currentLevel >= levelConfig.maxLevel) 
            return false;
        
        // 检查经验是否足够
        int nextLevelExp = levelConfig.GetRequiredExpForLevel(landExp.currentLevel + 1);
        return landExp.currentExp >= nextLevelExp;
    }
    
    /// <summary>
    /// 获取所有地块的经验信息（用于UI显示）
    /// </summary>
    public Dictionary<string, LandExperienceData> GetAllLandExperiences()
    {
        if (DigManager.Instance?.Player == null) 
            return new Dictionary<string, LandExperienceData>();
        
        return DigManager.Instance.Player.LandExperiences;
    }
}

/// <summary>
/// 地块等级加成效果数据
/// </summary>
[System.Serializable]
public class LandLevelBonus
{
    [Tooltip("地块等级统一加成（影响高品质宝物和资源掉落）")]
    public float levelBonus = 0f;
}
