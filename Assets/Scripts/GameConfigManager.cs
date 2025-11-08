using System.Collections.Generic;
using UnityEngine;

public class GameConfigManager : MonoBehaviour
{
    public static GameConfigManager Instance { get; private set; }
    public GameConfig gameConfig;
    
    [Header("品阶配置")]
    [SerializeField] public RarityConfig rarityConfig;
    
    [Header("物品稀有度配置")]
    [SerializeField] public ItemRarityConfig itemRarityConfig;
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadGameConfig();
            LoadRarityConfig();
            LoadItemRarityConfig();
            Debug.Log("GameConfigManager初始化完成");
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    private void Start()
    {
        // 等待LandConfigManager初始化完成后再更新地块配置
        if (LandConfigManager.Instance != null)
        {
            // 延迟一帧确保LandConfigManager完全初始化
            StartCoroutine(UpdateLandConfigsAfterFrame());
        }
        else
        {
            Debug.LogWarning("LandConfigManager未找到，地块配置将使用默认值");
        }
    }
    
    private System.Collections.IEnumerator UpdateLandConfigsAfterFrame()
    {
        // 等待一帧确保所有管理器都已完全初始化
        yield return null;
        
        if (LandConfigManager.Instance != null)
        {
            LandConfigManager.Instance.UpdateGameConfigWithLandConfigs();
            Debug.Log("地块配置已更新到GameConfig");
        }
    }
    
    private void LoadGameConfig()
    {
        if (gameConfig == null)
        {
            gameConfig = Resources.Load<GameConfig>("Data/GameConfig");
            if (gameConfig == null)
            {
                Debug.LogWarning("GameConfig未找到，创建默认配置");
                gameConfig = CreateDefaultGameConfig();
            }
            else
            {
                Debug.Log($"GameConfig加载成功: 初始金币={gameConfig.initialGold}, 初始体力={gameConfig.initialStamina}");
            }
        }
    }
    
    private void LoadRarityConfig()
    {
        // 如果没有在Inspector中设置配置，尝试从Resources加载
        if (rarityConfig == null)
        {
            rarityConfig = Resources.Load<RarityConfig>("Data/RarityConfig");
            if (rarityConfig == null)
            {
                Debug.LogError("GameConfigManager: 无法找到RarityConfig资产！请确保在Resources/Data/目录下有RarityConfig.asset文件");
            }
            else
            {
                Debug.Log("RarityConfig加载成功");
            }
        }
        
        // 验证配置完整性
        if (rarityConfig != null && !rarityConfig.ValidateConfigs())
        {
            Debug.LogWarning("GameConfigManager: 品阶配置不完整，请检查RarityConfig资产");
        }
    }
    
    private void LoadItemRarityConfig()
    {
        // 如果没有在Inspector中设置配置，尝试从Resources加载
        if (itemRarityConfig == null)
        {
            itemRarityConfig = Resources.Load<ItemRarityConfig>("Data/ItemRarityConfig");
            if (itemRarityConfig == null)
            {
                Debug.LogError("GameConfigManager: 无法找到ItemRarityConfig资产！请确保在Resources/Data/目录下有ItemRarityConfig.asset文件");
            }
            else
            {
                Debug.Log("ItemRarityConfig加载成功");
            }
        }
    }
    
