using UnityEngine;
using UnityEditor;
using System.Linq;

/// <summary>
/// 统一掉落系统健康检查
/// 验证所有组件是否正确配置和工作
/// </summary>
public class 统一掉落系统健康检查 : EditorWindow
{
    private Vector2 scrollPosition;
    private bool lastCheckPassed = false;
    
    [MenuItem("Tools/统一掉落系统健康检查")]
    public static void ShowWindow()
    {
        GetWindow<统一掉落系统健康检查>("系统健康检查");
    }
    
    private void OnGUI()
    {
        EditorGUILayout.LabelField("🏥 统一掉落系统健康检查", EditorStyles.boldLabel);
        EditorGUILayout.Space();
        
        if (GUILayout.Button("🔍 开始完整检查", GUILayout.Height(30)))
        {
            PerformHealthCheck();
        }
        
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        EditorGUILayout.Space();
        
        // 显示检查结果
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
        
        if (lastCheckPassed)
        {
            EditorGUILayout.HelpBox("✅ 系统健康检查通过！所有组件工作正常。", MessageType.Info);
        }
        
        // 各项检查状态
        DrawCheckStatus("📋 数据结构检查", CheckDataStructures());
        DrawCheckStatus("🎛️ Inspector UI检查", CheckInspectorUI());
        DrawCheckStatus("⚙️ 运行时管理检查", CheckRuntimeManagers());
        DrawCheckStatus("📊 配置文件检查", CheckConfigFiles());
        DrawCheckStatus("🔧 依赖关系检查", CheckDependencies());
        
        EditorGUILayout.EndScrollView();
    }
    
    private void PerformHealthCheck()
    {
        Debug.Log("=== 开始统一掉落系统健康检查 ===");
        
        bool allPassed = true;
        allPassed &= CheckDataStructures();
        allPassed &= CheckInspectorUI();
        allPassed &= CheckRuntimeManagers();
        allPassed &= CheckConfigFiles();
        allPassed &= CheckDependencies();
        
        lastCheckPassed = allPassed;
        
        if (allPassed)
        {
            Debug.Log("✅ 统一掉落系统健康检查通过！");
        }
        else
        {
            Debug.LogWarning("⚠️ 系统健康检查发现问题，请查看详细信息");
        }
        
        Debug.Log("=== 健康检查完成 ===");
        Repaint();
    }
    
    private void DrawCheckStatus(string checkName, bool passed)
    {
        EditorGUILayout.BeginHorizontal();
        
        var oldColor = GUI.color;
        GUI.color = passed ? Color.green : Color.red;
        EditorGUILayout.LabelField(passed ? "✅" : "❌", GUILayout.Width(20));
        GUI.color = oldColor;
        
        EditorGUILayout.LabelField(checkName);
        EditorGUILayout.EndHorizontal();
    }
    
    private bool CheckDataStructures()
    {
        Debug.Log("检查数据结构...");
        
        try
        {
            // 检查ItemDropConfig类是否存在
            var itemDropConfigType = typeof(GameConfig.ItemDropConfig);
            if (itemDropConfigType == null)
            {
                Debug.LogError("❌ GameConfig.ItemDropConfig 类不存在");
                return false;
            }
            
            // 检查关键字段
            var fields = itemDropConfigType.GetFields();
            string[] requiredFields = { "itemID", "minAmount", "maxAmount", "probability" };
            
            foreach (var fieldName in requiredFields)
            {
                if (!fields.Any(f => f.Name == fieldName))
                {
                    Debug.LogError($"❌ ItemDropConfig 缺少字段: {fieldName}");
                    return false;
                }
            }
            
            Debug.Log("✅ 数据结构检查通过");
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ 数据结构检查失败: {e.Message}");
            return false;
        }
    }
    
    private bool CheckInspectorUI()
    {
        Debug.Log("检查Inspector UI...");
        
        try
        {
            // 检查ItemDropConfigEditor是否存在
            var editorType = System.Type.GetType("ItemDropConfigEditor");
            if (editorType == null)
            {
                Debug.LogError("❌ ItemDropConfigEditor 类不存在");
                return false;
            }
            
            // 检查LandConfigEditor是否包含物品掉落相关方法
            var landEditorType = System.Type.GetType("LandConfigEditor");
            if (landEditorType == null)
            {
                Debug.LogError("❌ LandConfigEditor 类不存在");
                return false;
            }
            
            var methods = landEditorType.GetMethods(System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (!methods.Any(m => m.Name.Contains("ItemDrop")))
            {
                Debug.LogError("❌ LandConfigEditor 缺少物品掉落相关方法");
                return false;
            }
            
            Debug.Log("✅ Inspector UI检查通过");
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ Inspector UI检查失败: {e.Message}");
            return false;
        }
    }
    
    private bool CheckRuntimeManagers()
    {
        Debug.Log("检查运行时管理器...");
        
        try
        {
            // 检查ItemDropManager是否存在
            var managerType = typeof(ItemDropManager);
            if (managerType == null)
            {
                Debug.LogError("❌ ItemDropManager 类不存在");
                return false;
            }
            
            // 检查关键方法
            var methods = managerType.GetMethods();
            string[] requiredMethods = { "ProcessItemDrops", "GiveItemsToPlayer", "HandleDigComplete" };
            
            foreach (var methodName in requiredMethods)
            {
                if (!methods.Any(m => m.Name == methodName))
                {
                    Debug.LogError($"❌ ItemDropManager 缺少方法: {methodName}");
                    return false;
                }
            }
            
            Debug.Log("✅ 运行时管理器检查通过");
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ 运行时管理器检查失败: {e.Message}");
            return false;
        }
    }
    
    private bool CheckConfigFiles()
    {
        Debug.Log("检查配置文件...");
        
        try
        {
            // 检查Item.json是否存在
            string itemJsonPath = System.IO.Path.Combine(Application.streamingAssetsPath, "Config", "Item.json");
            if (!System.IO.File.Exists(itemJsonPath))
            {
                Debug.LogError("❌ Item.json 配置文件不存在");
                return false;
            }
            
            // 检查JSON格式是否有效
            string jsonContent = System.IO.File.ReadAllText(itemJsonPath);
            var itemConfigs = JsonUtility.FromJson<ConfigSystem.JsonArrayWrapper<ConfigSystem.ItemConfig>>("{\"items\":" + jsonContent + "}");
            
            if (itemConfigs == null || itemConfigs.items == null || itemConfigs.items.Length == 0)
            {
                Debug.LogError("❌ Item.json 格式无效或为空");
                return false;
            }
            
            Debug.Log($"✅ 配置文件检查通过，共 {itemConfigs.items.Length} 个物品配置");
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ 配置文件检查失败: {e.Message}");
            return false;
        }
    }
    
    private bool CheckDependencies()
    {
        Debug.Log("检查依赖关系...");
        
        try
        {
            // 检查ConfigManager是否存在
            if (typeof(ConfigSystem.ConfigManager) == null)
            {
                Debug.LogError("❌ ConfigSystem.ConfigManager 不存在");
                return false;
            }
            
            // 检查ItemManager是否存在
            if (typeof(ItemSystem.ItemManager) == null)
            {
                Debug.LogError("❌ ItemSystem.ItemManager 不存在");
                return false;
            }
            
            // 检查TreasureProbabilityManager是否存在
            if (typeof(TreasureProbabilityManager) == null)
            {
                Debug.LogError("❌ TreasureProbabilityManager 不存在");
                return false;
            }
            
            Debug.Log("✅ 依赖关系检查通过");
            return true;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ 依赖关系检查失败: {e.Message}");
            return false;
        }
    }
}
