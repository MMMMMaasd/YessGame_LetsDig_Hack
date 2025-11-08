using UnityEngine;
using UnityEditor;

/// <summary>
/// 宝物系统测试工具 - 用于验证宝物改革功能
/// </summary>
public class TreasureSystemTester : EditorWindow
{
    private TreasureInstance testTreasure;
    private string treasureID = "T_tongqian";
    private int targetLevel = 10;
    private Vector2 scrollPos;
    
    [MenuItem("Tools/宝物系统测试器")]
    public static void ShowWindow()
    {
        GetWindow<TreasureSystemTester>("宝物系统测试");
    }
    
    private void OnGUI()
    {
        scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
        
        GUILayout.Label("宝物系统改革测试工具", EditorStyles.boldLabel);
        EditorGUILayout.Space();
        
        // ========================================
        // 1. 配置加载测试
        // ========================================
        GUILayout.Label("1. 配置加载测试", EditorStyles.boldLabel);
        
        if (GUILayout.Button("测试配置加载"))
        {
            TestConfigLoading();
        }
        
        EditorGUILayout.Space();
        
        // ========================================
        // 2. 价值计算测试
        // ========================================
        GUILayout.Label("2. 价值计算测试", EditorStyles.boldLabel);
        
        if (GUILayout.Button("测试价值计算"))
        {
            TestValueCalculation();
        }
        
        EditorGUILayout.Space();
        
        // ========================================
        // 3. 升级系统测试
        // ========================================
        GUILayout.Label("3. 升级系统测试", EditorStyles.boldLabel);
        
        treasureID = EditorGUILayout.TextField("宝物ID:", treasureID);
        targetLevel = EditorGUILayout.IntField("目标等级:", targetLevel);
        
        if (GUILayout.Button("创建测试宝物"))
        {
            CreateTestTreasure();
        }
        
        if (testTreasure != null)
        {
            EditorGUILayout.HelpBox(
                $"测试宝物: {testTreasure.TreasureID}\n" +
                $"当前等级: {testTreasure.Level}\n" +
                $"当前星级: {testTreasure.Star}\n" +
                $"等级上限: {testTreasure.MaxLevel}\n" +
                $"当前价值: {testTreasure.GetActualValue()}",
                MessageType.Info
            );
            
            if (GUILayout.Button("测试升级"))
            {
                TestUpgrade();
            }
            
            if (GUILayout.Button("测试升星"))
            {
                TestAddStar();
            }
            
            if (GUILayout.Button("测试突破"))
            {
                TestBreakthrough();
            }
        }
        
        EditorGUILayout.Space();
        
        // ========================================
        // 4. 查询方法测试
        // ========================================
        GUILayout.Label("4. 查询方法测试", EditorStyles.boldLabel);
        
        if (GUILayout.Button("测试查询方法"))
        {
            TestQueryMethods();
        }
        
        EditorGUILayout.Space();
        
        // ========================================
        // 5. 批量测试
        // ========================================
        GUILayout.Label("5. 批量测试", EditorStyles.boldLabel);
        
        if (GUILayout.Button("运行所有测试"))
        {
            RunAllTests();
        }
        
        EditorGUILayout.EndScrollView();
    }
    
    /// <summary>
    /// 测试配置加载
    /// </summary>
    private void TestConfigLoading()
    {
        Debug.Log("========== 测试配置加载 ==========");
        
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("提示", "请在运行模式下测试配置加载", "确定");
            return;
        }
        
        if (TreasureUpgradeManager.Instance == null)
        {
            Debug.LogError("❌ TreasureUpgradeManager未初始化");
            return;
        }
        
        // 🆕 测试升级成本查询（需要传入稀有度）
        Debug.Log("--- 升级成本测试 ---");
        int cost1_common = TreasureUpgradeManager.Instance.GetUpgradeCost(TreasureRarity.凡品, 1);
        int cost1_top = TreasureUpgradeManager.Instance.GetUpgradeCost(TreasureRarity.至宝, 1);
        int cost50_common = TreasureUpgradeManager.Instance.GetUpgradeCost(TreasureRarity.凡品, 50);
        int cost50_top = TreasureUpgradeManager.Instance.GetUpgradeCost(TreasureRarity.至宝, 50);
        
        Debug.Log($"✅ 凡品1级升级成本: {cost1_common}");
        Debug.Log($"✅ 至宝1级升级成本: {cost1_top} (应该是凡品的19倍)");
        Debug.Log($"✅ 凡品50级升级成本: {cost50_common}");
        Debug.Log($"✅ 至宝50级升级成本: {cost50_top}");
        
        // 🆕 测试突破配置（需要传入稀有度）
        Debug.Log("--- 突破配置测试 ---");
        int newMax100_common = TreasureUpgradeManager.Instance.GetBreakthroughNewMaxLevel(TreasureRarity.凡品, 100);
        int newMax250_top = TreasureUpgradeManager.Instance.GetBreakthroughNewMaxLevel(TreasureRarity.至宝, 250);
        
        Debug.Log($"✅ 凡品100级突破后上限: {newMax100_common}");
        Debug.Log($"✅ 至宝250级突破后上限: {newMax250_top}");
        
