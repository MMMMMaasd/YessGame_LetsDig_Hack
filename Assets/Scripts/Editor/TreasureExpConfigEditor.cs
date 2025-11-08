using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

[CustomEditor(typeof(TreasureExpConfig))]
public class TreasureExpConfigEditor : Editor
{
    private TreasureExpConfig config;
    
    void OnEnable()
    {
        config = (TreasureExpConfig)target;
    }
    
    public override void OnInspectorGUI()
    {
        // 绘制默认Inspector
        DrawDefaultInspector();
        
        EditorGUILayout.Space(20);
        
        // 一键配置按钮区域
        EditorGUILayout.LabelField("一键配置", EditorStyles.boldLabel);
        
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("一键配置所有稀有度", GUILayout.Height(30)))
        {
            if (EditorUtility.DisplayDialog("确认配置", 
                "这将为所有9个稀有度创建统一的经验值配置。\n\n" +
                "统一配置内容：\n" +
                "• 所有稀有度使用相同的经验曲线\n" +
                "• 2-5级：200EXP/级\n" +
                "• 6-10级：300EXP/级\n" +
                "• 11-15级：500EXP/级\n" +
                "• 16-20级：800EXP/级\n" +
                "• 21-25级：1200EXP/级\n" +
                "• 26-30级：1800EXP/级\n" +
                "• 31-35级：2500EXP/级\n" +
                "• 36-40级：3500EXP/级\n" +
                "• 41-45级：5000EXP/级\n" +
                "• 46-50级：7000EXP/级\n\n" +
                "是否继续？", "确认", "取消"))
            {
                config.AutoFillAllRarities();
                EditorUtility.SetDirty(config);
                AssetDatabase.SaveAssets();
            }
        }
        
        if (GUILayout.Button("清空所有配置", GUILayout.Height(30)))
        {
            if (EditorUtility.DisplayDialog("确认清空", 
                "这将清空所有稀有度的经验值配置。\n\n是否继续？", "确认", "取消"))
            {
                config.rarityExpConfigs.Clear();
                EditorUtility.SetDirty(config);
            }
        }
        
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.Space(10);
        
        // 显示当前配置状态
        EditorGUILayout.LabelField("配置状态", EditorStyles.boldLabel);
        EditorGUILayout.LabelField($"已配置稀有度数量: {config.rarityExpConfigs.Count}/9");
        
        // 显示每个稀有度的配置状态
        var allRarities = System.Enum.GetValues(typeof(TreasureRarity));
        foreach (TreasureRarity rarity in allRarities)
        {
            bool isConfigured = config.rarityExpConfigs.Exists(c => c.rarity == rarity);
            string status = isConfigured ? "✓ 已配置" : "✗ 未配置";
            Color originalColor = GUI.color;
            GUI.color = isConfigured ? Color.green : Color.red;
            EditorGUILayout.LabelField($"{rarity}: {status}");
            GUI.color = originalColor;
        }
    }
    
}
