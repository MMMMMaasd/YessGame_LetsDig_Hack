using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace PVPSystem
{
    /// <summary>
    /// PVP排行榜管理器
    /// 负责管理排行榜数据、排名计算、ELO积分系统
    /// </summary>
    public class PVPRankingManager : MonoBehaviour
    {
        public static PVPRankingManager Instance { get; private set; }
        
        [Header("排行榜配置")]
        [SerializeField] private int maxRankingSize = 100;  // 最大榜单人数
        [SerializeField] private int initialRating = 1000;  // 初始积分
        [SerializeField] private int kFactor = 32;          // ELO K因子
        
        [Header("Mock数据配置")]
        [SerializeField] private bool useMockData = true;   // 是否使用Mock数据
        [SerializeField] private int mockPlayerCount = 10;  // Mock玩家数量
        
        private List<PVPPlayerData> rankingList = new List<PVPPlayerData>();
        private Dictionary<string, PVPPlayerData> playerDataCache = new Dictionary<string, PVPPlayerData>();
        
        // 玩家自己的PVP数据
        private PVPPlayerData localPlayerPVPData;
        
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
                return;
            }
        }
        
        private void Start()
        {
            InitializePVPSystem();
        }
        
        /// <summary>
        /// 初始化PVP系统
        /// </summary>
        private void InitializePVPSystem()
        {
            Debug.Log("[PVPRanking] 🏆 初始化PVP排行榜系统...");
            
            // 加载或创建本地玩家PVP数据
            InitializeLocalPlayerData();
            
            // 生成Mock玩家数据
            if (useMockData)
            {
                GenerateMockPlayers();
            }
            
            // 计算排名
            RecalculateRankings();
            
            Debug.Log($"[PVPRanking] ✅ 排行榜初始化完成，共{rankingList.Count}名玩家");
        }
        
        /// <summary>
        /// 初始化本地玩家的PVP数据
        /// </summary>
        private void InitializeLocalPlayerData()
        {
            if (DigManager.Instance == null || DigManager.Instance.Player == null)
            {
                Debug.LogWarning("[PVPRanking] ⚠️ DigManager未就绪，稍后初始化本地玩家数据");
                return;
            }
            
            PlayerData localPlayer = DigManager.Instance.Player;
            
            localPlayerPVPData = new PVPPlayerData
            {
                PlayerID = "LOCAL_PLAYER",
                PlayerName = localPlayer.PlayerName ?? "玩家",
                PVPRating = initialRating,
                TotalNetWorth = localPlayer.NetWorth, // 🎯 NetWorth包含宝物+建筑
                TotalTreasures = localPlayer.Inventory.Count,
                YardLevel = CalculateYardLevel(localPlayer),
                BattleData = BattleSnapshot.CreateFromPlayerData(localPlayer),
                TotalChallenges = 0,
                Wins = 0,
                Losses = 0
            };
            
            // 计算战力
            localPlayerPVPData.CombatPower = CalculateCombatPower(localPlayerPVPData);
            
            rankingList.Add(localPlayerPVPData);
            playerDataCache[localPlayerPVPData.PlayerID] = localPlayerPVPData;
            
            Debug.Log($"[PVPRanking] ✅ 本地玩家PVP数据初始化完成，积分:{localPlayerPVPData.PVPRating}，战力:{localPlayerPVPData.CombatPower}");
        }
        
        /// <summary>
        /// 生成Mock玩家数据
        /// </summary>
        private void GenerateMockPlayers()
        {
            Debug.Log($"[PVPRanking] 🎭 生成{mockPlayerCount}个Mock玩家...");
            
            string[] mockNames = new string[]
            {
                "寻宝大师·李白", "收藏家·杜甫", "鉴宝师·苏轼",
                "古董商·王维", "宝物猎人·白居易", "文物专家·李商隐",
                "珍宝行家·柳宗元", "藏宝阁主·韩愈", "奇珍斋主·刘禹锡",
                "宝鉴大师·元稹"
            };
            
            for (int i = 0; i < Mathf.Min(mockPlayerCount, mockNames.Length); i++)
            {
                var mockPlayer = new PVPPlayerData
                {
                    PlayerID = $"MOCK_PLAYER_{i + 1}",
                    PlayerName = mockNames[i],
                    PVPRating = UnityEngine.Random.Range(800, 1500),  // 随机积分
                    TotalNetWorth = UnityEngine.Random.Range(10000, 500000),
                    TotalTreasures = UnityEngine.Random.Range(5, 50),
                    YardLevel = UnityEngine.Random.Range(1, 10),
                    TotalChallenges = UnityEngine.Random.Range(10, 100),
                    Wins = 0,
                    Losses = 0
                };
                
                // 根据挑战次数生成胜负记录
                mockPlayer.Wins = UnityEngine.Random.Range(5, mockPlayer.TotalChallenges);
                mockPlayer.Losses = mockPlayer.TotalChallenges - mockPlayer.Wins;
                
                // 生成战斗快照
                mockPlayer.BattleData = GenerateMockBattleSnapshot(mockPlayer);
                
                // 计算战力
                mockPlayer.CombatPower = CalculateCombatPower(mockPlayer);
                
                rankingList.Add(mockPlayer);
                playerDataCache[mockPlayer.PlayerID] = mockPlayer;
                
                Debug.Log($"[PVPRanking] 👤 生成Mock玩家: {mockPlayer.PlayerName}, 积分:{mockPlayer.PVPRating}, 战力:{mockPlayer.CombatPower}");
            }
        }
        
        /// <summary>
        /// 生成Mock战斗快照
        /// </summary>
        private BattleSnapshot GenerateMockBattleSnapshot(PVPPlayerData player)
        {
            int ratingFactor = player.PVPRating / 100;  // 积分越高属性越强
            
            return new BattleSnapshot
            {
                MaxHP = UnityEngine.Random.Range(1000, 3000) + ratingFactor * 100,
                Attack = UnityEngine.Random.Range(100, 500) + ratingFactor * 10,
                Defense = UnityEngine.Random.Range(50, 300) + ratingFactor * 5,
                Speed = UnityEngine.Random.Range(80, 120),
                CritRate = UnityEngine.Random.Range(15, 40),
                CritDamage = UnityEngine.Random.Range(140, 200)
            };
        }
        
        /// <summary>
        /// 计算战力值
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
        /// 计算院子等级
        /// </summary>
        private int CalculateYardLevel(PlayerData player)
        {
            // 根据院子建筑数量和身价计算等级
            int buildingCount = player.YardBuildings?.Count ?? 0;
            long netWorth = player.NetWorth; // 🎯 NetWorth包含宝物+建筑
            
            int level = 1 + buildingCount / 5 + (int)(netWorth / 50000);
            return Mathf.Clamp(level, 1, 10);
        }
        
        /// <summary>
        /// 重新计算排名
        /// </summary>
        public void RecalculateRankings()
        {
            // 按积分降序排序
            rankingList = rankingList.OrderByDescending(p => p.PVPRating)
                                     .ThenByDescending(p => p.CombatPower)
                                     .ToList();
            
            // 更新排名
            for (int i = 0; i < rankingList.Count; i++)
            {
                rankingList[i].Rank = i + 1;
            }
            
            Debug.Log($"[PVPRanking] 📊 排名重新计算完成，前3名: {string.Join(", ", rankingList.Take(3).Select(p => p.PlayerName))}");
        }
        
        /// <summary>
        /// 获取排行榜列表
        /// </summary>
        public List<PVPPlayerData> GetRankingList(int topN = 100)
        {
            return rankingList.Take(topN).ToList();
        }
        
        /// <summary>
        /// 获取本地玩家PVP数据
        /// </summary>
        public PVPPlayerData GetLocalPlayerData()
        {
            return localPlayerPVPData;
        }
        
        /// <summary>
        /// 获取指定玩家数据
        /// </summary>
        public PVPPlayerData GetPlayerData(string playerID)
        {
            if (playerDataCache.TryGetValue(playerID, out var data))
            {
                return data;
            }
            return null;
        }
        
        /// <summary>
        /// 发起挑战
        /// </summary>
        public PVPChallengeRecord Challenge(string defenderID)
        {
            if (localPlayerPVPData == null)
            {
                Debug.LogError("[PVPRanking] ❌ 本地玩家数据未初始化");
                return null;
            }
            
            var defender = GetPlayerData(defenderID);
            if (defender == null)
            {
                Debug.LogError($"[PVPRanking] ❌ 未找到被挑战者: {defenderID}");
                return null;
            }
            
            Debug.Log($"[PVPRanking] ⚔️ {localPlayerPVPData.PlayerName} 挑战 {defender.PlayerName}");
            
            // 模拟战斗
            bool isVictory = SimulateBattle(localPlayerPVPData, defender);
            
            // 计算ELO积分变化
            int ratingChange = CalculateELOChange(localPlayerPVPData.PVPRating, defender.PVPRating, isVictory);
            
            // 更新数据
            localPlayerPVPData.TotalChallenges++;
            if (isVictory)
            {
                localPlayerPVPData.Wins++;
                localPlayerPVPData.PVPRating += ratingChange;
            }
            else
            {
                localPlayerPVPData.Losses++;
                localPlayerPVPData.PVPRating -= ratingChange;
            }
            
            int oldRank = localPlayerPVPData.Rank;
            
            // 重新计算排名
            RecalculateRankings();
            
            int rankChange = oldRank - localPlayerPVPData.Rank;  // 正数表示上升
            
            // 创建挑战记录
            var record = new PVPChallengeRecord
            {
                ChallengerID = localPlayerPVPData.PlayerID,
                DefenderID = defenderID,
                IsVictory = isVictory,
                RatingChange = isVictory ? ratingChange : -ratingChange,
                RankChange = rankChange
            };
            
            Debug.Log($"[PVPRanking] {(isVictory ? "✅ 挑战成功" : "❌ 挑战失败")}! 积分变化:{record.RatingChange}, 排名变化:{rankChange}");
            
            return record;
        }
        
        /// <summary>
        /// 模拟战斗
        /// </summary>
        private bool SimulateBattle(PVPPlayerData attacker, PVPPlayerData defender)
        {
            // 简单的战力对比模拟
            long attackerPower = attacker.CombatPower;
            long defenderPower = defender.CombatPower;
            
            // 计算胜率（基于战力差距）
            float powerRatio = (float)attackerPower / (float)(attackerPower + defenderPower);
            
            // 添加随机因素（±20%）
            float randomFactor = UnityEngine.Random.Range(0.8f, 1.2f);
            float winChance = powerRatio * randomFactor;
            
            bool isVictory = UnityEngine.Random.value < winChance;
            
            Debug.Log($"[PVPRanking] 战斗模拟: 攻方战力={attackerPower}, 守方战力={defenderPower}, 胜率={winChance:P}, 结果={isVictory}");
            
            return isVictory;
        }
        
        /// <summary>
        /// 计算ELO积分变化
        /// </summary>
        private int CalculateELOChange(int ratingA, int ratingB, bool aWins)
        {
            // ELO公式
            float expectedScore = 1f / (1f + Mathf.Pow(10f, (ratingB - ratingA) / 400f));
            float actualScore = aWins ? 1f : 0f;
            
            int change = Mathf.RoundToInt(kFactor * (actualScore - expectedScore));
            
            // 最小变化为1分
            return Mathf.Max(1, Mathf.Abs(change));
        }
        
        /// <summary>
        /// 刷新本地玩家数据
        /// </summary>
        public void RefreshLocalPlayerData()
        {
            if (DigManager.Instance == null || DigManager.Instance.Player == null)
            {
                return;
            }
            
            PlayerData localPlayer = DigManager.Instance.Player;
            
            if (localPlayerPVPData != null)
            {
                localPlayerPVPData.TotalNetWorth = localPlayer.NetWorth; // 🎯 NetWorth包含宝物+建筑
                localPlayerPVPData.TotalTreasures = localPlayer.Inventory.Count;
                localPlayerPVPData.YardLevel = CalculateYardLevel(localPlayer);
                localPlayerPVPData.BattleData = BattleSnapshot.CreateFromPlayerData(localPlayer);
                localPlayerPVPData.CombatPower = CalculateCombatPower(localPlayerPVPData);
                localPlayerPVPData.LastUpdateTime = DateTimeOffset.Now.ToUnixTimeSeconds();
                
                Debug.Log($"[PVPRanking] 🔄 本地玩家数据已刷新，战力:{localPlayerPVPData.CombatPower}");
            }
        }
    }
}

