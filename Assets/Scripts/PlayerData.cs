using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[System.Serializable]
public class PlayerData
{
    //// 玩家基础信息
    //
    //
    public string PlayerID;
    public string PlayerName = "玩家"; // 玩家名称
    public bool TutorialCompleted;
    public long Gold; // 🔧 改为long防止溢出
    public long Ingots; // 元宝（充值货币）🔧 改为long防止溢出
    public long Merit = 0; // 功德值（用于升官）🔧 改为long防止溢出
    public long BuildingNetWorth = 0; // 🆕 院子建筑身价累计（内部字段）
    
    public string PlayerIconPath = "player_default"; // 玩家形象图片路径（Addressables Key，Group: PlayerIcons）
    
    //// PVP斗宝系统数据
    public int PVPRating = 1000; // 斗宝积分
    public List<string> DefenseFormation = new List<string>(); // 守擂阵容（3个宝物ID）
    public string LastChallengeRefreshDate = ""; // 上次挑战列表刷新日期
    public int TodayManualRefreshCount = 0; // 今日手动刷新次数
    public int TodayChallengeCount = 0; // 今日挑战次数
    public int DailyChallengeLimit = 10; // 每日挑战次数上限
    public int PVPWins = 0; // PVP胜利次数
    public int PVPLosses = 0; // PVP失败次数
    
    // PVP胜率（计算属性）
    public float PVPWinRate
    {
        get
        {
            int totalBattles = PVPWins + PVPLosses;
            return totalBattles > 0 ? (float)PVPWins / totalBattles * 100f : 0f;
        }
    }
    
    //// 冒险系统进度
    public int AdventureProgress = 1; // 玩家当前可以挑战的最高关卡ID（从1开始）
    
    //// 战斗系统数据
    public List<string> LastBattleFormation = new List<string>(); // 上次战斗的阵容（最多3个宝物ID）
    
    //// 官爵系统数据
    public int CurrentRankID = 1;     // 当前官爵ID（默认从布衣开始）
    public long MeritPoints = 0;      // 当前功德点数（通过功德簿获得）🔧 改为long防止溢出
    public string LastSalaryClaimDate = ""; // 上次领取俸禄的日期
    
    //// 地块解锁系统数据
    public List<string> UnlockedLandIDs = new List<string>(); // 玩家已解锁的地块ID列表
    
    //// 灵脉生成系统数据 🔥（原自动挖掘系统）
    public List<string> AutoDigLandIDs = new List<string>(); // 灵脉槽中的地块ID（最多3个）
    public List<long> AutoDigNextTimes = new List<long>();   // 每个地块下次生成的时间（二进制格式）
    public Dictionary<string, int> LandObtainCounts = new Dictionary<string, int>(); // 🆕 地块获得次数统计（landID → 次数）
    public bool IsAutoDiggingActive = false;                  // 🆕 灵脉生成是否运行中
    public long LastAutoDigCheckTime = 0;                     // 🆕 上次检查时间（用于离线产出计算）
    public List<LootDropData> PendingLootDrops = new List<LootDropData>(); // 🎁 待拾取的战利品掉落
    
    //// 地块经验系统数据
    [System.NonSerialized] // 不序列化Dictionary
    public Dictionary<string, LandExperienceData> LandExperiences = new Dictionary<string, LandExperienceData>(); // 地块ID -> 经验数据
    
    // 用于序列化的地块经验数据列表
    [SerializeField]
    public List<LandExperienceData> SerializableLandExperiences = new List<LandExperienceData>();
    
    //// 物品系统数据
    [System.NonSerialized] // 不序列化Dictionary
    public Dictionary<int, ItemSystem.PlayerItem> PlayerItems = new Dictionary<int, ItemSystem.PlayerItem>(); // 物品ID -> PlayerItem
    
    // 🔧 修复：用于序列化的PlayerItems数据（JsonUtility支持List但不支持Dictionary）
    [SerializeField] 
    public List<SerializablePlayerItem> SerializablePlayerItems = new List<SerializablePlayerItem>();
    
    public bool ItemSystemInitialized = false; // 物品系统是否已初始化（区分新老玩家）
    
    //// 拜神系统
    public int SelectedGodIndex = 0; // 当前选择的神祇索引 (0=财神, 1=妈祖, 2=土地爷, 3=星君)
    public int Stamina = 10; // 每次进入新地块时的体力上限
    
    //// UI状态
    public bool IsProbabilityPopupOpen = false; // 概率弹窗是否打开
    
    //// 每日统计数据（用于公会任务等系统追踪）
    //
    //
    public string LastDailyResetDate = ""; // 上次每日重置的日期（格式：yyyy-MM-dd）
    public int TodayDigLandCount = 0;      // 今日挖掘地块数量
    public int TodayTreasureCount = 0;     // 今日挖出宝物数量
    public int TodayWatchAdCount = 0;      // 今日观看广告次数
    public int TodayLevelClearCount = 0;   // 今日完成副本次数
    public int TodayGuildActivity = 0;     // 今日公会活跃度
    
    //// 公会加入时的快照数据（用于计算公会任务的增量）
    //
    //
    public string GuildJoinDate = "";           // 加入公会的日期（格式：yyyy-MM-dd）
    public int GuildJoinDigLandCount = 0;       // 加入公会时的挖掘地块数量
    public int GuildJoinTreasureCount = 0;      // 加入公会时的宝物数量
    public int GuildJoinWatchAdCount = 0;       // 加入公会时的观看广告次数
    public int GuildJoinLevelClearCount = 0;    // 加入公会时的完成副本次数
    
    //// 公会矿山数据
    //
    //
    public int MineStamina = 30;                        // 当前矿山体力（每日30次）
    public int MaxMineStamina = 30;                     // 最大矿山体力
    public long LastMineStaminaRefreshTime = 0;         // 🆕 上次体力刷新时间（Unix时间戳，用于每小时+5体力）
    public int TodayMineDigCount = 0;                   // 今日挖矿次数
    public long TodayMineContribution = 0;              // 今日挖矿贡献点 🔧 改为long防止溢出
    public long TotalMineContribution = 0;              // 累计挖矿贡献点 🔧 改为long防止溢出
    public string LastMineDailyResetDate = "";          // 上次每日挖矿重置日期
    public List<string> ClaimedMineTreasureIDs = new List<string>();  // 已领取的矿山宝物ID列表
    public List<string> ClaimedMineItemIDs = new List<string>();      // 🆕 已领取的矿山物品ID列表
    
    //// 公会冷却系统数据
    //
    //
    public long LastGuildLeaveTime = 0;                 // 🆕 上次退出公会的时间（Unix时间戳，用于冷却时间检查）
    
    // 🆕 公会砍价记录（bargainID → 最后砍价时间的Unix时间戳）
    public Dictionary<string, long> GuildBargainRecords = new Dictionary<string, long>();
    
    // 🆕 公会砍价购买记录（已购买的 bargainID 列表）
    public List<string> PurchasedBargainIDs = new List<string>();
    
    // 已领取的矿山物品记录（序列化用）
    [SerializeField]
    public List<SerializableClaimedMineItem> SerializableClaimedMineItems = new List<SerializableClaimedMineItem>();
    
    // 运行时字典（不序列化）
    [System.NonSerialized]
    public Dictionary<int, int> ClaimedMineItems = new Dictionary<int, int>();
    
    
    //// 玩家宝物相关信息
    //
    //
    // 玩家宝物数据结构
    // 玩家拥有的所有宝物，List，含宝物等级
    // 玩家展示出来的所有宝物
    // 玩家的展柜宝物位置信息
    // 玩家解锁的展柜数量
    public List<TreasureInstance> Inventory = new List<TreasureInstance>();
    public List<TreasureInstance> Showcases = null; // 展台宝物列表
    public List<int> ShowcaseStatus = null; // 0=空，1=有宝物
    public int UnlockedShowcasePanels = 2; // 已解锁的展示格数量（初始：1个特殊格+1个普通格）
    public int ShowcasePanelUnlockCost = 1000; // 解锁新展示格的基础费用
    public List<TreasurePosition> TreasurePositions = new List<TreasurePosition>(); // 宝物位置信息列表
    
