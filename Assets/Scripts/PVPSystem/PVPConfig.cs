using UnityEngine;

namespace PVPSystem
{
    /// <summary>
    /// PVP系统配置
    /// 可通过ScriptableObject方式进行可视化配置
    /// </summary>
    [CreateAssetMenu(fileName = "PVPConfig", menuName = "Game/PVP Config")]
    public class PVPConfig : ScriptableObject
    {
        [Header("积分系统")]
        [Tooltip("新玩家初始积分")]
        public int initialRating = 1000;
        
        [Tooltip("ELO K因子（积分变化幅度，越大波动越剧烈）")]
        [Range(8, 64)]
        public int kFactor = 32;
        
        [Tooltip("最小积分变化值")]
        public int minRatingChange = 1;
        
        [Tooltip("最大积分变化值")]
        public int maxRatingChange = 100;
        
        [Header("排行榜")]
        [Tooltip("最大榜单人数")]
        public int maxRankingSize = 100;
        
        [Tooltip("榜单刷新间隔（秒）")]
        public float rankingRefreshInterval = 60f;
        
        [Header("挑战限制")]
        [Tooltip("每日挑战次数限制（0=无限制）")]
        public int dailyChallengeLimit = 0;
        
        [Tooltip("挑战冷却时间（秒，0=无冷却）")]
        public float challengeCooldown = 0f;
        
        [Tooltip("是否允许挑战排名低于自己的玩家")]
        public bool allowChallengeLowerRank = true;
        
        [Tooltip("排名差距限制（0=无限制）")]
        public int rankDifferenceLimit = 0;
        
        [Header("战斗模拟")]
        [Tooltip("战力差距随机波动范围（百分比）")]
        [Range(0f, 1f)]
        public float battleRandomFactor = 0.2f;
        
        [Tooltip("防守方优势（百分比加成）")]
        [Range(0f, 0.5f)]
        public float defenderAdvantage = 0.1f;
        
        [Header("奖励系统")]
        [Tooltip("胜利奖励金币基础值")]
        public int victoryGoldBase = 100;
        
        [Tooltip("胜利奖励金币系数（积分差 × 系数）")]
        public float victoryGoldMultiplier = 0.1f;
        
        [Tooltip("失败补偿金币")]
        public int defeatGoldCompensation = 10;
        
        [Header("Mock数据")]
        [Tooltip("是否启用Mock数据")]
        public bool useMockData = true;
        
        [Tooltip("Mock玩家数量")]
        [Range(5, 50)]
        public int mockPlayerCount = 10;
        
        [Tooltip("Mock玩家积分范围")]
        public Vector2Int mockRatingRange = new Vector2Int(800, 1500);
        
        [Tooltip("Mock玩家战力范围")]
        public Vector2Int mockPowerRange = new Vector2Int(1000, 5000);
        
        [Header("UI显示")]
        [Tooltip("榜单显示数量")]
        public int displayRankingCount = 50;
        
        [Tooltip("是否显示完整战斗信息")]
        public bool showDetailedBattleInfo = true;
        
        [Tooltip("前N名显示特殊标识")]
        public int topRankHighlightCount = 3;
        
        /// <summary>
        /// 计算积分变化（ELO算法）
        /// </summary>
        public int CalculateRatingChange(int ratingA, int ratingB, bool aWins)
        {
            float expectedScore = 1f / (1f + Mathf.Pow(10f, (ratingB - ratingA) / 400f));
            float actualScore = aWins ? 1f : 0f;
            
            int change = Mathf.RoundToInt(kFactor * (actualScore - expectedScore));
            change = Mathf.Clamp(Mathf.Abs(change), minRatingChange, maxRatingChange);
            
            return change;
        }
        
        /// <summary>
        /// 计算胜利奖励金币
        /// </summary>
        public int CalculateVictoryReward(int playerRating, int opponentRating)
        {
            int ratingDiff = Mathf.Abs(opponentRating - playerRating);
            int reward = victoryGoldBase + Mathf.RoundToInt(ratingDiff * victoryGoldMultiplier);
            return reward;
        }
        
        /// <summary>
        /// 检查是否可以挑战
        /// </summary>
        public bool CanChallenge(int playerRank, int targetRank, int todayChallenges, float timeSinceLastChallenge)
        {
            // 检查每日次数限制
            if (dailyChallengeLimit > 0 && todayChallenges >= dailyChallengeLimit)
            {
                return false;
            }
            
            // 检查冷却时间
            if (challengeCooldown > 0 && timeSinceLastChallenge < challengeCooldown)
            {
                return false;
            }
            
            // 检查排名限制
            if (!allowChallengeLowerRank && targetRank > playerRank)
            {
                return false;
            }
            
            // 检查排名差距限制
            if (rankDifferenceLimit > 0 && Mathf.Abs(targetRank - playerRank) > rankDifferenceLimit)
            {
                return false;
            }
            
            return true;
        }
    }
}

