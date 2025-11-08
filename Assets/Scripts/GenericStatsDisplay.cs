using UnityEngine;
using TMPro;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 通用的数据显示类型枚举
/// </summary>
public enum StatDisplayType
{
    // ========== 基础数据 ==========
    CurrentGold,              // 当前金币
    CurrentStamina,           // 当前体力
    NetWorth,                 // 身价
    Merit,                    // 功德值
    
    // ========== 赚金速度相关 ==========
    TotalIncomePerSecond,     // 每秒总赚金速度（最终值）
    TreasureBaseIncome,       // 宝物总赚金速度（不含展台）
    TreasureShowcaseIncome,   // 宝物总赚金速度（含展台倍率）
    ShowcaseFixedIncome,      // 展台单独赚金速度总和
    
    // ========== 院子系统 ==========
    YardProsperity,           // 院子繁荣度（吸引力）
    YardMultiplier,           // 院子倍率加成
    
    // ========== 访客系统 ==========
    VisitorCount,             // 访客数量（当前/上限）
    VisitorMax,               // 访客上限
    VisitorCurrent,           // 当前访客数
    
    // ========== 宝物统计 ==========
    TreasureCount,            // 宝物总数量
    ShowcaseTreasureCount,    // 展台上的宝物数量
    
    // ========== 展台相关 ==========
    ShowcaseSlotCount,        // 展台槽位数量
    ShowcaseUnlockedCount,    // 已解锁的展台数量
    
    // 可以继续扩展更多类型...
}

/// <summary>
/// 单个数据显示项的配置
/// </summary>
[System.Serializable]
public class StatDisplayItem
{
    [Tooltip("要显示的数据类型")]
    public StatDisplayType statType;
    
    [Tooltip("显示用的TextMeshProUGUI组件")]
    public TextMeshProUGUI textComponent;
    
    [Tooltip("显示前缀（如：'金币: '）")]
    public string prefix = "";
    
    [Tooltip("显示后缀（如：'/秒'）")]
    public string suffix = "";
    
    [Tooltip("是否使用数字格式化（1000 -> 1K）")]
    public bool useNumberFormat = true;
}

/// <summary>
/// 通用数据显示组件
/// 可以灵活配置显示任意玩家数据
/// </summary>
public class GenericStatsDisplay : MonoBehaviour, IUIRefreshable
{
    [Header("显示配置")]
    [Tooltip("要显示的数据项列表")]
    public List<StatDisplayItem> displayItems = new List<StatDisplayItem>();
    
    [Header("更新设置")]
    [Tooltip("是否启用自动刷新")]
    public bool enableAutoRefresh = true;
    
    private PersonalYardDecorDatabase yardDb;
    private PersonalEquipDatabase equipDb;
    
    // 🔥 性能优化：缓存系统
    private Dictionary<StatDisplayType, string> _cachedValues = new Dictionary<StatDisplayType, string>();
    private Dictionary<StatDisplayType, bool> _isDirty = new Dictionary<StatDisplayType, bool>();
    private Dictionary<TreasureInstance, int> _showcaseIndexCache = null;
    private bool _showcaseIndexCacheDirty = true;
    
    void Start()
    {
        // 加载数据库
        yardDb = Resources.Load<PersonalYardDecorDatabase>("Data/PersonalYardDecorDatabase");
        equipDb = Resources.Load<PersonalEquipDatabase>("Data/PersonalEquipDatabase");
        
        if (yardDb == null)
        {
            Debug.LogWarning("[GenericStatsDisplay] 无法加载PersonalYardDecorDatabase");
        }
        
        if (equipDb == null)
        {
            Debug.LogWarning("[GenericStatsDisplay] 无法加载PersonalEquipDatabase");
        }
        
        // 🔥 订阅数据变化事件
        DigManager.OnPlayerDataChanged += OnPlayerDataChanged;
        
        // 等待管理器初始化后注册
        if (enableAutoRefresh)
        {
            StartCoroutine(InitializeAfterManagers());
        }
        else
        {
            // 如果不启用自动刷新，至少执行一次初始更新
            StartCoroutine(InitialUpdate());
        }
    }
    
