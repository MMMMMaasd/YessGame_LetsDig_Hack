using UnityEngine;
using UnityEditor;

[CustomPropertyDrawer(typeof(GameConfig.TreasureDropConfig))]
public class TreasureDropConfigEditor : PropertyDrawer
{
    public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
    {
        EditorGUI.BeginProperty(position, label, property);
        
        // 获取属性
        SerializedProperty treasureIDProp = property.FindPropertyRelative("treasureID");
        SerializedProperty treasureProp = property.FindPropertyRelative("treasure");
        SerializedProperty probabilityProp = property.FindPropertyRelative("probability");
        
        // 计算布局
        float lineHeight = EditorGUIUtility.singleLineHeight;
        float spacing = EditorGUIUtility.standardVerticalSpacing;
        float currentY = position.y;
        
        // 绘制标题
        Rect titleRect = new Rect(position.x, currentY, position.width, lineHeight);
        EditorGUI.LabelField(titleRect, label, EditorStyles.boldLabel);
        currentY += lineHeight + spacing;
        
        // 绘制Treasure ID选择器
        Rect treasureIDRect = new Rect(position.x, currentY, position.width, lineHeight);
        
        // 获取所有可用的宝物ID
        string[] treasureIDs = GetAvailableTreasureIDs();
        int currentIndex = GetTreasureIndex(treasureIDs, treasureIDProp.stringValue);
        
        // 绘制下拉选择器
        int newIndex = EditorGUI.Popup(treasureIDRect, "宝物ID (表驱动)", currentIndex, treasureIDs);
        
        // 如果选择了新的宝物ID
        if (newIndex != currentIndex && newIndex >= 0 && newIndex < treasureIDs.Length)
        {
            treasureIDProp.stringValue = treasureIDs[newIndex];
            // 运行时自动解析，无需在Editor中设置treasure实例
        }
        
        currentY += lineHeight + spacing;
        
        // 显示选中的宝物信息（只读）
        if (!string.IsNullOrEmpty(treasureIDProp.stringValue))
        {
            Rect treasureRect = new Rect(position.x, currentY, position.width, lineHeight);
            EditorGUI.LabelField(treasureRect, "选中宝物:", treasureIDProp.stringValue + " (表驱动)");
            currentY += lineHeight + spacing;
        }
        
        // 绘制Probability字段
        Rect probabilityRect = new Rect(position.x, currentY, position.width, lineHeight);
        EditorGUI.PropertyField(probabilityRect, probabilityProp, new GUIContent("Probability"));
        
        EditorGUI.EndProperty();
    }
    
    public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
    {
        SerializedProperty treasureIDProp = property.FindPropertyRelative("treasureID");
        float baseHeight = EditorGUIUtility.singleLineHeight * 3 + EditorGUIUtility.standardVerticalSpacing * 2;
        
        // 如果有选择宝物ID，增加一行显示选中的宝物
        if (!string.IsNullOrEmpty(treasureIDProp.stringValue))
        {
            baseHeight += EditorGUIUtility.singleLineHeight + EditorGUIUtility.standardVerticalSpacing;
        }
        
        return baseHeight;
    }
    
    private string[] GetAvailableTreasureIDs()
    {
        // 优先从表驱动系统获取宝物ID
        if (TreasureAdapter.IsInitialized)
        {
            return TreasureAdapter.GetAllTreasureIDs();
        }
        
        // 回退到TreasureDatabase
        if (TreasureDatabase.Instance != null)
        {
            return TreasureDatabase.Instance.GetAllTreasureIDs();
        }
        
        return new string[] { "No Treasures Available" };
    }
    
    private int GetTreasureIndex(string[] treasureIDs, string currentID)
    {
        for (int i = 0; i < treasureIDs.Length; i++)
        {
            if (treasureIDs[i] == currentID)
            {
                return i;
            }
        }
        return 0; // 默认选择第一个
    }
    
    private void SetTreasureFromID(SerializedProperty property, string treasureID)
    {
        if (TreasureDatabase.Instance != null)
        {
            Treasure treasure = TreasureDatabase.Instance.GetTreasureByID(treasureID);
            if (treasure != null)
            {
                SerializedProperty treasureProp = property.FindPropertyRelative("treasure");
                treasureProp.objectReferenceValue = treasure;
                property.serializedObject.ApplyModifiedProperties();
            }
        }
    }
}
