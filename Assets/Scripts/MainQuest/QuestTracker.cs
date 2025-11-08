using UnityEngine;
using MainQuest;

/// <summary>
/// 任务追踪器 - 负责监听游戏事件并更新任务进度
/// </summary>
public class QuestTracker : MonoBehaviour
{
    [Header("调试设置")]
    [SerializeField] private bool enableDebugLogs = true;

    // 单例
    public static QuestTracker Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SubscribeToGameEvents();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            UnsubscribeFromGameEvents();
        }
    }

    /// <summary>
    /// 订阅游戏事件
    /// </summary>
    private void SubscribeToGameEvents()
    {
        // 订阅DigManager的事件
        if (DigManager.Instance != null)
        {
            DigManager.OnPlayerDataChanged += OnPlayerDataChanged;
        }

        LogDebug("[QuestTracker] 已订阅游戏事件");
    }

    /// <summary>
    /// 取消订阅游戏事件
    /// </summary>
    private void UnsubscribeFromGameEvents()
    {
        // 取消订阅DigManager的事件
        if (DigManager.Instance != null)
        {
            DigManager.OnPlayerDataChanged -= OnPlayerDataChanged;
        }

        LogDebug("[QuestTracker] 已取消订阅游戏事件");
    }

    /// <summary>
    /// 玩家数据变化事件处理
    /// </summary>
    private void OnPlayerDataChanged()
    {
        // 这里可以根据需要更新相关任务进度
        // LogDebug("[QuestTracker] 玩家数据已变化");
    }

    /// <summary>
    /// 追踪挖掘宝物
    /// </summary>
    public void TrackTreasureDug(string treasureName, bool isNew)
    {
        if (MainQuestManager.Instance == null) return;

        // 更新挖掘宝物任务
        MainQuestManager.Instance.UpdateQuestProgress(QuestType.DigTreasures, 1);
        LogDebug($"[QuestTracker] 追踪挖掘宝物: {treasureName}");

        // 如果是新宝物，更新新宝物任务
        if (isNew)
        {
            MainQuestManager.Instance.UpdateQuestProgress(QuestType.DigNewTreasures, 1);
            LogDebug($"[QuestTracker] 追踪新宝物: {treasureName}");
        }
    }

    /// <summary>
    /// 追踪宝物升级
    /// </summary>
    public void TrackTreasureUpgrade(TreasureInstance treasure, int levelsGained)
    {
        if (MainQuestManager.Instance == null) return;

        MainQuestManager.Instance.UpdateQuestProgress(QuestType.UpgradeTreasures, levelsGained);
        LogDebug($"[QuestTracker] 追踪宝物升级: {treasure.Template.treasureName} +{levelsGained}级");

        // 检查宝物等级达成任务
        MainQuestManager.Instance.UpdateQuestProgress(QuestType.ReachTreasureLevel, treasure.Level);
    }

    /// <summary>
    /// 追踪金币收集
    /// </summary>
    public void TrackGoldCollected(int amount)
    {
        if (MainQuestManager.Instance == null) return;

        MainQuestManager.Instance.UpdateQuestProgress(QuestType.CollectGold, amount);
        LogDebug($"[QuestTracker] 追踪金币收集: {amount}");
    }

    /// <summary>
    /// 追踪金币消费
    /// </summary>
    public void TrackGoldSpent(int amount)
    {
        if (MainQuestManager.Instance == null) return;

        MainQuestManager.Instance.UpdateQuestProgress(QuestType.SpendGold, amount);
        LogDebug($"[QuestTracker] 追踪金币消费: {amount}");
    }

    /// <summary>
    /// 追踪装备穿戴
    /// </summary>
    public void TrackEquipItem(PersonalEquipData equipment)
    {
        if (MainQuestManager.Instance == null) return;

        MainQuestManager.Instance.UpdateQuestProgress(QuestType.EquipItems, 1);
        LogDebug($"[QuestTracker] 追踪装备穿戴: {equipment.Name}");
    }

    /// <summary>
    /// 追踪锄头购买
    /// </summary>
    public void TrackPickaxePurchase(PickaxeData pickaxe)
    {
        if (MainQuestManager.Instance == null) return;

        MainQuestManager.Instance.UpdateQuestProgress(QuestType.BuyPickaxes, 1);
        LogDebug($"[QuestTracker] 追踪锄头购买: {pickaxe.Name}");
    }

    /// <summary>
    /// 追踪土地购买
    /// </summary>
    public void TrackLandPurchase(string landName)
    {
        if (MainQuestManager.Instance == null) return;

        MainQuestManager.Instance.UpdateQuestProgress(QuestType.BuyLands, 1);
        LogDebug($"[QuestTracker] 追踪土地购买: {landName}");
    }

    /// <summary>
    /// 追踪挖掘尝试
    /// </summary>
    public void TrackDigAttempt()
    {
        if (MainQuestManager.Instance == null) return;

        MainQuestManager.Instance.UpdateQuestProgress(QuestType.DigAttempts, 1);
        LogDebug("[QuestTracker] 追踪挖掘尝试");
    }

    /// <summary>
    /// 追踪拜神
    /// </summary>
    public void TrackWorshipGod()
    {
        if (MainQuestManager.Instance == null) return;

        MainQuestManager.Instance.UpdateQuestProgress(QuestType.WorshipGod, 1);
        LogDebug("[QuestTracker] 追踪拜神");
    }

    /// <summary>
    /// 追踪被动收入收集
    /// </summary>
    public void TrackPassiveIncomeCollected(int amount)
    {
        if (MainQuestManager.Instance == null) return;

        MainQuestManager.Instance.UpdateQuestProgress(QuestType.CollectPassiveIncome, 1);
        LogDebug($"[QuestTracker] 追踪被动收入收集: {amount}");
    }

    /// <summary>
    /// 追踪净资产达成
    /// </summary>
    public void TrackNetWorthReached(float netWorth)
    {
        if (MainQuestManager.Instance == null) return;

        int netWorthInWan = Mathf.RoundToInt(netWorth);
        MainQuestManager.Instance.UpdateQuestProgress(QuestType.ReachNetWorth, netWorthInWan);
        LogDebug($"[QuestTracker] 追踪净资产达成: {netWorth}万");
    }

    /// <summary>
    /// 追踪宝物拥有数量
    /// </summary>
    public void TrackTreasureCount(int count)
    {
        if (MainQuestManager.Instance == null) return;

        MainQuestManager.Instance.UpdateQuestProgress(QuestType.OwnTreasureCount, count);
        LogDebug($"[QuestTracker] 追踪宝物拥有数量: {count}");
    }

    /// <summary>
    /// 追踪土地完成
    /// </summary>
    public void TrackLandCompleted(string landName)
    {
        if (MainQuestManager.Instance == null) return;

        MainQuestManager.Instance.UpdateQuestProgress(QuestType.CompleteLands, 1);
        LogDebug($"[QuestTracker] 追踪土地完成: {landName}");
    }

    /// <summary>
    /// 追踪幸运值达成
    /// </summary>
    public void TrackLuckValueReached(int luckValue)
    {
        if (MainQuestManager.Instance == null) return;

        MainQuestManager.Instance.UpdateQuestProgress(QuestType.ReachLuckValue, luckValue);
        LogDebug($"[QuestTracker] 追踪幸运值达成: {luckValue}");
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
    /// 手动触发任务进度更新（用于测试）
    /// </summary>
    [ContextMenu("测试挖掘宝物")]
    public void TestDigTreasure()
    {
        TrackDigAttempt();
        LogDebug("[QuestTracker] 测试触发挖掘尝试");
    }

    [ContextMenu("测试收集金币")]
    public void TestCollectGold()
    {
        TrackGoldCollected(1000);
        LogDebug("[QuestTracker] 测试触发金币收集");
    }

    [ContextMenu("测试拜神")]
    public void TestWorshipGod()
    {
        TrackWorshipGod();
        LogDebug("[QuestTracker] 测试触发拜神");
    }
}
