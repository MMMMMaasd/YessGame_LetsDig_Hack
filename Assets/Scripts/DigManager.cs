using System.Collections.Generic;
using UnityEngine;

public class DigManager : MonoBehaviour
{
    public static DigManager Instance { get; private set; }
    public PlayerData Player;
    public string CurrentLandGradeID = ""; // 当前要生成的地块类型ID
    public TreasureLand CurrentLand { get; set; } // 当前地块对象
    
    // 🔥 初始化完成标志（供其他Manager等待）
    public bool IsInitialized { get; private set; } = false;

    private float passiveIncomeTimer = 0f;
    private float passiveIncomeInterval = 10f; // 每10秒产金，现在支持动态配置
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            
            // 确保GameConfigManager先初始化
            StartCoroutine(InitializeAfterGameConfig());
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    private System.Collections.IEnumerator InitializeAfterGameConfig()
    {
        // 首先初始化新的ConfigSystem
        if (ConfigSystem.ConfigManager.Instance != null)
        {
            // 等待配置系统加载完成
            while (!ConfigSystem.ConfigManager.Instance.IsLoaded)
            {
                yield return null;
            }
            // Debug.Log("DigManager: 新ConfigSystem已加载完成");
        }
        
        // 等待GameConfigManager初始化
        while (GameConfigManager.Instance == null)
        {
            yield return null;
        }
        
        // 等待LandConfigManager初始化
        while (LandConfigManager.Instance == null)
        {
            yield return null;
        }
        
        // 等待TreasureExpManager初始化
        while (TreasureExpManager.Instance == null)
        {
            yield return null;
        }
        
        // 等待一帧确保配置完全加载
        yield return null;
        
        // 检查地块配置是否正确加载
        if (GameConfigManager.Instance.gameConfig.landGradeConfigs.Count == 0)
        {
            Debug.LogWarning("GameConfig中地块配置为空，尝试刷新配置...");
            LandConfigManager.Instance.UpdateGameConfigWithLandConfigs();
            yield return null;
        }
        
        // 保存Inspector中设置的PlayerID（如果有的话）
        string inspectorPlayerID = "";
        if (Player != null && !string.IsNullOrEmpty(Player.PlayerID))
        {
            inspectorPlayerID = Player.PlayerID;
            Debug.Log($"检测到Inspector中设置的PlayerID: {inspectorPlayerID}");
        }
        
        // 🔧 修复：先确定PlayerID，再尝试加载存档，最后才创建新数据
        string targetPlayerID = "";
        if (!string.IsNullOrEmpty(inspectorPlayerID))
        {
            targetPlayerID = inspectorPlayerID;
            Debug.Log($"使用Inspector中设置的PlayerID: {targetPlayerID}");
        }
        else
        {
            // 🔥 关键修复：使用持久化的默认PlayerID，避免每次启动都生成新ID
            const string DEFAULT_PLAYER_ID_KEY = "DefaultPlayerID";
            if (PlayerPrefs.HasKey(DEFAULT_PLAYER_ID_KEY))
            {
                targetPlayerID = PlayerPrefs.GetString(DEFAULT_PLAYER_ID_KEY);
                Debug.Log($"[DigManager] ✅ 从PlayerPrefs读取持久PlayerID: {targetPlayerID}");
            }
            else
            {
                // 第一次启动：生成新的PlayerID并保存
                targetPlayerID = System.Guid.NewGuid().ToString();
                PlayerPrefs.SetString(DEFAULT_PLAYER_ID_KEY, targetPlayerID);
                PlayerPrefs.Save();
                Debug.Log($"[DigManager] 🆕 首次启动，生成并保存新PlayerID: {targetPlayerID}");
            }
        }
        
        // 先尝试加载已有存档
        bool isExistingPlayer = false;
        
        // 🔥 调试：检查 PlayerPrefs 中的原始数据
        string debugKey = "PlayerData_" + targetPlayerID;
        if (PlayerPrefs.HasKey(debugKey))
        {
            string rawJson = PlayerPrefs.GetString(debugKey);
            Debug.Log($"[DigManager] 🔍 PlayerPrefs原始数据存在，key={debugKey}");
            if (rawJson.Contains("\"IsAutoDiggingActive\":true"))
            {
                Debug.Log($"[DigManager] ✅ PlayerPrefs中包含 IsAutoDiggingActive=true");
            }
            else if (rawJson.Contains("\"IsAutoDiggingActive\":false"))
            {
                Debug.Log($"[DigManager] ⚠️ PlayerPrefs中包含 IsAutoDiggingActive=false");
            }
            else
            {
                Debug.LogWarning($"[DigManager] ⚠️ PlayerPrefs中找不到 IsAutoDiggingActive");
            }
        }
        else
        {
            Debug.LogWarning($"[DigManager] ⚠️ PlayerPrefs中不存在key: {debugKey}");
        }
        
        PlayerData loaded = PlayerDataStorage.Load(targetPlayerID);
        if (loaded != null && loaded.PlayerID == targetPlayerID)
        {
            Player = loaded; // 老玩家：使用存档数据
            isExistingPlayer = true;
            // Debug.Log($"[PlayerData] 🔄 加载已存在存档: PlayerID={Player.PlayerID}, Gold={Player.Gold:N0}, 宝物数量={Player.Inventory.Count}");
            // Debug.Log($"[PlayerData] 🔍 Player对象: HashCode={Player.GetHashCode()}");
            // Debug.Log($"[PlayerData] 🔍 加载后状态: IsAutoDiggingActive={Player.IsAutoDiggingActive}, LastAutoDigCheckTime={Player.LastAutoDigCheckTime}");
            
            // 🆕 迁移聚宝盆数据（从旧容量系统到新容量系统）
            Player.MigrateTreasureBowlData();
            // Debug.Log($"[PlayerData] 🔍 聚宝盆迁移后: IsAutoDiggingActive={Player.IsAutoDiggingActive}");
            
            // ⚠️ 移除：CheckAndResetDailyData() 和 SavePlayerData() 已移至统一位置
            // 在新老玩家分支合并后统一调用
        }
        else
        {
            // 新玩家：创建新的PlayerData
            Player = new PlayerData();
            Player.PlayerID = targetPlayerID;
            Player.InitializeAsNewPlayer(); // 🔧 修复：只对新玩家进行完整初始化
            Debug.Log($"[PlayerData] 🆕 创建新玩家数据: PlayerID={Player.PlayerID}");
            
            // 🆕 初始化聚宝盆数据（新玩家）
            Player.MigrateTreasureBowlData();
            
            // 🔥 关键修复：新玩家的LastDailyResetDate设置为空字符串
            // 这样在后续的CheckAndResetDailyData()中会触发每日重置，赠送3个挑战契
            Player.LastDailyResetDate = "";
            Debug.Log("[DigManager] 🎁 新玩家LastDailyResetDate设置为空，将触发首次每日重置");
        }
        
        // 🔥 关键修复1：PlayerData加载完成后，先初始化ItemManager
        // 这样才能确保ItemManager在正确的PlayerData上初始化，并加载物品配置
        if (ItemSystem.ItemManager.Instance != null)
        {
            Debug.Log("[DigManager] 🎯 PlayerData已加载，开始初始化ItemManager...");
            ItemSystem.ItemManager.Instance.InitializeAfterPlayerDataLoaded();
            Debug.Log("[DigManager] ✅ ItemManager初始化完成，物品配置已加载");
        }
        else
        {
            Debug.LogWarning("[DigManager] ⚠️ ItemManager实例不存在！");
        }
        
        // 🔥 关键修复2：ItemManager初始化后，再检查并重置每日数据
        // 这样DailyReset()赠送挑战契时，ItemManager已经加载了物品配置
        // 新玩家：LastDailyResetDate为空 → 触发每日重置 → 赠送3个挑战契
        // 老玩家：如果日期变化 → 触发每日重置 → 赠送3个挑战契
        Debug.Log("[DigManager] 🔍 检查每日数据重置...");
        Player.CheckAndResetDailyData();
        
        // 保存检查后的数据
        SavePlayerData();
        
        // 🔧 新增：确保所有玩家（新老玩家）都有正确的地块解锁状态
        EnsureLandUnlockStatus();
        
        // 🔧 新增：为现有的TreasureInstance刷新品质（修复品质持久化问题）
        RefreshTreasureQualities();
        
        // 🆕 刷新所有展台宝物的展台状态（初始化ShowcaseLevel和ShowcaseIndex）
        if (Player != null)
        {
            Player.RefreshAllShowcaseTreasureStates();
        }
        
        // 调用遗留逻辑处理其他初始化
        InitOrLoadPlayerDataLegacy();
        
        // ⭐ 关键：如果是新玩家，最后用CSV覆盖金币值并立即保存
        if (!isExistingPlayer)
        {
            Debug.Log($"[DigManager] 新玩家最终金币设置，当前: {Player.Gold:N0}");
            Player.InitializeWithConfig(); // 只设置金币，其他保持不变
            Debug.Log($"[DigManager] 新玩家最终金币: {Player.Gold:N0}");
            
            // ⭐ 立即保存新玩家数据，确保CSV配置被持久化
            SavePlayerData();
            Debug.Log($"[DigManager] 新玩家数据已保存，金币: {Player.Gold:N0}");
        }
        
        // 重置地块ID计数器（保留用于调试，但不再用于幸运值系统）
        TreasureLand.nextLandID = 0;
        
        // 从GameConfigManager获取配置
        if (GameConfigManager.Instance != null)
        {
            passiveIncomeInterval = GameConfigManager.Instance.gameConfig.passiveIncomeInterval;
            Debug.Log($"DigManager: 从GameConfig获取被动收入间隔: {passiveIncomeInterval}秒");
        }
        
        // 确保UIRefreshManager存在
        EnsureUIRefreshManager();
        
        // 打印当前地块配置信息
        if (GameConfigManager.Instance != null && GameConfigManager.Instance.gameConfig != null)
        {
            var landConfigs = GameConfigManager.Instance.gameConfig.landGradeConfigs;
            Debug.Log($"DigManager: 当前GameConfig中包含 {landConfigs.Count} 个地块配置");
            foreach (var config in landConfigs)
            {
                Debug.Log($"  - {config.landID}: {config.rows}x{config.cols}, 价格: {config.price}");
            }
        }
        
        // 🔥 设置初始化完成标志
        IsInitialized = true;
        
        // Debug.Log($"[DigManager] ✅ 初始化完成 - Player.HashCode={Player.GetHashCode()}, PlayerID={Player.PlayerID}, IsAutoDiggingActive={Player.IsAutoDiggingActive}");
        
        // 🎁 通知LootDropSystem刷新显示（确保游戏启动时显示待拾取战利品）
        if (LootDropSystem.Instance != null && Player.PendingLootDrops != null && Player.PendingLootDrops.Count > 0)
        {
            // Debug.Log($"[DigManager] 🎁 触发战利品UI刷新，待拾取数量: {Player.PendingLootDrops.Count}");
            LootDropSystem.Instance.TriggerRefresh();
        }
    }
    // 确保PlayerID有值
    private void EnsurePlayerId()
    {
        if (string.IsNullOrEmpty(Player.PlayerID))
        {
            // 使用固定的测试ID，方便测试
            Player.PlayerID = "test_player_001";
            // Debug.Log($"使用默认测试PlayerID: {Player.PlayerID}");
        }
        else
        {
            // Debug.Log($"使用指定的PlayerID: {Player.PlayerID}");
        }
    }
    // 全局事件：玩家数据变更
    public static event System.Action OnPlayerDataChanged;
    public void NotifyPlayerDataChanged()
    {
        OnPlayerDataChanged?.Invoke();
    }
    
