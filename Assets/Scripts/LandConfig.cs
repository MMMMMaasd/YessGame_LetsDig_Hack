using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "New Land", menuName = "Game/Land Config")]
public class LandConfig : ScriptableObject
{
    [Header("基础信息")]
    public string landName = "新地块";
    public string landID = "land_001"; // 地块唯一标识符
    public Sprite landIcon;
    public Sprite landBackground;
    
    [Header("网格配置")]
    public int rows = 5;
    public int cols = 5;
    
    [Header("地块单元布局")]
    [Tooltip("地块单元网格信息，包含坐标和单元引用")]
    public List<LandUnitGridCell> landUnitGridCells = new List<LandUnitGridCell>();
    
    [Header("💰 价格配置")]
    [Tooltip("购买货币类型：Gold(金币) 或 LandDeed(地契)")]
    public GameConfig.CurrencyType currencyType = GameConfig.CurrencyType.Gold;
    
    [Tooltip("价格：购买此地块需要的货币数量")]
    public int price = 100;
    
    [Space(10)]
    [Header("🎲 对象配置")]
    [Tooltip("每次挖掘的最少对象数量（宝物+物品）")]
    public int minObjectCount = 1;
    [Tooltip("每次挖掘的最多对象数量（宝物+物品）")]
    public int maxObjectCount = 2;
    
    [Header("宝物抽取配置List")]
    public List<GameConfig.TreasureDropConfig> treasureDrops = new List<GameConfig.TreasureDropConfig>();
    
    [Header("物品掉落配置List")]
    public List<GameConfig.ItemDropConfig> itemDrops = new List<GameConfig.ItemDropConfig>();
    
    [Header("📝 描述信息")]
    [TextArea(3, 5)]
    public string description = "地块描述";
    
    [Header("🎯 地块等级经验配置")]
    [Tooltip("是否使用自定义等级经验配置（如果不勾选，将使用全局默认配置）")]
    public bool useCustomLevelConfig = false;
    
    [Tooltip("每次挖掘获得的基础经验值")]
    public int baseExpPerDig = 1;
    
    [Tooltip("地块最大等级")]
    public int maxLevel = 10;
    
    [Tooltip("地块等级数据列表")]
    public List<LandLevelData> levelDataList = new List<LandLevelData>();
    
    
    // 验证配置完整性
    public bool IsConfigValid()
    {
        if (string.IsNullOrEmpty(landName))
            return false;
        
        if (rows <= 0 || cols <= 0)
            return false;
            
        if (price < 0)
            return false;
            
        if (maxObjectCount < 0 || minObjectCount < 0 || minObjectCount > maxObjectCount)
            return false;
            
        // 检查地块单元网格数据的有效性
        if (landUnitGridCells != null)
        {
            foreach (var cell in landUnitGridCells)
            {
                if (cell.x_in_land < 0 || cell.x_in_land >= cols || 
                    cell.y_in_land < 0 || cell.y_in_land >= rows)
                    return false;
            }
        }
            
        return true;
    }
    
