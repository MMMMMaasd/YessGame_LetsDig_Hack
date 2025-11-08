using System.Collections.Generic;
using UnityEngine;

[System.Serializable]
public class TreasureInstance
{
    public string TreasureID; // 🔧 修复：改为使用Treasure ID而不是ScriptableObject引用
    
    // 动态获取宝物模板（从CSV配置中获取）
    public Treasure Template 
    { 
        get 
        {
            if (string.IsNullOrEmpty(TreasureID))
                return null;
                
            // 通过TreasureAdapter获取Treasure对象（从表驱动系统）
            var treasure = TreasureAdapter.GetTreasureByID(TreasureID);
            if (treasure == null)
            {
                Debug.LogWarning($"[TreasureInstance] 无法找到宝物配置: {TreasureID}");
            }
            return treasure;
        }
    }
    public List<Vector2Int> AbsoluteShape; // 放置在地块上的绝对坐标
    public bool IsInLand;
    public bool IsInInventory;
    public bool IsDug; // 是否已被挖出
    public bool IsFirstPartRevealed; // 🆕 是否已播放过首次发现特效
    
    // 🆕 展台状态跟踪（运行时维护，不序列化）
    [System.NonSerialized]
    public int ShowcaseLevel = 0; // 0表示不在展台上，>0表示在展台上并记录展台等级
    [System.NonSerialized]
    public int ShowcaseIndex = -1; // -1表示不在展台上，>=0表示在展台上的索引位置
    
    /// <summary>
    /// 判断宝物是否在展台上
    /// </summary>
    public bool IsOnShowcase => ShowcaseLevel > 0 && ShowcaseIndex >= 0;
    
    // 🔥 双等级系统（增量游戏改革）
    public int GoldLevel = 1;  // 赚金等级，影响赚金速度
    public int ValueLevel = 1; // 价值等级，影响宝物价值（身价）
    
    // 向后兼容：Level属性映射到ValueLevel
    public int Level 
    { 
        get => ValueLevel; 
        set => ValueLevel = value; 
    }
    
    public int Exp = 0; // 宝物经验值（旧系统，保留兼容）
    
    // 🆕 品质系统重构（解耦数据）
    public int BaseQuality = 5; // 基础品质（从配置读取，初始值）
    public int QualityFromEssence = 0; // 淬灵髓液贡献的品质值（使用数量）
    public int QualityFromMethod1 = 0; // 其他方法1贡献的品质值（预留）
    public int QualityFromMethod2 = 0; // 其他方法2贡献的品质值（预留）
    
    // Quality属性：动态计算总品质（向后兼容：支持直接赋值）
    public int Quality 
    { 
        get 
        {
            // 总品质 = 基础品质 + (淬灵髓液数量 × 品阶乘数) + (其他方法1 × 乘数) + ...
            float essenceMultiplier = GetEssenceMultiplier();
            int calculatedQuality = BaseQuality + 
                                   Mathf.RoundToInt(QualityFromEssence * essenceMultiplier) +
                                   Mathf.RoundToInt(QualityFromMethod1 * 1.0f) + // 预留，暂时乘数1.0
                                   Mathf.RoundToInt(QualityFromMethod2 * 1.0f);  // 预留，暂时乘数1.0
            return Mathf.Max(1, calculatedQuality);
        }
        set
        {
            // 向后兼容：直接设置BaseQuality（旧代码可能直接赋值Quality）
            BaseQuality = value;
        }
    }
    
    // 🆕 宝物改革新增属性
    public int Star = 0; // 星级，从0星开始，最高20星
    public int StarProgress = 0; // 升星进度，使用灵魄或重复宝物增加
    public int MaxLevel = 100; // 等级上限，默认100级，需要突破才能提升
    
    // 🆕 动态宝物表现系统（可动画）
    public bool IsAnimatedUnlocked = false; // 是否解锁动态表现（可动画）- 默认false，后续可通过品质等条件解锁
    
