using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 基于指数函数的概率调整系统
/// 数学模型：c_i = exp(r_i * b * β), P_i = (w_i * c_i) / Σ(w_j * c_j)
/// </summary>
public static class ExponentialProbabilitySystem
{
    [System.Serializable]
    public class ProbabilityParameters
    {
        [Header("模型参数")]
        [Tooltip("调节系数 (β) - 控制变化强度")]
        public float beta = 1.0f;
        
        [Header("宝物稀有度映射")]
        [Tooltip("宝物稀有度到系数的映射 r_i")]
        public Dictionary<string, int> treasureRarityCoefficients = new Dictionary<string, int>();
        
        [Header("物品稀有度映射")]
        [Tooltip("物品稀有度到系数的映射 r_i")]
        public Dictionary<string, int> itemRarityCoefficients = new Dictionary<string, int>();
    }
    
    /// <summary>
    /// 应用指数概率调整模型（完全表驱动）
    /// </summary>
    /// <param name="treasureDrops">宝物掉落配置</param>
    /// <param name="itemDrops">物品掉落配置</param>
    /// <param name="totalBonus">总概率加成 (b)</param>
    /// <returns>调整后的概率配置</returns>
    public static (List<GameConfig.TreasureDropConfig> treasures, List<GameConfig.ItemDropConfig> items) 
        ApplyExponentialModel(
            List<GameConfig.TreasureDropConfig> treasureDrops,
            List<GameConfig.ItemDropConfig> itemDrops,
            float totalBonus)
    {
        // 从表驱动配置加载参数
        ProbabilityParameters parameters = LoadParametersFromTable();
        if (parameters.beta > 0)
        {
            // 从配置表加载成功
        }
        else
        {
            // 使用默认配置
            parameters = GetDefaultParameters();
            // Debug.Log($"[ExponentialProbabilitySystem] 配置表加载失败，使用默认配置: β={parameters.beta}");
        }
        
        // // Debug.Log($"[ExponentialProbabilitySystem] 应用指数模型 - 总加成: {totalBonus:F3}, β: {parameters.beta:F3}");
        
        // 创建调整后的配置列表
        var adjustedTreasures = new List<GameConfig.TreasureDropConfig>();
        var adjustedItems = new List<GameConfig.ItemDropConfig>();
        
        // 计算调整后的权重
        float totalWeight = 0f;
        
        // 处理宝物
        foreach (var treasure in treasureDrops)
        {
            var adjustedTreasure = new GameConfig.TreasureDropConfig();
            adjustedTreasure.treasureID = treasure.treasureID;
            adjustedTreasure.treasure = treasure.treasure;
            
            // 获取宝物稀有度
            string treasureRarity = GetTreasureRarity(treasure);
            float coefficient = CalculateTreasureCoefficient(treasureRarity, totalBonus, parameters);
            adjustedTreasure.probability = treasure.probability * coefficient;
            totalWeight += adjustedTreasure.probability;
            adjustedTreasures.Add(adjustedTreasure);
            
            string treasureName = GetTreasureName(treasure);
            // Debug.Log($"[ExponentialProbabilitySystem] 宝物 {treasureName} ({treasureRarity}): {treasure.probability:F3} → {adjustedTreasure.probability:F3} (系数: {coefficient:F3})");
        }
        
        // 处理物品
        foreach (var item in itemDrops)
        {
            var adjustedItem = new GameConfig.ItemDropConfig(item.itemID, item.probability);
            string itemRarity = GetItemRarity(item.itemID);
            float coefficient = CalculateItemCoefficient(itemRarity, totalBonus, parameters);
            adjustedItem.probability = item.probability * coefficient;
            totalWeight += adjustedItem.probability;
            adjustedItems.Add(adjustedItem);
            
            // Debug.Log($"[ExponentialProbabilitySystem] 物品 {item.itemName} ({itemRarity}): {item.probability:F3} → {adjustedItem.probability:F3} (系数: {coefficient:F3})");
        }
        
        // 归一化概率
        if (totalWeight > 0)
        {
            foreach (var treasure in adjustedTreasures)
            {
                treasure.probability = treasure.probability / totalWeight;
            }
            
            foreach (var item in adjustedItems)
            {
                item.probability = item.probability / totalWeight;
            }
        }
        
        // 验证总概率
        float finalSum = adjustedTreasures.Sum(t => t.probability) + adjustedItems.Sum(i => i.probability);
        // Debug.Log($"[ExponentialProbabilitySystem] 最终概率总和: {finalSum:F6}");
        
        return (adjustedTreasures, adjustedItems);
    }
    