    // 获取配置问题列表
    public List<string> GetConfigIssues()
    {
        var issues = new List<string>();
        
        if (string.IsNullOrEmpty(landName))
            issues.Add("地块名称未设置");
            
        if (rows <= 0 || cols <= 0)
            issues.Add("网格尺寸无效");
            
        if (price < 0)
            issues.Add("价格不能为负数");
            
        if (maxObjectCount < 0)
            issues.Add("最大对象数量不能为负数");
            
        if (landUnitGridCells == null)
        {
            issues.Add("地块单元网格列表未初始化");
        }
        else
        {
            // 检查坐标是否超出范围
            foreach (var cell in landUnitGridCells)
            {
                if (cell.x_in_land < 0 || cell.x_in_land >= cols || 
                    cell.y_in_land < 0 || cell.y_in_land >= rows)
                {
                    issues.Add($"地块单元坐标超出范围: ({cell.x_in_land}, {cell.y_in_land})");
                }
            }
        }
            
        if (landIcon == null)
            issues.Add("地块图标未设置");
            
        // 初始化宝物概率统计
        int validTreasures = 0;
        float totalProbability = 0f;
        
        if (treasureDrops == null || treasureDrops.Count == 0)
        {
            issues.Add("未配置宝物抽取列表");
        }
        else
        {
            // 检查宝物配置的有效性（表驱动）
            foreach (var drop in treasureDrops)
            {
                if (!string.IsNullOrEmpty(drop.treasureID))
                {
                    validTreasures++;
                    totalProbability += drop.probability;
                }
                else
                {
                    issues.Add("存在空的宝物ID");
                }
                
                // 检查概率范围
                if (drop.probability < 0f || drop.probability > 1f)
                {
                    issues.Add($"宝物概率超出范围: {drop.probability}");
                }
            }
            
            if (validTreasures == 0)
            {
                issues.Add("没有有效的宝物配置");
            }
        }
        
        // 检查物品掉落配置
        float totalItemProbability = 0f;
        int validItems = 0;
        
        if (itemDrops != null && itemDrops.Count > 0)
        {
            foreach (var drop in itemDrops)
            {
                if (drop.itemID > 0)
                {
                    validItems++;
                    totalItemProbability += drop.probability;
                }
                else
                {
                    issues.Add("存在无效的物品ID (0)");
                }
                
                // 检查概率范围
                if (drop.probability < 0f || drop.probability > 1f)
                {
                    issues.Add($"物品掉落概率超出范围: {drop.probability} (物品ID: {drop.itemID})");
                }
            }
            
            if (validItems == 0)
            {
                issues.Add("配置了物品掉落但没有有效的物品");
            }
        }
        
        // 🔥 关键修改：检查宝物+物品总概率
        float combinedTotalProbability = totalProbability + totalItemProbability;
        
        if (combinedTotalProbability > 1.01f) // 允许1%的误差
        {
            string warningMsg = $"⚠️ 宝物+物品总概率过高: {combinedTotalProbability:P1}";
            warningMsg += $"\n  └ 宝物概率: {totalProbability:P1}";
            warningMsg += $"\n  └ 物品概率: {totalItemProbability:P1}";
            warningMsg += $"\n  └ 建议总计不超过100%，当前超出: {(combinedTotalProbability - 1f):P1}";
            issues.Add(warningMsg);
        }
        else if (combinedTotalProbability > 0)
        {
            // 当概率正常时，也可以在调试时显示概率分布信息
//Debug.Log($"[LandConfig] 概率分布正常 - 宝物:{totalProbability:P1} + 物品:{totalItemProbability:P1} = 总计:{combinedTotalProbability:P1}");
        }
        
        // 额外的建议性检查
        if (combinedTotalProbability < 0.1f && (treasureDrops?.Count > 0 || itemDrops?.Count > 0))
        {
            issues.Add($"💡 提示: 当前总概率较低 ({combinedTotalProbability:P1})，玩家可能很难获得奖励");
        }
            
        return issues;
    }
    
