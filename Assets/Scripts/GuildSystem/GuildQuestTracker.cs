using System;
using UnityEngine;
using GuildSystem;

/// <summary>
/// 公会任务追踪器 - 负责监听游戏事件并更新公会任务进度
/// </summary>
public class GuildQuestTracker : MonoBehaviour
{
    [Header("调试设置")]
    [SerializeField] private bool enableDebugLogs = true;

    // 单例
    public static GuildQuestTracker Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 追踪挖掘地块（已移至PlayerData统一管理）
    /// </summary>
    public void TrackDigLand(int count = 1)
    {
        // 数据追踪已移至PlayerData.AddTodayDigLandCount()统一管理
        // 此方法保留用于兼容性，实际追踪在DigFinishPopupManager中调用PlayerData方法
        LogDebug($"[GuildQuestTracker] 挖掘地块追踪（已由PlayerData统一管理）");
    }

    /// <summary>
    /// 追踪挖出宝物
    /// </summary>
    public void TrackDigTreasure(int count = 1)
    {
        if (!GuildManager.Instance.HasJoinedGuild())
        {
            LogDebug("[GuildQuestTracker] 未加入公会，跳过任务追踪");
            return;
        }

        LogDebug($"[GuildQuestTracker] 追踪挖出宝物: +{count}");
        
        // TODO: 更新公会任务进度
        // GuildManager.Instance.UpdateTaskProgress("TreasureCount", count);
    }

    /// <summary>
    /// 追踪观看广告
    /// </summary>
    public void TrackWatchAd(int count = 1)
    {
        if (!GuildManager.Instance.HasJoinedGuild())
        {
            LogDebug("[GuildQuestTracker] 未加入公会，跳过任务追踪");
            return;
        }

        LogDebug($"[GuildQuestTracker] 追踪观看广告: +{count}");
        
        // TODO: 更新公会任务进度
        // GuildManager.Instance.UpdateTaskProgress("WatchAd", count);
    }

    /// <summary>
    /// 追踪完成副本
    /// </summary>
    public void TrackLevelClear(int count = 1)
    {
        if (!GuildManager.Instance.HasJoinedGuild())
        {
            LogDebug("[GuildQuestTracker] 未加入公会，跳过任务追踪");
            return;
        }

        LogDebug($"[GuildQuestTracker] 追踪完成副本: +{count}");
        
        // TODO: 更新公会任务进度
        // GuildManager.Instance.UpdateTaskProgress("LevelClear", count);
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
}

