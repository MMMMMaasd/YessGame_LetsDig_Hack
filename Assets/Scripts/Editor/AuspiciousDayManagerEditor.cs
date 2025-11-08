using UnityEngine;
using UnityEditor;
using System;
using System.Collections.Generic;

/// <summary>
/// 黄道吉日管理器的自定义编辑器
/// 提供日历格式的Inspector界面
/// </summary>
[CustomEditor(typeof(AuspiciousDayManager))]
public class AuspiciousDayManagerEditor : Editor
{
    private AuspiciousDayManager manager;
    private DateTime currentMonth = DateTime.Today;
    private Vector2 scrollPosition;
    private bool showTypeConfigs = true;
    private bool showCalendar = true;
    private bool showDayList = false;
    
    // 样式缓存
    private GUIStyle dayButtonStyle;
    private GUIStyle headerStyle;
    private GUIStyle todayStyle;
    private bool stylesInitialized = false;
    
    private void OnEnable()
    {
        manager = (AuspiciousDayManager)target;
    }
    
    public override void OnInspectorGUI()
    {
        InitializeStyles();
        
        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("黄道吉日系统配置", headerStyle);
        EditorGUILayout.Space(10);
        
        // 绘制类型配置区域
        DrawTypeConfigs();
        
        EditorGUILayout.Space(15);
        
        // 绘制日历区域
        DrawCalendarSection();
        
        EditorGUILayout.Space(15);
        
        // 绘制控制按钮
        DrawControlButtons();
        
        EditorGUILayout.Space(10);
        
        // 绘制日期列表（可选）
        DrawDayListSection();
        
        // 保存更改
        if (GUI.changed)
        {
            EditorUtility.SetDirty(manager);
        }
    }
    
    /// <summary>
    /// 初始化GUI样式
    /// </summary>
    private void InitializeStyles()
    {
        if (stylesInitialized) return;
        
        // 日期按钮样式
        dayButtonStyle = new GUIStyle(GUI.skin.button)
        {
            fontSize = 10,
            alignment = TextAnchor.MiddleCenter,
            fixedWidth = 35,
            fixedHeight = 35
        };
        
        // 标题样式
        headerStyle = new GUIStyle(EditorStyles.boldLabel)
        {
            fontSize = 16,
            alignment = TextAnchor.MiddleCenter
        };
        
        // 今天的样式
        todayStyle = new GUIStyle(dayButtonStyle)
        {
            fontStyle = FontStyle.Bold
        };
        
        stylesInitialized = true;
    }
    
    /// <summary>
    /// 绘制吉日类型配置
    /// </summary>
    private void DrawTypeConfigs()
    {
        showTypeConfigs = EditorGUILayout.Foldout(showTypeConfigs, "🎯 吉日类型配置", true);
        if (!showTypeConfigs) return;
        
        EditorGUI.indentLevel++;
        
        SerializedProperty dayTypeConfigs = serializedObject.FindProperty("dayTypeConfigs");
        EditorGUILayout.PropertyField(dayTypeConfigs, new GUIContent("吉日类型设置"), true);
        
        EditorGUI.indentLevel--;
        
        serializedObject.ApplyModifiedProperties();
    }
    
    /// <summary>
    /// 绘制日历区域
    /// </summary>
    private void DrawCalendarSection()
    {
        showCalendar = EditorGUILayout.Foldout(showCalendar, "📅 日历配置", true);
        if (!showCalendar) return;
        
        EditorGUI.indentLevel++;
        
        // 月份导航
        DrawMonthNavigation();
        
        EditorGUILayout.Space(10);
        
        // 日历网格
        DrawCalendarGrid();
        
        EditorGUI.indentLevel--;
    }
    
    /// <summary>
    /// 绘制月份导航
    /// </summary>
    private void DrawMonthNavigation()
    {
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("◀", GUILayout.Width(30)))
        {
            currentMonth = currentMonth.AddMonths(-1);
        }
        
        EditorGUILayout.LabelField($"{currentMonth.Year}年{currentMonth.Month}月", headerStyle);
        
        if (GUILayout.Button("▶", GUILayout.Width(30)))
        {
            currentMonth = currentMonth.AddMonths(1);
        }
        
        if (GUILayout.Button("今天", GUILayout.Width(50)))
        {
            currentMonth = DateTime.Today;
        }
        
