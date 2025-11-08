using System.Collections.Generic;
using UnityEngine;
using ConfigSystem;

/// <summary>
/// 宝物升级管理器 - 处理宝物升级和突破逻辑
/// 🆕 宝物改革系统
/// </summary>
public class TreasureUpgradeManager : MonoBehaviour
{
    public static TreasureUpgradeManager Instance { get; private set; }
    
    // 🆕 公式参数缓存（从MasterParams加载）
    private Dictionary<string, float> _formulaParams = new Dictionary<string, float>();
    
    // 🆕 宝物变化统一事件（升级、突破、淬炼等所有变化都触发这个事件）
    public static event System.Action<TreasureInstance> OnTreasureUpgraded;

    // 物品ID定义
    private const int ITEM_ID_SPIRIT_ESSENCE = 43;           // 润灵浆（用于价值等级升级）
    private const int ITEM_ID_CONCENTRATION_DEW = 24;        // 凝心露
    private const int ITEM_ID_EMERALD_HEART_PEARL = 25;      // 翠心珠
    private const int ITEM_ID_HEART_ESSENCE_PILL = 26;       // 蕴心丹
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadConfigs();
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    /// <summary>
    /// 🆕 从MasterParams加载公式参数
    /// </summary>
    private void LoadConfigs()
    {
        LoadFormulaParamsFromMasterParams();
        Debug.Log($"[TreasureUpgradeManager] ✅ 从MasterParams加载了{_formulaParams.Count}个公式参数");
    }
    