    // 旧的手动身价计算方法已移除，现在身价通过NetWorth属性实时计算
    
    // 重置幸运值（进入地块挖掘界面时调用）
    public void ResetLuckValue()
    {
        if (LuckValueManager.Instance != null)
        {
            LuckValueManager.Instance.ResetLuckValueForNewLand();
        }
        else
        {
            // 备用逻辑
            if (Player != null)
            {
                Player.CurrentLuckValue = 0;
                Debug.Log("[DigManager] 幸运值已重置为0（备用逻辑）");
            }
        }
    }
    
    // 增加幸运值（挖到任何对象时调用）
    public void IncreaseLuckValue()
    {
        if (LuckValueManager.Instance != null && CurrentLand != null)
        {
            bool increased = LuckValueManager.Instance.TryIncreaseLuckValue(CurrentLand.LandID);
            if (increased)
            {
                Debug.Log($"[DigManager] 幸运值增加成功，地块ID: {CurrentLand.LandID}");
            }
        }
        else
        {
            Debug.LogWarning("[DigManager] LuckValueManager或CurrentLand为空");
        }
    }
    
    // 清零幸运值（挖空地块或结束挖掘时调用）
    public void ClearLuckValue()
    {
        if (Player != null)
        {
            Player.CurrentLuckValue = 0;
            Player.LandsThatGaveLuck.Clear(); // 清空地块幸运值记录
            Debug.Log("幸运值已清零，地块幸运值记录已清空");
        }
    }

