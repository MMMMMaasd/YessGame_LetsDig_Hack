using UnityEngine;

public class UIBugFixTest : MonoBehaviour
{
    [Header("测试设置")]
    public bool runTestOnStart = true;
    
    void Start()
    {
        if (runTestOnStart)
        {
            Invoke("TestUIBugFixes", 2f);
        }
    }
    
    [ContextMenu("测试UI Bug修复")]
    public void TestUIBugFixes()
    {
        Debug.Log("=== 测试UI Bug修复 ===");
        
        TestPickaxeUI();
        TestLandUI();
        
        Debug.Log("=== 测试完成 ===");
    }
    
    [ContextMenu("测试锄头UI")]
    public void TestPickaxeUI()
    {
        Debug.Log("--- 测试锄头UI ---");
        
        var player = DigManager.Instance?.Player;
        if (player == null)
        {
            Debug.LogError("❌ 未找到PlayerData！");
            return;
        }
        
        Debug.Log($"当前锄头槽位状态: [{string.Join(", ", player.PickaxeSlots)}]");
        Debug.Log($"玩家拥有锄头IDs: [{string.Join(", ", player.OwnedPickaxeIDs)}]");
        
        // 统计每个锄头ID的装备数量
        var equippedCount = new System.Collections.Generic.Dictionary<int, int>();
        for (int i = 0; i < player.PickaxeSlots.Length; i++)
        {
            int pickaxeId = player.PickaxeSlots[i];
            if (pickaxeId > 0)
            {
                if (!equippedCount.ContainsKey(pickaxeId))
                    equippedCount[pickaxeId] = 0;
                equippedCount[pickaxeId]++;
            }
        }
        
        Debug.Log("锄头装备统计:");
        foreach (var kvp in equippedCount)
        {
            Debug.Log($"  锄头ID{kvp.Key}: 已装备{kvp.Value}个");
        }
        
        // 检查数据一致性
        foreach (var ownedId in player.OwnedPickaxeIDs)
        {
            int totalCount = 0;
            foreach (var id in player.OwnedPickaxeIDs)
            {
                if (id == ownedId) totalCount++;
            }
            
            int equippedCountForThisId = equippedCount.ContainsKey(ownedId) ? equippedCount[ownedId] : 0;
            int availableCount = totalCount - equippedCountForThisId;
            
            Debug.Log($"锄头ID{ownedId}: 总拥有{totalCount}个, 已装备{equippedCountForThisId}个, 可用{availableCount}个");
            
            if (availableCount < 0)
            {
                Debug.LogError($"❌ 数据不一致！锄头ID{ownedId}的可用数量为负数！");
            }
        }
    }
    
    [ContextMenu("测试地块UI")]
    public void TestLandUI()
    {
        Debug.Log("--- 测试地块UI ---");
        
        var player = DigManager.Instance?.Player;
        if (player == null)
        {
            Debug.LogError("❌ 未找到PlayerData！");
            return;
        }
        
        Debug.Log("地块拥有情况:");
        Debug.Log($"  D级地块: {player.GetLandCount("land_D")}个");
        Debug.Log($"  C级地块: {player.GetLandCount("land_C")}个");
        Debug.Log($"  B级地块: {player.GetLandCount("land_B")}个");
        Debug.Log($"  A级地块: {player.GetLandCount("land_A")}个");
        Debug.Log($"  S级地块: {player.GetLandCount("land_S")}个");
        Debug.Log($"  SSS级地块: {player.GetLandCount("land_SSS")}个");
        
        // 测试价格显示逻辑
        if (GameConfigManager.Instance != null)
        {
            Debug.Log("地块价格:");
            Debug.Log($"  D级地块: {GameConfigManager.Instance.GetLandPrice("land_D")}金币");
            Debug.Log($"  C级地块: {GameConfigManager.Instance.GetLandPrice("land_C")}金币");
            Debug.Log($"  B级地块: {GameConfigManager.Instance.GetLandPrice("land_B")}金币");
            Debug.Log($"  A级地块: {GameConfigManager.Instance.GetLandPrice("land_A")}金币");
            Debug.Log($"  S级地块: {GameConfigManager.Instance.GetLandPrice("land_S")}金币");
            Debug.Log($"  SSS级地块: {GameConfigManager.Instance.GetLandPrice("land_SSS")}金币");
        }
    }
    
    [ContextMenu("模拟装备锄头")]
    public void SimulateEquipPickaxe()
    {
        Debug.Log("--- 模拟装备锄头 ---");
        
        var player = DigManager.Instance?.Player;
        if (player == null)
        {
            Debug.LogError("❌ 未找到PlayerData！");
            return;
        }
        
        // 模拟装备锄头到第一个槽位
        int slotIndex = 0;
        int pickaxeId = 1;
        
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
            Debug.Log("✅ 锄头UI已刷新");
        }
        
        Debug.Log("--- 模拟完成 ---");
    }
    
    [ContextMenu("模拟购买地块")]
    public void SimulateBuyLand()
    {
        Debug.Log("--- 模拟购买地块 ---");
        
        var player = DigManager.Instance?.Player;
        if (player == null)
        {
            Debug.LogError("❌ 未找到PlayerData！");
            return;
        }
        
        // 模拟购买D级地块
        Debug.Log($"购买前D级地块数量: {player.GetLandCount("land_D")}");
        
        player.AddLandCount("land_D", 1);
        
        Debug.Log($"购买后D级地块数量: {player.GetLandCount("land_D")}");
        
        // 保存数据
        DigManager.Instance.SavePlayerData();
        DigManager.Instance.NotifyPlayerDataChanged();
        
        // 刷新UI
        var buyLandUI = FindObjectOfType<BuyLandUI>();
        if (buyLandUI != null)
        {
            buyLandUI.RefreshUIandLandOptions();
            Debug.Log("✅ 地块UI已刷新");
        }
        
        Debug.Log("--- 模拟完成 ---");
    }
    
    [ContextMenu("检查UI一致性")]
    public void CheckUIConsistency()
    {
        Debug.Log("--- 检查UI一致性 ---");
        
        var player = DigManager.Instance?.Player;
        if (player == null)
        {
            Debug.LogError("❌ 未找到PlayerData！");
            return;
        }
        
        // 检查锄头UI
        var pickaxeUI = FindObjectOfType<PickaxeUpgradeUI>();
        if (pickaxeUI != null)
        {
            Debug.Log("✅ 找到PickaxeUpgradeUI");
        }
        else
        {
            Debug.LogWarning("⚠️ 未找到PickaxeUpgradeUI");
        }
        
        // 检查地块UI
        var buyLandUI = FindObjectOfType<BuyLandUI>();
        if (buyLandUI != null)
        {
            Debug.Log("✅ 找到BuyLandUI");
        }
        else
        {
            Debug.LogWarning("⚠️ 未找到BuyLandUI");
        }
        
        // 检查ItemDetailPanel
        var itemDetailPanel = FindObjectOfType<ItemDetailPanel>();
        if (itemDetailPanel != null)
        {
            Debug.Log("✅ 找到ItemDetailPanel");
        }
        else
        {
            Debug.LogWarning("⚠️ 未找到ItemDetailPanel");
        }
        
        Debug.Log("--- 检查完成 ---");
    }
} 