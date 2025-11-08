using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

/// <summary>
/// LuckValueManager的自定义Inspector编辑器
/// </summary>
[CustomEditor(typeof(LuckValueManager))]
public class LuckValueManagerEditor : Editor
{
    private SerializedProperty luckBonusConfigsProp;
    private SerializedProperty enableDebugLogsProp;
    
    private void OnEnable()
    {
        luckBonusConfigsProp = serializedObject.FindProperty("luckBonusConfigs");
        enableDebugLogsProp = serializedObject.FindProperty("enableDebugLogs");
    }
    
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        
        EditorGUILayout.LabelField("幸运值系统管理器", EditorStyles.boldLabel);
        EditorGUILayout.Space();
        
        // 调试开关
        EditorGUILayout.PropertyField(enableDebugLogsProp, new GUIContent("启用调试日志"));
        EditorGUILayout.Space();
        
        // 幸运值配置列表
        EditorGUILayout.LabelField("幸运值阈值配置", EditorStyles.boldLabel);
        
        if (luckBonusConfigsProp.arraySize == 0)
        {
            EditorGUILayout.HelpBox("没有配置任何幸运值阈值", MessageType.Warning);
        }
        
        for (int i = 0; i < luckBonusConfigsProp.arraySize; i++)
        {
            DrawLuckBonusConfig(luckBonusConfigsProp.GetArrayElementAtIndex(i), i);
        }
        
        // 添加/删除按钮
        EditorGUILayout.Space();
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("添加阈值配置"))
        {
            luckBonusConfigsProp.arraySize++;
            var newElement = luckBonusConfigsProp.GetArrayElementAtIndex(luckBonusConfigsProp.arraySize - 1);
            ResetConfigToDefault(newElement);
        }
        
        if (GUILayout.Button("删除最后一个") && luckBonusConfigsProp.arraySize > 0)
        {
            luckBonusConfigsProp.arraySize--;
        }
        
        EditorGUILayout.EndHorizontal();
        
        // 一键配置按钮
        EditorGUILayout.Space();
        if (GUILayout.Button("重置为默认配置", GUILayout.Height(25)))
        {
            if (EditorUtility.DisplayDialog("确认重置", "这将重置所有幸运值配置为默认值，是否继续？", "确认", "取消"))
            {
                var target = this.target as LuckValueManager;
                if (target != null)
                {
                    target.SetupDefaultLuckThresholds();
                    EditorUtility.SetDirty(target);
                }
            }
        }
        
        serializedObject.ApplyModifiedProperties();
    }
    
    /// <summary>
    /// 绘制单个幸运值配置
    /// </summary>
    private void DrawLuckBonusConfig(SerializedProperty configProp, int index)
    {
        var thresholdProp = configProp.FindPropertyRelative("threshold");
        var bonusPercentageProp = configProp.FindPropertyRelative("bonusPercentage");
        var enableFlameEffectProp = configProp.FindPropertyRelative("enableFlameEffect");
        var flameColorProp = configProp.FindPropertyRelative("flameColor");
        var flameIntensityProp = configProp.FindPropertyRelative("flameIntensity");
        var flameScaleProp = configProp.FindPropertyRelative("flameScale");
        var flameSpeedProp = configProp.FindPropertyRelative("flameSpeed");
        
        // 配置标题
        string title = $"阈值 {index + 1}: {thresholdProp.intValue} 点 (+{bonusPercentageProp.floatValue:F1}%)";
        if (enableFlameEffectProp.boolValue)
        {
            title += $" 🔥 旋转{flameSpeedProp.floatValue:F1}x";
        }
        
        // 可折叠的配置框
        EditorGUILayout.BeginVertical(EditorStyles.helpBox);
        
        configProp.isExpanded = EditorGUILayout.Foldout(configProp.isExpanded, title, true);
        
        if (configProp.isExpanded)
        {
            EditorGUI.indentLevel++;
            
            // 基础配置
            EditorGUILayout.LabelField("基础配置", EditorStyles.miniBoldLabel);
            EditorGUILayout.PropertyField(thresholdProp, new GUIContent("幸运值阈值"));
            EditorGUILayout.PropertyField(bonusPercentageProp, new GUIContent("概率加成 (%)"));
            
            EditorGUILayout.Space();
            
            // 火焰特效开关
            EditorGUILayout.LabelField("火焰特效", EditorStyles.miniBoldLabel);
            EditorGUILayout.PropertyField(enableFlameEffectProp, new GUIContent("启用火焰特效"));
            
            // 只有启用火焰特效时才显示火焰参数
            if (enableFlameEffectProp.boolValue)
            {
                EditorGUILayout.Space(5);
                
                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField("火焰旋转参数", EditorStyles.miniLabel);
                
                EditorGUILayout.PropertyField(flameColorProp, new GUIContent("火焰颜色"));
                EditorGUILayout.PropertyField(flameScaleProp, new GUIContent("火焰大小缩放"));
                EditorGUILayout.PropertyField(flameSpeedProp, new GUIContent("旋转速度倍数"));
                EditorGUILayout.PropertyField(flameIntensityProp, new GUIContent("摆动强度"));
                
                EditorGUILayout.EndVertical();
            }
            else
            {
                EditorGUILayout.HelpBox("火焰特效已禁用，达到此阈值时不会显示火焰", MessageType.Info);
            }
            
            EditorGUI.indentLevel--;
        }
        
        EditorGUILayout.EndVertical();
        EditorGUILayout.Space();
    }
    
    /// <summary>
    /// 重置配置为默认值
    /// </summary>
    private void ResetConfigToDefault(SerializedProperty configProp)
    {
        var thresholdProp = configProp.FindPropertyRelative("threshold");
        var bonusPercentageProp = configProp.FindPropertyRelative("bonusPercentage");
        var enableFlameEffectProp = configProp.FindPropertyRelative("enableFlameEffect");
        var flameColorProp = configProp.FindPropertyRelative("flameColor");
        var flameIntensityProp = configProp.FindPropertyRelative("flameIntensity");
        var flameScaleProp = configProp.FindPropertyRelative("flameScale");
        var flameSpeedProp = configProp.FindPropertyRelative("flameSpeed");
        
        // 设置默认值
        thresholdProp.intValue = 5;
        bonusPercentageProp.floatValue = 1.0f;
        enableFlameEffectProp.boolValue = true;
        flameColorProp.colorValue = Color.red;
        flameIntensityProp.floatValue = 1.0f;
        flameScaleProp.floatValue = 1.0f;
        flameSpeedProp.floatValue = 1.0f;
    }
}