    // 🆕 升阶系统：当前稀有度（覆盖Template的Rarity）
    // 注意：使用int而不是Nullable，因为JsonUtility不支持Nullable类型
    public bool HasRankUp = false; // 是否已经升阶过
    public TreasureRarity CurrentRarity = TreasureRarity.凡品; // 当前稀有度（仅在HasRankUp=true时有效）
    
    // 构造函数
    public TreasureInstance()
    {
        // 默认构造函数（用于JsonUtility反序列化）
    }
    
    public TreasureInstance(string treasureID)
    {
        TreasureID = treasureID;
        Level = 1;
        Exp = 0;
        Star = 0; // 🆕 默认0星
        StarProgress = 0; // 升星进度
        MaxLevel = 100; // 🆕 默认等级上限100
        IsInLand = false;
        IsInInventory = true;
        IsDug = true;
        AbsoluteShape = new List<Vector2Int>();
        
        // 🔧 新增：初始化宝物品质
        InitializeQuality();
        
        // 🆕 初始化双等级系统
        InitializeLevels();
    }
    
    /// <summary>
    /// 初始化宝物品质（从配置中读取基础品质）
    /// </summary>
    void InitializeQuality()
    {
        RefreshBaseQuality();
    }
    
    /// <summary>
    /// 刷新基础品质（从配置读取）
    /// </summary>
    public void RefreshBaseQuality()
    {
        // 🔧 从配置中读取基础品质
        var config = ConfigSystem.ConfigManager.Instance?.GetTreasureConfigByName(TreasureID);
        if (config != null)
        {
            BaseQuality = config.Quality;
        }
        else
        {
            BaseQuality = 5; // 默认基础品质
        }
    }
    
    /// <summary>
    /// 🆕 初始化双等级系统（从配置读取GoldLevel和ValueLevel）
    /// </summary>
    void InitializeLevels()
    {
        var config = ConfigSystem.ConfigManager.Instance?.GetTreasureConfigByName(TreasureID);
        if (config != null)
        {
            GoldLevel = config.GoldLevel > 0 ? config.GoldLevel : 1;
            ValueLevel = config.ValueLevel > 0 ? config.ValueLevel : 1;
        }
        else
        {
            GoldLevel = 1;  // 默认赚金等级
            ValueLevel = 1; // 默认价值等级
        }
    }
    
    /// <summary>
    /// 获取淬灵髓液效率乘数（基于品阶）
    /// </summary>
    private float GetEssenceMultiplier()
    {
        if (Template == null) return 1.0f;
        
        // 🔧 使用当前实际稀有度（考虑升阶）
        TreasureRarity currentRarity = GetCurrentRarity();
        string key = $"essenceMultiplier_{currentRarity}";
        return GetMasterParam(key, 1.0f);
    }


    // 添加经验值
    public void AddExp(int expAmount)
    {
        Exp += expAmount;
        CheckLevelUp();
    }
    
    // 检查是否升级
    public void CheckLevelUp()
    {
        if (Template == null) return;
        
        var expConfig = TreasureExpManager.Instance?.GetExpConfig();
        if (expConfig == null) 
        {
            Debug.LogError("[TreasureInstance] 经验值配置未找到！");
            return;
        }
        
        int oldLevel = Level;
        // 🔧 使用当前实际稀有度（考虑升阶）
        TreasureRarity currentRarity = GetCurrentRarity();
        int newLevel = expConfig.CalculateLevelFromExp(currentRarity, Exp);
        
        // 🆕 应用等级上限
        int levelCap = GetLevelCap();
        newLevel = Mathf.Min(newLevel, levelCap);
        
        Debug.Log($"[TreasureInstance] 检查升级: {Template.treasureName}, 稀有度: {currentRarity}, 当前经验: {Exp}, 当前等级: {oldLevel}, 计算等级: {newLevel}, 上限: {levelCap}");
        
        if (newLevel > Level)
        {
            Level = newLevel;
            if (Template != null)
            {
                Template.Level = Level;
            }
            Debug.Log($"[TreasureInstance] 宝物升级: {Template.treasureName} {oldLevel} -> {Level}");
            
            // 如果达到上限，提示玩家
            if (Level >= levelCap)
            {
                Debug.Log($"[TreasureInstance] 🎉 宝物已达到{currentRarity}的等级上限: {levelCap}级！升阶可解锁更高上限。");
            }
        }
    }
    