        EditorGUILayout.EndHorizontal();
    }
    
    /// <summary>
    /// 绘制日历网格
    /// </summary>
    private void DrawCalendarGrid()
    {
        var firstDayOfMonth = new DateTime(currentMonth.Year, currentMonth.Month, 1);
        var lastDayOfMonth = firstDayOfMonth.AddMonths(1).AddDays(-1);
        var startOfWeek = firstDayOfMonth.AddDays(-(int)firstDayOfMonth.DayOfWeek);
        
        // 星期标题
        EditorGUILayout.BeginHorizontal();
        string[] weekdays = { "日", "一", "二", "三", "四", "五", "六" };
        foreach (string day in weekdays)
        {
            EditorGUILayout.LabelField(day, GUILayout.Width(35));
        }
        EditorGUILayout.EndHorizontal();
        
        // 日历网格
        var currentDate = startOfWeek;
        for (int week = 0; week < 6; week++)
        {
            EditorGUILayout.BeginHorizontal();
            
            for (int day = 0; day < 7; day++)
            {
                DrawDayButton(currentDate, firstDayOfMonth, lastDayOfMonth);
                currentDate = currentDate.AddDays(1);
            }
            
            EditorGUILayout.EndHorizontal();
            
            // 如果这一周都不在当前月，停止绘制
            if (currentDate > lastDayOfMonth.AddDays(7))
                break;
        }
    }
    
    /// <summary>
    /// 绘制单日按钮
    /// </summary>
    private void DrawDayButton(DateTime date, DateTime monthStart, DateTime monthEnd)
    {
        bool isCurrentMonth = date >= monthStart && date <= monthEnd;
        bool isToday = date.Date == DateTime.Today;
        
        var dayConfig = manager.GetDayConfig(date);
        var dayType = dayConfig?.dayType ?? AuspiciousDayType.平日;
        
        // 设置按钮颜色
        Color originalColor = GUI.backgroundColor;
        if (isCurrentMonth)
        {
            GUI.backgroundColor = manager.GetDayTypeColor(dayType);
        }
        else
        {
            GUI.backgroundColor = Color.gray;
        }
        
        // 设置按钮样式
        var style = isToday ? todayStyle : dayButtonStyle;
        
        // 按钮内容
        string buttonText = date.Day.ToString();
        if (isCurrentMonth && manager.ShouldShowDayType(date))
        {
            buttonText += $"\n{manager.GetDayTypeDisplayName(dayType)}";
        }
        
        // 绘制按钮
        if (GUILayout.Button(buttonText, style))
        {
            if (isCurrentMonth)
            {
                ShowDayConfigWindow(date, dayConfig);
            }
        }
        
        GUI.backgroundColor = originalColor;
    }
    
    /// <summary>
    /// 显示单日配置窗口
    /// </summary>
    private void ShowDayConfigWindow(DateTime date, DayConfig existingConfig)
    {
        var window = DayConfigWindow.ShowWindow(date, existingConfig, manager);
    }
    
    /// <summary>
    /// 绘制控制按钮
    /// </summary>
    private void DrawControlButtons()
    {
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("🎲 自动配置未来一年"))
        {
            if (EditorUtility.DisplayDialog("确认操作", "这将自动配置未来365天的黄道吉日，使用Inspector配置的描述，是否继续？", "确定", "取消"))
            {
                manager.AutoConfigureYear();
                EditorUtility.SetDirty(manager);
            }
        }
        
        if (GUILayout.Button("🧹 清空所有配置"))
        {
            if (EditorUtility.DisplayDialog("确认操作", "这将清空所有日期配置，是否继续？", "确定", "取消"))
            {
                var dayConfigs = serializedObject.FindProperty("dayConfigs");
                dayConfigs.ClearArray();
                serializedObject.ApplyModifiedProperties();
            }
        }
        
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("🔄 清理自动生成描述"))
        {
            if (EditorUtility.DisplayDialog("确认操作", "这将把所有\"自动生成\"的描述替换为Inspector配置的描述，是否继续？", "确定", "取消"))
            {
                manager.CleanupAutoGeneratedDescriptions();
                EditorUtility.SetDirty(manager);
            }
        }
        
        EditorGUILayout.Space(5);
        
        if (GUILayout.Button("🔧 重置为默认值"))
        {
            if (EditorUtility.DisplayDialog("确认操作", "这将强制重置Inspector中的概率修正值为代码中的默认值（大吉日+8%，吉日+5%，平日0%，凶日-8%），是否继续？\n\n注意：这会覆盖你当前在Inspector中设置的值！", "确定", "取消"))
            {
                manager.ForceUpdateSceneConfiguration();
                EditorUtility.SetDirty(manager);
            }
        }
        
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("📊 统计信息"))
        {
            ShowStatistics();
        }
        
        if (GUILayout.Button("💾 保存配置"))
        {
            EditorUtility.SetDirty(manager);
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("保存完成", "黄道吉日配置已保存", "确定");
        }
        
        EditorGUILayout.EndHorizontal();
    }
    
    /// <summary>
    /// 绘制日期列表区域
    /// </summary>
    private void DrawDayListSection()
    {
        showDayList = EditorGUILayout.Foldout(showDayList, "📋 日期配置列表", true);
        if (!showDayList) return;
        
        EditorGUI.indentLevel++;
        
        SerializedProperty dayConfigs = serializedObject.FindProperty("dayConfigs");
        EditorGUILayout.PropertyField(dayConfigs, new GUIContent("日期配置"), true);
        
        EditorGUI.indentLevel--;
        
        serializedObject.ApplyModifiedProperties();
    }
    
    /// <summary>
    /// 显示统计信息
    /// </summary>
    private void ShowStatistics()
    {
        var dayConfigs = serializedObject.FindProperty("dayConfigs");
        int total = dayConfigs.arraySize;
        
        Dictionary<AuspiciousDayType, int> counts = new Dictionary<AuspiciousDayType, int>
        {
            { AuspiciousDayType.大吉日, 0 },
            { AuspiciousDayType.吉日, 0 },
            { AuspiciousDayType.平日, 0 },
            { AuspiciousDayType.凶日, 0 }
        };
        
        for (int i = 0; i < total; i++)
        {
            var config = dayConfigs.GetArrayElementAtIndex(i);
            var dayType = (AuspiciousDayType)config.FindPropertyRelative("dayType").enumValueIndex;
            counts[dayType]++;
        }
        
        string message = $"配置统计 (总计: {total}天)\n\n";
        message += $"大吉日: {counts[AuspiciousDayType.大吉日]}天\n";
        message += $"吉日: {counts[AuspiciousDayType.吉日]}天\n";
        message += $"平日: {counts[AuspiciousDayType.平日]}天\n";
        message += $"凶日: {counts[AuspiciousDayType.凶日]}天";
        
        EditorUtility.DisplayDialog("统计信息", message, "确定");
    }
}

