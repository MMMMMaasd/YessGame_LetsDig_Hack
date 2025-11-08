using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

[CustomEditor(typeof(LandConfig))]
public class LandConfigEditor : Editor
{
    private SerializedProperty treasureDropsProp;
    private SerializedProperty itemDropsProp;
    private SerializedProperty levelDataListProp;
    private bool showTreasureDrops = true;
    private bool showItemDrops = true;
    private bool showLandUnitLayout = true;
    private bool showLevelConfig = true;
    private Vector2 scrollPosition;

    void OnEnable()
    {
        treasureDropsProp = serializedObject.FindProperty("treasureDrops");
        itemDropsProp = serializedObject.FindProperty("itemDrops");
        levelDataListProp = serializedObject.FindProperty("levelDataList");
    }
    
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        LandConfig landConfig = (LandConfig)target;

        // 绘制基础属性（排除treasureDrops、itemDrops、landUnitGridCells和levelDataList）
        DrawPropertiesExcluding(serializedObject, "treasureDrops", "itemDrops", "landUnitGridCells", "levelDataList");
        
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        EditorGUILayout.Space();
        
        // 地块等级经验配置
        showLevelConfig = EditorGUILayout.Foldout(showLevelConfig, "🎯 地块等级经验配置", true);
        if (showLevelConfig)
        {
            EditorGUI.indentLevel++;
            DrawLevelConfigEditor(landConfig);
            EditorGUI.indentLevel--;
        }
        
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        EditorGUILayout.Space();
        
        // 地块单元布局可视化编辑器
        showLandUnitLayout = EditorGUILayout.Foldout(showLandUnitLayout, "地块单元布局 (可视化编辑)", true);
        if (showLandUnitLayout)
        {
            EditorGUI.indentLevel++;
            DrawLandUnitLayoutEditor(landConfig);
            EditorGUI.indentLevel--;
        }
        
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        EditorGUILayout.Space();
        
        // 自定义绘制宝物抽取配置
        showTreasureDrops = EditorGUILayout.Foldout(showTreasureDrops, "宝物抽取配置 (表驱动)", true);
        if (showTreasureDrops)
        {
            EditorGUI.indentLevel++;
            DrawTreasureDropsConfig();
            EditorGUI.indentLevel--;
        }
        
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        EditorGUILayout.Space();
        
        // 自定义绘制物品掉落配置
        showItemDrops = EditorGUILayout.Foldout(showItemDrops, "物品掉落配置 (表驱动)", true);
        if (showItemDrops)
        {
            EditorGUI.indentLevel++;
            DrawItemDropsConfig();
            EditorGUI.indentLevel--;
        }

        // 配置验证和状态显示
        EditorGUILayout.Space();
        DrawConfigValidation(landConfig);
        