    /// <summary>
    /// 确保玩家有正确的地块解锁状态（新老玩家通用）
    /// </summary>
    private void EnsureLandUnlockStatus()
    {
        if (Player == null)
        {
            Debug.LogError("[DigManager] Player为空，无法确保地块解锁状态");
            return;
        }
        
        Debug.Log($"[DigManager] 开始确保地块解锁状态，玩家官爵ID: {Player.CurrentRankID}");
        
        // 确保UnlockedLandIDs已初始化
        if (Player.UnlockedLandIDs == null)
        {
            Player.UnlockedLandIDs = new List<string>();
            // Debug.Log("[DigManager] UnlockedLandIDs已初始化");
        }
        
        // 通过RankManager更新解锁地块
        var rankManager = RankSystem.RankManager.Instance;
        if (rankManager != null)
        {
            Debug.Log("[DigManager] RankManager可用，更新地块解锁状态");
            rankManager.UpdateUnlockedLands();
        }
        else
        {
            Debug.LogWarning("[DigManager] RankManager不可用，稍后会在PlayerData.InitializeWithConfig中处理");
        }
        
        Debug.Log($"[DigManager] 地块解锁状态确保完成，当前解锁: {Player.UnlockedLandIDs.Count}个地块");
    }
    
    // 初始化或加载玩家数据的遗留逻辑（保持兼容性）
    public void InitOrLoadPlayerDataLegacy()
    {
        // 🔧 修复：这个方法现在只处理其他初始化逻辑
        // 玩家数据的加载已经在上面的InitializeAfterGameConfig中处理，不再重复加载
        
        // 游戏启动时重置幸运值为0
        if (Player != null)
        {
            Player.CurrentLuckValue = 0;
            Debug.Log("游戏启动，幸运值已重置为0");
        }
        
        Debug.Log($"[DigManager] InitOrLoadPlayerDataLegacy完成，当前PlayerID={Player?.PlayerID}");
    }

