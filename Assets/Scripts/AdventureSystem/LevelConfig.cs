using System.Collections.Generic;
using UnityEngine;

namespace AdventureSystem
{
    /// <summary>
    /// 关卡配置类 - 从CSV加载的原始数据
    /// </summary>
    [System.Serializable]
    public class LevelConfig
    {
        public int ID;
        public int ChapterNumber;
        public int LevelNumber;
        public string EnemyName;
        public string EnemyDescription;
        public string EnemyIllustrationPath;
        public int EnemyNetWorth;
        public string CarriedTreasures;         // CSV中的字符串，用分号分隔
        public string CarriedTreasureLevels;    // CSV中的字符串，用分号分隔，对应宝物等级
        public string RewardList;               // 奖励列表，用分号分隔（金币;淬灵髓液;炫灵魂珠碎片）
        public string RewardRanges;             // 奖励数量区间，用分号分隔（500-1500;1-2;3-5）
        public string UnlockRequirement;
        public string ChapterName;
        
        /// <summary>
        /// 转换为运行时Level对象
        /// </summary>
        public Level ToLevel()
        {
            var level = new Level
            {
                ID = this.ID,
                ChapterNumber = this.ChapterNumber,
                LevelNumber = this.LevelNumber,
                EnemyName = this.EnemyName,
                EnemyDescription = this.EnemyDescription,
                EnemyIllustrationPath = this.EnemyIllustrationPath,
                EnemyNetWorth = this.EnemyNetWorth,
                UnlockRequirement = this.UnlockRequirement,
                ChapterName = this.ChapterName,
                CarriedTreasures = new List<string>(),
                CarriedTreasureLevels = new List<int>(),
                RewardList = new List<string>(),
                RewardRanges = new List<string>()
            };
            
            // 解析携带宝物字符串
            if (!string.IsNullOrEmpty(CarriedTreasures))
            {
                var treasureIds = CarriedTreasures.Split(';');
                foreach (var treasureId in treasureIds)
                {
                    if (!string.IsNullOrEmpty(treasureId.Trim()))
                    {
                        level.CarriedTreasures.Add(treasureId.Trim());
                    }
                }
            }
            
            // 解析宝物等级字符串
            if (!string.IsNullOrEmpty(CarriedTreasureLevels))
            {
                var levelStrings = CarriedTreasureLevels.Split(';');
                foreach (var levelStr in levelStrings)
                {
                    if (!string.IsNullOrEmpty(levelStr.Trim()) && int.TryParse(levelStr.Trim(), out int treasureLevel))
                    {
                        level.CarriedTreasureLevels.Add(treasureLevel);
                    }
                }
            }
            
            // 解析奖励列表字符串
            if (!string.IsNullOrEmpty(RewardList))
            {
                var rewardIds = RewardList.Split(';');
                foreach (var rewardId in rewardIds)
                {
                    if (!string.IsNullOrEmpty(rewardId.Trim()))
                    {
                        level.RewardList.Add(rewardId.Trim());
                    }
                }
            }
            
            // 解析奖励区间字符串
            if (!string.IsNullOrEmpty(RewardRanges))
            {
                var rangeStrings = RewardRanges.Split(';');
                foreach (var rangeStr in rangeStrings)
                {
                    if (!string.IsNullOrEmpty(rangeStr.Trim()))
                    {
                        level.RewardRanges.Add(rangeStr.Trim());
                    }
                }
            }
            
            return level;
        }
    }
}
