using System;
using UnityEngine;

namespace GuildSystem
{
    /// <summary>
    /// 公会建设任务数据
    /// </summary>
    [Serializable]
    public class GuildConstructionTask
    {
        public int ID;
        public string TaskName;           // 任务名称
        public string TaskType;           // 类型：Donate=捐献, Task=任务
        public string CostType;           // 消耗类型：Gold, LandDeed, Ingot, DigCount等
        public int CostAmount;            // 消耗数量
        public int GuildExpGain;          // 公会经验收益
        public int ContributionGain;      // 个人贡献收益
        public int GuildCoinGain;         // 公会币收益
        public int ActivityGain;          // 活跃度收益
        public string Description;        // 描述
        public string IconPath;           // 图标路径
    }
    
    /// <summary>
    /// 玩家任务进度
    /// </summary>
    [Serializable]
    public class PlayerTaskProgress
    {
        public string playerID;
        public int taskID;
        public int currentProgress;       // 当前进度
        public int targetProgress;        // 目标进度
        public long lastUpdateTime;       // 最后更新时间
        public bool isCompleted;          // 是否已完成
        public bool isRewardClaimed;      // 是否已领取奖励
    }
    
    /// <summary>
    /// 公会商店物品
    /// </summary>
    [Serializable]
    public class GuildShopItem
    {
        public int ID;
        public string ItemName;
        public int ItemID;                // 对应Item.csv的ID
        public string ItemType;           // Item类型
        public int CostContribution;      // 贡献消耗
        public int Stock;                 // 库存（-1=无限）
        public int CurrentStock;          // 当前库存
        public string RefreshType;        // 刷新类型：Daily=每日, Weekly=每周, Never=不刷新
        public string IconPath;
        public string Description;
        public long lastRefreshTime;      // 最后刷新时间
    }
    
    /// <summary>
    /// 玩家购买记录
    /// </summary>
    [Serializable]
    public class PlayerShopPurchase
    {
        public string playerID;
        public int shopItemID;
        public int quantity;
        public long purchaseTime;
    }
    
    /// <summary>
    /// 活跃度奖励配置
    /// </summary>
    [Serializable]
    public class GuildActivityReward
    {
        public int ID;
        public int ActivityRequired;      // 需要的活跃度
        public string RewardType;         // 奖励类型：Gold, Item, LandDeed
        public int RewardItemID;          // 物品ID（如果是Item）
        public int RewardAmount;          // 奖励数量
        public string Description;
    }
    
    /// <summary>
    /// 玩家每日活跃数据
    /// </summary>
    [Serializable]
    public class PlayerDailyActivity
    {
        public string playerID;
        public string guildID;
        public int todayActivity;         // 今日活跃度
        public long lastResetTime;        // 最后重置时间（每日0点）
        
        // 已领取的奖励ID列表
        public string claimedRewardsJson; // JSON数组："[1,2,3]"
        
        public PlayerDailyActivity()
        {
            lastResetTime = System.DateTime.Now.Date.ToBinary();
            claimedRewardsJson = "[]";
        }
        
        // 解析已领取的奖励
        public int[] GetClaimedRewards()
        {
            if (string.IsNullOrEmpty(claimedRewardsJson) || claimedRewardsJson == "[]")
                return new int[0];
            
            // 简化解析
            string cleaned = claimedRewardsJson.Replace("[", "").Replace("]", "");
            if (string.IsNullOrEmpty(cleaned))
                return new int[0];
            
            var parts = cleaned.Split(',');
            var result = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                int.TryParse(parts[i], out result[i]);
            }
            return result;
        }
        
        // 添加已领取的奖励
        public void AddClaimedReward(int rewardID)
        {
            var claimed = new System.Collections.Generic.List<int>(GetClaimedRewards());
            if (!claimed.Contains(rewardID))
            {
                claimed.Add(rewardID);
                claimedRewardsJson = "[" + string.Join(",", claimed) + "]";
            }
        }
    }
}

