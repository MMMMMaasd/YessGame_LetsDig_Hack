using System;
using System.Collections.Generic;

namespace GuildSystem
{
    /// <summary>
    /// 砍价商人数据
    /// </summary>
    [Serializable]
    public class GuildBargainData
    {
        public string bargainID;              // 砍价活动ID（唯一标识）
        public string guildID;                // 所属公会ID
        public long startTime;                // 开始时间（Unix时间戳）
        public long endTime;                  // 结束时间（Unix时间戳）
        
        // 商品信息
        public List<BargainItemData> items = new List<BargainItemData>();
        
        // 价格信息
        public int originalPrice;             // 原价（元宝）
        public int currentPrice;              // 当前价格（元宝）
        public int minPrice;                  // 最低价格（元宝）
        
        // 砍价信息
        public List<BargainRecord> bargainRecords = new List<BargainRecord>();
        public int maxBargainCount;           // 最大砍价人数
        
        // 购买状态
        public bool isPurchased = false;      // 是否已购买
        public string purchaserPlayerID = ""; // 购买者ID
        public long purchaseTime = 0;         // 购买时间
        
        /// <summary>
        /// 获取总砍价金额
        /// </summary>
        public int GetTotalBargainAmount()
        {
            return originalPrice - currentPrice;
        }
        
        /// <summary>
        /// 获取折扣百分比
        /// </summary>
        public float GetDiscountPercent()
        {
            if (originalPrice <= 0) return 0;
            return ((float)GetTotalBargainAmount() / originalPrice) * 100f;
        }
        
        /// <summary>
        /// 检查玩家是否已砍价
        /// </summary>
        public bool HasPlayerBargained(string playerID)
        {
            return bargainRecords.Exists(r => r.playerID == playerID);
        }
        
        /// <summary>
        /// 是否可以继续砍价（不检查购买状态，因为购买是个人行为）
        /// </summary>
        public bool CanBargain()
        {
            return bargainRecords.Count < maxBargainCount && 
                   currentPrice > minPrice &&
                   DateTimeOffset.UtcNow.ToUnixTimeSeconds() < endTime;
        }
        
        /// <summary>
        /// 是否已过期
        /// </summary>
        public bool IsExpired()
        {
            return DateTimeOffset.UtcNow.ToUnixTimeSeconds() > endTime;
        }
        
        /// <summary>
        /// 活动是否激活（未过期即可，购买是个人行为）
        /// </summary>
        public bool IsActive()
        {
            return !IsExpired();
        }
    }
    
    /// <summary>
    /// 砍价商品数据
    /// </summary>
    [Serializable]
    public class BargainItemData
    {
        public int itemID;      // 物品ID
        public int quantity;    // 数量
    }
    
    /// <summary>
    /// 砍价记录
    /// </summary>
    [Serializable]
    public class BargainRecord
    {
        public string playerID;       // 玩家ID
        public string playerName;     // 玩家名称
        public int bargainAmount;     // 砍价金额（元宝）
        public long timestamp;        // 砍价时间戳
    }
}

