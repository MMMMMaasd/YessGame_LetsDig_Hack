using UnityEngine;
using UnityEditor;
using MainQuest;
using System.Linq;

[CustomEditor(typeof(MainQuestManager))]
public class MainQuestManagerEditor : Editor
{
    private MainQuestManager questManager;
    private bool showQuests = true;
    private bool showGenerationConfigs = true;
    private bool showDebugTools = false;
    private Vector2 questScrollPos;
    private Vector2 configScrollPos;

    private void OnEnable()
    {
        questManager = (MainQuestManager)target;
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("主线任务管理器", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        // 统计信息
        DrawStatistics();
        
        EditorGUILayout.Space();
        
        // 自动生成设置
        DrawAutoGenerationSettings();
        
        EditorGUILayout.Space();
        
        // 生成配置
        DrawGenerationConfigs();
        
        EditorGUILayout.Space();
        
        // 任务列表
        DrawQuestsList();
        
        EditorGUILayout.Space();
        
        // 调试工具
        DrawDebugTools();

        serializedObject.ApplyModifiedProperties();
    }

    private void DrawStatistics()
    {
        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.LabelField("📊 任务统计", EditorStyles.boldLabel);
        
        if (questManager.AllQuests != null && questManager.AllQuests.Count > 0)
        {
            var stats = questManager.GetQuestStats();
            EditorGUILayout.LabelField($"总任务数: {stats.total}");
            EditorGUILayout.LabelField($"已完成: {stats.completed}");
            EditorGUILayout.LabelField($"完成率: {stats.percentage:F1}%");
            
            var currentQuest = questManager.CurrentQuest;
            if (currentQuest != null)
            {
                EditorGUILayout.LabelField($"当前任务: {currentQuest.questName}");
                EditorGUILayout.LabelField($"进度: {currentQuest.CurrentProgress}/{currentQuest.targetValue}");
            }
            else
            {
                EditorGUILayout.LabelField("当前任务: 全部完成！");
            }
        }
        else
        {
            EditorGUILayout.LabelField("暂无任务数据");
        }
        
        EditorGUILayout.EndVertical();
    }

    private void DrawAutoGenerationSettings()
    {
        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.LabelField("🔧 自动生成设置", EditorStyles.boldLabel);
        
        EditorGUILayout.PropertyField(serializedObject.FindProperty("totalQuestsToGenerate"), 
            new GUIContent("生成任务总数", "要自动生成的任务总数"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("autoGenerateOnStart"), 
            new GUIContent("启动时自动生成", "游戏启动时是否自动生成任务"));
        
        EditorGUILayout.Space();
        
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("🎯 生成所有任务", GUILayout.Height(30)))
        {
            var totalQuestsProp = serializedObject.FindProperty("totalQuestsToGenerate");
            int totalQuests = totalQuestsProp?.intValue ?? 100;
            
            if (EditorUtility.DisplayDialog("确认生成", 
                $"这将清除现有任务并生成 {totalQuests} 个新任务。\n确定要继续吗？", 
                "确定", "取消"))
            {
                questManager.GenerateAllQuests();
                EditorUtility.SetDirty(questManager);
            }
        }
        
        if (GUILayout.Button("🔄 重置所有任务", GUILayout.Height(30)))
        {
            if (EditorUtility.DisplayDialog("确认重置", 
                "这将重置所有任务的进度和状态。\n确定要继续吗？", 
                "确定", "取消"))
            {
                questManager.ResetAllQuests();
                EditorUtility.SetDirty(questManager);
            }
        }
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.EndVertical();
    }

    private void DrawGenerationConfigs()
    {
        EditorGUILayout.BeginVertical("box");
        showGenerationConfigs = EditorGUILayout.Foldout(showGenerationConfigs, "⚙️ 生成配置模板", true);
        
        if (showGenerationConfigs)
        {
            var generationConfigsProp = serializedObject.FindProperty("generationConfigs");
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"配置模板数量: {generationConfigsProp.arraySize}", EditorStyles.miniLabel);
            
            configScrollPos = EditorGUILayout.BeginScrollView(configScrollPos, GUILayout.MaxHeight(300));
            
            for (int i = 0; i < generationConfigsProp.arraySize; i++)
            {
                var configProp = generationConfigsProp.GetArrayElementAtIndex(i);
                
                EditorGUILayout.BeginVertical("helpbox");
                
                var questTypeProp = configProp.FindPropertyRelative("questType");
                EditorGUILayout.PropertyField(questTypeProp, new GUIContent($"配置 {i + 1}: 任务类型"));
                
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PropertyField(configProp.FindPropertyRelative("nameTemplate"), 
                    new GUIContent("名称模板", "使用{0}表示序号"));
                EditorGUILayout.PropertyField(configProp.FindPropertyRelative("descTemplate"), 
                    new GUIContent("描述模板", "使用{0}表示数量，{1}表示类型"));
                EditorGUILayout.EndHorizontal();
                
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PropertyField(configProp.FindPropertyRelative("baseValue"), 
                    new GUIContent("基础数值"));
                EditorGUILayout.PropertyField(configProp.FindPropertyRelative("growthRate"), 
                    new GUIContent("成长率"));
                EditorGUILayout.PropertyField(configProp.FindPropertyRelative("maxValue"), 
                    new GUIContent("最大值"));
                EditorGUILayout.EndHorizontal();
                
                EditorGUILayout.PropertyField(configProp.FindPropertyRelative("baseRewards"), 
                    new GUIContent("基础奖励"), true);
                EditorGUILayout.PropertyField(configProp.FindPropertyRelative("rewardGrowthRate"), 
                    new GUIContent("奖励成长率"));
                
                if (GUILayout.Button("删除配置", GUILayout.Width(80)))
                {
                    generationConfigsProp.DeleteArrayElementAtIndex(i);
                    break;
                }
                
                EditorGUILayout.EndVertical();
                EditorGUILayout.Space();
            }
            
            EditorGUILayout.EndScrollView();
            
            if (GUILayout.Button("+ 添加生成配置"))
            {
                generationConfigsProp.arraySize++;
                var newConfig = generationConfigsProp.GetArrayElementAtIndex(generationConfigsProp.arraySize - 1);
                
                // 设置默认值
                newConfig.FindPropertyRelative("questType").enumValueIndex = 0;
                newConfig.FindPropertyRelative("nameTemplate").stringValue = "任务{0}";
                newConfig.FindPropertyRelative("descTemplate").stringValue = "完成{0}个{1}";
                newConfig.FindPropertyRelative("baseValue").intValue = 1;
                newConfig.FindPropertyRelative("growthRate").floatValue = 1.5f;
                newConfig.FindPropertyRelative("maxValue").intValue = 1000;
                newConfig.FindPropertyRelative("rewardGrowthRate").floatValue = 1.2f;
            }
        }
        
        EditorGUILayout.EndVertical();
    }

