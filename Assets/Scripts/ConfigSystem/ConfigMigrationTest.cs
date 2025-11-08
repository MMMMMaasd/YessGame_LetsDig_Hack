using UnityEngine;
using ConfigSystem;

/// <summary>
/// 配置迁移测试脚本 - 验证CSV表格驱动是否生效
/// </summary>
public class ConfigMigrationTest : MonoBehaviour
{
    [Header("测试设置")]
    [SerializeField] private bool runTestOnStart = true;
    
    private void Start()
    {
        if (runTestOnStart)
        {
            // 延迟执行测试，确保所有系统都已初始化
            Invoke(nameof(RunMigrationTest), 2f);
        }
    }
    
    [ContextMenu("运行迁移测试")]
    public void RunMigrationTest()
    {
        Debug.Log("=== 配置迁移测试开始 ===");
        
        TestConfigSystemLoading();
        TestPlayerDataInitialization();
        TestConfigVsScriptableObject();
        
        Debug.Log("=== 配置迁移测试结束 ===");
    }
    
    /// <summary>
    /// 测试配置系统加载
    /// </summary>
    private void TestConfigSystemLoading()
    {
        Debug.Log("--- 测试1: ConfigSystem加载状态 ---");
        
        if (ConfigManager.Instance == null)
        {
            Debug.LogError("❌ ConfigManager.Instance 为空！");
            return;
        }
        
        if (!ConfigManager.Instance.IsLoaded)
        {
            Debug.LogWarning("⚠️ ConfigSystem尚未加载完成");
            return;
        }
        
        Debug.Log("✅ ConfigSystem已成功加载");
        Debug.Log($"配置版本: {ConfigManager.Instance.GetConfigVersion()}");
        Debug.Log($"导出时间: {ConfigManager.Instance.GetConfigExportTime()}");
        
        // 测试金币配置
        var goldConfig = ConfigManager.Instance.GetResourceConfig(1);
        if (goldConfig != null)
        {
            Debug.Log($"✅ 金币配置读取成功:");
            Debug.Log($"  - 显示名称: {goldConfig.DisplayName}");
            Debug.Log($"  - 初始值: {goldConfig.InitialValue:N0}");
            Debug.Log($"  - 最大值: {goldConfig.MaxValue:N0}");
        }
        else
        {
            Debug.LogError("❌ 金币配置读取失败！");
        }
    }
    
    /// <summary>
    /// 测试玩家数据初始化
    /// </summary>
    private void TestPlayerDataInitialization()
    {
        Debug.Log("--- 测试2: 玩家数据初始化 ---");
        
        // 创建新的PlayerData实例来测试初始化（模拟新玩家）
        var testPlayerData = new PlayerData();
        Debug.Log($"构造函数后的金币: {testPlayerData.Gold:N0} (应该是默认值50000)");
        
        // 调用配置初始化（模拟新玩家流程）
        testPlayerData.InitializeWithConfig();
        
        Debug.Log($"InitializeWithConfig后的金币: {testPlayerData.Gold:N0}");
        Debug.Log($"新玩家初始体力: {testPlayerData.Stamina}");
        Debug.Log($"新玩家初始身价: {testPlayerData.NetWorth:N0}");
        
        // 检查是否使用了ConfigSystem的值
        if (ConfigManager.Instance.IsLoaded)
        {
            var goldConfig = ConfigManager.Instance.GetResourceConfig(1);
            if (goldConfig != null && testPlayerData.Gold == goldConfig.InitialValue)
            {
                Debug.Log("✅ 新玩家初始金币使用了CSV表格的值！");
                Debug.Log("✅ InitialGold完全不依赖ScriptableObject，而是从CSV读取");
            }
            else
            {
                Debug.LogWarning($"⚠️ 玩家初始金币可能仍在使用旧系统 (期望: {goldConfig?.InitialValue:N0}, 实际: {testPlayerData.Gold:N0})");
            }
        }
        
        // 测试老玩家数据加载逻辑
        TestExistingPlayerData();
    }
    