    public void SavePlayerData()
    {
        PlayerDataStorage.Save(Player);
    }

    public void LoadPlayerData()
    {
        if (!string.IsNullOrEmpty(Player.PlayerID))
            Player = PlayerDataStorage.Load(Player.PlayerID);
    }

    public void CollectTreasure(TreasureInstance treasure)
    {
        // 🔧 修复：检查玩家是否已经拥有这个宝物（使用TreasureID比较）
        TreasureInstance existingTreasure = null;
        foreach (var invTreasure in Player.Inventory)
        {
            if (!string.IsNullOrEmpty(invTreasure.TreasureID) && !string.IsNullOrEmpty(treasure.TreasureID) && 
                invTreasure.TreasureID == treasure.TreasureID)
            {
                existingTreasure = invTreasure;
                break;
            }
        }

        if (existingTreasure != null)
        {
            // ⭐ 星级系统：玩家已经拥有这个宝物，获得灵魄item
            Debug.Log($"[DigManager] 检测到重复宝物: {existingTreasure.TreasureID}");
            
            int essenceItemID = existingTreasure.GetEssenceItemID();
            Debug.Log($"[DigManager] 灵魄ItemID: {essenceItemID}");
            
            if (essenceItemID > 0)
            {
                // 检查ItemManager
                if (ItemSystem.ItemManager.Instance == null)
                {
                    Debug.LogError($"[DigManager] ❌ ItemManager.Instance为空！");
                }
                else
                {
                    // 获得灵魄item
                    bool success = ItemSystem.ItemManager.Instance.AddItem(essenceItemID, 1);
                    Debug.Log($"⭐ 获得重复宝物！获得 {existingTreasure.Template?.treasureName}灵魄 x1 (ItemID: {essenceItemID})，添加结果: {success}");
                    
                    // 验证是否真的添加了
                    int currentAmount = ItemSystem.ItemManager.Instance.GetItemAmount(essenceItemID);
                    Debug.Log($"[DigManager] ✅ 验证：当前拥有灵魄数量: {currentAmount}");
                }
            }
            else
            {
                Debug.LogWarning($"[DigManager] 无法获取宝物 {treasure.TreasureID} 的灵魄ItemID");
            }
            
            // 尝试增加幸运值（只有在当前地块还没有给过幸运值时才增加）
            IncreaseLuckValue();
            
            // 保存数据
            SavePlayerData();
            NotifyPlayerDataChanged();
            
            // 🔥 修复：标记金币速度缓存为脏，触发重新计算
            TreasureMathSystem_GoldSpeed.MarkDirty();
        }
        else
        {
            // 玩家第一次获得这个宝物，添加到库存
            if (!Player.Inventory.Contains(treasure))
            {
                Player.Inventory.Add(treasure);
                treasure.IsInInventory = true;
                treasure.IsInLand = false;
                Debug.Log($"获得新宝物：{treasure.TreasureID} (1级)");
                
                // 尝试增加幸运值（只有在当前地块还没有给过幸运值时才增加）
                IncreaseLuckValue();
                
                SavePlayerData();
                NotifyPlayerDataChanged();
                
                // 🔥 修复：标记金币速度缓存为脏，触发重新计算
                TreasureMathSystem_GoldSpeed.MarkDirty();
                
                // 重新计算身价
                var equipDb = Resources.Load<PersonalEquipDatabase>("Data/PersonalEquipDatabase");
                var yardDb = Resources.Load<PersonalYardDecorDatabase>("Data/PersonalYardDecorDatabase");
                // 身价现在会自动更新，不需要手动计算
                Debug.Log($"获得新宝物后身价: {NetWorthFormatter.FormatNetWorth(Player.NetWorth)}");
            }
        }
    }

