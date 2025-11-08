using UnityEngine;
using ConfigSystem;

/// <summary>
/// 新玩家金币测试脚本 - 专门测试新玩家金币初始化
/// </summary>
public class NewPlayerGoldTest : MonoBehaviour
{
    [ContextMenu("测试新玩家金币初始化")]
    public void TestNewPlayerGold()
    {
        Debug.Log("=== 新玩家金币初始化测试 ===");
        
        // 1. 检查CSV配置
        if (ConfigManager.Instance != null && ConfigManager.Instance.IsLoaded)
        {
            var goldConfig = ConfigManager.Instance.GetResourceConfig(1);
            if (goldConfig != null)
            {
                Debug.Log($"✅ CSV配置读取成功: InitialValue = {goldConfig.InitialValue:N0}");
            }
            else
            {
                Debug.LogError("❌ 无法读取金币配置");
                return;
            }
        }
        else
        {
            Debug.LogError("❌ ConfigSystem未加载");
            return;
        }
        
        // 2. 创建测试PlayerData
        var testPlayer = new PlayerData();
        Debug.Log($"构造函数后金币: {testPlayer.Gold:N0}");
        
        // 3. 调用InitializeWithConfig
        testPlayer.InitializeWithConfig();
        Debug.Log($"InitializeWithConfig后金币: {testPlayer.Gold:N0}");
        
        // 4. 检查是否正确
        var goldConfig2 = ConfigManager.Instance.GetResourceConfig(1);
        if (testPlayer.Gold == goldConfig2.InitialValue)
        {
            Debug.Log("✅ 新玩家金币初始化正确！");
        }
        else
        {
            Debug.LogError($"❌ 新玩家金币初始化错误！期望: {goldConfig2.InitialValue:N0}, 实际: {testPlayer.Gold:N0}");
        }
    }
    
    [ContextMenu("创建新测试玩家")]
    public void CreateNewTestPlayer()
    {
        Debug.Log("=== 创建新测试玩家 ===");
        
        // 生成一个新的测试PlayerID
        string testPlayerID = "test_new_player_" + System.DateTime.Now.Ticks;
        Debug.Log($"测试PlayerID: {testPlayerID}");
        
        // 确保没有这个ID的存档
        PlayerDataStorage.Clear(testPlayerID);
        
        // 创建新PlayerData
        var newPlayer = new PlayerData();
        newPlayer.PlayerID = testPlayerID;
        
        Debug.Log($"创建后金币: {newPlayer.Gold:N0}");
        
        // 模拟DigManager的初始化流程
        // 1. 检查是否有存档
        PlayerData loaded = PlayerDataStorage.Load(testPlayerID);
        bool isExistingPlayer = (loaded != null);
        
        Debug.Log($"是否已有存档: {isExistingPlayer}");
        
        // 2. 如果是新玩家，使用ConfigSystem初始化
        if (!isExistingPlayer)
        {
            newPlayer.InitializeWithConfig();
            Debug.Log($"ConfigSystem初始化后金币: {newPlayer.Gold:N0}");
        }
        
        // 3. 保存新玩家数据
        PlayerDataStorage.Save(newPlayer);
        Debug.Log($"新玩家数据已保存: {testPlayerID}");
        
        // 4. 验证保存和加载
        PlayerData reloaded = PlayerDataStorage.Load(testPlayerID);
        if (reloaded != null)
        {
            Debug.Log($"重新加载后金币: {reloaded.Gold:N0}");
        }
    }
    
    [ContextMenu("清除所有测试存档")]
    public void ClearAllTestSaves()
    {
        // 清除以test_开头的所有PlayerID存档
        for (int i = 0; i < 100; i++)
        {
            PlayerDataStorage.Clear($"test_new_player_{i}");
            PlayerDataStorage.Clear($"test_player_00{i}");
        }
        Debug.Log("已清除所有测试存档");
    }
}