    /// <summary>
    /// 🆕 应用指数模型到统一对象池
    /// </summary>
    public static List<UnifiedObjectDropConfig> ApplyToUnifiedPool(List<UnifiedObjectDropConfig> unifiedPool, float totalBonus)
    {
        // 从表驱动配置加载参数
        ProbabilityParameters parameters = LoadParametersFromTable();
        if (parameters.beta <= 0)
        {
            // 使用默认配置
            parameters = GetDefaultParameters();
            // Debug.Log($"[ExponentialProbabilitySystem] 配置表加载失败，使用默认配置: β={parameters.beta}");
        }
        
        // Debug.Log($"[ExponentialProbabilitySystem] 应用指数模型到统一池 - 总加成: {totalBonus:F3}, β: {parameters.beta:F3}");
        
        var adjustedPool = new List<UnifiedObjectDropConfig>();
        
        foreach (var obj in unifiedPool)
        {
            var adjustedObj = new UnifiedObjectDropConfig
            {
                objectType = obj.objectType,
                objectID = obj.objectID,
                treasureRef = obj.treasureRef,
                itemID = obj.itemID
            };
            
            // 根据对象类型计算系数
            float coefficient = 1.0f;
            if (obj.objectType == "treasure")
            {
                string treasureRarity = GetTreasureRarityFromObject(obj);
                coefficient = CalculateTreasureCoefficient(treasureRarity, totalBonus, parameters);
            }
            else if (obj.objectType == "item")
            {
                string itemRarity = GetItemRarity(obj.itemID);
                coefficient = CalculateItemCoefficient(itemRarity, totalBonus, parameters);
            }
            
            adjustedObj.probability = obj.probability * coefficient;
            adjustedPool.Add(adjustedObj);
            
            // Debug.Log($"[ExponentialProbabilitySystem] {obj.objectType} {obj.objectID}: {obj.probability:F4} → {adjustedObj.probability:F4} (系数: {coefficient:F3})");
        }
        
        return adjustedPool;
    }
    
    /// <summary>
    /// 从统一对象配置获取宝物稀有度
    /// </summary>
    private static string GetTreasureRarityFromObject(UnifiedObjectDropConfig obj)
    {
        try
        {
            if (obj.treasureRef != null)
            {
                return obj.treasureRef.Rarity.ToString();
            }
            
            // 如果没有引用，尝试通过ID查找
            if (!string.IsNullOrEmpty(obj.objectID))
            {
                var treasureDatabase = UnityEngine.Object.FindObjectOfType<TreasureDatabase>();
                if (treasureDatabase != null)
                {
                    var treasure = treasureDatabase.GetTreasureByID(obj.objectID);
                    if (treasure != null)
                    {
                        return treasure.Rarity.ToString();
                    }
                }
            }
            
            return "凡品";
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[ExponentialProbabilitySystem] 获取宝物稀有度失败: {e.Message}");
            return "凡品";
        }
    }
    
    /// <summary>
    /// 计算宝物指数调整系数
    /// c_i = exp(r_i * b * β)
    /// </summary>
    /// <param name="rarity">宝物稀有度字符串</param>
    /// <param name="bonus">概率加成 (b)</param>
    /// <param name="parameters">模型参数</param>
    /// <returns>调整系数</returns>
    private static float CalculateTreasureCoefficient(string rarity, float bonus, ProbabilityParameters parameters)
    {
        // 获取宝物稀有度系数 r_i
        int r_i = GetTreasureRarityCoefficient(rarity, parameters);
        
        // 计算指数: r_i * b * β
        float exponent = r_i * bonus * parameters.beta;
        
        // 计算系数: exp(exponent)
        float coefficient = Mathf.Exp(exponent);
        
        // Debug.Log($"[ExponentialProbabilitySystem] 宝物稀有度 {rarity}: r_i={r_i}, 指数={exponent:F4}, 系数={coefficient:F4}");
        
        return coefficient;
    }
    