        serializedObject.ApplyModifiedProperties();
    }

    private void DrawLevelConfigEditor(LandConfig landConfig)
    {
        EditorGUILayout.BeginVertical("box");
        
        // 使用自定义配置开关
        SerializedProperty useCustomProp = serializedObject.FindProperty("useCustomLevelConfig");
        EditorGUILayout.PropertyField(useCustomProp, new GUIContent("使用自定义等级配置"));
        
        if (!useCustomProp.boolValue)
        {
            EditorGUILayout.HelpBox("当前使用全局默认等级配置。勾选上方选项以自定义此地块的等级经验曲线。", MessageType.Info);
            EditorGUILayout.EndVertical();
            return;
        }
        
        EditorGUILayout.Space();
        
        // 基础配置
        SerializedProperty baseExpProp = serializedObject.FindProperty("baseExpPerDig");
        SerializedProperty maxLevelProp = serializedObject.FindProperty("maxLevel");
        
        EditorGUILayout.PropertyField(baseExpProp, new GUIContent("每次挖掘基础经验"));
        EditorGUILayout.PropertyField(maxLevelProp, new GUIContent("最大等级"));
        
        EditorGUILayout.Space();
        
        // 等级配置操作按钮
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("等级配置操作:", GUILayout.Width(100));
        
        if (GUILayout.Button("初始化默认配置", GUILayout.Width(120)))
        {
            landConfig.InitializeDefaultLevelConfig();
            EditorUtility.SetDirty(landConfig);
        }
        
        if (GUILayout.Button("清空配置", GUILayout.Width(80)))
        {
            if (EditorUtility.DisplayDialog("确认", "确定要清空所有等级配置吗？", "确定", "取消"))
            {
                levelDataListProp.ClearArray();
                EditorUtility.SetDirty(landConfig);
            }
        }
        
        if (GUILayout.Button("添加等级", GUILayout.Width(80)))
        {
            levelDataListProp.arraySize++;
            var newElement = levelDataListProp.GetArrayElementAtIndex(levelDataListProp.arraySize - 1);
            
            // 设置默认值
            newElement.FindPropertyRelative("level").intValue = levelDataListProp.arraySize;
            newElement.FindPropertyRelative("requiredExp").intValue = (levelDataListProp.arraySize - 1) * (levelDataListProp.arraySize - 1) * 50;
            newElement.FindPropertyRelative("displayName").stringValue = $"{levelDataListProp.arraySize}级地块";
            newElement.FindPropertyRelative("treasureDropRateBonus").floatValue = (levelDataListProp.arraySize - 1) * 0.05f;
            newElement.FindPropertyRelative("highQualityTreasureBonus").floatValue = (levelDataListProp.arraySize - 1) * 0.02f;
            newElement.FindPropertyRelative("itemDropRateBonus").floatValue = (levelDataListProp.arraySize - 1) * 0.03f;
            newElement.FindPropertyRelative("rarityUpgradeChance").floatValue = (levelDataListProp.arraySize - 1) * 0.01f;
            
            EditorUtility.SetDirty(landConfig);
        }
        
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.Space();
        
        // 等级配置列表
        EditorGUILayout.LabelField($"等级配置列表 (共 {levelDataListProp.arraySize} 级):", EditorStyles.boldLabel);
        
        if (levelDataListProp.arraySize == 0)
        {
            EditorGUILayout.HelpBox("没有配置等级数据。点击\"初始化默认配置\"来创建默认的等级配置。", MessageType.Warning);
        }
        else
        {
            // 直接显示所有等级配置
            for (int i = 0; i < levelDataListProp.arraySize; i++)
            {
                DrawLevelDataElement(levelDataListProp.GetArrayElementAtIndex(i), i);
            }
            
            // 显示经验曲线预览
            DrawExpCurvePreview(landConfig);
        }
        
        EditorGUILayout.EndVertical();
    }
    
    private void DrawLevelDataElement(SerializedProperty element, int index)
    {
        EditorGUILayout.BeginVertical("box");
        
        // 紧凑的标题行：等级、经验、删除按钮
        EditorGUILayout.BeginHorizontal();
        SerializedProperty levelProp = element.FindPropertyRelative("level");
        SerializedProperty displayNameProp = element.FindPropertyRelative("displayName");
        
        EditorGUILayout.LabelField($"Lv.{levelProp.intValue}", EditorStyles.boldLabel, GUILayout.Width(40));
        EditorGUILayout.PropertyField(element.FindPropertyRelative("requiredExp"), GUIContent.none, GUILayout.Width(80));
        EditorGUILayout.LabelField("经验", GUILayout.Width(30));
        
        if (GUILayout.Button("×", GUILayout.Width(25)))
        {
            levelDataListProp.DeleteArrayElementAtIndex(index);
            return;
        }
        EditorGUILayout.EndHorizontal();
        
        // 简化的加成效果（单行显示）
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("等级加成:", GUILayout.Width(60));
        EditorGUILayout.PropertyField(element.FindPropertyRelative("levelBonus"), GUIContent.none, GUILayout.Width(80));
        EditorGUILayout.LabelField("%", GUILayout.Width(20));
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.EndVertical();
    }
    
    private void DrawExpCurvePreview(LandConfig landConfig)
    {
        if (landConfig.levelDataList == null || landConfig.levelDataList.Count == 0)
            return;
            
        EditorGUILayout.Space();
        if (GUILayout.Button(showPreview ? "隐藏预览" : "显示预览"))
        {
            showPreview = !showPreview;
        }
        
        if (!showPreview) return;
        
        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.LabelField($"经验曲线预览 (共{landConfig.levelDataList.Count}级)", EditorStyles.boldLabel);
        
        // 只显示前5级的紧凑预览
        int maxDisplay = Mathf.Min(landConfig.levelDataList.Count, 5);
        for (int i = 0; i < maxDisplay; i++)
        {
            var levelData = landConfig.levelDataList.OrderBy(l => l.level).ElementAt(i);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField($"Lv.{levelData.level}", GUILayout.Width(40));
            EditorGUILayout.LabelField($"{levelData.requiredExp}经验", GUILayout.Width(70));
            EditorGUILayout.LabelField($"加成+{(levelData.levelBonus * 100):F1}%", GUILayout.Width(100));
            EditorGUILayout.EndHorizontal();
        }
        
        if (landConfig.levelDataList.Count > 5)
        {
            EditorGUILayout.LabelField("...", EditorStyles.miniLabel);
        }
        
        EditorGUILayout.EndVertical();
    }
    
    private bool showPreview = false;

    private void DrawLandUnitLayoutEditor(LandConfig landConfig)
    {
        EditorGUILayout.BeginVertical("box");
        
        // 布局控制按钮
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("布局操作:", GUILayout.Width(80));
        
        if (GUILayout.Button("初始化布局", GUILayout.Width(80)))
        {
            landConfig.InitializeLandUnitLayout();
            EditorUtility.SetDirty(landConfig);
        }
        
        if (GUILayout.Button("清空布局", GUILayout.Width(80)))
        {
            if (EditorUtility.DisplayDialog("确认", "确定要清空所有地块单元吗？", "确定", "取消"))
            {
                landConfig.ClearAllLandUnits();
                EditorUtility.SetDirty(landConfig);
            }
        }
        
        if (GUILayout.Button("随机布局", GUILayout.Width(80)))
        {
            RandomizeLandUnitLayout(landConfig);
            EditorUtility.SetDirty(landConfig);
        }
        
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.Space();
        
        // 显示网格信息
        EditorGUILayout.LabelField($"网格尺寸: {landConfig.cols} x {landConfig.rows} ({landConfig.cols * landConfig.rows} 格子)");
        EditorGUILayout.LabelField($"已配置地块单元: {(landConfig.landUnitGridCells?.Count ?? 0)} 个");
        
        EditorGUILayout.Space();
        
        // 可视化网格编辑器
        if (landConfig.rows > 0 && landConfig.cols > 0)
        {
            DrawVisualGrid(landConfig);
        }
        else
        {
            EditorGUILayout.HelpBox("请先设置有效的行列数", MessageType.Warning);
        }
        
        EditorGUILayout.EndVertical();
    }

    private void DrawVisualGrid(LandConfig landConfig)
    {
        EditorGUILayout.LabelField("可视化网格编辑器 (拖拽LandUnit到格子中):", EditorStyles.boldLabel);
        
        // 滚动视图，以防网格太大
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.MaxHeight(400));
        
        float cellSize = 60f;
        float gridWidth = landConfig.cols * cellSize;
        float gridHeight = landConfig.rows * cellSize;
        
        Rect gridRect = GUILayoutUtility.GetRect(gridWidth, gridHeight);
        
        // 绘制网格背景
        EditorGUI.DrawRect(gridRect, new Color(0.3f, 0.3f, 0.3f, 0.2f));
        
        // 绘制网格线
        Handles.BeginGUI();
        Handles.color = Color.gray;
        
        // 垂直线
        for (int x = 0; x <= landConfig.cols; x++)
        {
            float xPos = gridRect.x + x * cellSize;
            Handles.DrawLine(new Vector2(xPos, gridRect.y), new Vector2(xPos, gridRect.y + gridHeight));
        }
        
        // 水平线
        for (int y = 0; y <= landConfig.rows; y++)
        {
            float yPos = gridRect.y + y * cellSize;
            Handles.DrawLine(new Vector2(gridRect.x, yPos), new Vector2(gridRect.x + gridWidth, yPos));
        }
        
        Handles.EndGUI();
        
        // 绘制每个格子
        for (int y = 0; y < landConfig.rows; y++)
        {
            for (int x = 0; x < landConfig.cols; x++)
            {
                Rect cellRect = new Rect(
                    gridRect.x + x * cellSize + 2,
                    gridRect.y + y * cellSize + 2,
                    cellSize - 4,
                    cellSize - 4
                );
                
                // 获取当前格子的LandUnit
                LandUnit currentLandUnit = landConfig.GetLandUnitAt(x, y);
                
                // 绘制格子内容
                EditorGUI.BeginChangeCheck();
                LandUnit newLandUnit = (LandUnit)EditorGUI.ObjectField(cellRect, currentLandUnit, typeof(LandUnit), false);
                
                if (EditorGUI.EndChangeCheck())
                {
                    landConfig.SetLandUnitAt(x, y, newLandUnit);
                    EditorUtility.SetDirty(landConfig);
                }
                
                // 显示坐标标签
                if (currentLandUnit != null)
                {
                    Rect labelRect = new Rect(cellRect.x, cellRect.y - 15, cellRect.width, 15);
                    EditorGUI.LabelField(labelRect, $"({x},{y})", EditorStyles.miniLabel);
                }
            }
        }
        
        EditorGUILayout.EndScrollView();
        
        // 操作提示
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(
            "操作说明:\n" +
            "• 直接拖拽LandUnit资产到格子中\n" +
            "• 设置为None可清空格子\n" +
            "• 格子上方显示坐标(x,y)\n" +
            "• 支持撤销/重做操作",
            MessageType.Info);
    }

    private void RandomizeLandUnitLayout(LandConfig landConfig)
    {
        // 获取所有可用的LandUnit资产
        string[] guids = AssetDatabase.FindAssets("t:LandUnit");
        List<LandUnit> availableLandUnits = new List<LandUnit>();
        
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            LandUnit landUnit = AssetDatabase.LoadAssetAtPath<LandUnit>(path);
            if (landUnit != null)
            {
                availableLandUnits.Add(landUnit);
            }
        }
        
        if (availableLandUnits.Count == 0)
        {
            EditorUtility.DisplayDialog("提示", "没有找到可用的LandUnit资产", "确定");
            return;
        }
        
        // 随机分配LandUnit到格子中
        landConfig.ClearAllLandUnits();
        
        for (int x = 0; x < landConfig.cols; x++)
        {
            for (int y = 0; y < landConfig.rows; y++)
            {
                // 50%概率放置LandUnit
                if (Random.value > 0.5f)
                {
                    LandUnit randomLandUnit = availableLandUnits[Random.Range(0, availableLandUnits.Count)];
                    landConfig.SetLandUnitAt(x, y, randomLandUnit);
                }
            }
        }
        
        Debug.Log($"为地块 {landConfig.landName} 随机生成了布局");
    }

    private void DrawTreasureDropsConfig()
    {
        EditorGUILayout.BeginVertical("box");
        
        // 显示数组大小控制
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("宝物数量:", GUILayout.Width(80));
        int newSize = EditorGUILayout.IntField(treasureDropsProp.arraySize);
        if (newSize != treasureDropsProp.arraySize)
        {
            treasureDropsProp.arraySize = newSize;
        }
        
        if (GUILayout.Button("添加宝物", GUILayout.Width(80)))
        {
            treasureDropsProp.arraySize++;
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();

        // 绘制每个宝物配置
        for (int i = 0; i < treasureDropsProp.arraySize; i++)
        {
            SerializedProperty element = treasureDropsProp.GetArrayElementAtIndex(i);
            DrawTreasureDropElement(element, i);
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawTreasureDropElement(SerializedProperty element, int index)
    {
        EditorGUILayout.BeginVertical("box");
        
        // 标题和删除按钮
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"宝物 {index + 1}", EditorStyles.boldLabel);
        if (GUILayout.Button("删除", GUILayout.Width(50)))
        {
            treasureDropsProp.DeleteArrayElementAtIndex(index);
            return;
        }
        EditorGUILayout.EndHorizontal();

        // 获取子属性
        SerializedProperty treasureIDProp = element.FindPropertyRelative("treasureID");
        SerializedProperty probabilityProp = element.FindPropertyRelative("probability");

        // 宝物ID手动输入
        EditorGUILayout.BeginHorizontal();
            EditorGUI.BeginChangeCheck();
        string newTreasureID = EditorGUILayout.TextField("宝物ID (手动输入)", treasureIDProp.stringValue);
            if (EditorGUI.EndChangeCheck())
            {
            treasureIDProp.stringValue = newTreasureID;
        }
        
        // 快速输入按钮
        if (GUILayout.Button("常用", GUILayout.Width(50)))
        {
            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent("T_tongqian (开元通宝)"), false, () => { treasureIDProp.stringValue = "T_tongqian"; });
            menu.AddItem(new GUIContent("T_SilverBracelet (木剑)"), false, () => { treasureIDProp.stringValue = "T_SilverBracelet"; });
            menu.AddItem(new GUIContent("T_CyanJadeRing (木质宝盒)"), false, () => { treasureIDProp.stringValue = "T_CyanJadeRing"; });
            menu.ShowAsContext();
        }
        EditorGUILayout.EndHorizontal();

        // 实时验证宝物ID是否存在
        if (!string.IsNullOrEmpty(treasureIDProp.stringValue))
        {
            bool isValidID = IsValidTreasureID(treasureIDProp.stringValue);
            
            EditorGUI.indentLevel++;
            if (isValidID)
            {
                EditorGUILayout.LabelField("✅ 宝物ID有效:", treasureIDProp.stringValue, EditorStyles.helpBox);
                
                // 显示宝物详细信息
                var treasureInfo = GetTreasureInfo(treasureIDProp.stringValue);
                if (!string.IsNullOrEmpty(treasureInfo))
                {
                    EditorGUILayout.LabelField("宝物信息:", treasureInfo, EditorStyles.miniLabel);
                }
            }
            else
            {
                EditorGUILayout.LabelField("❌ 宝物ID无效:", treasureIDProp.stringValue, EditorStyles.helpBox);
                EditorGUILayout.HelpBox("此宝物ID在CSV配置中不存在，请检查拼写或更新配置", MessageType.Error);
            }
            EditorGUI.indentLevel--;
        }
        else
        {
            EditorGUILayout.HelpBox("请输入宝物ID (例如: T_tongqian, T_SilverBracelet)", MessageType.Info);
        }

        // 概率设置
        EditorGUILayout.PropertyField(probabilityProp, new GUIContent("抽取概率 (0.0-1.0)"));
        
        // 概率验证和提示
        if (probabilityProp.floatValue < 0f || probabilityProp.floatValue > 1f)
        {
            EditorGUILayout.HelpBox("概率应该在0.0到1.0之间", MessageType.Warning);
            }
            
            EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }
        
    private void DrawItemDropsConfig()
    {
        EditorGUILayout.BeginVertical("box");
        
        // 显示数组大小控制
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("物品数量:", GUILayout.Width(80));
        int newSize = EditorGUILayout.IntField(itemDropsProp.arraySize);
        if (newSize != itemDropsProp.arraySize)
        {
            itemDropsProp.arraySize = newSize;
        }
        
        if (GUILayout.Button("添加物品", GUILayout.Width(80)))
        {
            itemDropsProp.arraySize++;
        }
        EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();

        // 绘制每个物品配置
        for (int i = 0; i < itemDropsProp.arraySize; i++)
        {
            SerializedProperty element = itemDropsProp.GetArrayElementAtIndex(i);
            DrawItemDropElement(element, i);
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawItemDropElement(SerializedProperty element, int index)
    {
        EditorGUILayout.BeginVertical("box");
        
        // 标题和删除按钮
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField($"物品 {index + 1}", EditorStyles.boldLabel);
        if (GUILayout.Button("删除", GUILayout.Width(50)))
        {
            itemDropsProp.DeleteArrayElementAtIndex(index);
            return;
        }
        EditorGUILayout.EndHorizontal();

        // 获取子属性
        SerializedProperty itemIDProp = element.FindPropertyRelative("itemID");
        SerializedProperty probabilityProp = element.FindPropertyRelative("probability");

        // 物品ID手动输入
        EditorGUILayout.BeginHorizontal();
        EditorGUI.BeginChangeCheck();
        int newItemID = EditorGUILayout.IntField("物品ID (手动输入)", itemIDProp.intValue);
        if (EditorGUI.EndChangeCheck())
        {
            itemIDProp.intValue = newItemID;
        }
        
        // 快速输入按钮
        if (GUILayout.Button("常用", GUILayout.Width(50)))
        {
            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent("1 - 地契"), false, () => { itemIDProp.intValue = 1; });
            menu.AddItem(new GUIContent("12 - 炫灵魂珠碎片"), false, () => { itemIDProp.intValue = 12; });
            menu.AddItem(new GUIContent("13 - 淬灵髓液"), false, () => { itemIDProp.intValue = 13; });
            menu.AddItem(new GUIContent("99 - 暂时卡"), false, () => { itemIDProp.intValue = 99; });
            menu.ShowAsContext();
        }
        EditorGUILayout.EndHorizontal();

        // 实时验证物品ID是否存在
        if (itemIDProp.intValue > 0)
        {
            bool isValidID = IsValidItemID(itemIDProp.intValue);
            
            EditorGUI.indentLevel++;
            if (isValidID)
            {
                EditorGUILayout.LabelField("✅ 物品ID有效:", $"ID: {itemIDProp.intValue}", EditorStyles.helpBox);
                
                // 显示物品详细信息
                var itemInfo = GetItemInfo(itemIDProp.intValue);
                if (!string.IsNullOrEmpty(itemInfo))
                {
                    EditorGUILayout.LabelField("物品信息:", itemInfo, EditorStyles.miniLabel);
                }
            }
            else
            {
                EditorGUILayout.LabelField("❌ 物品ID无效:", $"ID: {itemIDProp.intValue}", EditorStyles.helpBox);
                EditorGUILayout.HelpBox("此物品ID在CSV配置中不存在，请检查拼写或更新配置", MessageType.Error);
            }
            EditorGUI.indentLevel--;
        }
        else
        {
            EditorGUILayout.HelpBox("请输入物品ID (例如: 1, 12, 13)", MessageType.Info);
        }

        // 显示固定掉落数量
        EditorGUILayout.LabelField("掉落数量: 固定1个", EditorStyles.miniLabel);

        // 概率设置
        EditorGUILayout.PropertyField(probabilityProp, new GUIContent("掉落概率 (0.0-1.0)"));
        
        // 概率验证和提示
        if (probabilityProp.floatValue < 0f || probabilityProp.floatValue > 1f)
        {
            EditorGUILayout.HelpBox("概率应该在0.0到1.0之间", MessageType.Warning);
        }

        EditorGUILayout.EndVertical();
            EditorGUILayout.Space();
        }

    private void DrawConfigValidation(LandConfig landConfig)
    {
        EditorGUILayout.BeginVertical("box");
        EditorGUILayout.LabelField("配置验证", EditorStyles.boldLabel);
        
        var issues = landConfig.GetConfigIssues();
        
        if (issues.Count == 0)
        {
            EditorGUILayout.HelpBox("✅ 配置验证通过", MessageType.Info);
        }
        else
        {
            EditorGUILayout.HelpBox($"❌ 发现 {issues.Count} 个配置问题:", MessageType.Warning);
            foreach (var issue in issues)
            {
                EditorGUILayout.LabelField($"• {issue}", EditorStyles.helpBox);
            }
        }
        
        EditorGUILayout.EndVertical();
    }


    private bool IsValidTreasureID(string treasureID)
    {
        if (string.IsNullOrEmpty(treasureID))
            return false;

        // 优先从ConfigManager检查
        if (ConfigSystem.ConfigManager.Instance != null && ConfigSystem.ConfigManager.Instance.IsLoaded)
        {
            var treasureConfig = ConfigSystem.ConfigManager.Instance.GetTreasureConfigByName(treasureID);
            return treasureConfig != null;
        }

        // Editor模式下直接从JSON文件验证
        try
        {
            string jsonPath = System.IO.Path.Combine(Application.streamingAssetsPath, "Config", "Treasure.json");
            if (System.IO.File.Exists(jsonPath))
            {
                string jsonContent = System.IO.File.ReadAllText(jsonPath);
                var treasureConfigs = JsonUtility.FromJson<ConfigSystem.JsonArrayWrapper<ConfigSystem.TreasureConfig>>("{\"items\":" + jsonContent + "}");
                
                if (treasureConfigs != null && treasureConfigs.items != null)
                {
                    for (int i = 0; i < treasureConfigs.items.Length; i++)
                    {
                        if (treasureConfigs.items[i].Name == treasureID)
                            return true;
                    }
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[LandConfigEditor] 验证宝物ID失败: {e.Message}");
        }

        // 回退到TreasureDatabase检查
        if (TreasureDatabase.Instance != null)
        {
            return TreasureDatabase.Instance.GetTreasureByID(treasureID) != null;
        }

        return false;
    }

    private string GetTreasureInfo(string treasureID)
    {
        if (string.IsNullOrEmpty(treasureID))
            return "";

        // 优先从ConfigManager获取信息
        if (ConfigSystem.ConfigManager.Instance != null && ConfigSystem.ConfigManager.Instance.IsLoaded)
        {
            var treasureConfig = ConfigSystem.ConfigManager.Instance.GetTreasureConfigByName(treasureID);
            if (treasureConfig != null)
            {
                return $"{treasureConfig.DisplayName} ({treasureConfig.Rarity}) - {treasureConfig.Description}";
            }
        }

        // Editor模式下直接从JSON文件获取信息
        try
        {
            string jsonPath = System.IO.Path.Combine(Application.streamingAssetsPath, "Config", "Treasure.json");
            if (System.IO.File.Exists(jsonPath))
            {
                string jsonContent = System.IO.File.ReadAllText(jsonPath);
                var treasureConfigs = JsonUtility.FromJson<ConfigSystem.JsonArrayWrapper<ConfigSystem.TreasureConfig>>("{\"items\":" + jsonContent + "}");
                
                if (treasureConfigs != null && treasureConfigs.items != null)
                {
                    for (int i = 0; i < treasureConfigs.items.Length; i++)
                    {
                        var config = treasureConfigs.items[i];
                        if (config.Name == treasureID)
                        {
                            return $"{config.DisplayName} ({config.Rarity}) - {config.Description}";
                        }
                    }
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[LandConfigEditor] 获取宝物信息失败: {e.Message}");
        }

        return "无法获取宝物信息";
    }

    private bool IsValidItemID(int itemID)
    {
        if (itemID <= 0)
            return false;

        // 优先从ConfigManager检查
        if (ConfigSystem.ConfigManager.Instance != null && ConfigSystem.ConfigManager.Instance.IsLoaded)
        {
            var itemConfig = ConfigSystem.ConfigManager.Instance.GetItemConfig(itemID);
            return itemConfig != null;
        }

        // Editor模式下直接从JSON文件验证
        try
        {
            string jsonPath = System.IO.Path.Combine(Application.streamingAssetsPath, "Config", "Item.json");
            if (System.IO.File.Exists(jsonPath))
            {
                string jsonContent = System.IO.File.ReadAllText(jsonPath);
                var itemConfigs = JsonUtility.FromJson<ConfigSystem.JsonArrayWrapper<ConfigSystem.ItemConfig>>("{\"items\":" + jsonContent + "}");
                
                if (itemConfigs != null && itemConfigs.items != null)
                {
                    for (int i = 0; i < itemConfigs.items.Length; i++)
                    {
                        if (itemConfigs.items[i].ID == itemID)
                            return true;
                    }
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[LandConfigEditor] 验证物品ID失败: {e.Message}");
        }

        return false;
    }

    private string GetItemInfo(int itemID)
    {
        if (itemID <= 0)
            return "";

        // 优先从ConfigManager获取信息
        if (ConfigSystem.ConfigManager.Instance != null && ConfigSystem.ConfigManager.Instance.IsLoaded)
        {
            var itemConfig = ConfigSystem.ConfigManager.Instance.GetItemConfig(itemID);
            if (itemConfig != null)
            {
                return $"{itemConfig.DisplayName} ({itemConfig.Rarity}) - {itemConfig.Description}";
            }
        }

        // Editor模式下直接从JSON文件获取信息
        try
        {
            string jsonPath = System.IO.Path.Combine(Application.streamingAssetsPath, "Config", "Item.json");
            if (System.IO.File.Exists(jsonPath))
            {
                string jsonContent = System.IO.File.ReadAllText(jsonPath);
                var itemConfigs = JsonUtility.FromJson<ConfigSystem.JsonArrayWrapper<ConfigSystem.ItemConfig>>("{\"items\":" + jsonContent + "}");
                
                if (itemConfigs != null && itemConfigs.items != null)
                {
                    for (int i = 0; i < itemConfigs.items.Length; i++)
                    {
                        var config = itemConfigs.items[i];
                        if (config.ID == itemID)
                        {
                            return $"{config.DisplayName} ({config.Rarity}) - {config.Description}";
                        }
                    }
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[LandConfigEditor] 获取物品信息失败: {e.Message}");
        }

        return "无法获取物品信息";
    }
}