using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// UI刷新管理器 - 负责统一管理所有UI的刷新频率
/// 将UI刷新频率与游戏逻辑（如访客计算）解耦
/// </summary>
public class UIRefreshManager : MonoBehaviour
{
    public static UIRefreshManager Instance { get; private set; }
    
    [Header("UI刷新设置")]
    [SerializeField] private float uiRefreshInterval = 1f; // UI刷新间隔（秒）
    
    private float uiRefreshTimer = 0f;
    private List<IUIRefreshable> refreshableUIs = new List<IUIRefreshable>();
    
    void Awake()
    {
        // 单例模式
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
    
    void Start()
    {
        // 从GameConfig获取UI刷新间隔
        if (GameConfigManager.Instance != null && GameConfigManager.Instance.gameConfig != null)
        {
            uiRefreshInterval = GameConfigManager.Instance.gameConfig.uiRefreshInterval;
        }
        
        // Debug.Log($"[UIRefreshManager] UI刷新间隔设置为: {uiRefreshInterval}秒");
    }
    
    void Update()
    {
        uiRefreshTimer += Time.deltaTime;
        if (uiRefreshTimer >= uiRefreshInterval)
        {
            uiRefreshTimer = 0f;
            RefreshAllUIs();
        }
    }
    
    /// <summary>
    /// 注册需要刷新的UI组件
    /// </summary>
    public void RegisterUI(IUIRefreshable uiComponent)
    {
        if (uiComponent != null && !refreshableUIs.Contains(uiComponent))
        {
            refreshableUIs.Add(uiComponent);
            // Debug.Log($"[UIRefreshManager] 注册UI组件: {uiComponent.GetType().Name}");
        }
    }
    
    /// <summary>
    /// 注销UI组件
    /// </summary>
    public void UnregisterUI(IUIRefreshable uiComponent)
    {
        if (uiComponent != null && refreshableUIs.Contains(uiComponent))
        {
            refreshableUIs.Remove(uiComponent);
            // Debug.Log($"[UIRefreshManager] 注销UI组件: {uiComponent.GetType().Name}");
        }
    }
    
    /// <summary>
    /// 刷新所有注册的UI组件
    /// </summary>
    private void RefreshAllUIs()
    {
        for (int i = refreshableUIs.Count - 1; i >= 0; i--)
        {
            if (refreshableUIs[i] != null)
            {
                refreshableUIs[i].RefreshUI();
            }
            else
            {
                // 移除已销毁的UI组件
                refreshableUIs.RemoveAt(i);
            }
        }
    }
    
    /// <summary>
    /// 立即刷新所有UI（用于特殊情况）
    /// </summary>
    public void ForceRefreshAllUIs()
    {
        RefreshAllUIs();
    }
    
    /// <summary>
    /// 更新UI刷新间隔
    /// </summary>
    public void UpdateRefreshInterval(float newInterval)
    {
        uiRefreshInterval = newInterval;
        // Debug.Log($"[UIRefreshManager] UI刷新间隔更新为: {uiRefreshInterval}秒");
    }
}

/// <summary>
/// UI刷新接口 - 需要定期刷新的UI组件应实现此接口
/// </summary>
public interface IUIRefreshable
{
    /// <summary>
    /// 刷新UI显示
    /// </summary>
    void RefreshUI();
}
