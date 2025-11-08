using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 宝物概率显示管理器
/// 负责计算和显示当前地块的宝物稀有度概率
/// </summary>
public class TreasureProbabilityManager : MonoBehaviour
{
    [Header("概率按钮")]
    public Button probabilityButton; // 概率显示按钮
    public Image buttonBackground; // 按钮背景（用于设置稀有度颜色）
    public TMP_Text buttonRarityText; // 按钮上的稀有度文本
    public TMP_Text buttonProbabilityText; // 按钮上的概率文本
    
    [Header("概率弹窗")]
    public GameObject probabilityPopup; // 概率详情弹窗
    public Transform probabilityGrid; // 概率列表的Grid Layout Group
    public GameObject probabilityItemPrefab; // 概率条目预制体
    public Button closePopupButton; // 关闭弹窗按钮
    
    [Header("稀有度颜色配置")]
    public Color commonColor = new Color(0.8f, 0.8f, 0.8f, 1f); // 凡品：灰色
    public Color uncommonColor = new Color(0.4f, 0.8f, 0.4f, 1f); // 下品：绿色
    public Color rareColor = new Color(0.4f, 0.4f, 1f, 1f); // 中品：蓝色
    public Color epicColor = new Color(0.6f, 0.2f, 1f, 1f); // 上品：紫色
    public Color legendaryColor = new Color(1f, 0.5f, 0f, 1f); // 极品：橙色
    public Color immortalColor = new Color(1f, 0f, 0f, 1f); // 仙品：红色
    public Color perfectColor = new Color(1f, 1f, 0f, 1f); // 完美：金黄色
    public Color innateColor = new Color(0f, 0.8f, 0.4f, 1f); // 先天：玛瑙绿色
    public Color treasureColor = new Color(1f, 0.2f, 1f, 1f); // 至宝：品红色
    
    // 当前地块配置
    private GameConfig.LandGradeConfig currentLandConfig;
    
    // 稀有度概率数据
    private Dictionary<TreasureRarity, float> rarityProbabilities = new Dictionary<TreasureRarity, float>();
    
    // 物品掉落概率数据
    private List<ItemDropPreview> itemDropPreviews = new List<ItemDropPreview>();
    
    void Start()
    {
        SetupButtons();
        
        // 恢复弹窗的显示状态（如果之前是打开的）
        if (probabilityPopup != null)
        {
            bool shouldShowPopup = false;
            if (DigManager.Instance != null && DigManager.Instance.Player != null)
            {
                // 从玩家数据中获取弹窗显示状态
                shouldShowPopup = DigManager.Instance.Player.IsProbabilityPopupOpen;
            }
            
            probabilityPopup.SetActive(shouldShowPopup);
            
            if (shouldShowPopup)
            {
                Debug.Log("[TreasureProbabilityManager] 恢复概率弹窗显示状态");
                EnsurePopupOnTop();
                
                // 延迟一帧等待BoardSpawner设置地块配置
                StartCoroutine(RestorePopupAfterLandConfig());
            }
        }
    }
    
    private void SetupButtons()
    {
        if (probabilityButton != null)
        {
            probabilityButton.onClick.AddListener(ShowProbabilityPopup);
        }
        
        if (closePopupButton != null)
        {
            closePopupButton.onClick.AddListener(HideProbabilityPopup);
        }
    }
    
    /// <summary>
    /// 延迟恢复弹窗，等待地块配置设置完成
    /// </summary>
    private System.Collections.IEnumerator RestorePopupAfterLandConfig()
    {
        // 等待地块配置设置完成
        while (currentLandConfig == null)
        {
            yield return null;
        }
        
        Debug.Log("[TreasureProbabilityManager] 地块配置已设置，重新计算概率并填充网格");
        
        // 重新计算概率
        CalculateRarityProbabilities();
        CalculateItemDropProbabilities();
        UpdateProbabilityButton();
        
        // 填充概率网格
        PopulateProbabilityGrid();
        
        // 确保弹窗在最前面（在Board(Clone)之上）
        EnsurePopupOnTop();
        
        Debug.Log("[TreasureProbabilityManager] 弹窗恢复完成，已确保在最前面");
    }
    