    // 🔥 增量游戏改革：展台等级系统
    public List<int> ShowcaseLevels = null; // 每个展台的等级（与Showcases对应，初始全为1）
    
    // ========================================
    // 🆕 展台维护方法
    // ========================================
    
    /// <summary>
    /// 将宝物放入指定展台（维护展台状态闭环）
    /// </summary>
    public void PlaceTreasureOnShowcase(TreasureInstance treasure, int showcaseIndex)
    {
        if (treasure == null)
        {
            Debug.LogWarning("[PlayerData] 尝试放入空宝物到展台");
            return;
        }
        
        if (Showcases == null || showcaseIndex < 0 || showcaseIndex >= Showcases.Count)
        {
            Debug.LogError($"[PlayerData] 展台索引{showcaseIndex}无效，展台数量: {Showcases?.Count ?? 0}");
            return;
        }
        
        if (ShowcaseLevels == null || showcaseIndex >= ShowcaseLevels.Count)
        {
            Debug.LogError($"[PlayerData] 展台等级列表索引{showcaseIndex}无效，等级列表数量: {ShowcaseLevels?.Count ?? 0}");
            return;
        }
        
        // 如果该位置已有宝物，先清除旧宝物的展台状态
        var oldTreasure = Showcases[showcaseIndex];
        if (oldTreasure != null)
        {
            oldTreasure.ShowcaseLevel = 0;
            oldTreasure.ShowcaseIndex = -1;
            Debug.Log($"[PlayerData] 清除旧宝物 {oldTreasure.Template?.treasureName} 的展台状态");
        }
        
        // 放入新宝物
        Showcases[showcaseIndex] = treasure;
        ShowcaseStatus[showcaseIndex] = 1;
        
        // 更新宝物的展台状态
        treasure.ShowcaseLevel = ShowcaseLevels[showcaseIndex];
        treasure.ShowcaseIndex = showcaseIndex;
        
        Debug.Log($"[PlayerData] 宝物 {treasure.Template?.treasureName} 已放入展台{showcaseIndex}，等级: {treasure.ShowcaseLevel}");
    }
    
    /// <summary>
    /// 从指定展台移除宝物（维护展台状态闭环）
    /// </summary>
    public void RemoveTreasureFromShowcase(int showcaseIndex)
    {
        if (Showcases == null || showcaseIndex < 0 || showcaseIndex >= Showcases.Count)
        {
            Debug.LogError($"[PlayerData] 展台索引{showcaseIndex}无效");
            return;
        }
        
        var treasure = Showcases[showcaseIndex];
        if (treasure != null)
        {
            // 清除宝物的展台状态
            treasure.ShowcaseLevel = 0;
            treasure.ShowcaseIndex = -1;
            Debug.Log($"[PlayerData] 宝物 {treasure.Template?.treasureName} 已从展台{showcaseIndex}移除");
        }
        
        // 清空展台位置
        Showcases[showcaseIndex] = null;
        ShowcaseStatus[showcaseIndex] = 0;
    }
    
    /// <summary>
    /// 升级指定展台的等级（同时更新该展台上宝物的ShowcaseLevel）
    /// </summary>
    public void UpgradeShowcase(int showcaseIndex)
    {
        if (ShowcaseLevels == null || showcaseIndex < 0 || showcaseIndex >= ShowcaseLevels.Count)
        {
            Debug.LogError($"[PlayerData] 展台索引{showcaseIndex}无效");
            return;
        }
        
        ShowcaseLevels[showcaseIndex]++;
        
        // 同步更新该展台上宝物的ShowcaseLevel
        if (Showcases != null && showcaseIndex < Showcases.Count)
        {
            var treasure = Showcases[showcaseIndex];
            if (treasure != null)
            {
                treasure.ShowcaseLevel = ShowcaseLevels[showcaseIndex];
                Debug.Log($"[PlayerData] 展台{showcaseIndex}升级至{ShowcaseLevels[showcaseIndex]}级，已同步宝物状态");
            }
        }
    }
    
    /// <summary>
    /// 刷新所有展台宝物的展台状态（用于数据加载后的初始化）
    /// </summary>
    public void RefreshAllShowcaseTreasureStates()
    {
        if (Showcases == null || ShowcaseLevels == null)
        {
            Debug.LogWarning("[PlayerData] 展台列表未初始化，无法刷新状态");
            return;
        }
        
        int refreshedCount = 0;
        for (int i = 0; i < Showcases.Count; i++)
        {
            var treasure = Showcases[i];
            if (treasure != null)
            {
                int showcaseLevel = (i < ShowcaseLevels.Count) ? ShowcaseLevels[i] : 1;
                treasure.ShowcaseLevel = showcaseLevel;
                treasure.ShowcaseIndex = i;
                refreshedCount++;
            }
        }
        
        Debug.Log($"[PlayerData] 已刷新{refreshedCount}个展台宝物的状态");
    }
    
    /// <summary>
    /// 检查宝物是否在展台上
    /// </summary>
    public bool IsOnShowcase(TreasureInstance treasure, out int showcaseIndex)
    {
        showcaseIndex = Showcases?.IndexOf(treasure) ?? -1;
        return showcaseIndex >= 0;
    }
    
    /// <summary>
    /// 获取宝物所在展台的等级
    /// </summary>
    public int GetShowcaseLevelForTreasure(TreasureInstance treasure)
    {
        if (IsOnShowcase(treasure, out int index) && 
            ShowcaseLevels != null && 
            index < ShowcaseLevels.Count)
        {
            return ShowcaseLevels[index];
        }
        return 0; // 不在展台上返回0
    }

    //// 玩家装备信息
    //
    //
    public List<int> OwnedPickaxeIDs = new List<int>(); // 玩家拥有的锄头ID
    public int[] PickaxeSlots = new int[9]; // 九宫格，-1未解锁，0未装备，>0为锄头ID
    public int[] PickaxeInstanceSlots = new int[9]; // 九宫格装备的锄头实例ID，-1未解锁，0未装备，>0为实例ID
    public List<int> OwnedEquipIDs = new List<int>(); // 玩家拥有的装备ID
    public int Helmet = -1;
    public int Clothes = -1;
    public int Shoes = -1;
    public int Necklace = -1;
    public int Wristband = -1;
    public int Belt = -1;
    public int Ring = -1;
    public int Jewelry = -1;
    public int Cape = -1;
    
    
    //// 玩家房屋装潢院子信息
    //
    //
    public List<int> OwnedYardDecorIDs = new List<int>(); // 玩家拥有的院子装饰ID
    public int Roof = -1;
    public int Wall = -1;
    public int Well = -1;  // 右墙 -> 井
    public int Altar = -1;
    public int Gate = -1;
    public int VisitorBonus = 0; // 访客增幅
    
    // 🏗️ 院子网格建造系统数据
    public List<YardSystem.YardBuildingData> YardBuildings = new List<YardSystem.YardBuildingData>(); // 已放置的建筑列表
    
    // 🆕 院子模拟经营系统数据
    public int TotalVisitorsReceived = 0;      // 总访客数
    public long TotalGoldFromVisitors = 0;     // 访客总产金
    
    //// 玩家地块信息
    //
    //
    public List<LandGradeCountData> PlayerOwnedLandCount = new List<LandGradeCountData>(); // 地块拥有数量 - 使用自定数据结构
    public HashSet<string> LandsThatGaveLuck = new HashSet<string>(); // 已经给过幸运值的地块ID集合
    
