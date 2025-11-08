using UnityEngine;
using MainQuest;

/// <summary>
/// 主线任务系统设置脚本 - 用于在场景中快速设置任务系统
/// </summary>
public class MainQuestSetup : MonoBehaviour
{
    [Header("自动设置")]
    [SerializeField] private bool autoSetupOnStart = true;
    [SerializeField] private bool createQuestManagerIfMissing = true;
    [SerializeField] private bool createQuestTrackerIfMissing = true;
    
    [Header("预制体引用")]
    [SerializeField] private GameObject questManagerPrefab;
    [SerializeField] private GameObject questTrackerPrefab;
    [SerializeField] private GameObject questUIPrefab;

    private void Start()
    {
        if (autoSetupOnStart)
        {
            SetupQuestSystem();
        }
    }

    /// <summary>
    /// 设置任务系统
    /// </summary>
    [ContextMenu("设置任务系统")]
    public void SetupQuestSystem()
    {
        // 创建MainQuestManager
        if (createQuestManagerIfMissing && MainQuestManager.Instance == null)
        {
            CreateQuestManager();
        }

        // 创建QuestTracker
        if (createQuestTrackerIfMissing && QuestTracker.Instance == null)
        {
            CreateQuestTracker();
        }

        Debug.Log("[MainQuestSetup] 任务系统设置完成");
    }

    /// <summary>
    /// 创建任务管理器
    /// </summary>
    private void CreateQuestManager()
    {
        GameObject questManagerObj;
        
        if (questManagerPrefab != null)
        {
            questManagerObj = Instantiate(questManagerPrefab);
        }
        else
        {
            questManagerObj = new GameObject("MainQuestManager");
            questManagerObj.AddComponent<MainQuestManager>();
        }

        questManagerObj.name = "MainQuestManager";
        
        // 设置默认配置
        var questManager = questManagerObj.GetComponent<MainQuestManager>();
        if (questManager != null)
        {
            // 这里可以设置一些默认值
            Debug.Log("[MainQuestSetup] MainQuestManager 已创建");
        }
    }

    /// <summary>
    /// 创建任务追踪器
    /// </summary>
    private void CreateQuestTracker()
    {
        GameObject questTrackerObj;
        
        if (questTrackerPrefab != null)
        {
            questTrackerObj = Instantiate(questTrackerPrefab);
        }
        else
        {
            questTrackerObj = new GameObject("QuestTracker");
            questTrackerObj.AddComponent<QuestTracker>();
        }

        questTrackerObj.name = "QuestTracker";
        Debug.Log("[MainQuestSetup] QuestTracker 已创建");
    }

    /// <summary>
    /// 创建任务UI
    /// </summary>
    [ContextMenu("创建任务UI")]
    public void CreateQuestUI()
    {
        if (questUIPrefab != null)
        {
            var questUI = Instantiate(questUIPrefab);
            questUI.name = "MainQuestUI";
            Debug.Log("[MainQuestSetup] MainQuestUI 已创建");
        }
        else
        {
            Debug.LogWarning("[MainQuestSetup] 未设置任务UI预制体");
        }
    }
}
