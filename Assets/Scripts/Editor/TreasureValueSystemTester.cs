using UnityEngine;
using UnityEditor;

/// <summary>
/// 宝物价值系统测试工具
/// 用于可视化递减曲线和价值增长
/// </summary>
public class TreasureValueSystemTester : EditorWindow
{
    [MenuItem("Tools/Treasure Value System Tester")]
    public static void ShowWindow()
    {
        GetWindow<TreasureValueSystemTester>("宝物价值系统测试");
    }
    
    private TreasureRarity testRarity = TreasureRarity.凡品;
    private int testLevel = 1;
    private int testQuality = 5;
    private int testStar = 0;
    private int testBaseValue = 1000;
    
    private Vector2 scrollPos;
    
    void OnGUI()
    {
        scrollPos = GUILayout.BeginScrollView(scrollPos);
        
        GUILayout.Label("=== 宝物价值系统改进方案测试 ===", EditorStyles.boldLabel);
        GUILayout.Space(10);
        
        // ========== 问题1: 等级上限 ==========
        GUILayout.Label("【问题1】等级上限（Level Cap）", EditorStyles.boldLabel);
        GUILayout.Label("避免低品阶宝物无限升级超过高品阶", EditorStyles.helpBox);
        
        GUILayout.BeginHorizontal();
        GUILayout.Label("测试稀有度:", GUILayout.Width(100));
        testRarity = (TreasureRarity)EditorGUILayout.EnumPopup(testRarity);
        GUILayout.EndHorizontal();
        
        int levelCap = TreasureMathSystem_Value.GetLevelCap(testRarity);
        int qualityCap = TreasureMathSystem_Value.GetQualityCap(testRarity);
        
        EditorGUILayout.HelpBox($"【{testRarity}】等级上限: {levelCap}级 | 品质上限: {qualityCap}", MessageType.Info);
        
        GUILayout.Space(10);
        GUILayout.Label("所有稀有度的上限对比:", EditorStyles.miniBoldLabel);
        
        GUILayout.BeginVertical("box");
        foreach (TreasureRarity rarity in System.Enum.GetValues(typeof(TreasureRarity)))
        {
            int cap = TreasureMathSystem_Value.GetLevelCap(rarity);
            int qCap = TreasureMathSystem_Value.GetQualityCap(rarity);
            
            string capInfo = $"{rarity,-8}  等级上限: {cap,4}级  品质上限: {qCap,4}";
            
            // 高亮当前选择
            if (rarity == testRarity)
            {
                GUI.color = Color.yellow;
                GUILayout.Label($">>> {capInfo}", EditorStyles.boldLabel);
                GUI.color = Color.white;
            }
            else
            {
                GUILayout.Label(capInfo);
            }
        }
        GUILayout.EndVertical();
        
        GUILayout.Space(20);
        
        // ========== 问题2: 协同加成 ==========
        GUILayout.Label("【问题2】协同加成（Synergy Bonus）", EditorStyles.boldLabel);
        GUILayout.Label("等级、品质、星级互相增强，而非独立", EditorStyles.helpBox);
        
        GUILayout.BeginHorizontal();
        GUILayout.Label("测试等级:", GUILayout.Width(100));
        testLevel = EditorGUILayout.IntSlider(testLevel, 1, levelCap);
        GUILayout.EndHorizontal();
        
        GUILayout.BeginHorizontal();
        GUILayout.Label("测试品质:", GUILayout.Width(100));
        testQuality = EditorGUILayout.IntSlider(testQuality, 1, qualityCap);
        GUILayout.EndHorizontal();
        
        GUILayout.BeginHorizontal();
        GUILayout.Label("测试星级:", GUILayout.Width(100));
        testStar = EditorGUILayout.IntSlider(testStar, 0, TreasureMathSystem_Value.MAX_STAR);
        GUILayout.EndHorizontal();
        
        GUILayout.BeginHorizontal();
        GUILayout.Label("基础价值:", GUILayout.Width(100));
        testBaseValue = EditorGUILayout.IntField(testBaseValue);
        GUILayout.EndHorizontal();
        
        // 计算协同加成
        float synergyBonus = TreasureMathSystem_Value.CalculateSynergyBonus(
            testLevel, testQuality, testStar, testRarity);
        
        EditorGUILayout.HelpBox($"协同加成: +{synergyBonus:F2}倍 ({synergyBonus * 100:F1}%)", MessageType.Info);
        
        // 对比：无协同 vs 有协同
        GUILayout.BeginVertical("box");
        GUILayout.Label("价值对比:", EditorStyles.miniBoldLabel);
        
        float levelGrowth = TreasureMathSystem_Value.CalculateLevelGrowth(testLevel, testQuality, testRarity);
        float qualityGrowth = TreasureMathSystem_Value.CalculateQualityGrowth(testQuality, testRarity);
        float starGrowth = TreasureMathSystem_Value.CalculateStarGrowth(testStar);
        
        float withoutSynergy = testBaseValue * (1f + levelGrowth + qualityGrowth + starGrowth);
        float withSynergy = testBaseValue * (1f + (levelGrowth + qualityGrowth + starGrowth) * (1f + synergyBonus));
        
        GUILayout.Label($"无协同加成: {withoutSynergy:N0}金币");
        GUILayout.Label($"有协同加成: {withSynergy:N0}金币", EditorStyles.boldLabel);
        GUILayout.Label($"协同带来额外: +{(withSynergy - withoutSynergy):N0}金币 ({((withSynergy - withoutSynergy) / withoutSynergy * 100):F1}%)");
        GUILayout.EndVertical();
        
        GUILayout.Space(20);
        
        // ========== 问题3: 递减系数 ==========
        GUILayout.Label("【问题3】递减系数（Diminishing Returns）", EditorStyles.boldLabel);
        GUILayout.Label("保持一致手感，避免后期过强", EditorStyles.helpBox);
        
        float levelEfficiency = TreasureMathSystem_Value.GetUpgradeEfficiency(testLevel, levelCap);
        float qualityEfficiency = TreasureMathSystem_Value.GetUpgradeEfficiency(testQuality, qualityCap);
        float starEfficiency = TreasureMathSystem_Value.GetUpgradeEfficiency(testStar, TreasureMathSystem_Value.MAX_STAR);
        
        GUILayout.BeginVertical("box");
        GUILayout.Label("当前升级效率:", EditorStyles.miniBoldLabel);
        DrawEfficiencyBar("等级效率", levelEfficiency);
        DrawEfficiencyBar("品质效率", qualityEfficiency);
        DrawEfficiencyBar("星级效率", starEfficiency);
        GUILayout.EndVertical();
        
        // 预测下一级价值
        int currentValue = TreasureMathSystem_Value.CalculateActualValue(
            testBaseValue, testLevel, testQuality, testStar, testRarity);
        
        int nextLevelIncrease = TreasureMathSystem_Value.PredictNextLevelValue(
            testBaseValue, testLevel, testQuality, testStar, testRarity);
        
        EditorGUILayout.HelpBox(
            $"当前价值: {currentValue:N0}金币\n" +
            $"升级到 {testLevel + 1}级 将增加: +{nextLevelIncrease:N0}金币", 
            MessageType.Info);
        
        GUILayout.Space(20);
        
        // ========== 最终价值计算 ==========
        GUILayout.Label("【最终价值】", EditorStyles.boldLabel);
        
        int finalValue = TreasureMathSystem_Value.CalculateActualValue(
            testBaseValue, testLevel, testQuality, testStar, testRarity);
        
        GUILayout.BeginVertical("box");
        GUILayout.Label($"基础价值: {testBaseValue:N0}金币", EditorStyles.label);
        GUILayout.Label($"稀有度: {testRarity} (×{TreasureMathSystem_Value.GetRarityMultiplier(testRarity)})", EditorStyles.label);
        GUILayout.Label($"等级加成: {testLevel}级 (+{levelGrowth * 100:F1}%)", EditorStyles.label);
        GUILayout.Label($"品质加成: {testQuality}点 (+{qualityGrowth * 100:F1}%)", EditorStyles.label);
        GUILayout.Label($"星级加成: {testStar}星 (+{starGrowth * 100:F1}%)", EditorStyles.label);
        GUILayout.Label($"协同加成: +{synergyBonus * 100:F1}%", EditorStyles.label);
        GUILayout.Space(5);
        
        GUI.color = Color.green;
        GUILayout.Label($"最终价值: {finalValue:N0}金币", EditorStyles.boldLabel);
        GUI.color = Color.white;
        GUILayout.EndVertical();
        
        GUILayout.Space(20);
        
        // ========== 成长曲线可视化 ==========
        GUILayout.Label("【成长曲线】", EditorStyles.boldLabel);
        
        if (GUILayout.Button("查看等级成长曲线", GUILayout.Height(30)))
        {
            ShowGrowthCurve();
        }
        
        GUILayout.EndScrollView();
    }
    