    //// 外围信息 - 身价、幸运值
    //
    //
    // 🎯 身价 = 宝物价值 + 建筑身价（统一的NetWorth）
    public long NetWorth // 🔧 改为long防止溢出
    { 
        get 
        {
            long totalValue = 0; // 🔧 改为long防止溢出
            
            // 1. 宝物价值（实时计算）
            foreach (var treasure in Inventory)
            {
                if (treasure != null)
                {
                    totalValue += treasure.GetActualValue();
                }
            }
            
            // 2. 建筑身价（存储字段）
            totalValue += BuildingNetWorth;
            
            return totalValue;
        }
    }
    // 幸运值相关
    public int CurrentLuckValue = 0; // 当前幸运值
    public List<LuckBonusThreshold> LuckBonusThresholds = new List<LuckBonusThreshold>();
    // 聚宝盆相关
    public long TreasureBowlGold = 0; // 聚宝盆中的金币数量 🔧 改为long防止溢出
    public long TreasureBowlCapacity = -1; // 聚宝盆容量上限，-1表示未初始化 🔧 改为long防止溢出
    
    //// 自定义数据结构
    //
    //
    // 可序列化的PlayerItem（用于JsonUtility序列化）
    [System.Serializable]
    public class SerializablePlayerItem
    {
        public int ItemID;
        public int Quantity;
        public long ObtainTime;
        public string CustomDataJson;

        public SerializablePlayerItem() { }

        public SerializablePlayerItem(ItemSystem.PlayerItem playerItem)
        {
            ItemID = playerItem.ItemID;
            Quantity = playerItem.Quantity;
            ObtainTime = playerItem.ObtainTime;
            CustomDataJson = playerItem.CustomDataJson;
        }

        public ItemSystem.PlayerItem ToPlayerItem()
        {
            return new ItemSystem.PlayerItem(ItemID, Quantity)
            {
                ObtainTime = ObtainTime,
                CustomDataJson = CustomDataJson
            };
        }
    }
    
    // 宝物位置信息 - 用于记录每个宝物在哪个面板和位置
    [System.Serializable]
    public class TreasurePosition
    {
        public int PanelIndex; // 面板索引（0=特殊面板，1+=普通面板）
        public int SlotIndex; // 槽位索引（0=左，1=中，2=右）

        public TreasurePosition(int panelIndex, int slotIndex)
        {
            PanelIndex = panelIndex;
            SlotIndex = slotIndex;
        }
    }
    // 数据结构：地块拥有数量
    [System.Serializable]
    public class LandGradeCountData
    {
        public string LandID;
        public int Count;
        
        public LandGradeCountData(string landID, int count)
        {
            LandID = landID;
            Count = count;
        }
    }
    
    // 数据结构：幸运值和概率提升
    [System.Serializable]
    public class LuckBonusThreshold
    {
        public int threshold; // 幸运值阈值
        public float bonus;   // 概率提升值
    }
    
    
    //// 玩家信息access方法
    //
    //
    // 获取当前幸运值对应的概率提升
    public float GetCurrentLuckBonus()
    {
        float maxBonus = 0f;
        foreach (var threshold in LuckBonusThresholds)
        {
            if (CurrentLuckValue >= threshold.threshold && threshold.bonus > maxBonus)
            {
                maxBonus = threshold.bonus;
            }
        }
        return maxBonus;
    }
    
    // 地块数量管理方法
    public int GetLandCount(string landID)
    {
        var landData = PlayerOwnedLandCount.Find(x => x.LandID == landID);
        return landData?.Count ?? 0;
    }
    
    public void SetLandCount(string landID, int count)
    {
        var landData = PlayerOwnedLandCount.Find(x => x.LandID == landID);
        if (landData != null)
        {
            landData.Count = count;
        }
        else
        {
            PlayerOwnedLandCount.Add(new LandGradeCountData(landID, count));
        }
    }
    
    public void AddLandCount(string landID, int amount)
    {
        var landData = PlayerOwnedLandCount.Find(x => x.LandID == landID);
        if (landData != null)
        {
            landData.Count += amount;
        }
        else
        {
            PlayerOwnedLandCount.Add(new LandGradeCountData(landID, amount));
        }
    }
    
    public void RemoveLandCount(string landID, int amount)
    {
        var landData = PlayerOwnedLandCount.Find(x => x.LandID == landID);
        if (landData != null)
        {
            landData.Count = Mathf.Max(0, landData.Count - amount);
        }
    }
    
    // 初始化默认地块数量（兼容旧版本）
    public void InitializeDefaultLandCounts()
    {
        if (PlayerOwnedLandCount.Count == 0)
        {
            // 添加默认的地块类型
            PlayerOwnedLandCount.Add(new LandGradeCountData("land_D", 0));
            PlayerOwnedLandCount.Add(new LandGradeCountData("land_C", 0));
            PlayerOwnedLandCount.Add(new LandGradeCountData("land_B", 0));
            PlayerOwnedLandCount.Add(new LandGradeCountData("land_A", 0));
            PlayerOwnedLandCount.Add(new LandGradeCountData("land_S", 0));
            PlayerOwnedLandCount.Add(new LandGradeCountData("land_SSS", 0));
        }
    }
    
    // 可扩展更多资源

    /// <summary>
    /// 序列化前准备（将Dictionary转换为List）
    /// </summary>
    public void PrepareForSerialization()
    {
        // 处理物品系统数据
        SerializablePlayerItems.Clear();
        foreach (var kvp in PlayerItems)
        {
            SerializablePlayerItems.Add(new SerializablePlayerItem(kvp.Value));
        }
        
        // 处理地块经验数据
        SerializableLandExperiences.Clear();
        foreach (var kvp in LandExperiences)
        {
            SerializableLandExperiences.Add(kvp.Value);
        }
    }

    /// <summary>
    /// 反序列化后处理（将List转换为Dictionary）
    /// </summary>
    public void RestoreAfterDeserialization()
    {
        // 处理物品系统数据
        PlayerItems.Clear();
        foreach (var item in SerializablePlayerItems)
        {
            PlayerItems[item.ItemID] = item.ToPlayerItem();
        }
        
        // 处理地块经验数据
        LandExperiences.Clear();
        foreach (var landExp in SerializableLandExperiences)
        {
            if (!string.IsNullOrEmpty(landExp.landID))
            {
                LandExperiences[landExp.landID] = landExp;
            }
        }
    }

    public PlayerData()
    {
        // 🔧 修复：构造函数只做最基本的初始化，避免覆盖JsonUtility反序列化的数据
        // PlayerData构造函数
        
        // 只设置基本字段，其他初始化移到InitializeAsNewPlayer方法中
        PlayerID = ""; // 初始为空，由DigManager设置
        
        // 初始化字典（确保不为null）
        PlayerItems = new Dictionary<int, ItemSystem.PlayerItem>();
    }
    
