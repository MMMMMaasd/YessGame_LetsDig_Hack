using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 日历弹窗UI控制器
/// </summary>
public class CalendarPopup : MonoBehaviour
{
    [Header("UI组件")]
    [SerializeField] private GameObject calendarPanel; // 日历面板
    [SerializeField] private Button closeButton; // 关闭按钮
    [SerializeField] private Button prevMonthButton; // 上个月按钮
    [SerializeField] private Button nextMonthButton; // 下个月按钮
    [SerializeField] private Button todayButton; // 今天按钮
    [SerializeField] private TMP_Text monthYearText; // 月份年份显示
    [SerializeField] private Transform calendarGrid; // 日历网格容器
    [SerializeField] private GameObject dayItemPrefab; // 日期条目预制体
    
    [Header("今日信息")]
    [SerializeField] private GameObject todayInfoPanel; // 今日信息面板
    [SerializeField] private TMP_Text todayDateText; // 今日日期
    [SerializeField] private TMP_Text todayTypeText; // 今日类型
    [SerializeField] private TMP_Text todayDescText; // 今日描述
    [SerializeField] private Image todayBackground; // 今日背景
    
    [Header("设置")]
    [SerializeField] private int visibleDaysAhead = 7; // 显示未来几天的吉日类型
    
    // 私有变量
    private DateTime currentDisplayMonth;
    private List<CalendarDayItem> dayItems = new List<CalendarDayItem>();
    private AuspiciousDayManager auspiciousDayManager;
    
    // 星期标题
    private readonly string[] weekDayNames = { "日", "一", "二", "三", "四", "五", "六" };
    
    private void Awake()
    {
        currentDisplayMonth = DateTime.Now.Date; // 使用实时日期
        SetupButtons();
        
        // 🔧 修复：在Awake中先确保panel是active的，以便初始化组件
        if (calendarPanel != null)
        {
            calendarPanel.SetActive(true);
        }
    }
    
    private void Start()
    {
        auspiciousDayManager = AuspiciousDayManager.Instance;
        if (auspiciousDayManager == null)
        {
            Debug.LogError("[CalendarPopup] 找不到AuspiciousDayManager实例！");
            return;
        }
        
        InitializeCalendar();
        UpdateTodayInfo();
        
        // 🔧 修复：初始化完成后再隐藏，确保组件已正确设置
        if (calendarPanel != null)
        {
            calendarPanel.SetActive(false);
        }
    }
    
    private float lastKnownModifier = -999f; // 记录上次的修正值
    
    private void Update()
    {
        // 实时监听Inspector变化，只在修正值变化时更新UI
        if (auspiciousDayManager != null && calendarPanel != null && calendarPanel.activeInHierarchy)
        {
            float currentModifier = auspiciousDayManager.GetTodayProbabilityModifier();
            if (Mathf.Abs(currentModifier - lastKnownModifier) > 0.01f)
            {
                lastKnownModifier = currentModifier;
                UpdateTodayInfo();
                Debug.Log($"[CalendarPopup] 检测到Inspector变化，更新UI: {currentModifier}%");
            }
        }
    }
    
    /// <summary>
    /// 设置按钮事件
    /// </summary>
    private void SetupButtons()
    {
        if (closeButton != null)
            closeButton.onClick.AddListener(HideCalendar);
        
        if (prevMonthButton != null)
            prevMonthButton.onClick.AddListener(ShowPreviousMonth);
        
        if (nextMonthButton != null)
            nextMonthButton.onClick.AddListener(ShowNextMonth);
        
        if (todayButton != null)
            todayButton.onClick.AddListener(GoToToday);
    }
    
    /// <summary>
    /// 显示日历
    /// </summary>
    public void ShowCalendar()
    {
        if (calendarPanel != null)
        {
            calendarPanel.SetActive(true);
            RefreshCalendar();
            UpdateTodayInfo();
            Debug.Log("[CalendarPopup] 显示黄道吉日日历");
        }
    }
    
    /// <summary>
    /// 隐藏日历
    /// </summary>
    public void HideCalendar()
    {
        if (calendarPanel != null)
        {
            calendarPanel.SetActive(false);
            Debug.Log("[CalendarPopup] 隐藏黄道吉日日历");
        }
    }
    
    /// <summary>
    /// 切换日历显示状态
    /// </summary>
    public void ToggleCalendar()
    {
        if (calendarPanel != null)
        {
            if (calendarPanel.activeInHierarchy)
                HideCalendar();
            else
                ShowCalendar();
        }
    }
    
    /// <summary>
    /// 初始化日历
    /// </summary>
    private void InitializeCalendar()
    {
        CreateCalendarGrid();
        RefreshCalendar();
    }
    
    /// <summary>
    /// 创建日历网格
    /// </summary>
    private void CreateCalendarGrid()
    {
        if (calendarGrid == null || dayItemPrefab == null) return;
        
        // 清除现有项目
        foreach (Transform child in calendarGrid)
        {
            if (Application.isPlaying)
                Destroy(child.gameObject);
            else
                DestroyImmediate(child.gameObject);
        }
        dayItems.Clear();
        
        // 创建星期标题
        for (int i = 0; i < 7; i++)
        {
            GameObject headerObj = Instantiate(dayItemPrefab, calendarGrid);
            var dayItem = headerObj.GetComponent<CalendarDayItem>();
            if (dayItem != null)
            {
                dayItem.SetAsWeekdayHeader(weekDayNames[i]);
            }
        }
        
        // 创建42个日期格子（6周 x 7天）
        for (int i = 0; i < 42; i++)
        {
            GameObject dayObj = Instantiate(dayItemPrefab, calendarGrid);
            var dayItem = dayObj.GetComponent<CalendarDayItem>();
            if (dayItem != null)
            {
                dayItems.Add(dayItem);
                dayItem.OnDayClicked += OnDayItemClicked;
            }
        }
    }
    