    void DrawEfficiencyBar(string label, float efficiency)
    {
        GUILayout.BeginHorizontal();
        GUILayout.Label($"{label}:", GUILayout.Width(80));
        
        Rect rect = GUILayoutUtility.GetRect(200, 20);
        EditorGUI.ProgressBar(rect, efficiency / 100f, $"{efficiency:F1}%");
        
        // 颜色提示
        if (efficiency > 80f)
            GUI.color = Color.green;
        else if (efficiency > 50f)
            GUI.color = Color.yellow;
        else
            GUI.color = Color.red;
        
        GUILayout.Label(efficiency > 80f ? "高效" : efficiency > 50f ? "中等" : "低效", GUILayout.Width(50));
        GUI.color = Color.white;
        
        GUILayout.EndHorizontal();
    }
    
    void ShowGrowthCurve()
    {
        string report = "=== 等级成长曲线 ===\n\n";
        
        report += $"稀有度: {testRarity}\n";
        report += $"品质: {testQuality}  星级: {testStar}\n";
        report += $"基础价值: {testBaseValue:N0}金币\n\n";
        
        report += "等级 | 价值 | 增量 | 效率\n";
        report += "---- | ---- | ---- | ----\n";
        
        int prevValue = testBaseValue;
        int levelCap = TreasureMathSystem_Value.GetLevelCap(testRarity);
        
        // 取样显示（避免太多）
        int[] sampleLevels = { 1, 5, 10, 20, 30, 50, 75, 100, 150, 200, 300, 500, 800, 1000 };
        
        foreach (int level in sampleLevels)
        {
            if (level > levelCap) break;
            
            int value = TreasureMathSystem_Value.CalculateActualValue(
                testBaseValue, level, testQuality, testStar, testRarity);
            
            int increase = value - prevValue;
            float efficiency = TreasureMathSystem_Value.GetUpgradeEfficiency(level, levelCap);
            
            report += $"{level,4} | {value,10:N0} | +{increase,8:N0} | {efficiency,5:F1}%\n";
            
            prevValue = value;
        }
        
        Debug.Log(report);
        EditorUtility.DisplayDialog("成长曲线", "详细数据已输出到Console", "确定");
    }
    
