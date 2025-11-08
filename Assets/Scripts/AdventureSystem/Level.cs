using System.Collections.Generic;
using UnityEngine;
using ConfigSystem;

namespace AdventureSystem
{
    /// <summary>
    /// 关卡数据类
    /// </summary>
    [System.Serializable]
    public class Level
    {
        [Header("基础信息")]
        public int ID;                          // 关卡ID
        public int ChapterNumber;               // 章节号
        public int LevelNumber;                 // 关卡序号（章节内）
        
        [Header("敌人信息")]
        public string EnemyName;                // 敌人名称
        public string EnemyDescription;         // 敌人描述
        public string EnemyIllustrationPath;    // 敌人插画路径（Addressable）
        public int EnemyNetWorth;               // 敌人总身价
        
        [Header("战利品")]
        public List<string> CarriedTreasures;   // 敌人携带的宝物ID列表
        public List<int> CarriedTreasureLevels; // 敌人携带宝物的等级列表
        
        [Header("奖励系统")]
        public List<string> RewardList;         // 奖励列表（金币;淬灵髓液;炫灵魂珠碎片）
        public List<string> RewardRanges;       // 奖励数量区间（500-1500;1-2;3-5）
        
        [Header("解锁条件")]
        public string UnlockRequirement;        // 解锁条件（前置关卡）
        public string ChapterName;              // 章节名称
        
        /// <summary>
        /// 获取关卡显示名称
        /// </summary>
        public string GetDisplayName()
        {
            return $"{ChapterNumber}-{LevelNumber}";
        }
        
        /// <summary>
        /// 检查关卡是否已解锁
        /// </summary>
        public bool IsUnlocked(AdventureManager adventureManager)
        {
            if (string.IsNullOrEmpty(UnlockRequirement))
                return true; // 没有解锁条件，默认解锁
                
            // 检查前置关卡是否完成
            return adventureManager.IsLevelCompleted(UnlockRequirement);
        }
        
        /// <summary>
        /// 获取敌人插画精灵（通过Addressables）
        /// </summary>
        public void LoadEnemyIllustration(System.Action<Sprite> onComplete)
        {
            if (string.IsNullOrEmpty(EnemyIllustrationPath))
            {
                onComplete?.Invoke(null);
                return;
            }
            
            // 使用Addressables加载敌人插画
            // 从路径中提取Key (Enemies/grain_profiteer -> grain_profiteer)
            string addressableKey = EnemyIllustrationPath.Contains("/") ? 
                EnemyIllustrationPath.Split('/')[1] : EnemyIllustrationPath;
                
            Debug.Log($"[Level] 加载敌人插画: {EnemyIllustrationPath} -> Key: {addressableKey}");
            
            UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(addressableKey).Completed += (handle) =>
            {
                if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                {
                    Debug.Log($"[Level] 敌人插画加载成功: {addressableKey}");
                    onComplete?.Invoke(handle.Result);
                }
                else
                {
                    Debug.LogError($"[Level] 无法加载敌人插画: {addressableKey} (原路径: {EnemyIllustrationPath})");
                    onComplete?.Invoke(null);
                }
            };
        }
        
        /// <summary>
        /// 获取携带宝物的实际宝物对象列表
        /// </summary>
        public List<TreasureConfig> GetCarriedTreasureConfigs()
        {
            var treasures = new List<TreasureConfig>();
            
            if (CarriedTreasures == null || ConfigSystem.ConfigManager.Instance == null)
                return treasures;
                
            foreach (string treasureID in CarriedTreasures)
            {
                var treasureConfig = ConfigSystem.ConfigManager.Instance.GetTreasureConfigByName(treasureID);
                if (treasureConfig != null)
                {
                    treasures.Add(treasureConfig);
                }
                else
                {
                    Debug.LogWarning($"[Level] 找不到宝物配置: {treasureID}");
                }
            }
            
            return treasures;
        }
        
        /// <summary>
        /// 获取携带宝物的实例列表（包含等级信息）
        /// </summary>
        public List<TreasureInstance> GetCarriedTreasureInstances()
        {
            var treasureInstances = new List<TreasureInstance>();
            
            if (CarriedTreasures == null || CarriedTreasureLevels == null || 
                ConfigSystem.ConfigManager.Instance == null)
                return treasureInstances;
                
            for (int i = 0; i < CarriedTreasures.Count && i < CarriedTreasureLevels.Count; i++)
            {
                string treasureID = CarriedTreasures[i];
                int treasureLevel = CarriedTreasureLevels[i];
                
                var treasureConfig = ConfigSystem.ConfigManager.Instance.GetTreasureConfigByName(treasureID);
                if (treasureConfig != null)
                {
                    // 通过TreasureAdapter获取Treasure实例
                    var treasure = TreasureAdapter.GetTreasureByID(treasureID);
                    if (treasure != null)
                    {
                        var treasureInstance = new TreasureInstance
                        {
                            TreasureID = treasureID, // 🔧 修复：使用TreasureID而不是Template
                            Level = treasureLevel,
                            Exp = 0 // 敌人宝物经验为0
                        };
                        treasureInstances.Add(treasureInstance);
                    }
                }
                else
                {
                    Debug.LogWarning($"[Level] 找不到宝物配置: {treasureID}");
                }
            }
            
            return treasureInstances;
        }
        
