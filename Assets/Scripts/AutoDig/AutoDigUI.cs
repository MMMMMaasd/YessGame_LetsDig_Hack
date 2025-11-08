using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 自动挖地UI - 完整版
/// 支持3个地块slot，普通挖掘和十连挖掘
/// </summary>
public class AutoDigUI : MonoBehaviour
{
    [Header("UI组件")]
    [SerializeField] private GameObject panel;                      // 主面板
    [SerializeField] private Button closeButton;                    // 关闭按钮
    [SerializeField] private Button stopButton;                     // 停止挖掘按钮 🆕
    [SerializeField] private Button clearAllButton;                 // 清空所有slot按钮 🆕
    [SerializeField] private Button normalDigButton;                // 普通挖掘按钮
    [SerializeField] private Button tenTimesDigButton;              // 十连挖掘按钮（暂不实现）

    [Header("地块Slot")]
    [SerializeField] private Button[] landSlotButtons = new Button[3];         // 3个地块slot按钮
    [SerializeField] private TextMeshProUGUI[] landSlotTexts = new TextMeshProUGUI[3];  // Slot文本
    [SerializeField] private TextMeshProUGUI[] landSlotTimers = new TextMeshProUGUI[3]; // Slot倒计时
    [SerializeField] private UnityEngine.UI.Image[] landSlotIcons = new UnityEngine.UI.Image[3];  // Slot地块图标 🆕

    [Header("地块选择弹窗")]
    [SerializeField] private LandSelectionPopup landSelectionPopup; // 地块选择弹窗

    [Header("状态显示")]
    [SerializeField] private TextMeshProUGUI statusText;            // 状态文本

    private void Start()
    {
        // 绑定按钮事件
        if (closeButton != null)
            closeButton.onClick.AddListener(ClosePanel);

        if (stopButton != null)
            stopButton.onClick.AddListener(OnStopButtonClick);

        if (clearAllButton != null)
            clearAllButton.onClick.AddListener(OnClearAllButtonClick);

        if (normalDigButton != null)
            normalDigButton.onClick.AddListener(OnNormalDigClick);

        if (tenTimesDigButton != null)
            tenTimesDigButton.onClick.AddListener(OnTenTimesDigClick);

        // 绑定slot按钮
        for (int i = 0; i < landSlotButtons.Length; i++)
        {
            int index = i; // 捕获索引
            if (landSlotButtons[i] != null)
            {
                landSlotButtons[i].onClick.AddListener(() => OnSlotButtonClick(index));
            }
        }

        // 订阅事件
        if (AutoDigManager.Instance != null)
        {
            AutoDigManager.Instance.OnAutoDigDataChanged += RefreshUI;
        }

        RefreshUI();
    }

    private void OnDestroy()
    {
        // 取消订阅
        if (AutoDigManager.Instance != null)
        {
            AutoDigManager.Instance.OnAutoDigDataChanged -= RefreshUI;
        }

        // 取消按钮事件
        if (closeButton != null)
            closeButton.onClick.RemoveListener(ClosePanel);

        if (stopButton != null)
            stopButton.onClick.RemoveListener(OnStopButtonClick);

        if (clearAllButton != null)
            clearAllButton.onClick.RemoveListener(OnClearAllButtonClick);

        if (normalDigButton != null)
            normalDigButton.onClick.RemoveListener(OnNormalDigClick);

        if (tenTimesDigButton != null)
            tenTimesDigButton.onClick.RemoveListener(OnTenTimesDigClick);

        for (int i = 0; i < landSlotButtons.Length; i++)
        {
            int index = i;
            if (landSlotButtons[i] != null)
            {
                landSlotButtons[i].onClick.RemoveAllListeners();
            }
        }
    }

    private void Update()
    {
        UpdateTimers();
    }

    /// <summary>
    /// 刷新UI显示
    /// </summary>
    private void RefreshUI()
    {
        var autoDigMgr = AutoDigManager.Instance;
        if (autoDigMgr == null)
            return;

        // 更新每个slot
        for (int i = 0; i < landSlotButtons.Length; i++)
        {
            UpdateSlot(i);
        }

        // 更新状态文本
        UpdateStatusText();
        
        // 🆕 更新按钮状态
        UpdateButtonStates();
    }