    /// <summary>
    /// 刷新日历显示
    /// </summary>
    private void RefreshCalendar()
    {
        if (auspiciousDayManager == null) return;
        
        UpdateMonthYearText();
        PopulateCalendarDays();
    }
    
    /// <summary>
    /// 更新月份年份显示
    /// </summary>
    private void UpdateMonthYearText()
    {
        if (monthYearText != null)
        {
            monthYearText.text = $"{currentDisplayMonth.Year}年{currentDisplayMonth.Month}月";
        }
    }
    
    /// <summary>
    /// 填充日历日期
    /// </summary>
    private void PopulateCalendarDays()
    {
        var firstDayOfMonth = new DateTime(currentDisplayMonth.Year, currentDisplayMonth.Month, 1);
        var lastDayOfMonth = firstDayOfMonth.AddMonths(1).AddDays(-1);
        var startDate = firstDayOfMonth.AddDays(-(int)firstDayOfMonth.DayOfWeek);
        
        for (int i = 0; i < dayItems.Count && i < 42; i++)
        {
            var date = startDate.AddDays(i);
            var dayItem = dayItems[i];
            
            bool isCurrentMonth = date >= firstDayOfMonth && date <= lastDayOfMonth;
            bool isToday = date.Date == DateTime.Now.Date; // 使用实时日期
            bool shouldShowType = auspiciousDayManager.ShouldShowDayType(date);
            
            var dayConfig = auspiciousDayManager.GetDayConfig(date);
            var dayType = dayConfig?.dayType ?? AuspiciousDayType.平日;
            
            dayItem.SetupDay(date, isCurrentMonth, isToday, shouldShowType, dayType, auspiciousDayManager);
        }
    }
    
    /// <summary>
    /// 更新今日信息
    /// </summary>
    private void UpdateTodayInfo()
    {
        if (auspiciousDayManager == null || todayInfoPanel == null) return;
        
        // 确保使用实时的今日日期
        var today = DateTime.Now.Date; // 使用DateTime.Now确保获取实时日期
        var todayType = auspiciousDayManager.GetTodayType();
        var modifier = auspiciousDayManager.GetTodayProbabilityModifier();
        
        // 更新今日信息
        if (todayDateText != null)
        {
            todayDateText.text = $"今日 {today:MM月dd日}";
        }
        
        if (todayTypeText != null)
        {
            string modifierText = modifier > 0 ? $"(+{modifier:F0}%)" : modifier < 0 ? $"({modifier:F0}%)" : "";
            todayTypeText.text = $"{auspiciousDayManager.GetDayTypeDisplayName(todayType)} {modifierText}";
        }
        
        if (todayDescText != null)
        {
            // 使用AuspiciousDayManager的描述获取方法
            string description = auspiciousDayManager.GetTodayDescription();
            todayDescText.text = description;
            Debug.Log($"[CalendarPopup] 今日描述: {description}");
        }
        
        // TodayBackground保持原色，不根据吉日类型改变颜色
        // if (todayBackground != null)
        // {
        //     todayBackground.color = auspiciousDayManager.GetDayTypeColor(todayType);
        // }
    }
    
    
    /// <summary>
    /// 显示上个月
    /// </summary>
    private void ShowPreviousMonth()
    {
        currentDisplayMonth = currentDisplayMonth.AddMonths(-1);
        RefreshCalendar();
    }
    
    /// <summary>
    /// 显示下个月
    /// </summary>
    private void ShowNextMonth()
    {
        currentDisplayMonth = currentDisplayMonth.AddMonths(1);
        RefreshCalendar();
    }
    
    /// <summary>
    /// 跳转到今天
    /// </summary>
    private void GoToToday()
    {
        currentDisplayMonth = DateTime.Now.Date; // 使用实时日期
        RefreshCalendar();
    }
    
    /// <summary>
    /// 日期项目点击事件
    /// </summary>
    private void OnDayItemClicked(DateTime date, AuspiciousDayType dayType)
    {
        Debug.Log($"[CalendarPopup] 点击日期: {date:yyyy-MM-dd}, 类型: {dayType}");
        
        // 可以在这里添加更多交互，比如显示详细信息
        ShowDayDetail(date, dayType);
    }
    
    /// <summary>
    /// 显示日期详情
    /// </summary>
    private void ShowDayDetail(DateTime date, AuspiciousDayType dayType)
    {
        var dayConfig = auspiciousDayManager.GetDayConfig(date);
        var modifier = dayConfig?.probabilityModifier ?? auspiciousDayManager.GetDayTypeConfig(dayType)?.probabilityModifier ?? 0f;
        
        string title = $"{date:MM月dd日} - {auspiciousDayManager.GetDayTypeDisplayName(dayType)}";
        string message = $"日期: {date:yyyy年MM月dd日}\n";
        message += $"类型: {dayType}\n";
        message += $"概率修正: {modifier:+0;-0;0}%\n";
        
        if (!string.IsNullOrEmpty(dayConfig?.description))
        {
            message += $"描述: {dayConfig.description}";
        }
        
        // 这里可以显示一个详情弹窗，或者更新UI显示
        Debug.Log($"[CalendarPopup] 日期详情:\n{message}");
    }
    
    private void OnDestroy()
    {
        // 清理事件监听
        foreach (var dayItem in dayItems)
        {
            if (dayItem != null)
            {
                dayItem.OnDayClicked -= OnDayItemClicked;
            }
        }
    }
}
