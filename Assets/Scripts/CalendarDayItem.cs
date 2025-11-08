using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 日历日期项目组件
/// </summary>
public class CalendarDayItem : MonoBehaviour
{
    [Header("UI组件")]
    [SerializeField] private Button dayButton; // 日期按钮
    [SerializeField] private Image backgroundImage; // 背景图片
    [SerializeField] private TMP_Text dayText; // 日期文本
    [SerializeField] private TMP_Text typeText; // 类型文本
    [SerializeField] private GameObject todayIndicator; // 今日指示器
    [SerializeField] private GameObject typeIndicator; // 类型指示器
    
    // 事件
    public System.Action<DateTime, AuspiciousDayType> OnDayClicked;
    
    // 私有变量
    private DateTime currentDate;
    private AuspiciousDayType currentDayType;
    private bool isCurrentMonth;
    private bool isToday;
    private bool shouldShowType;
    
    // 颜色配置
    private readonly Color normalTextColor = Color.black;
    private readonly Color todayTextColor = Color.white;
    private readonly Color otherMonthTextColor = Color.gray;
    private readonly Color disabledBackgroundColor = new Color(0.9f, 0.9f, 0.9f, 1f);
    
    private void Awake()
    {
        SetupButton();
    }
    
    /// <summary>
    /// 设置按钮事件
    /// </summary>
    private void SetupButton()
    {
        if (dayButton != null)
        {
            dayButton.onClick.AddListener(OnButtonClicked);
        }
    }
    
    /// <summary>
    /// 设置为星期标题
    /// </summary>
    public void SetAsWeekdayHeader(string weekdayName)
    {
        if (dayText != null)
        {
            dayText.text = weekdayName;
            dayText.color = Color.black;
            dayText.fontStyle = TMPro.FontStyles.Bold;
        }
        
        if (backgroundImage != null)
        {
            backgroundImage.color = new Color(0.95f, 0.95f, 0.95f, 1f);
        }
        
        if (dayButton != null)
        {
            dayButton.interactable = false;
        }
        
        // 隐藏其他组件
        SetGameObjectActive(typeText?.gameObject, false);
        SetGameObjectActive(todayIndicator, false);
        SetGameObjectActive(typeIndicator, false);
    }
    
    /// <summary>
    /// 设置日期数据
    /// </summary>
    public void SetupDay(DateTime date, bool isCurrentMonth, bool isToday, bool shouldShowType, 
                        AuspiciousDayType dayType, AuspiciousDayManager manager)
    {
        this.currentDate = date;
        this.currentDayType = dayType;
        this.isCurrentMonth = isCurrentMonth;
        this.isToday = isToday;
        this.shouldShowType = shouldShowType;
        
        UpdateDisplay(manager);
    }
    
    /// <summary>
    /// 更新显示
    /// </summary>
    private void UpdateDisplay(AuspiciousDayManager manager)
    {
        UpdateDayText();
        UpdateTypeText(manager);
        UpdateBackground(manager);
        UpdateIndicators();
        UpdateButtonState();
    }
    
    /// <summary>
    /// 更新日期文本
    /// </summary>
    private void UpdateDayText()
    {
        if (dayText == null) return;
        
        dayText.text = currentDate.Day.ToString();
        
        // 设置文本颜色
        if (isToday)
        {
            dayText.color = todayTextColor;
            dayText.fontStyle = TMPro.FontStyles.Bold;
        }
        else if (isCurrentMonth)
        {
            dayText.color = normalTextColor;
            dayText.fontStyle = TMPro.FontStyles.Normal;
        }
        else
        {
            dayText.color = otherMonthTextColor;
            dayText.fontStyle = TMPro.FontStyles.Normal;
        }
    }
    
    /// <summary>
    /// 更新类型文本
    /// </summary>
    private void UpdateTypeText(AuspiciousDayManager manager)
    {
        if (typeText == null) return;
        
        bool showType = isCurrentMonth && shouldShowType;
        SetGameObjectActive(typeText?.gameObject, showType);
        
        if (showType && manager != null)
        {
            typeText.text = manager.GetDayTypeShortName(currentDayType); // 使用简化名称
            typeText.color = isToday ? todayTextColor : normalTextColor;
        }
    }
    
    /// <summary>
    /// 更新背景
    /// </summary>
    private void UpdateBackground(AuspiciousDayManager manager)
    {
        if (backgroundImage == null || manager == null) return;
        
        if (isCurrentMonth)
        {
            Color backgroundColor;
            
            // 只有在应该显示吉日类型时才使用特殊颜色
            if (shouldShowType)
            {
                // 使用吉日类型颜色
                backgroundColor = manager.GetDayTypeColor(currentDayType);
            }
            else
            {
                // 不显示吉日类型时使用默认白色背景
                backgroundColor = Color.white;
            }
            
            // 如果是今天，稍微加深颜色
            if (isToday)
            {
                backgroundColor = Color.Lerp(backgroundColor, Color.black, 0.2f);
            }
            
            backgroundImage.color = backgroundColor;
        }
        else
        {
            // 其他月份，使用灰色
            backgroundImage.color = disabledBackgroundColor;
        }
    }
    
    /// <summary>
    /// 更新指示器
    /// </summary>
    private void UpdateIndicators()
    {
        // 今日指示器
        SetGameObjectActive(todayIndicator, isToday);
        
        // 类型指示器（显示特殊类型）
        bool showTypeIndicator = isCurrentMonth && shouldShowType && 
                               (currentDayType == AuspiciousDayType.大吉日 || currentDayType == AuspiciousDayType.凶日);
        SetGameObjectActive(typeIndicator, showTypeIndicator);
    }
    
    /// <summary>
    /// 更新按钮状态
    /// </summary>
    private void UpdateButtonState()
    {
        if (dayButton != null)
        {
            dayButton.interactable = isCurrentMonth;
        }
    }
    
    /// <summary>
    /// 按钮点击事件
    /// </summary>
    private void OnButtonClicked()
    {
        if (!isCurrentMonth) return;
        
        OnDayClicked?.Invoke(currentDate, currentDayType);
        
        // 添加点击反馈
        StartCoroutine(ClickFeedback());
    }
    
    /// <summary>
    /// 点击反馈效果
    /// </summary>
    private System.Collections.IEnumerator ClickFeedback()
    {
        if (backgroundImage == null) yield break;
        
        Color originalColor = backgroundImage.color;
        Color clickColor = Color.Lerp(originalColor, Color.white, 0.5f);
        
        // 快速闪烁效果
        backgroundImage.color = clickColor;
        yield return new WaitForSeconds(0.1f);
        backgroundImage.color = originalColor;
    }
    
    /// <summary>
    /// 安全设置GameObject激活状态
    /// </summary>
    private void SetGameObjectActive(GameObject gameObject, bool active)
    {
        if (gameObject != null)
        {
            gameObject.SetActive(active);
        }
    }
    
    /// <summary>
    /// 获取当前日期信息（用于调试）
    /// </summary>
    public string GetDebugInfo()
    {
        return $"Date: {currentDate:yyyy-MM-dd}, Type: {currentDayType}, CurrentMonth: {isCurrentMonth}, Today: {isToday}";
    }
    
    private void OnDestroy()
    {
        // 清理按钮事件
        if (dayButton != null)
        {
            dayButton.onClick.RemoveAllListeners();
        }
    }
}