    private System.Collections.IEnumerator InitializeAfterManagers()
    {
        // 等待DigManager实例存在
        while (DigManager.Instance == null)
        {
            yield return null;
        }
        
        // 等待Player数据加载
        while (DigManager.Instance.Player == null)
        {
            yield return null;
        }
        
        // 等待UIRefreshManager创建
        while (UIRefreshManager.Instance == null)
        {
            yield return null;
        }
        
        // 注册到UI刷新管理器
        UIRefreshManager.Instance.RegisterUI(this);
        
        // 初始更新
        UpdateAllStats();
    }
    
    private System.Collections.IEnumerator InitialUpdate()
    {
        // 等待DigManager和Player数据
        while (DigManager.Instance == null || DigManager.Instance.Player == null)
        {
            yield return null;
        }
        
        // 执行一次更新
        UpdateAllStats();
    }
    
    void OnDestroy()
    {
        // 🔥 取消订阅数据变化事件
        DigManager.OnPlayerDataChanged -= OnPlayerDataChanged;
        
        // 注销UI刷新管理器
        if (enableAutoRefresh && UIRefreshManager.Instance != null)
        {
            UIRefreshManager.Instance.UnregisterUI(this);
        }
    }
    
    /// <summary>
    /// 实现IUIRefreshable接口 - 由UIRefreshManager调用
    /// </summary>
    public void RefreshUI()
    {
        // 🔥 只在有脏数据时才更新
        if (HasDirtyData())
        {
            UpdateAllStats();
        }
    }
    
    /// <summary>
    /// 手动刷新所有统计信息
    /// </summary>
    public void ManualRefresh()
    {
        UpdateAllStats();
    }
    
    // ========================================
    // 🔥 缓存管理方法
    // ========================================
    
    /// <summary>
    /// 当玩家数据变化时调用
    /// </summary>
    private void OnPlayerDataChanged()
    {
        // 标记所有缓存失效
        MarkAllDirty();
        
        // 如果启用自动刷新，会在下次 RefreshUI 时更新
        // 不需要立即更新，节省性能
    }
    
    /// <summary>
    /// 标记所有缓存为脏（需要重新计算）
    /// </summary>
    public void MarkAllDirty()
    {
        foreach (var key in _isDirty.Keys.ToList())
        {
            _isDirty[key] = true;
        }
        _showcaseIndexCacheDirty = true;
    }
    
    /// <summary>
    /// 标记特定类型的缓存为脏
    /// </summary>
    public void MarkDirty(StatDisplayType statType)
    {
        if (_isDirty.ContainsKey(statType))
        {
            _isDirty[statType] = true;
        }
        
        // 如果是展台相关，也标记索引缓存
        if (statType == StatDisplayType.TreasureShowcaseIncome ||
            statType == StatDisplayType.ShowcaseFixedIncome)
        {
            _showcaseIndexCacheDirty = true;
        }
    }
    
    /// <summary>
    /// 检查是否有脏数据需要更新
    /// </summary>
    private bool HasDirtyData()
    {
        foreach (var item in displayItems)
        {
            if (!_isDirty.ContainsKey(item.statType) || _isDirty[item.statType])
            {
                return true;
            }
        }
        return false;
    }
    
    /// <summary>
    /// 🔥 构建展台索引缓存（一次性O(n)操作，避免O(n²)）
    /// </summary>
    private void BuildShowcaseIndexCache(PlayerData player)
    {
        if (_showcaseIndexCache == null)
        {
            _showcaseIndexCache = new Dictionary<TreasureInstance, int>();
        }
        else
        {
            _showcaseIndexCache.Clear();
        }
        
        if (player.Showcases != null)
        {
            for (int i = 0; i < player.Showcases.Count; i++)
            {
                var treasure = player.Showcases[i];
                if (treasure != null)
                {
                    _showcaseIndexCache[treasure] = i;
                }
            }
        }
        
        _showcaseIndexCacheDirty = false;
    }
    
