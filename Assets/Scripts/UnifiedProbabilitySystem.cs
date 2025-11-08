using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 统一概率系统 - 处理地块等级加成、黄道吉日加成、幸运值加成的综合概率计算
/// </summary>
public static class UnifiedProbabilitySystem
{
    /// <summary>
    /// 计算最终的宝物和物品掉落概率（统一处理，确保总和100%）
    /// </summary>
    /// <param name="landConfig">地块配置</param>
    /// <param name="landID">地块ID（用于获取等级加成）</param>
    /// <returns>修正后的宝物和物品掉落配置</returns>
    public static (List<GameConfig.TreasureDropConfig> treasures, List<GameConfig.ItemDropConfig> items) CalculateFinalProbabilities(GameConfig.LandGradeConfig landConfig, string landID = null)
    {
        if (landConfig == null)
        {
            Debug.LogWarning("[UnifiedProbabilitySystem] 地块配置为空");
            return (new List<GameConfig.TreasureDropConfig>(), new List<GameConfig.ItemDropConfig>());
        }

        Debug.Log($"[UnifiedProbabilitySystem] ========== 开始计算统一最终概率 ==========");
        Debug.Log($"[UnifiedProbabilitySystem] 地块: {landConfig.landName} (ID: {landID})");

        // 1. 获取原始配置
        var originalTreasures = landConfig.treasureDrops?.ToList() ?? new List<GameConfig.TreasureDropConfig>();
        var originalItems = landConfig.itemDrops?.ToList() ?? new List<GameConfig.ItemDropConfig>();

        // 确保所有宝物都已解析
        foreach (var drop in originalTreasures)
        {
            if (drop.treasure == null && !string.IsNullOrEmpty(drop.treasureID))
            {
                drop.ResolveTreasure();
            }
        }

        // 确保所有物品信息都已解析
        foreach (var drop in originalItems)
        {
            drop.ResolveItemInfo();
        }

        // 2. 应用幸运值加成（保持原有逻辑）
        var treasuresAfterLuck = ApplyLuckBonus(originalTreasures, landConfig);
        
        // 3. 获取各种加成
        float auspiciousDayBonus = GetAuspiciousDayBonus();
        float landLevelBonus = GetLandLevelBonus(landID);
        
        // 4. 使用指数模型统一处理所有概率加成
        Debug.Log($"[UnifiedProbabilitySystem] 使用指数模型 - 黄道吉日加成: {auspiciousDayBonus:F3}, 地块等级加成: {landLevelBonus:F3}");
        var (balancedTreasures, balancedItems) = ExponentialProbabilitySystem.ApplyExponentialModel(
            treasuresAfterLuck, 
            originalItems, 
            ExponentialProbabilitySystem.CalculateTotalBonus(auspiciousDayBonus, landLevelBonus)
        );
        
        Debug.Log($"[UnifiedProbabilitySystem] 最终统一概率配置:");
        float totalTreasureProb = 0f;
        float totalItemProb = 0f;
        
        Debug.Log($"[UnifiedProbabilitySystem] 宝物概率:");
        foreach (var drop in balancedTreasures)
        {
            if (drop.treasure != null)
            {
                totalTreasureProb += drop.probability;
                Debug.Log($"[UnifiedProbabilitySystem]   {drop.treasure.treasureName} ({drop.treasure.Rarity}): {drop.probability * 100:F2}%");
            }
        }
        
        Debug.Log($"[UnifiedProbabilitySystem] 物品概率:");
        foreach (var drop in balancedItems)
        {
            totalItemProb += drop.probability;
            Debug.Log($"[UnifiedProbabilitySystem]   {drop.itemName}: {drop.probability * 100:F2}%");
        }
        
        Debug.Log($"[UnifiedProbabilitySystem] 宝物总概率: {totalTreasureProb * 100:F2}%");
        Debug.Log($"[UnifiedProbabilitySystem] 物品总概率: {totalItemProb * 100:F2}%");
        Debug.Log($"[UnifiedProbabilitySystem] 总概率: {(totalTreasureProb + totalItemProb) * 100:F2}%");
        Debug.Log($"[UnifiedProbabilitySystem] ========== 统一概率计算完成 ==========");
        
        return (balancedTreasures, balancedItems);
    }

