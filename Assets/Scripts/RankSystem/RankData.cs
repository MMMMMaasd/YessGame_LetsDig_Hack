using System.Collections.Generic;
using UnityEngine;

namespace RankSystem
{
    /// <summary>
    /// 官爵配置数据（从CSV加载）
    /// </summary>
    [System.Serializable]
    public class RankConfig
    {
        public int ID;                          // 官爵ID
        public string Name;                     // 英文名称
        public string DisplayName;              // 显示名称（中文）
        public string Description;              // 描述
        public int RequiredMeritPoints;         // 需要的功德点数（功德簿提供）
        public string RequiredItems;            // 需要的其他物品（格式：物品名:数量;物品名:数量）
        public int RequiredNetworth;            // 需要的身价
        public string UnlockedLands;            // 解锁的地块ID（格式：Land_1_1_HYTK;Land_1_2_HYTK）
        public string DailySalary;              // 每日俸禄（格式：金币:50;淬灵髓液:1）
        public string PickaxeReward;            // 升级奖励的锄头图纸
        public string IconPath;                 // 官爵图标路径
        public string BackgroundColor;          // 背景颜色（十六进制）
        
        /// <summary>
        /// 解析需要的物品
        /// </summary>
        public Dictionary<string, int> GetRequiredItemsDict()
        {
            var result = new Dictionary<string, int>();
            
            if (string.IsNullOrEmpty(RequiredItems))
                return result;
                
            var items = RequiredItems.Split(';');
            foreach (var item in items)
            {
                var parts = item.Split(':');
                if (parts.Length == 2 && int.TryParse(parts[1], out int amount))
                {
                    result[parts[0]] = amount;
                }
            }
            
            return result;
        }
        
        /// <summary>
        /// 解锁的地块ID列表
        /// </summary>
        public List<string> GetUnlockedLandsList()
        {
            var result = new List<string>();
            
            if (string.IsNullOrEmpty(UnlockedLands))
                return result;
                
            var lands = UnlockedLands.Split(';');
            foreach (var land in lands)
            {
                if (!string.IsNullOrEmpty(land.Trim()))
                {
                    result.Add(land.Trim());
                }
            }
            
            return result;
        }
        
        /// <summary>
        /// 解析每日俸禄
        /// </summary>
        public Dictionary<string, int> GetDailySalaryDict()
        {
            var result = new Dictionary<string, int>();
            
            if (string.IsNullOrEmpty(DailySalary))
                return result;
                
            var salaries = DailySalary.Split(';');
            foreach (var salary in salaries)
            {
                var parts = salary.Split(':');
                if (parts.Length == 2 && int.TryParse(parts[1], out int amount))
                {
                    result[parts[0]] = amount;
                }
            }
            
            return result;
        }
        
        /// <summary>
        /// 解析锄头图纸奖励
        /// </summary>
        public Dictionary<string, int> GetPickaxeRewardDict()
        {
            var result = new Dictionary<string, int>();
            
            if (string.IsNullOrEmpty(PickaxeReward))
                return result;
                
            var rewards = PickaxeReward.Split(';');
            foreach (var reward in rewards)
            {
                var parts = reward.Split(':');
                if (parts.Length == 2 && int.TryParse(parts[1], out int amount))
                {
                    result[parts[0]] = amount;
                }
            }
            
            return result;
        }
        
        /// <summary>
        /// 获取背景颜色
        /// </summary>
        public Color GetBackgroundColor()
        {
            if (ColorUtility.TryParseHtmlString(BackgroundColor, out Color color))
            {
                return color;
            }
            return Color.white; // 默认白色
        }
    }
    
    /// <summary>
    /// 玩家官爵进度数据
    /// </summary>
    [System.Serializable]
    public class PlayerRankData
    {
        public int CurrentRankID = 1;           // 当前官爵ID（默认从布衣开始）
        public int MeritPoints = 0;             // 当前功德点数
        public bool CanUpgrade = false;         // 是否可以升级（缓存标志）
        
        public PlayerRankData()
        {
            CurrentRankID = 1;  // 默认从布衣开始
            MeritPoints = 0;
        }
    }
    
    /// <summary>
    /// 官爵升级结果
    /// </summary>
    public class RankUpgradeResult
    {
        public bool Success;                    // 是否成功
        public string Message;                  // 结果消息
        public RankConfig NewRank;              // 新的官爵等级
        public string PickaxeReward;            // 奖励的锄头图纸
        public List<string> UnlockedLands;      // 新解锁的地块
    }
    
    /// <summary>
    /// 升级条件检查结果
    /// </summary>
    public class UpgradeRequirementCheck
    {
        public bool CanUpgrade = false;         // 是否可以升级
        public string FailReason = "";          // 失败原因
        public List<string> MissingItems = new List<string>();  // 缺少的物品
        public int MissingMeritPoints = 0;      // 缺少的功德点数
        public int MissingNetworth = 0;         // 缺少的身价
    }
}