    /// <summary>
    /// 更新单个slot显示
    /// </summary>
    private void UpdateSlot(int slotIndex)
    {
        if (slotIndex >= landSlotTexts.Length)
            return;

        var autoDigMgr = AutoDigManager.Instance;
        if (autoDigMgr == null)
            return;

        string landID = autoDigMgr.GetAutoDigLand(slotIndex);
        
        if (landSlotTexts[slotIndex] != null)
        {
            if (string.IsNullOrEmpty(landID))
            {
                landSlotTexts[slotIndex].text = $"灵脉槽 {slotIndex + 1}\n空闲";
                landSlotTexts[slotIndex].color = Color.gray;
                
                // 🆕 隐藏图标
                if (slotIndex < landSlotIcons.Length && landSlotIcons[slotIndex] != null)
                {
                    landSlotIcons[slotIndex].gameObject.SetActive(false);
                }
            }
            else
            {
                var landConfig = ConfigSystem.ConfigManager.Instance?.GetLandConfig(landID);
                string landName = landConfig != null ? landConfig.LandName : landID;
                landSlotTexts[slotIndex].text = $"灵脉槽 {slotIndex + 1}\n{landName}";
                landSlotTexts[slotIndex].color = new Color(0.3f, 1f, 0.3f); // 🔥 淡绿色表示正在生成
                
                // 🆕 加载地块图标
                if (slotIndex < landSlotIcons.Length && landSlotIcons[slotIndex] != null && landConfig != null)
                {
                    landSlotIcons[slotIndex].gameObject.SetActive(true);
                    landConfig.LoadIcon((sprite) => {
                        if (landSlotIcons[slotIndex] != null && sprite != null)
                        {
                            landSlotIcons[slotIndex].sprite = sprite;
                        }
                    });
                }
            }
        }
    }

    /// <summary>
    /// 更新倒计时显示
    /// </summary>
    private void UpdateTimers()
    {
        var autoDigMgr = AutoDigManager.Instance;
        if (autoDigMgr == null)
            return;

        // 🔥 检查是否暂停
        bool isPaused = !autoDigMgr.IsAutoDigging;

        for (int i = 0; i < landSlotTimers.Length; i++)
        {
            if (landSlotTimers[i] == null)
                continue;

            string landID = autoDigMgr.GetAutoDigLand(i);
            if (string.IsNullOrEmpty(landID))
            {
                landSlotTimers[i].text = "";
                continue;
            }

            // 🔥 如果暂停，显示"等待开始"
            if (isPaused)
            {
                landSlotTimers[i].text = "等待开始...";
                landSlotTimers[i].color = Color.gray;
                continue;
            }

            float remainingTime = autoDigMgr.GetTimeUntilNextDig(i);
            if (remainingTime > 0)
            {
                int minutes = Mathf.FloorToInt(remainingTime / 60f);
                int seconds = Mathf.FloorToInt(remainingTime % 60f);
                landSlotTimers[i].text = $"下次生成: {minutes:D2}:{seconds:D2}";
                landSlotTimers[i].color = Color.yellow;
            }
            else
            {
                landSlotTimers[i].text = "正在孕育...";
                landSlotTimers[i].color = new Color(0.3f, 1f, 0.3f); // 淡绿色
            }
        }
    }

