using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 黄道吉日类型
/// </summary>
public enum AuspiciousDayType
{
    大吉日,  // 概率大幅提升
    吉日,    // 概率提升
    平日,    // 无影响
    凶日     // 概率下降
}

/// <summary>
/// 单日配置数据
/// </summary>
[System.Serializable]
public class DayConfig
{
    [Header("日期")]
    public string dateString; // 格式: "2024-01-15"
    
    [Header("吉日类型")]
    public AuspiciousDayType dayType = AuspiciousDayType.平日;
    
    [Header("概率影响")]
    [Range(-50f, 100f)]
    public float probabilityModifier = 0f; // 概率修正值（百分比）
    
    [Header("描述")]
    public string description = "";
    
    // 获取日期
    public DateTime GetDate()
    {
        if (DateTime.TryParse(dateString, out DateTime date))
        {
            return date;
        }
        return DateTime.Today;
    }
    
    // 设置日期
    public void SetDate(DateTime date)
    {
        dateString = date.ToString("yyyy-MM-dd");
    }
}

/// <summary>
/// 黄道吉日管理器
/// </summary>
public class AuspiciousDayManager : MonoBehaviour
{
    [Header("吉日类型配置")]
    [SerializeField] public AuspiciousDayTypeConfig[] dayTypeConfigs = new AuspiciousDayTypeConfig[]
    {
        new AuspiciousDayTypeConfig { 
            dayType = AuspiciousDayType.大吉日, 
            probabilityModifier = 8f, 
            backgroundColor = Color.red, 
            textColor = Color.white,
            description = "今日大吉，挖宝必有所获！"
        },
        new AuspiciousDayTypeConfig { 
            dayType = AuspiciousDayType.吉日, 
            probabilityModifier = 5f, 
            backgroundColor = Color.yellow, 
            textColor = Color.black,
            description = "今日吉利，适宜挖宝寻宝。"
        },
        new AuspiciousDayTypeConfig { 
            dayType = AuspiciousDayType.平日, 
            probabilityModifier = 0f, 
            backgroundColor = Color.white, 
            textColor = Color.black,
            description = "今日平常，挖宝运气一般。"
        },
        new AuspiciousDayTypeConfig { 
            dayType = AuspiciousDayType.凶日, 
            probabilityModifier = -8f, 
            backgroundColor = Color.gray, 
            textColor = Color.white,
            description = "今日不宜，挖宝需谨慎。"
        }
    };
    
    [Header("日历配置")]
    [SerializeField] private List<DayConfig> dayConfigs = new List<DayConfig>();
    
    [Header("显示设置")]
    [SerializeField] private int visibleDaysAhead = 7; // 显示未来几天的吉日类型
    
    // 单例模式
    public static AuspiciousDayManager Instance { get; private set; }
    
    /// <summary>
    /// 确保AuspiciousDayManager实例存在，如果不存在则尝试创建
    /// </summary>
    public static AuspiciousDayManager EnsureInstance()
    {
        if (Instance == null)
        {
            Debug.LogWarning("[AuspiciousDayManager] 单例为null，尝试重新查找...");
            
            // 尝试多种方式查找
            Instance = FindObjectOfType<AuspiciousDayManager>();
            
            if (Instance == null)
            {
                Debug.LogError("[AuspiciousDayManager] 场景中找不到AuspiciousDayManager对象！");
                Debug.LogError("[AuspiciousDayManager] 尝试创建新的AuspiciousDayManager对象...");
                
                // 尝试创建新的AuspiciousDayManager对象
                GameObject managerObj = new GameObject("AuspiciousDayManager");
                Instance = managerObj.AddComponent<AuspiciousDayManager>();
                
                if (Instance != null)
                {
                    Debug.Log("[AuspiciousDayManager] 成功创建新的AuspiciousDayManager对象");
                }
                else
                {
                    Debug.LogError("[AuspiciousDayManager] 创建AuspiciousDayManager对象失败！");
                }
            }
            else
            {
                Debug.Log("[AuspiciousDayManager] 通过FindObjectOfType重新找到实例");
            }
        }
        
        return Instance;
    }
    
