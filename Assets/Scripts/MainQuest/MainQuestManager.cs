using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace MainQuest
{
    /// <summary>
    /// 主线任务管理器
    /// </summary>
    public class MainQuestManager : MonoBehaviour
    {
        [Header("任务配置")]
        [SerializeField] private List<MainQuestData> allQuests = new List<MainQuestData>();
        [SerializeField] private List<QuestGenerationConfig> generationConfigs = new List<QuestGenerationConfig>();
        
        [Header("自动生成设置")]
        [SerializeField] private int totalQuestsToGenerate = 100;
        [SerializeField] private bool autoGenerateOnStart = false;
        
        [Header("调试工具")]
        [SerializeField] private bool enableDebugLogs = true;
        [SerializeField] private int currentQuestIndex = 0;

        // 单例
        public static MainQuestManager Instance { get; private set; }

        // 事件
        public static event System.Action<MainQuestData> OnQuestCompleted;
        public static event System.Action<MainQuestData> OnQuestUnlocked;
        public static event System.Action<MainQuestData> OnRewardClaimed;
        public static event System.Action<MainQuestData> OnQuestProgressUpdated;

        // 属性
        public List<MainQuestData> AllQuests => allQuests;
        public MainQuestData CurrentQuest => GetCurrentQuest();
        public int CompletedQuestCount => allQuests.Count(q => q.IsCompleted);

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                
                if (autoGenerateOnStart && allQuests.Count == 0)
                {
                    GenerateAllQuests();
                }
                
                InitializeQuests();
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            LoadQuestProgress();
            
            // 在加载存档后再进行最终初始化
            FinalizeInitialization();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SaveQuestProgress();
            }
        }

        /// <summary>
        /// 初始化任务系统
        /// </summary>
        private void InitializeQuests()
        {
            // 确保任务ID正确
            for (int i = 0; i < allQuests.Count; i++)
            {
                if (allQuests[i].questID != i)
                {
                    allQuests[i].questID = i;
                }
            }

            // 解锁第一个任务
            if (allQuests.Count > 0 && !allQuests[0].IsUnlocked)
            {
                UnlockQuest(0);
            }

            LogDebug($"[MainQuestManager] 初始化完成，共 {allQuests.Count} 个任务");
        }

        /// <summary>
        /// 最终初始化（在加载存档后）
        /// </summary>
        private void FinalizeInitialization()
        {
            // 检查是否有任何任务已解锁，如果没有则解锁第一个任务
            bool hasUnlockedQuest = false;
            foreach (var quest in allQuests)
            {
                if (quest.IsUnlocked)
                {
                    hasUnlockedQuest = true;
                    break;
                }
            }

            // 如果没有解锁的任务，解锁第一个任务（首次游戏）
            if (!hasUnlockedQuest && allQuests.Count > 0)
            {
                UnlockQuest(0);
                LogDebug("[MainQuestManager] 首次游戏，解锁第一个任务");
            }

            LogDebug($"[MainQuestManager] 最终初始化完成");
        }

        /// <summary>
        /// 生成所有任务
        /// </summary>
        [ContextMenu("生成所有任务")]
        public void GenerateAllQuests()
        {
            allQuests.Clear();
            
            if (generationConfigs.Count == 0)
            {
                SetupDefaultGenerationConfigs();
            }

            int questId = 0;
            int questsPerType = Mathf.CeilToInt((float)totalQuestsToGenerate / generationConfigs.Count);

            // 按类型生成任务，每种类型的任务目标值递增
            foreach (var config in generationConfigs)
            {
                for (int i = 0; i < questsPerType && questId < totalQuestsToGenerate; i++)
                {
                    var quest = GenerateQuest(config, questId, i + 1); // i+1确保从1开始递增
                    allQuests.Add(quest);
                    questId++;
                }
            }

            LogDebug($"[MainQuestManager] 生成了 {allQuests.Count} 个任务");
            
            // 调试：显示前10个任务的详情
            if (enableDebugLogs)
            {
                LogDebug("=== 任务序列预览 ===");
                for (int i = 0; i < Mathf.Min(10, allQuests.Count); i++)
                {
                    var quest = allQuests[i];
                    LogDebug($"任务{i}: {quest.questName} - {quest.questDescription} (目标:{quest.targetValue})");
                }
                if (allQuests.Count > 10)
                {
                    LogDebug($"... 还有 {allQuests.Count - 10} 个任务");
                }
                LogDebug("==================");
            }
        }

        /// <summary>
        /// 生成单个任务
        /// </summary>
        private MainQuestData GenerateQuest(QuestGenerationConfig config, int questId, int sequenceNumber)
        {
            var quest = new MainQuestData
            {
                questID = questId,
                questType = config.questType,
                questName = string.Format(config.nameTemplate, sequenceNumber),
                targetValue = CalculateTargetValue(config, sequenceNumber),
                requiredQuestID = questId > 0 ? questId - 1 : -1
            };

            // 生成描述
            quest.questDescription = GenerateQuestDescription(quest);

            // 生成奖励
            quest.rewards = GenerateQuestRewards(config, sequenceNumber);

            // 设置功能解锁
            if (questId % 10 == 9) // 每10个任务解锁一个功能
            {
                quest.unlockFeature = true;
                quest.featureName = $"功能{questId / 10 + 1}";
            }

            return quest;
        }

        /// <summary>
        /// 计算目标数值
        /// </summary>
        private int CalculateTargetValue(QuestGenerationConfig config, int sequenceNumber)
        {
            // 对于挖宝任务，前几个任务使用特殊逻辑
            if (config.questType == QuestType.DigTreasures)
            {
                // 前几个任务：1, 1, 1, 2, 3, 5, 8, 13...（类似斐波那契但更缓慢）
                switch (sequenceNumber)
                {
                    case 1: return 1;
                    case 2: return 1;
                    case 3: return 1;
                    case 4: return 2;
                    case 5: return 3;
                    case 6: return 5;
                    default:
                        // 后续使用正常的成长率计算
                        float value = config.baseValue * Mathf.Pow(1.3f, sequenceNumber - 1);
                        return Mathf.Clamp(Mathf.RoundToInt(value), 1, config.maxValue);
                }
            }
            
            // 其他任务类型使用原来的计算方式
            float normalValue = config.baseValue * Mathf.Pow(config.growthRate, sequenceNumber - 1);
            return Mathf.Clamp(Mathf.RoundToInt(normalValue), config.baseValue, config.maxValue);
        }

        /// <summary>
        /// 生成任务描述
        /// </summary>
        private string GenerateQuestDescription(MainQuestData quest)
        {
            string typeDesc = GetQuestTypeDescription(quest.questType);
            return $"完成 {quest.targetValue} 个{typeDesc}";
        }

        /// <summary>
        /// 获取任务类型描述
        /// </summary>
        private string GetQuestTypeDescription(QuestType type)
        {
            switch (type)
            {
                case QuestType.DigTreasures: return "宝物挖掘";
                case QuestType.DigNewTreasures: return "新宝物发现";
                case QuestType.UpgradeTreasures: return "宝物升级";
                case QuestType.ReachTreasureLevel: return "宝物等级达成";
                case QuestType.CollectGold: return "金币收集";
                case QuestType.SpendGold: return "金币消费";
                case QuestType.EquipItems: return "装备穿戴";
                case QuestType.BuyPickaxes: return "锄头购买";
                case QuestType.BuyLands: return "土地购买";
                case QuestType.DigAttempts: return "挖掘尝试";
                case QuestType.WorshipGod: return "拜神祈福";
                case QuestType.CollectPassiveIncome: return "被动收入收集";
                case QuestType.ReachNetWorth: return "净资产达成";
                case QuestType.OwnTreasureCount: return "宝物拥有";
                case QuestType.CompleteLands: return "土地完成";
                case QuestType.ReachLuckValue: return "幸运值达成";
                default: return "特殊任务";
            }
        }

        /// <summary>
        /// 生成任务奖励
        /// </summary>
        private List<QuestReward> GenerateQuestRewards(QuestGenerationConfig config, int sequenceNumber)
        {
            var rewards = new List<QuestReward>();

            foreach (var baseReward in config.baseRewards)
            {
                var reward = new QuestReward
                {
                    rewardType = baseReward.rewardType,
                    amount = Mathf.RoundToInt(baseReward.amount * Mathf.Pow(config.rewardGrowthRate, sequenceNumber - 1)),
                    itemID = baseReward.itemID,
                    description = baseReward.description,
                    rewardIcon = baseReward.rewardIcon,
                    displayText = baseReward.displayText
                };

                rewards.Add(reward);
            }

            return rewards;
        }

        /// <summary>
        /// 设置默认生成配置
        /// </summary>
        private void SetupDefaultGenerationConfigs()
        {
            generationConfigs.Clear();

            // 挖掘宝物任务
            generationConfigs.Add(new QuestGenerationConfig
            {
                questType = QuestType.DigTreasures,
                nameTemplate = "挖宝达人{0}",
                descTemplate = "挖出{0}个宝物",
                baseValue = 1,
                growthRate = 1.0f, // 改为1.0f，让前几个任务目标都是1
                maxValue = 500,
                baseRewards = new List<QuestReward>
                {
                    new QuestReward { rewardType = RewardType.Gold, amount = 1000, displayText = "{0}金币" }
                },
                rewardGrowthRate = 1.2f
            });

            // 收集金币任务
            generationConfigs.Add(new QuestGenerationConfig
            {
                questType = QuestType.CollectGold,
                nameTemplate = "财富积累{0}",
                descTemplate = "收集{0}金币",
                baseValue = 5000,
                growthRate = 1.5f,
                maxValue = 1000000,
                baseRewards = new List<QuestReward>
                {
                    new QuestReward { rewardType = RewardType.DigAttempts, amount = 5, displayText = "{0}次挖掘机会" }
                },
                rewardGrowthRate = 1.1f
            });

            // 宝物升级任务
            generationConfigs.Add(new QuestGenerationConfig
            {
                questType = QuestType.UpgradeTreasures,
                nameTemplate = "宝物强化{0}",
                descTemplate = "升级宝物{0}次",
                baseValue = 3,
                growthRate = 1.4f,
                maxValue = 200,
                baseRewards = new List<QuestReward>
                {
                    new QuestReward { rewardType = RewardType.Gold, amount = 2000, displayText = "{0}金币" }
                },
                rewardGrowthRate = 1.3f
            });

            LogDebug("[MainQuestManager] 设置了默认生成配置");
        }

        /// <summary>
        /// 获取当前任务
        /// </summary>
        public MainQuestData GetCurrentQuest()
        {
            for (int i = 0; i < allQuests.Count; i++)
            {
                if (allQuests[i].IsUnlocked && !allQuests[i].IsCompleted)
                {
                    currentQuestIndex = i;
                    return allQuests[i];
                }
            }
            return null;
        }

        /// <summary>
        /// 解锁任务
        /// </summary>
        public void UnlockQuest(int questId)
        {
            if (questId >= 0 && questId < allQuests.Count)
            {
                var quest = allQuests[questId];
                if (!quest.IsUnlocked)
                {
                    quest.IsUnlocked = true;
                    OnQuestUnlocked?.Invoke(quest);
                    LogDebug($"[MainQuestManager] 任务解锁: {quest.questName}");
                }
            }
        }

        /// <summary>
        /// 更新任务进度
        /// </summary>
        public void UpdateQuestProgress(QuestType questType, int amount = 1)
        {
            bool anyUpdated = false;

            // 找到第一个符合条件的未完成任务（按ID顺序）
            MainQuestData targetQuest = null;
            foreach (var quest in allQuests)
            {
                if (quest.IsUnlocked && !quest.IsCompleted && quest.questType == questType)
                {
                    targetQuest = quest;
                    break; // 只处理第一个找到的任务
                }
            }

            // 只更新找到的目标任务
            if (targetQuest != null)
            {
                int oldProgress = targetQuest.CurrentProgress;
                targetQuest.CurrentProgress += amount;
                
                if (targetQuest.CurrentProgress != oldProgress)
                {
                    anyUpdated = true;
                    OnQuestProgressUpdated?.Invoke(targetQuest);
                    LogDebug($"[MainQuestManager] 任务进度更新: {targetQuest.questName} ({targetQuest.CurrentProgress}/{targetQuest.targetValue})");

                    // 检查是否完成
                    if (targetQuest.CanComplete())
                    {
                        CompleteQuest(targetQuest.questID);
                    }
                }
            }

            if (anyUpdated)
            {
                SaveQuestProgress();
            }
        }

        /// <summary>
        /// 完成任务
        /// </summary>
        public void CompleteQuest(int questId)
        {
            if (questId >= 0 && questId < allQuests.Count)
            {
                var quest = allQuests[questId];
                if (quest.CanComplete())
                {
                    quest.CompleteQuest();
                    OnQuestCompleted?.Invoke(quest);

                    // 解锁下一个任务
                    int nextQuestId = questId + 1;
                    if (nextQuestId < allQuests.Count)
                    {
                        UnlockQuest(nextQuestId);
                    }

                    LogDebug($"[MainQuestManager] 任务完成: {quest.questName}");
                    SaveQuestProgress();
                }
            }
        }

        /// <summary>
        /// 领取奖励
        /// </summary>
        public void ClaimReward(int questId)
        {
            if (questId >= 0 && questId < allQuests.Count)
            {
                var quest = allQuests[questId];
                if (quest.IsCompleted && !quest.RewardClaimed)
                {
                    quest.ClaimRewards();
                    
                    // 实际发放奖励
                    GiveRewards(quest.rewards);
                    
                    OnRewardClaimed?.Invoke(quest);
                    LogDebug($"[MainQuestManager] 奖励已领取: {quest.questName}");
                    SaveQuestProgress();
                }
            }
        }

        /// <summary>
        /// 发放奖励
        /// </summary>
        private void GiveRewards(List<QuestReward> rewards)
        {
            foreach (var reward in rewards)
            {
                switch (reward.rewardType)
                {
                    case RewardType.Gold:
                        if (DigManager.Instance != null)
                        {
                            DigManager.Instance.Player.Gold += reward.amount;
                            LogDebug($"[MainQuestManager] 获得金币: {reward.amount}");
                        }
                        break;
                        
                    case RewardType.DigAttempts:
                        // TODO: 实现挖掘次数奖励
                        LogDebug($"[MainQuestManager] 获得挖掘次数: {reward.amount}");
                        break;
                        
                    // TODO: 实现其他奖励类型
                    default:
                        LogDebug($"[MainQuestManager] 获得奖励: {reward.rewardType} x{reward.amount}");
                        break;
                }
            }
        }

        /// <summary>
        /// 保存任务进度
        /// </summary>
        private void SaveQuestProgress()
        {
            try
            {
                var saveData = new QuestSaveData
                {
                    questProgresses = new List<QuestProgressData>()
                };

                // 保存所有任务的进度数据
                foreach (var quest in allQuests)
                {
                    var progressData = new QuestProgressData
                    {
                        questID = quest.questID,
                        currentProgress = quest.CurrentProgress,
                        isCompleted = quest.IsCompleted,
                        isUnlocked = quest.IsUnlocked,
                        rewardClaimed = quest.RewardClaimed
                    };
                    saveData.questProgresses.Add(progressData);
                }

                // 序列化为JSON并保存到PlayerPrefs
                string jsonData = JsonUtility.ToJson(saveData);
                PlayerPrefs.SetString("MainQuestProgress", jsonData);
                PlayerPrefs.Save();

                LogDebug($"[MainQuestManager] 任务进度已保存: {allQuests.Count} 个任务");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[MainQuestManager] 保存任务进度失败: {e.Message}");
            }
        }

        /// <summary>
        /// 加载任务进度
        /// </summary>
        private void LoadQuestProgress()
        {
            try
            {
                if (!PlayerPrefs.HasKey("MainQuestProgress"))
                {
                    LogDebug("[MainQuestManager] 没有找到任务进度存档，使用默认状态");
                    return;
                }

                string jsonData = PlayerPrefs.GetString("MainQuestProgress");
                if (string.IsNullOrEmpty(jsonData))
                {
                    LogDebug("[MainQuestManager] 任务进度存档为空，使用默认状态");
                    return;
                }

                var saveData = JsonUtility.FromJson<QuestSaveData>(jsonData);
                if (saveData?.questProgresses == null)
                {
                    LogDebug("[MainQuestManager] 任务进度存档格式错误，使用默认状态");
                    return;
                }

                // 恢复任务进度
                foreach (var progressData in saveData.questProgresses)
                {
                    if (progressData.questID >= 0 && progressData.questID < allQuests.Count)
                    {
                        var quest = allQuests[progressData.questID];
                        quest.CurrentProgress = progressData.currentProgress;
                        quest.IsCompleted = progressData.isCompleted;
                        quest.IsUnlocked = progressData.isUnlocked;
                        quest.RewardClaimed = progressData.rewardClaimed;
                    }
                }

                LogDebug($"[MainQuestManager] 任务进度已加载: {saveData.questProgresses.Count} 个任务");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[MainQuestManager] 加载任务进度失败: {e.Message}，使用默认状态");
            }
        }

        /// <summary>
        /// 重置所有任务（调试用）
        /// </summary>
        [ContextMenu("重置所有任务")]
        public void ResetAllQuests()
        {
            foreach (var quest in allQuests)
            {
                quest.ResetQuest();
                quest.IsUnlocked = false;
            }

            // 解锁第一个任务
            if (allQuests.Count > 0)
            {
                UnlockQuest(0);
            }

            // 保存重置后的状态
            SaveQuestProgress();

            LogDebug("[MainQuestManager] 所有任务已重置");
        }

        /// <summary>
        /// 清除任务存档（调试用）
        /// </summary>
        [ContextMenu("清除任务存档")]
        public void ClearQuestSaveData()
        {
            PlayerPrefs.DeleteKey("MainQuestProgress");
            PlayerPrefs.Save();
            
            LogDebug("[MainQuestManager] 任务存档已清除");
        }

        /// <summary>
        /// 调试日志
        /// </summary>
        private void LogDebug(string message)
        {
            if (enableDebugLogs)
            {
                Debug.Log(message);
            }
        }

        /// <summary>
        /// 获取任务统计信息
        /// </summary>
        public (int completed, int total, float percentage) GetQuestStats()
        {
            int completed = CompletedQuestCount;
            int total = allQuests.Count;
            float percentage = total > 0 ? (float)completed / total * 100f : 0f;
            return (completed, total, percentage);
        }
    }
}