    // 批量收集宝物（支持多个相同宝物的升级）
    public void CollectTreasures(List<TreasureInstance> treasures)
    {
        if (treasures == null || treasures.Count == 0) return;

        // 按宝物名称分组
        var treasureGroups = new Dictionary<string, List<TreasureInstance>>();
        foreach (var treasure in treasures)
        {
            if (treasure?.Template != null)
            {
                string treasureName = treasure.Template.treasureName;
                if (!treasureGroups.ContainsKey(treasureName))
                {
                    treasureGroups[treasureName] = new List<TreasureInstance>();
                }
                treasureGroups[treasureName].Add(treasure);
            }
        }

        // 处理每组宝物
        foreach (var kvp in treasureGroups)
        {
            string treasureName = kvp.Key;
            List<TreasureInstance> treasureList = kvp.Value;
            int count = treasureList.Count;

            // 检查玩家是否已经拥有这个宝物
            TreasureInstance existingTreasure = null;
            foreach (var invTreasure in Player.Inventory)
            {
                if (invTreasure.Template != null && invTreasure.Template.treasureName == treasureName)
                {
                    existingTreasure = invTreasure;
                    break;
                }
            }

            if (existingTreasure != null)
            {
                // ⭐ 星级系统：玩家已经拥有这个宝物，获得灵魄item
                int essenceItemID = existingTreasure.GetEssenceItemID();
                
                if (essenceItemID > 0)
                {
                    // 获得count个灵魄item
                    ItemSystem.ItemManager.Instance?.AddItem(essenceItemID, count);
                    Debug.Log($"⭐ 获得重复宝物！获得 {treasureName}灵魄 x{count} (ItemID: {essenceItemID})");
                }
                else
                {
                    Debug.LogWarning($"[DigManager] 无法获取宝物 {treasureName} 的灵魄ItemID");
                }
            }
            else
            {
                // 玩家第一次获得这个宝物，添加到库存
                var firstTreasure = treasureList[0];
                if (!Player.Inventory.Contains(firstTreasure))
                {
                    // ⭐ 星级系统：新宝物从0星开始
                    firstTreasure.Level = 1;
                    firstTreasure.Star = 0;
                    firstTreasure.StarProgress = 0;
                    firstTreasure.MaxLevel = 100;
                    
                    Player.Inventory.Add(firstTreasure);
                    firstTreasure.IsInInventory = true;
                    firstTreasure.IsInLand = false;
                    
                    // ⭐ 如果挖到多个，第一个进背包，其他的转为灵魄
                    if (count > 1)
                    {
                        int essenceItemID = firstTreasure.GetEssenceItemID();
                        if (essenceItemID > 0)
                        {
                            ItemSystem.ItemManager.Instance?.AddItem(essenceItemID, count - 1);
                            Debug.Log($"获得新宝物：{treasureName} (1级0星) + {treasureName}灵魄 x{count - 1}");
                        }
                    }
                    else
                    {
                        Debug.Log($"获得新宝物：{treasureName} (1级0星)");
                    }
                }
            }
        }

        // 尝试增加幸运值（只有在当前地块还没有给过幸运值时才增加）
        IncreaseLuckValue();
        
        // 保存数据
        SavePlayerData();
        NotifyPlayerDataChanged();
        
        // 🔥 修复：标记金币速度缓存为脏，触发重新计算
        TreasureMathSystem_GoldSpeed.MarkDirty();
        
        // 重新计算身价
        var equipDb = Resources.Load<PersonalEquipDatabase>("Data/PersonalEquipDatabase");
        var yardDb = Resources.Load<PersonalYardDecorDatabase>("Data/PersonalYardDecorDatabase");
        // 身价现在会自动更新，不需要手动计算
        Debug.Log($"宝物收集后身价: {NetWorthFormatter.FormatNetWorth(Player.NetWorth)}");
    }

