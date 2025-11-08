using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[CreateAssetMenu(fileName = "TreasureDatabase", menuName = "Game/TreasureDatabase")]
public class TreasureDatabase : ScriptableObject
{
    public List<Treasure> AllTreasures;
    
    // 单例实例
    public static TreasureDatabase Instance { get; private set; }

    private void OnEnable()
    {
        Instance = this;
        CheckAllTreasureValidation();
        
        // 初始化宝物适配器
        if (Application.isPlaying)
        {
            TreasureAdapter.Initialize();
        }
    }
    
    // 开始时检查所有宝物是否都正确设置（有没有漏填的配置）
    private void CheckAllTreasureValidation()
    {
        if (AllTreasures != null && AllTreasures.Count > 0)
        {
            // 检查
            foreach (var treasureInstance in AllTreasures)
            {
                if (treasureInstance.Treasure_ID == "")
                {
                    Debug.LogError("TreasureDatabase：有Treasure实例ID未设置");
                }
            }
        }
        else
        {
            Debug.LogError("TreasureDatabase：AllTreasure列表丢失，或者列表中没有实例。");
        }
    }
    
    // 通过ID查找宝物 - 现在使用表驱动系统
    public Treasure GetTreasureByID(string treasureID)
    {
        // 完全使用表驱动系统
        return TreasureAdapter.GetTreasureByID(treasureID);
    }
    
    // 获取所有宝物的ID列表（用于Inspector下拉选择）
    public string[] GetAllTreasureIDs()
    {
        // 优先使用新的表驱动系统
        if (TreasureAdapter.IsInitialized)
        {
            return TreasureAdapter.GetAllTreasureIDs();
        }
        
        // 回退到旧的ScriptableObject系统
        if (AllTreasures != null)
        {
            string[] ids = new string[AllTreasures.Count];
            for (int i = 0; i < AllTreasures.Count; i++)
            {
                ids[i] = AllTreasures[i].Treasure_ID;
            }
            return ids;
        }
        return new string[0];
    }
    
    // 获取地块宝物抽取配置的静态方法
    public static List<GameConfig.TreasureDropConfig> GetLandTreasureDrops(string landID)
    {
        // 从GameConfigManager获取配置
        if (GameConfigManager.Instance != null)
        {
            return GameConfigManager.Instance.GetLandTreasureDrops(landID);
        }
        
        return new List<GameConfig.TreasureDropConfig>(); // 返回空列表
    }
    
    // 获取地块概率的静态方法（兼容性方法）
    [System.Obsolete("使用GetLandTreasureDrops替代")]
    public static (float common, float rare, float epic, float legendary) GetLandProbabilities(string landID)
    {
        Debug.LogWarning("GetLandProbabilities已废弃，请使用GetLandTreasureDrops");
        return (0f, 0f, 0f, 0f);
    }
    
    // 获取地块配置的静态方法
    public static GameConfig.LandGradeConfig GetLandConfig(string landID)
    {
        // 从GameConfigManager获取配置
        if (GameConfigManager.Instance != null)
        {
            return GameConfigManager.Instance.gameConfig?.GetLandGradeConfig(landID);
        }
        
        return null;
    }