    /// <summary>
    /// 计算最终的宝物掉落概率（向后兼容方法）
    /// </summary>
    /// <param name="landConfig">地块配置</param>
    /// <param name="landID">地块ID（用于获取等级加成）</param>
    /// <returns>修正后的宝物掉落配置列表</returns>
    public static List<GameConfig.TreasureDropConfig> CalculateFinalTreasureProbabilities(GameConfig.LandGradeConfig landConfig, string landID = null)
    {
        var (treasures, _) = CalculateFinalProbabilities(landConfig, landID);
        return treasures;
    }

    /// <summary>
    /// 计算最终的物品掉落概率（向后兼容方法）
    /// </summary>
    /// <param name="landConfig">地块配置</param>
    /// <param name="landID">地块ID（用于获取等级加成）</param>
    /// <returns>修正后的物品掉落配置列表</returns>
    public static List<GameConfig.ItemDropConfig> CalculateFinalItemProbabilities(GameConfig.LandGradeConfig landConfig, string landID = null)
    {
        var (_, items) = CalculateFinalProbabilities(landConfig, landID);
        return items;
    }


    /// <summary>
    /// 应用幸运值加成
    /// </summary>
    private static List<GameConfig.TreasureDropConfig> ApplyLuckBonus(List<GameConfig.TreasureDropConfig> drops, GameConfig.LandGradeConfig landConfig)
    {
        if (LuckValueManager.Instance == null)
        {
            Debug.Log("[UnifiedProbabilitySystem] 幸运值管理器未找到，跳过幸运值加成");
            return drops.ToList();
        }

        float luckBonus = LuckValueManager.Instance.GetCurrentLuckBonus();
        if (luckBonus <= 0f)
        {
            Debug.Log("[UnifiedProbabilitySystem] 无幸运值加成");
            return drops.ToList();
        }

        Debug.Log($"[UnifiedProbabilitySystem] 应用幸运值加成: +{luckBonus:F1}%");
        return LuckValueManager.Instance.ApplyLuckBonusToTreasures(landConfig);
    }

    /// <summary>
    /// 应用黄道吉日加成（使用新的统一算法）
    /// </summary>
    private static List<GameConfig.TreasureDropConfig> ApplyAuspiciousDayBonus(List<GameConfig.TreasureDropConfig> drops, GameConfig.LandGradeConfig landConfig)
    {
        var auspiciousDayManager = AuspiciousDayManager.EnsureInstance();
        if (auspiciousDayManager == null)
        {
            Debug.Log("[UnifiedProbabilitySystem] 黄道吉日管理器未找到，跳过黄道吉日加成");
            return drops.ToList();
        }

        float modifier = auspiciousDayManager.GetTodayProbabilityModifier();
        if (Mathf.Abs(modifier) < 0.01f)
        {
            Debug.Log("[UnifiedProbabilitySystem] 无黄道吉日加成");
            return drops.ToList();
        }

        Debug.Log($"[UnifiedProbabilitySystem] 应用黄道吉日加成: {modifier:F1}%");
        return ApplySmartProbabilityModifier(drops, modifier);
    }

    /// <summary>
    /// 应用地块等级加成（使用新的统一算法）
    /// </summary>
    private static List<GameConfig.TreasureDropConfig> ApplyLandLevelBonus(List<GameConfig.TreasureDropConfig> drops, string landID)
    {
        if (string.IsNullOrEmpty(landID) || LandLevelManager.Instance == null)
        {
            Debug.Log("[UnifiedProbabilitySystem] 地块等级管理器未找到或地块ID为空，跳过地块等级加成");
            return drops.ToList();
        }

        var levelBonus = LandLevelManager.Instance.GetLandLevelBonus(landID);
        if (levelBonus.levelBonus <= 0f)
        {
            Debug.Log("[UnifiedProbabilitySystem] 无地块等级加成");
            return drops.ToList();
        }

        float modifier = levelBonus.levelBonus * 100f; // 转换为百分比
        Debug.Log($"[UnifiedProbabilitySystem] 应用地块等级加成: +{modifier:F1}%");
        return ApplySmartProbabilityModifier(drops, modifier);
    }