    /// <summary>
    /// 设置当前地块配置并计算概率
    /// ⚠️ 注意：概率只应在此方法和RefreshProbabilities中重新计算
    /// </summary>
    /// <param name="landConfig">地块配置</param>
    public void SetLandConfig(GameConfig.LandGradeConfig landConfig)
    {
        currentLandConfig = landConfig;
        Debug.Log($"[TreasureProbabilityManager] 设置地块配置: {landConfig?.landName}");
        CalculateRarityProbabilities();
        CalculateItemDropProbabilities();
        UpdateProbabilityButton();
    }
    
    /// <summary>
    /// 刷新概率（当幸运值或黄道吉日变化时调用）
    /// ⚠️ 注意：概率只应在此方法和SetLandConfig中重新计算
    /// </summary>
    public void RefreshProbabilities()
    {
        if (currentLandConfig != null)
        {
            Debug.Log("[TreasureProbabilityManager] 刷新概率（幸运值或黄道吉日变化）");
            CalculateRarityProbabilities();
            CalculateItemDropProbabilities();
            UpdateProbabilityButton();
            
            // 如果弹窗已打开，更新网格显示
            if (probabilityPopup != null && probabilityPopup.activeInHierarchy)
            {
                PopulateProbabilityGrid();
            }
        }
    }
    
    /// <summary>
    /// 当地块生成完成时调用，确保弹窗在正确位置
    /// </summary>
    public void OnBoardGenerated()
    {
        // 如果弹窗是打开的，确保它在最前面
        if (probabilityPopup != null && probabilityPopup.activeInHierarchy)
        {
            EnsurePopupOnTop();
            Debug.Log("[TreasureProbabilityManager] 地块生成完成，已确保弹窗在最前面");
        }
    }
    