        Debug.Log("========== 配置加载测试完成 ==========");
    }
    
    /// <summary>
    /// 测试价值计算
    /// </summary>
    private void TestValueCalculation()
    {
        Debug.Log("========== 测试价值计算 ==========");
        
        // 创建不同稀有度的宝物测试价值
        string[] treasureIDs = {
            "T_tongqian",      // 凡品
            "T_AncientCoinChain", // 下品
            "T_IceCrystalGem", // 中品
            "T_PhoenixFeatherSword", // 上品
            "T_VermilionBirdStaff", // 极品
            "T_GoldStarAltar"  // 仙品
        };
        
        foreach (var id in treasureIDs)
        {
            var treasure = new TreasureInstance(id);
            treasure.Level = 10;
            treasure.Star = 1;
            
            if (treasure.Template != null)
            {
                int value = treasure.GetActualValue();
                // 🔧 使用当前实际稀有度（考虑升阶）
                Debug.Log($"✅ {treasure.Template.treasureName} ({treasure.GetCurrentRarity()}): " +
                         $"10级1星价值={value}");
            }
        }
        
        Debug.Log("========== 价值计算测试完成 ==========");
    }
    
    /// <summary>
    /// 创建测试宝物
    /// </summary>
    private void CreateTestTreasure()
    {
        testTreasure = new TreasureInstance(treasureID);
        Debug.Log($"✅ 创建测试宝物: {treasureID}");
    }
    
    /// <summary>
    /// 测试升级
    /// </summary>
    private void TestUpgrade()
    {
        if (testTreasure == null)
        {
            Debug.LogError("❌ 请先创建测试宝物");
            return;
        }
        
        Debug.Log("========== 测试宝物升级 ==========");
        
        int oldLevel = testTreasure.Level;
        int oldValue = testTreasure.GetActualValue();
        
        testTreasure.UpgradeLevel(1);
        
        int newLevel = testTreasure.Level;
        int newValue = testTreasure.GetActualValue();
        
        Debug.Log($"✅ 升级测试完成:");
        Debug.Log($"   等级: {oldLevel} -> {newLevel}");
        Debug.Log($"   价值: {oldValue} -> {newValue}");
        
        Debug.Log("========== 升级测试完成 ==========");
    }
    
    /// <summary>
    /// 测试升星
    /// </summary>
    private void TestAddStar()
    {
        if (testTreasure == null)
        {
            Debug.LogError("❌ 请先创建测试宝物");
            return;
        }
        
        Debug.Log("========== 测试宝物升星 ==========");
        
        int oldStar = testTreasure.Star;
        int oldValue = testTreasure.GetActualValue();
        
        testTreasure.AddStar(1);
        
        int newStar = testTreasure.Star;
        int newValue = testTreasure.GetActualValue();
        
        Debug.Log($"✅ 升星测试完成:");
        Debug.Log($"   星级: {oldStar} -> {newStar}");
        Debug.Log($"   价值: {oldValue} -> {newValue}");
        
        Debug.Log("========== 升星测试完成 ==========");
    }
    
    /// <summary>
    /// 测试突破
    /// </summary>
    private void TestBreakthrough()
    {
        if (testTreasure == null)
        {
            Debug.LogError("❌ 请先创建测试宝物");
            return;
        }
        
        Debug.Log("========== 测试宝物突破 ==========");
        
        // 先升到等级上限
        testTreasure.Level = testTreasure.MaxLevel;
        
        int oldMaxLevel = testTreasure.MaxLevel;
        int nextMaxLevel = testTreasure.GetNextBreakthroughLevel();
        
        bool success = testTreasure.Breakthrough(nextMaxLevel);
        
        Debug.Log($"✅ 突破测试完成:");
        Debug.Log($"   等级上限: {oldMaxLevel} -> {testTreasure.MaxLevel}");
        Debug.Log($"   是否成功: {success}");
        
        Debug.Log("========== 突破测试完成 ==========");
    }
    
    /// <summary>
    /// 测试查询方法
    /// </summary>
    private void TestQueryMethods()
    {
        Debug.Log("========== 测试查询方法 ==========");
        
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("提示", "请在运行模式下测试查询方法", "确定");
            return;
        }
        
        if (TreasureUpgradeManager.Instance == null)
        {
            Debug.LogError("❌ TreasureUpgradeManager未初始化");
            return;
        }
        
        var manager = TreasureUpgradeManager.Instance;
        
        // 🆕 测试总成本计算（需要传入稀有度）
        int totalCost_common = manager.CalculateTotalUpgradeCost(TreasureRarity.凡品, 1, 50);
        int totalCost_top = manager.CalculateTotalUpgradeCost(TreasureRarity.至宝, 1, 50);
        Debug.Log($"✅ 凡品1-50级总成本: {totalCost_common}");
        Debug.Log($"✅ 至宝1-50级总成本: {totalCost_top}");
        
        // 测试创建宝物
        var treasure = new TreasureInstance("T_tongqian");
        treasure.Level = 10;
        
        int maxAffordable = manager.GetMaxAffordableLevel(treasure);
        Debug.Log($"✅ 基于当前材料可升至: {maxAffordable}级");
        
        Debug.Log("========== 查询方法测试完成 ==========");
    }
    
    /// <summary>
    /// 运行所有测试
    /// </summary>
    private void RunAllTests()
    {
        Debug.Log("========================================");
        Debug.Log("开始运行宝物系统完整测试套件");
        Debug.Log("========================================");
        
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("提示", "请在运行模式下运行所有测试", "确定");
            return;
        }
        
        TestConfigLoading();
        TestValueCalculation();
        
        // 创建测试宝物并测试所有功能
        testTreasure = new TreasureInstance("T_tongqian");
        TestUpgrade();
        TestAddStar();
        TestBreakthrough();
        
        TestQueryMethods();
        
        Debug.Log("========================================");
        Debug.Log("✅ 所有测试完成！");
        Debug.Log("========================================");
    }
}