    /// <summary>
    /// 应用黄道吉日加成（统一处理宝物和物品）
    /// </summary>
    private static (List<GameConfig.TreasureDropConfig>, List<GameConfig.ItemDropConfig>) ApplyAuspiciousDayBonusUnified(List<GameConfig.TreasureDropConfig> treasures, List<GameConfig.ItemDropConfig> items, GameConfig.LandGradeConfig landConfig)
    {
        var auspiciousDayManager = AuspiciousDayManager.EnsureInstance();
        if (auspiciousDayManager == null)
        {
            Debug.Log("[UnifiedProbabilitySystem] 黄道吉日管理器未找到，跳过黄道吉日加成");
            return (treasures.ToList(), items.ToList());
        }

        float modifier = auspiciousDayManager.GetTodayProbabilityModifier();
        if (Mathf.Abs(modifier) < 0.01f)
        {
            Debug.Log("[UnifiedProbabilitySystem] 无黄道吉日加成");
            return (treasures.ToList(), items.ToList());
        }

        float treasureModifier = modifier / 2f; // 宝物分一半
        float itemModifier = modifier / 2f; // 物品分一半
        
        Debug.Log($"[UnifiedProbabilitySystem] 应用黄道吉日加成: 总加成{modifier:F1}%, 宝物{treasureModifier:F1}%, 物品{itemModifier:F1}%");
        
        var modifiedTreasures = ApplySmartProbabilityModifier(treasures, treasureModifier);
        var modifiedItems = ApplySmartProbabilityModifierToItems(items, itemModifier);
        
        return (modifiedTreasures, modifiedItems);
    }

    /// <summary>
    /// 智能概率修正算法（统一处理黄道吉日和地块等级加成）
    /// 规则：加成除以2，然后找到最高两个稀有度的所有宝物，平分这个加成概率
    /// </summary>
    private static List<GameConfig.TreasureDropConfig> ApplySmartProbabilityModifier(List<GameConfig.TreasureDropConfig> drops, float modifier)
    {
        if (drops == null || drops.Count == 0 || Mathf.Abs(modifier) < 0.01f)
        {
            return drops.ToList();
        }

        var modifiedDrops = new List<GameConfig.TreasureDropConfig>();
        
        // 1. 加成除以2
        float actualBonus = modifier / 2f / 100f; // 转换为小数形式
        Debug.Log($"[UnifiedProbabilitySystem] 实际加成概率: {actualBonus * 100:F2}%");

        // 2. 找到最高的两个稀有度
        var rarityGroups = drops
            .Where(d => d.treasure != null)
            .GroupBy(d => d.treasure.Rarity)
            .OrderByDescending(g => (int)g.Key)
            .Take(2)
            .ToList();

        if (rarityGroups.Count == 0)
        {
            Debug.LogWarning("[UnifiedProbabilitySystem] 没有有效的宝物配置");
            return drops.ToList();
        }

        // 3. 收集最高两个稀有度的所有宝物
        var topRarityTreasures = new List<GameConfig.TreasureDropConfig>();
        foreach (var group in rarityGroups)
        {
            topRarityTreasures.AddRange(group);
            Debug.Log($"[UnifiedProbabilitySystem] 高稀有度组: {group.Key} ({group.Count()}个宝物)");
        }

        // 4. 计算每个高稀有度宝物应该获得的加成
        float bonusPerTreasure = topRarityTreasures.Count > 0 ? actualBonus / topRarityTreasures.Count : 0f;
        Debug.Log($"[UnifiedProbabilitySystem] 每个高稀有度宝物加成: +{bonusPerTreasure * 100:F2}%");

        // 5. 应用加成和减成
        float totalBonusAdded = 0f;
        foreach (var drop in drops)
        {
            var newDrop = new GameConfig.TreasureDropConfig(drop.treasure, drop.probability);
            
            if (topRarityTreasures.Any(t => t.treasure == drop.treasure))
            {
                // 高稀有度宝物：增加概率
                newDrop.probability += bonusPerTreasure;
                totalBonusAdded += bonusPerTreasure;
                Debug.Log($"[UnifiedProbabilitySystem] {drop.treasure?.treasureName}: {drop.probability * 100:F2}% -> {newDrop.probability * 100:F2}% (+{bonusPerTreasure * 100:F2}%)");
            }
            else
            {
                // 其他稀有度宝物：保持原概率（稍后会通过重新平衡来调整）
                Debug.Log($"[UnifiedProbabilitySystem] {drop.treasure?.treasureName}: {drop.probability * 100:F2}% (保持不变)");
            }
            
            modifiedDrops.Add(newDrop);
        }

        Debug.Log($"[UnifiedProbabilitySystem] 总加成概率: {totalBonusAdded * 100:F2}%");
        return modifiedDrops;
    }

