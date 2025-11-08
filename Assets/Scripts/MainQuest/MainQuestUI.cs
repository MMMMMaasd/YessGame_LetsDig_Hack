using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using MainQuest;

/// <summary>
/// 主线任务UI界面
/// </summary>
public class MainQuestUI : MonoBehaviour
{
    [Header("UI组件")]
    [SerializeField] private GameObject questPanel;
    [SerializeField] private Button questButton;                    // 任务按钮
    [SerializeField] private TextMeshProUGUI questButtonText;       // 任务按钮文本
    [SerializeField] private Image questButtonIcon;                 // 任务按钮图标
    [SerializeField] private GameObject notificationDot;            // 通知小红点

    [Header("任务面板")]
    [SerializeField] private TextMeshProUGUI questTitle;            // 任务标题
    [SerializeField] private TextMeshProUGUI questDescription;      // 任务描述
    [SerializeField] private Slider questProgressBar;              // 任务进度条
    [SerializeField] private TextMeshProUGUI questProgressText;     // 任务进度文本
    [SerializeField] private Button claimRewardButton;             // 领取奖励按钮
    [SerializeField] private Transform rewardContainer;            // 奖励容器

    [Header("奖励预制体")]
    [SerializeField] private GameObject rewardItemPrefab;          // 奖励物品预制体

    [Header("任务列表")]
    [SerializeField] private Transform questListContainer;         // 任务列表容器
    [SerializeField] private GameObject questListItemPrefab;       // 任务列表项预制体
    [SerializeField] private ScrollRect questListScrollRect;       // 任务列表滚动视图

    [Header("设置")]
    [SerializeField] private bool showCompletedQuests = true;      // 是否显示已完成任务
    [SerializeField] private int maxVisibleQuests = 10;            // 最大显示任务数
    
    private MainQuestData currentDisplayQuest;
    private List<GameObject> rewardItems = new List<GameObject>();
    private List<GameObject> questListItems = new List<GameObject>();

    private void Start()
    {
        InitializeUI();
        SubscribeToEvents();
        RefreshUI();
    }

    private void OnDestroy()
    {
        UnsubscribeFromEvents();
    }

    /// <summary>
    /// 初始化UI
    /// </summary>
    private void InitializeUI()
    {
        // 设置按钮事件
        if (questButton != null)
        {
            questButton.onClick.AddListener(ToggleQuestPanel);
        }

        if (claimRewardButton != null)
        {
            claimRewardButton.onClick.AddListener(ClaimCurrentReward);
        }

        // 初始状态
        if (questPanel != null)
        {
            questPanel.SetActive(false);
        }

        if (notificationDot != null)
        {
            notificationDot.SetActive(false);
        }
    }

    /// <summary>
    /// 订阅事件
    /// </summary>
    private void SubscribeToEvents()
    {
        MainQuestManager.OnQuestCompleted += OnQuestCompleted;
        MainQuestManager.OnQuestUnlocked += OnQuestUnlocked;
        MainQuestManager.OnRewardClaimed += OnRewardClaimed;
        MainQuestManager.OnQuestProgressUpdated += OnQuestProgressUpdated;
    }

    /// <summary>
    /// 取消订阅事件
    /// </summary>
    private void UnsubscribeFromEvents()
    {
        MainQuestManager.OnQuestCompleted -= OnQuestCompleted;
        MainQuestManager.OnQuestUnlocked -= OnQuestUnlocked;
        MainQuestManager.OnRewardClaimed -= OnRewardClaimed;
        MainQuestManager.OnQuestProgressUpdated -= OnQuestProgressUpdated;
    }

    /// <summary>
    /// 刷新UI
    /// </summary>
    public void RefreshUI()
    {
        if (MainQuestManager.Instance == null) return;

        var currentQuest = MainQuestManager.Instance.CurrentQuest;
        UpdateQuestButton(currentQuest);
        UpdateQuestPanel(currentQuest);
        UpdateQuestList();
        UpdateNotification();
    }