    private void Awake()
    {
        Debug.Log("[AuspiciousDayManager] Awake() 开始初始化");
        
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Debug.Log("[AuspiciousDayManager] 单例初始化成功，设置为DontDestroyOnLoad");
            
            // 确保配置正确初始化
            InitializeDefaultConfiguration();
        }
        else if (Instance != this)
        {
            Debug.LogWarning("[AuspiciousDayManager] 已存在实例，销毁重复对象");
            Destroy(gameObject);
        }
        else
        {
            Debug.Log("[AuspiciousDayManager] 单例已存在，保持当前实例");
        }
    }
    
    /// <summary>
    /// 初始化默认配置
    /// </summary>
    private void InitializeDefaultConfiguration()
    {
        // 确保dayTypeConfigs有正确的默认值
        if (dayTypeConfigs == null || dayTypeConfigs.Length == 0)
        {
            Debug.Log("[AuspiciousDayManager] 初始化默认配置...");
            dayTypeConfigs = new AuspiciousDayTypeConfig[]
            {
                new AuspiciousDayTypeConfig { 
                    dayType = AuspiciousDayType.大吉日, 
                    probabilityModifier = 8f, 
                    backgroundColor = Color.red, 
                    textColor = Color.white,
                    description = "今日大吉，挖宝必有所获！"
                },
                new AuspiciousDayTypeConfig { 
                    dayType = AuspiciousDayType.吉日, 
                    probabilityModifier = 5f, 
                    backgroundColor = Color.yellow, 
                    textColor = Color.black,
                    description = "今日吉利，适宜挖宝寻宝。"
                },
                new AuspiciousDayTypeConfig { 
                    dayType = AuspiciousDayType.平日, 
                    probabilityModifier = 0f, 
                    backgroundColor = Color.white, 
                    textColor = Color.black,
                    description = "今日平常，挖宝运气一般。"
                },
                new AuspiciousDayTypeConfig { 
                    dayType = AuspiciousDayType.凶日, 
                    probabilityModifier = -8f, 
                    backgroundColor = Color.gray, 
                    textColor = Color.white,
                    description = "今日不宜，挖宝需谨慎。"
                }
            };
            Debug.Log("[AuspiciousDayManager] 默认配置初始化完成");
        }
    }
    
    private void Start()
    {
        // 启动时自动清理旧的"自动生成"描述
        CleanupAutoGeneratedDescriptions();
        
        // 验证Inspector配置是否正确加载（不强制修改）
        ValidateInspectorConfiguration();
        
        // 监听场景切换事件
        SceneManager.sceneLoaded += OnSceneLoaded;
        Debug.Log("[AuspiciousDayManager] 已注册场景切换监听");
    }
    
    private void OnDestroy()
    {
        // 取消场景切换监听
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Debug.Log("[AuspiciousDayManager] 已取消场景切换监听");
        
        Debug.Log("[AuspiciousDayManager] OnDestroy() 被调用");
        if (Instance == this)
        {
            Debug.LogWarning("[AuspiciousDayManager] 单例被销毁！这可能导致其他系统无法访问");
            Instance = null;
        }
    }
    
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Debug.Log($"[AuspiciousDayManager] 场景切换: {scene.name}, 模式: {mode}");
        // Debug.Log($"[AuspiciousDayManager] 当前实例状态: {(Instance != null ? "存在" : "null")}");
    }
    
    /// <summary>
    /// 强制更新场景中的配置值，确保使用代码中的默认值
    /// </summary>
    public void ForceUpdateSceneConfiguration()
    {
        bool hasChanges = false;
        
        // 检查并更新dayTypeConfigs中的值
        for (int i = 0; i < dayTypeConfigs.Length; i++)
        {
            var config = dayTypeConfigs[i];
            float expectedValue = GetExpectedProbabilityModifier(config.dayType);
            
            if (Mathf.Abs(config.probabilityModifier - expectedValue) > 0.01f)
            {
                // Debug.Log($"[AuspiciousDayManager] 更新 {config.dayType} 的概率修正值: {config.probabilityModifier}% → {expectedValue}%");
                config.probabilityModifier = expectedValue;
                hasChanges = true;
            }
        }
        
        if (hasChanges)
        {
            Debug.Log("[AuspiciousDayManager] 已强制更新场景配置，使用代码中的默认值");
        }
    }
    
    /// <summary>
    /// 获取期望的概率修正值
    /// </summary>
    private float GetExpectedProbabilityModifier(AuspiciousDayType dayType)
    {
        switch (dayType)
        {
            case AuspiciousDayType.大吉日: return 8f;
            case AuspiciousDayType.吉日: return 5f;
            case AuspiciousDayType.平日: return 0f;
            case AuspiciousDayType.凶日: return -8f;
            default: return 0f;
        }
    }
    
    /// <summary>
    /// 验证Inspector配置是否正确加载
    /// </summary>
    private void ValidateInspectorConfiguration()
    {
        Debug.Log("[AuspiciousDayManager] 验证Inspector配置（保持用户设置）:");
        
        foreach (var config in dayTypeConfigs)
        {
            // Debug.Log($"[AuspiciousDayManager] {config.dayType}: 修正值={config.probabilityModifier}%, 背景色={config.backgroundColor}, 描述='{config.description}'");
        }
        
        // 测试今日配置
        var todayType = GetTodayType();
        var todayModifier = GetTodayProbabilityModifier();
        // Debug.Log($"[AuspiciousDayManager] 今日配置测试: {todayType}, 修正值: {todayModifier}%");
        Debug.Log("[AuspiciousDayManager] 注意：Inspector中的值将保持用户设置，不会被强制修改");
    }
    
    /// <summary>
    /// 获取指定日期的配置
    /// </summary>
    public DayConfig GetDayConfig(DateTime date)
    {
        string dateStr = date.ToString("yyyy-MM-dd");
        return dayConfigs.Find(config => config.dateString == dateStr);
    }
    
    /// <summary>
    /// 获取今天的吉日类型
    /// </summary>
    public AuspiciousDayType GetTodayType()
    {
        var today = DateTime.Now.Date; // 使用实时日期
        var config = GetDayConfig(today);
        return config?.dayType ?? AuspiciousDayType.平日;
    }
    
    /// <summary>
    /// 获取今天的概率修正值
    /// </summary>
    public float GetTodayProbabilityModifier()
    {
        var today = DateTime.Now.Date; // 使用实时日期
        var todayType = GetTodayType();
        
        // 优先使用Inspector中的实时配置（dayTypeConfigs）
        var typeConfig = GetDayTypeConfig(todayType);
        if (typeConfig != null)
        {
            float modifier = typeConfig.probabilityModifier;
            // // Debug.Log($"[AuspiciousDayManager] 使用Inspector实时配置: {todayType}, 修正值: {modifier}%");
            return modifier;
        }
        
        // 如果没有Inspector配置，再检查特定日期配置
        var config = GetDayConfig(today);
        if (config != null)
        {
            // // Debug.Log($"[AuspiciousDayManager] 使用特定日期配置: {todayType}, 修正值: {config.probabilityModifier}%");
            return config.probabilityModifier;
        }
        
        // 最后使用默认值
        // // Debug.Log($"[AuspiciousDayManager] 使用默认配置: {todayType}, 修正值: 0%");
        return 0f;
    }
    
    /// <summary>
    /// 获取吉日类型配置
    /// </summary>
    public AuspiciousDayTypeConfig GetDayTypeConfig(AuspiciousDayType dayType)
    {
        return System.Array.Find(dayTypeConfigs, config => config.dayType == dayType);
    }
    
    /// <summary>
    /// 设置指定日期的配置
    /// </summary>
    public void SetDayConfig(DateTime date, AuspiciousDayType dayType, float probabilityModifier = 0f, string description = "")
    {
        string dateStr = date.ToString("yyyy-MM-dd");
        var existing = dayConfigs.Find(config => config.dateString == dateStr);
        
        if (existing != null)
        {
            existing.dayType = dayType;
            existing.probabilityModifier = probabilityModifier;
            existing.description = description;
        }
        else
        {
            var newConfig = new DayConfig
            {
                dateString = dateStr,
                dayType = dayType,
                probabilityModifier = probabilityModifier,
                description = description
            };
            dayConfigs.Add(newConfig);
        }
        
        // 排序保持日期顺序
        dayConfigs.Sort((a, b) => string.Compare(a.dateString, b.dateString));
    }
    
    /// <summary>
    /// 获取未来N天的配置（用于日历显示）
    /// </summary>
    public List<DayConfig> GetUpcomingDays(int days = 30)
    {
        var result = new List<DayConfig>();
        var startDate = DateTime.Now.Date; // 使用实时日期
        
        for (int i = 0; i < days; i++)
        {
            var date = startDate.AddDays(i);
            var config = GetDayConfig(date);
            
            if (config == null)
            {
                // 创建默认配置
                config = new DayConfig
                {
                    dateString = date.ToString("yyyy-MM-dd"),
                    dayType = AuspiciousDayType.平日,
                    probabilityModifier = 0f
                };
            }
            
            result.Add(config);
        }
        
        return result;
    }
    
    /// <summary>
    /// 应用概率修正到宝物挖掘（智能高稀有度加成系统）
    /// </summary>
    public float ApplyDayModifier(float originalProbability)
    {
        // 这个旧方法保留用于兼容性，但实际使用新的智能系统
        return originalProbability;
    }
    
    /// <summary>
    /// 智能概率修正系统 - 针对高稀有度宝物的精准加成
    /// </summary>
    /// <param name="landConfig">地块配置</param>
    /// <returns>修正后的宝物掉落列表</returns>
    public List<GameConfig.TreasureDropConfig> ApplySmartProbabilityModifier(GameConfig.LandGradeConfig landConfig)
    {
        return ApplySmartProbabilityModifier(landConfig, landConfig?.treasureDrops?.ToList());
    }
    
    /// <summary>
    /// 智能概率修正系统 - 针对高稀有度宝物的精准加成（重载版本）
    /// </summary>
    /// <param name="landConfig">地块配置</param>
    /// <param name="inputDrops">输入的掉落配置（可能已经被其他系统修改过）</param>
    /// <returns>修正后的宝物掉落列表</returns>
    public List<GameConfig.TreasureDropConfig> ApplySmartProbabilityModifier(GameConfig.LandGradeConfig landConfig, List<GameConfig.TreasureDropConfig> inputDrops)
    {
        if (inputDrops == null || inputDrops.Count == 0)
        {
            Debug.LogWarning("[AuspiciousDayManager] 输入配置为空，无法应用智能概率修正");
            return new List<GameConfig.TreasureDropConfig>();
        }
        
        float modifier = GetTodayProbabilityModifier();
        // Debug.Log($"[AuspiciousDayManager] 智能概率修正开始 - 今日修正值: {modifier}%");
        
        if (Mathf.Abs(modifier) < 0.01f)
        {
            // Debug.Log($"[AuspiciousDayManager] 修正值过小，使用输入配置");
            // 平日，直接返回输入配置
            return new List<GameConfig.TreasureDropConfig>(inputDrops);
        }
        
        // 创建修正后的掉落列表
        var modifiedDrops = new List<GameConfig.TreasureDropConfig>();
        
        // 找到两个最高稀有度（基于输入配置）
        var topTwoRarities = GetTopTwoRaritiesFromDrops(inputDrops);
        if (topTwoRarities.Count == 0)
        {
            // 没有高稀有度宝物，直接返回输入配置
            return new List<GameConfig.TreasureDropConfig>(inputDrops);
        }
        
        // 计算总概率
        float totalProbability = inputDrops.Sum(drop => drop.probability);
        if (totalProbability <= 0f)
        {
            return new List<GameConfig.TreasureDropConfig>(inputDrops);
        }
        
        // 计算加成概率（基于总概率的百分比）
        float bonusProbability = totalProbability * (modifier / 100f);
        
        // 确保所有宝物都已解析
        foreach (var drop in inputDrops)
        {
            if (drop.treasure == null && !string.IsNullOrEmpty(drop.treasureID))
            {
                drop.ResolveTreasure();
            }
        }
        
        // 找到两个最高稀有度的所有宝物
        var topRarityDrops = inputDrops
            .Where(drop => drop.treasure != null && topTwoRarities.Contains(drop.treasure.Rarity))
            .ToList();
        
        if (topRarityDrops.Count == 0)
        {
            return new List<GameConfig.TreasureDropConfig>(inputDrops);
        }
        
        // 计算每个最高稀有度宝物的加成
        float bonusPerDrop = bonusProbability / topRarityDrops.Count;
        
        // 应用修正
        foreach (var originalDrop in inputDrops)
        {
            var modifiedDrop = new GameConfig.TreasureDropConfig
            {
                treasure = originalDrop.treasure,
                probability = originalDrop.probability
            };
            
            if (originalDrop.treasure != null && topTwoRarities.Contains(originalDrop.treasure.Rarity))
            {
                // 两个最高稀有度宝物：增加概率
                modifiedDrop.probability += bonusPerDrop;
                modifiedDrop.probability = Mathf.Max(0f, modifiedDrop.probability); // 确保不为负
            }
            else
            {
                // 其他宝物：减少概率
                float reduction = bonusPerDrop / (inputDrops.Count - topRarityDrops.Count);
                modifiedDrop.probability -= reduction;
                modifiedDrop.probability = Mathf.Max(0f, modifiedDrop.probability); // 确保不为负
            }
            
            modifiedDrops.Add(modifiedDrop);
        }
        
        // 重新归一化概率，确保总和为100%
        NormalizeProbabilities(modifiedDrops, totalProbability);
        
        // 输出调试信息
        LogProbabilityModification(inputDrops, modifiedDrops, topTwoRarities, modifier);
        
        return modifiedDrops;
    }
    
    /// <summary>
    /// 获取地块中最高稀有度
    /// </summary>
    private TreasureRarity GetHighestRarityInLand(GameConfig.LandGradeConfig landConfig)
    {
        TreasureRarity highest = TreasureRarity.凡品;
        
        // 确保所有宝物都已解析
        foreach (var drop in landConfig.treasureDrops)
        {
            if (drop.treasure == null && !string.IsNullOrEmpty(drop.treasureID))
            {
                drop.ResolveTreasure();
            }
        }
        
        foreach (var drop in landConfig.treasureDrops)
        {
            if (drop.treasure != null)
            {
                if (IsHigherRarity(drop.treasure.Rarity, highest))
                {
                    highest = drop.treasure.Rarity;
                }
            }
        }
        
        return highest;
    }
    
    /// <summary>
    /// 获取地块中两个最高稀有度
    /// </summary>
    private List<TreasureRarity> GetTopTwoRaritiesInLand(GameConfig.LandGradeConfig landConfig)
    {
        if (landConfig?.treasureDrops == null) return new List<TreasureRarity>();
        return GetTopTwoRaritiesFromDrops(landConfig.treasureDrops);
    }
    
    /// <summary>
    /// 从掉落配置中获取最高两个稀有度
    /// </summary>
    private List<TreasureRarity> GetTopTwoRaritiesFromDrops(List<GameConfig.TreasureDropConfig> drops)
    {
        var rarities = new HashSet<TreasureRarity>();
        
        // 确保所有宝物都已解析
        foreach (var drop in drops)
        {
            if (drop.treasure == null && !string.IsNullOrEmpty(drop.treasureID))
            {
                drop.ResolveTreasure();
            }
        }
        
        // 收集所有存在的稀有度
        foreach (var drop in drops)
        {
            if (drop.treasure != null)
            {
                rarities.Add(drop.treasure.Rarity);
            }
        }
        
        if (rarities.Count == 0)
        {
            return new List<TreasureRarity>();
        }
        
        // 按稀有度等级排序，获取最高的两个
        var sortedRarities = rarities
            .OrderByDescending(rarity => GetRarityLevel(rarity))
            .ToList();
        
        // 返回最高的两个稀有度（如果只有一个，就返回一个）
        return sortedRarities.Take(2).ToList();
    }
    
    /// <summary>
    /// 判断稀有度A是否比稀有度B更高
    /// </summary>
    private bool IsHigherRarity(TreasureRarity rarityA, TreasureRarity rarityB)
    {
        int levelA = GetRarityLevel(rarityA);
        int levelB = GetRarityLevel(rarityB);
        return levelA > levelB;
    }
    
    /// <summary>
    /// 获取稀有度等级（数字越大越稀有）
    /// </summary>
    private int GetRarityLevel(TreasureRarity rarity)
    {
        return rarity switch
        {
            TreasureRarity.凡品 => 1,
            TreasureRarity.下品 => 2,
            TreasureRarity.中品 => 3,
            TreasureRarity.上品 => 4,
            TreasureRarity.极品 => 5,
            TreasureRarity.仙品 => 6,
            TreasureRarity.完美 => 7,
            TreasureRarity.先天 => 8,
            TreasureRarity.至宝 => 9,
            _ => 1
        };
    }
    
    /// <summary>
    /// 归一化概率，确保总和等于目标值
    /// </summary>
    private void NormalizeProbabilities(List<GameConfig.TreasureDropConfig> drops, float targetTotal)
    {
        float currentTotal = drops.Sum(drop => drop.probability);
        if (currentTotal <= 0f) return;
        
        float factor = targetTotal / currentTotal;
        foreach (var drop in drops)
        {
            drop.probability *= factor;
        }
    }
    
    /// <summary>
    /// 输出概率修正的调试信息
    /// </summary>
    private void LogProbabilityModification(List<GameConfig.TreasureDropConfig> originalDrops, 
        List<GameConfig.TreasureDropConfig> modifiedDrops, List<TreasureRarity> topTwoRarities, float modifier)
    {
        // Debug.Log($"[AuspiciousDayManager] 智能概率修正 - 今日{GetTodayType()}, 修正值: {modifier:+0;-0;0}%");
        
        string rarityNames = string.Join(", ", topTwoRarities);
        // Debug.Log($"[AuspiciousDayManager] 两个最高稀有度: {rarityNames}, 针对这些稀有度进行精准加成");
        
        for (int i = 0; i < originalDrops.Count && i < modifiedDrops.Count; i++)
        {
            var original = originalDrops[i];
            var modified = modifiedDrops[i];
            
            if (original.treasure != null && modified.treasure != null)
            {
                string changeType = topTwoRarities.Contains(original.treasure.Rarity) ? "↑加成" : "↓减少";
                // Debug.Log($"[AuspiciousDayManager] {original.treasure.Rarity}: {original.probability:F2}% → {modified.probability:F2}% {changeType}");
            }
        }
    }
    
    /// <summary>
    /// 检查是否应该显示吉日类型（未来一周内）
    /// </summary>
    public bool ShouldShowDayType(DateTime date)
    {
        var today = DateTime.Now.Date; // 使用实时日期
        var daysDifference = (date - today).Days;
        return daysDifference >= 0 && daysDifference <= visibleDaysAhead;
    }
    
    /// <summary>
    /// 自动配置未来一年的吉日
    /// </summary>
    public void AutoConfigureYear()
    {
        var startDate = DateTime.Now.Date; // 使用实时日期
        var random = new System.Random();
        
        // 清除未来的配置
        dayConfigs.RemoveAll(config => DateTime.Parse(config.dateString) >= startDate);
        
        for (int i = 0; i < 365; i++)
        {
            var date = startDate.AddDays(i);
            var dayType = GenerateRandomDayType(random, date);
            var typeConfig = GetDayTypeConfig(dayType);
            
            // 使用Inspector配置的描述，而不是"自动生成"描述
            var description = GetDayTypeDefaultDescription(dayType);
            SetDayConfig(date, dayType, typeConfig?.probabilityModifier ?? 0f, description);
        }
        
        // Debug.Log($"[AuspiciousDayManager] 已自动配置未来365天的黄道吉日，使用Inspector配置的描述");
    }
    
    /// <summary>
    /// 清理所有"自动生成"的描述，替换为Inspector配置
    /// </summary>
    public void CleanupAutoGeneratedDescriptions()
    {
        int cleanedCount = 0;
        foreach (var dayConfig in dayConfigs)
        {
            if (dayConfig.description.Contains("自动生成"))
            {
                // 替换为Inspector配置的描述
                dayConfig.description = GetDayTypeDefaultDescription(dayConfig.dayType);
                cleanedCount++;
            }
        }
        
        // Debug.Log($"[AuspiciousDayManager] 已清理{cleanedCount}个自动生成的描述，替换为Inspector配置");
    }
    
    /// <summary>
    /// 生成随机的吉日类型（基于一些规律）
    /// </summary>
    private AuspiciousDayType GenerateRandomDayType(System.Random random, DateTime date)
    {
        // 基于日期的一些特殊规律
        int day = date.Day;
        int month = date.Month;
        int dayOfWeek = (int)date.DayOfWeek;
        
        // 特殊日期规律
        if (day == 8 || day == 18 || day == 28) // 带8的日子
        {
            return random.NextDouble() < 0.6 ? AuspiciousDayType.吉日 : AuspiciousDayType.大吉日;
        }
        
        if (day == 4 || day == 14 || day == 24) // 带4的日子
        {
            return random.NextDouble() < 0.7 ? AuspiciousDayType.凶日 : AuspiciousDayType.平日;
        }
        
        if (dayOfWeek == 0 || dayOfWeek == 6) // 周末
        {
            return random.NextDouble() < 0.4 ? AuspiciousDayType.吉日 : AuspiciousDayType.平日;
        }
        
        // 随机分配（平日概率最高）
        double rand = random.NextDouble();
        if (rand < 0.1) return AuspiciousDayType.大吉日;
        if (rand < 0.25) return AuspiciousDayType.吉日;
        if (rand < 0.15) return AuspiciousDayType.凶日;
        return AuspiciousDayType.平日;
    }
    
    /// <summary>
    /// 获取吉日类型的显示名称
    /// </summary>
    public string GetDayTypeDisplayName(AuspiciousDayType dayType)
    {
        return dayType switch
        {
            AuspiciousDayType.大吉日 => "大吉日",
            AuspiciousDayType.吉日 => "吉日",
            AuspiciousDayType.平日 => "平日",
            AuspiciousDayType.凶日 => "凶日",
            _ => "平日"
        };
    }
    
    /// <summary>
    /// 获取吉日类型的简化显示名称（用于日历格子）
    /// </summary>
    public string GetDayTypeShortName(AuspiciousDayType dayType)
    {
        return dayType switch
        {
            AuspiciousDayType.大吉日 => "大吉",
            AuspiciousDayType.吉日 => "吉",
            AuspiciousDayType.平日 => "平",
            AuspiciousDayType.凶日 => "凶",
            _ => "平"
        };
    }
    
    /// <summary>
    /// 获取吉日类型的背景颜色
    /// </summary>
    public Color GetDayTypeColor(AuspiciousDayType dayType)
    {
        var config = GetDayTypeConfig(dayType);
        return config?.backgroundColor ?? Color.white;
    }
    
    /// <summary>
    /// 获取吉日类型的默认描述
    /// </summary>
    public string GetDayTypeDefaultDescription(AuspiciousDayType dayType)
    {
        var config = GetDayTypeConfig(dayType);
        if (config != null && !string.IsNullOrEmpty(config.description))
        {
            return config.description;
        }
        
        // 如果没有配置描述，使用内置默认描述
        return dayType switch
        {
            AuspiciousDayType.大吉日 => "今日大吉，挖宝必有所获！",
            AuspiciousDayType.吉日 => "今日吉利，适宜挖宝寻宝。",
            AuspiciousDayType.平日 => "今日平常，挖宝运气一般。",
            AuspiciousDayType.凶日 => "今日不宜，挖宝需谨慎。",
            _ => "今日运势未明。"
        };
    }
    
    /// <summary>
    /// 获取今日的完整描述
    /// </summary>
    public string GetTodayDescription()
    {
        var today = DateTime.Now.Date; // 使用实时日期
        var todayConfig = GetDayConfig(today);
        if (todayConfig != null && !string.IsNullOrEmpty(todayConfig.description))
        {
            return todayConfig.description;
        }
        
        // 如果没有特定配置，使用类型默认描述
        return GetDayTypeDefaultDescription(GetTodayType());
    }
    
    /// <summary>
    /// 获取指定日期的描述
    /// </summary>
    public string GetDateDescription(DateTime date)
    {
        var dateConfig = GetDayConfig(date);
        if (dateConfig != null && !string.IsNullOrEmpty(dateConfig.description))
        {
            return dateConfig.description;
        }
        
        // 如果没有特定配置，使用类型默认描述
        var dayType = dateConfig?.dayType ?? AuspiciousDayType.平日;
        return GetDayTypeDefaultDescription(dayType);
    }
}

/// <summary>
/// 吉日类型配置
/// </summary>
[System.Serializable]
public class AuspiciousDayTypeConfig
{
    [Header("吉日类型")]
    public AuspiciousDayType dayType;
    
    [Header("概率修正")]
    [Range(-50f, 100f)]
    public float probabilityModifier = 0f;
    
    [Header("背景颜色")]
    public Color backgroundColor = Color.white;
    
    [Header("文字颜色")]
    public Color textColor = Color.black;
    
    [Header("默认描述")]
    [TextArea(2, 4)]
    public string description = "";
}