    /// <summary>
    /// 初始化新玩家数据（只在创建全新玩家时调用，不在JsonUtility反序列化时调用）
    /// </summary>
    public void InitializeAsNewPlayer()
    {
        Debug.Log("PlayerData: 开始新玩家初始化");
        
        // 从GameConfig获取初始值，如果没有配置则使用默认值
        if (GameConfigManager.Instance != null && GameConfigManager.Instance.gameConfig != null)
        {
            var config = GameConfigManager.Instance.gameConfig;
            Gold = config.initialGold; // 临时设置，会在InitializeWithConfig中被CSV覆盖
            Stamina = config.initialStamina;
            // NetWorth现在是实时计算属性，不需要初始化
            
            Debug.Log($"PlayerData: 从GameConfig初始化 - 金币={Gold}, 体力={Stamina}");
            
            // 设置幸运值系统配置
            LuckBonusThresholds = new List<LuckBonusThreshold>();
            foreach (var threshold in config.luckBonusThresholds)
            {
                LuckBonusThresholds.Add(new LuckBonusThreshold
                {
                    threshold = threshold.threshold,
                    bonus = threshold.bonus
                });
            }
            
            // 初始化默认地块数量
            InitializeDefaultLandCounts();
            
            // 设置聚宝盆初始容量
            TreasureBowlCapacity = config.treasureBowlInitialCapacity;
            
            // 设置展台配置 - 每个面板3个槽位，初始解锁2个面板
            int totalSlots = UnlockedShowcasePanels * 3; // 2个面板 x 3个槽位 = 6个槽位
            Showcases = new List<TreasureInstance>(totalSlots);
            ShowcaseStatus = new List<int>(totalSlots);
            ShowcaseLevels = new List<int>(totalSlots); // 🔥 增量游戏：初始化展台等级
            TreasurePositions = new List<TreasurePosition>();
            for (int i = 0; i < totalSlots; i++) {
                Showcases.Add(null);
                ShowcaseStatus.Add(0);
                ShowcaseLevels.Add(1); // 🔥 所有展台初始等级为1
            }
            
            // 设置锄头格子配置
            PickaxeSlots = new int[config.pickaxeSlotCount];
            for (int i = 0; i < config.pickaxeSlotCount; i++)
                PickaxeSlots[i] = -1;
            PickaxeSlots[config.defaultPickaxeSlot] = 1;
        }
        else
        {
            Gold = 50000; // 临时默认值，会在InitializeWithConfig中被CSV覆盖
            Stamina = 10;
            // NetWorth现在是实时计算属性，不需要初始化
            
            // 默认幸运值设置
            LuckBonusThresholds = new List<LuckBonusThreshold>();
            LuckBonusThresholds.Add(new LuckBonusThreshold { threshold = 10, bonus = 0.05f });
            LuckBonusThresholds.Add(new LuckBonusThreshold { threshold = 20, bonus = 0.10f });
            
            // 默认聚宝盆设置
            TreasureBowlCapacity = 100;
            
            // 默认展台设置 - 每个面板3个槽位，初始解锁2个面板
            int totalSlots = UnlockedShowcasePanels * 3; // 2个面板 x 3个槽位 = 6个槽位
            Showcases = new List<TreasureInstance>(totalSlots);
            ShowcaseStatus = new List<int>(totalSlots);
            ShowcaseLevels = new List<int>(totalSlots); // 🔥 增量游戏：初始化展台等级
            TreasurePositions = new List<TreasurePosition>();
            for (int i = 0; i < totalSlots; i++) {
                Showcases.Add(null);
                ShowcaseStatus.Add(0);
                ShowcaseLevels.Add(1); // 🔥 所有展台初始等级为1
            }
            
            // 默认锄头格子设置
            PickaxeSlots = new int[9];
            for (int i = 0; i < 9; i++)
                PickaxeSlots[i] = -1;
            PickaxeSlots[4] = 1;
        }
        
        // 确保OwnedPickaxeIDs正确初始化
        if (OwnedPickaxeIDs == null)
            OwnedPickaxeIDs = new List<int>();
        OwnedPickaxeIDs.Clear();
        OwnedPickaxeIDs.Add(1); // 初始给1把id为1的普通锄头
        
        // 普通锄头默认装备在中间格子（索引4）
        PickaxeSlots[4] = 1; // 中间格子装备普通锄头
        PickaxeInstanceSlots[4] = -1; // 使用-1标记初始装备的普通锄头
        
        // 从GameConfig获取初始装备
        if (GameConfigManager.Instance != null && GameConfigManager.Instance.gameConfig != null)
        {
            var config = GameConfigManager.Instance.gameConfig;
            if (config.startWithNoEquipment)
            {
                // 从零开始，不添加任何装备
                Helmet = -1;
                Roof = -1;
                Wall = -1;
                Well = -1;
                Altar = -1;
                Gate = -1;
            }
            else
            {
                // 添加初始装备
                foreach (int id in config.initialEquipIDs)
                {
                    if (!OwnedEquipIDs.Contains(id))
                        OwnedEquipIDs.Add(id);
                }
                
                foreach (int id in config.initialYardDecorIDs)
                {
                    if (!OwnedYardDecorIDs.Contains(id))
                        OwnedYardDecorIDs.Add(id);
                }
                
                foreach (int id in config.initialPickaxeIDs)
                {
                    if (!OwnedPickaxeIDs.Contains(id))
                        OwnedPickaxeIDs.Add(id);
                }
                
                // 设置默认装备
                if (config.initialEquipIDs.Length > 0) Helmet = config.initialEquipIDs[0];
                if (config.initialYardDecorIDs.Length > 0) Roof = config.initialYardDecorIDs[0];
                Wall = config.defaultWallID;
                Well = config.defaultWellID;
                Altar = config.defaultAltarID;
                Gate = config.defaultGateID;
            }
        }
        else
        {
            // 默认装备设置
            Wall = 102;
            Well = 101;
            Altar = 103;
            Gate = 107;
        }
        
        // 注意：金币的最终值将在InitializeWithConfig中设置（仅针对新玩家）
        
        // 🔧 新增：给新玩家初始物品
        GiveInitialItems();
        
        // 🔧 新增：初始化新玩家的地块解锁状态（基于布衣官爵）
        InitializeDefaultLandUnlocks();
        
        // 🔧 修复：处理旧存档的宝物数据兼容性
        MigrateTreasureData();
    }
    
    /// <summary>
    /// 给新玩家初始物品
    /// </summary>
    private void GiveInitialItems()
    {
        // 确保PlayerItems字典已初始化
        if (PlayerItems == null)
            PlayerItems = new Dictionary<int, ItemSystem.PlayerItem>();
            
        // 🎯 商业化调整：新手从0开始，不给任何初始物品
        // 让玩家通过游戏过程逐步获得物品，增加成就感
        
        Debug.Log("PlayerData: 新玩家从0开始，无初始物品");
    }
    
    /// <summary>
    /// 初始化新玩家的默认地块解锁状态（基于布衣官爵）
    /// </summary>
    private void InitializeDefaultLandUnlocks()
    {
        // 确保UnlockedLandIDs已初始化
        if (UnlockedLandIDs == null)
            UnlockedLandIDs = new List<string>();
        
        // 新玩家默认为布衣官爵（ID=1），解锁对应的地块
        if (UnlockedLandIDs.Count == 0)
        {
            // ✅ 从配置表读取布衣官爵（ID=1）的解锁地块，消除硬编码
            var lands = RankSystem.RankManager.GetUnlockedLandsFromConfig(1);
            if (lands.Count > 0)
            {
                UnlockedLandIDs.AddRange(lands);
                Debug.Log($"PlayerData: 从配置表读取布衣官爵地块: {UnlockedLandIDs.Count}个");
                Debug.Log($"PlayerData: 解锁地块列表: [{string.Join(", ", UnlockedLandIDs)}]");
            }
            else
            {
                Debug.LogError("PlayerData: 无法从配置表读取布衣官爵地块！请检查Rank.json文件");
            }
        }
        else
        {
            Debug.Log($"PlayerData: 地块解锁列表已存在: {UnlockedLandIDs.Count}个地块");
        }
    }
    
    /// <summary>
    /// 迁移旧存档中的宝物数据，将ScriptableObject引用转换为TreasureID
    /// </summary>
    private void MigrateTreasureData()
    {
        if (Inventory == null) return;
        
        bool needsMigration = false;
        for (int i = 0; i < Inventory.Count; i++)
        {
            var treasure = Inventory[i];
            if (treasure != null && string.IsNullOrEmpty(treasure.TreasureID) && treasure.Template != null)
            {
                // 旧数据：有Template但没有TreasureID
                treasure.TreasureID = treasure.Template.Treasure_ID;
                needsMigration = true;
                Debug.Log($"[PlayerData] 迁移宝物数据: {treasure.Template.treasureName} -> {treasure.TreasureID}");
            }
        }
        
        if (needsMigration)
        {
            Debug.Log($"[PlayerData] 完成宝物数据迁移，共迁移 {Inventory.Count} 个宝物");
        }
    }
    