    /// <summary>
    /// 重新平衡概率，确保总和为100%
    /// </summary>
    private static List<GameConfig.TreasureDropConfig> RebalanceProbabilities(List<GameConfig.TreasureDropConfig> drops)
    {
        if (drops == null || drops.Count == 0)
        {
            return new List<GameConfig.TreasureDropConfig>();
        }

        float totalProbability = drops.Sum(d => d.probability);
        if (totalProbability <= 0f)
        {
            Debug.LogWarning("[UnifiedProbabilitySystem] 总概率为0，无法重新平衡");
            return drops.ToList();
        }

        Debug.Log($"[UnifiedProbabilitySystem] 重新平衡前总概率: {totalProbability * 100:F2}%");

        var balancedDrops = new List<GameConfig.TreasureDropConfig>();
        foreach (var drop in drops)
        {
            var balancedDrop = new GameConfig.TreasureDropConfig(drop.treasure, drop.probability / totalProbability);
            balancedDrops.Add(balancedDrop);
        }

        float finalTotal = balancedDrops.Sum(d => d.probability);
        Debug.Log($"[UnifiedProbabilitySystem] 重新平衡后总概率: {finalTotal * 100:F2}%");

        return balancedDrops;
    }

    /// <summary>
    /// 应用地块等级加成到物品（使用智能分配算法）
    /// </summary>
    private static List<GameConfig.ItemDropConfig> ApplyLandLevelBonusToItems(List<GameConfig.ItemDropConfig> drops, string landID)
    {
        if (string.IsNullOrEmpty(landID) || LandLevelManager.Instance == null)
        {
            Debug.Log("[UnifiedProbabilitySystem] 地块等级管理器未找到或地块ID为空，跳过物品等级加成");
            return drops.ToList();
        }

        var levelBonus = LandLevelManager.Instance.GetLandLevelBonus(landID);
        if (levelBonus.levelBonus <= 0f)
        {
            Debug.Log("[UnifiedProbabilitySystem] 无地块等级加成");
            return drops.ToList();
        }

        float modifier = levelBonus.levelBonus * 100f; // 转换为百分比
        Debug.Log($"[UnifiedProbabilitySystem] 应用物品地块等级加成: +{modifier:F1}%");
        return ApplySmartProbabilityModifierToItems(drops, modifier);
    }

    /// <summary>
    /// 智能概率修正算法（物品版本）
    /// 规则：加成除以2，然后找到最高两个稀有度的所有物品，平分这个加成概率
    /// </summary>
    private static List<GameConfig.ItemDropConfig> ApplySmartProbabilityModifierToItems(List<GameConfig.ItemDropConfig> drops, float modifier)
    {
        if (drops == null || drops.Count == 0 || Mathf.Abs(modifier) < 0.01f)
        {
            return drops.ToList();
        }

        var modifiedDrops = new List<GameConfig.ItemDropConfig>();
        
        // 1. 加成除以2
        float actualBonus = modifier / 2f / 100f; // 转换为小数形式
        Debug.Log($"[UnifiedProbabilitySystem] 物品实际加成概率: {actualBonus * 100:F2}%");

        // 2. 找到最高的两个稀有度（基于物品稀有度）
        // 首先解析物品信息
        foreach (var drop in drops)
        {
            drop.ResolveItemInfo();
        }
        
        var rarityGroups = drops
            .Where(d => !string.IsNullOrEmpty(d.itemRarity))
            .GroupBy(d => GetItemRarityEnum(d.itemRarity))
            .OrderByDescending(g => (int)g.Key)
            .Take(2)
            .ToList();

        if (rarityGroups.Count == 0)
        {
            Debug.LogWarning("[UnifiedProbabilitySystem] 没有有效的物品配置");
            return drops.ToList();
        }

        // 3. 收集最高两个稀有度的所有物品
        var topRarityItems = new List<GameConfig.ItemDropConfig>();
        foreach (var group in rarityGroups)
        {
            topRarityItems.AddRange(group);
            Debug.Log($"[UnifiedProbabilitySystem] 高稀有度物品组: {group.Key} ({group.Count()}个物品)");
        }

        // 4. 计算每个高稀有度物品应该获得的加成
        float bonusPerItem = topRarityItems.Count > 0 ? actualBonus / topRarityItems.Count : 0f;
        Debug.Log($"[UnifiedProbabilitySystem] 每个高稀有度物品加成: +{bonusPerItem * 100:F2}%");

        // 5. 应用加成
        float totalBonusAdded = 0f;
        foreach (var drop in drops)
        {
            var newDrop = new GameConfig.ItemDropConfig(drop.itemID, drop.probability);
            newDrop.itemName = drop.itemName;
            newDrop.itemRarity = drop.itemRarity;
            
            if (topRarityItems.Any(t => t.itemID == drop.itemID))
            {
                // 高稀有度物品：增加概率
                newDrop.probability += bonusPerItem;
                totalBonusAdded += bonusPerItem;
                Debug.Log($"[UnifiedProbabilitySystem] {drop.itemName}: {drop.probability * 100:F2}% -> {newDrop.probability * 100:F2}% (+{bonusPerItem * 100:F2}%)");
            }
            else
            {
                // 其他稀有度物品：保持原概率（稍后会通过重新平衡来调整）
                Debug.Log($"[UnifiedProbabilitySystem] {drop.itemName}: {drop.probability * 100:F2}% (保持不变)");
            }
            
            modifiedDrops.Add(newDrop);
        }

        Debug.Log($"[UnifiedProbabilitySystem] 物品总加成概率: {totalBonusAdded * 100:F2}%");
        return modifiedDrops;
    }

