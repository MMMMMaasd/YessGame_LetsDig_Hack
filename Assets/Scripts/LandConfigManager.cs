using System;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;

public class LandConfigManager : MonoBehaviour
{
    public static LandConfigManager Instance { get; private set; }
    
    [Header("配置设置")]
    public string landConfigsFolderPath = "Data/LandConfigs"; // Resources文件夹下的子文件夹
    public bool autoLoadOnStart = true;
    public bool showDebugLogs = true;
    
    [Header("当前加载的配置")]
    public List<LandConfig> loadedLandConfigs = new List<LandConfig>();
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            // 立即加载配置，不等待Start
            LoadAllLandConfigs();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        
    }


    // 🆕 从CSV加载所有地块配置（表驱动）
    public void LoadAllLandConfigs()
    {
        loadedLandConfigs.Clear();
        
        // 🆕 从ConfigManager的CSV数据加载
        if (ConfigSystem.ConfigManager.Instance == null || !ConfigSystem.ConfigManager.Instance.IsLoaded)
        {
            Debug.LogWarning("ConfigManager未初始化，等待加载...");
            return;
        }
        
        var allLandConfigs = ConfigSystem.ConfigManager.Instance.GetAllLandConfigs();
        
        if (allLandConfigs == null || allLandConfigs.Count == 0)
        {
            Debug.LogWarning("未找到任何LandConfig配置数据");
            return;
        }
        
        // 🆕 将CSV数据转换为LandConfig对象（兼容现有代码）
        foreach (var landConfigData in allLandConfigs)
        {
            LandConfig config = CreateLandConfigFromData(landConfigData);
            if (config != null)
            {
                loadedLandConfigs.Add(config);
                if (showDebugLogs)
                {
                    Debug.Log($"加载地块配置: {config.landName} (ID: {config.landID})");
                }
            }
        }
        
        if (showDebugLogs)
        {
            Debug.Log($"成功从CSV加载 {loadedLandConfigs.Count} 个地块配置");
        }
        
        // 自动更新GameConfig
        UpdateGameConfigWithLandConfigs();
    }
    
    /// <summary>
    /// 从CSV数据创建LandConfig对象
    /// </summary>
    private LandConfig CreateLandConfigFromData(ConfigSystem.LandConfigData data)
    {
        // 🆕 动态创建ScriptableObject实例（不需要.asset文件）
        LandConfig config = ScriptableObject.CreateInstance<LandConfig>();
        
        // 设置基础信息
        config.name = data.LandName;
        typeof(LandConfig).GetField("landName").SetValue(config, data.LandName);
        typeof(LandConfig).GetField("landID").SetValue(config, data.LandID);
        typeof(LandConfig).GetField("rows").SetValue(config, data.Rows);
        typeof(LandConfig).GetField("cols").SetValue(config, data.Cols);
        typeof(LandConfig).GetField("price").SetValue(config, data.Price);
        typeof(LandConfig).GetField("minObjectCount").SetValue(config, data.MinObjectCount);
        typeof(LandConfig).GetField("maxObjectCount").SetValue(config, data.MaxObjectCount);
        typeof(LandConfig).GetField("description").SetValue(config, data.Description);
        typeof(LandConfig).GetField("baseExpPerDig").SetValue(config, data.BaseExpPerDig);
        typeof(LandConfig).GetField("maxLevel").SetValue(config, data.MaxLevel);
        typeof(LandConfig).GetField("useCustomLevelConfig").SetValue(config, data.UseCustomLevelConfig);
        
        // 加载宝物掉落
        var treasureDrops = ConfigSystem.ConfigManager.Instance.GetLandTreasureDrops(data.LandID);
        var treasureDropList = new List<GameConfig.TreasureDropConfig>();
        foreach (var drop in treasureDrops)
        {
            treasureDropList.Add(new GameConfig.TreasureDropConfig
            {
                treasureID = drop.TreasureID,
                treasure = null,
                probability = drop.Probability
            });
        }
        typeof(LandConfig).GetField("treasureDrops").SetValue(config, treasureDropList);
        
        // 加载物品掉落
        var itemDrops = ConfigSystem.ConfigManager.Instance.GetLandItemDrops(data.LandID);
        var itemDropList = new List<GameConfig.ItemDropConfig>();
        foreach (var drop in itemDrops)
        {
            itemDropList.Add(new GameConfig.ItemDropConfig
            {
                itemID = drop.ItemID,
                probability = drop.Probability,
                itemName = "",
                itemRarity = ""
            });
        }
        typeof(LandConfig).GetField("itemDrops").SetValue(config, itemDropList);
        
        // 加载等级数据
        var levelData = ConfigSystem.ConfigManager.Instance.GetLandLevelData(data.LandID);
        var levelDataList = new List<LandLevelData>();
        foreach (var level in levelData)
        {
            levelDataList.Add(new LandLevelData
            {
                level = level.Level,
                requiredExp = level.RequiredExp,
                displayName = level.DisplayName,
                levelBonus = level.LevelBonus
            });
        }
        typeof(LandConfig).GetField("levelDataList").SetValue(config, levelDataList);
        
        // 🆕 加载地块单元网格（压缩格式）
        var unitGridList = ConfigSystem.ConfigManager.Instance.GetLandUnitGrid(data.LandID);
        var landUnitGridCells = new List<LandUnitGridCell>();
        
        if (unitGridList != null && unitGridList.Count > 0)
        {
            // 🆕 使用压缩格式：每个地块只有一条数据
            var gridData = unitGridList[0];
            string[,] grid = gridData.ParseGridLayout();
            
            // 遍历二维数组创建LandUnitGridCell
            for (int y = 0; y < gridData.Rows; y++)
            {
                for (int x = 0; x < gridData.Cols; x++)
                {
                    string unitID = grid[y, x];
                    int digRequired = GetDigRequiredFromUnitID(unitID);
                    
                    // 🆕 创建LandUnit并异步加载sprites
                    LandUnit landUnitInstance = CreateLandUnitFromData(unitID, digRequired);
                    
                    // 立即开始异步加载sprites（不等待完成）
                    StartLoadingLandUnitSprites(landUnitInstance, unitID);
                    
                    landUnitGridCells.Add(new LandUnitGridCell
                    {
                        x_in_land = x,
                        y_in_land = y,
                        landUnit = landUnitInstance
                    });
                }
            }
        }
        
        typeof(LandConfig).GetField("landUnitGridCells").SetValue(config, landUnitGridCells);
        
        return config;
    }
    
    /// <summary>
    /// 从UnitID创建LandUnit对象
    /// </summary>
    private LandUnit CreateLandUnitFromData(string unitID, int digRequired)
    {
        LandUnit unit = ScriptableObject.CreateInstance<LandUnit>();
        
        typeof(LandUnit).GetField("unitID").SetValue(unit, unitID);
        typeof(LandUnit).GetField("unitName").SetValue(unit, unitID);
        typeof(LandUnit).GetField("layerCount").SetValue(unit, digRequired);
        typeof(LandUnit).GetField("isDiggable").SetValue(unit, true);
        typeof(LandUnit).GetField("digCost").SetValue(unit, 1);
        
        // 初始化空的layerSprites列表（将异步加载）
        var layerSprites = new List<Sprite>();
        for (int i = 0; i < digRequired; i++)
        {
            layerSprites.Add(null);
        }
        typeof(LandUnit).GetField("layerSprites").SetValue(unit, layerSprites);
        
        return unit;
    }
    
    /// <summary>
    /// 异步加载LandUnit的layer sprites
    /// </summary>
    private void StartLoadingLandUnitSprites(LandUnit unit, string unitID)
    {
        // 从ConfigManager获取LandUnit配置
        var unitData = ConfigSystem.ConfigManager.Instance?.GetLandUnit(unitID);
        if (unitData == null)
        {
            Debug.LogWarning($"未找到UnitID={unitID}的配置数据");
            return;
        }
        
        var spritePaths = unitData.GetLayerSpritePathsArray();
        if (spritePaths == null || spritePaths.Length == 0)
        {
            Debug.LogWarning($"UnitID={unitID}没有配置sprite路径");
            return;
        }
        
        // 异步加载每一层的sprite
        for (int i = 0; i < spritePaths.Length && i < unit.layerSprites.Count; i++)
        {
            int layerIndex = i;  // 捕获索引
            string spritePath = spritePaths[i];
            
            if (string.IsNullOrEmpty(spritePath)) continue;
            
            UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(spritePath).Completed += (handle) =>
            {
                if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                {
                    if (unit != null && unit.layerSprites != null && layerIndex < unit.layerSprites.Count)
                    {
                        unit.layerSprites[layerIndex] = handle.Result;
                        Debug.Log($"✅ 加载LandUnit sprite成功: {spritePath}");
                    }
                }
                else
                {
                    Debug.LogWarning($"❌ 加载LandUnit sprite失败: {spritePath}");
                }
            };
        }
    }
    
    /// <summary>
    /// 根据UnitID确定挖掘层数（简化映射）
    /// </summary>
    private int GetDigRequiredFromUnitID(string unitID)
    {
        // 从ConfigManager获取LandUnit配置
        var unitData = ConfigSystem.ConfigManager.Instance.GetLandUnit(unitID);
        if (unitData != null)
        {
            return unitData.LayerCount;
        }
        
        // 如果没有配置，使用默认映射
        switch (unitID)
        {
            case "unit_dirt": return 1;
            case "unit_rock": return 2;
            case "unit_fire": return 3;
            case "unit_rockpink": return 4;
            case "unit_hardrock": return 5;
            case "unit_obsidian": return 6;
            default: return 1;
        }
    }
    
    // 获取ID优先级（用于排序）
    /*private int GetIDPriority(string landID)
    {
        // 可以根据ID的命名规则来设置优先级
        if (landID.StartsWith("land_D")) return 1;
        if (landID.StartsWith("land_C")) return 2;
        if (landID.StartsWith("land_B")) return 3;
        if (landID.StartsWith("land_A")) return 4;
        if (landID.StartsWith("land_S")) return 5;
        if (landID.StartsWith("land_SSS")) return 6;
        return 999; // 其他ID放在最后
    }*/
    
    // 更新GameConfig中的地块配置
    public void UpdateGameConfigWithLandConfigs()
    {
        if (GameConfigManager.Instance == null || GameConfigManager.Instance.gameConfig == null)
        {
            Debug.LogError("GameConfigManager或GameConfig未初始化，无法更新地块配置");
            return;
        }
        
        var gameConfig = GameConfigManager.Instance.gameConfig;
        
        // 清空现有的地块配置
        gameConfig.landGradeConfigs.Clear();
        
        // 添加从LandConfig加载的配置
        foreach (var landConfig in loadedLandConfigs)
        {
            // 添加详细的调试信息
            if (showDebugLogs)
            {
                Debug.Log($"检查地块配置: {landConfig.landName}");
                Debug.Log($"  配置尺寸: rows={landConfig.rows}, cols={landConfig.cols}");
                if (landConfig.landUnitGridCells != null)
                {
                    Debug.Log($"  地块单元数量: {landConfig.landUnitGridCells.Count}");
                }
                else
                {
                    Debug.Log($"  地块单元列表: null");
                }
            }
            
            if (landConfig.IsConfigValid())
            {
                var landGradeConfig = landConfig.ToLandGradeConfig();
                gameConfig.landGradeConfigs.Add(landGradeConfig);
                
                if (showDebugLogs)
                {
                    Debug.Log($"将地块配置 {landConfig.landName} 添加到GameConfig");
                }
            }
            else
            {
                var issues = landConfig.GetConfigIssues();
                Debug.LogError($"地块配置 {landConfig.landName} 验证失败:\n{string.Join("\n", issues)}");
                
                // 添加更详细的错误信息
                if (landConfig.landUnitGridCells != null)
                {
                    Debug.LogError($"  期望尺寸: rows={landConfig.rows}, cols={landConfig.cols}");
                    Debug.LogError($"  地块单元数量: {landConfig.landUnitGridCells.Count}");
                }
                else
                {
                    Debug.LogError($"  landUnitGridCells 为 null");
                }
            }
        }
        
        // 如果没有有效的配置，添加一个默认配置
        if (gameConfig.landGradeConfigs.Count == 0)
        {
            AddDefaultLandConfig(gameConfig);
            Debug.LogWarning("未找到有效的地块配置，已添加默认配置。请检查LandConfig文件设置。");
        }
        
        if (showDebugLogs)
        {
            Debug.Log($"GameConfig已更新，当前包含 {gameConfig.landGradeConfigs.Count} 个地块配置");
        }
    }
    
    
    
    // 添加默认地块配置
    private void AddDefaultLandConfig(GameConfig gameConfig)
    {
        var defaultConfig = new GameConfig.LandGradeConfig
        {
            landID = "land_D",
            landName = "默认地块",
            rows = 5,
            cols = 5,
            price = 100,
            maxObjectCount = 2,
            useCustomLayout = false
        };
        
        // 设置默认布局（所有格子都是1层）
        int[,] defaultLayout = new int[5, 5];
        for (int x = 0; x < 5; x++)
        {
            for (int y = 0; y < 5; y++)
            {
                defaultLayout[x, y] = 1;
            }
        }
        defaultConfig.SetCustomLayout(defaultLayout);
        
        gameConfig.landGradeConfigs.Add(defaultConfig);
    }
    
    // 手动刷新配置
    [ContextMenu("刷新地块配置")]
    public void RefreshLandConfigs()
    {
        LoadAllLandConfigs();
    }
    
    // 自动初始化所有未初始化的地块配置（运行时版本）
    [ContextMenu("自动初始化所有地块布局")]
    public void AutoInitializeAllLandLayouts()
    {
        int initializedCount = 0;
        
        foreach (var landConfig in loadedLandConfigs)
        {
            if (landConfig.landUnitGridCells == null || landConfig.landUnitGridCells.Count == 0)
            {
                landConfig.InitializeLandUnitLayout();
                initializedCount++;
            }
        }
        
        Debug.Log($"自动初始化了 {initializedCount} 个地块布局");
        
        // 重新验证所有配置
        UpdateGameConfigWithLandConfigs();
    }
    
    // 获取配置状态统计信息
    public string GetConfigStatusInfo()
    {
        if (loadedLandConfigs == null || loadedLandConfigs.Count == 0)
            return "没有加载的地块配置";
            
        int totalConfigs = loadedLandConfigs.Count;
        int validConfigs = 0;
        int uninitializedConfigs = 0;
        int invalidConfigs = 0;
        
        foreach (var config in loadedLandConfigs)
        {
            if (config == null) continue;
            
            if (config.landUnitGridCells == null || config.landUnitGridCells.Count == 0)
            {
                uninitializedConfigs++;
            }
            else if (config.IsConfigValid())
            {
                validConfigs++;
            }
            else
            {
                invalidConfigs++;
            }
        }
        
        return $"总配置: {totalConfigs}, 有效: {validConfigs}, 未初始化: {uninitializedConfigs}, 无效: {invalidConfigs}";
    }
    
    // 获取指定ID的地块配置
    public LandConfig GetLandConfig(string landID)
    {
        return loadedLandConfigs.FirstOrDefault(c => c.landID == landID);
    }
    

    
    // 获取所有有效的地块配置
    public List<LandConfig> GetValidLandConfigs()
    {
        return loadedLandConfigs.Where(c => c.IsConfigValid()).ToList();
    }
    
    // 检查配置完整性
    public void ValidateAllConfigs()
    {
        var invalidConfigs = new List<LandConfig>();
        
        foreach (var config in loadedLandConfigs)
        {
            if (!config.IsConfigValid())
            {
                invalidConfigs.Add(config);
            }
        }
        
        if (invalidConfigs.Count > 0)
        {
            Debug.LogError($"发现 {invalidConfigs.Count} 个无效的地块配置:");
            foreach (var config in invalidConfigs)
            {
                var issues = config.GetConfigIssues();
                Debug.LogError($"  {config.landName}:\n    {string.Join("\n    ", issues)}");
            }
        }
        else
        {
            Debug.Log("所有地块配置验证通过！");
        }
    }
}
