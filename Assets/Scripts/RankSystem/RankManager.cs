using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RankSystem
{
    /// <summary>
    /// 官爵系统管理器 - 表驱动设计
    /// </summary>
    public class RankManager : MonoBehaviour
    {
        public static RankManager Instance { get; private set; }
        
        [Header("调试设置")]
        [SerializeField] private bool enableDebugLogs = true;
        
        // 配置缓存
        private Dictionary<int, RankConfig> _rankConfigs = new Dictionary<int, RankConfig>();
        private bool _isInitialized = false;
        
        // 事件系统
        public System.Action<int, int> OnRankChanged;           // 官爵变化事件 (oldRank, newRank)
        public System.Action<long> OnMeritPointsChanged;        // 功德点数变化事件（改为long）
        public System.Action<RankUpgradeResult> OnRankUpgraded; // 升级成功事件
        
        void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeRankSystem();
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        /// <summary>
        /// 初始化官爵系统
        /// </summary>
        void InitializeRankSystem()
        {
            try
            {
                LoadRankConfigs();
                _isInitialized = true;
                DebugLog("[RankManager] 官爵系统初始化完成");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[RankManager] 官爵系统初始化失败: {e.Message}");
            }
        }
        
        /// <summary>
        /// 加载官爵配置（表驱动）
        /// </summary>
        void LoadRankConfigs()
        {
            if (ConfigSystem.ConfigManager.Instance != null)
            {
                var configs = ConfigSystem.ConfigManager.Instance.GetAllRankConfigs();
                _rankConfigs.Clear();
                
                foreach (var config in configs)
                {
                    _rankConfigs[config.ID] = config;
                }
                
                DebugLog($"[RankManager] 加载了 {_rankConfigs.Count} 个官爵配置");
            }
            else
            {
                Debug.LogError("[RankManager] ConfigManager未初始化，无法加载官爵配置");
            }
        }
        
        /// <summary>
        /// 获取官爵配置
        /// </summary>
        public RankConfig GetRankConfig(int rankID)
        {
            return _rankConfigs.TryGetValue(rankID, out var config) ? config : null;
        }
        
        /// <summary>
        /// 获取玩家当前官爵
        /// </summary>
        public RankConfig GetCurrentRank()
        {
            var player = DigManager.Instance?.Player;
            if (player == null) return null;
            
            return GetRankConfig(player.CurrentRankID);
        }
        
        /// <summary>
        /// 获取下一级官爵
        /// </summary>
        public RankConfig GetNextRank()
        {
            var player = DigManager.Instance?.Player;
            if (player == null) return null;
            
            return GetRankConfig(player.CurrentRankID + 1);
        }
        
        /// <summary>
        /// 添加功德点数（通过功德簿获得）
        /// </summary>
        public void AddMeritPoints(int points)
        {
            var player = DigManager.Instance?.Player;
            if (player == null) return;
            
            long oldPoints = player.Merit;
            player.Merit += points;
            
            DebugLog($"[RankManager] 功德点数变化: {oldPoints} → {player.Merit} (+{points})");
            
            // 触发事件
            OnMeritPointsChanged?.Invoke(player.Merit);
            
            // 保存数据
            DigManager.Instance.SavePlayerData();
        }
        
        /// <summary>
        /// 检查升级条件
        /// </summary>
        public UpgradeRequirementCheck CheckUpgradeRequirements()
        {
            var result = new UpgradeRequirementCheck();
            var player = DigManager.Instance?.Player;
            
            if (player == null)
            {
                result.FailReason = "玩家数据不存在";
                return result;
            }
            
            var nextRank = GetNextRank();
            if (nextRank == null)
            {
                result.FailReason = "已达到最高官爵";
                return result;
            }
            
            // 检查功德点数
            if (player.Merit < nextRank.RequiredMeritPoints)
            {
                result.MissingMeritPoints = (int)(nextRank.RequiredMeritPoints - player.Merit);
            }
            
            // 检查身价
            long currentNetworth = player.NetWorth;
            if (currentNetworth < nextRank.RequiredNetworth)
            {
                result.MissingNetworth = (int)(nextRank.RequiredNetworth - currentNetworth);
            }
            
            // 检查所需物品
            var requiredItems = nextRank.GetRequiredItemsDict();
            foreach (var requiredItem in requiredItems)
            {
                var itemConfig = ConfigSystem.ConfigManager.Instance.GetItemConfigByName(requiredItem.Key);
                if (itemConfig != null)
                {
                    int playerAmount = ItemSystem.ItemManager.Instance.GetItemQuantity(itemConfig.ID);
                    if (playerAmount < requiredItem.Value)
                    {
                        result.MissingItems.Add($"{requiredItem.Key}: 需要{requiredItem.Value}个，拥有{playerAmount}个");
                    }
                }
            }
            
            // 判断是否可以升级
            result.CanUpgrade = result.MissingMeritPoints <= 0 && 
                               result.MissingNetworth <= 0 &&
                               result.MissingItems.Count == 0;
            
            if (!result.CanUpgrade)
            {
                var reasons = new List<string>();
                if (result.MissingMeritPoints > 0)
                    reasons.Add($"功德不足{result.MissingMeritPoints}点");
                if (result.MissingNetworth > 0)
                    reasons.Add($"身价不足{result.MissingNetworth}");
                if (result.MissingItems.Count > 0)
                    reasons.AddRange(result.MissingItems);
                
                result.FailReason = string.Join("；", reasons);
            }
            
            return result;
        }
        
        /// <summary>
        /// 尝试升级官爵
        /// </summary>
        public RankUpgradeResult TryUpgradeRank()
        {
            var result = new RankUpgradeResult();
            var player = DigManager.Instance?.Player;
            
            if (player == null)
            {
                result.Message = "玩家数据不存在";
                return result;
            }
            
            // 检查升级条件
            var requirementCheck = CheckUpgradeRequirements();
            if (!requirementCheck.CanUpgrade)
            {
                result.Message = $"升级条件不满足：{requirementCheck.FailReason}";
                return result;
            }
            
            var nextRank = GetNextRank();
            if (nextRank == null)
            {
                result.Message = "已达到最高官爵";
                return result;
            }
            
            // 消耗资源
            try
            {
                // 消耗功德点数
                player.Merit -= nextRank.RequiredMeritPoints;
                
                // 消耗所需物品
                var requiredItems = nextRank.GetRequiredItemsDict();
                foreach (var requiredItem in requiredItems)
                {
                    var itemConfig = ConfigSystem.ConfigManager.Instance.GetItemConfigByName(requiredItem.Key);
                    if (itemConfig != null)
                    {
                        ItemSystem.ItemManager.Instance.RemoveItem(itemConfig.ID, requiredItem.Value, false);
                    }
                }
                
                // 升级官爵
                int oldRank = player.CurrentRankID;
                player.CurrentRankID = nextRank.ID;
                
                // 🔧 新增：更新解锁地块
                UpdateUnlockedLands();
                
                // 奖励锄头图纸
                bool blueprintGiven = false;
                if (!string.IsNullOrEmpty(nextRank.PickaxeReward))
                {
                    // 解析格式：PickaxeBlueprint:X
                    var parts = nextRank.PickaxeReward.Split(':');
                    if (parts.Length == 2 && int.TryParse(parts[1], out int amount))
                    {
                        // 锄头图纸的ID是20
                        ItemSystem.ItemManager.Instance.AddItem(20, amount, false);
                        blueprintGiven = true;
                        DebugLog($"[RankManager] 奖励锄头图纸: {amount}个");
                    }
                    else
                    {
                        Debug.LogWarning($"[RankManager] 锄头图纸奖励格式错误: {nextRank.PickaxeReward}");
                    }
                }
                
                // 设置结果
                result.Success = true;
                result.Message = $"恭喜！成功升级为{nextRank.DisplayName}" + 
                    (blueprintGiven ? $"\n获得奖励：{nextRank.PickaxeReward}" : "");
                result.NewRank = nextRank;
                result.PickaxeReward = nextRank.PickaxeReward;
                result.UnlockedLands = nextRank.GetUnlockedLandsList();
                
                DebugLog($"[RankManager] 官爵升级成功: {GetRankConfig(oldRank)?.DisplayName} → {nextRank.DisplayName}");
                
                // 触发事件
                OnRankChanged?.Invoke(oldRank, nextRank.ID);
                OnRankUpgraded?.Invoke(result);
                
                // 保存数据
                DigManager.Instance.SavePlayerData();
                
            }
            catch (System.Exception e)
            {
                result.Message = $"升级过程中出现错误：{e.Message}";
                Debug.LogError($"[RankManager] 升级失败: {e.Message}");
            }
            
            return result;
        }
        
        /// <summary>
        /// 检查地块是否已解锁（基于PlayerData中的解锁列表）
        /// </summary>
        public bool IsLandUnlocked(string landId)
        {
            var player = DigManager.Instance?.Player;
            if (player == null) return false;
            
            if (player.UnlockedLandIDs == null)
                return false;
            
            return player.UnlockedLandIDs.Contains(landId);
        }
        
        /// <summary>
        /// 获取所有官爵配置（用于UI显示）
        /// </summary>
        public List<RankConfig> GetAllRanks()
        {
            return _rankConfigs.Values.OrderBy(r => r.ID).ToList();
        }
        
        /// <summary>
        /// 从配置表解析并获取指定官爵的解锁地块列表（静态工具方法）
        /// </summary>
        public static List<string> GetUnlockedLandsFromConfig(int rankId)
        {
            var result = new List<string>();
            
            if (ConfigSystem.ConfigManager.Instance == null)
            {
                Debug.LogError("[RankManager] ConfigManager.Instance为空，无法读取地块配置");
                return result;
            }
            
            var rankConfig = ConfigSystem.ConfigManager.Instance.GetRankConfig(rankId);
            
            if (rankConfig != null && !string.IsNullOrEmpty(rankConfig.UnlockedLands))
            {
                var landIds = rankConfig.UnlockedLands.Split(';');
                foreach (var landId in landIds)
                {
                    var trimmedId = landId.Trim();
                    if (!string.IsNullOrEmpty(trimmedId))
                    {
                        result.Add(trimmedId);
                    }
                }
            }
            
            return result;
        }
        
        /// <summary>
        /// 调试日志
        /// </summary>
        void DebugLog(string message)
        {
            if (enableDebugLogs)
            {
                Debug.Log(message);
            }
        }
        
        // 旧的GetPlayerNetworth方法已移除，现在直接使用player.NetWorth属性
        
        /// <summary>
        /// 更新玩家解锁的地块（基于当前官爵）
        /// </summary>
        public void UpdateUnlockedLands()
        {
            var player = DigManager.Instance?.Player;
            if (player == null)
            {
                Debug.LogError("[RankManager] 玩家数据为空，无法更新解锁地块");
                return;
            }
            
            Debug.Log($"[RankManager] 开始更新解锁地块，玩家官爵ID: {player.CurrentRankID}");
            
            // 确保UnlockedLandIDs已初始化
            if (player.UnlockedLandIDs == null)
                player.UnlockedLandIDs = new List<string>();
            
            // 获取当前及以下所有官爵解锁的地块
            var allUnlockedLands = new HashSet<string>(player.UnlockedLandIDs);
            int processedRanks = 0;
            
            for (int rankId = 1; rankId <= player.CurrentRankID; rankId++)
            {
                var rankConfig = GetRankConfig(rankId);
                if (rankConfig != null)
                {
                    Debug.Log($"[RankManager] 处理官爵ID={rankId}, 名称={rankConfig.DisplayName}");
                    var rankUnlockedLands = ParseUnlockedLands(rankConfig.UnlockedLands);
                    Debug.Log($"[RankManager] 该官爵解锁地块: [{string.Join(", ", rankUnlockedLands)}]");
                    
                    foreach (var landId in rankUnlockedLands)
                    {
                        allUnlockedLands.Add(landId);
                    }
                    processedRanks++;
                }
                else
                {
                    Debug.LogError($"[RankManager] 找不到官爵配置: ID={rankId}");
                }
            }
            
            player.UnlockedLandIDs = new List<string>(allUnlockedLands);
            
            Debug.Log($"[RankManager] 更新解锁地块完成: 处理了{processedRanks}个官爵, 最终解锁{player.UnlockedLandIDs.Count}个地块");
            Debug.Log($"[RankManager] 最终解锁地块列表: [{string.Join(", ", player.UnlockedLandIDs)}]");
        }
        
        /// <summary>
        /// 解析解锁地块字符串为地块ID列表
        /// </summary>
        private List<string> ParseUnlockedLands(string unlockedLandsStr)
        {
            var result = new List<string>();
            
            if (string.IsNullOrEmpty(unlockedLandsStr))
                return result;
            
            // 按分号分割地块ID
            var landIds = unlockedLandsStr.Split(';');
            foreach (var landId in landIds)
            {
                var trimmedId = landId.Trim();
                if (!string.IsNullOrEmpty(trimmedId))
                {
                    result.Add(trimmedId);
                }
            }
            
            return result;
        }
        
        
        /// <summary>
        /// 检查是否可以领取今日俸禄（移除每日限制，总是可以领取）
        /// </summary>
        public bool CanClaimDailySalary()
        {
            var player = DigManager.Instance?.Player;
            if (player == null) return false;
            
            // 🔧 修复：移除每日限制，总是可以领取俸禄
            return true;
        }
        
        /// <summary>
        /// 领取今日俸禄（移除今日已领取限制，直接发放）
        /// </summary>
        public bool ClaimDailySalary()
        {
            var player = DigManager.Instance?.Player;
            if (player == null) return false;
            
            // 🔧 修复：移除今日已领取检查，直接发放俸禄
            // if (!CanClaimDailySalary()) return false;
            
            var currentRank = GetCurrentRank();
            if (currentRank == null) return false;
            
            var salaries = currentRank.GetDailySalaryDict();
            
            foreach (var salary in salaries)
            {
                if (salary.Key == "金币")
                {
                    player.Gold += salary.Value;
                }
                else if (salary.Key == "元宝")
                {
                    player.Ingots += salary.Value;
                }
                else
                {
                    // 其他物品通过ItemManager添加
                    var itemConfig = ConfigSystem.ConfigManager.Instance.GetItemConfigByName(salary.Key);
                    if (itemConfig != null)
                    {
                        ItemSystem.ItemManager.Instance.AddItem(itemConfig.ID, salary.Value, false);
                    }
                }
            }
            
            // 更新领取日期
            player.LastSalaryClaimDate = System.DateTime.Now.ToString("yyyy-MM-dd");
            
            // 保存数据
            DigManager.Instance.SavePlayerData();
            
            DebugLog($"[RankManager] 领取俸禄成功: {currentRank.DisplayName}");
            return true;
        }
        
        /// <summary>
        /// 获取官爵进度百分比（用于UI显示）
        /// </summary>
        public float GetRankProgress()
        {
            var player = DigManager.Instance?.Player;
            if (player == null) return 0f;
            
            var currentRank = GetCurrentRank();
            var nextRank = GetNextRank();
            
            if (currentRank == null) return 0f;
            if (nextRank == null) return 1f; // 已达最高等级
            
            // 基于功德点数计算进度
            long currentPoints = player.Merit;
            int currentRequired = currentRank.RequiredMeritPoints;
            int nextRequired = nextRank.RequiredMeritPoints;
            
            if (nextRequired <= currentRequired) return 1f;
            
            float progress = (float)(currentPoints - currentRequired) / (nextRequired - currentRequired);
            return Mathf.Clamp01(progress);
        }
    }
}
