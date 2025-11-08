using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

[CustomPropertyDrawer(typeof(GameConfig.LandGradeConfig))]
public class LandGradeConfigEditor : PropertyDrawer
{
    private Dictionary<string, int[,]> customLayouts = new Dictionary<string, int[,]>();
    private Dictionary<string, Vector2Int> layoutSizes = new Dictionary<string, Vector2Int>();
    
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);
        
        // 获取属性
        SerializedProperty landIDProp = property.FindPropertyRelative("landID");
        SerializedProperty landNameProp = property.FindPropertyRelative("landName");
        SerializedProperty rowsProp = property.FindPropertyRelative("rows");
        SerializedProperty colsProp = property.FindPropertyRelative("cols");
        SerializedProperty priceProp = property.FindPropertyRelative("price");

        SerializedProperty minObjectCountProp = property.FindPropertyRelative("minObjectCount");
        SerializedProperty maxObjectCountProp = property.FindPropertyRelative("maxObjectCount");
        SerializedProperty treasureDropsProp = property.FindPropertyRelative("treasureDrops");
        SerializedProperty useCustomLayoutProp = property.FindPropertyRelative("useCustomLayout");
        SerializedProperty customLayoutArrayProp = property.FindPropertyRelative("customLayoutArray");
        SerializedProperty layoutWidthProp = property.FindPropertyRelative("layoutWidth");
        SerializedProperty layoutHeightProp = property.FindPropertyRelative("layoutHeight");
        SerializedProperty landIconProp = property.FindPropertyRelative("landIcon");
        SerializedProperty landBackgroundProp = property.FindPropertyRelative("landBackground");
        
        // 检查必要属性是否存在
        if (landIDProp == null || rowsProp == null || colsProp == null || priceProp == null)
        {
            EditorGUI.LabelField(position, "Error: Required properties not found!");
            EditorGUI.EndProperty();
            return;
        }
        
        // 计算布局
        float lineHeight = EditorGUIUtility.singleLineHeight;
        float spacing = EditorGUIUtility.standardVerticalSpacing;
        float currentY = position.y;
        
        // 绘制标题
        Rect titleRect = new Rect(position.x, currentY, position.width, lineHeight);
        string landID = landIDProp.stringValue;
        EditorGUI.LabelField(titleRect, $"Land Grade Config - {landID}", EditorStyles.boldLabel);
        currentY += lineHeight + spacing;
        
        // 绘制基本配置
        Rect landIDRect = new Rect(position.x, currentY, position.width, lineHeight);
        EditorGUI.PropertyField(landIDRect, landIDProp);
        currentY += lineHeight + spacing;
        
        if (landNameProp != null)
        {
            Rect landNameRect = new Rect(position.x, currentY, position.width, lineHeight);
            EditorGUI.PropertyField(landNameRect, landNameProp);
            currentY += lineHeight + spacing;
        }
        
        // 绘制尺寸配置
        Rect sizeRect = new Rect(position.x, currentY, position.width, lineHeight);
        EditorGUI.LabelField(sizeRect, "Size Configuration:", EditorStyles.boldLabel);
        currentY += lineHeight + spacing;
        
        Rect rowsRect = new Rect(position.x, currentY, position.width / 2 - 5, lineHeight);
        Rect colsRect = new Rect(position.x + position.width / 2 + 5, currentY, position.width / 2 - 5, lineHeight);
        EditorGUI.PropertyField(rowsRect, rowsProp);
        EditorGUI.PropertyField(colsRect, colsProp);
        currentY += lineHeight + spacing;
        
        // 绘制价格配置
        Rect priceRect = new Rect(position.x, currentY, position.width, lineHeight);
        EditorGUI.PropertyField(priceRect, priceProp);
        currentY += lineHeight + spacing;
        
        // 绘制宝物数量配置
        Rect treasureConfigLabelRect = new Rect(position.x, currentY, position.width, lineHeight);
        EditorGUI.LabelField(treasureConfigLabelRect, "Treasure Count Configuration:", EditorStyles.boldLabel);
        currentY += lineHeight + spacing;
        
        if (minObjectCountProp != null)
        {
            Rect minObjectCountRect = new Rect(position.x, currentY, position.width / 2 - 5, lineHeight);
            EditorGUI.PropertyField(minObjectCountRect, minObjectCountProp, new GUIContent("Min Count"));
            
            if (maxObjectCountProp != null)
            {
                Rect maxObjectCountRect = new Rect(position.x + position.width / 2 + 5, currentY, position.width / 2 - 5, lineHeight);
                EditorGUI.PropertyField(maxObjectCountRect, maxObjectCountProp, new GUIContent("Max Count"));
                
                // 验证最小值不大于最大值
                if (minObjectCountProp.intValue > maxObjectCountProp.intValue)
                {
                    maxObjectCountProp.intValue = minObjectCountProp.intValue;
                }
                // 确保最小值不小于0
                if (minObjectCountProp.intValue < 0)
                {
                    minObjectCountProp.intValue = 0;
                }
            }
            currentY += lineHeight + spacing;
        }
        else if (maxObjectCountProp != null)
        {
            // 如果只有maxObjectCountProp（向后兼容）
            Rect treasureCountRect = new Rect(position.x, currentY, position.width, lineHeight);
            EditorGUI.PropertyField(treasureCountRect, maxObjectCountProp);
            currentY += lineHeight + spacing;
        }
        
        // 绘制宝物抽取配置 - 使用Unity默认的list绘制
        if (treasureDropsProp != null)
        {
            // 增强属性验证：检查数组是否有效
            bool isArrayValid = true;
            string errorMessage = "";
            
            try
            {
                // 检查数组属性是否有效
                if (!treasureDropsProp.isArray)
                {
                    isArrayValid = false;
                    errorMessage = "TreasureDrops property is not an array!";
                }
                else if (treasureDropsProp.arraySize < 0)
                {
                    isArrayValid = false;
                    errorMessage = "TreasureDrops array size is invalid!";
                }
                else if (treasureDropsProp.arraySize > 0)
                {
                    // 检查数组元素是否有效
                    for (int i = 0; i < treasureDropsProp.arraySize; i++)
                    {
                        var element = treasureDropsProp.GetArrayElementAtIndex(i);
                        if (element == null)
                        {
                            isArrayValid = false;
                            errorMessage = $"TreasureDrops array element at index {i} is null!";
                            break;
                        }
                    }
                }
            }
            catch (System.Exception ex)
            {
                isArrayValid = false;
                errorMessage = $"Error validating TreasureDrops property: {ex.Message}";
            }
            
            Rect treasureDropsRect = new Rect(position.x, currentY, position.width, lineHeight);
            EditorGUI.LabelField(treasureDropsRect, "Treasure Drop Configuration:", EditorStyles.boldLabel);
            currentY += lineHeight + spacing;
            
            if (isArrayValid)
            {
                // 使用try-catch包装PropertyField绘制，防止空引用异常
                try
                {
                    // 使用Unity默认的PropertyField绘制，避免复杂的自定义绘制
                    Rect treasureDropsFieldRect = new Rect(position.x, currentY, position.width, EditorGUI.GetPropertyHeight(treasureDropsProp, true));
                    EditorGUI.PropertyField(treasureDropsFieldRect, treasureDropsProp, true);
                    currentY += EditorGUI.GetPropertyHeight(treasureDropsProp, true) + spacing;
                }
                catch (System.Exception ex)
                {
                    // 如果绘制失败，显示错误信息
                    Rect errorRect = new Rect(position.x, currentY, position.width, lineHeight * 2);
                    EditorGUI.HelpBox(errorRect, $"Failed to draw TreasureDrops property: {ex.Message}", MessageType.Error);
                    currentY += lineHeight * 2 + spacing;
                    
                    // 尝试显示一个简化的数组信息
                    Rect infoRect = new Rect(position.x, currentY, position.width, lineHeight);
                    EditorGUI.LabelField(infoRect, $"Array Size: {treasureDropsProp.arraySize}");
                    currentY += lineHeight + spacing;
                }
            }
            else
            {
                // 显示验证错误信息
                Rect errorRect = new Rect(position.x, currentY, position.width, lineHeight * 2);
                EditorGUI.HelpBox(errorRect, $"TreasureDrops validation failed: {errorMessage}", MessageType.Error);
                currentY += lineHeight * 2 + spacing;
                
                // 显示修复建议
                Rect suggestionRect = new Rect(position.x, currentY, position.width, lineHeight);
                EditorGUI.LabelField(suggestionRect, "Please check the TreasureDrops configuration in the data asset.");
                currentY += lineHeight + spacing;
            }
        }
        
        // 绘制UI显示配置
        Rect uiDisplayRect = new Rect(position.x, currentY, position.width, lineHeight);
        EditorGUI.LabelField(uiDisplayRect, "UI Display Configuration:", EditorStyles.boldLabel);
        currentY += lineHeight + spacing;
        
        if (landIconProp != null)
        {
            Rect landIconRect = new Rect(position.x, currentY, position.width, lineHeight);
            EditorGUI.PropertyField(landIconRect, landIconProp, new GUIContent("Land Icon"));
            currentY += lineHeight + spacing;
        }
        
        if (landBackgroundProp != null)
        {
            Rect landBackgroundRect = new Rect(position.x, currentY, position.width, lineHeight);
            EditorGUI.PropertyField(landBackgroundRect, landBackgroundProp, new GUIContent("Land Background (Optional)"));
            currentY += lineHeight + spacing;
        }
        
        // 绘制自定义布局配置
        if (useCustomLayoutProp != null)
        {
            Rect customLayoutRect = new Rect(position.x, currentY, position.width, lineHeight);
            EditorGUI.LabelField(customLayoutRect, "Custom Layout Configuration:", EditorStyles.boldLabel);
            currentY += lineHeight + spacing;
            
            Rect useCustomRect = new Rect(position.x, currentY, position.width, lineHeight);
            bool previousUseCustom = useCustomLayoutProp.boolValue;
            EditorGUI.PropertyField(useCustomRect, useCustomLayoutProp);
            
            // 如果刚刚勾选了自定义布局，自动应用默认配置
            if (!previousUseCustom && useCustomLayoutProp.boolValue)
            {
                var landIDValue = landIDProp.stringValue;
                var (defaultSize, defaultLayers) = GetDefaultSizeAndLayers(landIDValue);
                
                // 更新尺寸
                rowsProp.intValue = defaultSize.y;
                colsProp.intValue = defaultSize.x;
                
                if (layoutWidthProp != null && layoutHeightProp != null)
                {
                    layoutWidthProp.intValue = defaultSize.x;
                    layoutHeightProp.intValue = defaultSize.y;
                }
                
                // 创建默认布局
                int[,] defaultLayout = new int[defaultSize.x, defaultSize.y];
                for (int x = 0; x < defaultSize.x; x++)
                {
                    for (int y = 0; y < defaultSize.y; y++)
                    {
                        defaultLayout[x, y] = defaultLayers;
                    }
                }
                
                // 应用布局
                if (customLayoutArrayProp != null)
                {
                    ApplyLayoutToProperty(customLayoutArrayProp, layoutWidthProp, layoutHeightProp, defaultLayout);
                }
                
                // 清除缓存，强制重新绘制
                string key = property.propertyPath;
                if (customLayouts.ContainsKey(key))
                    customLayouts.Remove(key);
                if (layoutSizes.ContainsKey(key))
                    layoutSizes.Remove(key);
            }
            
            currentY += lineHeight + spacing;
            
            // 如果启用了自定义布局，显示编辑器
            if (useCustomLayoutProp.boolValue)
            {
                DrawCustomLayoutEditor(new Rect(position.x, currentY, position.width, position.height - currentY + position.y), property, lineHeight, spacing);
            }
        }
        
        EditorGUI.EndProperty();
    }
    
    private void DrawCustomLayoutEditor(Rect position, SerializedProperty property, float lineHeight, float spacing)
    {
        SerializedProperty landIDProp = property.FindPropertyRelative("landID");
        SerializedProperty customLayoutArrayProp = property.FindPropertyRelative("customLayoutArray");
        SerializedProperty layoutWidthProp = property.FindPropertyRelative("layoutWidth");
        SerializedProperty layoutHeightProp = property.FindPropertyRelative("layoutHeight");
        
        // 检查必要属性是否存在
        if (landIDProp == null || customLayoutArrayProp == null || layoutWidthProp == null || layoutHeightProp == null)
        {
            EditorGUI.LabelField(position, "Error: Required custom layout properties not found!");
            return;
        }
        
        string key = property.propertyPath;
        
        // 获取地块ID对应的默认尺寸和挖掘层数
        var landIDValue = landIDProp.stringValue;
        var (defaultSize, defaultLayers) = GetDefaultSizeAndLayers(landIDValue);
        
        // 如果还没有设置尺寸，使用默认尺寸
        if (!layoutSizes.ContainsKey(key))
        {
            layoutSizes[key] = defaultSize;
        }
        
        // 绘制尺寸设置
        Rect sizeRect = new Rect(position.x, position.y, position.width, lineHeight);
        EditorGUI.LabelField(sizeRect, "Layout Size:");
        
        Rect sizeXRect = new Rect(position.x, position.y + lineHeight + spacing, position.width / 2 - 5, lineHeight);
        Rect sizeYRect = new Rect(position.x + position.width / 2 + 5, position.y + lineHeight + spacing, position.width / 2 - 5, lineHeight);
        
        int newSizeX = EditorGUI.IntField(sizeXRect, "Columns", layoutSizes[key].x);
        int newSizeY = EditorGUI.IntField(sizeYRect, "Rows", layoutSizes[key].y);
        
        // 如果尺寸改变了，重新初始化布局
        if (newSizeX != layoutSizes[key].x || newSizeY != layoutSizes[key].y)
        {
            layoutSizes[key] = new Vector2Int(newSizeX, newSizeY);
            if (customLayouts.ContainsKey(key))
            {
                customLayouts.Remove(key);
            }
            
            // 更新序列化属性
            layoutWidthProp.intValue = newSizeX;
            layoutHeightProp.intValue = newSizeY;
        }
        
        // 初始化或获取当前布局
        if (!customLayouts.ContainsKey(key))
        {
            customLayouts[key] = new int[layoutSizes[key].x, layoutSizes[key].y];
            // 用默认挖掘层数填充
            for (int x = 0; x < layoutSizes[key].x; x++)
            {
                for (int y = 0; y < layoutSizes[key].y; y++)
                {
                    customLayouts[key][x, y] = defaultLayers;
                }
            }
        }
        
        // 绘制布局编辑器
        DrawLayoutGrid(position, key, lineHeight, spacing, property);
        
        // 绘制按钮
        Rect buttonRect = new Rect(position.x, position.y + position.height - lineHeight - spacing, position.width, lineHeight);
        if (GUI.Button(buttonRect, "Apply Layout"))
        {
            ApplyLayoutToProperty(customLayoutArrayProp, layoutWidthProp, layoutHeightProp, customLayouts[key]);
        }
    }
    
    private void DrawLayoutGrid(Rect position, string key, float lineHeight, float spacing, SerializedProperty property)
    {
        int[,] layout = customLayouts[key];
        Vector2Int size = layoutSizes[key];
        
        // 计算网格区域
        float gridStartY = position.y + (lineHeight + spacing) * 3;
        float gridHeight = position.height - (lineHeight + spacing) * 5;
        float cellSize = Mathf.Min(gridHeight / size.y, (position.width - 20) / size.x);
        
        // 计算网格起始位置（居中）
        float gridWidth = cellSize * size.x;
        float gridStartX = position.x + (position.width - gridWidth) / 2;
        
        // 绘制网格标题
        Rect gridTitleRect = new Rect(position.x, gridStartY - lineHeight - spacing, position.width, lineHeight);
        EditorGUI.LabelField(gridTitleRect, "Layout Grid (数字代表挖掘层数):");
        
        // 绘制网格
        for (int y = 0; y < size.y; y++)
        {
            for (int x = 0; x < size.x; x++)
            {
                Rect cellRect = new Rect(
                    gridStartX + x * cellSize,
                    gridStartY + (size.y - 1 - y) * cellSize, // 翻转Y轴，让(0,0)在左下角
                    cellSize,
                    cellSize
                );
                
                // 绘制背景
                EditorGUI.DrawRect(cellRect, Color.white);
                EditorGUI.DrawRect(new Rect(cellRect.x + 1, cellRect.y + 1, cellRect.width - 2, cellRect.height - 2), Color.gray);
                
                // 绘制数字输入框
                Rect inputRect = new Rect(cellRect.x + 2, cellRect.y + 2, cellRect.width - 4, cellRect.height - 4);
                int newValue = EditorGUI.IntField(inputRect, layout[x, y]);
                
                // 限制数值范围
                newValue = Mathf.Clamp(newValue, 1, 10);
                
                if (newValue != layout[x, y])
                {
                    layout[x, y] = newValue;
                    EditorUtility.SetDirty(property.serializedObject.targetObject);
                }
            }
        }
        
        // 绘制坐标标签
        for (int x = 0; x < size.x; x++)
        {
            Rect labelRect = new Rect(gridStartX + x * cellSize, gridStartY - lineHeight, cellSize, lineHeight);
            EditorGUI.LabelField(labelRect, x.ToString(), EditorStyles.centeredGreyMiniLabel);
        }
        
        for (int y = 0; y < size.y; y++)
        {
            Rect labelRect = new Rect(gridStartX - 20, gridStartY + (size.y - 1 - y) * cellSize, 20, cellSize);
            EditorGUI.LabelField(labelRect, y.ToString(), EditorStyles.centeredGreyMiniLabel);
        }
    }
    
    private (Vector2Int size, int layers) GetDefaultSizeAndLayers(string landID)
    {
        switch (landID)
        {
            case "land_D": return (new Vector2Int(5, 5), 1); // D级别：5x5，每格子都是1层
            case "land_C": return (new Vector2Int(6, 6), 2); // C级别：6x6，每格子都是2层
            case "land_B": return (new Vector2Int(7, 7), 3); // B级别：7x7，每格子都是3层
            case "land_A": return (new Vector2Int(8, 8), 4); // A级别：8x8，每格子都是4层
            case "land_S": return (new Vector2Int(9, 9), 5); // S级别：9x9，每格子都是5层
            case "land_SSS": return (new Vector2Int(10, 10), 6); // SSS级别：10x10，每格子都是6层
            default: return (new Vector2Int(5, 5), 1);
        }
    }
    
    private Vector2Int GetDefaultSize(string landID)
    {
        var (size, _) = GetDefaultSizeAndLayers(landID);
        return size;
    }
    
    private void ApplyLayoutToProperty(SerializedProperty arrayProperty, SerializedProperty widthProperty, SerializedProperty heightProperty, int[,] layout)
    {
        // 检查参数是否有效
        if (arrayProperty == null || widthProperty == null || heightProperty == null || layout == null)
        {
            Debug.LogError("ApplyLayoutToProperty: Invalid parameters!");
            return;
        }
        
        // 更新尺寸属性
        widthProperty.intValue = layout.GetLength(0);
        heightProperty.intValue = layout.GetLength(1);
        
        // 将二维数组转换为一维数组
        arrayProperty.arraySize = layout.GetLength(0) * layout.GetLength(1);
        
        for (int x = 0; x < layout.GetLength(0); x++)
        {
            for (int y = 0; y < layout.GetLength(1); y++)
            {
                int index = x * layout.GetLength(1) + y;
                arrayProperty.GetArrayElementAtIndex(index).intValue = layout[x, y];
            }
        }
        
        arrayProperty.serializedObject.ApplyModifiedProperties();
        Debug.Log("Custom layout applied successfully!");
    }
    
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        SerializedProperty useCustomLayoutProp = property.FindPropertyRelative("useCustomLayout");
        SerializedProperty treasureDropsProp = property.FindPropertyRelative("treasureDrops");
        
        // 基础高度：标题 + 基本配置 + UI显示配置 (增加了宝物配置标题行)
        float baseHeight = EditorGUIUtility.singleLineHeight * 19 + EditorGUIUtility.standardVerticalSpacing * 16;
        
        // 添加宝物抽取配置的高度
        if (treasureDropsProp != null)
        {
            float treasureDropsHeight = EditorGUI.GetPropertyHeight(treasureDropsProp, true);
            baseHeight += treasureDropsHeight + EditorGUIUtility.standardVerticalSpacing;
        }
        
        // 如果启用了自定义布局，使用更大的高度
        if (useCustomLayoutProp != null && useCustomLayoutProp.boolValue)
        {
            baseHeight = Mathf.Max(baseHeight, EditorGUIUtility.singleLineHeight * 25 + EditorGUIUtility.standardVerticalSpacing * 20);
        }
        
        return baseHeight;
    }
} 