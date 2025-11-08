using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// 场景诊断工具 - 检查宝物升级场景的设置
/// </summary>
public class SceneDiagnosticTool : EditorWindow
{
    [MenuItem("Tools/诊断/检查宝物升级场景设置")]
    public static void ShowWindow()
    {
        GetWindow<SceneDiagnosticTool>("场景诊断");
    }

    private Vector2 scrollPosition;
    private string diagnosticResult = "";

    private void OnGUI()
    {
        GUILayout.Label("宝物升级场景诊断工具", EditorStyles.boldLabel);
        GUILayout.Space(10);

        if (GUILayout.Button("🔍 诊断当前打开的场景", GUILayout.Height(40)))
        {
            DiagnoseCurrentScene();
        }

        GUILayout.Space(10);

        if (GUILayout.Button("📂 打开并诊断 '宝物升级界面' 场景", GUILayout.Height(40)))
        {
            OpenAndDiagnoseUpgradeScene();
        }

        GUILayout.Space(10);

        if (GUILayout.Button("🎮 在Play Mode下诊断", GUILayout.Height(40)))
        {
            DiagnosePlayMode();
        }

        GUILayout.Space(20);

        GUILayout.Label("诊断结果:", EditorStyles.boldLabel);
        
        scrollPosition = GUILayout.BeginScrollView(scrollPosition);
        GUILayout.TextArea(diagnosticResult, GUILayout.ExpandHeight(true));
        GUILayout.EndScrollView();
    }

    private void DiagnoseCurrentScene()
    {
        diagnosticResult = "========== 当前场景诊断 ==========\n\n";
        
        Scene currentScene = SceneManager.GetActiveScene();
        diagnosticResult += $"场景名称: {currentScene.name}\n";
        diagnosticResult += $"场景路径: {currentScene.path}\n";
        diagnosticResult += $"场景已加载: {currentScene.isLoaded}\n\n";

        DiagnoseScene();
    }

    private void OpenAndDiagnoseUpgradeScene()
    {
        // 尝试找到宝物升级场景
        string[] guids = AssetDatabase.FindAssets("t:Scene 宝物升级界面");
        
        if (guids.Length == 0)
        {
            diagnosticResult = "❌ 错误：找不到 '宝物升级界面' 场景！\n\n";
            diagnosticResult += "可能的原因：\n";
            diagnosticResult += "1. 场景名称不是 '宝物升级界面'\n";
            diagnosticResult += "2. 场景不在Assets文件夹中\n\n";
            
            diagnosticResult += "正在搜索所有包含'升级'的场景...\n";
            string[] allSceneGuids = AssetDatabase.FindAssets("t:Scene");
            foreach (string guid in allSceneGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (path.Contains("升级") || path.Contains("Upgrade"))
                {
                    diagnosticResult += $"  找到: {path}\n";
                }
            }
            return;
        }

        string scenePath = AssetDatabase.GUIDToAssetPath(guids[0]);
        diagnosticResult = $"找到场景: {scenePath}\n";
        diagnosticResult += "正在打开...\n\n";

        EditorSceneManager.OpenScene(scenePath);
        
        diagnosticResult += "========== 场景诊断 ==========\n\n";
        DiagnoseScene();
    }

    private void DiagnoseScene()
    {
        // 查找TreasureUpgradeManager
        var upgradeManager = FindObjectOfType<TreasureUpgradeManager>();
        diagnosticResult += "【TreasureUpgradeManager】\n";
        if (upgradeManager != null)
        {
            diagnosticResult += $"  ✅ 找到: {upgradeManager.gameObject.name}\n";
            diagnosticResult += $"  GameObject启用: {upgradeManager.gameObject.activeInHierarchy}\n";
            diagnosticResult += $"  组件启用: {upgradeManager.enabled}\n";
        }
        else
        {
            diagnosticResult += "  ❌ 未找到！场景中没有TreasureUpgradeManager！\n";
        }
        diagnosticResult += "\n";

        // 查找TreasureUpgradeSceneManager
        var sceneManager = FindObjectOfType<TreasureSystem.TreasureUpgradeSceneManager>();
        diagnosticResult += "【TreasureUpgradeSceneManager】\n";
        if (sceneManager != null)
        {
            diagnosticResult += $"  ✅ 找到: {sceneManager.gameObject.name}\n";
            diagnosticResult += $"  GameObject启用: {sceneManager.gameObject.activeInHierarchy}\n";
            diagnosticResult += $"  组件启用: {sceneManager.enabled}\n\n";

            // 使用反射检查字段
            var type = sceneManager.GetType();
            
            CheckField(sceneManager, type, "materialOwnedText");
            CheckField(sceneManager, type, "upgradeCostText");
            CheckField(sceneManager, type, "upgradePreviewCurrentText");
            CheckField(sceneManager, type, "upgradePreviewTargetText");
            CheckField(sceneManager, type, "levelSlider");
        }
        else
        {
            diagnosticResult += "  ❌ 未找到！场景中没有TreasureUpgradeSceneManager！\n";
            diagnosticResult += "\n⚠️ 这是问题所在！\n";
            diagnosticResult += "解决方案：\n";
            diagnosticResult += "1. 在Hierarchy中找到应该挂载此脚本的GameObject\n";
            diagnosticResult += "2. 如果找不到，创建一个新的GameObject\n";
            diagnosticResult += "3. 添加TreasureUpgradeSceneManager组件\n";
        }

        diagnosticResult += "\n========== 诊断完成 ==========\n";
    }

    private void CheckField(object obj, System.Type type, string fieldName)
    {
        var field = type.GetField(fieldName, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (field != null)
        {
            var value = field.GetValue(obj);
            diagnosticResult += $"  {fieldName}: {(value != null ? "✅ 已连接" : "❌ 未连接")}\n";
        }
        else
        {
            diagnosticResult += $"  {fieldName}: ⚠️ 字段不存在\n";
        }
    }

    private void DiagnosePlayMode()
    {
        if (!Application.isPlaying)
        {
            diagnosticResult = "❌ 请先进入Play Mode再使用此功能！\n";
            return;
        }

        diagnosticResult = "========== Play Mode 诊断 ==========\n\n";
        
        Scene currentScene = SceneManager.GetActiveScene();
        diagnosticResult += $"当前场景: {currentScene.name}\n\n";

        // 查找所有Manager
        var upgradeManagers = FindObjectsOfType<TreasureUpgradeManager>();
        diagnosticResult += $"TreasureUpgradeManager 数量: {upgradeManagers.Length}\n";
        foreach (var mgr in upgradeManagers)
        {
            diagnosticResult += $"  - {mgr.gameObject.name} (启用:{mgr.enabled})\n";
        }
        diagnosticResult += "\n";

        var sceneManagers = FindObjectsOfType<TreasureSystem.TreasureUpgradeSceneManager>();
        diagnosticResult += $"TreasureUpgradeSceneManager 数量: {sceneManagers.Length}\n";
        foreach (var mgr in sceneManagers)
        {
            diagnosticResult += $"  - {mgr.gameObject.name} (启用:{mgr.enabled})\n";
        }

        if (sceneManagers.Length == 0)
        {
            diagnosticResult += "\n❌ 关键问题：Play Mode下找不到TreasureUpgradeSceneManager！\n";
            diagnosticResult += "这就是为什么没有日志输出！\n";
        }

        diagnosticResult += "\n========== 诊断完成 ==========\n";
    }
}