    /// <summary>
    /// 更新状态文本
    /// </summary>
    private void UpdateStatusText()
    {
        if (statusText == null)
            return;

        var autoDigMgr = AutoDigManager.Instance;
        if (autoDigMgr == null)
            return;

        var player = DigManager.Instance?.Player;
        if (player == null)
            return;

        int activeSlots = 0;
        for (int i = 0; i < autoDigMgr.MaxAutoDigSlots; i++)
        {
            string landID = autoDigMgr.GetAutoDigLand(i);
            if (!string.IsNullOrEmpty(landID))
                activeSlots++;
        }

        var availableLands = autoDigMgr.GetAvailableAutoDigLands();
        string statusStr = autoDigMgr.IsAutoDigging ? "运行中" : "已停止";
        
        // 🔧 添加待拾取战利品数量显示
        string pendingStr = "";
        if (LootDropSystem.Instance != null)
        {
            int currentPending = LootDropSystem.Instance.GetCurrentPendingCount();
            int maxPending = LootDropSystem.Instance.GetMaxPendingLootCount();
            pendingStr = $" | 待拾取: {currentPending}/{maxPending}";
        }
        
        statusText.text = $"灵脉状态: {statusStr} | 槽位: {activeSlots}/{autoDigMgr.MaxAutoDigSlots} | 可选地块: {availableLands.Count}{pendingStr}";
    }

    /// <summary>
    /// 🆕 更新按钮状态（启用/禁用）
    /// </summary>
    private void UpdateButtonStates()
    {
        var autoDigMgr = AutoDigManager.Instance;
        if (autoDigMgr == null)
            return;

        bool isDigging = autoDigMgr.IsAutoDigging;

        // 开始按钮：正在挖掘时禁用
        if (normalDigButton != null)
        {
            normalDigButton.interactable = !isDigging;
        }

        // 停止按钮：正在挖掘时启用
        if (stopButton != null)
        {
            stopButton.interactable = isDigging;
        }
    }

    /// <summary>
    /// Slot按钮点击
    /// </summary>
    private void OnSlotButtonClick(int slotIndex)
    {
        Debug.Log($"[AutoDigUI] 点击Slot {slotIndex}");

        if (landSelectionPopup != null)
        {
            landSelectionPopup.OpenPopup(slotIndex, (selectedLandID) => {
                // 回调：设置地块
                AutoDigManager.Instance?.SetAutoDigLand(slotIndex, selectedLandID);
                RefreshUI();
            });
        }
        else
        {
            Debug.LogError("[AutoDigUI] landSelectionPopup 未设置！");
        }
    }

    /// <summary>
    /// 🔥 停止生成按钮点击
    /// </summary>
    private void OnStopButtonClick()
    {
        Debug.Log("[AutoDigUI] 点击停止按钮 - 暂停所有灵脉生成");
        
        // 🔥 修改：不清空slot，只暂停灵脉生成（停止计时器）
        AutoDigManager.Instance?.PauseAutoDigging();
        
        RefreshUI();
        Debug.Log("[AutoDigUI] ✅ 所有灵脉生成已暂停（槽位保持不变）");
    }

    /// <summary>
    /// 🔥 清空所有slot按钮点击
    /// </summary>
    private void OnClearAllButtonClick()
    {
        Debug.Log("[AutoDigUI] 点击清空所有按钮");
        
        // 清空所有3个slot
        AutoDigManager.Instance?.ClearAllSlots();
        
        RefreshUI();
        Debug.Log("[AutoDigUI] ✅ 已清空所有地块槽位");
    }

    /// <summary>
    /// 🔥 开始生成按钮点击
    /// </summary>
    private void OnNormalDigClick()
    {
        Debug.Log("[AutoDigUI] 点击开始生成 - 启动灵脉生成，每30秒自动产出地块");
        
        // 🔥 启动灵脉生成
        AutoDigManager.Instance?.ResumeAutoDigging();
        
        RefreshUI();
        Debug.Log("[AutoDigUI] ✅ 灵脉生成已启动");
    }

    /// <summary>
    /// 十连挖掘按钮点击（暂不实现）
    /// </summary>
    private void OnTenTimesDigClick()
    {
        Debug.Log("[AutoDigUI] 十连挖掘功能暂未开放");
        // TODO: 实现十连挖掘逻辑（需要道具或充值）
    }

    /// <summary>
    /// 打开面板
    /// </summary>
    public void OpenPanel()
    {
        if (panel != null)
        {
            panel.SetActive(true);
            RefreshUI();
        }
    }

    /// <summary>
    /// 关闭面板
    /// </summary>
    public void ClosePanel()
    {
        if (panel != null)
        {
            panel.SetActive(false);
        }
    }
}