    private GameConfig CreateDefaultGameConfig()
    {
        var config = ScriptableObject.CreateInstance<GameConfig>();
        
        // 设置默认的地块配置
        // 注意：这里只是创建基础配置，具体的宝物抽取配置需要在Inspector中手动设置
        config.landGradeConfigs.Add(new GameConfig.LandGradeConfig
        {
            landID = "land_D",
            rows = 5,
            cols = 5,
            price = 100,
            minObjectCount = 1,
            maxObjectCount = 2
        });
        
        config.landGradeConfigs.Add(new GameConfig.LandGradeConfig
        {
            landID = "land_C",
            rows = 6,
            cols = 6,
            price = 200,
            minObjectCount = 1,
            maxObjectCount = 2
        });
        
        config.landGradeConfigs.Add(new GameConfig.LandGradeConfig
        {
            landID = "land_B",
            rows = 7,
            cols = 7,
            price = 500,
            minObjectCount = 2,
            maxObjectCount = 3
        });
        
        config.landGradeConfigs.Add(new GameConfig.LandGradeConfig
        {
            landID = "land_A",
            rows = 8,
            cols = 8,
            price = 1000,
            minObjectCount = 2,
            maxObjectCount = 4
        });
        
        config.landGradeConfigs.Add(new GameConfig.LandGradeConfig
        {
            landID = "land_S",
            rows = 9,
            cols = 9,
            price = 2000,
            minObjectCount = 3,
            maxObjectCount = 5
        });
        
        config.landGradeConfigs.Add(new GameConfig.LandGradeConfig
        {
            landID = "land_SSS",
            rows = 10,
            cols = 10,
            price = 5000,
            minObjectCount = 3,
            maxObjectCount = 5
        });
        
        return config;
    }
    
    // 应用配置到DigManager
    public void ApplyConfigToDigManager()
    {
        if (DigManager.Instance != null && gameConfig != null)
        {
            // 更新DigManager中的被动收入间隔
            var digManager = DigManager.Instance;
            // 这里需要修改DigManager来支持动态配置
        }
    }
    
    // 获取地块价格
    public int GetLandPrice(string landID)
    {
        var config = gameConfig.GetLandGradeConfig(landID);
        return config?.price ?? 100;
    }
    

    
    // 获取地块宝物抽取配置
    public List<GameConfig.TreasureDropConfig> GetLandTreasureDrops(string landID)
    {
        var config = gameConfig.GetLandGradeConfig(landID);
        if (config != null && config.treasureDrops != null)
        {
            // 确保所有宝物配置都已解析（表驱动）
            foreach (var drop in config.treasureDrops)
            {
                if (drop.treasure == null && !string.IsNullOrEmpty(drop.treasureID))
                {
                    drop.ResolveTreasure();
                }
            }
            return config.treasureDrops;
        }
        return new List<GameConfig.TreasureDropConfig>(); // 返回空列表
    }
    

    
    // 获取地块尺寸
    public (int rows, int cols) GetLandSize(string landID)
    {
        var config = gameConfig.GetLandGradeConfig(landID);
        if (config != null)
        {
            return (config.rows, config.cols);
        }
        return (8, 8); // 默认8x8
    }
    

    
    // 获取锄头格子解锁价格
    public int GetPickaxeSlotUnlockPrice()
    {
        return gameConfig?.pickaxeSlotUnlockPrice ?? 500;
    }
    
    // 获取财神爷价格
    public (int singlePrice, int tenPrice) GetWorshipPrices()
    {
        if (gameConfig != null)
        {
            return (gameConfig.worshipSinglePrice, gameConfig.worshipTenPrice);
        }
        return (100, 900);
    }
    
    // =====================
    // 品阶管理相关方法
    // =====================
    
    /// <summary>
    /// 根据品阶获取背景标签图片
    /// </summary>
    public Sprite GetRarityBackgroundTag(TreasureRarity rarity)
    {
        if (rarityConfig == null)
        {
            Debug.LogError("GameConfigManager: 品阶配置为空，无法获取背景标签");
            return null;
        }
        
        var config = rarityConfig.GetRarityConfig(rarity);
        return config.backgroundTag;
    }
    
    /// <summary>
    /// 根据品阶获取颜色
    /// </summary>
    public Color GetRarityColor(TreasureRarity rarity)
    {
        if (rarityConfig == null)
        {
            Debug.LogError("GameConfigManager: 品阶配置为空，无法获取颜色");
            return Color.white;
        }
        
        var config = rarityConfig.GetRarityConfig(rarity);
        // Debug.Log($"[GameConfigManager] 获取稀有度颜色: {rarity} -> 配置稀有度: {config.rarity} -> 颜色: {config.color}");
        return config.color;
    }
    