    public bool SpendGold(int amount)
    {
        if (Player.Gold >= amount)
        {
            Player.Gold -= amount;
            
            // 金币不再是Item，直接在PlayerData中管理，无需同步到ItemManager
            
            SavePlayerData();
            NotifyPlayerDataChanged(); // 通知UI更新
            Debug.Log($"DigManager.SpendGold: 消费金币 {amount}，当前总金币: {Player.Gold}");
            return true;
        }
        return false;
    }

    public void AddGold(long amount)
    {
        Player.Gold += amount;
        
        // 金币不再是Item，直接在PlayerData中管理，无需同步到ItemManager
        
        // 🔥 标记收益计算缓存为脏（需要重新计算）
        TreasureMathSystem_GoldSpeed.MarkDirty();
        
        SavePlayerData();
        NotifyPlayerDataChanged(); // 通知UI更新
        // Debug.Log($"DigManager.AddGold: 添加金币 {amount}，当前总金币: {Player.Gold}");
    }

    [ContextMenu("清空本地玩家数据")]
    public void ClearPlayerData()
    {
        if (!string.IsNullOrEmpty(Player.PlayerID))
            PlayerDataStorage.Clear(Player.PlayerID);
        Player = new PlayerData();
        SavePlayerData();
    }

    void Update()
    {
        // 🔴 旧的被动收入系统已停用
        // 现在金币产出完全由 YardVisitorManager 中的访客spawn触发
        // 不再使用timer定时发放金币
        
        // 访客计算和金币发放 - 独立于UI刷新
        // passiveIncomeTimer += Time.deltaTime;
        // if (passiveIncomeTimer >= passiveIncomeInterval)
        // {
        //     passiveIncomeTimer = 0f;
        //     GrantPassiveIncome();
        // }
    }
    
    /// <summary>
    /// 确保UIRefreshManager存在
    /// </summary>
    private void EnsureUIRefreshManager()
    {
        if (UIRefreshManager.Instance == null)
        {
            // 创建UIRefreshManager GameObject
            GameObject uiRefreshManagerGO = new GameObject("UIRefreshManager");
            uiRefreshManagerGO.AddComponent<UIRefreshManager>();
            DontDestroyOnLoad(uiRefreshManagerGO);
            Debug.Log("[DigManager] 已创建UIRefreshManager实例");
        }
    }
    
    private void GrantPassiveIncome()
    {
        if (Player.Showcases == null) return;
        float totalIncome = 0f;
        var yardDb = Resources.Load<PersonalYardDecorDatabase>("Data/PersonalYardDecorDatabase");
        int visitorCount = Player.GetVisitorCount(yardDb);
        foreach (var treasure in Player.Showcases)
        {
            if (treasure != null && treasure.Template != null)
            {
                // 使用考虑等级的被动收入
                totalIncome += treasure.GetActualPassiveIncome() * visitorCount;
            }
        }
        if (totalIncome > 0f)
        {
            // 直接将被动收入给玩家（不触发UI刷新）
            int roundedIncome = Mathf.RoundToInt(totalIncome);
            Player.Gold += roundedIncome;
            SavePlayerData();
            Debug.Log($"[PassiveIncome] 玩家直接获得被动金币：{totalIncome:F1} (访客数:{visitorCount})");
            
            // 聚宝盆获得额外奖励（基础收入的一定比例）
            GrantTreasureBowlBonus(totalIncome);
        }
    }
    