    /// <summary>
    /// 使用CSV配置初始化新玩家的金币（只处理金币，其他保持原样）
    /// </summary>
    public void InitializeWithConfig()
    {
        Debug.Log("PlayerData.InitializeWithConfig() - 初始化金币和地块解锁");
        
        // 从GlobalConfig读取金币初始值
        if (Application.isPlaying && 
            ConfigSystem.ConfigManager.Instance != null && 
            ConfigSystem.ConfigManager.Instance.IsLoaded)
        {
            // 从GlobalConfig获取初始金币配置
            int initialGold = ConfigSystem.ConfigManager.Instance.GetGlobalConfigInt("PlayerInitialGold", 50000);
            Gold = initialGold;
            Debug.Log($"✅ 新玩家金币从GlobalConfig获取: {Gold:N0}");
            
            // 🔧 新增：初始化地块解锁（基于默认布衣官爵）
            if (UnlockedLandIDs == null)
                UnlockedLandIDs = new List<string>();
            
            Debug.Log($"[PlayerData] 开始初始化地块解锁，当前官爵ID: {CurrentRankID}");
            
            // 通过RankManager更新解锁地块
            var rankManager = RankSystem.RankManager.Instance;
            if (rankManager != null)
            {
                Debug.Log("[PlayerData] RankManager可用，开始更新解锁地块");
                rankManager.UpdateUnlockedLands();
                Debug.Log($"✅ 新玩家地块解锁初始化完成: {UnlockedLandIDs.Count}个地块");
                
                // 详细显示解锁的地块列表
                if (UnlockedLandIDs.Count > 0)
                {
                    Debug.Log($"[PlayerData] 解锁地块详情: [{string.Join(", ", UnlockedLandIDs)}]");
                }
                else
                {
                    Debug.LogWarning("[PlayerData] ⚠️ 警告：没有解锁任何地块！");
                }
            }
            else
            {
                Debug.LogWarning("[PlayerData] RankManager未就绪，直接从ConfigManager读取");
                
                // ✅ 备用方案：不依赖RankManager，直接用ConfigManager读取
                var lands = RankSystem.RankManager.GetUnlockedLandsFromConfig(1);
                if (lands.Count > 0)
                {
                    foreach (var landId in lands)
                    {
                        if (!UnlockedLandIDs.Contains(landId))
                        {
                            UnlockedLandIDs.Add(landId);
                        }
                    }
                    Debug.Log($"[PlayerData] 从ConfigManager读取布衣官爵地块: {UnlockedLandIDs.Count}个");
                }
                else
                {
                    Debug.LogError("[PlayerData] ConfigManager也无法读取！请确保Rank.json已加载");
                }
            }
            
            return;
        }
        
        // 如果ConfigSystem不可用，使用GameConfig的值
        if (GameConfigManager.Instance != null && GameConfigManager.Instance.gameConfig != null)
        {
            var config = GameConfigManager.Instance.gameConfig;
            Gold = config.initialGold;
            Debug.Log($"⚠️ ConfigSystem不可用，从GameConfig获取金币: {Gold:N0}");
        }
        else
        {
            Debug.LogWarning("⚠️ 所有配置系统都不可用，使用硬编码默认值");
            Gold = 50000;
        }
        

        
        // 确保OwnedPickaxeIDs正确初始化
        if (OwnedPickaxeIDs == null)
            OwnedPickaxeIDs = new List<int>();
        OwnedPickaxeIDs.Clear();
        OwnedPickaxeIDs.Add(1); // 初始给1把id为1的普通锄头
        
        // 普通锄头默认装备在中间格子（索引4）
        PickaxeSlots[4] = 1; // 中间格子装备普通锄头
        PickaxeInstanceSlots[4] = -1; // 使用-1标记初始装备的普通锄头
        
        // 从GameConfig获取初始装备
        if (GameConfigManager.Instance != null && GameConfigManager.Instance.gameConfig != null)
        {
            var config = GameConfigManager.Instance.gameConfig;
            if (config.startWithNoEquipment)
            {
                // 从零开始，不添加任何装备
                Helmet = -1;
                Roof = -1;
                Wall = -1;
                Well = -1;
                Altar = -1;
                Gate = -1;
            }
            else
            {
                // 添加初始装备
                foreach (int id in config.initialEquipIDs)
                {
                    if (!OwnedEquipIDs.Contains(id))
                        OwnedEquipIDs.Add(id);
                }
                
                foreach (int id in config.initialYardDecorIDs)
                {
                    if (!OwnedYardDecorIDs.Contains(id))
                        OwnedYardDecorIDs.Add(id);
                }
                
                foreach (int id in config.initialPickaxeIDs)
                {
                    if (!OwnedPickaxeIDs.Contains(id))
                        OwnedPickaxeIDs.Add(id);
                }
                
                // 设置默认装备
                if (config.initialEquipIDs.Length > 0) Helmet = config.initialEquipIDs[0];
                if (config.initialYardDecorIDs.Length > 0) Roof = config.initialYardDecorIDs[0];
                if (config.initialYardDecorIDs.Length > 1) Well = config.initialYardDecorIDs[1];
                if (config.initialYardDecorIDs.Length > 2) Wall = config.initialYardDecorIDs[2];
                if (config.initialYardDecorIDs.Length > 3) Altar = config.initialYardDecorIDs[3];
                if (config.initialYardDecorIDs.Length > 4) Gate = config.initialYardDecorIDs[4];
            }
        }
        else
        {
            // 使用默认装备
            if (!OwnedEquipIDs.Contains(1))
                OwnedEquipIDs.Add(1); // 初始拥有ID为1的帽子
            Helmet = 1;
            if (!OwnedYardDecorIDs.Contains(1))
                OwnedYardDecorIDs.Add(1); // 初始拥有ID为1的roof
            Roof = 1;
            if (!OwnedYardDecorIDs.Contains(101))
                OwnedYardDecorIDs.Add(101); // 初始拥有ID为101的well
            if (!OwnedYardDecorIDs.Contains(102))
                OwnedYardDecorIDs.Add(102); // 初始拥有ID为102的wall
            if (!OwnedYardDecorIDs.Contains(103))
                OwnedYardDecorIDs.Add(103); // 初始拥有ID为103的altar
            if (!OwnedYardDecorIDs.Contains(107))
                OwnedYardDecorIDs.Add(107); // 初始拥有ID为107的gate
            
            // 设置默认院子装饰
            Wall = 102;
            Well = 101;
            Altar = 103;
            Gate = 107;
        }
    }

    // 解锁新格子时调用此方法
    public void UnlockPickaxeSlot(int idx)
    {
        if (idx < 0 || idx >= 9) return;
        if (PickaxeSlots[idx] == -1)
        {
            PickaxeSlots[idx] = 0; // 设置为空槽位，不自动装备锄头
            Debug.Log($"解锁格子 {idx}，设置为空槽位，需要手动装备锄头");
        }
    }

    // 购买装备时调用此方法
    public void AddEquip(int id)
    {
        if (!OwnedEquipIDs.Contains(id))
        {
            OwnedEquipIDs.Add(id);
            Debug.Log($"PlayerData.AddEquip: 添加装备ID={id}, 当前拥有装备: [{string.Join(",", OwnedEquipIDs)}]");
        }
        else
        {
            Debug.Log($"PlayerData.AddEquip: 装备ID={id} 已存在，跳过添加");
        }
    }
    
    // 获得锄头时调用此方法
    public void AddPickaxe(int id)
    {
        if (!OwnedPickaxeIDs.Contains(id))
        {
            OwnedPickaxeIDs.Add(id);
            Debug.Log($"PlayerData.AddPickaxe: 添加锄头ID={id}, 当前拥有锄头: [{string.Join(",", OwnedPickaxeIDs)}]");
        }
        else
        {
            Debug.Log($"PlayerData.AddPickaxe: 锄头ID={id} 已存在，跳过添加");
        }
    }
    