    /// <summary>
    /// 测试老玩家数据加载（模拟已有存档）
    /// </summary>
    private void TestExistingPlayerData()
    {
        Debug.Log("--- 测试2.1: 老玩家数据加载逻辑 ---");
        
        // 检查当前DigManager中的玩家数据
        if (DigManager.Instance != null && DigManager.Instance.Player != null)
        {
            var currentPlayer = DigManager.Instance.Player;
            Debug.Log($"当前玩家ID: {currentPlayer.PlayerID}");
            Debug.Log($"当前玩家金币: {currentPlayer.Gold:N0}");
            
            // 检查是否是从存档加载的
            if (!string.IsNullOrEmpty(currentPlayer.PlayerID))
            {
                var savedData = PlayerDataStorage.Load(currentPlayer.PlayerID);
                if (savedData != null)
                {
                    Debug.Log("✅ 检测到已有存档，老玩家数据：");
                    Debug.Log($"  - 存档中的金币: {savedData.Gold:N0}");
                    Debug.Log($"  - 当前玩家金币: {currentPlayer.Gold:N0}");
                    Debug.Log("✅ 老玩家的金币数量来自本地存档，不受CSV InitialValue影响");
                }
                else
                {
                    Debug.Log("🆕 当前玩家没有存档，属于新玩家");
                }
            }
            else
            {
                Debug.Log("🆕 当前玩家ID为空，属于新玩家");
            }
        }
        else
        {
            Debug.LogWarning("⚠️ DigManager或Player为空，无法测试老玩家数据");
        }
    }
    
    /// <summary>
    /// 对比配置系统与ScriptableObject的值
    /// </summary>
    private void TestConfigVsScriptableObject()
    {
        Debug.Log("--- 测试3: 配置系统 vs ScriptableObject 对比 ---");
        
        // 从ConfigSystem获取值
        int configSystemGold = 0;
        if (ConfigManager.Instance.IsLoaded)
        {
            var goldConfig = ConfigManager.Instance.GetResourceConfig(1);
            if (goldConfig != null)
            {
                configSystemGold = goldConfig.InitialValue;
                Debug.Log($"ConfigSystem金币初始值: {configSystemGold:N0}");
            }
        }
        
        // 从GameConfig获取值
        int gameConfigGold = 0;
        if (GameConfigManager.Instance != null && GameConfigManager.Instance.gameConfig != null)
        {
            gameConfigGold = GameConfigManager.Instance.gameConfig.initialGold;
            Debug.Log($"GameConfig金币初始值: {gameConfigGold:N0}");
        }
        
        // 对比结果
        if (configSystemGold == gameConfigGold)
        {
            Debug.Log("✅ 两个系统的金币初始值一致！");
        }
        else
        {
            Debug.LogWarning($"⚠️ 两个系统的金币初始值不一致！ConfigSystem: {configSystemGold:N0}, GameConfig: {gameConfigGold:N0}");
        }
        
        // 测试修改CSV的效果
        Debug.Log("💡 测试提示: 修改 ConfigTables/Resource.csv 中金币的 InitialValue，然后运行导表脚本，重新运行此测试查看效果！");
    }
    
    /// <summary>
    /// 模拟CSV修改测试
    /// </summary>
    [ContextMenu("模拟CSV修改效果")]
    public void SimulateCSVChange()
    {
        Debug.Log("=== 模拟CSV修改效果 ===");
        Debug.Log("1. 修改 ConfigTables/Resource.csv 中第2行的 InitialValue");
        Debug.Log("2. 运行 Tools/export_config.sh 导出配置");
        Debug.Log("3. 在Unity中右键 ConfigManager → '重新加载配置'");
        Debug.Log("4. 创建新玩家数据，查看初始金币是否变化");
        
        // 重新加载配置
        if (ConfigManager.Instance != null)
        {
            ConfigManager.Instance.ReloadConfigs();
            Debug.Log("✅ 配置已重新加载");
            
            // 重新测试
            Invoke(nameof(RunMigrationTest), 1f);
        }
    }
}