    /// <summary>
    /// 重新平衡物品概率，确保总和为100%
    /// </summary>
    private static List<GameConfig.ItemDropConfig> RebalanceItemProbabilities(List<GameConfig.ItemDropConfig> drops)
    {
        if (drops == null || drops.Count == 0)
        {
            return new List<GameConfig.ItemDropConfig>();
        }

        float totalProbability = drops.Sum(d => d.probability);
        if (totalProbability <= 0f)
        {
            Debug.LogWarning("[UnifiedProbabilitySystem] 物品总概率为0，无法重新平衡");
            return drops.ToList();
        }

        Debug.Log($"[UnifiedProbabilitySystem] 物品重新平衡前总概率: {totalProbability * 100:F2}%");

        var balancedDrops = new List<GameConfig.ItemDropConfig>();
        foreach (var drop in drops)
        {
            var balancedDrop = new GameConfig.ItemDropConfig(drop.itemID, drop.probability / totalProbability);
            balancedDrop.itemName = drop.itemName;
            balancedDrop.itemRarity = drop.itemRarity;
            balancedDrops.Add(balancedDrop);
        }

        float finalTotal = balancedDrops.Sum(d => d.probability);
        Debug.Log($"[UnifiedProbabilitySystem] 物品重新平衡后总概率: {finalTotal * 100:F2}%");

        return balancedDrops;
    }

    /// <summary>
    /// 应用地块等级加成（统一处理宝物和物品）
    /// </summary>
    private static (List<GameConfig.TreasureDropConfig>, List<GameConfig.ItemDropConfig>) ApplyLandLevelBonusUnified(List<GameConfig.TreasureDropConfig> treasures, List<GameConfig.ItemDropConfig> items, string landID)
    {
        if (string.IsNullOrEmpty(landID) || LandLevelManager.Instance == null)
        {
            Debug.Log("[UnifiedProbabilitySystem] 地块等级管理器未找到或地块ID为空，跳过地块等级加成");
            return (treasures.ToList(), items.ToList());
        }

        var levelBonus = LandLevelManager.Instance.GetLandLevelBonus(landID);
        if (levelBonus.levelBonus <= 0f)
        {
            Debug.Log("[UnifiedProbabilitySystem] 无地块等级加成");
            return (treasures.ToList(), items.ToList());
        }

        float totalModifier = levelBonus.levelBonus * 100f; // 转换为百分比
        float treasureModifier = totalModifier / 2f; // 宝物分一半
        float itemModifier = totalModifier / 2f; // 物品分一半
        
        Debug.Log($"[UnifiedProbabilitySystem] 应用地块等级加成: 总加成{totalModifier:F1}%, 宝物{treasureModifier:F1}%, 物品{itemModifier:F1}%");
        
        var modifiedTreasures = ApplySmartProbabilityModifier(treasures, treasureModifier);
        var modifiedItems = ApplySmartProbabilityModifierToItems(items, itemModifier);
        
        return (modifiedTreasures, modifiedItems);
    }

