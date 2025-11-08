using UnityEngine;

public class PickaxeUIBugTest : MonoBehaviour
{
    [Header("测试设置")]
    public bool runTestOnStart = true;
    
    void Start()
    {
        if (runTestOnStart)
        {
            Invoke("TestPickaxeUI", 2f); // 延迟2秒确保所有UI都已初始化
        }
    }
    
    [ContextMenu("测试锄头UI刷新")]
    public void TestPickaxeUI()
    {
        Debug.Log("=== 测试锄头UI刷新功能 ===");
        
        var pickaxeUI = FindObjectOfType<PickaxeUpgradeUI>();
        if (pickaxeUI == null)
        {
            Debug.LogError("❌ 未找到PickaxeUpgradeUI组件！");
            return;
        }
        
        var player = DigManager.Instance?.Player;
        if (player == null)
        {
            Debug.LogError("❌ 未找到PlayerData！");
            return;
        }
        
        Debug.Log($"✅ 找到PickaxeUpgradeUI组件");
        Debug.Log($"当前玩家锄头槽位状态: [{string.Join(", ", player.PickaxeSlots)}]");
        Debug.Log($"玩家拥有锄头IDs: [{string.Join(", ", player.OwnedPickaxeIDs)}]");
        
        // 测试ForceRefreshAll方法
        Debug.Log("测试ForceRefreshAll方法...");
        pickaxeUI.ForceRefreshAll();
        Debug.Log("✅ ForceRefreshAll方法调用完成");
        
        // 测试RefreshSelectPanel方法
        Debug.Log("测试RefreshSelectPanel方法...");
        pickaxeUI.RefreshSelectPanel();
        Debug.Log("✅ RefreshSelectPanel方法调用完成");
        
        Debug.Log("=== 测试完成 ===");
    }
    
    [ContextMenu("模拟装备锄头")]
    public void SimulateEquipPickaxe()
    {
        Debug.Log("=== 模拟装备锄头 ===");
        
        var player = DigManager.Instance?.Player;
        if (player == null)
        {
            Debug.LogError("❌ 未找到PlayerData！");
            return;
        }
        
        // 模拟装备锄头到第一个槽位
        int slotIndex = 0;
        int pickaxeId = 1; // 假设装备ID为1的锄头
        
        Debug.Log($"模拟装备锄头ID{pickaxeId}到槽位{slotIndex}");
        Debug.Log($"装备前槽位状态: [{string.Join(", ", player.PickaxeSlots)}]");
        
        player.PickaxeSlots[slotIndex] = pickaxeId;
        
        Debug.Log($"装备后槽位状态: [{string.Join(", ", player.PickaxeSlots)}]");
        
        // 保存数据
        DigManager.Instance.SavePlayerData();
        DigManager.Instance.NotifyPlayerDataChanged();
        
        // 刷新UI
        var pickaxeUI = FindObjectOfType<PickaxeUpgradeUI>();
        if (pickaxeUI != null)
        {
            pickaxeUI.ForceRefreshAll();
            Debug.Log("✅ UI已刷新");
        }
        
        Debug.Log("=== 模拟完成 ===");
    }
    
    [ContextMenu("检查锄头数据一致性")]
    public void CheckPickaxeDataConsistency()
    {
        Debug.Log("=== 检查锄头数据一致性 ===");
        
        var player = DigManager.Instance?.Player;
        if (player == null)
        {
            Debug.LogError("❌ 未找到PlayerData！");
            return;
        }
        
        // 检查PickaxeSlots中的装备状态
        var equippedIds = new System.Collections.Generic.HashSet<int>();
        for (int i = 0; i < player.PickaxeSlots.Length; i++)
        {
            if (player.PickaxeSlots[i] > 0)
            {
                equippedIds.Add(player.PickaxeSlots[i]);
            }
        }
        
        Debug.Log($"已装备的锄头IDs: [{string.Join(", ", equippedIds)}]");
        Debug.Log($"玩家拥有的锄头IDs: [{string.Join(", ", player.OwnedPickaxeIDs)}]");
        
        // 检查是否有装备的锄头不在拥有列表中
        foreach (var equippedId in equippedIds)
        {
            if (!player.OwnedPickaxeIDs.Contains(equippedId))
            {
                Debug.LogWarning($"⚠️ 发现装备的锄头ID{equippedId}不在拥有列表中！");
            }
        }
        
        // 检查每个拥有锄头的装备状态
        foreach (var ownedId in player.OwnedPickaxeIDs)
        {
            int equippedCount = 0;
            for (int i = 0; i < player.PickaxeSlots.Length; i++)
            {
                if (player.PickaxeSlots[i] == ownedId)
                {
                    equippedCount++;
                }
            }
            
            int totalCount = 0;
            foreach (var id in player.OwnedPickaxeIDs)
            {
                if (id == ownedId)
                {
                    totalCount++;
                }
            }
            
            Debug.Log($"锄头ID{ownedId}: 总拥有{totalCount}个, 已装备{equippedCount}个, 可用{totalCount - equippedCount}个");
        }
        
        Debug.Log("=== 检查完成 ===");
    }
} 