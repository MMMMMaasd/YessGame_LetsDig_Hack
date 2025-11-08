using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

/// <summary>
/// 统一掉落系统测试器
/// 用于测试宝物+物品掉落系统的完整功能
/// </summary>
public class UnifiedDropSystemTester : EditorWindow
{
    private LandConfig selectedLandConfig;
    private Vector2 scrollPosition;
    private bool showTestResults = false;
    private List<string> lastTestResults = new List<string>();
    
    [MenuItem("Tools/统一掉落系统测试器")]
    public static void ShowWindow()
    {
        GetWindow<UnifiedDropSystemTester>("统一掉落系统测试");
    }
    
    private void OnGUI()
    {
        EditorGUILayout.LabelField("统一掉落系统测试器", EditorStyles.boldLabel);
        EditorGUILayout.Space();
        
        // 选择LandConfig
        selectedLandConfig = (LandConfig)EditorGUILayout.ObjectField("选择地块配置:", selectedLandConfig, typeof(LandConfig), false);
        
        if (selectedLandConfig == null)
        {
            EditorGUILayout.HelpBox("请选择一个LandConfig来测试掉落系统", MessageType.Info);
            return;
        }
        
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        EditorGUILayout.Space();
        
        // 显示配置信息
        DrawConfigInfo();
        
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        EditorGUILayout.Space();
        
        // 测试按钮
        DrawTestButtons();
        
        // 显示测试结果
        if (showTestResults)
        {
            DrawTestResults();
        }
    }
    
    private void DrawConfigInfo()
    {
        EditorGUILayout.LabelField("配置信息", EditorStyles.boldLabel);
        
        EditorGUI.indentLevel++;
        EditorGUILayout.LabelField($"地块名称: {selectedLandConfig.landName}");
        EditorGUILayout.LabelField($"地块ID: {selectedLandConfig.landID}");
        EditorGUILayout.LabelField($"宝物配置: {selectedLandConfig.treasureDrops?.Count ?? 0} 个");
        EditorGUILayout.LabelField($"物品配置: {selectedLandConfig.itemDrops?.Count ?? 0} 个");
        
        // 显示宝物配置
        if (selectedLandConfig.treasureDrops != null && selectedLandConfig.treasureDrops.Count > 0)
        {
            EditorGUILayout.LabelField("宝物列表:");
            EditorGUI.indentLevel++;
            foreach (var drop in selectedLandConfig.treasureDrops)
            {
                EditorGUILayout.LabelField($"  - {drop.treasureID}: {drop.probability:P1}");
            }
            EditorGUI.indentLevel--;
        }
        
        // 显示物品配置
        if (selectedLandConfig.itemDrops != null && selectedLandConfig.itemDrops.Count > 0)
        {
            EditorGUILayout.LabelField("物品列表:");
            EditorGUI.indentLevel++;
            foreach (var drop in selectedLandConfig.itemDrops)
            {
                EditorGUILayout.LabelField($"  - ID:{drop.itemID} 数量:1个 概率:{drop.probability:P1}");
            }
            EditorGUI.indentLevel--;
        }
        EditorGUI.indentLevel--;
    }
    
    private void DrawTestButtons()
    {
        EditorGUILayout.LabelField("测试功能", EditorStyles.boldLabel);
        
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("验证配置"))
        {
            TestConfigValidation();
        }
        
        if (GUILayout.Button("模拟掉落"))
        {
            TestDropSimulation();
        }
        
        if (GUILayout.Button("概率分析"))
        {
            TestProbabilityAnalysis();
        }
        
        EditorGUILayout.EndHorizontal();
        
        EditorGUILayout.BeginHorizontal();
        
        if (GUILayout.Button("批量测试 (100次)"))
        {
            TestBatchSimulation(100);
        }
        
        if (GUILayout.Button("压力测试 (1000次)"))
        {
            TestBatchSimulation(1000);
        }
        