    private void GrantTreasureBowlBonus(float baseIncome)
    {
        // 从GameConfig获取聚宝盆奖励比例
        float bonusRate = 0.2f; // 默认值
        if (GameConfigManager.Instance != null && GameConfigManager.Instance.gameConfig != null)
        {
            bonusRate = GameConfigManager.Instance.gameConfig.treasureBowlBonusRate;
        }
        
        int bonusAmount = Mathf.RoundToInt(baseIncome * bonusRate);
        
        if (bonusAmount > 0)
        {
            Player.AddToTreasureBowl(bonusAmount);
            Debug.Log($"[TreasureBowlBonus] 聚宝盆额外奖励：{bonusAmount} (基础收入的{bonusRate * 100:F1}%)");
        }
    }
    
    /// <summary>
    /// 初始化未设置品质的TreasureInstance（只对新宝物或品质为默认值的宝物）
    /// </summary>
    private void RefreshTreasureQualities()
    {
        if (Player?.Inventory == null) return;
        
        int initializedCount = 0;
        foreach (var treasureInstance in Player.Inventory)
        {
            if (treasureInstance != null)
            {
                // 🔧 修复：只对品质为默认值（5）的宝物进行初始化，保留玩家淬炼的品质
                if (treasureInstance.Quality == 5) // 默认品质，可能需要从配置初始化
                {
                    var config = ConfigSystem.ConfigManager.Instance?.GetTreasureConfigByName(treasureInstance.TreasureID);
                    if (config != null && config.Quality != 5) // 配置中的品质不是5，说明需要更新
                    {
                        treasureInstance.Quality = config.Quality;
                        initializedCount++;
                        // Debug.Log($"[DigManager] 初始化宝物品质: {treasureInstance.TreasureID} = {treasureInstance.Quality}");
                    }
                }
            }
        }
        
        // 也处理展台中的宝物品质
        if (Player.Showcases != null)
        {
            foreach (var showcaseTreasure in Player.Showcases)
            {
                if (showcaseTreasure != null && showcaseTreasure.Quality == 5)
                {
                    var config = ConfigSystem.ConfigManager.Instance?.GetTreasureConfigByName(showcaseTreasure.TreasureID);
                    if (config != null && config.Quality != 5)
                    {
                        showcaseTreasure.Quality = config.Quality;
                        initializedCount++;
                        // Debug.Log($"[DigManager] 初始化展台宝物品质: {showcaseTreasure.TreasureID} = {showcaseTreasure.Quality}");
                    }
                }
            }
        }
        
        // Debug.Log($"[DigManager] 初始化了 {initializedCount} 个宝物的品质");
    }
    
    /// <summary>
    /// 🔥 游戏退出时保存数据
    /// </summary>
    private void OnApplicationQuit()
    {
        if (Player != null)
        {
            Debug.Log($"[DigManager] 🚪 游戏退出 (PlayerID={Player.PlayerID})");
            Debug.Log($"[DigManager] 🔍 退出前状态: Gold={Player.Gold}, PlayerItems={Player.PlayerItems?.Count ?? 0}");
            
            // ❌ 移除！GameDataAutoSaver已经在OnApplicationQuit中保存了
            // 避免重复保存导致数据覆盖问题
            // SavePlayerData();
            
            Debug.Log($"[DigManager] ✅ 退出完成（数据由GameDataAutoSaver统一保存）");
        }
    }
    
    /// <summary>
    /// 🔥 游戏暂停时保存数据（支持移动平台）
    /// </summary>
    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus && Player != null)
        {
            Debug.Log("[DigManager] ⏸️ 游戏暂停，保存玩家数据...");
            SavePlayerData();
            Debug.Log($"[DigManager] ✅ 玩家数据已保存 (IsAutoDiggingActive={Player.IsAutoDiggingActive})");
        }
    }
}
