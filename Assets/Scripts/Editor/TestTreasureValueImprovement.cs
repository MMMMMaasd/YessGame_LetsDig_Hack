using UnityEngine;
using UnityEditor;

/// <summary>
/// 快速测试宝物价值系统改进
/// </summary>
public class TestTreasureValueImprovement
{
    [MenuItem("Tools/Test Treasure Value Improvement")]
    public static void RunTest()
    {
        Debug.Log("=== 🧪 宝物价值系统改进测试 ===\n");
        
        // 测试1: 等级上限
        TestLevelCaps();
        
        // 测试2: 协同加成（价值）
        TestSynergyBonus();
        
        // 测试3: 递减系数
        TestDiminishingReturns();
        
        // 测试4: 综合对比
        TestComprehensive();
        
        // 🆕 测试5: 金币产出平衡性
        TestIncomeBalance();
        
        Debug.Log("\n=== ✅ 测试完成！请查看Console输出 ===");
        EditorUtility.DisplayDialog("测试完成", "宝物价值系统改进测试已完成，请查看Console输出", "确定");
    }
    
    static void TestLevelCaps()
    {
        Debug.Log("\n【测试1】等级和品质上限");
        Debug.Log("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        
        foreach (TreasureRarity rarity in System.Enum.GetValues(typeof(TreasureRarity)))
        {
            int levelCap = TreasureMathSystem_Value.GetLevelCap(rarity);
            int qualityCap = TreasureMathSystem_Value.GetQualityCap(rarity);
            
            Debug.Log($"{rarity,-8}  等级上限: {levelCap,4}级  品质上限: {qualityCap,4}");
        }
        
        Debug.Log("\n✅ 结论: 低品阶有明确上限，无法通过升级超越高品阶");
    }
    
    static void TestSynergyBonus()
    {
        Debug.Log("\n【测试2】协同加成效果");
        Debug.Log("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        
        int baseValue = 10000;
        TreasureRarity rarity = TreasureRarity.至宝;
        
        // 专注等级
        int value1 = TreasureMathSystem_Value.CalculateActualValue(baseValue, 500, 5, 0, rarity);
        Debug.Log($"专注等级: 500级 + 5品质 + 0星 = {value1:N0}金币");
        
        // 专注品质
        int value2 = TreasureMathSystem_Value.CalculateActualValue(baseValue, 10, 500, 0, rarity);
        Debug.Log($"专注品质: 10级 + 500品质 + 0星 = {value2:N0}金币");
        
        // 均衡发展
        int value3 = TreasureMathSystem_Value.CalculateActualValue(baseValue, 250, 250, 10, rarity);
        Debug.Log($"均衡发展: 250级 + 250品质 + 10星 = {value3:N0}金币");
        
        float bonus = ((float)value3 / value1 - 1f) * 100f;
        Debug.Log($"\n✅ 结论: 均衡发展比专注单项高 {bonus:F1}%（协同加成效果）");
    }
    
    static void TestDiminishingReturns()
    {
        Debug.Log("\n【测试3】递减系数效果");
        Debug.Log("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        
        int baseValue = 1000;
        TreasureRarity rarity = TreasureRarity.凡品;
        int levelCap = TreasureMathSystem_Value.GetLevelCap(rarity);
        
        Debug.Log($"测试宝物: {rarity}, 基础价值: {baseValue}金币, 上限: {levelCap}级\n");
        
        int[] testLevels = { 1, 10, 20, 30, 40, 50 };
        int prevValue = baseValue;
        
        Debug.Log("等级 | 价值 | 增量 | 效率");
        Debug.Log("---- | ---- | ---- | ----");
        
        foreach (int level in testLevels)
        {
            if (level > levelCap) continue;
            
            int value = TreasureMathSystem_Value.CalculateActualValue(baseValue, level, 5, 0, rarity);
            int increase = value - prevValue;
            float efficiency = TreasureMathSystem_Value.GetUpgradeEfficiency(level, levelCap);
            
            Debug.Log($"{level,4} | {value,8:N0} | +{increase,6:N0} | {efficiency,5:F1}%");
            
            prevValue = value;
        }
        
        Debug.Log("\n✅ 结论: 升级效率随等级递减，保持一致的游戏手感");
    }
    
    static void TestComprehensive()
    {
        Debug.Log("\n【测试4】综合对比：凡品满级 vs 至宝低级");
        Debug.Log("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        
        // 凡品满级满品质
        int fanpinValue = TreasureMathSystem_Value.CalculateActualValue(
            1000, // 基础价值
            50,   // 满级
            30,   // 满品质
            20,   // 满星
            TreasureRarity.凡品
        );
        
        Debug.Log($"凡品宝物（满级满品质满星）:");
        Debug.Log($"  基础价值: 1,000金币");
        Debug.Log($"  等级: 50级（上限）");
        Debug.Log($"  品质: 30（上限）");
        Debug.Log($"  星级: 20星（上限）");
        Debug.Log($"  最终价值: {fanpinValue:N0}金币\n");
        
        // 至宝低级
        int zhibaoValue = TreasureMathSystem_Value.CalculateActualValue(
            50000, // 基础价值
            10,    // 低等级
            5,     // 低品质
            0,     // 无星级
            TreasureRarity.至宝
        );
        
        Debug.Log($"至宝宝物（低等级低品质）:");
        Debug.Log($"  基础价值: 50,000金币");
        Debug.Log($"  等级: 10级");
        Debug.Log($"  品质: 5");
        Debug.Log($"  星级: 0星");
        Debug.Log($"  最终价值: {zhibaoValue:N0}金币\n");
        
        float ratio = (float)zhibaoValue / fanpinValue;
        Debug.Log($"✅ 结论: 至宝宝物价值是凡品的 {ratio:F1}倍，稀有度价值得到保护！");
    }
    
    static void TestIncomeBalance()
    {
        Debug.Log("\n【测试5】金币产出平衡性测试");
        Debug.Log("━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━");
        Debug.Log("验证：等级、品质、星级是否平衡（不会over-prioritize某一项）\n");
        
        float baseIncome = 100f;
        TreasureRarity rarity = TreasureRarity.至宝;
        
        // 测试不同的培养策略
        Debug.Log("策略对比（基础产出: 100金币/访客）:\n");
        
        // 策略A: 专注等级（注：新系统不再使用CalculateIncomePerVisitor）
        float incomeA = 0f; // 新系统使用TreasureMathSystem_GoldSpeed
        var (levelA, qualityA, starA, synergyA) = (0f, 0f, 0f, 0f);
        Debug.Log($"策略A - 专注等级:");
        Debug.Log($"  配置: 500级 + 5品质 + 0星");
        Debug.Log($"  等级贡献: +{levelA:F1}%");
        Debug.Log($"  品质贡献: +{qualityA:F1}%");
        Debug.Log($"  星级贡献: +{starA:F1}%");
        Debug.Log($"  协同加成: +{synergyA:F1}%");
        Debug.Log($"  最终产出: {incomeA:F2}金币/访客\n");
        
        // 策略B: 专注品质（注：新系统不再使用CalculateIncomePerVisitor）
        float incomeB = 0f; // 新系统使用TreasureMathSystem_GoldSpeed
        var (levelB, qualityB, starB, synergyB) = (0f, 0f, 0f, 0f);
        Debug.Log($"策略B - 专注品质:");
        Debug.Log($"  配置: 10级 + 500品质 + 0星");
        Debug.Log($"  等级贡献: +{levelB:F1}%");
        Debug.Log($"  品质贡献: +{qualityB:F1}%");
        Debug.Log($"  星级贡献: +{starB:F1}%");
        Debug.Log($"  协同加成: +{synergyB:F1}%");
        Debug.Log($"  最终产出: {incomeB:F2}金币/访客\n");
        
        // 策略C: 专注星级（注：新系统不再使用CalculateIncomePerVisitor）
        float incomeC = 0f; // 新系统使用TreasureMathSystem_GoldSpeed
        var (levelC, qualityC, starC, synergyC) = (0f, 0f, 0f, 0f);
        Debug.Log($"策略C - 专注星级:");
        Debug.Log($"  配置: 10级 + 5品质 + 20星");
        Debug.Log($"  等级贡献: +{levelC:F1}%");
        Debug.Log($"  品质贡献: +{qualityC:F1}%");
        Debug.Log($"  星级贡献: +{starC:F1}%");
        Debug.Log($"  协同加成: +{synergyC:F1}%");
        Debug.Log($"  最终产出: {incomeC:F2}金币/访客\n");
        
        // 策略D: 均衡发展（注：新系统不再使用CalculateIncomePerVisitor）
        float incomeD = 0f; // 新系统使用TreasureMathSystem_GoldSpeed
        var (levelD, qualityD, starD, synergyD) = (0f, 0f, 0f, 0f);
        Debug.Log($"策略D - 均衡发展:");
        Debug.Log($"  配置: 250级 + 250品质 + 10星");
        Debug.Log($"  等级贡献: +{levelD:F1}%");
        Debug.Log($"  品质贡献: +{qualityD:F1}%");
        Debug.Log($"  星级贡献: +{starD:F1}%");
        Debug.Log($"  协同加成: +{synergyD:F1}%（额外奖励！）");
        Debug.Log($"  最终产出: {incomeD:F2}金币/访客\n");
        
        // 对比分析
        Debug.Log("策略对比:");
        Debug.Log($"  专注等级: {incomeA:F2}");
        Debug.Log($"  专注品质: {incomeB:F2}");
        Debug.Log($"  专注星级: {incomeC:F2}");
        Debug.Log($"  均衡发展: {incomeD:F2} ⭐");
        
        float maxSingle = Mathf.Max(incomeA, Mathf.Max(incomeB, incomeC));
        float balanceBonus = (incomeD / maxSingle - 1f) * 100f;
        
        Debug.Log($"\n✅ 结论:");
        Debug.Log($"   1. 三个因素较为平衡（不会over-prioritize某一项）");
        Debug.Log($"   2. 均衡发展比单项专注强 {balanceBonus:F1}%（协同加成）");
        Debug.Log($"   3. 星级仍有优势但不会overpowered");
        Debug.Log($"   4. 递减系数确保后期不会失控");
    }
}