        EditorGUILayout.EndHorizontal();
    }
    
    private void DrawTestResults()
    {
        EditorGUILayout.Space();
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        EditorGUILayout.Space();
        
        EditorGUILayout.LabelField("测试结果", EditorStyles.boldLabel);
        
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.Height(200));
        
        foreach (var result in lastTestResults)
        {
            EditorGUILayout.LabelField(result, EditorStyles.wordWrappedLabel);
        }
        
        EditorGUILayout.EndScrollView();
    }
    
    private void TestConfigValidation()
    {
        lastTestResults.Clear();
        lastTestResults.Add("=== 配置验证测试 ===");
        
        var issues = selectedLandConfig.GetConfigIssues();
        
        if (issues.Count == 0)
        {
            lastTestResults.Add("✅ 配置验证通过！");
        }
        else
        {
            lastTestResults.Add($"❌ 发现 {issues.Count} 个问题:");
            foreach (var issue in issues)
            {
                lastTestResults.Add($"  • {issue}");
            }
        }
        
        showTestResults = true;
        Repaint();
    }
    
    private void TestDropSimulation()
    {
        lastTestResults.Clear();
        lastTestResults.Add("=== 掉落模拟测试 ===");
        
        var landConfig = selectedLandConfig.ToLandGradeConfig();
        
        // 测试宝物掉落
        lastTestResults.Add("宝物掉落结果:");
        if (landConfig.treasureDrops != null && landConfig.treasureDrops.Count > 0)
        {
            foreach (var drop in landConfig.treasureDrops)
            {
                float random = Random.Range(0f, 1f);
                bool success = random <= drop.probability;
                lastTestResults.Add($"  {drop.treasureID}: {random:F3} vs {drop.probability:F3} = {(success ? "✅掉落" : "❌失败")}");
            }
        }
        else
        {
            lastTestResults.Add("  无宝物配置");
        }
        
        // 测试物品掉落
        lastTestResults.Add("");
        lastTestResults.Add("物品掉落结果:");
        if (landConfig.itemDrops != null && landConfig.itemDrops.Count > 0)
        {
            foreach (var drop in landConfig.itemDrops)
            {
                drop.ResolveItemInfo();
                float random = Random.Range(0f, 1f);
                bool success = random <= drop.probability;
                int amount = success ? drop.GetDropAmount() : 0;
                lastTestResults.Add($"  {drop.itemName}: {random:F3} vs {drop.probability:F3} = {(success ? $"✅掉落{amount}个" : "❌失败")}");
            }
        }
        else
        {
            lastTestResults.Add("  无物品配置");
        }
        
        showTestResults = true;
        Repaint();
    }
    
    private void TestProbabilityAnalysis()
    {
        lastTestResults.Clear();
        lastTestResults.Add("=== 概率分析测试 ===");
        
        var landConfig = selectedLandConfig.ToLandGradeConfig();
        
        // 分析宝物概率
        float treasureTotalProb = 0f;
        if (landConfig.treasureDrops != null)
        {
            foreach (var drop in landConfig.treasureDrops)
            {
                treasureTotalProb += drop.probability;
            }
        }
        lastTestResults.Add($"宝物总概率: {treasureTotalProb:P1}");
        
        // 分析物品概率
        float itemTotalProb = 0f;
        if (landConfig.itemDrops != null)
        {
            foreach (var drop in landConfig.itemDrops)
            {
                itemTotalProb += drop.probability;
            }
        }
        lastTestResults.Add($"物品总概率: {itemTotalProb:P1}");
        
        // 🔥 新增：分析总体概率
        float combinedTotalProb = treasureTotalProb + itemTotalProb;
        lastTestResults.Add($"总体概率: {combinedTotalProb:P1} (宝物+物品)");
        
        // 概率建议
        lastTestResults.Add("");
        lastTestResults.Add("概率分析:");
        if (combinedTotalProb > 1.01f)
        {
            lastTestResults.Add($"  ⚠️ 总体概率过高: {combinedTotalProb:P1}，超出: {(combinedTotalProb - 1f):P1}");
            lastTestResults.Add($"    建议调整宝物或物品概率，使总计不超过100%");
        }
        else if (combinedTotalProb > 0.9f)
        {
            lastTestResults.Add($"  ✅ 总体概率合理: {combinedTotalProb:P1}");
        }
        else if (combinedTotalProb > 0.5f)
        {
            lastTestResults.Add($"  💡 总体概率适中: {combinedTotalProb:P1}");
        }
        else if (combinedTotalProb > 0f)
        {
            lastTestResults.Add($"  ⚠️ 总体概率较低: {combinedTotalProb:P1}，玩家获得奖励较困难");
        }
        else
        {
            lastTestResults.Add("  ⚠️ 没有配置任何掉落，玩家将无法获得奖励");
        }
        
        showTestResults = true;
        Repaint();
    }
    
    private void TestBatchSimulation(int iterations)
    {
        lastTestResults.Clear();
        lastTestResults.Add($"=== 批量测试 ({iterations}次) ===");
        
        var landConfig = selectedLandConfig.ToLandGradeConfig();
        
        // 统计宝物掉落
        Dictionary<string, int> treasureDropCounts = new Dictionary<string, int>();
        if (landConfig.treasureDrops != null)
        {
            foreach (var drop in landConfig.treasureDrops)
            {
                treasureDropCounts[drop.treasureID] = 0;
            }
        }
        
        // 统计物品掉落
        Dictionary<int, int> itemDropCounts = new Dictionary<int, int>();
        Dictionary<int, int> itemDropAmounts = new Dictionary<int, int>();
        if (landConfig.itemDrops != null)
        {
            foreach (var drop in landConfig.itemDrops)
            {
                itemDropCounts[drop.itemID] = 0;
                itemDropAmounts[drop.itemID] = 0;
            }
        }
        
        // 执行批量测试
        for (int i = 0; i < iterations; i++)
        {
            // 测试宝物
            if (landConfig.treasureDrops != null)
            {
                foreach (var drop in landConfig.treasureDrops)
                {
                    if (Random.Range(0f, 1f) <= drop.probability)
                    {
                        treasureDropCounts[drop.treasureID]++;
                    }
                }
            }
            
            // 测试物品
            if (landConfig.itemDrops != null)
            {
                foreach (var drop in landConfig.itemDrops)
                {
                if (Random.Range(0f, 1f) <= drop.probability)
                {
                    itemDropCounts[drop.itemID]++;
                    itemDropAmounts[drop.itemID] += drop.GetDropAmount();
                }
                }
            }
        }
        
        // 显示宝物统计结果
        lastTestResults.Add("宝物掉落统计:");
        foreach (var kvp in treasureDropCounts)
        {
            float actualRate = (float)kvp.Value / iterations;
            var drop = landConfig.treasureDrops.Find(d => d.treasureID == kvp.Key);
            float expectedRate = drop?.probability ?? 0f;
            lastTestResults.Add($"  {kvp.Key}: {kvp.Value}/{iterations} = {actualRate:P1} (期望:{expectedRate:P1})");
        }
        
        // 显示物品统计结果
        lastTestResults.Add("");
        lastTestResults.Add("物品掉落统计:");
        foreach (var kvp in itemDropCounts)
        {
            float actualRate = (float)kvp.Value / iterations;
            var drop = landConfig.itemDrops.Find(d => d.itemID == kvp.Key);
            float expectedRate = drop?.probability ?? 0f;
                drop?.ResolveItemInfo();
                string itemName = drop?.itemName ?? $"ID:{kvp.Key}";
                int totalAmount = itemDropAmounts[kvp.Key];
                lastTestResults.Add($"  {itemName}: {kvp.Value}/{iterations} = {actualRate:P1} (期望:{expectedRate:P1}) 总数量:{totalAmount}");
        }
        
        showTestResults = true;
        Repaint();
    }
}