    // 转换为GameConfig.LandGradeConfig
    public GameConfig.LandGradeConfig ToLandGradeConfig()
    {
        var config = new GameConfig.LandGradeConfig
        {
            landID = landID,
            landName = landName,
            rows = rows,
            cols = cols,
            price = price,
            currencyType = currencyType, // 🆕 转换货币类型
            // 🆕 统一对象池配置
            minObjectCount = minObjectCount,
            maxObjectCount = maxObjectCount,
            landIcon = landIcon,
            landBackground = landBackground,
            treasureDrops = new List<GameConfig.TreasureDropConfig>(),
            itemDrops = new List<GameConfig.ItemDropConfig>()
        };
        
        // 复制宝物配置并确保运行时解析
        foreach (var drop in treasureDrops)
        {
            var newDrop = new GameConfig.TreasureDropConfig
            {
                treasureID = drop.treasureID,
                probability = drop.probability
            };
            // 运行时会自动调用ResolveTreasure()
            config.treasureDrops.Add(newDrop);
        }
        
        // 复制物品掉落配置
        if (itemDrops != null)
        {
            foreach (var drop in itemDrops)
            {
                var newDrop = new GameConfig.ItemDropConfig(drop.itemID, drop.probability);
                // 运行时会自动调用ResolveItemInfo()
                config.itemDrops.Add(newDrop);
            }
        }
        
        // 处理地块单元布局
        if (landUnitGridCells != null && landUnitGridCells.Count > 0)
        {
            // 转换为二维数组格式 - 注意：GameConfig期望的是[cols, rows]格式
            LandUnit[,] landUnitArray = new LandUnit[cols, rows];
            
            // 初始化为null
            for (int x = 0; x < cols; x++)
            {
                for (int y = 0; y < rows; y++)
                {
                    landUnitArray[x, y] = null;
                }
            }
            
            // 填充LandUnit数据
            foreach (var cell in landUnitGridCells)
            {
                if (cell.x_in_land >= 0 && cell.x_in_land < cols && 
                    cell.y_in_land >= 0 && cell.y_in_land < rows && 
                    cell.landUnit != null)
                {
                    landUnitArray[cell.x_in_land, cell.y_in_land] = cell.landUnit;
                }
            }
            
            // 设置地块单元布局
            config.SetLandUnitLayout(landUnitArray);
            
            // 同时设置层数布局（用于兼容性）- 保持相同的坐标系统
            int[,] layerLayout = new int[cols, rows];
            for (int x = 0; x < cols; x++)
            {
                for (int y = 0; y < rows; y++)
                {
                    if (landUnitArray[x, y] != null)
                    {
                        layerLayout[x, y] = landUnitArray[x, y].layerCount; // 修复：保持一致的坐标系统
                    }
                    else
                    {
                        layerLayout[x, y] = 0; // 空位置
                    }
                }
            }
            config.SetCustomLayout(layerLayout);
            config.useCustomLayout = true;
            
            // 调试信息：验证转换是否正确
            Debug.Log($"地块配置转换 {landName}: {rows}行x{cols}列，地块单元数量: {landUnitGridCells.Count}");
            Debug.Log($"转换后的LandUnitArray尺寸: [{landUnitArray.GetLength(0)}, {landUnitArray.GetLength(1)}]");
            Debug.Log($"转换后的LayerLayout尺寸: [{layerLayout.GetLength(0)}, {layerLayout.GetLength(1)}]");
        }
        else
        {
            // landUnitGridCells为空时，使用默认布局（所有格子都是1层）
            Debug.LogWarning($"地块配置 {landName} 的landUnitGridCells为空，使用默认1层布局");
            
            int[,] defaultLayout = new int[cols, rows];
            for (int x = 0; x < cols; x++)
            {
                for (int y = 0; y < rows; y++)
                {
                    defaultLayout[x, y] = 1;
                }
            }
            config.SetCustomLayout(defaultLayout);
            config.useCustomLayout = true;
        }
        
        return config;
    }
    
    // 初始化地块单元布局
    public void InitializeLandUnitLayout()
    {
        if (rows <= 0 || cols <= 0)
            return;
            
        if (landUnitGridCells == null)
        {
            landUnitGridCells = new List<LandUnitGridCell>();
        }
        
        // 清理超出范围的数据
        landUnitGridCells.RemoveAll(cell => 
            cell.x_in_land < 0 || cell.x_in_land >= cols || 
            cell.y_in_land < 0 || cell.y_in_land >= rows);
        
        Debug.Log($"地块 {landName} 的布局已初始化: [{cols}, {rows}]，包含 {landUnitGridCells.Count} 个地块单元");
    }
    
