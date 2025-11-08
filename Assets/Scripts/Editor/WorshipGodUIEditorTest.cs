using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(WorshipGodUI))]
public class WorshipGodUIEditorTest : Editor
{
    public override void OnInspectorGUI()
    {
        // 绘制默认的Inspector
        DrawDefaultInspector();
        
        // 添加明显的测试按钮
        EditorGUILayout.Space(20);
        GUI.backgroundColor = Color.red;
        if (GUILayout.Button("🔴 测试按钮 - 如果你看到这个说明编辑器脚本工作正常", GUILayout.Height(50)))
        {
            Debug.Log("🎉 编辑器脚本工作正常！");
        }
        GUI.backgroundColor = Color.white;
        
        EditorGUILayout.Space(10);
        
        // 添加自动填充工具
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        
        GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel);
        titleStyle.fontSize = 16;
        titleStyle.normal.textColor = Color.blue;
        EditorGUILayout.LabelField("🎯 自动填充工具", titleStyle);
        
        EditorGUILayout.HelpBox("如果你看到这个消息，说明编辑器脚本正在工作", MessageType.Info);
        
        var worshipGodUI = target as WorshipGodUI;
        if (worshipGodUI != null)
        {
            EditorGUILayout.Space(10);
            
            // 全部自动填充按钮
            GUI.backgroundColor = Color.green;
            GUIStyle bigButtonStyle = new GUIStyle(GUI.skin.button);
            bigButtonStyle.fontSize = 14;
            bigButtonStyle.fontStyle = FontStyle.Bold;
            
            if (GUILayout.Button("🎯 全部神祇自动填充 (测试版)", bigButtonStyle, GUILayout.Height(40)))
            {
                Debug.Log("🎯 自动填充按钮被点击了！");
                
                if (worshipGodUI.godConfigs != null)
                {
                    for (int i = 0; i < worshipGodUI.godConfigs.Count; i++)
                    {
                        var godConfig = worshipGodUI.godConfigs[i];
                        godConfig.AutoFillPool(worshipGodUI.equipDatabase, worshipGodUI.pickaxeDatabase, worshipGodUI.yardDecorDatabase);
                        worshipGodUI.godConfigs[i] = godConfig;
                    }
                    EditorUtility.SetDirty(worshipGodUI);
                    Debug.Log("✅ 已为所有神祇自动填充奖池！");
                }
            }
            GUI.backgroundColor = Color.white;
        }
        
        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
    }
}