    // 移除锄头时调用此方法
    public void RemovePickaxe(int id)
    {
        if (OwnedPickaxeIDs.Contains(id))
        {
            OwnedPickaxeIDs.Remove(id);
            Debug.Log($"PlayerData.RemovePickaxe: 移除锄头ID={id}, 当前拥有锄头: [{string.Join(",", OwnedPickaxeIDs)}]");
        }
        else
        {
            Debug.LogWarning($"PlayerData.RemovePickaxe: 锄头ID={id} 不存在，无法移除");
        }
    }
    // 购买院子装饰时调用此方法
    public void AddYardDecor(int id)
    {
        if (!OwnedYardDecorIDs.Contains(id))
        {
            OwnedYardDecorIDs.Add(id);
            Debug.Log($"PlayerData.AddYardDecor: 添加院子装饰ID={id}, 当前拥有装饰: [{string.Join(",", OwnedYardDecorIDs)}]");
        }
        else
        {
            Debug.Log($"PlayerData.AddYardDecor: 院子装饰ID={id} 已存在，跳过添加");
        }
    }

    public int GetTotalStamina(PersonalEquipDatabase equipDb)
    {
        int baseStamina = this.Stamina;
        float add = 0;
        float mul = 1f;
        bool hasEquip = false;
        // Debug.Log($"[GetTotalStamina] baseStamina={baseStamina}, Necklace={Necklace}, Helmet={Helmet}, Ring={Ring}, Clothes={Clothes}, Wristband={Wristband}, Belt={Belt}, Jewelry={Jewelry}, Cape={Cape}, Shoes={Shoes}, OwnedEquipIDs=[{string.Join(",", OwnedEquipIDs)}]");
        if (equipDb != null)
        {
            foreach (var id in new int[]{Necklace, Helmet, Ring, Clothes, Wristband, Belt, Jewelry, Cape, Shoes})
            {
                if (id >= 0 && OwnedEquipIDs.Contains(id)) // 只统计玩家拥有且穿戴的装备
                {
                    hasEquip = true;
                    var equip = equipDb.GetEquipById(id);
                    // Debug.Log($"[GetTotalStamina] 计算装备id={id}, equip={equip?.Name}, bonusType={equip?.BonusType}, bonus={equip?.StaminaBonus}");
                    if (equip != null)
                    {
                        if (equip.BonusType == EquipBonusType.Add)
                            add += equip.StaminaBonus;
                        else if (equip.BonusType == EquipBonusType.Mul)
                            mul *= equip.StaminaBonus;
                        else if (equip.BonusType == EquipBonusType.Super)
                            add += equip.StaminaBonus * 2;
                    }
                }
            }
        }
        if (!hasEquip)
        {
            return baseStamina;
        }
        int result = Mathf.RoundToInt((baseStamina + add) * mul);
        return result;
    }

    public int GetVisitorCount(PersonalYardDecorDatabase db)
    {
        int baseVisitor = 1;
        int add = 0;
        float mul = 1f;
        if (db != null)
        {
            foreach (var id in new int[]{Roof, Wall, Well, Altar, Gate})
            {
                if (id >= 0 && OwnedYardDecorIDs.Contains(id))
                {
                    var decor = db.GetDecorById(id);
                    if (decor != null)
                    {
                        if (decor.BonusType == YardDecorBonusType.Add)
                            add += decor.VisitorBonus;
                        else if (decor.BonusType == YardDecorBonusType.Mul)
                            mul *= decor.VisitorMul;
                    }
                }
            }
        }
        return Mathf.RoundToInt((baseVisitor + add) * mul);
    }
    
    // 聚宝盆相关方法
    public void AddToTreasureBowl(long amount)
    {
        TreasureBowlGold = System.Math.Min((long)(TreasureBowlGold + amount), (long)TreasureBowlCapacity);
    }
    
    public long CollectTreasureBowl()
    {
        long collected = TreasureBowlGold;
        TreasureBowlGold = 0;
        return collected;
    }
    
    public bool CanUpgradeTreasureBowl()
    {
        // 升级费用公式：基础费用 * 1.15^(当前等级)
        long upgradeCost = GetUpgradeCost();
        return Gold >= upgradeCost;
    }
    
    public long GetUpgradeCost()
    {
        // 确保TreasureBowlCapacity已正确初始化
        if (TreasureBowlCapacity == -1)
        {
            if (GameConfigManager.Instance != null && GameConfigManager.Instance.gameConfig != null)
            {
                TreasureBowlCapacity = GameConfigManager.Instance.gameConfig.treasureBowlInitialCapacity;
            }
            else
            {
                TreasureBowlCapacity = 10000; // 新默认值（匹配GameConfig）
            }
        }
        
        if (GameConfigManager.Instance != null && GameConfigManager.Instance.gameConfig != null)
        {
            var config = GameConfigManager.Instance.gameConfig;
            // 计算当前等级（基于容量）
            int currentLevel = (int)((TreasureBowlCapacity - config.treasureBowlInitialCapacity) / config.treasureBowlCapacityIncrease) + 1;
            // 🆕 指数增长公式：基础费用 × 1.15^(当前等级)
            float exponentialCost = config.treasureBowlUpgradeCost * Mathf.Pow(1.15f, currentLevel);
            return (long)Mathf.RoundToInt(exponentialCost);
        }
        else
        {
            // 默认设置（指数增长）
            int currentLevel = (int)((TreasureBowlCapacity - 10000) / 3000) + 1;
            int baseCost = 1000;
            float exponentialCost = baseCost * Mathf.Pow(1.15f, currentLevel);
            return (long)Mathf.RoundToInt(exponentialCost);
        }
    }
    
    /// <summary>
    /// 获取聚宝盆当前等级
    /// </summary>
    public int GetTreasureBowlLevel()
    {
        if (GameConfigManager.Instance != null && GameConfigManager.Instance.gameConfig != null)
        {
            var config = GameConfigManager.Instance.gameConfig;
            return (int)((TreasureBowlCapacity - config.treasureBowlInitialCapacity) / config.treasureBowlCapacityIncrease) + 1;
        }
        return (int)((TreasureBowlCapacity - 10000) / 3000) + 1;
    }

    public void UpgradeTreasureBowl()
    {
        if (CanUpgradeTreasureBowl())
        {
            Gold -= GetUpgradeCost();
            if (GameConfigManager.Instance != null && GameConfigManager.Instance.gameConfig != null)
            {
                TreasureBowlCapacity += GameConfigManager.Instance.gameConfig.treasureBowlCapacityIncrease;
            }
            else
            {
                TreasureBowlCapacity += 3000; // 默认每级增加3000容量
            }
        }
    }
    
    /// <summary>
    /// 迁移聚宝盆数据（从旧系统到新系统）
    /// 旧系统：初始500，每级+300
    /// 新系统：初始10000，每级+3000
    /// </summary>
    public void MigrateTreasureBowlData()
    {
        // 如果容量小于10000，说明是旧数据，需要迁移
        if (TreasureBowlCapacity < 10000 && TreasureBowlCapacity >= 0)
        {
            // 计算旧系统的等级（基于旧的初始值500和增量300）
            const long OLD_INITIAL_CAPACITY = 500;
            const long OLD_CAPACITY_INCREASE = 300;
            
            int oldLevel = (int)((TreasureBowlCapacity - OLD_INITIAL_CAPACITY) / OLD_CAPACITY_INCREASE) + 1;
            if (oldLevel < 1) oldLevel = 1;
            
            // 转换到新系统
            long newCapacity = 10000 + (oldLevel - 1) * 3000;
            
            Debug.Log($"[聚宝盆迁移] 旧容量: {TreasureBowlCapacity}, 旧等级: {oldLevel}, 新容量: {newCapacity}");
            
            TreasureBowlCapacity = newCapacity;
        }
        // 如果是-1（未初始化），设置为新的初始值
        else if (TreasureBowlCapacity == -1)
        {
            if (GameConfigManager.Instance != null && GameConfigManager.Instance.gameConfig != null)
            {
                TreasureBowlCapacity = GameConfigManager.Instance.gameConfig.treasureBowlInitialCapacity;
            }
            else
            {
                TreasureBowlCapacity = 10000;
            }
            Debug.Log($"[聚宝盆迁移] 初始化容量: {TreasureBowlCapacity}");
        }
    }
    
