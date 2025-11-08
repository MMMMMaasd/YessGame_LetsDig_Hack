using UnityEditor;
using UnityEngine;
using System.Linq;

/// <summary>
/// 自动将所有场景添加到Build Settings的编辑器工具
/// </summary>
public class AddScenesToBuild : MonoBehaviour
{
    [MenuItem("Tools/场景管理/添加所有场景到Build Settings")]
    public static void AddAllScenesToBuildSettings()
    {
        // 查找所有场景文件
        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" });
        
        if (sceneGuids.Length == 0)
        {
            Debug.LogWarning("[AddScenesToBuild] 未找到任何场景文件");
            return;
        }
        
        // 转换为EditorBuildSettingsScene数组
        var scenes = sceneGuids
            .Select(guid => AssetDatabase.GUIDToAssetPath(guid))
            .Select(path => new EditorBuildSettingsScene(path, true))
            .ToArray();
        
        // 设置到Build Settings
        EditorBuildSettings.scenes = scenes;
        
        Debug.Log($"[AddScenesToBuild] ✅ 成功添加 {scenes.Length} 个场景到Build Settings:");
        foreach (var scene in scenes)
        {
            Debug.Log($"  - {System.IO.Path.GetFileNameWithoutExtension(scene.path)}");
        }
    }
    
    [MenuItem("Tools/场景管理/添加单个场景到Build Settings/宝物升级界面")]
    public static void AddTreasureUpgradeScene()
    {
        AddSceneToBuildSettings("Assets/Scenes/宝物升级界面.unity");
    }
    
    [MenuItem("Tools/场景管理/添加单个场景到Build Settings/宝物详情界面")]
    public static void AddTreasureDetailScene()
    {
        AddSceneToBuildSettings("Assets/Scenes/宝物详情界面.unity");
    }
    
    [MenuItem("Tools/场景管理/添加单个场景到Build Settings/宝物界面")]
    public static void AddTreasureListScene()
    {
        AddSceneToBuildSettings("Assets/Scenes/宝物界面.unity");
    }
    
    /// <summary>
    /// 添加单个场景到Build Settings（如果不存在）
    /// </summary>
    public static void AddSceneToBuildSettings(string scenePath)
    {
        // 获取当前的场景列表
        var scenes = EditorBuildSettings.scenes.ToList();
        
        // 检查场景是否已存在
        if (scenes.Any(s => s.path == scenePath))
        {
            Debug.Log($"[AddScenesToBuild] 场景已存在于Build Settings中: {System.IO.Path.GetFileNameWithoutExtension(scenePath)}");
            return;
        }
        
        // 添加新场景
        scenes.Add(new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
        
        Debug.Log($"[AddScenesToBuild] ✅ 成功添加场景: {System.IO.Path.GetFileNameWithoutExtension(scenePath)}");
    }
    
    [MenuItem("Tools/场景管理/查看Build Settings中的场景")]
    public static void ListBuildScenes()
    {
        var scenes = EditorBuildSettings.scenes;
        
        if (scenes.Length == 0)
        {
            Debug.LogWarning("[AddScenesToBuild] Build Settings中没有场景");
            return;
        }
        
        Debug.Log($"[AddScenesToBuild] Build Settings中的场景列表 (共{scenes.Length}个):");
        for (int i = 0; i < scenes.Length; i++)
        {
            var scene = scenes[i];
            string status = scene.enabled ? "✅" : "❌";
            string name = System.IO.Path.GetFileNameWithoutExtension(scene.path);
            Debug.Log($"  [{i}] {status} {name} ({scene.path})");
        }
    }
}