    /// <summary>
    /// 计算各稀有度的总概率
    /// </summary>
    private void CalculateRarityProbabilities()
    {
        Debug.Log($"[TreasureProbabilityManager] ========== 开始计算概率 ==========");
        Debug.Log($"[TreasureProbabilityManager] 地块: {currentLandConfig?.landName ?? "未知"}");
        
        rarityProbabilities.Clear();
        
        // 初始化所有稀有度概率为0
        foreach (TreasureRarity rarity in System.Enum.GetValues(typeof(TreasureRarity)))
        {
            rarityProbabilities[rarity] = 0f;
        }
        
        if (currentLandConfig?.treasureDrops == null)
        {
            Debug.LogWarning("[TreasureProbabilityManager] 当前地块配置为空或没有宝物配置");
            return;
        }
        
        // 确保所有宝物都已解析
        foreach (var drop in currentLandConfig.treasureDrops)
        {
            if (drop.treasure == null && !string.IsNullOrEmpty(drop.treasureID))
            {
                drop.ResolveTreasure();
            }
        }
        
        // 计算原始总概率
        float originalTotalProbability = 0f;
        var validDrops = currentLandConfig.treasureDrops.Where(drop => drop.treasure != null).ToList();
        
        Debug.Log($"[TreasureProbabilityManager] 原始宝物配置 ({validDrops.Count}个):");
        foreach (var drop in validDrops)
        {
            originalTotalProbability += drop.probability;
            Debug.Log($"[TreasureProbabilityManager]   {drop.treasure.treasureName} ({drop.treasure.Rarity}): {drop.probability:F4} ({drop.probability * 100:F2}%)");
        }
        Debug.Log($"[TreasureProbabilityManager] 原始总概率: {originalTotalProbability:F4} ({originalTotalProbability * 100:F2}%)");
        
        if (originalTotalProbability <= 0f)
        {
            Debug.LogWarning("[TreasureProbabilityManager] 总概率为0，无法计算稀有度概率");
            return;
        }
        
        // 🆕 使用新的统一概率系统获取最终概率
        string landID = DigManager.Instance?.CurrentLand?.LandID;
        var (finalTreasures, finalItems) = UnifiedProbabilitySystem.CalculateFinalProbabilities(currentLandConfig, landID);
        
        Debug.Log($"[TreasureProbabilityManager] 使用统一概率系统计算最终概率");
        Debug.Log($"[TreasureProbabilityManager] 统一系统返回宝物数量: {finalTreasures?.Count ?? 0}");
        
        // 🆕 调试：显示统一系统返回的宝物概率
        if (finalTreasures != null && finalTreasures.Count > 0)
        {
            Debug.Log($"[TreasureProbabilityManager] 统一系统返回的宝物概率:");
            foreach (var treasure in finalTreasures)
            {
                string treasureName = treasure.treasure?.treasureName ?? treasure.treasureID ?? "未知宝物";
                Debug.Log($"[TreasureProbabilityManager]   {treasureName}: {treasure.probability:F4} ({treasure.probability * 100:F2}%)");
            }
        }
        
        List<GameConfig.TreasureDropConfig> dropsToUse = finalTreasures ?? new List<GameConfig.TreasureDropConfig>();
        
        if (dropsToUse.Count == 0)
        {
            Debug.LogWarning("[TreasureProbabilityManager] 统一概率系统返回空列表，使用原始配置");
            if (currentLandConfig?.treasureDrops != null)
            {
                dropsToUse = currentLandConfig.treasureDrops.ToList();
            }
            else
            {
                Debug.LogError("[TreasureProbabilityManager] 原始配置也为空，无法计算概率");
                return;
            }
        }
        
        // 确保修正后的配置中所有宝物都已解析
        foreach (var drop in dropsToUse)
        {
            if (drop.treasure == null && !string.IsNullOrEmpty(drop.treasureID))
            {
                drop.ResolveTreasure();
            }
        }
        
        // 重新计算总概率（基于修正后的配置）
        float totalProbability = 0f;
        var modifiedValidDrops = dropsToUse.Where(drop => drop.treasure != null).ToList();
        
        Debug.Log($"[TreasureProbabilityManager] 修正后宝物配置 ({modifiedValidDrops.Count}个):");
        foreach (var drop in modifiedValidDrops)
        {
            totalProbability += drop.probability;
            Debug.Log($"[TreasureProbabilityManager]   {drop.treasure.treasureName} ({drop.treasure.Rarity}): {drop.probability:F4} ({drop.probability * 100:F2}%)");
        }
        Debug.Log($"[TreasureProbabilityManager] 修正后总概率: {totalProbability:F4} ({totalProbability * 100:F2}%)");
        
        if (totalProbability <= 0f)
        {
            Debug.LogWarning("[TreasureProbabilityManager] 修正后总概率为0，使用原始配置");
            modifiedValidDrops = validDrops;
            totalProbability = validDrops.Sum(drop => drop.probability);
        }
        
        // 计算每个稀有度的概率（基于修正后的配置）
        Debug.Log($"[TreasureProbabilityManager] 计算稀有度概率分布:");
        foreach (var drop in modifiedValidDrops)
        {
            TreasureRarity rarity = drop.treasure.Rarity;
            // 🆕 直接使用统一概率系统返回的概率（已经是最终概率）
            float probabilityPercentage = drop.probability * 100f; // 转换为百分比
            
            rarityProbabilities[rarity] += probabilityPercentage;
            Debug.Log($"[TreasureProbabilityManager]   {rarity}: +{probabilityPercentage:F2}% (累计: {rarityProbabilities[rarity]:F2}%)");
        }
        
        Debug.Log($"[TreasureProbabilityManager] ========== 概率计算完成 ==========");
        Debug.Log($"[TreasureProbabilityManager] 最终稀有度概率分布:");
        foreach (var kvp in rarityProbabilities)
        {
            if (kvp.Value > 0f)
            {
                Debug.Log($"[TreasureProbabilityManager]   {kvp.Key}: {kvp.Value:F2}%");
            }
        }
    }
    
    /// <summary>
    /// 计算物品掉落概率
    /// </summary>
    private void CalculateItemDropProbabilities()
    {
        Debug.Log($"[TreasureProbabilityManager] ========== 开始计算物品掉落概率 ==========");
        
        itemDropPreviews.Clear();
        
        if (currentLandConfig?.itemDrops == null || currentLandConfig.itemDrops.Count == 0)
        {
            Debug.Log("[TreasureProbabilityManager] 当前地块没有配置物品掉落");
            return;
        }
        
        Debug.Log($"[TreasureProbabilityManager] 地块: {currentLandConfig?.landName ?? "未知"}");
        Debug.Log($"[TreasureProbabilityManager] 物品掉落配置 ({currentLandConfig.itemDrops.Count}个):");
        
        // 获取物品掉落预览信息
        if (ItemDropManager.Instance != null)
        {
            itemDropPreviews = ItemDropManager.Instance.GetItemDropPreview(currentLandConfig);
            
            foreach (var preview in itemDropPreviews)
            {
                Debug.Log($"[TreasureProbabilityManager]   {preview.ItemName} ({preview.ItemRarity}): {preview.Probability:F4} ({preview.Probability * 100:F2}%) 数量:{preview.DropAmount}个");
            }
        }
        else
        {
            Debug.LogWarning("[TreasureProbabilityManager] ItemDropManager 不可用，无法获取物品掉落预览");
        }
        
        Debug.Log($"[TreasureProbabilityManager] ========== 物品掉落概率计算完成 ==========");
    }
    