    /// <summary>
    /// 🆕 从MasterParams.json加载公式参数
    /// </summary>
    private void LoadFormulaParamsFromMasterParams()
    {
        _formulaParams.Clear();
        
        try
        {
            string jsonPath = System.IO.Path.Combine(Application.streamingAssetsPath, "Config", "MasterParams.json");
            if (!System.IO.File.Exists(jsonPath))
            {
                Debug.LogError($"[TreasureUpgradeManager] ❌ MasterParams.json不存在: {jsonPath}");
                return;
            }
            
            string jsonText = System.IO.File.ReadAllText(jsonPath);
            
            // JSON是直接的数组，需要包装成对象才能用JsonUtility解析
            string wrappedJson = "{\"items\":" + jsonText + "}";
            var wrapper = JsonUtility.FromJson<MasterParamsWrapper>(wrappedJson);
            
            if (wrapper != null && wrapper.items != null)
            {
                foreach (var param in wrapper.items)
                {
                    // 只加载TreasureUpgrade和TreasureBreakthrough类别的参数
                    if (param.Category == "TreasureUpgrade" || param.Category == "TreasureBreakthrough")
                    {
                        _formulaParams[param.ParamKey] = param.ParamValue;
                        Debug.Log($"  {param.ParamKey} = {param.ParamValue}");
                    }
                }
                Debug.Log($"[TreasureUpgradeManager] ✅ 加载了{_formulaParams.Count}个公式参数");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[TreasureUpgradeManager] ❌ 加载MasterParams失败: {e.Message}");
        }
    }
    
    /// <summary>
    /// 🆕 动态计算升级成本（从MasterParams公式计算）
    /// </summary>
    public int GetUpgradeCost(TreasureRarity rarity, int currentLevel)
    {
        // Step 1: 根据等级段选择公式参数并计算基础成本
        float baseCost = 0f;
        
        if (currentLevel >= 1 && currentLevel <= 10)
        {
            float baseVal = GetParam("level1_10_base", 1f);
            float rate = GetParam("level1_10_rate", 0.2f);
            baseCost = baseVal + (currentLevel - 1) * rate;
        }
        else if (currentLevel <= 50)
        {
            float baseVal = GetParam("level11_50_base", 2f);
            float exp = GetParam("level11_50_exp", 1.05f);
            baseCost = baseVal + Mathf.Pow(currentLevel - 10, exp);
        }
        else if (currentLevel <= 100)
        {
            float baseVal = GetParam("level51_100_base", 50f);
            float exp = GetParam("level51_100_exp", 1.08f);
            baseCost = baseVal + Mathf.Pow(currentLevel - 50, exp);
        }
        else if (currentLevel <= 200)
        {
            float baseVal = GetParam("level101_200_base", 150f);
            float exp = GetParam("level101_200_exp", 1.12f);
            baseCost = baseVal + Mathf.Pow(currentLevel - 100, exp);
        }
        else if (currentLevel <= 300)
        {
            float baseVal = GetParam("level201_300_base", 800f);
            float exp = GetParam("level201_300_exp", 1.15f);
            baseCost = baseVal + Mathf.Pow(currentLevel - 200, exp);
        }
        else // 301-500
        {
            float baseVal = GetParam("level301_500_base", 5000f);
            float exp = GetParam("level301_500_exp", 1.18f);
            baseCost = baseVal + Mathf.Pow(currentLevel - 300, exp);
        }
        
        // Step 2: 应用稀有度系数
        float rarityMultiplier = GetRarityMultiplierFromParams(rarity);
        float finalCost = baseCost * rarityMultiplier;
        
        return Mathf.Max(1, Mathf.RoundToInt(finalCost));
    }
    
    /// <summary>
    /// 🆕 从参数字典获取值（带默认值）
    /// </summary>
    private float GetParam(string key, float defaultValue)
    {
        if (_formulaParams.TryGetValue(key, out float value))
        {
            return value;
        }
        Debug.LogWarning($"[TreasureUpgradeManager] 参数{key}未找到，使用默认值{defaultValue}");
        return defaultValue;
    }
    
    /// <summary>
    /// 🆕 从MasterParams获取稀有度系数
    /// </summary>
    private float GetRarityMultiplierFromParams(TreasureRarity rarity)
    {
        string key = $"rarity_{rarity}";
        return GetParam(key, 1.0f);
    }
    
    /// <summary>
    /// 升级宝物（消耗润灵浆-原淬心髓液）
    /// </summary>
    public bool TryUpgradeTreasure(TreasureInstance treasure, int levels = 1)
    {
        if (treasure == null)
        {
            Debug.LogError("[TreasureUpgradeManager] 宝物为空");
            return false;
        }
        
        // 检查是否可以升级
        if (!treasure.CanUpgrade())
        {
            Debug.LogWarning($"[TreasureUpgradeManager] 宝物已达到等级上限: {treasure.MaxLevel}，需要突破才能继续升级");
            return false;
        }
        
        // 🆕 使用带稀有度的成本计算
        int targetLevel = Mathf.Min(treasure.Level + levels, treasure.MaxLevel);
        int totalCost = CalculateTotalUpgradeCostWithRarity(treasure, targetLevel);
        
        // 检查玩家是否有足够的润灵浆（原淬心髓液）
        int totalEquivalent = GetPlayerHeartEssenceCount();
        if (totalEquivalent < totalCost)
        {
            Debug.LogWarning($"[TreasureUpgradeManager] 润灵浆（原淬心髓液）不足，需要{totalCost}个，拥有{totalEquivalent}个");
            return false;
        }
        
        // 消耗材料
        if (!ConsumeHeartEssence(totalCost))
        {
            Debug.LogError("[TreasureUpgradeManager] 消耗材料失败");
            return false;
        }
        
        // 升级宝物
        int oldLevel = treasure.Level;
        bool success = treasure.UpgradeLevel(levels);
        
        if (success)
        {
            // 🔧 使用当前稀有度（考虑升阶）
            string rarityInfo = treasure.Template != null ? $" (稀有度:{treasure.GetCurrentRarity()})" : "";
            
            // 🆕 触发统一事件
            OnTreasureUpgraded?.Invoke(treasure);

            Debug.Log($"[TreasureUpgradeManager] 宝物升级成功: {treasure.Template?.treasureName}{rarityInfo} Lv.{oldLevel} → Lv.{treasure.Level}, 消耗:{totalCost}润灵浆（原淬心髓液）");
            
            // 保存玩家数据
            if (DigManager.Instance != null)
            {
                DigManager.Instance.SavePlayerData();
            }
        }
        
        return success;
    }
    
    /// <summary>
    /// 突破宝物等级上限（消耗凝心露/翠心珠/蕴心丹）
    /// </summary>
    public bool TryBreakthroughTreasure(TreasureInstance treasure)
    {
        if (treasure == null)
        {
            Debug.LogError("[TreasureUpgradeManager] 宝物为空");
            return false;
        }
        
        // 检查是否需要突破
        if (!treasure.NeedsBreakthrough())
        {
            Debug.LogWarning($"[TreasureUpgradeManager] 宝物尚未达到突破条件: 当前{treasure.Level}/{treasure.MaxLevel}级");
            return false;
        }
        
        // 获取下一个突破等级
        int nextMaxLevel = treasure.GetNextBreakthroughLevel();
        
        // 🆕 获取突破所需材料（传入当前稀有度，考虑升阶）
        var breakthroughCost = GetBreakthroughCost(treasure.GetCurrentRarity(), treasure.MaxLevel);
        
        // 检查材料是否足够
        if (breakthroughCost.concentrationDew > 0)
        {
            int ownedDew = ItemSystem.ItemManager.Instance.GetItemAmount(ITEM_ID_CONCENTRATION_DEW);
            if (ownedDew < breakthroughCost.concentrationDew)
            {
                Debug.LogWarning($"[TreasureUpgradeManager] 凝心露不足，需要{breakthroughCost.concentrationDew}个，拥有{ownedDew}个");
                return false;
            }
        }
        
        if (breakthroughCost.emeraldHeartPearl > 0)
        {
            int ownedPearl = ItemSystem.ItemManager.Instance.GetItemAmount(ITEM_ID_EMERALD_HEART_PEARL);
            if (ownedPearl < breakthroughCost.emeraldHeartPearl)
            {
                Debug.LogWarning($"[TreasureUpgradeManager] 翠心珠不足，需要{breakthroughCost.emeraldHeartPearl}个，拥有{ownedPearl}个");
                return false;
            }
        }
        
        if (breakthroughCost.heartEssencePill > 0)
        {
            int ownedPill = ItemSystem.ItemManager.Instance.GetItemAmount(ITEM_ID_HEART_ESSENCE_PILL);
            if (ownedPill < breakthroughCost.heartEssencePill)
            {
                Debug.LogWarning($"[TreasureUpgradeManager] 蕴心丹不足，需要{breakthroughCost.heartEssencePill}个，拥有{ownedPill}个");
                return false;
            }
        }
        
        // 消耗材料
        if (breakthroughCost.concentrationDew > 0)
        {
            if (!ItemSystem.ItemManager.Instance.RemoveItem(ITEM_ID_CONCENTRATION_DEW, breakthroughCost.concentrationDew))
            {
                Debug.LogError("[TreasureUpgradeManager] 消耗凝心露失败");
                return false;
            }
        }
        
        if (breakthroughCost.emeraldHeartPearl > 0)
        {
            if (!ItemSystem.ItemManager.Instance.RemoveItem(ITEM_ID_EMERALD_HEART_PEARL, breakthroughCost.emeraldHeartPearl))
            {
                Debug.LogError("[TreasureUpgradeManager] 消耗翠心珠失败");
                // 回退凝心露消耗
                if (breakthroughCost.concentrationDew > 0)
                {
                    ItemSystem.ItemManager.Instance.AddItem(ITEM_ID_CONCENTRATION_DEW, breakthroughCost.concentrationDew);
                }
                return false;
            }
        }
        
        if (breakthroughCost.heartEssencePill > 0)
        {
            if (!ItemSystem.ItemManager.Instance.RemoveItem(ITEM_ID_HEART_ESSENCE_PILL, breakthroughCost.heartEssencePill))
            {
                Debug.LogError("[TreasureUpgradeManager] 消耗蕴心丹失败");
                // 回退之前的消耗
                if (breakthroughCost.concentrationDew > 0)
                {
                    ItemSystem.ItemManager.Instance.AddItem(ITEM_ID_CONCENTRATION_DEW, breakthroughCost.concentrationDew);
                }
                if (breakthroughCost.emeraldHeartPearl > 0)
                {
                    ItemSystem.ItemManager.Instance.AddItem(ITEM_ID_EMERALD_HEART_PEARL, breakthroughCost.emeraldHeartPearl);
                }
                return false;
            }
        }
        
        // 突破宝物
        bool success = treasure.Breakthrough(nextMaxLevel);
        
        if (success)
        {
            // 🆕 触发统一事件
            OnTreasureUpgraded?.Invoke(treasure);
            
            Debug.Log($"[TreasureUpgradeManager] 宝物突破成功: {treasure.Template?.treasureName} 等级上限提升至{nextMaxLevel}级");
            
            // 保存玩家数据
            if (DigManager.Instance != null)
            {
                DigManager.Instance.SavePlayerData();
            }
        }
        
        return success;
    }
    
    /// <summary>
    /// 🆕 动态计算突破成本（从MasterParams公式计算，支持凝心露/翠心珠/蕴心丹）
    /// </summary>
    public (int concentrationDew, int emeraldHeartPearl, int heartEssencePill) GetBreakthroughCost(TreasureRarity rarity, int currentMaxLevel)
    {
        // Step 1: 从MasterParams获取基础成本
        float baseDew = 0f;
        float basePearl = 0f;
        float baseEssence = 0f;
        
        switch (currentMaxLevel)
        {
            case 100:
                baseDew = GetParam("bt100_dew", 5f);
                basePearl = GetParam("bt100_pearl", 0f);
                baseEssence = GetParam("bt100_essence", 0f);
                break;
            case 150:
                baseDew = GetParam("bt150_dew", 10f);
                basePearl = GetParam("bt150_pearl", 0f);
                baseEssence = GetParam("bt150_essence", 0f);
                break;
            case 200:
                baseDew = GetParam("bt200_dew", 20f);
                basePearl = GetParam("bt200_pearl", 0f);
                baseEssence = GetParam("bt200_essence", 0f);
                break;
            case 250:
                baseDew = GetParam("bt250_dew", 30f);
                basePearl = GetParam("bt250_pearl", 0f);
                baseEssence = GetParam("bt250_essence", 0f);
                break;
            case 300:
                baseDew = GetParam("bt300_dew", 50f);
                basePearl = GetParam("bt300_pearl", 0f);
                baseEssence = GetParam("bt300_essence", 0f);
                break;
            case 350:
                baseDew = GetParam("bt350_dew", 0f);
                basePearl = GetParam("bt350_pearl", 5f);
                baseEssence = GetParam("bt350_essence", 0f);
                break;
            case 400:
                baseDew = GetParam("bt400_dew", 0f);
                basePearl = GetParam("bt400_pearl", 10f);
                baseEssence = GetParam("bt400_essence", 0f);
                break;
            case 450:
                baseDew = GetParam("bt450_dew", 0f);
                basePearl = GetParam("bt450_pearl", 20f);
                baseEssence = GetParam("bt450_essence", 0f);
                break;
            case 500:
                baseDew = GetParam("bt500_dew", 0f);
                basePearl = GetParam("bt500_pearl", 30f);
                baseEssence = GetParam("bt500_essence", 0f);
                break;
            case 550:
                baseDew = GetParam("bt550_dew", 0f);
                basePearl = GetParam("bt550_pearl", 50f);
                baseEssence = GetParam("bt550_essence", 0f);
                break;
            case 600:
                baseDew = GetParam("bt600_dew", 0f);
                basePearl = GetParam("bt600_pearl", 0f);
                baseEssence = GetParam("bt600_essence", 5f);
                break;
            case 650:
                baseDew = GetParam("bt650_dew", 0f);
                basePearl = GetParam("bt650_pearl", 0f);
                baseEssence = GetParam("bt650_essence", 10f);
                break;
            case 700:
                baseDew = GetParam("bt700_dew", 0f);
                basePearl = GetParam("bt700_pearl", 0f);
                baseEssence = GetParam("bt700_essence", 20f);
                break;
            default:
                Debug.LogWarning($"[TreasureUpgradeManager] 未配置等级{currentMaxLevel}的突破，使用默认值");
                baseDew = 5f;
                basePearl = 0f;
                baseEssence = 0f;
                break;
        }
        
        // Step 2: 应用稀有度系数
        float rarityMultiplier = GetRarityMultiplierFromParams(rarity);
        int finalDew = Mathf.RoundToInt(baseDew * rarityMultiplier);
        int finalPearl = Mathf.RoundToInt(basePearl * rarityMultiplier);
        int finalEssence = Mathf.RoundToInt(baseEssence * rarityMultiplier);
        
        return (finalDew, finalPearl, finalEssence);
    }
    
    /// <summary>
    /// 🆕 获取突破后的新等级上限（固定+50）
    /// </summary>
    public int GetBreakthroughNewMaxLevel(TreasureRarity rarity, int currentMaxLevel)
    {
        // 突破后固定增加50级
        return currentMaxLevel + 50;
    }
    
    // ========================================
    // 🆕 便利查询方法
    // ========================================
    
    /// <summary>
    /// 🆕 计算从当前等级升到目标等级所需的总材料（需要稀有度）
    /// </summary>
    public int CalculateTotalUpgradeCost(TreasureRarity rarity, int fromLevel, int toLevel)
    {
        Debug.Log($"[CalculateTotalUpgradeCost] 开始计算: {rarity} Lv.{fromLevel} → Lv.{toLevel}");
        
        int totalCost = 0;
        for (int i = fromLevel; i < toLevel && i < 500; i++)
        {
            totalCost += GetUpgradeCost(rarity, i);
        }
        
        Debug.Log($"[CalculateTotalUpgradeCost] ✅ 总消耗: {totalCost}");
        return totalCost;
    }
    
    /// <summary>
    /// 计算从当前等级升到目标等级所需的总材料（考虑稀有度乘数）
    /// </summary>
    public int CalculateTotalUpgradeCostWithRarity(TreasureInstance treasure, int toLevel)
    {
        if (treasure == null || treasure.Template == null)
        {
            Debug.LogWarning("[CalculateTotalUpgradeCostWithRarity] 宝物或模板为空");
            return 0;
        }
        
        int fromLevel = treasure.Level;
        // 🔧 使用当前实际稀有度（考虑升阶）
        TreasureRarity rarity = treasure.GetCurrentRarity();
        
        Debug.Log($"[CalculateTotalUpgradeCostWithRarity] 开始计算: {treasure.Template.treasureName} ({rarity}) Lv.{fromLevel} → Lv.{toLevel}");
        
        // 🆕 直接使用稀有度计算（配置表中已经包含了稀有度系数）
        int totalCost = 0;
        for (int i = fromLevel; i < toLevel && i < 500; i++)
        {
            totalCost += GetUpgradeCost(rarity, i);
        }
        
        Debug.Log($"[CalculateTotalUpgradeCostWithRarity] ✅ 总消耗: {totalCost}");
        
        return totalCost;
    }
    
    /// <summary>
    /// 获取稀有度的升级成本乘数
    /// </summary>
    private float GetRarityUpgradeMultiplier(TreasureRarity rarity)
    {
        switch (rarity)
        {
            case TreasureRarity.凡品: return 1.0f;   // 基础
            case TreasureRarity.下品: return 1.5f;   // 50%增加
            case TreasureRarity.中品: return 2.2f;   // 120%增加
            case TreasureRarity.上品: return 3.5f;   // 250%增加
            case TreasureRarity.极品: return 5.5f;   // 450%增加
            case TreasureRarity.仙品: return 8.5f;   // 750%增加
            case TreasureRarity.完美: return 13.0f;  // 1200%增加
            case TreasureRarity.先天: return 20.0f;  // 1900%增加
            case TreasureRarity.至宝: return 30.0f;  // 2900%增加
            default: return 1.0f;
        }
    }
    
    /// <summary>
    /// 检查玩家是否有足够材料升级到指定等级
    /// </summary>
    public bool CanAffordUpgrade(TreasureRarity rarity, int fromLevel, int toLevel)
    {
        int totalCost = CalculateTotalUpgradeCost(rarity, fromLevel, toLevel);
        int ownedAmount = ItemSystem.ItemManager.Instance.GetItemAmount(ITEM_ID_SPIRIT_ESSENCE);
        return ownedAmount >= totalCost;
    }
    
    /// <summary>
    /// 🆕 检查玩家是否有足够材料进行突破（支持凝心露/翠心珠/蕴心丹）
    /// </summary>
    public bool CanAffordBreakthrough(TreasureRarity rarity, int currentMaxLevel)
    {
        var cost = GetBreakthroughCost(rarity, currentMaxLevel);
        
        int ownedDew = ItemSystem.ItemManager.Instance.GetItemAmount(ITEM_ID_CONCENTRATION_DEW);
        int ownedPearl = ItemSystem.ItemManager.Instance.GetItemAmount(ITEM_ID_EMERALD_HEART_PEARL);
        int ownedPill = ItemSystem.ItemManager.Instance.GetItemAmount(ITEM_ID_HEART_ESSENCE_PILL);
        
        bool hasDew = cost.concentrationDew == 0 || ownedDew >= cost.concentrationDew;
        bool hasPearl = cost.emeraldHeartPearl == 0 || ownedPearl >= cost.emeraldHeartPearl;
        bool hasPill = cost.heartEssencePill == 0 || ownedPill >= cost.heartEssencePill;
        
        return hasDew && hasPearl && hasPill;
    }
    
    /// <summary>
    /// 消耗润灵浆（原淬心髓液）
    /// </summary>
    /// <param name="requiredAmount">需要消耗的数量</param>
    /// <returns>是否成功消耗</returns>
    private bool ConsumeHeartEssence(int requiredAmount)
    {
        if (requiredAmount <= 0)
        {
            return true;
        }
        
        Debug.Log($"[ConsumeHeartEssence] 需要消耗 {requiredAmount} 个润灵浆（原淬心髓液）");
        
        // 检查数量是否足够
        int owned = ItemSystem.ItemManager.Instance.GetItemAmount(ITEM_ID_SPIRIT_ESSENCE);
        if (owned < requiredAmount)
        {
            Debug.LogError($"[ConsumeHeartEssence] 润灵浆不足，需要{requiredAmount}个，拥有{owned}个");
            return false;
        }
        
        // 消耗材料
        if (!ItemSystem.ItemManager.Instance.RemoveItem(ITEM_ID_SPIRIT_ESSENCE, requiredAmount, showMessage: false))
        {
            Debug.LogError($"[ConsumeHeartEssence] 消耗润灵浆失败");
            return false;
        }
        
        Debug.Log($"[ConsumeHeartEssence] ✅ 消耗成功！消耗了 {requiredAmount} 个润灵浆");
        return true;
    }
    
    /// <summary>
    /// 获取玩家当前拥有的润灵浆（原淬心髓液）数量
    /// </summary>
    public int GetPlayerHeartEssenceCount()
    {
        if (ItemSystem.ItemManager.Instance == null)
        {
            Debug.LogError("[GetPlayerHeartEssenceCount] ❌ ItemManager.Instance为空！");
            return 0;
        }
        
        // 查询润灵浆数量
        int count = ItemSystem.ItemManager.Instance.GetItemAmount(ITEM_ID_SPIRIT_ESSENCE);
        
        return count;
    }
    
    /// <summary>
    /// 获取宝物可以升到的最高等级（基于当前材料）
    /// </summary>
    public int GetMaxAffordableLevel(TreasureInstance treasure)
    {
        if (treasure == null) return treasure.Level;
        
        int availableMaterials = GetPlayerHeartEssenceCount();
        int currentLevel = treasure.Level;
        int maxLevel = treasure.MaxLevel;
        
        for (int targetLevel = currentLevel + 1; targetLevel <= maxLevel; targetLevel++)
        {
            // 🆕 使用带稀有度的成本计算
            int cost = CalculateTotalUpgradeCostWithRarity(treasure, targetLevel);
            if (cost > availableMaterials)
            {
                return targetLevel - 1;
            }
        }
        
        return maxLevel;
    }
    
    // ========================================
    // 🆕 赚金等级升级系统
    // ========================================
    
    /// <summary>
    /// 尝试升级宝物赚金等级（消耗金币）
    /// </summary>
    public bool TryUpgradeGoldLevel(TreasureInstance treasure, int levels = 1)
    {
        if (treasure == null)
        {
            Debug.LogError("[TreasureUpgradeManager] 宝物为空");
            return false;
        }
        
        if (DigManager.Instance == null || DigManager.Instance.Player == null)
        {
            Debug.LogError("[TreasureUpgradeManager] DigManager或Player为空");
            return false;
        }
        
        // 计算总消耗
        long totalCost = CalculateGoldLevelUpgradeCost(treasure, levels);
        
        // 检查玩家金币是否足够
        if (DigManager.Instance.Player.Gold < totalCost)
        {
            Debug.LogWarning($"[TreasureUpgradeManager] 金币不足！需要{totalCost}，当前{DigManager.Instance.Player.Gold}");
            return false;
        }
        
        // 扣除金币
        DigManager.Instance.Player.Gold -= totalCost;
        
        // 升级宝物赚金等级
        int oldLevel = treasure.GoldLevel;
        treasure.UpgradeGoldLevel(levels);
        
        // 保存数据
        DigManager.Instance.SavePlayerData();
        
        // 🆕 触发统一事件
        OnTreasureUpgraded?.Invoke(treasure);

        Debug.Log($"[TreasureUpgradeManager] 赚金等级升级成功！{treasure.Template?.treasureName} Lv.{oldLevel} → Lv.{treasure.GoldLevel}，消耗{totalCost}金币");
        return true;
    }
    
    /// <summary>
    /// 计算赚金等级升级总成本
    /// </summary>
    public long CalculateGoldLevelUpgradeCost(TreasureInstance treasure, int levels)
    {
        if (treasure == null) return 0;
        
        long totalCost = 0;
        for (int i = 0; i < levels; i++)
        {
            totalCost += TreasureMathSystem_GoldSpeed.GetGoldLevelUpgradeCost(
                treasure.GoldLevel + i,
                treasure.GetCurrentRarity()
            );
        }
        
        return totalCost;
    }
    
    /// <summary>
    /// 检查是否有足够金币升级赚金等级
    /// </summary>
    public bool CanAffordGoldLevelUpgrade(TreasureInstance treasure, int levels)
    {
        if (treasure == null || DigManager.Instance == null || DigManager.Instance.Player == null)
            return false;
        
        long cost = CalculateGoldLevelUpgradeCost(treasure, levels);
        return DigManager.Instance.Player.Gold >= cost;
    }
    
    /// <summary>
    /// 获取单级赚金等级升级成本
    /// </summary>
    public long GetGoldLevelUpgradeCost(TreasureInstance treasure)
    {
        if (treasure == null) return 0;
        
        return TreasureMathSystem_GoldSpeed.GetGoldLevelUpgradeCost(
            treasure.GoldLevel,
            treasure.GetCurrentRarity()
        );
    }
    
    // ========================================
    // 🆕 升星系统
    // ========================================
    
    /// <summary>
    /// 尝试升星（消耗灵魄和/或太初宝核）
    /// </summary>
    /// <param name="treasure">要升星的宝物</param>
    /// <param name="useEssence">消耗的灵魄数量</param>
    /// <param name="useUniversal">消耗的太初宝核数量</param>
    /// <param name="essenceItemID">灵魄道具ID</param>
    /// <param name="universalItemID">太初宝核道具ID</param>
    /// <returns>是否升星成功</returns>
    public bool TryUpgradeStar(TreasureInstance treasure, int useEssence, int useUniversal, int essenceItemID, int universalItemID)
    {
        if (treasure == null)
        {
            Debug.LogError("[TreasureUpgradeManager] 宝物为空");
            return false;
        }
        
        // 检查是否已满星
        if (treasure.Star >= 20)
        {
            Debug.LogWarning("[TreasureUpgradeManager] 宝物已达满星20星");
            return false;
        }
        
        // 检查道具数量
        int ownedEssence = ItemSystem.ItemManager.Instance?.GetItemAmount(essenceItemID) ?? 0;
        int ownedUniversal = ItemSystem.ItemManager.Instance?.GetItemAmount(universalItemID) ?? 0;
        
        if (useEssence > ownedEssence || useUniversal > ownedUniversal)
        {
            Debug.LogWarning($"[TreasureUpgradeManager] 道具数量不足！需要灵魄{useEssence}，拥有{ownedEssence}；需要太初宝核{useUniversal}，拥有{ownedUniversal}");
            return false;
        }
        
        // 记录升星前的数据
        int oldStar = treasure.Star;
        
        // 消耗道具
        if (useEssence > 0)
        {
            if (!ItemSystem.ItemManager.Instance.RemoveItem(essenceItemID, useEssence))
            {
                Debug.LogError($"[TreasureUpgradeManager] 消耗灵魄失败");
                return false;
            }
            Debug.Log($"[TreasureUpgradeManager] 消耗{treasure.Template?.treasureName}灵魄 x{useEssence}");
        }
        
        if (useUniversal > 0)
        {
            if (!ItemSystem.ItemManager.Instance.RemoveItem(universalItemID, useUniversal))
            {
                Debug.LogError($"[TreasureUpgradeManager] 消耗太初宝核失败");
                // 回退灵魄消耗
                if (useEssence > 0)
                {
                    ItemSystem.ItemManager.Instance.AddItem(essenceItemID, useEssence);
                }
                return false;
            }
            Debug.Log($"[TreasureUpgradeManager] 消耗太初宝核 x{useUniversal}");
        }
        
        // 直接升星
        treasure.Star++;
        
        // 保存数据
        if (DigManager.Instance != null && DigManager.Instance.Player != null)
        {
            DigManager.Instance.SavePlayerData();
            Debug.Log($"[TreasureUpgradeManager] ✅ 玩家数据已保存");
        }
        
        // 触发事件
        OnTreasureUpgraded?.Invoke(treasure);
        
        Debug.Log($"[TreasureUpgradeManager] ⭐ 升星成功！{treasure.Template?.treasureName} {oldStar}星 → {treasure.Star}星");
        
        return true;
    }
}

/// <summary>
/// 升级配置数据结构
/// </summary>
[System.Serializable]
public class TreasureLevelUpConfig
{
    public TreasureRarity Rarity;     // 🆕 宝物稀有度
    public int Level;
    public int HeartEssenceCost;
    public string Description;
}

/// <summary>
/// 突破配置数据结构
/// </summary>
[System.Serializable]
public class TreasureBreakthroughConfig
{
    public TreasureRarity Rarity;     // 🆕 宝物稀有度
    public int BreakthroughLevel;
    public int NewMaxLevel;
    public int ConcentrationDewCost;
    public int EmeraldHeartPearlCost;
    public string Description;
}