    // 获取升级所需经验值
    public int GetExpRequiredForNextLevel()
    {
        if (Template == null) return 0;
        
        var expConfig = TreasureExpManager.Instance?.GetExpConfig();
        if (expConfig == null) return 0;
        
        // 🔧 使用当前实际稀有度（考虑升阶）
        return expConfig.GetExpRequiredForLevel(GetCurrentRarity(), Level + 1);
    }
    
    // 获取当前等级经验值进度
    public float GetExpProgressForCurrentLevel()
    {
        if (Template == null) return 0f;
        
        var expConfig = TreasureExpManager.Instance?.GetExpConfig();
        if (expConfig == null) return 0f;
        
        // 🔧 使用当前实际稀有度（考虑升阶）
        TreasureRarity currentRarity = GetCurrentRarity();
        float progress = expConfig.GetExpProgressForCurrentLevel(currentRarity, Exp, Level);
        Debug.Log($"[TreasureInstance] GetExpProgressForCurrentLevel: 宝物={Template.treasureName}, 稀有度={currentRarity}, 等级={Level}, 总经验={Exp}, 返回进度={progress:F2}");
        return progress;
    }
    
    // 获取当前等级已获得的经验值
    public int GetCurrentLevelExp()
    {
        if (Template == null) return 0;
        
        var expConfig = TreasureExpManager.Instance?.GetExpConfig();
        if (expConfig == null) return 0;
        
        // 🔧 使用当前实际稀有度（考虑升阶）
        // 计算当前等级开始时的总经验值
        int totalExpForCurrentLevel = expConfig.GetTotalExpRequiredForLevel(GetCurrentRarity(), Level);
        // 计算当前等级已获得的经验值
        int currentLevelExp = Exp - totalExpForCurrentLevel;
        
        // 确保不会返回负数
        return Mathf.Max(0, currentLevelExp);
    }

    // 升级宝物（保持向后兼容）
    public void Upgrade()
    {
        // 检查是否达到上限
        if (!CanLevelUp())
        {
            Debug.LogWarning($"[TreasureInstance] 宝物已达到等级上限: {GetLevelCap()}级");
            return;
        }
        
        Level++;
        if (Template != null)
        {
            Template.Level = Level;
        }
    }
    
    /// <summary>
    /// 🆕 升级赚金等级（纯数据操作，不验证消耗）
    /// </summary>
    public void UpgradeGoldLevel(int levels = 1)
    {
        GoldLevel += levels;
        Debug.Log($"[TreasureInstance] 宝物赚金等级提升: {Template?.treasureName} -> {GoldLevel}级");
    }
    
    /// <summary>
    /// 🆕 获取赚金等级升级消耗（调用数学系统）
    /// </summary>
    public long GetGoldLevelUpgradeCost()
    {
        return TreasureMathSystem_GoldSpeed.GetGoldLevelUpgradeCost(GoldLevel, GetCurrentRarity());
    }
    
    /// <summary>
    /// 检查是否可以继续升级
    /// </summary>
    public bool CanLevelUp()
    {
        int levelCap = GetLevelCap();
        return Level < levelCap;
    }
    
    /// <summary>
    /// 检查是否可以继续提升品质
    /// </summary>
    public bool CanIncreaseQuality()
    {
        int qualityCap = GetQualityCap();
        return Quality < qualityCap;
    }
    