    /// <summary>
    /// 更新概率按钮显示
    /// </summary>
    private void UpdateProbabilityButton()
    {
        if (probabilityButton == null) return;
        
        // 找到最高稀有度和其概率
        TreasureRarity highestRarity = GetHighestRarity();
        float highestProbability = rarityProbabilities[highestRarity];
        
        // 设置按钮颜色
        if (buttonBackground != null)
        {
            buttonBackground.color = GetRarityColor(highestRarity);
        }
        
        // 设置稀有度文本
        if (buttonRarityText != null)
        {
            buttonRarityText.text = GetRarityDisplayName(highestRarity);
        }
        
        // 设置概率文本
        if (buttonProbabilityText != null)
        {
            buttonProbabilityText.text = $"{highestProbability:F1}%";
        }
        
        Debug.Log($"[TreasureProbabilityManager] 按钮更新: {GetRarityDisplayName(highestRarity)} ({highestProbability:F1}%)");
    }
    
    /// <summary>
    /// 获取最高稀有度（按稀有度等级，不是按概率）
    /// </summary>
    private TreasureRarity GetHighestRarity()
    {
        // 按稀有度等级从高到低检查
        TreasureRarity[] rarityOrder = {
            TreasureRarity.至宝,
            TreasureRarity.先天,
            TreasureRarity.完美,
            TreasureRarity.仙品,
            TreasureRarity.极品,
            TreasureRarity.上品,
            TreasureRarity.中品,
            TreasureRarity.下品,
            TreasureRarity.凡品
        };
        
        // 找到概率大于0的最高稀有度
        foreach (TreasureRarity rarity in rarityOrder)
        {
            if (rarityProbabilities.ContainsKey(rarity) && rarityProbabilities[rarity] > 0f)
            {
                Debug.Log($"[TreasureProbabilityManager] 最高稀有度: {GetRarityDisplayName(rarity)} ({rarityProbabilities[rarity]:F1}%)");
                return rarity;
            }
        }
        
        // 如果没有找到任何有概率的稀有度，返回凡品
        Debug.LogWarning("[TreasureProbabilityManager] 没有找到任何有概率的稀有度，默认返回凡品");
        return TreasureRarity.凡品;
    }
    
    /// <summary>
    /// 根据稀有度获取颜色
    /// </summary>
    private Color GetRarityColor(TreasureRarity rarity)
    {
        return rarity switch
        {
            TreasureRarity.凡品 => commonColor,
            TreasureRarity.下品 => uncommonColor,
            TreasureRarity.中品 => rareColor,
            TreasureRarity.上品 => epicColor,
            TreasureRarity.极品 => legendaryColor,
            TreasureRarity.仙品 => immortalColor,
            TreasureRarity.完美 => perfectColor,
            TreasureRarity.先天 => innateColor,
            TreasureRarity.至宝 => treasureColor,
            _ => commonColor
        };
    }
    
    /// <summary>
    /// 获取稀有度显示名称
    /// </summary>
    private string GetRarityDisplayName(TreasureRarity rarity)
    {
        return rarity switch
        {
            TreasureRarity.凡品 => "凡品",
            TreasureRarity.下品 => "下品",
            TreasureRarity.中品 => "中品",
            TreasureRarity.上品 => "上品",
            TreasureRarity.极品 => "极品",
            TreasureRarity.仙品 => "仙品",
            TreasureRarity.完美 => "完美",
            TreasureRarity.先天 => "先天",
            TreasureRarity.至宝 => "至宝",
            _ => rarity.ToString()
        };
    }
    
    /// <summary>
    /// 显示概率详情弹窗
    /// </summary>
    public void ShowProbabilityPopup()
    {
        if (probabilityPopup != null)
        {
            probabilityPopup.SetActive(true);
            
            // 确保弹窗在Board后面（更高的sibling index，显示在最前）
            EnsurePopupOnTop();
            
            // 只刷新显示，不重新计算概率（概率只在SetLandConfig和RefreshProbabilities中计算）
            PopulateProbabilityGrid();
            
            // 保存弹窗状态到玩家数据
            if (DigManager.Instance != null && DigManager.Instance.Player != null)
            {
                DigManager.Instance.Player.IsProbabilityPopupOpen = true;
                DigManager.Instance.SavePlayerData();
            }
            
            Debug.Log("[TreasureProbabilityManager] 显示概率详情弹窗（使用已缓存的概率数据）");
        }
    }
    
