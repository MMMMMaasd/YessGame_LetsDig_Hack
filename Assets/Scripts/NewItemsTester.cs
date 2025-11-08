using UnityEngine;
using ItemSystem;
using System.Collections.Generic;

/// <summary>
/// 新物品测试器 - 用于测试所有新增物品的功能
/// </summary>
public class NewItemsTester : MonoBehaviour
{
    [Header("测试设置")]
    [Tooltip("是否在开始时自动给予测试物品")]
    public bool giveItemsOnStart = false;
    
    [Tooltip("每种物品给予的数量")]
    public int testItemCount = 10;

    void Start()
    {
        if (giveItemsOnStart)
        {
            // 延迟执行，确保ItemManager已初始化
            Invoke(nameof(GiveAllNewItems), 1f);
        }
    }

    /// <summary>
    /// 给当前玩家所有新物品
    /// </summary>
    [ContextMenu("给予所有新物品")]
    public void GiveAllNewItems()
    {
        if (DigManager.Instance?.Player == null)
        {
            Debug.LogError("[NewItemsTester] 玩家数据不存在");
            return;
        }

        Debug.Log($"[NewItemsTester] 开始给予所有新物品，每种 {testItemCount} 个");

        var player = DigManager.Instance.Player;
        
        // 确保PlayerItems字典已初始化
        if (player.PlayerItems == null)
            player.PlayerItems = new Dictionary<int, PlayerItem>();

        // === 官爵系统物品 ===
        AddOrUpdateItem(player, 14, testItemCount, "功德簿");
        AddOrUpdateItem(player, 22, testItemCount, "大功德簿");
        
        // === 地块系统物品 ===
        AddOrUpdateItem(player, 23, testItemCount, "地契");
        
        // === 锄头系统物品 ===
        AddOrUpdateItem(player, 20, testItemCount, "锄头图纸");
        AddOrUpdateItem(player, 21, testItemCount, "锄头图纸残页");
        
        // === 淬灵系统物品 ===
        AddOrUpdateItem(player, 13, testItemCount, "下品淬灵髓液");
        AddOrUpdateItem(player, 15, testItemCount, "中品淬灵髓液");
        AddOrUpdateItem(player, 16, testItemCount, "上品淬灵髓液");
        AddOrUpdateItem(player, 17, testItemCount, "极品淬灵髓液");
        AddOrUpdateItem(player, 18, testItemCount, "淬灵宝箱");
        
        // === 突破系统物品 ===
        AddOrUpdateItem(player, 24, testItemCount, "凝心露");
        AddOrUpdateItem(player, 25, testItemCount, "翠心珠");
        
        // === 体力系统物品 ===
        AddOrUpdateItem(player, 27, testItemCount, "小体力丹");
        AddOrUpdateItem(player, 28, testItemCount, "中体力丹");
        
        // === 碎片系统物品 ===
        AddOrUpdateItem(player, 29, testItemCount, "碧海青鳞碎片");
        AddOrUpdateItem(player, 30, testItemCount, "极品碎片宝箱");

        // 保存玩家数据
        DigManager.Instance.SavePlayerData();
        
        // 通知UI刷新
        DigManager.Instance.NotifyPlayerDataChanged();
        
        Debug.Log($"[NewItemsTester] ✅ 所有新物品已给予完成！总计 16 种物品");
    }

    /// <summary>
    /// 添加或更新物品数量
    /// </summary>
    private void AddOrUpdateItem(PlayerData player, int itemID, int count, string itemName)
    {
        if (player.PlayerItems.ContainsKey(itemID))
        {
            player.PlayerItems[itemID].Quantity += count;
            Debug.Log($"[NewItemsTester] 更新物品: {itemName} (ID:{itemID}) +{count} = {player.PlayerItems[itemID].Quantity}");
        }
        else
        {
            player.PlayerItems[itemID] = new PlayerItem(itemID, count);
            Debug.Log($"[NewItemsTester] 新增物品: {itemName} (ID:{itemID}) x{count}");
        }
    }

    /// <summary>
    /// 显示当前玩家的所有新物品
    /// </summary>
    [ContextMenu("显示所有新物品")]
    public void ShowAllNewItems()
    {
        if (DigManager.Instance?.Player == null)
        {
            Debug.LogError("[NewItemsTester] 玩家数据不存在");
            return;
        }

        var player = DigManager.Instance.Player;
        Debug.Log("========== 玩家新物品清单 ==========");

        // 定义所有新物品ID和名称
        var newItems = new Dictionary<int, string>
        {
            {14, "功德簿"}, {22, "大功德簿"}, {23, "地契"},
            {20, "锄头图纸"}, {21, "锄头图纸残页"},
            {13, "下品淬灵髓液"}, {15, "中品淬灵髓液"}, {16, "上品淬灵髓液"}, 
            {17, "极品淬灵髓液"}, {18, "淬灵宝箱"},
            {24, "凝心露"}, {25, "翠心珠"},
            {27, "小体力丹"}, {28, "中体力丹"},
            {29, "碧海青鳞碎片"}, {30, "极品碎片宝箱"}
        };

        int totalItems = 0;
        foreach (var kvp in newItems)
        {
            int itemID = kvp.Key;
            string itemName = kvp.Value;
            
            if (player.PlayerItems.ContainsKey(itemID))
            {
                int quantity = player.PlayerItems[itemID].Quantity;
                Debug.Log($"✅ {itemName} (ID:{itemID}): {quantity}个");
                totalItems += quantity;
            }
            else
            {
                Debug.Log($"❌ {itemName} (ID:{itemID}): 0个");
            }
        }
        
        Debug.Log($"========== 总计: {totalItems}个新物品 ==========");
    }

