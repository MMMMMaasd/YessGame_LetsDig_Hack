using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

[CustomEditor(typeof(Treasure))]
public class TreasureEditor : Editor
{
    private const float THUMBNAIL_SIZE = 80f; // 缩略图尺寸
    
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        
        Treasure treasure = (Treasure)target;
        
        // 标题
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("宝物配置", EditorStyles.boldLabel);
        EditorGUILayout.Space();
        
        // 基础信息
        DrawBasicInfo();
        
        EditorGUILayout.Space();
        
        // 形状配置
        DrawShapeConfig();
        
        EditorGUILayout.Space();
        
        // 图像配置（带缩略图）
        DrawSpriteConfig();
        
        EditorGUILayout.Space();
        
        // 游戏属性
        DrawGameProperties();
        
        EditorGUILayout.Space();
        
        // 描述
        DrawDescription();
        
        serializedObject.ApplyModifiedProperties();
        
        // 检查是否有修改
        if (GUI.changed)
        {
            EditorUtility.SetDirty(treasure);
        }
    }
    
    private void DrawBasicInfo()
    {
        EditorGUILayout.LabelField("基础信息", EditorStyles.boldLabel);
        
        SerializedProperty treasureIDProp = serializedObject.FindProperty("Treasure_ID");
        SerializedProperty treasureNameProp = serializedObject.FindProperty("treasureName");
        
        EditorGUILayout.PropertyField(treasureIDProp, new GUIContent("宝物ID"));
        EditorGUILayout.PropertyField(treasureNameProp, new GUIContent("宝物名称"));
    }
    
    private void DrawShapeConfig()
    {
        EditorGUILayout.LabelField("形状配置", EditorStyles.boldLabel);
        
        SerializedProperty shapeProp = serializedObject.FindProperty("Shape");
        EditorGUILayout.PropertyField(shapeProp, new GUIContent("格子分布"), true);
    }
    
    private void DrawSpriteConfig()
    {
        EditorGUILayout.LabelField("图像配置", EditorStyles.boldLabel);
        
        SerializedProperty partSpritesProp = serializedObject.FindProperty("PartSprites");
        SerializedProperty fullSpriteProp = serializedObject.FindProperty("FullSprite");
        
        // 部分插画列表
        EditorGUILayout.PropertyField(partSpritesProp, new GUIContent("各格子部分插画"), true);
        
        EditorGUILayout.Space(5);
        
        // 完整插画 - 带缩略图显示
        DrawSpriteFieldWithThumbnail(fullSpriteProp, "完整插画");
    }
    
    private void DrawSpriteFieldWithThumbnail(SerializedProperty spriteProp, string label)
    {
        EditorGUILayout.BeginHorizontal();
        
        // 左侧：标签和对象字段
        EditorGUILayout.BeginVertical(GUILayout.Width(EditorGUIUtility.labelWidth + 150));
        
        // 标签
        EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
        
        // 对象字段
        EditorGUI.BeginChangeCheck();
        Sprite newSprite = (Sprite)EditorGUILayout.ObjectField(
            spriteProp.objectReferenceValue, 
            typeof(Sprite), 
            false, 
            GUILayout.Height(EditorGUIUtility.singleLineHeight)
        );
        
        if (EditorGUI.EndChangeCheck())
        {
            spriteProp.objectReferenceValue = newSprite;
        }
        
        EditorGUILayout.EndVertical();
        
        // 右侧：缩略图
        if (spriteProp.objectReferenceValue != null)
        {
            Sprite sprite = (Sprite)spriteProp.objectReferenceValue;
            DrawSpriteThumbnail(sprite);
        }
        else
        {
            // 如果没有Sprite，显示占位符
            DrawEmptyThumbnail();
        }
        
        EditorGUILayout.EndHorizontal();
    }
    
    private void DrawSpriteThumbnail(Sprite sprite)
    {
        if (sprite == null) return;
        
        Rect thumbnailRect = GUILayoutUtility.GetRect(THUMBNAIL_SIZE, THUMBNAIL_SIZE);
        
        // 绘制背景
        EditorGUI.DrawRect(thumbnailRect, new Color(0.2f, 0.2f, 0.2f, 1f));
        
        // 计算Sprite在缩略图中的显示区域
        Texture2D texture = sprite.texture;
        if (texture != null)
        {
            // 获取Sprite的纹理区域
            Rect spriteRect = sprite.textureRect;
            
            // 计算缩放比例以适应缩略图大小
            float spriteAspect = spriteRect.width / spriteRect.height;
            float thumbnailAspect = 1f; // 缩略图是正方形
            
            Rect displayRect = thumbnailRect;
            
            if (spriteAspect > thumbnailAspect)
            {
                // Sprite更宽，以宽度为准
                float height = thumbnailRect.width / spriteAspect;
                displayRect.y += (thumbnailRect.height - height) * 0.5f;
                displayRect.height = height;
            }
            else
            {
                // Sprite更高，以高度为准
                float width = thumbnailRect.height * spriteAspect;
                displayRect.x += (thumbnailRect.width - width) * 0.5f;
                displayRect.width = width;
            }
            
            // 计算UV坐标
            Vector2 uvMin = new Vector2(
                spriteRect.x / texture.width,
                spriteRect.y / texture.height
            );
            Vector2 uvMax = new Vector2(
                (spriteRect.x + spriteRect.width) / texture.width,
                (spriteRect.y + spriteRect.height) / texture.height
            );
            
            // 绘制Sprite
            GUI.DrawTextureWithTexCoords(displayRect, texture, new Rect(uvMin.x, uvMin.y, uvMax.x - uvMin.x, uvMax.y - uvMin.y));
            
            // 绘制边框
            EditorGUI.DrawRect(new Rect(thumbnailRect.x, thumbnailRect.y, thumbnailRect.width, 1), Color.gray);
            EditorGUI.DrawRect(new Rect(thumbnailRect.x, thumbnailRect.y + thumbnailRect.height - 1, thumbnailRect.width, 1), Color.gray);
            EditorGUI.DrawRect(new Rect(thumbnailRect.x, thumbnailRect.y, 1, thumbnailRect.height), Color.gray);
            EditorGUI.DrawRect(new Rect(thumbnailRect.x + thumbnailRect.width - 1, thumbnailRect.y, 1, thumbnailRect.height), Color.gray);
        }
        
        // 在缩略图下方显示Sprite名称
        Rect labelRect = new Rect(thumbnailRect.x, thumbnailRect.y + thumbnailRect.height + 2, thumbnailRect.width, EditorGUIUtility.singleLineHeight);
        EditorGUI.LabelField(labelRect, sprite.name, EditorStyles.centeredGreyMiniLabel);
    }
    
    private void DrawEmptyThumbnail()
    {
        Rect thumbnailRect = GUILayoutUtility.GetRect(THUMBNAIL_SIZE, THUMBNAIL_SIZE);
        
        // 绘制虚线边框表示空位置
        EditorGUI.DrawRect(thumbnailRect, new Color(0.1f, 0.1f, 0.1f, 1f));
        
        // 绘制虚线边框
        Color originalColor = GUI.color;
        GUI.color = Color.gray;
        
        // 画虚线效果
        for (int i = 0; i < thumbnailRect.width; i += 4)
        {
            EditorGUI.DrawRect(new Rect(thumbnailRect.x + i, thumbnailRect.y, 2, 1), Color.gray);
            EditorGUI.DrawRect(new Rect(thumbnailRect.x + i, thumbnailRect.y + thumbnailRect.height - 1, 2, 1), Color.gray);
        }
        for (int i = 0; i < thumbnailRect.height; i += 4)
        {
            EditorGUI.DrawRect(new Rect(thumbnailRect.x, thumbnailRect.y + i, 1, 2), Color.gray);
            EditorGUI.DrawRect(new Rect(thumbnailRect.x + thumbnailRect.width - 1, thumbnailRect.y + i, 1, 2), Color.gray);
        }
        
        GUI.color = originalColor;
        
        // 显示"无图像"文本
        Rect labelRect = new Rect(thumbnailRect.x, thumbnailRect.y + thumbnailRect.height * 0.5f - 8, thumbnailRect.width, 16);
        EditorGUI.LabelField(labelRect, "无图像", EditorStyles.centeredGreyMiniLabel);
        
        // 在缩略图下方显示提示
        Rect tipRect = new Rect(thumbnailRect.x, thumbnailRect.y + thumbnailRect.height + 2, thumbnailRect.width, EditorGUIUtility.singleLineHeight);
        EditorGUI.LabelField(tipRect, "拖拽Sprite到此", EditorStyles.centeredGreyMiniLabel);
    }
    
    private void DrawGameProperties()
    {
        EditorGUILayout.LabelField("游戏属性", EditorStyles.boldLabel);
        
        SerializedProperty passiveIncomeProp = serializedObject.FindProperty("PassiveIncome");
        SerializedProperty rarityProp = serializedObject.FindProperty("Rarity");
        SerializedProperty baseValueProp = serializedObject.FindProperty("BaseValue");
        
        EditorGUILayout.PropertyField(rarityProp, new GUIContent("宝物稀有度"));
        EditorGUILayout.PropertyField(baseValueProp, new GUIContent("宝物基础价值"));
        EditorGUILayout.PropertyField(passiveIncomeProp, new GUIContent("被动金钱收入（基础值）"));
        
        EditorGUILayout.Space(5);
        
        // 显示1-8级的预览表格
        DrawLevelPreviewTable();
        
        // 运行时状态信息提示
        EditorGUILayout.Space(5);
        EditorGUILayout.HelpBox("注意：宝物的等级、位置状态等信息由TreasureInstance在运行时管理，此处仅配置基础模板属性。", MessageType.Info);
    }
    
    private void DrawDescription()
    {
        EditorGUILayout.LabelField("描述信息", EditorStyles.boldLabel);
        
        SerializedProperty descriptionProp = serializedObject.FindProperty("Description");
        EditorGUILayout.PropertyField(descriptionProp, new GUIContent("宝物描述"), GUILayout.Height(60));
    }
    
    private void DrawLevelPreviewTable()
    {
        Treasure treasure = (Treasure)target;
        int originalLevel = treasure.Level;
        
        // 根据稀有度计算升级阈值
        int upgradeThreshold = GetUpgradeThreshold(treasure.Rarity);
        string thresholdInfo = $"升级阈值: 每{upgradeThreshold}级";
        
        EditorGUILayout.LabelField($"等级预览表 ({thresholdInfo})", EditorStyles.miniBoldLabel);
        EditorGUILayout.Space(2);
        
        // 表格背景
        Rect tableRect = GUILayoutUtility.GetRect(0, 220, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(tableRect, new Color(0.2f, 0.2f, 0.2f, 0.1f));
        
        // 表格布局参数
        float headerHeight = 22f;
        float rowHeight = 20f;
        float levelColWidth = 40f;
        float valueColWidth = (tableRect.width - levelColWidth) * 0.5f;
        float incomeColWidth = (tableRect.width - levelColWidth) * 0.5f;
        
        // 表头
        Rect headerRect = new Rect(tableRect.x, tableRect.y, tableRect.width, headerHeight);
        EditorGUI.DrawRect(headerRect, new Color(0.3f, 0.3f, 0.3f, 0.3f));
        
        // 表头文字
        Rect levelHeaderRect = new Rect(tableRect.x, tableRect.y, levelColWidth, headerHeight);
        Rect valueHeaderRect = new Rect(tableRect.x + levelColWidth, tableRect.y, valueColWidth, headerHeight);
        Rect incomeHeaderRect = new Rect(tableRect.x + levelColWidth + valueColWidth, tableRect.y, incomeColWidth, headerHeight);
        
        EditorGUI.LabelField(levelHeaderRect, "等级", EditorStyles.boldLabel);
        EditorGUI.LabelField(valueHeaderRect, "价值", EditorStyles.boldLabel);
        EditorGUI.LabelField(incomeHeaderRect, "被动收入", EditorStyles.boldLabel);
        
        // 计算要显示的等级列表（包含关键升级点）
        List<int> levelsToShow = GetLevelsToShow(upgradeThreshold);
        
        // 表格数据行
        for (int i = 0; i < levelsToShow.Count; i++)
        {
            int level = levelsToShow[i];
            float rowY = tableRect.y + headerHeight + i * rowHeight;
            
            // 交替行背景色
            if (i % 2 == 0)
            {
                Rect rowBgRect = new Rect(tableRect.x, rowY, tableRect.width, rowHeight);
                EditorGUI.DrawRect(rowBgRect, new Color(0.0f, 0.0f, 0.0f, 0.1f));
            }
            
            // 计算该等级的数值
            treasure.Level = level;
            int actualValue = treasure.GetActualValue();
            float actualIncome = treasure.GetActualPassiveIncome();
            
            // 绘制数据
            Rect levelRect = new Rect(tableRect.x + 5, rowY, levelColWidth - 5, rowHeight);
            Rect valueRect = new Rect(tableRect.x + levelColWidth + 5, rowY, valueColWidth - 10, rowHeight);
            Rect incomeRect = new Rect(tableRect.x + levelColWidth + valueColWidth + 5, rowY, incomeColWidth - 5, rowHeight);
            
            // 等级列 - 使用不同颜色高亮
            GUIStyle levelStyle = new GUIStyle(EditorStyles.label);
            
            if (level == 1)
            {
                // 基础等级 - 绿色
                levelStyle.normal.textColor = Color.green;
                levelStyle.fontStyle = FontStyle.Bold;
            }
            else
            {
                // 所有其他等级都是升级点 - 红色
                levelStyle.normal.textColor = Color.red;
                levelStyle.fontStyle = FontStyle.Bold;
            }
            
            EditorGUI.LabelField(levelRect, $"Lv.{level}", levelStyle);
            
            // 价值列
            GUIStyle valueStyle = new GUIStyle(EditorStyles.label);
            if (level == 1)
            {
                valueStyle.normal.textColor = Color.white;
            }
            else
            {
                // 显示增长量
                treasure.Level = level - 1;
                int prevValue = treasure.GetActualValue();
                int increase = actualValue - prevValue;
                
                if (increase > 0)
                {
                    valueStyle.normal.textColor = Color.green;
                    EditorGUI.LabelField(valueRect, $"{actualValue} (+{increase})", valueStyle);
                }
                else
                {
                    EditorGUI.LabelField(valueRect, actualValue.ToString(), valueStyle);
                }
            }
            
            if (level == 1)
            {
                EditorGUI.LabelField(valueRect, actualValue.ToString(), valueStyle);
            }
            
            // 被动收入列
            GUIStyle incomeStyle = new GUIStyle(EditorStyles.label);
            if (level == 1)
            {
                incomeStyle.normal.textColor = Color.white;
                EditorGUI.LabelField(incomeRect, actualIncome.ToString("F2"), incomeStyle);
            }
            else
            {
                // 显示倍数
                treasure.Level = level - 1;
                float prevIncome = treasure.GetActualPassiveIncome();
                
                if (prevIncome > 0 && actualIncome > prevIncome)
                {
                    float multiplier = actualIncome / prevIncome;
                    incomeStyle.normal.textColor = Color.green;
                    EditorGUI.LabelField(incomeRect, $"{actualIncome:F2} (×{multiplier:F1})", incomeStyle);
                }
                else
                {
                    EditorGUI.LabelField(incomeRect, actualIncome.ToString("F2"), incomeStyle);
                }
            }
        }
        
        // 绘制表格边框
        Color borderColor = new Color(0.5f, 0.5f, 0.5f, 0.8f);
        
        // 外边框
        EditorGUI.DrawRect(new Rect(tableRect.x, tableRect.y, tableRect.width, 1), borderColor);
        EditorGUI.DrawRect(new Rect(tableRect.x, tableRect.y + tableRect.height - 1, tableRect.width, 1), borderColor);
        EditorGUI.DrawRect(new Rect(tableRect.x, tableRect.y, 1, tableRect.height), borderColor);
        EditorGUI.DrawRect(new Rect(tableRect.x + tableRect.width - 1, tableRect.y, 1, tableRect.height), borderColor);
        
        // 列分隔线
        EditorGUI.DrawRect(new Rect(tableRect.x + levelColWidth, tableRect.y, 1, tableRect.height), borderColor);
        EditorGUI.DrawRect(new Rect(tableRect.x + levelColWidth + valueColWidth, tableRect.y, 1, tableRect.height), borderColor);
        
        // 表头分隔线
        EditorGUI.DrawRect(new Rect(tableRect.x, tableRect.y + headerHeight, tableRect.width, 1), borderColor);
        
        // 恢复原等级
        treasure.Level = originalLevel;
        
        EditorGUILayout.Space(5);
        
        // 添加说明信息
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("说明:", EditorStyles.miniBoldLabel, GUILayout.Width(40));
        
        GUIStyle colorStyle = new GUIStyle(EditorStyles.miniLabel);
        colorStyle.normal.textColor = Color.green;
        EditorGUILayout.LabelField("绿色=基础等级", colorStyle, GUILayout.Width(80));
        
        colorStyle.normal.textColor = Color.red;
        EditorGUILayout.LabelField("红色=升级关键点", colorStyle, GUILayout.Width(90));
        
        EditorGUILayout.LabelField($"每{upgradeThreshold}级数值翻倍", EditorStyles.miniLabel);
        
        EditorGUILayout.EndHorizontal();
    }
    
    private int GetUpgradeThreshold(TreasureRarity rarity)
    {
        return rarity switch
        {
            TreasureRarity.凡品 => 25,
            TreasureRarity.下品 => 22,
            TreasureRarity.中品 => 20,
            TreasureRarity.上品 => 18,
            TreasureRarity.极品 => 15,
            TreasureRarity.仙品 => 12,
            TreasureRarity.完美 => 10,
            TreasureRarity.先天 => 8,
            TreasureRarity.至宝 => 5,
            _ => 20
        };
    }
    
    private List<int> GetLevelsToShow(int upgradeThreshold)
    {
        List<int> levels = new List<int>();
        
        // 总是显示1级（基础等级）
        levels.Add(1);
        
        // 显示升级关键点：每个升级阈值的第一个等级
        for (int i = 1; i < 8; i++)
        {
            int upgradeLevel = upgradeThreshold * i + 1;
            levels.Add(upgradeLevel);
        }
        
        // 只保留前8个
        return levels.Take(8).ToList();
    }
}