    /// <summary>
    /// 获取完整的品阶配置数据
    /// </summary>
    public RarityDisplayData GetRarityDisplayData(TreasureRarity rarity)
    {
        if (rarityConfig == null)
        {
            Debug.LogError("GameConfigManager: 品阶配置为空，无法获取品阶数据");
            return new RarityDisplayData(rarity);
        }
        
        return rarityConfig.GetRarityConfig(rarity);
    }
    
    /// <summary>
    /// 检查品阶配置是否正确初始化
    /// </summary>
    public bool IsRarityConfigInitialized()
    {
        return rarityConfig != null;
    }
    
    /// <summary>
    /// 在运行时重新加载品阶配置 (用于开发调试)
    /// </summary>
    [ContextMenu("重新加载品阶配置")]
    public void ReloadRarityConfig()
    {
        rarityConfig = Resources.Load<RarityConfig>("Data/RarityConfig");
        if (rarityConfig != null)
        {
            Debug.Log("GameConfigManager: 品阶配置重新加载成功");
            if (!rarityConfig.ValidateConfigs())
            {
                Debug.LogWarning("GameConfigManager: 重新加载的品阶配置不完整");
            }
        }
        else
        {
            Debug.LogError("GameConfigManager: 品阶配置重新加载失败");
        }
    }
    
    // =====================
    // 物品稀有度管理相关方法
    // =====================
    
    /// <summary>
    /// 根据物品稀有度获取背景颜色
    /// </summary>
    public Color GetItemRarityColor(ItemSystem.ItemRarity rarity)
    {
        if (itemRarityConfig == null)
        {
            Debug.LogError("GameConfigManager: 物品稀有度配置为空，无法获取颜色，使用硬编码颜色");
            // 使用硬编码颜色作为回退
            return rarity switch
            {
                ItemSystem.ItemRarity.Common => Color.white,
                ItemSystem.ItemRarity.Rare => new Color(0.38f, 0.64f, 1f, 1f),
                ItemSystem.ItemRarity.Epic => new Color(0.5f, 0.3f, 1f, 1f),
                ItemSystem.ItemRarity.Legendary => new Color(1f, 0.87f, 0.14f, 1f),
                ItemSystem.ItemRarity.Mythic => new Color(1f, 0.35f, 0.35f, 1f),
                _ => Color.white
            };
        }
        
        Color color = itemRarityConfig.GetRarityColor(rarity);
        // Debug.Log($"[GameConfigManager] 获取物品稀有度颜色: {rarity} -> 颜色: {color}");
        return color;
    }
    
    /// <summary>
    /// 根据物品稀有度获取显示名称
    /// </summary>
    public string GetItemRarityDisplayName(ItemSystem.ItemRarity rarity)
    {
        if (itemRarityConfig == null)
        {
            Debug.LogError("GameConfigManager: 物品稀有度配置为空，无法获取显示名称");
            return rarity.ToString();
        }
        
        return itemRarityConfig.GetRarityDisplayName(rarity);
    }
    
    /// <summary>
    /// 获取完整的物品稀有度配置数据
    /// </summary>
    public ItemRarityDisplayData GetItemRarityDisplayData(ItemSystem.ItemRarity rarity)
    {
        if (itemRarityConfig == null)
        {
            Debug.LogError("GameConfigManager: 物品稀有度配置为空，无法获取配置数据");
            return new ItemRarityDisplayData(rarity);
        }
        
        return itemRarityConfig.GetRarityConfig(rarity);
    }
    
    /// <summary>
    /// 检查物品稀有度配置是否正确初始化
    /// </summary>
    public bool IsItemRarityConfigInitialized()
    {
        return itemRarityConfig != null;
    }
    
    /// <summary>
    /// 在运行时重新加载物品稀有度配置 (用于开发调试)
    /// </summary>
    [ContextMenu("重新加载物品稀有度配置")]
    public void ReloadItemRarityConfig()
    {
        itemRarityConfig = Resources.Load<ItemRarityConfig>("Data/ItemRarityConfig");
        if (itemRarityConfig != null)
        {
            Debug.Log("GameConfigManager: 物品稀有度配置重新加载成功");
        }
        else
        {
            Debug.LogError("GameConfigManager: 无法重新加载物品稀有度配置");
        }
    }
} 