    /// <summary>
    /// 计算物品指数调整系数
    /// c_i = exp(r_i * b * β)
    /// </summary>
    /// <param name="rarity">物品稀有度字符串</param>
    /// <param name="bonus">概率加成 (b)</param>
    /// <param name="parameters">模型参数</param>
    /// <returns>调整系数</returns>
    private static float CalculateItemCoefficient(string rarity, float bonus, ProbabilityParameters parameters)
    {
        // 获取物品稀有度系数 r_i
        int r_i = GetItemRarityCoefficient(rarity, parameters);
        
        // 计算指数: r_i * b * β
        float exponent = r_i * bonus * parameters.beta;
        
        // 计算系数: exp(exponent)
        float coefficient = Mathf.Exp(exponent);
        
        // Debug.Log($"[ExponentialProbabilitySystem] 物品稀有度 {rarity}: r_i={r_i}, 指数={exponent:F4}, 系数={coefficient:F4}");
        
        return coefficient;
    }
    
    /// <summary>
    /// 获取宝物稀有度对应的系数
    /// </summary>
    private static int GetTreasureRarityCoefficient(string rarity, ProbabilityParameters parameters)
    {
        if (parameters.treasureRarityCoefficients.TryGetValue(rarity, out int coefficient))
        {
            return coefficient;
        }
        
        // 宝物稀有度默认映射
        switch (rarity?.ToLower())
        {
            case "凡品": return -2;
            case "下品": return -1;
            case "中品": return 0;
            case "上品": return 1;
            case "极品": return 2;
            case "仙品": return 3;
            case "完美": return 4;
            case "先天": return 5;
            case "至宝": return 6;
            default:
                Debug.LogWarning($"[ExponentialProbabilitySystem] 未知宝物稀有度: {rarity}，使用默认系数 0");
                return 0;
        }
    }
    
    /// <summary>
    /// 获取物品稀有度对应的系数
    /// </summary>
    private static int GetItemRarityCoefficient(string rarity, ProbabilityParameters parameters)
    {
        if (parameters.itemRarityCoefficients.TryGetValue(rarity, out int coefficient))
        {
            return coefficient;
        }
        
        // 物品稀有度默认映射
        switch (rarity?.ToLower())
        {
            case "common":
            case "普通":
                return -1;
            case "rare":
            case "稀有":
                return 0;
            case "epic":
            case "史诗":
                return 1;
            case "legendary":
            case "传说":
                return 2;
            case "mythic":
            case "无双":
                return 3;
            default:
                Debug.LogWarning($"[ExponentialProbabilitySystem] 未知物品稀有度: {rarity}，使用默认系数 0");
                return 0;
        }
    }
    
    /// <summary>
    /// 获取物品稀有度
    /// </summary>
    private static string GetItemRarity(int itemID)
    {
        try
        {
            var itemConfig = ConfigSystem.ConfigManager.Instance?.GetItemConfig(itemID);
            return itemConfig?.Rarity ?? "普通";
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[ExponentialProbabilitySystem] 获取物品 {itemID} 稀有度失败: {e.Message}");
            return "普通";
        }
    }
    
    /// <summary>
    /// 获取宝物稀有度
    /// </summary>
    private static string GetTreasureRarity(GameConfig.TreasureDropConfig treasureConfig)
    {
        try
        {
            if (treasureConfig.treasure != null)
            {
                return treasureConfig.treasure.Rarity.ToString();
            }
            
            // 如果treasure为空，尝试通过ID解析
            if (!string.IsNullOrEmpty(treasureConfig.treasureID))
            {
                treasureConfig.ResolveTreasure();
                if (treasureConfig.treasure != null)
                {
                    return treasureConfig.treasure.Rarity.ToString();
                }
            }
            
            return "普通";
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[ExponentialProbabilitySystem] 获取宝物稀有度失败: {e.Message}");
            return "普通";
        }
    }
    