    /// <summary>
    /// 重新平衡概率，确保宝物+物品总和为100%
    /// </summary>
    private static (List<GameConfig.TreasureDropConfig>, List<GameConfig.ItemDropConfig>) RebalanceProbabilitiesUnified(List<GameConfig.TreasureDropConfig> treasures, List<GameConfig.ItemDropConfig> items)
    {
        // 计算总概率
        float totalTreasureProb = treasures.Sum(d => d.probability);
        float totalItemProb = items.Sum(d => d.probability);
        float totalProbability = totalTreasureProb + totalItemProb;

        if (totalProbability <= 0f)
        {
            Debug.LogWarning("[UnifiedProbabilitySystem] 总概率为0，无法重新平衡");
            return (treasures.ToList(), items.ToList());
        }

        // 统一重新平衡前的概率检查（调试输出已移除）

        // 重新平衡宝物概率
        var balancedTreasures = new List<GameConfig.TreasureDropConfig>();
        foreach (var drop in treasures)
        {
            var balancedDrop = new GameConfig.TreasureDropConfig(drop.treasure, drop.probability / totalProbability);
            balancedTreasures.Add(balancedDrop);
        }

        // 重新平衡物品概率
        var balancedItems = new List<GameConfig.ItemDropConfig>();
        foreach (var drop in items)
        {
            var balancedDrop = new GameConfig.ItemDropConfig(drop.itemID, drop.probability / totalProbability);
            balancedDrop.itemName = drop.itemName;
            balancedDrop.itemRarity = drop.itemRarity;
            balancedItems.Add(balancedDrop);
        }

        // 验证最终概率
        float finalTreasureProb = balancedTreasures.Sum(d => d.probability);
        float finalItemProb = balancedItems.Sum(d => d.probability);
        float finalTotal = finalTreasureProb + finalItemProb;
        
        // 统一重新平衡后的概率检查（调试输出已移除）

        return (balancedTreasures, balancedItems);
    }

    /// <summary>
    /// 将物品稀有度字符串转换为枚举（用于排序）
    /// </summary>
    private static ItemSystem.ItemRarity GetItemRarityEnum(string rarityString)
    {
        if (string.IsNullOrEmpty(rarityString))
            return ItemSystem.ItemRarity.Common;

        // 处理中文和英文稀有度名称
        switch (rarityString.ToLower())
        {
            case "common":
            case "普通":
                return ItemSystem.ItemRarity.Common;
            case "rare":
            case "稀有":
            case "下品":
                return ItemSystem.ItemRarity.Rare;
            case "epic":
            case "史诗":
            case "中品":
                return ItemSystem.ItemRarity.Epic;
            case "legendary":
            case "传说":
            case "上品":
                return ItemSystem.ItemRarity.Legendary;
            case "mythic":
            case "无双":
            case "极品":
                return ItemSystem.ItemRarity.Mythic;
            default:
                Debug.LogWarning($"[UnifiedProbabilitySystem] 未知的物品稀有度: {rarityString}");
                return ItemSystem.ItemRarity.Common;
        }
    }
    
    /// <summary>
    /// 获取黄道吉日加成
    /// </summary>
    public static float GetAuspiciousDayBonus()
    {
        try
        {
            var auspiciousManager = AuspiciousDayManager.EnsureInstance();
            if (auspiciousManager != null)
            {
                var todayType = auspiciousManager.GetTodayType();
                var config = auspiciousManager.GetDayTypeConfig(todayType);
                return (config?.probabilityModifier ?? 0f) / 100f; // 转换百分比为小数
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[UnifiedProbabilitySystem] 获取黄道吉日加成失败: {e.Message}");
        }
        
        return 0f;
    }
    
    /// <summary>
    /// 获取地块等级加成
    /// </summary>
    public static float GetLandLevelBonus(string landID)
    {
        if (string.IsNullOrEmpty(landID))
        {
            return 0f;
        }
        
        try
        {
            var landLevelManager = LandLevelManager.Instance;
            if (landLevelManager != null)
            {
                var bonus = landLevelManager.GetLandLevelBonus(landID);
                return bonus.levelBonus;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[UnifiedProbabilitySystem] 获取地块等级加成失败: {e.Message}");
        }
        
        return 0f;
    }
    
    /// <summary>
    /// 获取幸运值加成
    /// </summary>
    public static float GetLuckBonus()
    {
        try
        {
            var luckManager = LuckValueManager.Instance;
            if (luckManager != null)
            {
                return luckManager.GetCurrentLuckBonus() / 100f; // 转换百分比为小数
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"[UnifiedProbabilitySystem] 获取幸运值加成失败: {e.Message}");
        }
        
        return 0f;
    }
}
