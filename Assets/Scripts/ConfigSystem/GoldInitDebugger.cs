using UnityEngine;
using ConfigSystem;

/// <summary>
/// 金币初始化调试器 - 专门用于调试新玩家金币初始化问题
/// </summary>
public class GoldInitDebugger : MonoBehaviour
{
    [Header("调试设置")]
    [SerializeField] private bool debugOnStart = true;
    
    private void Start()
    {
        if (debugOnStart)
        {
            Invoke(nameof(DebugGoldInitialization), 3f); // 延迟3秒确保所有系统初始化完成
        }
    }
    
    [ContextMenu("调试金币初始化")]
    public void DebugGoldInitialization()
    {
        Debug.Log("=== 金币初始化调试开始 ===");
        
        // 1. 检查ConfigSystem状态
        DebugConfigSystemStatus();
        
        // 2. 检查当前玩家数据
        DebugCurrentPlayerData();
        
        // 3. 模拟新玩家创建
        DebugNewPlayerCreation();
        
        // 4. 测试CSV修改效果
        TestCSVChange();
        
        Debug.Log("=== 金币初始化调试结束 ===");
    }
    
    private void DebugConfigSystemStatus()
    {
        Debug.Log("--- 1. ConfigSystem状态检查 ---");
        
        if (ConfigManager.Instance == null)
        {
            Debug.LogError("❌ ConfigManager.Instance 为空！");
            return;
        }
        
        Debug.Log($"ConfigManager存在: ✅");
        Debug.Log($"ConfigManager已加载: {(ConfigManager.Instance.IsLoaded ? "✅" : "❌")}");
        
        if (ConfigManager.Instance.IsLoaded)
        {
            var goldConfig = ConfigManager.Instance.GetResourceConfig(1);
            if (goldConfig != null)
            {
                Debug.Log($"✅ 金币配置读取成功:");
                Debug.Log($"  - ID: {goldConfig.ID}");
                Debug.Log($"  - 名称: {goldConfig.DisplayName}");
                Debug.Log($"  - 初始值: {goldConfig.InitialValue:N0}");
                Debug.Log($"  - 最大值: {goldConfig.MaxValue:N0}");
            }
            else
            {
                Debug.LogError("❌ 金币配置读取失败！");
            }
        }
        else
        {
            Debug.LogWarning("⚠️ ConfigSystem尚未加载，尝试手动加载...");
            ConfigManager.Instance.LoadAllConfigs();
            if (ConfigManager.Instance.IsLoaded)
            {
                Debug.Log("✅ 手动加载ConfigSystem成功");
                var goldConfig = ConfigManager.Instance.GetResourceConfig(1);
                Debug.Log($"金币初始值: {goldConfig?.InitialValue:N0}");
            }
            else
            {
                Debug.LogError("❌ 手动加载ConfigSystem失败");
            }
        }
    }
    
    private void DebugCurrentPlayerData()
    {
        Debug.Log("--- 2. 当前玩家数据检查 ---");
        
        if (DigManager.Instance == null)
        {
            Debug.LogError("❌ DigManager.Instance 为空！");
            return;
        }
        
        if (DigManager.Instance.Player == null)
        {
            Debug.LogError("❌ DigManager.Instance.Player 为空！");
            return;
        }
        
        var player = DigManager.Instance.Player;
        Debug.Log($"当前玩家ID: {player.PlayerID}");
        Debug.Log($"当前玩家金币: {player.Gold:N0}");
        Debug.Log($"当前玩家体力: {player.Stamina}");
        Debug.Log($"当前玩家身价: {player.NetWorth:N0}");
        
        // 检查是否是从存档加载的
        if (!string.IsNullOrEmpty(player.PlayerID))
        {
            var savedData = PlayerDataStorage.Load(player.PlayerID);
            if (savedData != null)
            {
                Debug.Log("✅ 检测到存档，这是老玩家");
                Debug.Log($"存档中的金币: {savedData.Gold:N0}");
            }
            else
            {
                Debug.Log("🆕 没有检测到存档，这应该是新玩家");
            }
        }
    }
    
    private void DebugNewPlayerCreation()
    {
        Debug.Log("--- 3. 模拟新玩家创建 ---");
        
        // 创建一个测试用的PlayerData
        var testPlayer = new PlayerData();
        Debug.Log($"构造函数后金币: {testPlayer.Gold:N0}");
        
        // 手动调用配置初始化
        testPlayer.InitializeWithConfig();
        Debug.Log($"InitializeWithConfig后金币: {testPlayer.Gold:N0}");
        
        // 检查期望值
        if (ConfigManager.Instance.IsLoaded)
        {
            var goldConfig = ConfigManager.Instance.GetResourceConfig(1);
            if (goldConfig != null)
            {
                Debug.Log($"CSV中的期望值: {goldConfig.InitialValue:N0}");
                if (testPlayer.Gold == goldConfig.InitialValue)
                {
                    Debug.Log("✅ 新玩家金币初始化正确！");
                }
                else
                {
                    Debug.LogError($"❌ 新玩家金币初始化错误！期望: {goldConfig.InitialValue:N0}, 实际: {testPlayer.Gold:N0}");
                }
            }
        }
    }
    
    private void TestCSVChange()
    {
        Debug.Log("--- 4. CSV修改测试提示 ---");
        Debug.Log("要测试CSV修改效果，请按以下步骤操作：");
        Debug.Log("1. 修改 ConfigTables/Resource.csv 中金币的 InitialValue");
        Debug.Log("2. 运行 Tools/export_config.sh");
        Debug.Log("3. 在Unity中右键 ConfigManager → '重新加载配置'");
        Debug.Log("4. 重新运行此调试脚本");
        Debug.Log("5. 或者删除当前玩家存档，重新创建玩家验证");
    }
    
    [ContextMenu("清除当前玩家存档（重新创建玩家）")]
    public void ClearCurrentPlayerSave()
    {
        if (DigManager.Instance != null && DigManager.Instance.Player != null)
        {
            string playerId = DigManager.Instance.Player.PlayerID;
            if (!string.IsNullOrEmpty(playerId))
            {
                PlayerDataStorage.Clear(playerId);
                Debug.Log($"已清除玩家存档: {playerId}");
                Debug.Log("重新启动游戏将创建新玩家，使用CSV配置的初始金币");
            }
        }
    }
}
