using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 锄头装备测试脚本 - 验证锄头装备系统是否正常工作
/// </summary>
public class PickaxeEquipTest : MonoBehaviour
{
    [ContextMenu("测试锄头装备系统")]
    public void TestPickaxeEquipSystem()
    {
        Debug.Log("=== 测试锄头装备系统 ===");
        
        var player = DigManager.Instance?.Player;
        if (player == null)
        {
            Debug.LogError("❌ 玩家数据为空");
            return;
        }
        
        // 1. 检查初始状态
        Debug.Log($"初始拥有锄头: [{string.Join(", ", player.OwnedPickaxeIDs)}]");
        Debug.Log($"初始PickaxeSlots: [{string.Join(", ", player.PickaxeSlots)}]");
        Debug.Log($"初始PickaxeInstanceSlots: [{string.Join(", ", player.PickaxeInstanceSlots)}]");
        
        // 2. 检查是否有可装备的锄头
        if (player.OwnedPickaxeIDs.Count == 0)
        {
            Debug.LogWarning("⚠️ 玩家没有拥有任何锄头");
            return;
        }
        
        // 3. 检查是否有空槽位
        bool hasEmptySlot = false;
        int emptySlotIndex = -1;
        for (int i = 0; i < player.PickaxeSlots.Length; i++)
        {
            if (player.PickaxeSlots[i] == 0)
            {
                hasEmptySlot = true;
                emptySlotIndex = i;
                break;
            }
        }
        
        if (!hasEmptySlot)
        {
            Debug.LogWarning("⚠️ 没有空槽位可以装备锄头");
            return;
        }
        
        Debug.Log($"✅ 找到空槽位: {emptySlotIndex}");
        
        // 4. 模拟装备锄头
        int pickaxeId = player.OwnedPickaxeIDs[0];
        int instanceId = 0; // 假设第一个实例的ID是0
        
        player.PickaxeSlots[emptySlotIndex] = pickaxeId;
        player.PickaxeInstanceSlots[emptySlotIndex] = instanceId;
        
        Debug.Log($"✅ 模拟装备锄头ID{pickaxeId}实例{instanceId}到槽位{emptySlotIndex}");
        
        // 5. 检查装备后状态
        Debug.Log($"装备后PickaxeSlots: [{string.Join(", ", player.PickaxeSlots)}]");
        Debug.Log($"装备后PickaxeInstanceSlots: [{string.Join(", ", player.PickaxeInstanceSlots)}]");
        Debug.Log($"装备后拥有锄头: [{string.Join(", ", player.OwnedPickaxeIDs)}]");
        
        // 6. 检查isEquipped逻辑
        bool isEquipped = false;
        for (int i = 0; i < player.PickaxeInstanceSlots.Length; i++)
        {
            if (player.PickaxeInstanceSlots[i] == instanceId)
            {
                isEquipped = true;
                break;
            }
        }
        
        Debug.Log($"✅ 锄头实例{instanceId}已装备状态: {isEquipped}");
        
        // 7. 保存数据并刷新UI
        DigManager.Instance.SavePlayerData();
        DigManager.Instance.NotifyPlayerDataChanged();
        
        Debug.Log("=== 测试完成 ===");
    }
    
    [ContextMenu("检查锄头装备状态")]
    public void CheckPickaxeEquipStatus()
    {
        Debug.Log("=== 检查锄头装备状态 ===");
        
        var player = DigManager.Instance?.Player;
        if (player == null)
        {
            Debug.LogError("❌ 玩家数据为空");
            return;
        }
        
        Debug.Log($"当前拥有锄头: [{string.Join(", ", player.OwnedPickaxeIDs)}]");
        Debug.Log($"当前PickaxeSlots: [{string.Join(", ", player.PickaxeSlots)}]");
        Debug.Log($"当前PickaxeInstanceSlots: [{string.Join(", ", player.PickaxeInstanceSlots)}]");
        
        // 检查每个槽位的装备状态
        for (int i = 0; i < player.PickaxeSlots.Length; i++)
        {
            if (player.PickaxeSlots[i] > 0)
            {
                Debug.Log($"槽位{i}: 锄头ID={player.PickaxeSlots[i]}, 实例ID={player.PickaxeInstanceSlots[i]}");
            }
            else if (player.PickaxeSlots[i] == 0)
            {
                Debug.Log($"槽位{i}: 空槽位");
            }
            else
            {
                Debug.Log($"槽位{i}: 未解锁");
            }
        }
        
        Debug.Log("=== 检查完成 ===");
    }
}
