using UnityEngine;

[System.Serializable]
public class LandExperienceData
{
    [Header("地块标识")]
    [Tooltip("地块ID")]
    public string landID = "";
    
    [Header("经验和等级")]
    [Tooltip("当前总经验值")]
    public int currentExp = 0;
    
    [Tooltip("当前等级")]
    public int currentLevel = 1;
    
    [Header("统计信息")]
    [Tooltip("总挖掘次数")]
    public int totalDigCount = 0;
    
    [Tooltip("最后一次挖掘时间（二进制格式）")]
    public long lastDigTime = 0;
    
    public LandExperienceData()
    {
        landID = "";
        currentExp = 0;
        currentLevel = 1;
        totalDigCount = 0;
        lastDigTime = System.DateTime.Now.ToBinary();
    }
    
    public LandExperienceData(string id)
    {
        landID = id;
        currentExp = 0;
        currentLevel = 1;
        totalDigCount = 0;
        lastDigTime = System.DateTime.Now.ToBinary();
    }
    
    /// <summary>
    /// 添加经验并更新等级
    /// </summary>
    public bool AddExperience(int exp, LandLevelConfig levelConfig)
    {
        if (exp <= 0 || levelConfig == null) return false;
        
        currentExp += exp;
        totalDigCount++;
        lastDigTime = System.DateTime.Now.ToBinary();
        
        // 计算新等级
        int newLevel = levelConfig.CalculateLevelFromExp(currentExp);
        bool leveledUp = newLevel > currentLevel;
        
        currentLevel = Mathf.Min(newLevel, levelConfig.maxLevel);
        
        return leveledUp;
    }
    
    /// <summary>
    /// 获取升级进度（0-1）
    /// </summary>
    public float GetLevelProgress(LandLevelConfig levelConfig)
    {
        if (levelConfig == null) return 0f;
        
        // 如果已经是最高等级
        if (currentLevel >= levelConfig.maxLevel)
            return 1f;
        
        int currentLevelExp = levelConfig.GetRequiredExpForLevel(currentLevel);
        int nextLevelExp = levelConfig.GetRequiredExpForLevel(currentLevel + 1);
        
        if (nextLevelExp <= currentLevelExp) return 1f;
        
        int expInCurrentLevel = currentExp - currentLevelExp;
        int expNeededForNextLevel = nextLevelExp - currentLevelExp;
        
        return Mathf.Clamp01((float)expInCurrentLevel / expNeededForNextLevel);
    }
    
    /// <summary>
    /// 获取距离下一级还需要的经验
    /// </summary>
    public int GetExpToNextLevel(LandLevelConfig levelConfig)
    {
        if (levelConfig == null || currentLevel >= levelConfig.maxLevel)
            return 0;
        
        int nextLevelExp = levelConfig.GetRequiredExpForLevel(currentLevel + 1);
        return Mathf.Max(0, nextLevelExp - currentExp);
    }
    
    /// <summary>
    /// 获取最后挖掘时间
    /// </summary>
    public System.DateTime GetLastDigDateTime()
    {
        try
        {
            return System.DateTime.FromBinary(lastDigTime);
        }
        catch
        {
            return System.DateTime.Now;
        }
    }
}