    private void DrawQuestsList()
    {
        EditorGUILayout.BeginVertical("box");
        showQuests = EditorGUILayout.Foldout(showQuests, "📋 任务列表", true);
        
        if (showQuests)
        {
            var questsProp = serializedObject.FindProperty("allQuests");
            
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"任务总数: {questsProp.arraySize}", EditorStyles.miniLabel);
            
            if (questsProp.arraySize > 0)
            {
                questScrollPos = EditorGUILayout.BeginScrollView(questScrollPos, GUILayout.MaxHeight(400));
                
                for (int i = 0; i < questsProp.arraySize; i++)
                {
                    var questProp = questsProp.GetArrayElementAtIndex(i);
                    DrawQuestItem(questProp, i);
                }
                
                EditorGUILayout.EndScrollView();
            }
            else
            {
                EditorGUILayout.HelpBox("暂无任务。点击'生成所有任务'来创建任务。", MessageType.Info);
            }
            
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("+ 手动添加任务"))
            {
                questsProp.arraySize++;
                var newQuest = questsProp.GetArrayElementAtIndex(questsProp.arraySize - 1);
                
                // 设置默认值
                newQuest.FindPropertyRelative("questID").intValue = questsProp.arraySize - 1;
                newQuest.FindPropertyRelative("questName").stringValue = $"任务{questsProp.arraySize}";
                newQuest.FindPropertyRelative("questDescription").stringValue = "完成指定目标";
                newQuest.FindPropertyRelative("targetValue").intValue = 1;
                newQuest.FindPropertyRelative("requiredQuestID").intValue = questsProp.arraySize > 1 ? questsProp.arraySize - 2 : -1;
            }
            