    /// <summary>
    /// 确保弹窗显示在最前面
    /// </summary>
    private void EnsurePopupOnTop()
    {
        if (probabilityPopup == null) return;
        
        // 将弹窗移动到父对象的最后（最高层级）
        probabilityPopup.transform.SetAsLastSibling();
        Debug.Log($"[TreasureProbabilityManager] 弹窗已移动到最前面，索引：{probabilityPopup.transform.GetSiblingIndex()}");
    }
    
    /// <summary>
    /// 隐藏概率详情弹窗
    /// </summary>
    public void HideProbabilityPopup()
    {
        if (probabilityPopup != null)
        {
            probabilityPopup.SetActive(false);
            
            // 保存弹窗状态到玩家数据
            if (DigManager.Instance != null && DigManager.Instance.Player != null)
            {
                DigManager.Instance.Player.IsProbabilityPopupOpen = false;
                DigManager.Instance.SavePlayerData();
            }
            
            Debug.Log("[TreasureProbabilityManager] 隐藏概率详情弹窗");
        }
    }
    
    /// <summary>
    /// 应用黄道吉日修正（使用智能概率系统）
    /// </summary>
    private float ApplyAuspiciousDayModifier(float originalProbability)
    {
        // 获取黄道吉日管理器
        var auspiciousDayManager = AuspiciousDayManager.Instance;
        if (auspiciousDayManager == null)
        {
            Debug.LogWarning("[TreasureProbabilityManager] 找不到AuspiciousDayManager，使用原始概率");
            return originalProbability;
        }
        
        // 使用新的智能概率系统
        if (currentLandConfig != null)
        {
            var modifiedDrops = auspiciousDayManager.ApplySmartProbabilityModifier(currentLandConfig);
            if (modifiedDrops != null && modifiedDrops.Count > 0)
            {
                // 重新计算概率（基于修正后的掉落配置）
                return RecalculateProbabilityFromModifiedDrops(modifiedDrops, originalProbability);
            }
        }
        
        return originalProbability;
    }
    
    /// <summary>
    /// 从修正后的掉落配置重新计算概率
    /// </summary>
    private float RecalculateProbabilityFromModifiedDrops(List<GameConfig.TreasureDropConfig> modifiedDrops, float originalProbability)
    {
        // 这里可以根据需要实现更复杂的概率重计算逻辑
        // 目前先返回原始概率，实际的概率修正会在CalculateRarityProbabilities中处理
        return originalProbability;
    }
    
    /// <summary>
    /// 填充概率网格
    /// </summary>
    private void PopulateProbabilityGrid()
    {
        Debug.Log($"[TreasureProbabilityManager] ========== 填充概率网格 ==========");
        
        if (probabilityGrid == null || probabilityItemPrefab == null) 
        {
            Debug.LogError("[TreasureProbabilityManager] 概率网格或预制体为空");
            return;
        }
        
        // 清空现有条目
        int childCount = probabilityGrid.childCount;
        Debug.Log($"[TreasureProbabilityManager] 清空现有条目: {childCount}个");
        foreach (Transform child in probabilityGrid)
        {
            Destroy(child.gameObject);
        }
        
        // 按照稀有度顺序创建条目
        TreasureRarity[] rarityOrder = {
            TreasureRarity.凡品,
            TreasureRarity.下品,
            TreasureRarity.中品,
            TreasureRarity.上品,
            TreasureRarity.极品,
            TreasureRarity.仙品,
            TreasureRarity.完美,
            TreasureRarity.先天,
            TreasureRarity.至宝
        };
        
        Debug.Log($"[TreasureProbabilityManager] 创建概率条目:");
        
        // 先显示宝物稀有度概率
        foreach (TreasureRarity rarity in rarityOrder)
        {
            float probability = rarityProbabilities.ContainsKey(rarity) ? rarityProbabilities[rarity] : 0f;
            Debug.Log($"[TreasureProbabilityManager]   {rarity}: {probability:F2}%");
            
            GameObject item = Instantiate(probabilityItemPrefab, probabilityGrid);
            SetupProbabilityItem(item, rarity, probability);
        }
        
        // 显示物品掉落概率
        if (itemDropPreviews.Count > 0)
        {
            Debug.Log($"[TreasureProbabilityManager] 创建物品掉落条目:");
            
            foreach (var preview in itemDropPreviews)
            {
                Debug.Log($"[TreasureProbabilityManager]   {preview.ItemName}: {preview.Probability * 100:F2}%");
                
                GameObject item = Instantiate(probabilityItemPrefab, probabilityGrid);
                SetupItemDropProbabilityItem(item, preview);
            }
        }
        
        Debug.Log($"[TreasureProbabilityManager] ========== 概率网格填充完成 ==========");
    }
    
