using System;
using System.Collections.Generic;
using UnityEngine;

namespace MainQuest
{
    /// <summary>
    /// 任务类型枚举
    /// </summary>
    [System.Serializable]
    public enum QuestType
    {
        DigTreasures,           // 挖出x个宝物
        DigNewTreasures,        // 挖出x个新宝物
        UpgradeTreasures,       // 给宝物升级x次
        ReachTreasureLevel,     // 宝物达到x级
        CollectGold,            // 收集x金币
        SpendGold,              // 花费x金币
        EquipItems,             // 装备x件装备
        BuyPickaxes,            // 购买x个锄头
        BuyLands,               // 购买x块土地
        DigAttempts,            // 挖掘x次
        WorshipGod,             // 拜神x次
        CollectPassiveIncome,   // 收集被动收入x次
        ReachNetWorth,          // 达到净资产x万
        OwnTreasureCount,       // 拥有x个宝物
        CompleteLands,          // 完成x块土地（挖完所有宝物）
        ReachLuckValue,         // 达到幸运值x
        Custom                  // 自定义任务
    }

    /// <summary>
    /// 奖励类型枚举
    /// </summary>
    [System.Serializable]
    public enum RewardType
    {
        Gold,           // 金币
        Pickaxe,        // 锄头
        Equipment,      // 装备
        YardDecor,      // 院子装饰
        Land,           // 土地
        DigAttempts,    // 挖掘次数
        Experience      // 经验值（未来扩展）
    }

    /// <summary>
    /// 任务奖励数据
    /// </summary>
    [System.Serializable]
    public class QuestReward
    {
        [Header("奖励配置")]
        public RewardType rewardType;
        public int amount;                  // 数量或金额
        public string itemID = "";          // 物品ID（用于锄头、装备、装饰、土地）
        public string description = "";     // 奖励描述
        
        [Header("显示配置")]
        public Sprite rewardIcon;           // 奖励图标
        public string displayText = "";     // 显示文本
    }

    /// <summary>
    /// 主线任务数据
    /// </summary>
    [System.Serializable]
    public class MainQuestData
    {
        [Header("基本信息")]
        public int questID;                     // 任务ID
        public string questName = "";           // 任务名称
        [TextArea(2, 4)]
        public string questDescription = "";    // 任务描述
        public Sprite questIcon;                // 任务图标

        [Header("任务配置")]
        public QuestType questType;             // 任务类型
        public int targetValue;                 // 目标数值
        public string customCondition = "";     // 自定义条件（用于Custom类型）

        [Header("奖励配置")]
        public List<QuestReward> rewards = new List<QuestReward>();

        [Header("解锁条件")]
        public int requiredQuestID = -1;        // 需要完成的前置任务ID (-1表示无前置)
        public bool unlockFeature = false;      // 是否解锁新功能
        public string featureName = "";         // 解锁的功能名称

        [Header("运行时数据")]
        [SerializeField] private int currentProgress = 0;   // 当前进度
        [SerializeField] private bool isCompleted = false;  // 是否已完成
        [SerializeField] private bool isUnlocked = false;   // 是否已解锁
        [SerializeField] private bool rewardClaimed = false; // 是否已领取奖励

        // 属性访问器
        public int CurrentProgress 
        { 
            get => currentProgress; 
            set => currentProgress = Mathf.Max(0, value); 
        }
        
        public bool IsCompleted 
        { 
            get => isCompleted; 
            set => isCompleted = value; 
        }
        
        public bool IsUnlocked 
        { 
            get => isUnlocked; 
            set => isUnlocked = value; 
        }
        
        public bool RewardClaimed 
        { 
            get => rewardClaimed; 
            set => rewardClaimed = value; 
        }

        /// <summary>
        /// 获取进度百分比
        /// </summary>
        public float GetProgressPercentage()
        {
            if (targetValue <= 0) return 0f;
            return Mathf.Clamp01((float)currentProgress / targetValue);
        }

        /// <summary>
        /// 检查任务是否可以完成
        /// </summary>
        public bool CanComplete()
        {
            return isUnlocked && !isCompleted && currentProgress >= targetValue;
        }

        /// <summary>
        /// 完成任务
        /// </summary>
        public void CompleteQuest()
        {
            if (CanComplete())
            {
                isCompleted = true;
                Debug.Log($"[MainQuest] 任务完成: {questName} (ID: {questID})");
            }
        }

        /// <summary>
        /// 领取奖励
        /// </summary>
        public void ClaimRewards()
        {
            if (isCompleted && !rewardClaimed)
            {
                rewardClaimed = true;
                Debug.Log($"[MainQuest] 奖励已领取: {questName} (ID: {questID})");
            }
        }

        /// <summary>
        /// 重置任务数据（用于测试）
        /// </summary>
        public void ResetQuest()
        {
            currentProgress = 0;
            isCompleted = false;
            rewardClaimed = false;
            // 不重置isUnlocked，因为解锁状态应该保持
        }
    }

    /// <summary>
    /// 任务自动生成配置
    /// </summary>
    [System.Serializable]
    public class QuestGenerationConfig
    {
        [Header("生成配置")]
        public QuestType questType;
        public string nameTemplate = "任务{0}";        // 任务名称模板，{0}为任务编号
        public string descTemplate = "完成{0}个{1}";    // 描述模板，{0}为数量，{1}为类型描述
        
        [Header("数值配置")]
        public int baseValue = 1;                       // 基础数值
        public float growthRate = 1.5f;                 // 成长率
        public int maxValue = 1000;                     // 最大数值
        
        [Header("奖励配置")]
        public List<QuestReward> baseRewards = new List<QuestReward>();  // 基础奖励模板
        public float rewardGrowthRate = 1.2f;           // 奖励成长率
    }

    /// <summary>
    /// 任务进度存档数据
    /// </summary>
    [System.Serializable]
    public class QuestProgressData
    {
        public int questID;
        public int currentProgress;
        public bool isCompleted;
        public bool isUnlocked;
        public bool rewardClaimed;
    }

    /// <summary>
    /// 任务系统存档数据
    /// </summary>
    [System.Serializable]
    public class QuestSaveData
    {
        public List<QuestProgressData> questProgresses = new List<QuestProgressData>();
    }
}