    // 旧的复杂身价计算方法已移除，现在身价通过NetWorth属性实时计算，只基于宝物价值
    
    /// <summary>
    /// 获取地块经验数据，如果不存在则创建新的
    /// </summary>
    public LandExperienceData GetOrCreateLandExperience(string landID)
    {
        if (string.IsNullOrEmpty(landID)) return null;
        
        if (!LandExperiences.ContainsKey(landID))
        {
            LandExperiences[landID] = new LandExperienceData(landID);
        }
        
        return LandExperiences[landID];
    }
    
    /// <summary>
    /// 为指定地块添加经验
    /// </summary>
    public bool AddLandExperience(string landID, int exp, LandLevelConfig levelConfig)
    {
        if (string.IsNullOrEmpty(landID) || exp <= 0 || levelConfig == null) 
            return false;
        
        var landExp = GetOrCreateLandExperience(landID);
        return landExp.AddExperience(exp, levelConfig);
    }
    
    /// <summary>
    /// 获取地块当前等级
    /// </summary>
    public int GetLandLevel(string landID)
    {
        if (LandExperiences.ContainsKey(landID))
        {
            return LandExperiences[landID].currentLevel;
        }
        return 1; // 默认等级
    }
    
    /// <summary>
    /// 获取地块当前经验
    /// </summary>
    public int GetLandExperience(string landID)
    {
        if (LandExperiences.ContainsKey(landID))
        {
            return LandExperiences[landID].currentExp;
        }
        return 0; // 默认经验
    }
    
    /// <summary>
    /// 检查并执行每日数据重置（如果日期变化）
    /// </summary>
    public void CheckAndResetDailyData()
    {
        string today = System.DateTime.Now.ToString("yyyy-MM-dd");
        
        // 如果日期发生变化，重置所有每日统计数据
        if (LastDailyResetDate != today)
        {
            Debug.Log($"[PlayerData] 检测到日期变化：{LastDailyResetDate} -> {today}，重置每日统计数据");
            
            TodayDigLandCount = 0;
            TodayTreasureCount = 0;
            TodayWatchAdCount = 0;
            TodayLevelClearCount = 0;
            TodayGuildActivity = 0;
            
            LastDailyResetDate = today;
            
            Debug.Log("[PlayerData] 每日统计数据已重置为0");
            
            // 🆕 如果玩家已加入公会，且公会加入日期不是今天，则重置公会快照
            if (!string.IsNullOrEmpty(GuildJoinDate) && GuildJoinDate != today)
            {
                ResetGuildSnapshot();
                Debug.Log("[PlayerData] 新的一天，公会任务快照已重置");
            }
            
            // 🎯 触发PVP系统的每日重置（赠送挑战契）
            if (PVPSystem.PVPRankingManager_V2.Instance != null)
            {
                PVPSystem.PVPRankingManager_V2.Instance.DailyReset();
            }
        }
    }
    
    /// <summary>
    /// 记录玩家加入公会时的快照数据
    /// </summary>
    public async System.Threading.Tasks.Task TakeGuildJoinSnapshot()
    {
        string today = System.DateTime.Now.ToString("yyyy-MM-dd");
        GuildJoinDate = today;
        GuildJoinDigLandCount = TodayDigLandCount;
        GuildJoinTreasureCount = TodayTreasureCount;
        GuildJoinWatchAdCount = TodayWatchAdCount;
        GuildJoinLevelClearCount = TodayLevelClearCount;
        
        // 🆕 清零今日公会活跃度（换公会重新开始）
        TodayGuildActivity = 0;
        
        Debug.Log($"[PlayerData] 📸 记录公会加入快照 - 挖掘:{GuildJoinDigLandCount}, 宝物:{GuildJoinTreasureCount}, 广告:{GuildJoinWatchAdCount}, 副本:{GuildJoinLevelClearCount}");
        Debug.Log($"[PlayerData] 🔄 今日公会活跃度已重置为0（换公会）");
        
        // 🆕 初始化矿山待领取宝箱（加入公会前的宝物/物品标记为"已领取"，防止新成员领取旧宝物）
        await InitializeMineClaimList();
    }
    
    /// <summary>
    /// 🆕 初始化矿山待领取宝箱：将当前公会藏山已有的待领取物品标记为"已领取"
    /// 确保新加入的玩家只能领取加入后挖出的宝物/物品
    /// </summary>
    private async System.Threading.Tasks.Task InitializeMineClaimList()
    {
        try
        {
            var guildManager = GuildSystem.GuildManager.Instance;
            if (guildManager == null)
            {
                Debug.LogWarning("[PlayerData] GuildManager未初始化，跳过矿山领取列表初始化");
                return;
            }
            
            var guild = guildManager.GetMyGuild();
            if (guild == null)
            {
                Debug.LogWarning("[PlayerData] 玩家未加入公会，跳过矿山领取列表初始化");
                return;
            }
            
            // 从服务器获取当前公会的矿山信息
            var mineInfo = await guildManager.GetGuildMineInfo(guild.guildID);
            if (mineInfo == null)
            {
                Debug.Log("[PlayerData] 公会矿山尚未创建，跳过初始化");
                return;
            }
            
            // 清空旧的领取记录（换公会了）
            ClaimedMineTreasureIDs.Clear();
            ClaimedMineItemIDs.Clear();
            
            // 将当前所有待领取的宝物/物品标记为"已领取"（实际是"不可领取"）
            foreach (var treasure in mineInfo.uncollectedTreasures)
            {
                ClaimedMineTreasureIDs.Add(treasure.treasureUniqueID);
            }
            
            foreach (var item in mineInfo.uncollectedItems)
            {
                ClaimedMineItemIDs.Add(item.itemUniqueID);
            }
            
            Debug.Log($"[PlayerData] 🚫 初始化矿山领取列表完成：");
            Debug.Log($"  - 标记{ClaimedMineTreasureIDs.Count}个宝物为'已领取'（加入前）");
            Debug.Log($"  - 标记{ClaimedMineItemIDs.Count}个物品为'已领取'（加入前）");
            Debug.Log($"  - ✅ 玩家只能领取加入公会后挖出的宝物/物品");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[PlayerData] 初始化矿山领取列表失败: {e.Message}");
        }
    }
    
    /// <summary>
    /// 重置公会快照（新的一天开始）
    /// </summary>
    public void ResetGuildSnapshot()
    {
        string today = System.DateTime.Now.ToString("yyyy-MM-dd");
        GuildJoinDate = today;
        GuildJoinDigLandCount = 0;
        GuildJoinTreasureCount = 0;
        GuildJoinWatchAdCount = 0;
        GuildJoinLevelClearCount = 0;
        
        Debug.Log("[PlayerData] 🔄 重置公会快照为0（新的一天）");
    }
    
    /// <summary>
    /// 获取今日公会任务的增量值（自加入公会后的变化）
    /// </summary>
    public int GetGuildTaskProgress(string taskType)
    {
        // 如果没有加入公会，返回0
        if (string.IsNullOrEmpty(GuildJoinDate))
            return 0;
            
        switch (taskType)
        {
            case "DigLandCount":
                return TodayDigLandCount - GuildJoinDigLandCount;
            case "TreasureCount":
                return TodayTreasureCount - GuildJoinTreasureCount;
            case "WatchAd":
                return TodayWatchAdCount - GuildJoinWatchAdCount;
            case "LevelClear":
                return TodayLevelClearCount - GuildJoinLevelClearCount;
            default:
                return 0;
        }
    }
    
