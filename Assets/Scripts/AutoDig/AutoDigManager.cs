using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 自动挖地管理器
/// 功能：允许玩家同时自动挖掘最多3个地块（进度≥80%）
/// </summary>
public class AutoDigManager : MonoBehaviour
{
    public static AutoDigManager Instance { get; private set; }

    [Header("自动挖掘配置")]
    [SerializeField] private int maxAutoDigSlots = 3;           // 最多同时自动挖掘的地块数

    // 配置参数（从GlobalConfig和MasterParams加载）
    private float _autoDigInterval = 30f;       // 挖地间隔（秒）
    private bool _autoDigEnabled = true;        // 是否启用
    private int _maxOfflineHours = 8;           // 离线产出最大时长（小时）
    private int _rankGapForDomination = 2;      // 统治判断：官爵差距（从MasterParams加载）

    // 🆕 运行状态
    private bool _isAutoDigging = false;        // 当前是否正在自动挖掘

    // 事件
    public event Action OnAutoDigDataChanged;  // 自动挖掘数据变更

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        StartCoroutine(InitializeAfterPlayerDataLoaded());
    }
    
    /// <summary>
    /// 等待PlayerData加载完成后再初始化
    /// </summary>
    private IEnumerator InitializeAfterPlayerDataLoaded()
    {
        // 🔥 等待DigManager完全初始化完成
        while (DigManager.Instance == null || !DigManager.Instance.IsInitialized)
        {
            yield return null;
        }
        
        Debug.Log($"[AutoDigManager] ✅ DigManager初始化完成，Player.HashCode={DigManager.Instance.Player.GetHashCode()}, PlayerID={DigManager.Instance.Player.PlayerID}");
        Debug.Log("[AutoDigManager] 🔄 开始初始化自动挖掘系统");
        
        LoadConfig();
        
        // 🔥 加载玩家的灵脉生成状态
        LoadPlayerAutoDigState();
        
        // 🔥 计算离线产出
        CalculateOfflineRewards();
        
        StartCoroutine(AutoDigTicker());
    }

    /// <summary>
    /// 从GlobalConfig加载配置
    /// </summary>
    private void LoadConfig()
    {
        var configManager = ConfigSystem.ConfigManager.Instance;
        if (configManager == null)
        {
            Debug.LogError("[AutoDigManager] ConfigManager未初始化！");
            return;
        }

        // 从 GlobalConfig 读取基础配置
        _autoDigInterval = float.Parse(configManager.GetGlobalConfig("AutoDigInterval", "30"));
        _autoDigEnabled = configManager.GetGlobalConfigBool("AutoDigEnabled", true);
        _maxOfflineHours = configManager.GetGlobalConfigInt("AutoDigMaxOfflineHours", 8);
        
        // 🔥 从 MasterParams.json 读取统治判断配置
        LoadMasterParams();

        Debug.Log($"[AutoDigManager] ⚙️ 配置加载完成:");
        Debug.Log($"  挖掘间隔: {_autoDigInterval}秒");
        Debug.Log($"  功能启用: {_autoDigEnabled}");
        Debug.Log($"  离线产出上限: {_maxOfflineHours}小时");
        Debug.Log($"  🎯 统治判断: 官爵差距 >= {_rankGapForDomination}");
    }

    /// <summary>
    /// 从 MasterParams.json 加载配置
    /// </summary>
    private void LoadMasterParams()
    {
        try
        {
            string jsonPath = System.IO.Path.Combine(Application.streamingAssetsPath, "Config", "MasterParams.json");
            if (!System.IO.File.Exists(jsonPath))
            {
                Debug.LogWarning($"[AutoDigManager] MasterParams.json不存在，使用默认值");
                return;
            }
            
            string jsonText = System.IO.File.ReadAllText(jsonPath);
            string wrappedJson = "{\"items\":" + jsonText + "}";
            var wrapper = JsonUtility.FromJson<MasterParamsWrapper>(wrappedJson);
            
            if (wrapper != null && wrapper.items != null)
            {
                foreach (var param in wrapper.items)
                {
                    if (param.Category == "AutoDig" && param.ParamKey == "rankGapForDomination")
                    {
                        _rankGapForDomination = (int)param.ParamValue;
                        Debug.Log($"[AutoDigManager] 从MasterParams读取: rankGapForDomination = {_rankGapForDomination}");
                        break;
                    }
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[AutoDigManager] 加载MasterParams失败: {e.Message}");
        }
    }

    // 🆕 公开属性
    public bool IsAutoDigging => _isAutoDigging;

    /// <summary>
    /// 🆕 暂停自动挖掘
    /// </summary>
    public void PauseAutoDigging()
    {
        _isAutoDigging = false;
        
        // 🔥 保存状态到PlayerData
        var player = DigManager.Instance?.Player;
        if (player != null)
        {
            Debug.Log($"[AutoDigManager] 🔄 暂停灵脉生成 - 当前状态: IsAutoDiggingActive={player.IsAutoDiggingActive}");
            
            player.IsAutoDiggingActive = false;
            player.LastAutoDigCheckTime = DateTime.Now.ToBinary();
            
            Debug.Log($"[AutoDigManager] ✅ 状态已设置: IsAutoDiggingActive=false, LastAutoDigCheckTime={DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            
            DigManager.Instance?.SavePlayerData();
            
            Debug.Log($"[AutoDigManager] 💾 数据已保存到PlayerPrefs");
            Debug.Log($"[AutoDigManager] ⏸️ 灵脉生成已暂停 (_isAutoDigging={_isAutoDigging}, PlayerData.IsAutoDiggingActive={player.IsAutoDiggingActive})");
        }
        else
        {
            Debug.LogError("[AutoDigManager] ❌ 无法暂停：Player为空");
        }
        
        OnAutoDigDataChanged?.Invoke();
    }

    /// <summary>
    /// 🆕 恢复/启动自动挖掘
    /// </summary>
    public void ResumeAutoDigging()
    {
        _isAutoDigging = true;
        
        var player = DigManager.Instance?.Player;
        if (player == null)
        {
            Debug.LogError("[AutoDigManager] ❌ 无法启动：Player为空");
            return;
        }
        
        Debug.Log($"[AutoDigManager] 🔄 启动灵脉生成 - 当前状态: IsAutoDiggingActive={player.IsAutoDiggingActive}");
        
        // 🔥 设置状态
        player.IsAutoDiggingActive = true;
        player.LastAutoDigCheckTime = DateTime.Now.ToBinary();
        
        Debug.Log($"[AutoDigManager] ✅ 状态已设置: IsAutoDiggingActive=true, LastAutoDigCheckTime={DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        
        // 🔥 重新初始化所有slot的下次生成时间
        int activeSlots = 0;
        for (int i = 0; i < player.AutoDigLandIDs.Count; i++)
        {
            string landID = player.AutoDigLandIDs[i];
            if (!string.IsNullOrEmpty(landID))
            {
                activeSlots++;
                // 如果时间已过期或为0，重新设置为现在+间隔
                if (i < player.AutoDigNextTimes.Count)
                {
                    long nextTimeBinary = player.AutoDigNextTimes[i];
                    bool needsInit = nextTimeBinary == 0;
                    
                    if (!needsInit)
                    {
                        try
                        {
                            DateTime nextTime = DateTime.FromBinary(nextTimeBinary);
                            needsInit = nextTime <= DateTime.Now;
                        }
                        catch
                        {
                            needsInit = true;
                        }
                    }
                    
                    if (needsInit)
                    {
                        DateTime newNextTime = DateTime.Now.AddSeconds(_autoDigInterval);
                        player.AutoDigNextTimes[i] = newNextTime.ToBinary();
                        Debug.Log($"[AutoDigManager] 🔥 初始化Slot {i} 下次生成时间: {newNextTime:yyyy-MM-dd HH:mm:ss}");
                    }
                    else
                    {
                        DateTime existingNextTime = DateTime.FromBinary(nextTimeBinary);
                        Debug.Log($"[AutoDigManager] ✅ Slot {i} 下次生成时间已存在: {existingNextTime:yyyy-MM-dd HH:mm:ss}");
                    }
                }
            }
        }
        
        // 🔥 保存数据
        DigManager.Instance?.SavePlayerData();
        
        Debug.Log($"[AutoDigManager] 💾 数据已保存到PlayerPrefs");
        Debug.Log($"[AutoDigManager] ▶️ 灵脉生成已启动 (_isAutoDigging={_isAutoDigging}, PlayerData.IsAutoDiggingActive={player.IsAutoDiggingActive}, 活跃槽位={activeSlots})");
        
        OnAutoDigDataChanged?.Invoke();
    }

    /// <summary>
    /// 自动挖掘计时器（协程）
    /// </summary>
    private IEnumerator AutoDigTicker()
    {
        Debug.Log("[AutoDigManager] 🔄 灵脉生成计时器已启动");
        
        while (true)
        {
            yield return new WaitForSeconds(1f); // 每秒检查一次

            if (!_autoDigEnabled || !_isAutoDigging)  // 🔥 添加_isAutoDigging检查
            {
                // Debug.Log($"[AutoDigManager] ⏸️ 计时器暂停中... (enabled={_autoDigEnabled}, digging={_isAutoDigging})");
                continue;
            }

            var player = DigManager.Instance?.Player;
            if (player == null)
                continue;

            // 检查每个自动挖掘的地块
            for (int i = 0; i < player.AutoDigLandIDs.Count; i++)
            {
                if (i >= player.AutoDigNextTimes.Count)
                    continue;

                string landID = player.AutoDigLandIDs[i];
                long nextTimeBinary = player.AutoDigNextTimes[i];

                try
                {
                    DateTime nextTime = DateTime.FromBinary(nextTimeBinary);
                    TimeSpan remaining = nextTime - DateTime.Now;
                    
                    if (DateTime.Now >= nextTime)
                    {
                        Debug.Log($"[AutoDigManager] ⏰ Slot {i} 时间到！执行生成: {landID}");
                        // 执行自动挖掘
                        ExecuteAutoDig(landID, i);
                    }
                    else
                    {
                        // 每10秒输出一次倒计时日志（避免刷屏）
                        if (Mathf.FloorToInt((float)remaining.TotalSeconds) % 10 == 0)
                        {
                            Debug.Log($"[AutoDigManager] ⏳ Slot {i} 剩余 {remaining.TotalSeconds:F0} 秒");
                        }
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError($"[AutoDigManager] 时间解析错误: {e.Message}");
                }
            }
        }
    }

    /// <summary>
    /// 🔥 执行灵脉生成一次
    /// </summary>
    private void ExecuteAutoDig(string landID, int slotIndex)
    {
        Debug.Log($"[AutoDigManager] ✨ 灵脉生成: {landID}");

        var player = DigManager.Instance?.Player;
        if (player == null)
            return;

        // 🔧 检查待拾取战利品是否已达到上限
        if (LootDropSystem.Instance != null && LootDropSystem.Instance.IsAtMaxCapacity())
        {
            Debug.LogWarning($"[AutoDigManager] ⚠️ 待拾取战利品已达上限，暂停生成 Slot {slotIndex}");
            // 不更新下次生成时间，等玩家拾取后再继续
            return;
        }

        // 🔥 直接产出地块（地契），不产出内容物
        GenerateLandDeed(landID);

        // 更新下次生成时间
        player.AutoDigNextTimes[slotIndex] = DateTime.Now.AddSeconds(_autoDigInterval).ToBinary();
        DigManager.Instance?.SavePlayerData();

        OnAutoDigDataChanged?.Invoke();
    }

    /// <summary>
    /// 🔥 灵脉生成地块（生成战利品掉落，玩家需要点击拾取）
    /// </summary>
    private void GenerateLandDeed(string landID)
    {
        // 获取地块配置
        var landConfig = ConfigSystem.ConfigManager.Instance?.GetLandConfig(landID);
        if (landConfig == null)
        {
            Debug.LogWarning($"[AutoDigManager] 找不到地块配置: {landID}");
            return;
        }

        Debug.Log($"[AutoDigManager] ✨ 灵脉生成 - 地块: {landConfig.LandName}");

        var player = DigManager.Instance?.Player;
        if (player == null)
            return;

        // 🎁 新逻辑：不直接给玩家地块，而是添加到战利品掉落系统
        if (LootDropSystem.Instance != null)
        {
            LootDropSystem.Instance.AddLootDrop(landID, 1);
            Debug.Log($"[AutoDigManager] 🎁 战利品掉落: {landConfig.LandName} x1");
        }
        else
        {
            // 降级处理：如果战利品系统不存在，直接给地块（向后兼容）
            Debug.LogWarning($"[AutoDigManager] ⚠️ LootDropSystem不存在，降级为直接给地块");
        int currentCount = player.GetLandCount(landID);
        player.SetLandCount(landID, currentCount + 1);
        Debug.Log($"[AutoDigManager] 💰 地块数量：{landConfig.LandName} ({currentCount} → {currentCount + 1})");
        }

        // 🔥 记录地块获得次数（用于统计）
        if (!player.LandObtainCounts.ContainsKey(landID))
        {
            player.LandObtainCounts[landID] = 0;
        }
        player.LandObtainCounts[landID]++;

        // 保存数据
        if (DigManager.Instance != null)
        {
            DigManager.Instance.SavePlayerData();
            Debug.Log($"[AutoDigManager] 💾 PlayerData已保存");
        }
        else
        {
            Debug.LogError($"[AutoDigManager] ❌ DigManager.Instance为空，无法保存数据！");
        }

        Debug.Log($"[AutoDigManager] ✅ 成功生成战利品 {landConfig.LandName}，累计获得 {player.LandObtainCounts[landID]} 次");
    }

    /// <summary>
    /// 应用概率加成
    /// </summary>
    private List<UnifiedObjectDropConfig> ApplyProbabilityBonus(
        List<UnifiedObjectDropConfig> unifiedPool, string landID)
    {
        float auspiciousDayBonus = UnifiedProbabilitySystem.GetAuspiciousDayBonus();
        float landLevelBonus = UnifiedProbabilitySystem.GetLandLevelBonus(landID);
        float luckBonus = UnifiedProbabilitySystem.GetLuckBonus();
        float totalBonus = ExponentialProbabilitySystem.CalculateTotalBonus(auspiciousDayBonus, landLevelBonus, luckBonus);

        var adjustedPool = ExponentialProbabilitySystem.ApplyToUnifiedPool(unifiedPool, totalBonus);
        
        // 归一化
        float totalProb = 0f;
        foreach (var obj in adjustedPool)
        {
            totalProb += obj.probability;
        }
        if (totalProb > 0)
        {
            for (int i = 0; i < adjustedPool.Count; i++)
            {
                adjustedPool[i].probability /= totalProb;
            }
        }

        return adjustedPool;
    }

    /// <summary>
    /// 从统一池中选择一个对象
    /// </summary>
    private UnifiedObjectDropConfig SelectFromUnifiedPool(List<UnifiedObjectDropConfig> pool)
    {
        if (pool == null || pool.Count == 0)
            return null;

        float r = UnityEngine.Random.value;
        float acc = 0f;

        foreach (var obj in pool)
        {
            acc += obj.probability;
            if (r <= acc)
            {
                return obj;
            }
        }

        return pool[pool.Count - 1];
    }

    /// <summary>
    /// 发放宝物
    /// </summary>
    private void GrantTreasure(string treasureID)
    {
        var player = DigManager.Instance?.Player;
        if (player == null)
            return;

        // 检查是否已拥有
        bool alreadyOwned = player.Inventory.Exists(t => t.TreasureID == treasureID);

        if (alreadyOwned)
        {
            // 转换为灵魄（灵魄ID = 2000 + 宝物ID - 1000）
            var treasureInstance = new TreasureInstance(treasureID);
            int essenceItemID = treasureInstance.GetEssenceItemID();
            
            if (essenceItemID > 0)
                {
                    ItemSystem.ItemManager.Instance?.AddItem(essenceItemID, 1);
                var itemConfig = ConfigSystem.ConfigManager.Instance?.GetItemConfig(essenceItemID);
                string essenceName = itemConfig?.DisplayName ?? $"灵魄{essenceItemID}";
                Debug.Log($"[AutoDigManager] ✅ 获得重复宝物 → 转换为灵魄: {essenceName} x1 (ItemID: {essenceItemID})");
                }
            else
            {
                Debug.LogWarning($"[AutoDigManager] 无法获取宝物 {treasureID} 的灵魄ItemID");
            }
        }
        else
        {
            // 添加宝物实例
            var treasureInstance = new TreasureInstance(treasureID);
            player.Inventory.Add(treasureInstance);
            Debug.Log($"[AutoDigManager] ✅ 获得宝物: {treasureInstance.Template?.treasureName ?? treasureID}");
        }

        DigManager.Instance?.SavePlayerData();
    }

    /// <summary>
    /// 发放物品
    /// </summary>
    private void GrantItem(int itemID, int amount)
    {
        if (ItemSystem.ItemManager.Instance != null)
        {
            ItemSystem.ItemManager.Instance.AddItem(itemID, amount);
            var itemConfig = ConfigSystem.ConfigManager.Instance?.GetItemConfig(itemID);
            string itemName = itemConfig != null ? itemConfig.DisplayName : $"物品{itemID}";
            Debug.Log($"[AutoDigManager] ✅ 获得物品: {itemName} x{amount}");
        }

        DigManager.Instance?.SavePlayerData();
    }

    /// <summary>
    /// 🔥 新统治判断：基于官爵差距
    /// 规则：玩家官爵 - 地块官爵 >= rankGapForDomination 即可自动挖掘
    /// 例如：玩家官爵3，rankGapForDomination=2，则可统治官爵1的地块
    /// </summary>
    public bool CanAutoDig(string landID)
    {
        if (!_autoDigEnabled)
            return false;

        var player = DigManager.Instance?.Player;
        if (player == null)
            return false;

        // 检查是否已解锁
        if (!player.UnlockedLandIDs.Contains(landID))
            return false;

        // 🔥 从地块ID中提取官爵等级（例如 Land_3_1_QSXK → 3）
        int landRankLevel = ExtractRankLevelFromLandID(landID);
        if (landRankLevel <= 0)
        {
            Debug.LogWarning($"[AutoDigManager] 无法从地块ID提取官爵等级: {landID}");
            return false;
        }

        // 🔥 获取玩家当前官爵等级（从官爵ID）
        int playerRankLevel = player.CurrentRankID;

        // 🔥 判断官爵差距
        int rankGap = playerRankLevel - landRankLevel;
        bool canDominate = rankGap >= _rankGapForDomination;

        // 获取地块配置（用于显示名称）
        var landConfig = ConfigSystem.ConfigManager.Instance?.GetLandConfig(landID);
        string landName = landConfig != null ? landConfig.LandName : landID;

        Debug.Log($"[AutoDigManager] 🎯 统治判断 - {landName}");
        Debug.Log($"  👤 玩家官爵: {playerRankLevel}");
        Debug.Log($"  🗺️ 地块官爵: {landRankLevel}");
        Debug.Log($"  📏 官爵差距: {rankGap} (需要 >= {_rankGapForDomination})");
        Debug.Log($"  ✅ 判断结果: {(canDominate ? "✅ 可统治" : "❌ 不可统治")}");

        return canDominate;
    }

    /// <summary>
    /// 从地块ID中提取官爵等级
    /// 例如: Land_3_1_QSXK → 3
    /// </summary>
    private int ExtractRankLevelFromLandID(string landID)
    {
        if (string.IsNullOrEmpty(landID))
            return 0;

        // 地块ID格式: Land_{RankLevel}_{SubID}_{Name}
        // 例如: Land_3_1_QSXK
        string[] parts = landID.Split('_');
        if (parts.Length >= 2)
        {
            if (int.TryParse(parts[1], out int rankLevel))
            {
                return rankLevel;
            }
        }

        return 0;
    }

    /// <summary>
    /// 获取所有可以自动挖掘的地块
    /// </summary>
    public List<string> GetAvailableAutoDigLands()
    {
        var result = new List<string>();
        var player = DigManager.Instance?.Player;
        if (player == null)
            return result;

        foreach (var landID in player.UnlockedLandIDs)
        {
            if (CanAutoDig(landID))
            {
                result.Add(landID);
            }
        }

        return result;
    }

    /// <summary>
    /// 设置自动挖掘的地块（指定slot）
    /// </summary>
    public bool SetAutoDigLand(int slotIndex, string landID)
    {
        if (slotIndex < 0 || slotIndex >= maxAutoDigSlots)
        {
            Debug.LogWarning($"[AutoDigManager] slot索引越界: {slotIndex}");
            return false;
        }

        if (!string.IsNullOrEmpty(landID) && !CanAutoDig(landID))
        {
            Debug.LogWarning($"[AutoDigManager] 地块{landID}不满足自动挖掘条件");
            return false;
        }

        var player = DigManager.Instance?.Player;
        if (player == null)
            return false;

        // 确保列表有足够的容量
        while (player.AutoDigLandIDs.Count <= slotIndex)
        {
            player.AutoDigLandIDs.Add("");
            player.AutoDigNextTimes.Add(0);
        }

        // 设置地块
        player.AutoDigLandIDs[slotIndex] = landID ?? "";

        // 如果是设置新地块，初始化下次挖掘时间为现在+间隔
        if (!string.IsNullOrEmpty(landID))
        {
            player.AutoDigNextTimes[slotIndex] = DateTime.Now.AddSeconds(_autoDigInterval).ToBinary();
            Debug.Log($"[AutoDigManager] ✅ Slot {slotIndex} 设置地块: {landID}");
        }
        else
        {
            player.AutoDigNextTimes[slotIndex] = 0;
            Debug.Log($"[AutoDigManager] ❌ Slot {slotIndex} 清空地块");
        }

        DigManager.Instance?.SavePlayerData();
        OnAutoDigDataChanged?.Invoke();

        return true;
    }

    /// <summary>
    /// 清空所有slot的地块
    /// </summary>
    public void ClearAllSlots()
    {
        var player = DigManager.Instance?.Player;
        if (player == null)
            return;

        Debug.Log("[AutoDigManager] 清空所有slot");

        // 清空所有slot
        for (int i = 0; i < maxAutoDigSlots; i++)
        {
            if (i < player.AutoDigLandIDs.Count)
            {
                player.AutoDigLandIDs[i] = "";
            }
            if (i < player.AutoDigNextTimes.Count)
            {
                player.AutoDigNextTimes[i] = 0;
            }
        }

        DigManager.Instance?.SavePlayerData();
        OnAutoDigDataChanged?.Invoke();

        Debug.Log("[AutoDigManager] ✅ 所有slot已清空");
    }

    /// <summary>
    /// 获取指定slot的地块ID
    /// </summary>
    public string GetAutoDigLand(int slotIndex)
    {
        var player = DigManager.Instance?.Player;
        if (player == null || slotIndex < 0 || slotIndex >= player.AutoDigLandIDs.Count)
            return "";

        return player.AutoDigLandIDs[slotIndex];
    }

    /// <summary>
    /// 获取指定slot的下次挖掘时间
    /// </summary>
    public DateTime GetNextDigTime(int slotIndex)
    {
        var player = DigManager.Instance?.Player;
        if (player == null || slotIndex < 0 || slotIndex >= player.AutoDigNextTimes.Count)
            return DateTime.MinValue;

        try
        {
            return DateTime.FromBinary(player.AutoDigNextTimes[slotIndex]);
        }
        catch
        {
            return DateTime.MinValue;
        }
    }

    /// <summary>
    /// 获取指定slot距离下次挖掘的剩余时间（秒）
    /// </summary>
    public float GetTimeUntilNextDig(int slotIndex)
    {
        DateTime nextTime = GetNextDigTime(slotIndex);
        if (nextTime == DateTime.MinValue)
            return 0f;

        TimeSpan remaining = nextTime - DateTime.Now;
        return Mathf.Max(0f, (float)remaining.TotalSeconds);
    }

    // ===== 公开属性 =====
    public int MaxAutoDigSlots => maxAutoDigSlots;
    public float AutoDigInterval => _autoDigInterval;
    public bool AutoDigEnabled => _autoDigEnabled;
    public int RankGapForDomination => _rankGapForDomination;
    
    /// <summary>
    /// 🔥 加载玩家的灵脉生成状态
    /// </summary>
    private void LoadPlayerAutoDigState()
    {
        if (DigManager.Instance == null)
        {
            Debug.LogError("[AutoDigManager] ❌ DigManager.Instance 为空！");
            _isAutoDigging = false;
            return;
        }
        
        var player = DigManager.Instance.Player;
        if (player == null)
        {
            Debug.LogWarning("[AutoDigManager] ⚠️ Player为空，无法加载状态，默认停止");
            _isAutoDigging = false;
            return;
        }
        
        // 🔥 调试：输出Player对象的详细信息
        Debug.Log($"[AutoDigManager] 🔍 Player对象信息: HashCode={player.GetHashCode()}, PlayerID={player.PlayerID}");
        Debug.Log($"[AutoDigManager] 🔍 Player状态: IsAutoDiggingActive={player.IsAutoDiggingActive}, LastAutoDigCheckTime={player.LastAutoDigCheckTime}");
        
        _isAutoDigging = player.IsAutoDiggingActive;
        Debug.Log($"[AutoDigManager] 🔄 加载玩家状态: PlayerData.IsAutoDiggingActive={player.IsAutoDiggingActive} → _isAutoDigging={_isAutoDigging}");
    }
    
    /// <summary>
    /// 🔥 计算离线产出（商业化设计）
    /// </summary>
    private void CalculateOfflineRewards()
    {
        var player = DigManager.Instance?.Player;
        if (player == null)
        {
            Debug.LogWarning("[AutoDigManager] ⚠️ Player为空，无法计算离线产出");
            return;
        }
        
        Debug.Log($"[AutoDigManager] 🔍 检查离线产出 - IsAutoDiggingActive={player.IsAutoDiggingActive}, LastAutoDigCheckTime={player.LastAutoDigCheckTime}");
        
        // 🔥 关键：检查上次是否在运行（不是检查当前状态）
        if (!player.IsAutoDiggingActive)
        {
            Debug.Log("[AutoDigManager] 💤 上次退出时是暂停状态，不发放离线产出");
            return;
        }
        
        Debug.Log("[AutoDigManager] ✅ 上次退出时是运行状态，计算离线产出...");
        
        // 获取上次检查时间
        if (player.LastAutoDigCheckTime == 0)
        {
            player.LastAutoDigCheckTime = DateTime.Now.ToBinary();
            DigManager.Instance?.SavePlayerData();
            Debug.Log("[AutoDigManager] 🆕 首次运行，初始化时间");
            return;
        }
        
        DateTime lastTime;
        try
        {
            lastTime = DateTime.FromBinary(player.LastAutoDigCheckTime);
            Debug.Log($"[AutoDigManager] 📅 上次退出时间: {lastTime:yyyy-MM-dd HH:mm:ss}");
        }
        catch (Exception e)
        {
            Debug.LogError($"[AutoDigManager] ❌ 时间解析失败: {e.Message}");
            lastTime = DateTime.Now;
        }
        
        // 计算离线时长
        TimeSpan offlineTime = DateTime.Now - lastTime;
        float offlineSeconds = (float)offlineTime.TotalSeconds;
        
        Debug.Log($"[AutoDigManager] 📅 当前时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        Debug.Log($"[AutoDigManager] ⏰ 离线时长: {offlineTime.TotalMinutes:F1} 分钟 ({offlineSeconds:F0} 秒)");
        
        // 如果离线时间少于1个间隔，不发放奖励
        if (offlineSeconds < _autoDigInterval)
        {
            Debug.Log($"[AutoDigManager] ⏱️ 离线时间不足{_autoDigInterval}秒，无离线产出");
            player.LastAutoDigCheckTime = DateTime.Now.ToBinary();
            DigManager.Instance?.SavePlayerData();
            return;
        }
        
        // 🔥 商业化计算：离线期间应产出的次数
        int totalGenerations = Mathf.FloorToInt(offlineSeconds / _autoDigInterval);
        
        // 🎯 限制离线产出上限（防止玩家离线太久获得过多奖励）
        int maxOfflineGenerations = Mathf.FloorToInt(_maxOfflineHours * 3600 / _autoDigInterval);
        int actualGenerations = Mathf.Min(totalGenerations, maxOfflineGenerations);
        
        Debug.Log($"[AutoDigManager] 💰 离线产出计算: 理论产出{totalGenerations}次，实际产出{actualGenerations}次（上限{maxOfflineGenerations}次 = {_maxOfflineHours}小时）");
        
        // 统计当前有多少个活跃槽位
        int activeSlots = 0;
        for (int i = 0; i < player.AutoDigLandIDs.Count; i++)
        {
            if (!string.IsNullOrEmpty(player.AutoDigLandIDs[i]))
                activeSlots++;
        }
        Debug.Log($"[AutoDigManager] 🎰 活跃槽位数量: {activeSlots}");
        
        // 为每个槽位发放奖励
        int totalLandsGenerated = 0;
        bool reachedCapacity = false; // 🔧 标记是否因达到上限而停止
        
        for (int i = 0; i < player.AutoDigLandIDs.Count; i++)
        {
            if (i >= player.AutoDigNextTimes.Count) continue;
            
            string landID = player.AutoDigLandIDs[i];
            if (string.IsNullOrEmpty(landID)) continue;
            
            var landConfig = ConfigSystem.ConfigManager.Instance?.GetLandConfig(landID);
            string landName = landConfig != null ? landConfig.LandName : landID;
            
            Debug.Log($"[AutoDigManager] 🎁 槽位{i} ({landName}): 发放{actualGenerations}次离线产出...");
            
            // 发放该槽位的离线奖励
            for (int j = 0; j < actualGenerations; j++)
            {
                // 🔧 每次产出前检查是否已达到上限
                if (LootDropSystem.Instance != null && LootDropSystem.Instance.IsAtMaxCapacity())
                {
                    Debug.LogWarning($"[AutoDigManager] ⚠️ 待拾取战利品已达上限，停止离线产出 (槽位{i}，已产出{j}次)");
                    reachedCapacity = true;
                    break;
                }
                
                GenerateLandDeed(landID);
                totalLandsGenerated++;
            }
            
            // 如果达到上限，跳出外层循环
            if (reachedCapacity)
            {
                Debug.Log($"[AutoDigManager] ⏸️ 因达到上限，剩余槽位的离线产出将在玩家拾取后继续");
                break;
            }
            
            Debug.Log($"[AutoDigManager] ✅ 槽位{i}离线产出完成");
            
            // 更新下次生成时间为现在+间隔
            player.AutoDigNextTimes[i] = DateTime.Now.AddSeconds(_autoDigInterval).ToBinary();
        }
        
        // 更新检查时间
        player.LastAutoDigCheckTime = DateTime.Now.ToBinary();
        DigManager.Instance?.SavePlayerData();
        
        // 🔧 显示离线产出统计（区分是否因上限停止）
        if (reachedCapacity)
        {
            int currentPending = LootDropSystem.Instance?.GetCurrentPendingCount() ?? 0;
            int maxPending = LootDropSystem.Instance?.GetMaxPendingLootCount() ?? 0;
            Debug.Log($"[AutoDigManager] ⚠️ 离线产出因达到上限而停止！已生成 {totalLandsGenerated} 个地块 (待拾取: {currentPending}/{maxPending})");
            Debug.Log($"[AutoDigManager] 💡 提示：拾取战利品后，剩余的离线产出会在下次计时器触发时继续");
        }
        else
        {
            Debug.Log($"[AutoDigManager] 🎉 离线产出完成！共生成 {totalLandsGenerated} 个地块（{activeSlots}个槽位 × {actualGenerations}次）");
        }
        
        // 🎉 可选：显示一个UI弹窗告知玩家获得了离线奖励
        // TODO: ShowOfflineRewardPopup(totalLandsGenerated);
    }
}