    /// <summary>
    /// 获取当前稀有度的等级上限
    /// </summary>
    public int GetLevelCap()
    {
        TreasureRarity currentRarity = GetCurrentRarity();
        return TreasureMathSystem_Value.GetLevelCap(currentRarity);
    }
    
    /// <summary>
    /// 获取当前稀有度的品质上限
    /// </summary>
    public int GetQualityCap()
    {
        TreasureRarity currentRarity = GetCurrentRarity();
        return TreasureMathSystem_Value.GetQualityCap(currentRarity);
    }
    
    /// <summary>
    /// 获取到达上限还需多少级/品质/星级
    /// </summary>
    public (int levelsToGo, int qualityToGo, int starsToGo) GetRemainingToMax()
    {
        return TreasureMathSystem_Value.GetRemainingToMax(Level, Quality, Star, GetCurrentRarity());
    }
    
    /// <summary>
    /// 获取当前升级效率（用于UI显示）
    /// </summary>
    public float GetLevelUpgradeEfficiency()
    {
        return TreasureMathSystem_Value.GetUpgradeEfficiency(Level, GetLevelCap());
    }
    
    /// <summary>
    /// 获取当前品质提升效率（用于UI显示）
    /// </summary>
    public float GetQualityUpgradeEfficiency()
    {
        return TreasureMathSystem_Value.GetUpgradeEfficiency(Quality, GetQualityCap());
    }
    
    /// <summary>
    /// 获取当前升星效率（用于UI显示）
    /// </summary>
    public float GetStarUpgradeEfficiency()
    {
        return TreasureMathSystem_Value.GetUpgradeEfficiency(Star, TreasureMathSystem_Value.MAX_STAR);
    }

    // 获取实际的被动收入（考虑等级）
    public float GetActualPassiveIncome()
    {
        if (Template != null)
        {
            // 临时设置模板等级为当前实例等级
            int originalLevel = Template.Level;
            Template.Level = Level;
            float income = Template.GetActualPassiveIncome();
            Template.Level = originalLevel; // 恢复原等级
            return income;
        }
        return 0f;
    }

    // 获取升级后的被动收入
    public float GetNextLevelPassiveIncome()
    {
        if (Template != null)
        {
            // 临时设置模板等级为下一个等级
            int originalLevel = Template.Level;
            Template.Level = Level + 1;
            float income = Template.GetActualPassiveIncome();
            Template.Level = originalLevel; // 恢复原等级
            return income;
        }
        return 0f;
    }

    // 获取实际价值（改进版：含上限、协同、递减）
    public int GetActualValue()
    {
        if (Template == null) return 1;
        
        // 使用价值计算系统
        return TreasureMathSystem_Value.CalculateActualValue(
            Template.BaseValue,
            Level,
            Quality,
            Star,
            GetCurrentRarity()
        );
    }
    
    /// <summary>
    /// 获取宝物自身基础赚金速度（不含展台倍率）
    /// </summary>
    public float GetTreasureIncome_WithoutShowcase()
    {
        if (Template == null) return 0f;
        
        // 使用新的基础速度计算方法
        return TreasureMathSystem_GoldSpeed.CalculateTreasureBaseIncome(this);
    }
    
    /// <summary>
    /// 获取宝物总赚金速度（含展台倍率）
    /// 如果宝物不在展台上，则返回基础速度
    /// </summary>
    public float GetTreasureIncome_WithShowcase()
    {
        if (Template == null) return 0f;
        
        // 如果不在展台上，返回基础速度
        if (!IsOnShowcase)
        {
            return TreasureMathSystem_GoldSpeed.CalculateTreasureBaseIncome(this);
        }
        
        // 在展台上，使用展台倍率计算
        return TreasureMathSystem_GoldSpeed.CalculateTreasureIncomeWithShowcase(this, ShowcaseLevel);
    }
    