    // 获取指定坐标的LandUnit
    public LandUnit GetLandUnitAt(int x, int y)
    {
        if (landUnitGridCells == null) return null;
        
        foreach (var cell in landUnitGridCells)
        {
            if (cell.x_in_land == x && cell.y_in_land == y)
                return cell.landUnit;
        }
        return null;
    }
    
    // 设置指定坐标的LandUnit
    public void SetLandUnitAt(int x, int y, LandUnit landUnit)
    {
        if (landUnitGridCells == null)
            landUnitGridCells = new List<LandUnitGridCell>();
        
        // 查找现有的cell
        for (int i = 0; i < landUnitGridCells.Count; i++)
        {
            if (landUnitGridCells[i].x_in_land == x && landUnitGridCells[i].y_in_land == y)
            {
                if (landUnit == null)
                {
                    // 移除空的LandUnit
                    landUnitGridCells.RemoveAt(i);
                }
                else
                {
                    // 更新现有的LandUnit
                    landUnitGridCells[i].landUnit = landUnit;
                }
                return;
            }
        }
        
        // 如果没有找到现有cell且landUnit不为null，添加新的
        if (landUnit != null)
        {
            landUnitGridCells.Add(new LandUnitGridCell
            {
                x_in_land = x,
                y_in_land = y,
                landUnit = landUnit
            });
        }
    }
    
    // 清空所有地块单元
    public void ClearAllLandUnits()
    {
        if (landUnitGridCells != null)
        {
            landUnitGridCells.Clear();
        }
    }
    
    /// <summary>
    /// 获取指定等级的数据
    /// </summary>
    public LandLevelData GetLevelData(int level)
    {
        if (!useCustomLevelConfig || levelDataList == null || levelDataList.Count == 0)
            return null;
            
        foreach (var data in levelDataList)
        {
            if (data.level == level)
                return data;
        }
        
        return null;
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
        if (!useCustomLevelConfig || levelDataList == null || levelDataList.Count == 0)
            return 1;
            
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
    
    /// <summary>
    /// 初始化默认等级配置
    /// </summary>
    public void InitializeDefaultLevelConfig()
    {
        if (levelDataList == null)
            levelDataList = new List<LandLevelData>();
            
        levelDataList.Clear();
        
        for (int i = 1; i <= maxLevel; i++)
        {
            var levelData = new LandLevelData();
            levelData.level = i;
            levelData.requiredExp = (i - 1) * (i - 1) * 50; // 二次增长：0, 50, 200, 450, 800...
            levelData.displayName = $"{i}级地块";
            levelData.levelBonus = (i - 1) * 0.01f; // 每级+1%统一加成
            
            levelDataList.Add(levelData);
        }
        
        Debug.Log($"[LandConfig] 为地块 {landName} 初始化了默认等级配置，共 {levelDataList.Count} 级");
    }
    
    /// <summary>
    /// 创建一个临时的LandLevelConfig用于兼容现有系统
    /// </summary>
    public LandLevelConfig CreateTempLandLevelConfig()
    {
        var tempConfig = ScriptableObject.CreateInstance<LandLevelConfig>();
        tempConfig.baseExpPerDig = this.baseExpPerDig;
        tempConfig.maxLevel = this.maxLevel;
        
        if (useCustomLevelConfig && levelDataList != null && levelDataList.Count > 0)
        {
            tempConfig.levelDataList = new List<LandLevelData>(levelDataList);
        }
        else
        {
            // 使用默认配置
            tempConfig.levelDataList = new List<LandLevelData>();
            for (int i = 1; i <= maxLevel; i++)
            {
                var levelData = new LandLevelData();
                levelData.level = i;
                levelData.requiredExp = (i - 1) * (i - 1) * 50;
                levelData.displayName = $"{i}级地块";
                levelData.levelBonus = (i - 1) * 0.01f; // 每级+1%统一加成
                
                tempConfig.levelDataList.Add(levelData);
            }
        }
        
        return tempConfig;
    }
}