            if (questsProp.arraySize > 0 && GUILayout.Button("清空所有任务"))
            {
                if (EditorUtility.DisplayDialog("确认清空", 
                    "这将删除所有任务数据。\n确定要继续吗？", 
                    "确定", "取消"))
                {
                    questsProp.ClearArray();
                }
            }
            EditorGUILayout.EndHorizontal();
        }
        
        EditorGUILayout.EndVertical();
    }

    private void DrawQuestItem(SerializedProperty questProp, int index)
    {
        var questNameProp = questProp.FindPropertyRelative("questName");
        var questTypeProp = questProp.FindPropertyRelative("questType");
        var targetValueProp = questProp.FindPropertyRelative("targetValue");
        var currentProgressProp = questProp.FindPropertyRelative("currentProgress");
        var isCompletedProp = questProp.FindPropertyRelative("isCompleted");
        var isUnlockedProp = questProp.FindPropertyRelative("isUnlocked");
        
        // 根据状态设置颜色
        Color originalColor = GUI.backgroundColor;
        if (isCompletedProp.boolValue)
        {
            GUI.backgroundColor = Color.green;
        }
        else if (isUnlockedProp.boolValue)
        {
            GUI.backgroundColor = Color.yellow;
        }
        else
        {
            GUI.backgroundColor = Color.gray;
        }
        
        EditorGUILayout.BeginVertical("helpbox");
        GUI.backgroundColor = originalColor;
        
        // 任务标题行
        EditorGUILayout.BeginHorizontal();
        string statusIcon = isCompletedProp.boolValue ? "✅" : (isUnlockedProp.boolValue ? "🔓" : "🔒");
        EditorGUILayout.LabelField($"{statusIcon} 任务 {index}", EditorStyles.boldLabel, GUILayout.Width(80));
        
        EditorGUILayout.PropertyField(questNameProp, GUIContent.none);
        
        if (GUILayout.Button("删除", GUILayout.Width(50)))
        {
            var questsProp = serializedObject.FindProperty("allQuests");
            questsProp.DeleteArrayElementAtIndex(index);
            return;
        }
        EditorGUILayout.EndHorizontal();
        
        // 任务详情
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.PropertyField(questTypeProp, new GUIContent("类型"), GUILayout.Width(150));
        EditorGUILayout.PropertyField(targetValueProp, new GUIContent("目标"), GUILayout.Width(100));
        EditorGUILayout.LabelField($"进度: {currentProgressProp.intValue}/{targetValueProp.intValue}", GUILayout.Width(100));
        EditorGUILayout.EndHorizontal();
        
        // 描述
        EditorGUILayout.PropertyField(questProp.FindPropertyRelative("questDescription"), 
            new GUIContent("描述"));
        
        // 奖励
        var rewardsProp = questProp.FindPropertyRelative("rewards");
        if (rewardsProp.arraySize > 0)
        {
            EditorGUILayout.LabelField($"奖励 ({rewardsProp.arraySize}个):", EditorStyles.miniLabel);
            for (int r = 0; r < rewardsProp.arraySize; r++)
            {
                var rewardProp = rewardsProp.GetArrayElementAtIndex(r);
                var rewardTypeProp = rewardProp.FindPropertyRelative("rewardType");
                var amountProp = rewardProp.FindPropertyRelative("amount");
                EditorGUILayout.LabelField($"  • {rewardTypeProp.enumDisplayNames[rewardTypeProp.enumValueIndex]} x{amountProp.intValue}", 
                    EditorStyles.miniLabel);
            }
        }
        
        // 运行时控制按钮
        if (Application.isPlaying)
        {
            EditorGUILayout.BeginHorizontal();
            
            if (!isUnlockedProp.boolValue && GUILayout.Button("解锁", GUILayout.Width(60)))
            {
                questManager.UnlockQuest(index);
            }
            
            if (isUnlockedProp.boolValue && !isCompletedProp.boolValue)
            {
                if (GUILayout.Button("完成", GUILayout.Width(60)))
                {
                    questManager.CompleteQuest(index);
                }
                
                if (GUILayout.Button("+1进度", GUILayout.Width(80)))
                {
                    questManager.UpdateQuestProgress(questTypeProp.enumValueIndex == 0 ? QuestType.DigTreasures : (QuestType)questTypeProp.enumValueIndex, 1);
                }
            }
            
            if (isCompletedProp.boolValue && GUILayout.Button("领取奖励", GUILayout.Width(80)))
            {
                questManager.ClaimReward(index);
            }
            
            EditorGUILayout.EndHorizontal();
        }
        
        EditorGUILayout.EndVertical();
        EditorGUILayout.Space();
    }

    private void DrawDebugTools()
    {
        EditorGUILayout.BeginVertical("box");
        showDebugTools = EditorGUILayout.Foldout(showDebugTools, "🔧 调试工具", true);
        
        if (showDebugTools)
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty("enableDebugLogs"), 
                new GUIContent("启用调试日志"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("currentQuestIndex"), 
                new GUIContent("当前任务索引"));
            
            if (Application.isPlaying)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("运行时测试", EditorStyles.boldLabel);
                
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("模拟挖宝"))
                {
                    questManager.UpdateQuestProgress(QuestType.DigTreasures, 1);
                }
                if (GUILayout.Button("模拟收金币"))
                {
                    questManager.UpdateQuestProgress(QuestType.CollectGold, 1000);
                }
                if (GUILayout.Button("模拟升级"))
                {
                    questManager.UpdateQuestProgress(QuestType.UpgradeTreasures, 1);
                }
                EditorGUILayout.EndHorizontal();
                
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("存档管理", EditorStyles.boldLabel);
                
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("清除存档"))
                {
                    if (EditorUtility.DisplayDialog("确认清除存档", 
                        "这将删除所有任务进度存档数据。\n确定要继续吗？", 
                        "确定", "取消"))
                    {
                        questManager.ClearQuestSaveData();
                    }
                }
                
                if (GUILayout.Button("查看存档"))
                {
                    string saveData = UnityEngine.PlayerPrefs.GetString("MainQuestProgress", "无存档数据");
                    EditorUtility.DisplayDialog("任务存档数据", saveData, "确定");
                }
                EditorGUILayout.EndHorizontal();
            }
        }
        
        EditorGUILayout.EndVertical();
    }
}