    /// <summary>
    /// 清除所有新物品
    /// </summary>
    [ContextMenu("清除所有新物品")]
    public void ClearAllNewItems()
    {
        if (DigManager.Instance?.Player == null)
        {
            Debug.LogError("[NewItemsTester] 玩家数据不存在");
            return;
        }

        var player = DigManager.Instance.Player;
        
        // 新物品ID列表
        var newItemIDs = new int[] { 14, 22, 23, 20, 21, 13, 15, 16, 17, 18, 24, 25, 27, 28, 29, 30 };
        
        int removedCount = 0;
        foreach (int itemID in newItemIDs)
        {
            if (player.PlayerItems.ContainsKey(itemID))
            {
                player.PlayerItems.Remove(itemID);
                removedCount++;
            }
        }
        
        // 保存玩家数据
        DigManager.Instance.SavePlayerData();
        DigManager.Instance.NotifyPlayerDataChanged();
        
        Debug.Log($"[NewItemsTester] 已清除 {removedCount} 种新物品");
    }

    /// <summary>
    /// 测试物品使用功能
    /// </summary>
    [ContextMenu("测试物品使用")]
    public void TestItemUsage()
    {
        if (ItemManager.Instance == null)
        {
            Debug.LogError("[NewItemsTester] ItemManager不存在");
            return;
        }

        Debug.Log("========== 测试物品使用功能 ==========");

        // 测试可直接使用的物品
        var usableItems = new int[] { 18, 30 }; // 淬灵宝箱、极品碎片宝箱
        
        foreach (int itemID in usableItems)
        {
            var itemConfig = ItemManager.Instance.GetItemConfig(itemID);
            if (itemConfig != null)
            {
                Debug.Log($"物品: {itemConfig.DisplayName}");
                Debug.Log($"  类型: {itemConfig.Type}");
                Debug.Log($"  可使用: {itemConfig.CanUse}");
                Debug.Log($"  使用类型: {itemConfig.UseType}");
                Debug.Log($"  效果数据: {itemConfig.EffectData}");
            }
        }
    }

    /// <summary>
    /// 创建新玩家并给予测试物品
    /// </summary>
    [ContextMenu("创建测试新玩家")]
    public void CreateTestNewPlayer()
    {
        if (DigManager.Instance == null)
        {
            Debug.LogError("[NewItemsTester] DigManager不存在");
            return;
        }

        // 生成测试玩家ID
        string testPlayerID = "test_new_items_" + System.DateTime.Now.Ticks;
        
        // 创建新玩家
        var newPlayer = new PlayerData();
        newPlayer.PlayerID = testPlayerID;
        newPlayer.InitializeAsNewPlayer();
        
        Debug.Log($"[NewItemsTester] 创建测试玩家: {testPlayerID}");
        Debug.Log($"[NewItemsTester] 新玩家应该自动获得所有测试物品");
        
        // 显示新玩家的物品
        int itemCount = newPlayer.PlayerItems?.Count ?? 0;
        Debug.Log($"[NewItemsTester] 新玩家物品数量: {itemCount}");
        
        if (newPlayer.PlayerItems != null)
        {
            foreach (var kvp in newPlayer.PlayerItems)
            {
                var itemConfig = ItemManager.Instance?.GetItemConfig(kvp.Key);
                string itemName = itemConfig?.DisplayName ?? $"物品{kvp.Key}";
                Debug.Log($"  {itemName}: {kvp.Value.Quantity}个");
            }
        }
    }

    void OnGUI()
    {
        if (!Application.isPlaying) return;

        GUILayout.BeginArea(new Rect(10, Screen.height - 150, 300, 140));
        GUILayout.Label("新物品测试器", GUI.skin.box);
        
        if (GUILayout.Button("给予所有新物品"))
        {
            GiveAllNewItems();
        }
        
        if (GUILayout.Button("显示物品清单"))
        {
            ShowAllNewItems();
        }
        
        if (GUILayout.Button("清除所有新物品"))
        {
            ClearAllNewItems();
        }
        
        if (GUILayout.Button("测试物品功能"))
        {
            TestItemUsage();
        }
        
        GUILayout.EndArea();
    }
}