/// <summary>
/// 单日配置窗口
/// </summary>
public class DayConfigWindow : EditorWindow
{
    private DateTime targetDate;
    private DayConfig config;
    private AuspiciousDayManager manager;
    
    public static DayConfigWindow ShowWindow(DateTime date, DayConfig existingConfig, AuspiciousDayManager manager)
    {
        var window = GetWindow<DayConfigWindow>("日期配置");
        window.targetDate = date;
        window.manager = manager;
        
        // 创建或复制配置
        if (existingConfig != null)
        {
            window.config = new DayConfig
            {
                dateString = existingConfig.dateString,
                dayType = existingConfig.dayType,
                probabilityModifier = existingConfig.probabilityModifier,
                description = existingConfig.description
            };
        }
        else
        {
            window.config = new DayConfig
            {
                dateString = date.ToString("yyyy-MM-dd"),
                dayType = AuspiciousDayType.平日,
                probabilityModifier = 0f,
                description = ""
            };
        }
        
        window.minSize = new Vector2(300, 200);
        window.Show();
        
        return window;
    }
    
    private void OnGUI()
    {
        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField($"配置日期: {targetDate:yyyy年MM月dd日}", EditorStyles.boldLabel);
        EditorGUILayout.Space(10);
        
        // 吉日类型
        config.dayType = (AuspiciousDayType)EditorGUILayout.EnumPopup("吉日类型", config.dayType);
        
        // 概率修正
        config.probabilityModifier = EditorGUILayout.Slider("概率修正 (%)", config.probabilityModifier, -50f, 100f);
        
        // 描述
        EditorGUILayout.LabelField("描述");
        config.description = EditorGUILayout.TextArea(config.description, GUILayout.Height(60));
        
        EditorGUILayout.Space(20);
        
        // 预览颜色
        var typeConfig = manager.GetDayTypeConfig(config.dayType);
        if (typeConfig != null)
        {
            EditorGUILayout.LabelField("预览颜色:");
            var rect = EditorGUILayout.GetControlRect(GUILayout.Height(30));
            EditorGUI.DrawRect(rect, typeConfig.backgroundColor);
        }
        
        EditorGUILayout.Space(10);
        
        // 按钮
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("保存"))
        {
            manager.SetDayConfig(targetDate, config.dayType, config.probabilityModifier, config.description);
            EditorUtility.SetDirty(manager);
            Close();
        }
        
        if (GUILayout.Button("取消"))
        {
            Close();
        }
        
        EditorGUILayout.EndHorizontal();
    }
}