    /// <summary>
    /// 从MasterParams获取参数（缓存版）
    /// </summary>
    private static Dictionary<string, float> _masterParamsCache = null;
    
    private float GetMasterParam(string key, float defaultValue)
    {
        // 延迟加载MasterParams
        if (_masterParamsCache == null)
        {
            LoadMasterParams();
        }
        
        if (_masterParamsCache != null && _masterParamsCache.TryGetValue(key, out float value))
        {
            return value;
        }
        
        return defaultValue;
    }
    
    private static void LoadMasterParams()
    {
        _masterParamsCache = new Dictionary<string, float>();
        
        try
        {
            string jsonPath = System.IO.Path.Combine(Application.streamingAssetsPath, "Config", "MasterParams.json");
            if (System.IO.File.Exists(jsonPath))
            {
                string jsonText = System.IO.File.ReadAllText(jsonPath);
                string wrappedJson = "{\"items\":" + jsonText + "}";
                var wrapper = JsonUtility.FromJson<MasterParamsWrapper>(wrappedJson);
                
                if (wrapper != null && wrapper.items != null)
                {
                    foreach (var param in wrapper.items)
                    {
                        // 加载TreasureValue、TreasureIncome、QualitySystem、TreasureRankUp类别的参数
                        if (param.Category == "TreasureValue" || 
                            param.Category == "TreasureIncome" || 
                            param.Category == "QualitySystem" ||
                            param.Category == "TreasureRankUp")
                        {
                            _masterParamsCache[param.ParamKey] = param.ParamValue;
                        }
                    }
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[TreasureInstance] 加载MasterParams失败: {e.Message}");
        }
    }
    
    // ========================================
    // 🆕 宝物改革：升星、升级、突破系统
    // ========================================
    
    /// <summary>
    /// 升星 - 挖到重复宝物时调用
    /// </summary>
    public void AddStar(int starCount = 1)
    {
        Star += starCount;
        Debug.Log($"[TreasureInstance] 宝物升星: {Template?.treasureName} -> {Star}星");
    }
    
    // ========================================
    // 🆕 品质系统：淬灵髓液提升品质
    // ========================================
    
    /// <summary>
    /// 使用淬灵髓液提升品质（增加使用数量，不直接增加品质）
    /// </summary>
    public void UseEssence(int count = 1)
    {
        // 🆕 检查品质上限
        int qualityCap = GetQualityCap();
        int currentQuality = Quality;
        
        if (currentQuality >= qualityCap)
        {
            Debug.LogWarning($"[TreasureInstance] 品质已达到{GetCurrentRarity()}的上限: {qualityCap}，无法继续提升！升阶可解锁更高上限。");
            return;
        }
        
        // 计算实际可以增加的品质
        int qualityGain = Mathf.RoundToInt(count * GetEssenceMultiplier());
        int newQuality = currentQuality + qualityGain;
        
        // 如果超过上限，只增加到上限为止
        if (newQuality > qualityCap)
        {
            // 反推需要的实际数量
            int maxGain = qualityCap - currentQuality;
            float actualCount = maxGain / GetEssenceMultiplier();
            QualityFromEssence += Mathf.RoundToInt(actualCount);
            Debug.LogWarning($"[TreasureInstance] 品质达到上限！实际使用了{actualCount:F1}个淬灵髓液，品质+{maxGain}（当前总品质: {Quality}/{qualityCap}）");
        }
        else
        {
            QualityFromEssence += count;
            Debug.Log($"[TreasureInstance] 使用{count}个淬灵髓液，品质+{qualityGain}（当前总品质: {Quality}/{qualityCap}）");
        }
    }
    
    /// <summary>
    /// 品阶升阶（提升稀有度）
    /// </summary>
    public bool TryRankUp(TreasureRarity targetRarity)
    {
        if (Template == null)
        {
            Debug.LogError("[TreasureInstance] Template为空，无法升阶");
            return false;
        }
        
        // 获取当前实际稀有度
        TreasureRarity currentRarity = GetCurrentRarity();
        
        // 检查是否可以升阶（只能升到下一个品阶）
        if ((int)targetRarity != (int)currentRarity + 1)
        {
            Debug.LogWarning($"[TreasureInstance] 升阶失败：只能从{currentRarity}升到下一品阶，目标为{targetRarity}");
            return false;
        }
        
        // 🔧 修改当前稀有度
        HasRankUp = true;
        CurrentRarity = targetRarity;
        
        Debug.Log($"[TreasureInstance] 宝物升阶成功: {currentRarity} -> {targetRarity}");
        
        return true;
    }
    
    /// <summary>
    /// 获取当前实际稀有度（考虑升阶）
    /// </summary>
    public TreasureRarity GetCurrentRarity()
    {
        // 如果已经升阶过，使用升阶后的稀有度
        if (HasRankUp)
            return CurrentRarity;
        
        // 否则使用Template的稀有度
        return Template != null ? Template.Rarity : TreasureRarity.凡品;
    }
    
    /// <summary>
    /// 获取升阶所需道具ID（从MasterParams读取）
    /// </summary>
    public int GetRankUpItemID()
    {
        if (Template == null) return -1;
        
        // 🔧 使用当前实际稀有度（考虑升阶）
        TreasureRarity currentRarity = GetCurrentRarity();
        
        // 至宝已是最高品阶，无法升阶
        if (currentRarity == TreasureRarity.至宝)
            return -1;
        
        // 从MasterParams读取道具ID
        string key = $"rankUp_{currentRarity}_itemID";
        float itemID = GetMasterParam(key, -1f);
        return Mathf.RoundToInt(itemID);
    }
    
    /// <summary>
    /// 获取升阶所需道具数量（从MasterParams读取）
    /// </summary>
    public int GetRankUpItemCount()
    {
        if (Template == null) return 0;
        
        // 🔧 使用当前实际稀有度（考虑升阶）
        TreasureRarity currentRarity = GetCurrentRarity();
        
        // 至宝已是最高品阶，无法升阶
        if (currentRarity == TreasureRarity.至宝)
            return 0;
        
        // 从MasterParams读取道具数量
        string key = $"rankUp_{currentRarity}_cost";
        float cost = GetMasterParam(key, 1f);
        return Mathf.RoundToInt(cost);
    }
    
    /// <summary>
    /// 检查是否可以升级（是否达到等级上限）
    /// </summary>
    public bool CanUpgrade()
    {
        return Level < MaxLevel;
    }
    
    /// <summary>
    /// 检查是否需要突破（是否达到突破节点）
    /// </summary>
    public bool NeedsBreakthrough()
    {
        // 突破节点：100, 150, 200, 250, 300, ...
        return Level >= MaxLevel && IsBreakthroughLevel(MaxLevel);
    }
    
    /// <summary>
    /// 判断某个等级是否是突破节点
    /// </summary>
    private bool IsBreakthroughLevel(int level)
    {
        // 突破节点定义：100, 150, 200, 250, 300, 350, ...
        int[] breakthroughLevels = { 100, 150, 200, 250, 300, 350, 400, 450, 500 };
        foreach (int bt in breakthroughLevels)
        {
            if (level == bt) return true;
        }
        return false;
    }
    
    /// <summary>
    /// 升级宝物（消耗淬心髓液）
    /// </summary>
    /// <param name="levels">要升级的等级数</param>
    /// <returns>是否升级成功</returns>
    public bool UpgradeLevel(int levels = 1)
    {
        if (!CanUpgrade())
        {
            Debug.LogWarning($"[TreasureInstance] 无法升级: {Template?.treasureName} 已达到等级上限 {MaxLevel}");
            return false;
        }
        
        // 确保不超过等级上限
        int actualLevels = Mathf.Min(levels, MaxLevel - Level);
        Level += actualLevels;
        
        Debug.Log($"[TreasureInstance] 宝物升级: {Template?.treasureName} -> {Level}级");
        return true;
    }
    
    /// <summary>
    /// 突破等级上限（消耗凝心露/翠心珠）
    /// </summary>
    /// <param name="newMaxLevel">新的等级上限</param>
    /// <returns>是否突破成功</returns>
    public bool Breakthrough(int newMaxLevel)
    {
        if (!NeedsBreakthrough())
        {
            Debug.LogWarning($"[TreasureInstance] 无法突破: {Template?.treasureName} 尚未达到突破条件");
            return false;
        }
        
        MaxLevel = newMaxLevel;
        Debug.Log($"[TreasureInstance] 宝物突破: {Template?.treasureName} 等级上限提升至 {MaxLevel}");
        return true;
    }
    
    /// <summary>
    /// 获取下一个突破节点（从TreasureUpgradeManager获取）
    /// </summary>
    public int GetNextBreakthroughLevel()
    {
        // 🔧 使用当前实际稀有度（考虑升阶）
        // 尝试从TreasureUpgradeManager获取配置化的突破等级
        if (TreasureUpgradeManager.Instance != null && Template != null)
        {
            int newMaxLevel = TreasureUpgradeManager.Instance.GetBreakthroughNewMaxLevel(GetCurrentRarity(), MaxLevel);
            if (newMaxLevel > MaxLevel)
            {
                return newMaxLevel;
            }
        }
        
        // 回退方案：使用默认突破节点
        int[] breakthroughLevels = { 100, 150, 200, 250, 300, 350, 400, 450, 500 };
        foreach (int bt in breakthroughLevels)
        {
            if (MaxLevel < bt) return bt;
        }
        return 500; // 最大突破等级
    }
    
    // ========================================
    // 🆕 星级系统
    // ========================================
    
    /// <summary>
    /// 增加升星进度
    /// </summary>
    public void AddStarProgress(int amount = 1)
    {
        StarProgress += amount;
        Debug.Log($"[TreasureInstance] 宝物 {TreasureID} 升星进度 +{amount}，当前进度: {StarProgress}");
        
        // 检查是否可以升星
        TryLevelUpStar();
    }
    
    /// <summary>
    /// 尝试升星
    /// </summary>
    private void TryLevelUpStar()
    {
        // 最高20星
        if (Star >= 20)
        {
            Debug.Log($"[TreasureInstance] 宝物 {TreasureID} 已达到最高星级20星");
            return;
        }
        
        // 计算升到下一星级所需的进度
        int requiredProgress = GetRequiredProgressForNextStar();
        
        // 检查是否可以升星
        while (StarProgress >= requiredProgress && Star < 20)
        {
            StarProgress -= requiredProgress;
            Star++;
            Debug.Log($"[TreasureInstance] ⭐ 宝物 {TreasureID} 升星成功！当前星级: {Star}星，剩余进度: {StarProgress}");
            
            // 重新计算下一星级所需进度
            requiredProgress = GetRequiredProgressForNextStar();
        }
    }
    
    /// <summary>
    /// 获取升到下一星级所需的进度（硬核长线版本）
    /// </summary>
    public int GetRequiredProgressForNextStar()
    {
        // 🔥 硬核长线设计：升星成本指数增长
        // 0→1星: 1点
        // 1→2星: 2点  
        // 2→3星: 3点
        // ...以此类推
        // 总计：0→20星需要210点进度（需要大量重复宝物或太初宝核）
        // 
        // 这样设计的目的：
        // 1. 让升星成为长期目标（可能需要数周甚至数月）
        // 2. 增加重复宝物的价值（转化为灵魄）
        // 3. 提供持续的养成动力
        // 4. 满星宝物成为真正的成就
        
        return Star + 1;
    }
    
    /// <summary>
    /// 获取星级颜色（用于UI显示）
    /// </summary>
    public Color GetStarColor()
    {
        if (Star >= 0 && Star <= 5) return new Color(1f, 0.87f, 0.14f); // 黄色 FFDE24
        if (Star >= 6 && Star <= 10) return new Color(1f, 0.36f, 0.36f); // 红色 FF5B5B
        if (Star >= 11 && Star <= 15) return new Color(0.55f, 0.37f, 1f); // 紫色 8C5FFF
        if (Star >= 16 && Star <= 20) return new Color(0.43f, 0.67f, 1f); // 蓝色 6EAAFF (代替绿色，因为原文说绿色但给的是蓝色)
        return Color.white;
    }
    
    /// <summary>
    /// 获取星级显示数字（1-5循环显示）
    /// </summary>
    public int GetStarDisplayNumber()
    {
        if (Star == 0) return 0;
        int displayNum = Star % 5;
        return displayNum == 0 ? 5 : displayNum;
    }
    
    /// <summary>
    /// 获取星级阶段名称
    /// </summary>
    public string GetStarStageName()
    {
        if (Star >= 0 && Star <= 5) return "黄星";
        if (Star >= 6 && Star <= 10) return "红星";
        if (Star >= 11 && Star <= 15) return "紫星";
        if (Star >= 16 && Star <= 20) return "蓝星";
        return "";
    }
    
    /// <summary>
    /// 获取该宝物的灵魄Item ID
    /// </summary>
    public int GetEssenceItemID()
    {
        // 灵魄Item ID规则：2000 + 宝物ID数字部分
        // 例如：1001 → 2001，1056 → 2056
        
        // 🔧 方案1：尝试直接解析TreasureID（如果是纯数字）
        if (!string.IsNullOrEmpty(TreasureID) && int.TryParse(TreasureID, out int treasureNum))
        {
            if (treasureNum >= 1000 && treasureNum < 2000)
            {
                return 2000 + (treasureNum - 1000);
            }
        }
        
        // 🔧 方案2：如果TreasureID不是纯数字（比如"T_SilverBracelet"），尝试从Template的treasureName反查
        // 通过ConfigManager查找真正的数字ID
        if (Template != null && !string.IsNullOrEmpty(Template.treasureName))
        {
            var configManager = ConfigSystem.ConfigManager.Instance;
            if (configManager != null && configManager.IsLoaded)
            {
                var allTreasureConfigs = configManager.GetAllTreasureConfigs();
                foreach (var config in allTreasureConfigs)
                {
                    if (config.DisplayName == Template.treasureName)
                    {
                        // 找到了！使用这个数字ID
                        int realID = config.ID;
                        if (realID >= 1000 && realID < 2000)
                        {
                            int essenceID = 2000 + (realID - 1000);
                            Debug.Log($"[TreasureInstance] 通过Template.treasureName找到宝物ID {realID}，灵魄ItemID: {essenceID}");
                            return essenceID;
                        }
                    }
                }
            }
        }
        
        // 🔧 方案3：最后尝试从TreasureID中提取数字（如果ID包含数字）
        if (!string.IsNullOrEmpty(TreasureID))
        {
            System.Text.RegularExpressions.Match match = System.Text.RegularExpressions.Regex.Match(TreasureID, @"\d+");
            if (match.Success && int.TryParse(match.Value, out int extractedNum))
            {
                if (extractedNum >= 1000 && extractedNum < 2000)
                {
                    int essenceID = 2000 + (extractedNum - 1000);
                    Debug.Log($"[TreasureInstance] 从TreasureID提取数字 {extractedNum}，灵魄ItemID: {essenceID}");
                    return essenceID;
                }
            }
        }
        
        Debug.LogWarning($"[TreasureInstance] 无法解析宝物ID '{TreasureID}' (Template.treasureName: '{Template?.treasureName}') 来获取灵魄ItemID");
        return -1;
    }
}
