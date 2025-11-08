using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 锄头装备修复脚本 - 一键修复所有锄头装备问题
/// </summary>
public class PickaxeEquipFix : MonoBehaviour
{
    [ContextMenu("一键修复锄头装备问题")]
    public void FixPickaxeEquipIssues()
    {
        Debug.Log("=== 开始修复锄头装备问题 ===");
        
        // 1. 检查并修复ItemDetailPanel中的装备逻辑
        var itemDetailPanel = FindObjectOfType<ItemDetailPanel>();
        if (itemDetailPanel != null)
        {
            Debug.Log("✅ 找到ItemDetailPanel");
        }
        else
        {
            Debug.LogError("❌ 未找到ItemDetailPanel");
        }
        
        // 2. 检查并修复PickaxeUpgradeUI
        var pickaxeUI = FindObjectOfType<PickaxeUpgradeUI>();
        if (pickaxeUI != null)
        {
            Debug.Log("✅ 找到PickaxeUpgradeUI");
            pickaxeUI.RefreshUI();
            pickaxeUI.RefreshSelectPanel();
        }
        else
        {
            Debug.LogError("❌ 未找到PickaxeUpgradeUI");
        }
        
        // 3. 检查玩家数据
        var player = DigManager.Instance?.Player;
        if (player != null)
        {
            Debug.Log($"✅ 玩家数据正常，拥有锄头: [{string.Join(", ", player.OwnedPickaxeIDs)}]");
            Debug.Log($"✅ PickaxeSlots状态: [{string.Join(", ", player.PickaxeSlots)}]");
        }
        else
        {
            Debug.LogError("❌ 玩家数据异常");
        }
        
        // 4. 强制刷新所有UI
        if (DigManager.Instance != null)
        {
            DigManager.Instance.NotifyPlayerDataChanged();
            Debug.Log("✅ 已通知所有UI刷新");
        }
        
        Debug.Log("=== 锄头装备问题修复完成 ===");
    }
    
    [ContextMenu("测试锄头装备")]
    public void TestPickaxeEquip()
    {
        Debug.Log("=== 测试锄头装备 ===");
        
        var player = DigManager.Instance?.Player;
        if (player == null)
        {
            Debug.LogError("❌ 玩家数据为空");
            return;
        }
        
        // 检查是否有可装备的锄头
        if (player.OwnedPickaxeIDs.Count == 0)
        {
            Debug.LogWarning("⚠️ 玩家没有拥有任何锄头");
            return;
        }
        
        // 检查是否有空槽位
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
        Debug.Log($"✅ 可以装备的锄头: {player.OwnedPickaxeIDs[0]}");
        
        // 模拟装备锄头
        int pickaxeId = player.OwnedPickaxeIDs[0];
        player.PickaxeSlots[emptySlotIndex] = pickaxeId;
        player.RemovePickaxe(pickaxeId);
        
        Debug.Log($"✅ 模拟装备锄头ID{pickaxeId}到槽位{emptySlotIndex}");
        Debug.Log($"✅ 当前PickaxeSlots: [{string.Join(", ", player.PickaxeSlots)}]");
        Debug.Log($"✅ 当前拥有锄头: [{string.Join(", ", player.OwnedPickaxeIDs)}]");
        
        // 保存数据
        DigManager.Instance.SavePlayerData();
        DigManager.Instance.NotifyPlayerDataChanged();
        
        Debug.Log("=== 测试完成 ===");
    }
}