        /// <summary>
        /// 计算敌人实际战斗力（基于携带宝物和等级）
        /// </summary>
        public int CalculateEnemyPower()
        {
            int totalPower = 0;
            var treasureInstances = GetCarriedTreasureInstances();
            
            foreach (var treasureInstance in treasureInstances)
            {
                // 使用宝物实例的实际价值作为战斗力
                totalPower += treasureInstance.GetActualValue();
            }
            
            return totalPower;
        }
        
        /// <summary>
        /// 获取奖励信息（用于显示）
        /// </summary>
        [System.Serializable]
        public class RewardInfo
        {
            public string rewardName;      // 奖励名称（金币、淬灵髓液等）
            public string iconPath;        // 图标路径
            public string range;           // 数量区间（如"500-1500"）
            public bool isGold;            // 是否是金币
        }
        
        /// <summary>
        /// 获取奖励信息列表（用于UI显示）
        /// </summary>
        public List<RewardInfo> GetRewardInfos()
        {
            var rewardInfos = new List<RewardInfo>();
            
            if (RewardList == null || RewardRanges == null)
                return rewardInfos;
            
            for (int i = 0; i < RewardList.Count && i < RewardRanges.Count; i++)
            {
                string rewardName = RewardList[i];
                string range = RewardRanges[i];
                
                var rewardInfo = new RewardInfo
                {
                    rewardName = rewardName,
                    range = range,
                    isGold = rewardName == "金币"
                };
                
                // 设置图标路径
                if (rewardInfo.isGold)
                {
                    rewardInfo.iconPath = "gold_icon"; // 金币图标Key名称
                }
                else
                {
                    // 从ItemConfig获取图标路径
                    var itemConfig = ConfigSystem.ConfigManager.Instance?.GetItemConfigByName(rewardName);
                    rewardInfo.iconPath = itemConfig?.IconPath ?? "unknown"; // fallback也只使用Key名称
                }
                
                rewardInfos.Add(rewardInfo);
            }
            
            return rewardInfos;
        }
        
        /// <summary>
        /// 生成实际奖励（随机数量）
        /// </summary>
        public List<(string rewardName, int amount)> GenerateActualRewards()
        {
            var actualRewards = new List<(string, int)>();
            
            if (RewardList == null || RewardRanges == null)
            {
                Debug.LogWarning("[Level] 奖励列表或区间为空");
                return actualRewards;
            }
            
            Debug.Log($"[Level] 生成奖励 - 共{RewardList.Count}种奖励类型");
            
            // 随机选择获得1到全部类型的奖励
            int totalTypes = Mathf.Min(RewardList.Count, RewardRanges.Count);
            int rewardTypesCount = UnityEngine.Random.Range(1, totalTypes + 1);
            
            // 随机选择要获得的奖励类型
            var selectedIndices = new List<int>();
            for (int i = 0; i < totalTypes; i++)
            {
                selectedIndices.Add(i);
            }
            
            // 打乱列表并取前rewardTypesCount个
            for (int i = 0; i < selectedIndices.Count; i++)
            {
                int randomIndex = UnityEngine.Random.Range(i, selectedIndices.Count);
                (selectedIndices[i], selectedIndices[randomIndex]) = (selectedIndices[randomIndex], selectedIndices[i]);
            }
            
            selectedIndices = selectedIndices.GetRange(0, rewardTypesCount);
            Debug.Log($"[Level] 随机选择了{rewardTypesCount}种奖励类型（共{totalTypes}种可选）");
            
            // 为选中的奖励类型生成数量
            foreach (int i in selectedIndices)
            {
                string rewardName = RewardList[i];
                string range = RewardRanges[i];
                
                // 解析区间（如"500-1500"）
                if (range.Contains("-"))
                {
                    var parts = range.Split('-');
                    if (parts.Length == 2 && 
                        int.TryParse(parts[0], out int min) && 
                        int.TryParse(parts[1], out int max))
                    {
                        int amount = UnityEngine.Random.Range(min, max + 1);
                        actualRewards.Add((rewardName, amount));
                        Debug.Log($"[Level] 奖励生成: {rewardName} x{amount} (区间: {min}-{max})");
                    }
                    else
                    {
                        Debug.LogWarning($"[Level] 无法解析奖励区间: {range}");
                    }
                }
                else if (int.TryParse(range, out int fixedAmount))
                {
                    // 固定数量
                    actualRewards.Add((rewardName, fixedAmount));
                    Debug.Log($"[Level] 奖励生成: {rewardName} x{fixedAmount} (固定数量)");
                }
                else
                {
                    Debug.LogWarning($"[Level] 无法解析奖励数量: {range}");
                }
            }
            
            Debug.Log($"[Level] 最终生成{actualRewards.Count}种奖励");
            return actualRewards;
        }
    }
}