    /// <summary>
    /// 更新所有配置的统计信息
    /// </summary>
    private void UpdateAllStats()
    {
        // 检查DigManager是否存在
        if (DigManager.Instance == null || DigManager.Instance.Player == null)
        {
            SetDefaultTexts();
            return;
        }
        
        var player = DigManager.Instance.Player;
        
        // 遍历所有显示项并更新
        foreach (var item in displayItems)
        {
            if (item.textComponent != null)
            {
                string value = CalculateStatValue(player, item.statType, item.useNumberFormat);
                item.textComponent.text = item.prefix + value + item.suffix;
            }
        }
    }
    
    /// <summary>
    /// 根据数据类型计算并返回对应的值（字符串格式）
    /// </summary>
    private string CalculateStatValue(PlayerData player, StatDisplayType statType, bool useFormat)
    {
        switch (statType)
        {
            // ========== 基础数据 ==========
            case StatDisplayType.CurrentGold:
                return FormatNumber(player.Gold, useFormat);
                
            case StatDisplayType.CurrentStamina:
                {
                    int stamina = player.GetTotalStamina(equipDb);
                    return stamina.ToString();
                }
                
            case StatDisplayType.NetWorth:
                return FormatNumber(player.NetWorth, useFormat);
                
            case StatDisplayType.Merit:
                return FormatNumber(player.Merit, useFormat);
            
            // ========== 赚金速度相关 ==========
            case StatDisplayType.TotalIncomePerSecond:
                {
                    float income = CalculateTotalIncomePerSecond(player);
                    return FormatNumber(income, useFormat);
                }
                
            case StatDisplayType.TreasureBaseIncome:
                {
                    float income = CalculateTreasureBaseIncome(player);
                    return FormatNumber(income, useFormat);
                }
                
            case StatDisplayType.TreasureShowcaseIncome:
                {
                    float income = CalculateTreasureShowcaseIncome(player);
                    return FormatNumber(income, useFormat);
                }
                
            case StatDisplayType.ShowcaseFixedIncome:
                {
                    float income = CalculateShowcaseFixedIncome(player);
                    return FormatNumber(income, useFormat);
                }
            
            // ========== 院子系统 ==========
            case StatDisplayType.YardProsperity:
                {
                    float prosperity = player.GetTotalAttraction();
                    return FormatNumber(prosperity, useFormat);
                }
                
            case StatDisplayType.YardMultiplier:
                {
                    float prosperity = player.GetTotalAttraction();
                    float multiplier = TreasureMathSystem_GoldSpeed.CalculateProsperityMultiplier(prosperity);
                    return $"{multiplier:F2}x";
                }
            
            // ========== 访客系统 ==========
            case StatDisplayType.VisitorCount:
                {
                    if (YardSystem.YardVisitorManager.Instance != null)
                    {
                        int current = YardSystem.YardVisitorManager.Instance.GetCurrentVisitorCount();
                        int max = YardSystem.YardVisitorManager.Instance.GetMaxVisitorCount();
                        return $"{current}/{max}";
                    }
                    return "--/--";
                }
                
            case StatDisplayType.VisitorMax:
                {
                    if (YardSystem.YardVisitorManager.Instance != null)
                    {
                        int max = YardSystem.YardVisitorManager.Instance.GetMaxVisitorCount();
                        return max.ToString();
                    }
                    return "--";
                }
                
            case StatDisplayType.VisitorCurrent:
                {
                    if (YardSystem.YardVisitorManager.Instance != null)
                    {
                        int current = YardSystem.YardVisitorManager.Instance.GetCurrentVisitorCount();
                        return current.ToString();
                    }
                    return "--";
                }
            
            // ========== 宝物统计 ==========
            case StatDisplayType.TreasureCount:
                {
                    int count = player.Inventory?.Count ?? 0;
                    return count.ToString();
                }
                
            case StatDisplayType.ShowcaseTreasureCount:
                {
                    int count = 0;
                    if (player.Showcases != null)
                    {
                        foreach (var treasure in player.Showcases)
                        {
                            if (treasure != null && treasure.TreasureID != "") count++;
                        }
                    }
                    return count.ToString();
                }
            
            // ========== 展台相关 ==========
            case StatDisplayType.ShowcaseSlotCount:
                {
                    int count = player.Showcases?.Count ?? 0;
                    return count.ToString();
                }
                
            case StatDisplayType.ShowcaseUnlockedCount:
                {
                    return player.UnlockedShowcasePanels.ToString();
                }
            
            default:
                return "--";
        }
    }
    