    /// <summary>
    /// 更新任务按钮
    /// </summary>
    private void UpdateQuestButton(MainQuestData quest)
    {
        if (questButton == null) return;

        if (quest != null)
        {
            questButton.gameObject.SetActive(true);
            
            if (questButtonText != null)
            {
                questButtonText.text = quest.questName;
            }

            if (questButtonIcon != null && quest.questIcon != null)
            {
                questButtonIcon.sprite = quest.questIcon;
                questButtonIcon.gameObject.SetActive(true);
            }
            else if (questButtonIcon != null)
            {
                questButtonIcon.gameObject.SetActive(false);
            }
        }
        else
        {
            // 没有当前任务
            questButton.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 更新任务面板
    /// </summary>
    private void UpdateQuestPanel(MainQuestData quest)
    {
        if (quest == null) return;

        currentDisplayQuest = quest;

        // 更新任务信息
        if (questTitle != null)
        {
            questTitle.text = quest.questName;
        }

        if (questDescription != null)
        {
            questDescription.text = quest.questDescription;
        }

        // 更新进度条
        if (questProgressBar != null)
        {
            questProgressBar.value = quest.GetProgressPercentage();
        }

        if (questProgressText != null)
        {
            questProgressText.text = $"{quest.CurrentProgress} / {quest.targetValue}";
        }

        // 更新领取按钮
        if (claimRewardButton != null)
        {
            claimRewardButton.gameObject.SetActive(quest.IsCompleted && !quest.RewardClaimed);
            claimRewardButton.interactable = quest.IsCompleted && !quest.RewardClaimed;
        }

        // 更新奖励显示
        UpdateRewardDisplay(quest.rewards);
    }

    /// <summary>
    /// 更新奖励显示
    /// </summary>
    private void UpdateRewardDisplay(List<QuestReward> rewards)
    {
        if (rewardContainer == null || rewardItemPrefab == null) return;

        // 清理旧的奖励物品
        foreach (var item in rewardItems)
        {
            if (item != null)
            {
                DestroyImmediate(item);
            }
        }
        rewardItems.Clear();

        // 创建新的奖励物品
        foreach (var reward in rewards)
        {
            var rewardObj = Instantiate(rewardItemPrefab, rewardContainer);
            rewardItems.Add(rewardObj);

            // 设置奖励信息
            var rewardIcon = rewardObj.transform.Find("Icon")?.GetComponent<Image>();
            var rewardText = rewardObj.transform.Find("Text")?.GetComponent<TextMeshProUGUI>();
            var rewardAmount = rewardObj.transform.Find("Amount")?.GetComponent<TextMeshProUGUI>();

            if (rewardIcon != null && reward.rewardIcon != null)
            {
                rewardIcon.sprite = reward.rewardIcon;
            }

            if (rewardText != null)
            {
                rewardText.text = reward.description;
            }

            if (rewardAmount != null)
            {
                rewardAmount.text = $"x{reward.amount}";
            }
        }
    }

    /// <summary>
    /// 更新任务列表
    /// </summary>
    private void UpdateQuestList()
    {
        if (questListContainer == null || questListItemPrefab == null || MainQuestManager.Instance == null) return;

        // 清理旧的列表项
        foreach (var item in questListItems)
        {
            if (item != null)
            {
                DestroyImmediate(item);
            }
        }
        questListItems.Clear();

        var allQuests = MainQuestManager.Instance.AllQuests;
        int displayCount = 0;

        foreach (var quest in allQuests)
        {
            if (displayCount >= maxVisibleQuests) break;

            // 过滤条件
            if (!quest.IsUnlocked) continue;
            if (!showCompletedQuests && quest.IsCompleted) continue;

            // 创建列表项
            var listItem = Instantiate(questListItemPrefab, questListContainer);
            questListItems.Add(listItem);

            // 设置列表项信息
            SetupQuestListItem(listItem, quest);
            displayCount++;
        }
    }

    /// <summary>
    /// 设置任务列表项
    /// </summary>
    private void SetupQuestListItem(GameObject listItem, MainQuestData quest)
    {
        // 任务名称
        var nameText = listItem.transform.Find("Name")?.GetComponent<TextMeshProUGUI>();
        if (nameText != null)
        {
            nameText.text = quest.questName;
        }

        // 进度条
        var progressBar = listItem.transform.Find("ProgressBar")?.GetComponent<Slider>();
        if (progressBar != null)
        {
            progressBar.value = quest.GetProgressPercentage();
        }

        // 进度文本
        var progressText = listItem.transform.Find("ProgressText")?.GetComponent<TextMeshProUGUI>();
        if (progressText != null)
        {
            progressText.text = $"{quest.CurrentProgress}/{quest.targetValue}";
        }

        // 状态图标
        var statusIcon = listItem.transform.Find("StatusIcon")?.GetComponent<Image>();
        if (statusIcon != null)
        {
            if (quest.IsCompleted)
            {
                statusIcon.color = Color.green;
            }
            else if (quest.IsUnlocked)
            {
                statusIcon.color = Color.yellow;
            }
            else
            {
                statusIcon.color = Color.gray;
            }
        }

        // 点击事件
        var button = listItem.GetComponent<Button>();
        if (button != null)
        {
            button.onClick.AddListener(() => SelectQuest(quest));
        }
    }

    /// <summary>
    /// 更新通知
    /// </summary>
    private void UpdateNotification()
    {
        if (notificationDot == null || MainQuestManager.Instance == null) return;

        // 检查是否有可领取的奖励
        bool hasClaimableReward = false;
        foreach (var quest in MainQuestManager.Instance.AllQuests)
        {
            if (quest.IsCompleted && !quest.RewardClaimed)
            {
                hasClaimableReward = true;
                break;
            }
        }

        notificationDot.SetActive(hasClaimableReward);
    }

    /// <summary>
    /// 切换任务面板显示
    /// </summary>
    private void ToggleQuestPanel()
    {
        if (questPanel != null)
        {
            bool isActive = questPanel.activeSelf;
            questPanel.SetActive(!isActive);
            
            if (!isActive)
            {
                RefreshUI();
            }
        }
    }

    /// <summary>
    /// 选择任务
    /// </summary>
    private void SelectQuest(MainQuestData quest)
    {
        UpdateQuestPanel(quest);
    }

    /// <summary>
    /// 领取当前奖励
    /// </summary>
    private void ClaimCurrentReward()
    {
        if (currentDisplayQuest != null && MainQuestManager.Instance != null)
        {
            MainQuestManager.Instance.ClaimReward(currentDisplayQuest.questID);
        }
    }

    /// <summary>
    /// 任务完成事件处理
    /// </summary>
    private void OnQuestCompleted(MainQuestData quest)
    {
        RefreshUI();
        
        // 显示完成提示
        Debug.Log($"[MainQuestUI] 任务完成: {quest.questName}");
        
        // TODO: 播放完成动画或音效
    }

    /// <summary>
    /// 任务解锁事件处理
    /// </summary>
    private void OnQuestUnlocked(MainQuestData quest)
    {
        RefreshUI();
        
        Debug.Log($"[MainQuestUI] 任务解锁: {quest.questName}");
    }

    /// <summary>
    /// 奖励领取事件处理
    /// </summary>
    private void OnRewardClaimed(MainQuestData quest)
    {
        RefreshUI();
        
        Debug.Log($"[MainQuestUI] 奖励已领取: {quest.questName}");
        
        // TODO: 播放奖励动画
    }

    /// <summary>
    /// 任务进度更新事件处理
    /// </summary>
    private void OnQuestProgressUpdated(MainQuestData quest)
    {
        RefreshUI();
    }

    /// <summary>
    /// 手动刷新UI（供外部调用）
    /// </summary>
    [ContextMenu("刷新任务UI")]
    public void ManualRefreshUI()
    {
        RefreshUI();
    }
}
