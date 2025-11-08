using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DetailPanel_Treasure : MonoBehaviour
{
    [Header("UI元素")]
    public Image treasureIcon; // 宝物完整sprite
    public Image treasureIconBack; // 宝物背景（TreasureIcon_back）
    public TMP_Text treasureName; // 宝物名称
    public Image treasureRarityIcon; // 宝物稀有度对应icon
    public TMP_Text treasureRarityText; // 宝物稀有度text
    public TMP_Text treasureLevel; // 宝物等级（仅等级数值）
    public TMP_Text treasurePassiveIncome; // 宝物收入（仅数值）
    public TMP_Text treasureValue; // 宝物价值（仅数值）
    
    [Header("🆕 GoldMaking系统UI")]
    public TMP_Text goldMakingText; // 金币收入显示 (GoldText)
    public TMP_Text netWorthText; // 身价显示
    public TMP_Text treasureQuality; // 品质显示
    public TMP_Text treasureStar; // 星级显示
    
    [Header("🆕 光效系统")]
    public ParticleSystem glowEffect; // 宝物背后的光效粒子特效
    public GameObject glowEffectRoot; // 光效根物体（如果需要单独控制）
    
    [Header("经验值系统UI")]
    public TMP_Text currentLevelText; // 当前等级文本
    public TMP_Text nextLevelText; // 下一等级文本
    public TMP_Text expRequiredText; // 升级所需经验值文本
    public TMP_Text currentExpText; // 当前经验值文本
    public Image expProgressFill; // 经验值进度条填充
    
    [Header("按钮")]
    public Button clearButton; // 清除按钮
    public Button replaceButton; // 替换按钮
    public Button closeButton; // 关闭按钮
    
    [Header("面板控制")]
    public GameObject panelRoot; // 面板根物体（用于显示/隐藏）
    
    // 当前显示的宝物数据
    private TreasureInstance currentTreasure;
    
    // 🆕 存储展台索引，用于从PlayerData获取最新数据
    private int showcaseIndex = -1;
    
    // 按钮事件回调
    private Action onCloseCallback;
    private Action onReplaceCallback;
    private Action onClearCallback;
    
    void Start()
    {
        // 确保面板初始状态为隐藏
        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
        
        // 订阅玩家数据变化事件，实时更新宝物信息
        DigManager.OnPlayerDataChanged += OnPlayerDataChanged;
    }
    
    /// <summary>
    /// 玩家数据变化时的事件处理
    /// </summary>
    private void OnPlayerDataChanged()
    {
        // 如果当前有显示的宝物且面板处于活跃状态，则更新UI
        if (currentTreasure != null && panelRoot != null && panelRoot.activeInHierarchy)
        {
            // 🔧 关键修复：从PlayerData重新获取最新的宝物数据
            RefreshTreasureDataFromPlayerData();
            
            UpdateUI();
            Debug.Log("[DetailPanel_Treasure] 玩家数据变化，已更新宝物详情面板");
        }
    }
    
    /// <summary>
    /// 🆕 从PlayerData重新获取最新的宝物数据（确保数据是最新的）
    /// </summary>
    private void RefreshTreasureDataFromPlayerData()
    {
        if (showcaseIndex < 0 || DigManager.Instance?.Player == null)
        {
            Debug.LogWarning("[DetailPanel_Treasure] showcaseIndex无效或Player数据为空，跳过数据刷新");
            return;
        }
        
        var playerData = DigManager.Instance.Player;
        
        // 检查展台索引是否有效
        if (showcaseIndex >= playerData.Showcases.Count)
        {
            Debug.LogWarning($"[DetailPanel_Treasure] showcaseIndex({showcaseIndex})超出范围，Showcases数量: {playerData.Showcases.Count}");
            return;
        }
        
        // 🔧 从PlayerData.Showcases获取最新的宝物实例
        var latestTreasure = playerData.Showcases[showcaseIndex];
        
        if (latestTreasure != null && latestTreasure.Template != null)
        {
            // 如果宝物ID相同，说明是同一个宝物，更新引用
            if (currentTreasure?.TreasureID == latestTreasure.TreasureID)
            {
                currentTreasure = latestTreasure;
                Debug.Log($"[DetailPanel_Treasure] ✅ 已刷新宝物数据: {latestTreasure.Template.treasureName}, " +
                         $"等级: {latestTreasure.Level}, 经验: {latestTreasure.Exp}, " +
                         $"品质: {latestTreasure.Quality}, 星级: {latestTreasure.Star}");
            }
            else
            {
                Debug.LogWarning($"[DetailPanel_Treasure] 宝物ID不匹配，当前: {currentTreasure?.TreasureID}, 最新: {latestTreasure.TreasureID}");
            }
        }
        else
        {
            Debug.LogWarning($"[DetailPanel_Treasure] 展台位置{showcaseIndex}的宝物为空或无效");
        }
    }
    
    /// <summary>
    /// 组件销毁时取消事件订阅
    /// </summary>
    private void OnDestroy()
    {
        // 取消事件订阅，避免内存泄漏
        DigManager.OnPlayerDataChanged -= OnPlayerDataChanged;
    }
    
    /// <summary>
    /// 设置宝物数据并更新UI显示
    /// </summary>
    /// <param name="treasure">要显示的宝物实例</param>
    /// <param name="showcaseIdx">🆕 宝物在展台中的索引（用于后续刷新最新数据）</param>
    public void SetTreasureData(TreasureInstance treasure, int showcaseIdx = -1)
    {
        if (treasure == null || treasure.Template == null)
        {
            Debug.LogError("传入的宝物数据为空！");
            return;
        }
        
        currentTreasure = treasure;
        showcaseIndex = showcaseIdx; // 🆕 存储展台索引
        
        Debug.Log($"[DetailPanel_Treasure] 设置宝物数据: {treasure.Template.treasureName}, " +
                 $"展台索引: {showcaseIdx}, 等级: {treasure.Level}, 经验: {treasure.Exp}");
        
        UpdateUI();
    }
    
    /// <summary>
    /// 设置按钮事件回调
    /// </summary>
    /// <param name="onClose">关闭按钮回调</param>
    /// <param name="onReplace">替换按钮回调</param>
    /// <param name="onClear">清除按钮回调</param>
    public void SetupButtons(Action onClose, Action onReplace, Action onClear)
    {
        onCloseCallback = onClose;
        onReplaceCallback = onReplace;
        onClearCallback = onClear;
        
        // 移除之前的监听器
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(() => onCloseCallback?.Invoke());
        }
        
        if (replaceButton != null)
        {
            replaceButton.onClick.RemoveAllListeners();
            replaceButton.onClick.AddListener(() => onReplaceCallback?.Invoke());
        }
        
        if (clearButton != null)
        {
            clearButton.onClick.RemoveAllListeners();
            clearButton.onClick.AddListener(() => onClearCallback?.Invoke());
        }
    }
    
    /// <summary>
    /// 显示面板
    /// </summary>
    public void ShowPanel()
    {
        if (panelRoot != null)
        {
            panelRoot.SetActive(true);
        }
        else
        {
            Debug.LogError("panelRoot未设置！");
        }
    }
    
    /// <summary>
    /// 隐藏面板
    /// </summary>
    public void HidePanel()
    {
        if (panelRoot != null)
        {
            panelRoot.SetActive(false);
        }
    }
    
    /// <summary>
    /// 更新UI元素显示
    /// </summary>
    private void UpdateUI()
    {
        if (currentTreasure == null || currentTreasure.Template == null)
            return;
        
        var template = currentTreasure.Template;
        
        // 设置宝物图标
        if (treasureIcon != null)
        {
            treasureIcon.sprite = template.FullSprite;
        }
        
        // 设置宝物名称
        if (treasureName != null)
        {
            treasureName.text = template.treasureName;
        }
        
        // 🔧 使用当前实际稀有度（考虑升阶）
        // 设置稀有度文本
        if (treasureRarityText != null)
        {
            treasureRarityText.text = currentTreasure.GetCurrentRarity().GetDisplayName();
        }
        
        // 设置宝物等级
        if (treasureLevel != null)
        {
            treasureLevel.text = currentTreasure.Level.ToString();
        }
        
        // 设置被动收入
        if (treasurePassiveIncome != null)
        {
            // 🔧 修复：使用TreasureInstance的GetIncomePerVisitor方法（考虑等级、品质、星级）
            float actualIncome = currentTreasure.GetTreasureIncome_WithoutShowcase();
            treasurePassiveIncome.text = actualIncome.ToString("F2");
        }
        
        // 设置宝物价值
        if (treasureValue != null)
        {
            // 🔧 修复：使用TreasureInstance的GetActualValue方法（考虑等级、品质、星级）
            int actualValue = currentTreasure.GetActualValue();
            treasureValue.text = actualValue.ToString();
        }
        
        // 🔧 使用当前实际稀有度（考虑升阶）
        TreasureRarity currentRarity = currentTreasure.GetCurrentRarity();
        
        // 设置稀有度图标
        if (treasureRarityIcon != null)
        {
            treasureRarityIcon.sprite = GetRarityIcon(currentRarity);
        }
        
        // 设置背景颜色
        if (treasureIconBack != null && GameConfigManager.Instance != null)
        {
            Color rarityColor = GameConfigManager.Instance.GetRarityColor(currentRarity);
            treasureIconBack.color = rarityColor;
            Debug.Log($"[DetailPanel_Treasure] 设置背景颜色: {currentRarity} -> {rarityColor}");
        }
        
        // 🆕 设置GoldMaking金币收入（与被动收入相同）
        if (goldMakingText != null)
        {
            float actualIncome = currentTreasure.GetTreasureIncome_WithoutShowcase();
            goldMakingText.text = $"{actualIncome:F2}";
            Debug.Log($"[DetailPanel_Treasure] 设置金币收入: {actualIncome:F2}");
        }
        
        // 🆕 设置身价显示
        if (netWorthText != null)
        {
            int actualValue = currentTreasure.GetActualValue();
            netWorthText.text = NetWorthFormatter.FormatNetWorth(actualValue);
            Debug.Log($"[DetailPanel_Treasure] 设置身价: {actualValue}");
        }
        
        // 🆕 设置品质显示
        if (treasureQuality != null)
        {
            treasureQuality.text = $"品质: {currentTreasure.Quality}";
            Debug.Log($"[DetailPanel_Treasure] 设置品质: {currentTreasure.Quality}");
        }
        
        // 🆕 设置星级显示
        if (treasureStar != null)
        {
            treasureStar.text = $"★{currentTreasure.Star}";
            Debug.Log($"[DetailPanel_Treasure] 设置星级: {currentTreasure.Star}");
        }
        
        // 🆕 更新光效
        UpdateGlowEffect(currentRarity);
        
        // 更新经验值系统UI
        UpdateExpSystemUI();
    }
    
    /// <summary>
    /// 更新经验值系统UI
    /// </summary>
    private void UpdateExpSystemUI()
    {
        if (currentTreasure == null) return;
        
        // 更新当前等级
        if (currentLevelText != null)
        {
            currentLevelText.text = $"Lv.{currentTreasure.Level}";
        }
        
        // 更新下一等级
        if (nextLevelText != null)
        {
            nextLevelText.text = $"Lv.{currentTreasure.Level + 1}";
        }
        
        // 获取当前等级的经验值信息
        int currentExp = currentTreasure.GetCurrentLevelExp();
        int expRequired = currentTreasure.GetExpRequiredForNextLevel();
        
        // 更新经验值文本显示
        if (currentExpText != null)
        {
            currentExpText.text = $"{currentExp}/{expRequired} EXP";
        }
        
        // 更新升级所需经验值（用于调试或其他用途）
        if (expRequiredText != null)
        {
            expRequiredText.text = $"{currentExp}/{expRequired} EXP";
        }
        
        // 更新经验值进度条
        if (expProgressFill != null)
        {
            float progress = currentTreasure.GetExpProgressForCurrentLevel();
            expProgressFill.fillAmount = progress;
            
            Debug.Log($"[DetailPanel_Treasure] 更新经验值进度: {currentExp}/{expRequired} EXP, 进度: {progress:F2}");
        }
    }
    
    /// <summary>
    /// 获取稀有度对应的图标
    /// </summary>
    /// <param name="rarity">稀有度</param>
    /// <returns>对应的图标Sprite</returns>
    private Sprite GetRarityIcon(TreasureRarity rarity)
    {
        // 使用GameConfigManager获取稀有度图标（与其他地方保持一致）
        if (GameConfigManager.Instance != null)
        {
            Sprite rarityIcon = GameConfigManager.Instance.GetRarityBackgroundTag(rarity);
            
            if (rarityIcon != null)
            {
                Debug.Log($"[DetailPanel_Treasure] 成功加载稀有度图标: {rarity}");
            }
            else
            {
                Debug.LogWarning($"[DetailPanel_Treasure] 无法加载稀有度图标: {rarity}");
            }
            
            return rarityIcon;
        }
        else
        {
            Debug.LogError("[DetailPanel_Treasure] GameConfigManager实例为空，无法获取稀有度图标");
            return null;
        }
    }
    
    /// <summary>
    /// 获取稀有度的显示名称
    /// </summary>
    /// <param name="rarity">稀有度</param>
    /// <returns>显示名称</returns>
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
    /// 🆕 更新宝物背后的光效
    /// </summary>
    /// <param name="rarity">宝物稀有度</param>
    private void UpdateGlowEffect(TreasureRarity rarity)
    {
        if (glowEffect == null)
        {
            // 如果没有指定光效组件，尝试自动查找
            glowEffect = GetComponentInChildren<ParticleSystem>();
            
            if (glowEffect == null)
            {
                Debug.LogWarning("[DetailPanel_Treasure] 未找到光效粒子特效组件");
                return;
            }
        }
        
        // 激活光效
        if (glowEffectRoot != null)
        {
            glowEffectRoot.SetActive(true);
        }
        
        // 获取稀有度对应的颜色
        if (GameConfigManager.Instance == null)
        {
            Debug.LogError("[DetailPanel_Treasure] GameConfigManager实例为空！");
            return;
        }
        
        Color rarityColor = GameConfigManager.Instance.GetRarityColor(rarity);
        Debug.Log($"[DetailPanel_Treasure] 更新光效颜色: {rarity} -> {rarityColor}");
        
        // 设置主粒子系统的颜色
        SetParticleSystemColor(glowEffect, rarityColor, rarity);
        
        // 设置所有子粒子系统的颜色
        ParticleSystem[] childParticleSystems = glowEffect.GetComponentsInChildren<ParticleSystem>();
        Debug.Log($"[DetailPanel_Treasure] 找到 {childParticleSystems.Length} 个子粒子系统");
        
        foreach (ParticleSystem childPS in childParticleSystems)
        {
            if (childPS != glowEffect) // 跳过主粒子系统
            {
                SetParticleSystemColor(childPS, rarityColor, rarity);
            }
        }
        
        // 播放粒子特效
        if (!glowEffect.isPlaying)
        {
            glowEffect.Play();
            Debug.Log("[DetailPanel_Treasure] 开始播放光效");
        }
    }
    
    /// <summary>
    /// 🆕 设置单个粒子系统的颜色
    /// </summary>
    private void SetParticleSystemColor(ParticleSystem particleSystem, Color rarityColor, TreasureRarity rarity)
    {
        if (particleSystem == null) return;
        
        var main = particleSystem.main;
        
        // 如果是至宝（最高稀有度），使用特殊的彩虹效果
        if (rarity == TreasureRarity.至宝)
        {
            Debug.Log($"[DetailPanel_Treasure] 检测到至宝，设置彩虹渐变效果: {particleSystem.name}");
            // 至宝使用渐变颜色（从白色到彩虹色）
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new GradientColorKey[] { 
                    new GradientColorKey(Color.white, 0.0f),
                    new GradientColorKey(rarityColor, 0.5f),
                    new GradientColorKey(Color.HSVToRGB(0.8f, 1f, 1f), 1.0f)
                },
                new GradientAlphaKey[] { 
                    new GradientAlphaKey(1.0f, 0.0f),
                    new GradientAlphaKey(1.0f, 1.0f)
                }
            );
            main.startColor = gradient;
        }
        else
        {
            // 普通稀有度使用纯色
            main.startColor = rarityColor;
        }
        
        Debug.Log($"[DetailPanel_Treasure] 粒子系统 {particleSystem.name} 颜色设置完成");
    }
}