using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(LandConfigManager))]
public class LandConfigManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("配置状态", EditorStyles.boldLabel);
        
        LandConfigManager manager = (LandConfigManager)target;
        string statusInfo = manager.GetConfigStatusInfo();
        EditorGUILayout.LabelField(statusInfo, EditorStyles.helpBox);
        
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("批量操作", EditorStyles.boldLabel);
        
        if (GUILayout.Button("自动初始化所有地块布局"))
        {
            AutoInitializeAllLandLayouts(manager);
        }
        
        if (GUILayout.Button("验证所有地块配置"))
        {
            ValidateAllConfigs(manager);
        }
        
        if (GUILayout.Button("刷新所有配置"))
        {
            manager.RefreshLandConfigs();
        }
        
        EditorGUILayout.Space();
        EditorGUILayout.HelpBox("使用这些按钮可以批量管理所有地块配置", MessageType.Info);
    }
    
    private void AutoInitializeAllLandLayouts(LandConfigManager manager)
    {
        if (manager.loadedLandConfigs == null || manager.loadedLandConfigs.Count == 0)
        {
            EditorUtility.DisplayDialog("提示", "没有加载的地块配置，请先刷新配置", "确定");
            return;
        }
        
        int initializedCount = 0;
        
        foreach (var landConfig in manager.loadedLandConfigs)
        {
            if (landConfig != null && (landConfig.landUnitGridCells == null || landConfig.landUnitGridCells.Count == 0))
            {
                landConfig.InitializeLandUnitLayout();
                EditorUtility.SetDirty(landConfig);
                initializedCount++;
            }
        }
        
        if (initializedCount > 0)
        {
            AssetDatabase.SaveAssets();
            Debug.Log($"成功初始化了 {initializedCount} 个地块布局");
            
            // 重新验证所有配置
            manager.UpdateGameConfigWithLandConfigs();
            
            EditorUtility.DisplayDialog("完成", $"成功初始化了 {initializedCount} 个地块布局", "确定");
        }
        else
        {
            EditorUtility.DisplayDialog("提示", "所有地块布局都已经初始化过了", "确定");
        }
    }
    
    private void ValidateAllConfigs(LandConfigManager manager)
    {
        if (manager.loadedLandConfigs == null || manager.loadedLandConfigs.Count == 0)
        {
            EditorUtility.DisplayDialog("提示", "没有加载的地块配置", "确定");
            return;
        }
        
        var invalidConfigs = new System.Collections.Generic.List<LandConfig>();
        
        foreach (var config in manager.loadedLandConfigs)
        {
            if (config != null && !config.IsConfigValid())
            {
                invalidConfigs.Add(config);
            }
        }
        
        if (invalidConfigs.Count == 0)
        {
            EditorUtility.DisplayDialog("验证结果", "所有地块配置都验证通过！", "确定");
        }
        else
        {
            string message = $"发现 {invalidConfigs.Count} 个无效的地块配置:\n\n";
            foreach (var config in invalidConfigs)
            {
                var issues = config.GetConfigIssues();
                message += $"{config.landName}:\n";
                foreach (var issue in issues)
                {
                    message += $"  • {issue}\n";
                }
                message += "\n";
            }
            
            EditorUtility.DisplayDialog("验证结果", message, "确定");
        }
    }
}
