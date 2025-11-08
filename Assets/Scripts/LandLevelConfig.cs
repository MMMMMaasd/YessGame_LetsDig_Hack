using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "LandLevelConfig", menuName = "Game/Land Level Config")]
public class LandLevelConfig : ScriptableObject
{
    [Header("地块等级配置")]
    [Tooltip("地块等级数据列表")]
    public List<LandLevelData> levelDataList = new List<LandLevelData>();
    
    [Header("经验设置")]
    [Tooltip("每次挖掘获得的基础经验")]
    public int baseExpPerDig = 1;
    
    [Tooltip("最大地块等级")]
    public int maxLevel = 10;
    
    /// <summary>
    /// 获取指定等级的数据
    /// </summary>
    public LandLevelData GetLevelData(int level)
    {
        foreach (var data in levelDataList)
        {
            if (data.level == level)
                return data;
        }
        
        // 如果找不到，返回等级1的数据
        return levelDataList.Count > 0 ? levelDataList[0] : new LandLevelData();
    }
    
    /// <summary>
    /// 获取升级到指定等级所需的总经验
    /// </summary>
    public int GetRequiredExpForLevel(int level)
    {
        var data = GetLevelData(level);
        return data != null ? data.requiredExp : 0;
    }
    
    /// <summary>
    /// 根据经验值计算当前等级
    /// </summary>
    public int CalculateLevelFromExp(int totalExp)
    {
        int currentLevel = 1;
        
        for (int i = levelDataList.Count - 1; i >= 0; i--)
        {
            if (totalExp >= levelDataList[i].requiredExp)
            {
                currentLevel = levelDataList[i].level;
                break;
            }
        }
        
        return Mathf.Min(currentLevel, maxLevel);
    }
}

[System.Serializable]
public class LandLevelData
{
    [Header("等级信息")]
    [Tooltip("地块等级")]
    public int level = 1;
    
    [Tooltip("达到此等级需要的总经验")]
    public int requiredExp = 0;
    
    [Tooltip("等级显示名称")]
    public string displayName = "初级地块";
    
    [Header("等级加成效果")]
    [Tooltip("地块等级加成（百分比，如0.05表示+5%）- 统一影响宝物和资源的高品质掉落")]
    [Range(0f, 1f)]
    public float levelBonus = 0f;
    
    public LandLevelData()
    {
        level = 1;
        requiredExp = 0;
        displayName = "初级地块";
        levelBonus = 0f;
    }
}