    // 根据地块ID获取随机宝物实例
    // 2025-8-17：暂时弃用，现在采用BoardSpawner中的GenerateTreasuresFromConfig()方法，这是最新的从地块宝物配置List中抽取（含幸运值）的方法
    public TreasureInstance GetRandomTreasureInstance(string landID, int[,] gridLayout, HashSet<Vector2Int> occupied = null)
    {
        // 获取该地块的宝物抽取配置
        var treasureDrops = GetLandTreasureDrops(landID);
        
        if (treasureDrops == null || treasureDrops.Count == 0)
        {
            Debug.LogWarning($"地块{landID}没有配置宝物抽取列表");
            return null;
        }
        
        /*// 确保所有Treasure实例都已解析
        foreach (var drop in treasureDrops)
        {
            if (drop.treasure == null && !string.IsNullOrEmpty(drop.treasure.Treasure_ID))
            {
                drop.ResolveTreasure();
            }
        }*/
        
        // 获取地块配置
        var landConfig = GetLandConfig(landID);
        if (landConfig == null)
        {
            Debug.LogWarning($"未找到地块{landID}的配置");
            return null;
        }
        
        // 应用幸运值和黄道吉日加成
        var adjustedDrops = treasureDrops.ToList();
        
        // 应用幸运值加成
        if (LuckValueManager.Instance != null)
        {
            adjustedDrops = LuckValueManager.Instance.ApplyLuckBonusToTreasures(landConfig);
        }
        
        // 应用黄道吉日加成
        if (AuspiciousDayManager.Instance != null)
        {
            adjustedDrops = AuspiciousDayManager.Instance.ApplySmartProbabilityModifier(landConfig, adjustedDrops);
        }
        
        // 计算总概率
        float totalProbability = adjustedDrops.Sum(d => d.probability);
        
        if (totalProbability <= 0f)
        {
            Debug.LogWarning($"地块{landID}的宝物抽取概率总和为0");
            return null;
        }
        
        // 概率重新平衡
        for (int i = 0; i < adjustedDrops.Count; i++)
        {
            adjustedDrops[i].probability /= totalProbability;
        }
        
        // 随机选择宝物
        float rand = Random.value;
        float cumulativeProb = 0f;
        Treasure selectedTreasure = null;
        
        foreach (var drop in adjustedDrops)
        {
            cumulativeProb += drop.probability;
            if (rand <= cumulativeProb)
            {
                selectedTreasure = drop.treasure;
                break;
            }
        }
        
        if (selectedTreasure == null)
        {
            // 如果随机选择失败，选择最后一个
            selectedTreasure = adjustedDrops[adjustedDrops.Count - 1].treasure;
        }
        
        Debug.Log($"地块{landID}抽取宝物: {selectedTreasure.treasureName} (品级: {selectedTreasure.Rarity})");
        
        // 🔧 修复：创建宝物实例并设置位置，使用TreasureID
        var treasureInstance = new TreasureInstance
        {
            TreasureID = selectedTreasure.Treasure_ID,
            IsInLand = true,
            IsInInventory = false,
            Level = 1,  // 确保新宝物是1级
            Exp = 0     // 确保新宝物是0经验
        };
        
        // 为宝物分配位置（简化版本，直接随机选择位置）
        if (gridLayout != null)
        {
            int cols = gridLayout.GetLength(0);
            int rows = gridLayout.GetLength(1);
            
            // 随机选择位置
            List<Vector2Int> availablePositions = new List<Vector2Int>();
            for (int x = 0; x < cols; x++)
            {
                for (int y = 0; y < rows; y++)
                {
                    var pos = new Vector2Int(x, y);
                    if (occupied == null || !occupied.Contains(pos))
                    {
                        availablePositions.Add(pos);
                    }
                }
            }
            
            if (availablePositions.Count > 0)
            {
                int randomIndex = Random.Range(0, availablePositions.Count);
                var selectedPos = availablePositions[randomIndex];
                
                // 设置宝物的绝对形状（简化版本，假设宝物只占一个格子）
                treasureInstance.AbsoluteShape = new List<Vector2Int> { selectedPos };
                treasureInstance.IsInLand = true;
                treasureInstance.IsInInventory = false;
                
                Debug.Log($"宝物{selectedTreasure.treasureName}放置在位置: ({selectedPos.x}, {selectedPos.y})");
            }
        }
        
        return treasureInstance;
    }
    
    // 根据宝物品级获取幸运值加成倍数
    private float GetRarityLuckMultiplier(TreasureRarity rarity)
    {
        switch (rarity)
        {
            case TreasureRarity.凡品: return 0.5f;   // 凡品宝物幸运值加成较少
            case TreasureRarity.下品: return 0.7f;
            case TreasureRarity.中品: return 1.0f;   // 中品宝物标准幸运值加成
            case TreasureRarity.上品: return 1.3f;
            case TreasureRarity.极品: return 1.6f;
            case TreasureRarity.仙品: return 2.0f;   // 仙品宝物幸运值加成翻倍
            case TreasureRarity.完美: return 2.5f;
            case TreasureRarity.先天: return 3.0f;   // 先天宝物幸运值加成三倍
            case TreasureRarity.至宝: return 4.0f;   // 至宝幸运值加成四倍
            default: return 1.0f;
        }
    }
} 