    // 添加GetRarityMultiplier的静态扩展方法（用于测试）
    private static class RarityHelper
    {
        public static float GetMultiplier(TreasureRarity rarity)
        {
            // 使用反射或直接复制逻辑
            switch (rarity)
            {
                case TreasureRarity.凡品: return 1.0f;
                case TreasureRarity.下品: return 1.5f;
                case TreasureRarity.中品: return 2.5f;
                case TreasureRarity.上品: return 4.0f;
                case TreasureRarity.极品: return 7.0f;
                case TreasureRarity.仙品: return 12.0f;
                case TreasureRarity.完美: return 20.0f;
                case TreasureRarity.先天: return 35.0f;
                case TreasureRarity.至宝: return 60.0f;
                default: return 1.0f;
            }
        }
    }
}

// 扩展TreasureValueSystem_Improved以支持测试
public static class TreasureValueSystemExtensions
{
    public static float GetRarityMultiplier(this TreasureRarity rarity)
    {
        switch (rarity)
        {
            case TreasureRarity.凡品: return 1.0f;
            case TreasureRarity.下品: return 1.5f;
            case TreasureRarity.中品: return 2.5f;
            case TreasureRarity.上品: return 4.0f;
            case TreasureRarity.极品: return 7.0f;
            case TreasureRarity.仙品: return 12.0f;
            case TreasureRarity.完美: return 20.0f;
            case TreasureRarity.先天: return 35.0f;
            case TreasureRarity.至宝: return 60.0f;
            default: return 1.0f;
        }
    }
}
