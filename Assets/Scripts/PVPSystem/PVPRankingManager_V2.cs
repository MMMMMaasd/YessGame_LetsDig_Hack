using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PVPSystem
{
    /// <summary>
    /// PVP排行榜管理器 V2
    /// 管理全球排行榜、挑战列表、ELO积分系统
    /// </summary>
    public class PVPRankingManager_V2 : MonoBehaviour
    {
        public static PVPRankingManager_V2 Instance { get; private set; }
        
        [Header("配置")]
        [SerializeField] private int eloKFactor = 32;           // ELO K因子
        [SerializeField] private int mockPlayerCount = 50;      // Mock玩家数量
        [SerializeField] private int challengeListSize = 5;     // 挑战列表大小
        [SerializeField] private int dailyChallengeLimit = 3;   // 每日挑战次数（通过挑战契）
        [SerializeField] private int refreshCost = 100;         // 刷新费用（地契）
        
        // 全局排行榜（所有玩家）
        private List<PVPPlayerData> globalRanking = new List<PVPPlayerData>();
        
        // 当前挑战列表（5个可挑战的玩家）
        private List<PVPPlayerData> currentChallengeList = new List<PVPPlayerData>();
        
        // 本地玩家PVP数据
        private PVPPlayerData localPlayerData;
        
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
            InitializeSystem();
        }
        
        /// <summary>
        /// 初始化系统
        /// </summary>
        private void InitializeSystem()
        {
            // Debug.Log("[PVPRanking_V2] 🏆 初始化PVP排行榜系统 V2...");
            
            // 初始化本地玩家数据
            InitializeLocalPlayer();
            
            // 生成Mock玩家
            GenerateMockPlayers();
            
            // 计算全局排名
            RecalculateGlobalRanking();
            
            // 生成初始挑战列表
            RefreshChallengeList(false);
            
            // 🎯 检查并确保玩家有挑战契（首次进入或每日重置）
            CheckAndGrantInitialChallengeContracts();
            
            // Debug.Log($"[PVPRanking_V2] ✅ 系统初始化完成，全球排名：{globalRanking.Count}名玩家");
        }
        
        /// <summary>
        /// 初始化本地玩家
        /// </summary>
        private void InitializeLocalPlayer()
        {
            if (DigManager.Instance == null || DigManager.Instance.Player == null)
            {
                Debug.LogWarning("[PVPRanking_V2] ⚠️ DigManager未就绪");
                return;
            }
            
            PlayerData player = DigManager.Instance.Player;
            
            localPlayerData = new PVPPlayerData
            {
                PlayerID = "LOCAL_PLAYER",
                PlayerName = player.PlayerName,
                PVPRating = player.PVPRating,
                TotalNetWorth = player.NetWorth, // 🎯 NetWorth包含宝物+建筑
                TotalTreasures = player.Inventory.Count,
                DefenseFormation = new List<string>(player.DefenseFormation),
                TotalChallenges = player.PVPWins + player.PVPLosses,
                Wins = player.PVPWins,
                Losses = player.PVPLosses,
                BattleData = BattleSnapshot.CreateFromPlayerData(player)
            };
            
            localPlayerData.CombatPower = CalculateCombatPower(localPlayerData);
            
            globalRanking.Add(localPlayerData);
            
            Debug.Log($"[PVPRanking_V2] ✅ 本地玩家初始化: {localPlayerData.PlayerName}, 积分:{localPlayerData.PVPRating}, 战力:{localPlayerData.CombatPower}");
        }
        
        /// <summary>
        /// 生成Mock玩家（智能动态系统，可商业化）⭐⭐⭐
        /// </summary>
        private void GenerateMockPlayers()
        {
            // ⭐ 获取本地玩家的积分作为基准
            int localPlayerRating = DigManager.Instance.Player.PVPRating;
            
            Debug.Log($"[PVPRanking_V2] 🎯 开始生成Mock玩家，本地玩家积分基准: {localPlayerRating}");
            
            // 使用固定随机种子，确保相同玩家积分看到相同的排行榜
            UnityEngine.Random.InitState(88888);
            
            string[] names = {
                "寻宝大师·李白", "收藏家·杜甫", "鉴宝师·苏轼", "古董商·王维",
                "宝物猎人·白居易", "文物专家·李商隐", "珍宝行家·柳宗元", "藏宝阁主·韩愈",
                "奇珍斋主·刘禹锡", "宝鉴大师·元稹", "古玩商人·骆宾王", "珍品鉴定家·王勃",
                "宝藏猎手·杨炯", "古董收藏家·卢照邻", "文物修复师·宋之问", "鉴宝专家·王之涣",
                "宝物收购商·崔颢", "古玩店老板·李颀", "珍宝商会会长·王昌龄", "古董交易商·孟浩然"
            };
            
            // 预定义的守擂宝物阵容（每个玩家3个宝物ID）
            string[][] defenseFormations = {
                new string[] { "1002", "1010", "1027" },  // 木剑、厚土剑、银斧战戟（攻击型）
                new string[] { "1007", "1016", "1043" },  // 龟壳、贝壳、乌甲盾（防御型）
                new string[] { "1003", "1021", "1045" },  // 木质宝盒、精木宝箱、金木宝箱（平衡型）
                new string[] { "1019", "1023", "1029" },  // 玄铁双刃、翠玉钢匕、青锋铜剑（敏捷型）
                new string[] { "1018", "1022", "1038" },  // 冰晶宝石、纸箓护符、水晶（魔法型）
                new string[] { "1001", "1008", "1040" },  // 开元通宝、六贯古钱、百两赤金（财富型）
                new string[] { "1011", "1027", "1029" },  // 暗影利刃、银斧战戟、青锋铜剑（刺客型）
                new string[] { "1024", "1025", "1026" },  // 金铜发髻、铁铜铃、铜兽带钩（辅助型）
                new string[] { "1019", "1027", "1051" },  // 玄铁双刃、银斧战戟、虎魄（狂战型）
                new string[] { "1043", "1044", "1045" }   // 乌甲盾、银甲盾、金木宝箱（坦克型）
            };
            
            int count = Mathf.Min(mockPlayerCount, names.Length * 2);
            
            // ⭐⭐⭐ 智能积分分布算法（商业级）
            // 策略：围绕本地玩家生成竞争对手，确保排行榜有意义
            for (int i = 0; i < count; i++)
            {
                string name = i < names.Length ? names[i] : $"玩家{i + 1}";
                
                // ⭐ 动态积分生成（根据玩家位置）
                int mockRating = GenerateSmartRating(i, count, localPlayerRating);
                
                var mockPlayer = new PVPPlayerData
                {
                    PlayerID = $"MOCK_{i + 1}",
                    PlayerName = name,
                    PVPRating = mockRating,  // ⭐ 使用智能积分
                    TotalNetWorth = UnityEngine.Random.Range(50000, 1000000),
                    TotalTreasures = UnityEngine.Random.Range(10, 100),
                    TotalChallenges = UnityEngine.Random.Range(20, 200),
                    DefenseFormation = new List<string>()
                };
                
                // 分配守擂阵容（循环使用预定义的阵容）
                int formationIndex = i % defenseFormations.Length;
                mockPlayer.DefenseFormation.AddRange(defenseFormations[formationIndex]);
                
                mockPlayer.Wins = UnityEngine.Random.Range(10, mockPlayer.TotalChallenges);
                mockPlayer.Losses = mockPlayer.TotalChallenges - mockPlayer.Wins;
                
                // 生成战斗数据
                mockPlayer.BattleData = GenerateMockBattleData(mockPlayer.PVPRating);
                mockPlayer.CombatPower = CalculateCombatPower(mockPlayer);
                
                globalRanking.Add(mockPlayer);
            }
            
            // 重置随机种子（避免影响其他随机逻辑）
            UnityEngine.Random.InitState(System.Environment.TickCount);
            
            Debug.Log($"[PVPRanking_V2] 🎭 生成{count}个Mock玩家（智能动态系统），围绕玩家积分{localPlayerRating}分布");
        }
        
        /// <summary>
        /// 智能积分生成算法（商业级）⭐⭐⭐
        /// </summary>
        private int GenerateSmartRating(int index, int totalCount, int playerRating)
        {
            // ⭐ 策略：生成一个合理的积分梯度分布
            // 高分段：玩家积分 + 100 ~ 800（顶尖玩家）
            // 中分段：玩家积分 -200 ~ +200（竞争对手）
            // 低分段：玩家积分 - 800 ~ -100（追赶者）
            
            float normalizedIndex = (float)index / totalCount; // 0.0 ~ 1.0
            
            int mockRating;
            
            if (normalizedIndex < 0.2f)
            {
                // 前20%：高分玩家（玩家积分 + 100 ~ 800）
                mockRating = playerRating + UnityEngine.Random.Range(100, 800);
            }
            else if (normalizedIndex < 0.6f)
            {
                // 中间40%：竞争对手（玩家积分 -200 ~ +200）
                mockRating = playerRating + UnityEngine.Random.Range(-200, 200);
            }
            else
            {
                // 后40%：追赶者（玩家积分 - 800 ~ -100）
                mockRating = playerRating + UnityEngine.Random.Range(-800, -100);
            }
            
            // ⭐ 确保积分在合理范围内（800 ~ 3000）
            mockRating = Mathf.Clamp(mockRating, 800, 3000);
            
            return mockRating;
        }
        
        /// <summary>
        /// 刷新Mock玩家（商业级动态系统）⭐⭐⭐
        /// 每次玩家积分变化时调用，重新生成Mock玩家
        /// </summary>
        private void RefreshMockPlayers()
        {
            int localPlayerRating = DigManager.Instance.Player.PVPRating;
            
            Debug.Log($"[PVPRanking_V2] 🔄 刷新Mock玩家，本地玩家当前积分: {localPlayerRating}");
            
            // 移除所有Mock玩家（保留本地玩家）
            int removedCount = globalRanking.RemoveAll(p => p.PlayerID != "LOCAL_PLAYER");
            Debug.Log($"[PVPRanking_V2] 🗑️ 移除{removedCount}个旧Mock玩家");
            
            // 重新生成Mock玩家（会根据本地玩家当前积分动态生成）
            GenerateMockPlayers();
            
            Debug.Log($"[PVPRanking_V2] ✅ Mock玩家已刷新，排行榜共{globalRanking.Count}人");
        }
        
        /// <summary>
        /// 强制同步本地玩家数据（商业级实时系统）⭐⭐⭐
        /// 每次打开排行榜UI时调用，确保显示最新的玩家数据
        /// </summary>
        public void SyncLocalPlayerData()
        {
            if (DigManager.Instance == null || DigManager.Instance.Player == null)
            {
                Debug.LogWarning("[PVPRanking_V2] ⚠️ DigManager未就绪，无法同步本地玩家数据");
                return;
            }
            
            var player = DigManager.Instance.Player;
            
            Debug.Log($"[PVPRanking_V2] 🔄 开始同步本地玩家数据，PlayerData.PVPRating = {player.PVPRating}");
            
            // ⭐⭐⭐ 更新localPlayerData（如果已初始化）
            if (localPlayerData != null)
            {
                int oldRating = localPlayerData.PVPRating;
                
                localPlayerData.PVPRating = player.PVPRating;
                localPlayerData.Wins = player.PVPWins;
                localPlayerData.Losses = player.PVPLosses;
                localPlayerData.TotalChallenges = player.PVPWins + player.PVPLosses;
                localPlayerData.TotalNetWorth = player.NetWorth; // 🎯 NetWorth包含宝物+建筑
                localPlayerData.TotalTreasures = player.Inventory?.Count ?? 0;
                
                Debug.Log($"[PVPRanking_V2] ✅ localPlayerData已更新: {oldRating} → {localPlayerData.PVPRating}");
            }
            
            // ⭐⭐⭐ 更新globalRanking中的LOCAL_PLAYER（如果存在）
            var playerInRanking = globalRanking.Find(p => p.PlayerID == "LOCAL_PLAYER");
            if (playerInRanking != null)
            {
                int oldRating = playerInRanking.PVPRating;
                
                playerInRanking.PVPRating = player.PVPRating;
                playerInRanking.Wins = player.PVPWins;
                playerInRanking.Losses = player.PVPLosses;
                playerInRanking.TotalChallenges = player.PVPWins + player.PVPLosses;
                playerInRanking.TotalNetWorth = player.NetWorth; // 🎯 NetWorth包含宝物+建筑
                playerInRanking.TotalTreasures = player.Inventory?.Count ?? 0;
                
                Debug.Log($"[PVPRanking_V2] ✅ globalRanking中的LOCAL_PLAYER已更新: {oldRating} → {playerInRanking.PVPRating}");
            }
            
            // ⭐⭐⭐ 重新排序排行榜（积分变化后需要重新排序）
            SortRanking();
            
            Debug.Log($"[PVPRanking_V2] 🎯 本地玩家数据同步完成，当前积分: {player.PVPRating}");
        }
        
        /// <summary>
        /// 生成Mock战斗数据
        /// </summary>
        private BattleSnapshot GenerateMockBattleData(int rating)
        {
            int factor = rating / 100;
            
            return new BattleSnapshot
            {
                MaxHP = UnityEngine.Random.Range(1500, 4000) + factor * 100,
                Attack = UnityEngine.Random.Range(150, 600) + factor * 15,
                Defense = UnityEngine.Random.Range(80, 350) + factor * 8,
                Speed = UnityEngine.Random.Range(90, 130),
                CritRate = UnityEngine.Random.Range(20, 45),
                CritDamage = UnityEngine.Random.Range(150, 220)
            };
        }
        
        /// <summary>
        /// 计算战力
        /// </summary>
        private long CalculateCombatPower(PVPPlayerData player)
        {
            if (player.BattleData == null) return 0;
            
            long power = 0;
            power += player.BattleData.MaxHP / 10;
            power += player.BattleData.Attack * 5;
            power += player.BattleData.Defense * 3;
            power += player.BattleData.Speed;
            power += player.TotalNetWorth / 1000; // PVPPlayerData的TotalNetWorth字段
            
            return power;
        }
        
        /// <summary>
        /// 重新计算全局排名
        /// </summary>
        public void RecalculateGlobalRanking()
        {
            // 按积分降序排序
            globalRanking = globalRanking.OrderByDescending(p => p.PVPRating)
                                         .ThenByDescending(p => p.CombatPower)
                                         .ToList();
            
            // 更新排名
            for (int i = 0; i < globalRanking.Count; i++)
            {
                globalRanking[i].Rank = i + 1;
            }
            
            Debug.Log($"[PVPRanking_V2] 📊 排名更新完成，前3名: {string.Join(", ", globalRanking.Take(3).Select(p => p.PlayerName))}");
        }
        
        /// <summary>
        /// 刷新挑战列表
        /// </summary>
        /// <param name="useLandDeed">是否使用地契刷新</param>
        public bool RefreshChallengeList(bool useLandDeed)
        {
            if (localPlayerData == null)
            {
                Debug.LogError("[PVPRanking_V2] ❌ 本地玩家未初始化");
                return false;
            }
            
            // 检查每日刷新
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            PlayerData player = DigManager.Instance.Player;
            
            if (player.LastChallengeRefreshDate != today)
            {
                // 新的一天，重置刷新次数
                player.LastChallengeRefreshDate = today;
                player.TodayManualRefreshCount = 0;
            }
            
            // 如果需要使用地契刷新
            if (useLandDeed)
            {
                // 检查地契数量
                int landDeedCount = ItemSystem.ItemManager.Instance.GetItemAmount(23); // 地契ID = 23
                if (landDeedCount < refreshCost)
                {
                    Debug.LogWarning($"[PVPRanking_V2] ⚠️ 地契不足，需要{refreshCost}个");
                    return false;
                }
                
                // 扣除地契
                ItemSystem.ItemManager.Instance.RemoveItem(23, refreshCost);
                player.TodayManualRefreshCount++;
                
                Debug.Log($"[PVPRanking_V2] 💰 消耗{refreshCost}地契刷新挑战列表");
            }
            
            // 生成新的挑战列表
            currentChallengeList.Clear();
            
            // 获取玩家当前排名附近的玩家
            int playerRank = localPlayerData.Rank;
            int rangeMin = Mathf.Max(1, playerRank - 10);
            int rangeMax = Mathf.Min(globalRanking.Count, playerRank + 10);
            
            // 从范围内随机选择5个玩家（排除自己）
            var candidates = globalRanking.Where(p => p.PlayerID != "LOCAL_PLAYER" && p.Rank >= rangeMin && p.Rank <= rangeMax).ToList();
            
            // 如果候选人不足，扩大范围
            if (candidates.Count < challengeListSize)
            {
                candidates = globalRanking.Where(p => p.PlayerID != "LOCAL_PLAYER").ToList();
            }
            
            // 随机选择
            while (currentChallengeList.Count < challengeListSize && candidates.Count > 0)
            {
                int randomIndex = UnityEngine.Random.Range(0, candidates.Count);
                currentChallengeList.Add(candidates[randomIndex]);
                candidates.RemoveAt(randomIndex);
            }
            
            Debug.Log($"[PVPRanking_V2] 🔄 挑战列表已刷新，共{currentChallengeList.Count}个对手");
            
            return true;
        }
        
        /// <summary>
        /// 发起挑战
        /// </summary>
        public bool Challenge(string defenderID)
        {
            if (localPlayerData == null)
            {
                Debug.LogError("[PVPRanking_V2] ❌ 本地玩家未初始化");
                return false;
            }
            
            PlayerData player = DigManager.Instance.Player;
            
            // 检查挑战契
            int contractCount = ItemSystem.ItemManager.Instance.GetItemAmount(100); // 挑战契ID = 100
            if (contractCount < 1)
            {
                Debug.LogWarning("[PVPRanking_V2] ⚠️ 挑战契不足");
                return false;
            }
            
            // 扣除挑战契
            ItemSystem.ItemManager.Instance.RemoveItem(100, 1);
            player.TodayChallengeCount++;
            
            Debug.Log($"[PVPRanking_V2] ⚔️ 消耗1个挑战契，开始挑战");
            
            return true;
        }
        
        /// <summary>
        /// 处理挑战结果
        /// </summary>
        public void OnChallengeResult(string defenderID, bool isVictory)
        {
            var defender = globalRanking.FirstOrDefault(p => p.PlayerID == defenderID);
            if (defender == null)
            {
                Debug.LogError($"[PVPRanking_V2] ❌ 未找到对手: {defenderID}");
                return;
            }
            
            // 计算ELO积分变化
            int ratingChange = CalculateELOChange(localPlayerData.PVPRating, defender.PVPRating, isVictory);
            
            // 更新本地玩家数据
            localPlayerData.TotalChallenges++;
            if (isVictory)
            {
                localPlayerData.Wins++;
                localPlayerData.PVPRating += ratingChange;
            }
            else
            {
                localPlayerData.Losses++;
                localPlayerData.PVPRating -= ratingChange;
            }
            
            // 同步到PlayerData
            PlayerData player = DigManager.Instance.Player;
            player.PVPRating = localPlayerData.PVPRating;
            player.PVPWins = localPlayerData.Wins;
            player.PVPLosses = localPlayerData.Losses;
            
            int oldRank = localPlayerData.Rank;
            
            // 重新计算排名
            RecalculateGlobalRanking();
            
            int rankChange = oldRank - localPlayerData.Rank;
            
            Debug.Log($"[PVPRanking_V2] {(isVictory ? "✅ 胜利" : "❌ 失败")}! 积分变化:{(isVictory ? "+" : "-")}{ratingChange}, 排名变化:{rankChange}");
        }
        
        /// <summary>
        /// 计算ELO积分变化
        /// </summary>
        private int CalculateELOChange(int ratingA, int ratingB, bool aWins)
        {
            float expectedScore = 1f / (1f + Mathf.Pow(10f, (ratingB - ratingA) / 400f));
            float actualScore = aWins ? 1f : 0f;
            
            int change = Mathf.RoundToInt(eloKFactor * (actualScore - expectedScore));
            return Mathf.Max(1, Mathf.Abs(change));
        }
        
        /// <summary>
        /// 获取全球排行榜（前N名）
        /// </summary>
        public List<PVPPlayerData> GetGlobalRanking(int topN = 100)
        {
            return globalRanking.Take(topN).ToList();
        }
        
        /// <summary>
        /// 获取挑战列表
        /// </summary>
        public List<PVPPlayerData> GetChallengeList()
        {
            return new List<PVPPlayerData>(currentChallengeList);
        }
        
        /// <summary>
        /// 获取本地玩家数据
        /// </summary>
        public PVPPlayerData GetLocalPlayerData()
        {
            return localPlayerData;
        }
        
        /// <summary>
        /// 每日重置
        /// </summary>
        public void DailyReset()
        {
            PlayerData player = DigManager.Instance.Player;
            player.TodayChallengeCount = 0;
            player.TodayManualRefreshCount = 0;
            
            // 赠送3个挑战契
            ItemSystem.ItemManager.Instance.AddItem(100, 3); // 挑战契ID = 100
            
            Debug.Log("[PVPRanking_V2] 🌅 每日重置完成，赠送3个挑战契");
        }
        
        /// <summary>
        /// 检查并赠送初始挑战契（首次进入PVP系统时调用）
        /// </summary>
        private void CheckAndGrantInitialChallengeContracts()
        {
            if (DigManager.Instance == null || DigManager.Instance.Player == null)
                return;
            
            PlayerData player = DigManager.Instance.Player;
            string today = DateTime.Now.ToString("yyyy-MM-dd");
            
            // 获取当前挑战契数量
            int currentContracts = ItemSystem.ItemManager.Instance.GetItemAmount(100);
            
            // 🎯 如果玩家没有挑战契，且上次挑战刷新不是今天，则赠送挑战契
            if (currentContracts == 0)
            {
                // 检查是否是新的一天或首次进入
                if (string.IsNullOrEmpty(player.LastChallengeRefreshDate) || player.LastChallengeRefreshDate != today)
                {
                    // 赠送3个挑战契
                    ItemSystem.ItemManager.Instance.AddItem(100, 3);
                    player.LastChallengeRefreshDate = today;
                    player.TodayChallengeCount = 0;
                    player.TodayManualRefreshCount = 0;
                    
                    Debug.Log("[PVPRanking_V2] 🎁 首次进入或新的一天，赠送3个挑战契");
                }
            }
        }
        
        /// <summary>
        /// 记录战斗结果
        /// </summary>
        public void RecordBattleResult(PVPPlayerData opponent, bool playerWin, int ratingChange)
        {
            Debug.Log($"[PVPRanking_V2] ========== RecordBattleResult 被调用 ==========");
            
            if (opponent == null)
            {
                Debug.LogWarning("[PVPRanking_V2] ⚠️ 对手数据为空，无法记录战斗结果");
                return;
            }
            
            PlayerData player = DigManager.Instance.Player;
            
            Debug.Log($"[PVPRanking_V2] 📊 记录战斗结果");
            Debug.Log($"   对手: {opponent.PlayerName} ({opponent.PVPRating}分)");
            Debug.Log($"   结果: {(playerWin ? "胜利" : "失败")}");
            Debug.Log($"   传入的积分变化: {ratingChange:+0;-0;0}");
            
            // 记录旧的积分（RecordBattleResult被调用时的玩家积分）
            int oldRating = player.PVPRating;
            Debug.Log($"[PVPRanking_V2] 🔍 RecordBattleResult中记录的战斗前积分: {oldRating}");
            
            // 更新本地玩家数据
            player.TodayChallengeCount++;
            player.PVPRating += ratingChange;
            
            Debug.Log($"[PVPRanking_V2] ⭐ 积分已更新: {oldRating} + ({ratingChange:+0;-0;0}) = {player.PVPRating}");
            
            if (playerWin)
            {
                player.PVPWins++;
                Debug.Log($"[PVPRanking_V2] ✅ 胜利！击败 {opponent.PlayerName}");
                Debug.Log($"   积分变化: {oldRating} → {player.PVPRating} ({ratingChange:+0;-0;0})");
            }
            else
            {
                player.PVPLosses++;
                Debug.Log($"[PVPRanking_V2] ❌ 失败！被 {opponent.PlayerName} 击败");
                Debug.Log($"   积分变化: {oldRating} → {player.PVPRating} ({ratingChange:+0;-0;0})");
            }
            
            // ⭐⭐⭐ 同步更新globalRanking中的本地玩家数据（关键修复）
            var playerInRanking = globalRanking.Find(p => p.PlayerID == "LOCAL_PLAYER");
            if (playerInRanking != null)
            {
                playerInRanking.PVPRating = player.PVPRating;
                playerInRanking.Wins = player.PVPWins;
                playerInRanking.Losses = player.PVPLosses;
                playerInRanking.TotalChallenges = player.PVPWins + player.PVPLosses;
                
                Debug.Log($"[PVPRanking_V2] 🔄 同步globalRanking中的本地玩家: 积分={playerInRanking.PVPRating}, 战绩={playerInRanking.Wins}胜/{playerInRanking.Losses}负");
            }
            
            // 同步localPlayerData引用（确保两者一致）
            if (localPlayerData != null)
            {
                localPlayerData.PVPRating = player.PVPRating;
                localPlayerData.Wins = player.PVPWins;
                localPlayerData.Losses = player.PVPLosses;
                localPlayerData.TotalChallenges = player.PVPWins + player.PVPLosses;
                
                Debug.Log($"[PVPRanking_V2] 🔄 同步localPlayerData引用: 积分={localPlayerData.PVPRating}");
            }
            
            Debug.Log($"[PVPRanking_V2] 玩家战绩更新：");
            Debug.Log($"   总战绩: {player.PVPWins}胜/{player.PVPLosses}负 ({player.PVPWins + player.PVPLosses}场)");
            Debug.Log($"   当前积分: {player.PVPRating}分");
            Debug.Log($"   当前排名: #{localPlayerData.Rank}");
            
            // 更新对手数据（Mock）
            opponent.TotalChallenges++;
            if (playerWin)
            {
                opponent.Losses++;
            }
            else
            {
                opponent.Wins++;
            }
            
            // ⭐ 注意：挑战契已经在StartBattle()中消耗过了，这里不再重复消耗
            
            // ⭐⭐⭐ 刷新Mock玩家（商业级动态系统）
            RefreshMockPlayers();
            
            // 重新排序排行榜
            SortRanking();
            
            // 保存玩家数据
            if (DigManager.Instance != null)
            {
                DigManager.Instance.SavePlayerData();
                Debug.Log($"[PVPRanking_V2] 💾 玩家数据已保存，当前积分: {player.PVPRating}，排名: {localPlayerData.Rank}");
            }
            else
            {
                // 备用保存方式
                PlayerDataStorage.Save(player);
                Debug.Log($"[PVPRanking_V2] 💾 玩家数据已保存（直接方式），当前积分: {player.PVPRating}");
            }
            
            Debug.Log($"[PVPRanking_V2] 📊 战斗结果已记录: 今日挑战 {player.TodayChallengeCount}/{player.DailyChallengeLimit}, 胜率 {player.PVPWinRate:F1}%");
            
            Debug.Log($"[PVPRanking_V2] ========== RecordBattleResult 完成 ========== 最终积分: {player.PVPRating}");
            
            // TODO: 上传到中央服务器
            // UploadToServer(player.PVPRating, localPlayerData.Rank);
        }
        
        /// <summary>
        /// 排序排行榜
        /// </summary>
        private void SortRanking()
        {
            // 按积分降序排序
            globalRanking.Sort((a, b) => b.PVPRating.CompareTo(a.PVPRating));
            
            // 更新排名
            for (int i = 0; i < globalRanking.Count; i++)
            {
                globalRanking[i].Rank = i + 1;
            }
            
            Debug.Log($"[PVPRanking_V2] 🏆 排行榜已更新，共{globalRanking.Count}名玩家");
            
            // Debug: 输出前5名和本地玩家的排名
            Debug.Log($"[PVPRanking_V2] 📊 排行榜前5名:");
            for (int i = 0; i < Mathf.Min(5, globalRanking.Count); i++)
            {
                var p = globalRanking[i];
                string playerType = p.PlayerID == "LOCAL_PLAYER" ? "【本地玩家】" : "[Mock]";
                Debug.Log($"   #{p.Rank} {playerType} {p.PlayerName}: {p.PVPRating}分, {p.Wins}胜/{p.Losses}负");
            }
            
            // 输出本地玩家的排名（如果不在前5名）
            var localPlayer = globalRanking.Find(p => p.PlayerID == "LOCAL_PLAYER");
            if (localPlayer != null && localPlayer.Rank > 5)
            {
                Debug.Log($"   ...");
                Debug.Log($"   #{localPlayer.Rank} 【本地玩家】 {localPlayer.PlayerName}: {localPlayer.PVPRating}分, {localPlayer.Wins}胜/{localPlayer.Losses}负");
            }
        }
    }
}

