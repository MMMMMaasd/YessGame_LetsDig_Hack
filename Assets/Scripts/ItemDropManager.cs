using System.Collections.Generic;
using UnityEngine;
using ItemSystem;

/// <summary>
/// 物品掉落管理器
/// 负责处理地块挖掘时的物品掉落逻辑
/// </summary>
public class ItemDropManager : MonoBehaviour
{
    public static ItemDropManager Instance { get; private set; }
    
    [Header("掉落设置")]
    [SerializeField] private bool enableItemDrops = true;
    [SerializeField] private bool debugItemDrops = true;
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Debug.Log("[ItemDropManager] 物品掉落管理器初始化完成");
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    /// <summary>
    /// 处理地块挖掘时的物品掉落
    /// </summary>
    /// <param name="landConfig">地块配置</param>
    /// <returns>掉落的物品列表</returns>
    public List<ItemReward> ProcessItemDrops(GameConfig.LandGradeConfig landConfig)
    {
        List<ItemReward> droppedItems = new List<ItemReward>();
        
        if (!enableItemDrops || landConfig?.itemDrops == null || landConfig.itemDrops.Count == 0)
        {
            if (debugItemDrops)
            {
                Debug.Log("[ItemDropManager] 没有配置物品掉落或掉落功能已禁用");
            }
            return droppedItems;
        }
        
        if (debugItemDrops)
        {
            Debug.Log($"[ItemDropManager] 开始处理物品掉落，地块：{landConfig.landName}，配置数量：{landConfig.itemDrops.Count}");
        }
        
        // 解析物品信息
        foreach (var drop in landConfig.itemDrops)
        {
            drop.ResolveItemInfo();
        }
        
        // 处理每个物品掉落
        foreach (var drop in landConfig.itemDrops)
        {
            if (drop.itemID <= 0) continue;
            
            // 概率判定
            float randomValue = Random.Range(0f, 1f);
            
            if (debugItemDrops)
            {
                Debug.Log($"[ItemDropManager] 物品{drop.itemName}({drop.itemID}) 掉落判定: {randomValue:F3} vs {drop.probability:F3}");
            }
            
            if (randomValue <= drop.probability)
            {
                // 掉落成功，固定掉落1个
                int dropAmount = drop.GetDropAmount();
                
                droppedItems.Add(new ItemReward(drop.itemID, dropAmount, drop.itemName));
                
                if (debugItemDrops)
                {
                    Debug.Log($"[ItemDropManager] ✅ {drop.itemName} 掉落成功！数量：{dropAmount}");
                }
            }
            else
            {
                if (debugItemDrops)
                {
                    Debug.Log($"[ItemDropManager] ❌ {drop.itemName} 掉落失败");
                }
            }
        }
        
        if (debugItemDrops)
        {
            Debug.Log($"[ItemDropManager] 物品掉落处理完成，共掉落 {droppedItems.Count} 种物品");
        }
        
        return droppedItems;
    }
    
    /// <summary>
    /// 给予掉落物品给玩家
    /// </summary>
    /// <param name="droppedItems">掉落的物品列表</param>
    /// <returns>是否成功给予所有物品</returns>
    public bool GiveItemsToPlayer(List<ItemReward> droppedItems)
    {
        if (droppedItems == null || droppedItems.Count == 0)
        {
            return true; // 没有物品需要给予，视为成功
        }
        
        if (ItemManager.Instance == null)
        {
            Debug.LogError("[ItemDropManager] ItemManager不可用，无法给予物品");
            return false;
        }
        
        bool allSuccess = true;
        
        foreach (var item in droppedItems)
        {
            bool success = ItemManager.Instance.AddItem(item.ItemID, item.Amount, true);
            if (!success)
            {
                Debug.LogError($"[ItemDropManager] 给予物品失败：ID={item.ItemID}, 数量={item.Amount}");
                allSuccess = false;
            }
        }
        
        if (allSuccess && debugItemDrops)
        {
            Debug.Log($"[ItemDropManager] ✅ 成功给予玩家 {droppedItems.Count} 种物品");
        }
        
        return allSuccess;
    }
    
    /// <summary>
    /// 处理地块挖掘完整流程（掉落+给予）
    /// </summary>
    /// <param name="landConfig">地块配置</param>
    /// <returns>实际给予的物品列表</returns>
    public List<ItemReward> HandleDigComplete(GameConfig.LandGradeConfig landConfig)
    {
        var droppedItems = ProcessItemDrops(landConfig);
        
        if (droppedItems.Count > 0)
        {
            bool success = GiveItemsToPlayer(droppedItems);
            if (!success)
            {
                Debug.LogError("[ItemDropManager] 给予物品过程中出现错误");
            }
        }
        
        return droppedItems;
    }
    
    /// <summary>
    /// 获取地块的物品掉落预览（用于UI显示）
    /// </summary>
    /// <param name="landConfig">地块配置</param>
    /// <returns>物品掉落信息列表</returns>
    public List<ItemDropPreview> GetItemDropPreview(GameConfig.LandGradeConfig landConfig)
    {
        List<ItemDropPreview> preview = new List<ItemDropPreview>();
        
        if (landConfig?.itemDrops == null || landConfig.itemDrops.Count == 0)
        {
            return preview;
        }
        
        foreach (var drop in landConfig.itemDrops)
        {
            if (drop.itemID <= 0) continue;
            
            drop.ResolveItemInfo(); // 确保物品信息已解析
            
            preview.Add(new ItemDropPreview
            {
                ItemID = drop.itemID,
                ItemName = drop.itemName,
                ItemRarity = drop.itemRarity,
                DropAmount = 1, // 固定掉落1个
                Probability = drop.probability
            });
        }
        
        return preview;
    }
    
    /// <summary>
    /// 调试：模拟掉落测试
    /// </summary>
    [ContextMenu("测试掉落")]
    public void TestItemDrops()
    {
        // 创建一个测试地块配置
        var testLandConfig = new GameConfig.LandGradeConfig();
        testLandConfig.landName = "测试地块";
        testLandConfig.itemDrops = new List<GameConfig.ItemDropConfig>();
        
        // 添加测试物品掉落
        testLandConfig.itemDrops.Add(new GameConfig.ItemDropConfig(12, 0.5f)); // 炫灵魂珠碎片
        testLandConfig.itemDrops.Add(new GameConfig.ItemDropConfig(13, 0.3f)); // 淬灵髓液
        
        Debug.Log($"[ItemDropManager] 开始测试掉落，地块：{testLandConfig.landName}");
        
        var droppedItems = ProcessItemDrops(testLandConfig);
        
        Debug.Log($"[ItemDropManager] 测试掉落结果：");
        foreach (var item in droppedItems)
        {
            Debug.Log($"[ItemDropManager]   - 物品ID: {item.ItemID}, 数量: {item.Amount}");
        }
    }
}

/// <summary>
/// 物品掉落预览信息（用于UI显示）
/// </summary>
[System.Serializable]
public class ItemDropPreview
{
    public int ItemID;
    public string ItemName;
    public string ItemRarity;
    public int DropAmount = 1; // 固定掉落数量
    public float Probability;
}