    /// <summary>
    /// 设置概率条目
    /// </summary>
    private void SetupProbabilityItem(GameObject item, TreasureRarity rarity, float probability)
    {
        Debug.Log($"[TreasureProbabilityManager] 设置概率项: {rarity} = {probability:F2}%");
        
        // 查找子组件
        Image backgroundImage = item.GetComponent<Image>();
        TMP_Text rarityText = item.transform.Find("RarityText")?.GetComponent<TMP_Text>();
        TMP_Text probabilityText = item.transform.Find("ProbabilityText")?.GetComponent<TMP_Text>();
        
        // 设置背景颜色
        if (backgroundImage != null)
        {
            Color color = GetRarityColor(rarity);
            color.a = 1.0f; // 完全不透明
            backgroundImage.color = color;
            Debug.Log($"[TreasureProbabilityManager]   背景颜色: {color}");
        }
        
        // 设置稀有度文本
        if (rarityText != null)
        {
            string rarityName = GetRarityDisplayName(rarity);
            rarityText.text = rarityName;
            rarityText.color = Color.white; // 统一使用白色
            Debug.Log($"[TreasureProbabilityManager]   稀有度文本: {rarityName}");
        }
        
        // 设置概率文本
        if (probabilityText != null)
        {
            string probText = $"{probability:F1}%";
            probabilityText.text = probText;
            probabilityText.color = Color.white; // 统一使用白色
            Debug.Log($"[TreasureProbabilityManager]   概率文本: {probText}");
        }
    }
    
    /// <summary>
    /// 设置物品掉落概率条目
    /// </summary>
    private void SetupItemDropProbabilityItem(GameObject item, ItemDropPreview preview)
    {
        Debug.Log($"[TreasureProbabilityManager] 设置物品掉落项: {preview.ItemName} = {preview.Probability * 100:F2}%");
        
        // 查找子组件
        Image backgroundImage = item.GetComponent<Image>();
        TMP_Text rarityText = item.transform.Find("RarityText")?.GetComponent<TMP_Text>();
        TMP_Text probabilityText = item.transform.Find("ProbabilityText")?.GetComponent<TMP_Text>();
        
        // 设置背景颜色（根据物品稀有度）
        if (backgroundImage != null)
        {
            Color color = GetItemRarityColor(preview.ItemRarity);
            color.a = 1.0f; // 完全不透明
            backgroundImage.color = color;
            Debug.Log($"[TreasureProbabilityManager]   背景颜色: {color}");
        }
        
        // 设置物品名称文本
        if (rarityText != null)
        {
            string itemText = $"{preview.ItemName}\n({preview.DropAmount}个)";
            rarityText.text = itemText;
            rarityText.color = Color.white;
            Debug.Log($"[TreasureProbabilityManager]   物品文本: {itemText}");
        }
        
        // 设置概率文本
        if (probabilityText != null)
        {
            string probText = $"{preview.Probability * 100:F1}%";
            probabilityText.text = probText;
            probabilityText.color = Color.white;
            Debug.Log($"[TreasureProbabilityManager]   概率文本: {probText}");
        }
    }
    
    /// <summary>
    /// 根据物品稀有度获取颜色
    /// </summary>
    private Color GetItemRarityColor(string rarity)
    {
        return rarity switch
        {
            "Common" => commonColor,
            "Uncommon" => uncommonColor,
            "Rare" => rareColor,
            "Epic" => epicColor,
            "Legendary" => legendaryColor,
            _ => commonColor
        };
    }
    
    /// <summary>
    /// 当对象被销毁时清理资源
    /// </summary>
    private void OnDestroy()
    {
        if (probabilityButton != null)
        {
            probabilityButton.onClick.RemoveAllListeners();
        }
        
        if (closePopupButton != null)
        {
            closePopupButton.onClick.RemoveAllListeners();
        }
    }
}