    // ========================================
    // 计算方法
    // ========================================
    
    /// <summary>
    /// 计算每秒总赚金速度（最终值）
    /// </summary>
    private float CalculateTotalIncomePerSecond(PlayerData player)
    {
        if (GoldSpeedCalculateManager.Instance != null)
        {
            return GoldSpeedCalculateManager.Instance.GetCurrentIncomePerSecond();
        }
        return TreasureMathSystem_GoldSpeed.CalculatePlayerTotalIncome(player);
    }
    
    /// <summary>
    /// 计算宝物总赚金速度（不含展台倍率）
    /// </summary>
    private float CalculateTreasureBaseIncome(PlayerData player)
    {
        float totalIncome = 0f;
        
        if (player.Inventory != null)
        {
            foreach (var treasure in player.Inventory)
            {
                if (treasure != null)
                {
                    // 使用基础速度计算（不含展台倍率）
                    totalIncome += TreasureMathSystem_GoldSpeed.CalculateTreasureBaseIncome(treasure);
                }
            }
        }
        
        return totalIncome;
    }
    
    /// <summary>
    /// 计算宝物总赚金速度（含展台倍率加成）- 🔥 已优化：避免O(n²)
    /// </summary>
    private float CalculateTreasureShowcaseIncome(PlayerData player)
    {
        // 🔥 构建或更新索引缓存（从O(n²)变为O(n)）
        if (_showcaseIndexCacheDirty || _showcaseIndexCache == null)
        {
            BuildShowcaseIndexCache(player);
        }
        
        float totalIncome = 0f;
        
        if (player.Inventory != null)
        {
            foreach (var treasure in player.Inventory)
            {
                if (treasure != null)
                {
                    // 🔥 使用缓存的索引（O(1)查找，不是O(n)的IndexOf）
                    int showcaseLevel = 1;
                    
                    if (_showcaseIndexCache.TryGetValue(treasure, out int showcaseIndex))
                    {
                        if (player.ShowcaseLevels != null && showcaseIndex < player.ShowcaseLevels.Count)
                        {
                            showcaseLevel = player.ShowcaseLevels[showcaseIndex];
                        }
                    }
                    
                    // 使用展台倍率计算
                    totalIncome += TreasureMathSystem_GoldSpeed.CalculateTreasureIncomeWithShowcase(
                        treasure, showcaseLevel);
                }
            }
        }
        
        return totalIncome;
    }
    
    /// <summary>
    /// 计算展台单独赚金速度总和（固定产出）
    /// </summary>
    private float CalculateShowcaseFixedIncome(PlayerData player)
    {
        float showcaseIncome = 0f;
        
        if (player.ShowcaseLevels != null)
        {
            foreach (int level in player.ShowcaseLevels)
            {
                showcaseIncome += TreasureMathSystem_GoldSpeed.CalculateShowcaseBaseIncome(level);
            }
        }
        
        return showcaseIncome;
    }
    
    // ========================================
    // 格式化方法
    // ========================================
    
    /// <summary>
    /// 格式化数字显示
    /// </summary>
    private string FormatNumber(long number, bool useFormat)
    {
        if (useFormat)
        {
            return TreasureMathSystem_Value.FormatNumber(number);
        }
        return number.ToString();
    }
    
    /// <summary>
    /// 格式化数字显示（浮点数版本）
    /// </summary>
    private string FormatNumber(float number, bool useFormat)
    {
        if (useFormat)
        {
            return TreasureMathSystem_Value.FormatNumber(number);
        }
        return number.ToString("F1");
    }
    
    /// <summary>
    /// 设置默认文本（当数据不可用时）
    /// </summary>
    private void SetDefaultTexts()
    {
        foreach (var item in displayItems)
        {
            if (item.textComponent != null)
            {
                item.textComponent.text = item.prefix + "--" + item.suffix;
            }
        }
    }
}