    /// <summary>
    /// 增加今日挖掘地块计数
    /// </summary>
    public void AddTodayDigLandCount(int count = 1)
    {
        CheckAndResetDailyData();
        TodayDigLandCount += count;
        Debug.Log($"[PlayerData] 📊 今日挖掘地块数量 +{count} → 当前: {TodayDigLandCount}");
    }
    
    /// <summary>
    /// 增加今日挖出宝物计数
    /// </summary>
    public void AddTodayTreasureCount(int count = 1)
    {
        CheckAndResetDailyData();
        TodayTreasureCount += count;
        Debug.Log($"[PlayerData] 📊 今日挖出宝物数量 +{count} → 当前: {TodayTreasureCount}");
    }
    
    /// <summary>
    /// 增加今日观看广告计数
    /// </summary>
    public void AddTodayWatchAdCount(int count = 1)
    {
        CheckAndResetDailyData();
        TodayWatchAdCount += count;
        Debug.Log($"[PlayerData] 📊 今日观看广告次数 +{count} → 当前: {TodayWatchAdCount}");
    }
    
    /// <summary>
    /// 增加今日完成副本计数
    /// </summary>
    public void AddTodayLevelClearCount(int count = 1)
    {
        CheckAndResetDailyData();
        TodayLevelClearCount += count;
        Debug.Log($"[PlayerData] 📊 今日完成副本次数 +{count} → 当前: {TodayLevelClearCount}");
    }
    
    /// <summary>
    /// 增加今日公会活跃度
    /// </summary>
    public void AddTodayGuildActivity(int activity)
    {
        CheckAndResetDailyData();
        TodayGuildActivity += activity;
        Debug.Log($"[PlayerData] 📊 今日公会活跃度 +{activity} → 当前: {TodayGuildActivity}");
    }
    
    // ==================== 公会矿山相关方法 ====================
    
    /// <summary>
    /// 检查并重置每日矿山数据
    /// </summary>
    public void CheckAndResetMineDaily()
    {
        string today = System.DateTime.Now.ToString("yyyy-MM-dd");
        if (LastMineDailyResetDate != today)
        {
            // 🆕 从配置读取最大体力
            if (GuildSystem.GuildMineManager.Instance != null && GuildSystem.GuildMineManager.Instance.IsLoaded())
            {
                MaxMineStamina = GuildSystem.GuildMineManager.Instance.GetConfigValue("MaxStamina", 30);
            }
            else
            {
                MaxMineStamina = 30; // 默认值
            }
            
            TodayMineDigCount = 0;
            TodayMineContribution = 0;
            MineStamina = MaxMineStamina; // 🆕 每日重置体力
            LastMineDailyResetDate = today;
            Debug.Log($"[PlayerData] 矿山每日数据已重置: {today}，体力恢复至{MaxMineStamina}");
        }
    }
    
    /// <summary>
    /// 🆕 刷新矿山体力（每小时+5，上限30）
    /// </summary>
    public void RefreshMineStamina()
    {
        if (MineStamina >= MaxMineStamina)
        {
            // 已满，更新时间戳
            LastMineStaminaRefreshTime = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return;
        }
            
        long currentTime = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        
        // 初始化时间戳（如果为0）
        if (LastMineStaminaRefreshTime == 0)
        {
            LastMineStaminaRefreshTime = currentTime;
            return;
        }
        
        long timePassed = currentTime - LastMineStaminaRefreshTime;
        
        // 每小时恢复5点体力
        int hoursPassedInSeconds = 3600; // 1小时 = 3600秒
        int hoursPassed = (int)(timePassed / hoursPassedInSeconds);
        
        if (hoursPassed > 0)
        {
            int recoveredStamina = hoursPassed * 5; // 每小时+5
            int oldStamina = MineStamina;
            MineStamina = UnityEngine.Mathf.Min(MineStamina + recoveredStamina, MaxMineStamina);
            LastMineStaminaRefreshTime = currentTime;
            
            if (MineStamina > oldStamina)
            {
                Debug.Log($"[PlayerData] 矿山体力自动恢复: {oldStamina} → {MineStamina} (+{MineStamina - oldStamina})");
            }
        }
    }
    
    /// <summary>
    /// 🆕 获取下次体力刷新倒计时（秒）
    /// </summary>
    public int GetMineStaminaRefreshCountdown()
    {
        if (MineStamina >= MaxMineStamina)
            return 0; // 已满，无需等待
            
        if (LastMineStaminaRefreshTime == 0)
            return 3600; // 未初始化，显示1小时
            
        long currentTime = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        long timePassed = currentTime - LastMineStaminaRefreshTime;
        long timeUntilNextRefresh = 3600 - (timePassed % 3600);
        
        return (int)timeUntilNextRefresh;
    }
    
    /// <summary>
    /// 消耗矿山体力
    /// </summary>
    public bool ConsumeMineStamina(int amount)
    {
        if (MineStamina < amount)
            return false;
            
        MineStamina -= amount;
        LastMineStaminaRefreshTime = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return true;
    }
    
    /// <summary>
    /// 增加矿山贡献点
    /// </summary>
    public void AddMineContribution(int amount)
    {
        CheckAndResetMineDaily();
        TodayMineContribution += amount;
        TotalMineContribution += amount;
        Debug.Log($"[PlayerData] 矿山贡献点 +{amount} → 今日: {TodayMineContribution}, 累计: {TotalMineContribution}");
    }
    
    /// <summary>
    /// 序列化前的准备（将Dictionary转为List）
    /// </summary>
    public void OnBeforeMineSerialize()
    {
        SerializableClaimedMineItems.Clear();
        foreach (var kvp in ClaimedMineItems)
        {
            SerializableClaimedMineItems.Add(new SerializableClaimedMineItem 
            { 
                ItemID = kvp.Key, 
                Count = kvp.Value 
            });
        }
    }
    
    /// <summary>
    /// 反序列化后的处理（将List转为Dictionary）
    /// </summary>
    public void OnAfterMineDeserialize()
    {
        ClaimedMineItems.Clear();
        foreach (var item in SerializableClaimedMineItems)
        {
            ClaimedMineItems[item.ItemID] = item.Count;
        }
    }
    
    /// <summary>
    /// 🆕 计算院子总吸引力（模拟经营核心）
    /// </summary>
    public float GetTotalAttraction()
    {
        if (YardSystem.YardBuildingManager.Instance == null)
        {
            // Debug.LogWarning("[PlayerData] YardBuildingManager.Instance为null，返回吸引力=0");
            return 0f;
        }
        
        if (YardBuildings == null || YardBuildings.Count == 0)
        {
            Debug.Log("[PlayerData] 没有建筑，吸引力=0");
            return 0f;
        }
        
        float totalAttraction = 0f;
        System.Collections.Generic.HashSet<string> uniqueTypes = new System.Collections.Generic.HashSet<string>();
        
        
        foreach (var buildingData in YardBuildings)
        {
            var config = YardSystem.YardBuildingManager.Instance.GetBuildingByID(buildingData.BuildingID);
            if (config != null)
            {
                // 计算单个建筑的吸引力
                float buildingAttraction = config.GetAttractionAtLevel(buildingData.Level);
                totalAttraction += buildingAttraction;
                uniqueTypes.Add(config.BuildingType);
                
            }
            else
            {
                Debug.LogWarning($"[PlayerData]   - BuildingID={buildingData.BuildingID} 未找到配置");
            }
        }
        
        // 多样性加成（每种类型+5%）
        float diversityBonus = 1 + (uniqueTypes.Count * 0.05f);
        totalAttraction *= diversityBonus;
        
        
        
        return totalAttraction;
    }
}

/// <summary>
/// 可序列化的矿山物品记录
/// </summary>
[System.Serializable]
public class SerializableClaimedMineItem
{
    public int ItemID;
    public int Count;
}
