using UnityEngine;
using UnityEditor;
using System.Linq;

[CustomPropertyDrawer(typeof(GameConfig.ItemDropConfig))]
public class ItemDropConfigEditor : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);
        
        // 获取属性
        SerializedProperty itemIDProp = property.FindPropertyRelative("itemID");
        SerializedProperty probabilityProp = property.FindPropertyRelative("probability");
        SerializedProperty itemNameProp = property.FindPropertyRelative("itemName");
        SerializedProperty itemRarityProp = property.FindPropertyRelative("itemRarity");
        
        // 计算布局
        float lineHeight = EditorGUIUtility.singleLineHeight;
        float spacing = EditorGUIUtility.standardVerticalSpacing;
        float currentY = position.y;
        
        // 绘制标题
        Rect titleRect = new Rect(position.x, currentY, position.width, lineHeight);
        EditorGUI.LabelField(titleRect, label, EditorStyles.boldLabel);
        currentY += lineHeight + spacing;
        
        // 物品ID手动输入 - 与宝物系统保持一致
        Rect itemIDRect = new Rect(position.x, currentY, position.width - 60, lineHeight);
        Rect quickButtonRect = new Rect(position.x + position.width - 50, currentY, 50, lineHeight);
        
        EditorGUI.BeginChangeCheck();
        int newItemID = EditorGUI.IntField(itemIDRect, "物品ID (手动输入)", itemIDProp.intValue);
        if (EditorGUI.EndChangeCheck())
        {
            itemIDProp.intValue = newItemID;
        }
        
        // 快速输入按钮
        if (GUI.Button(quickButtonRect, "常用"))
        {
            GenericMenu menu = new GenericMenu();
            menu.AddItem(new GUIContent("1 - 地契"), false, () => { itemIDProp.intValue = 1; });
            menu.AddItem(new GUIContent("12 - 炫灵魂珠碎片"), false, () => { itemIDProp.intValue = 12; });
            menu.AddItem(new GUIContent("13 - 淬灵髓液"), false, () => { itemIDProp.intValue = 13; });
            menu.AddItem(new GUIContent("99 - 暂时卡"), false, () => { itemIDProp.intValue = 99; });
            menu.ShowAsContext();
        }
        
        currentY += lineHeight + spacing;
        
        // 实时验证物品ID是否存在
        if (itemIDProp.intValue > 0)
        {
            bool isValidID = IsValidItemID(itemIDProp.intValue);
            
            EditorGUI.indentLevel++;
            if (isValidID)
            {
                Rect infoRect = new Rect(position.x, currentY, position.width, lineHeight);
                EditorGUI.LabelField(infoRect, "✅ 物品ID有效:", $"ID: {itemIDProp.intValue}", EditorStyles.helpBox);
                currentY += lineHeight + spacing;
                
                // 显示物品详细信息
                var itemInfo = GetItemInfo(itemIDProp.intValue);
                if (!string.IsNullOrEmpty(itemInfo))
                {
                    Rect detailRect = new Rect(position.x, currentY, position.width, lineHeight);
                    EditorGUI.LabelField(detailRect, "物品信息:", itemInfo, EditorStyles.miniLabel);
                    currentY += lineHeight + spacing;
                }
            }
            else
            {
                Rect errorRect = new Rect(position.x, currentY, position.width, lineHeight);
                EditorGUI.LabelField(errorRect, "❌ 物品ID无效:", $"ID: {itemIDProp.intValue}", EditorStyles.helpBox);
                currentY += lineHeight + spacing;
                
                Rect hintRect = new Rect(position.x, currentY, position.width, lineHeight);
                EditorGUI.HelpBox(hintRect, "此物品ID在CSV配置中不存在，请检查拼写或更新配置", MessageType.Error);
                currentY += lineHeight + spacing;
            }
            EditorGUI.indentLevel--;
        }
        else
        {
            Rect hintRect = new Rect(position.x, currentY, position.width, lineHeight);
            EditorGUI.HelpBox(hintRect, "请输入物品ID (例如: 1, 12, 13)", MessageType.Info);
            currentY += lineHeight + spacing;
        }
        
        // 显示固定掉落数量提示
        Rect amountHintRect = new Rect(position.x, currentY, position.width, lineHeight);
        EditorGUI.LabelField(amountHintRect, "掉落数量: 固定1个", EditorStyles.miniLabel);
        currentY += lineHeight + spacing;
        
        // 绘制概率字段
        Rect probabilityRect = new Rect(position.x, currentY, position.width, lineHeight);
        EditorGUI.PropertyField(probabilityRect, probabilityProp, new GUIContent("掉落概率 (0.0-1.0)"));
        
        // 概率验证
        if (probabilityProp.floatValue < 0f || probabilityProp.floatValue > 1f)
        {
            currentY += lineHeight + spacing;
            Rect warningRect = new Rect(position.x, currentY, position.width, lineHeight);
            EditorGUI.HelpBox(warningRect, "概率应该在0.0到1.0之间", MessageType.Warning);
        }
        
        EditorGUI.EndProperty();
    }
    
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        SerializedProperty itemIDProp = property.FindPropertyRelative("itemID");
        SerializedProperty probabilityProp = property.FindPropertyRelative("probability");
        
        float baseHeight = EditorGUIUtility.singleLineHeight * 4 + EditorGUIUtility.standardVerticalSpacing * 3;
        
        // 如果有选择物品ID，增加一行显示物品信息
        if (itemIDProp.intValue > 0)
        {
            baseHeight += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
        }
        else
        {
            baseHeight += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing; // 提示行
        }
        
        // 如果概率超出范围，增加警告行
        if (probabilityProp.floatValue < 0f || probabilityProp.floatValue > 1f)
        {
            baseHeight += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
        }
        
        return baseHeight;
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
            Debug.LogError($"[ItemDropConfigEditor] 验证物品ID失败: {e.Message}");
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
            Debug.LogError($"[ItemDropConfigEditor] 获取物品信息失败: {e.Message}");
        }

        return "无法获取物品信息";
    }
}