    /// <summary>
    /// 获取宝物名称
    /// </summary>
    private static string GetTreasureName(GameConfig.TreasureDropConfig treasureConfig)
    {
        try
        {
            if (treasureConfig.treasure != null)
            {
                return treasureConfig.treasure.treasureName ?? treasureConfig.treasureID;
            }
            
            return treasureConfig.treasureID ?? "未知宝物";
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[ExponentialProbabilitySystem] 获取宝物名称失败: {e.Message}");
            return "未知宝物";
        }
    }
    
    /// <summary>
    /// 获取默认参数
    /// </summary>
    public static ProbabilityParameters GetDefaultParameters()
    {
        return new ProbabilityParameters
        {
            beta = 1.0f,
            treasureRarityCoefficients = new Dictionary<string, int>
            {
                {"凡品", -2},
                {"下品", -1},
                {"中品", 0},
                {"上品", 1},
                {"极品", 2},
                {"仙品", 3},
                {"完美", 4},
                {"先天", 5},
                {"至宝", 6}
            },
            itemRarityCoefficients = new Dictionary<string, int>
            {
                {"Common", -1},
                {"Rare", 0},
                {"Epic", 1},
                {"Legendary", 2},
                {"Mythic", 3}
            }
        };
    }
    
    /// <summary>
    /// 计算多个加成的总和
    /// </summary>
    /// <param name="bonuses">各种加成列表</param>
    /// <returns>总加成</returns>
    public static float CalculateTotalBonus(params float[] bonuses)
    {
        float total = 0f;
        foreach (float bonus in bonuses)
        {
            total += bonus;
        }
        
        // Debug.Log($"[ExponentialProbabilitySystem] 计算总加成: [{string.Join(", ", bonuses.Select(b => b.ToString("F3")))}] = {total:F3}");
        
        return total;
    }
    
    /// <summary>
    /// 从配置表加载参数
    /// </summary>
    private static ProbabilityParameters LoadParametersFromTable()
    {
        try
        {
            var configManager = ConfigSystem.ConfigManager.Instance;
            if (configManager == null)
            {
                Debug.LogWarning("[ExponentialProbabilitySystem] ConfigManager未初始化");
                return new ProbabilityParameters { beta = 0 }; // 返回无效配置
            }
            
            // 获取当前使用的模型ID（从全局配置读取）
            int currentModelID = configManager.GetGlobalConfigInt("CurrentExponentialModelID", 1);
            // Debug.Log($"[ExponentialProbabilitySystem] 使用模型ID: {currentModelID}");
            
            // 获取指数概率配置
            var expConfig = configManager.GetExponentialProbabilityConfig(currentModelID);
            if (expConfig == null)
            {
                Debug.LogWarning("[ExponentialProbabilitySystem] 未找到指数概率配置");
                return new ProbabilityParameters { beta = 0 }; // 返回无效配置
            }
            
            // 构建稀有度系数映射
            var treasureCoefficients = new Dictionary<string, int>();
            var itemCoefficients = new Dictionary<string, int>();
            
            var allRarityConfigs = configManager.GetAllRarityCoefficientConfigs();
            foreach (var rarityConfig in allRarityConfigs)
            {
                if (rarityConfig.RarityType == "Treasure")
                {
                    treasureCoefficients[rarityConfig.RarityName] = (int)rarityConfig.Coefficient;
                }
                else if (rarityConfig.RarityType == "Item")
                {
                    itemCoefficients[rarityConfig.RarityName] = (int)rarityConfig.Coefficient;
                }
            }
            
            // Debug.Log($"[ExponentialProbabilitySystem] 从配置表加载成功 - β: {expConfig.Beta}, 宝物稀有度: {treasureCoefficients.Count}, 物品稀有度: {itemCoefficients.Count}");
            
            return new ProbabilityParameters
            {
                beta = expConfig.Beta,
                treasureRarityCoefficients = treasureCoefficients,
                itemRarityCoefficients = itemCoefficients
            };
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[ExponentialProbabilitySystem] 从配置表加载失败: {e.Message}");
            return new ProbabilityParameters { beta = 0 }; // 返回无效配置
        }
    }
    
}
