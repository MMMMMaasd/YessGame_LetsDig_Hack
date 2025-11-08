using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 战利品掉落系统 - 管理自动挖掘的地块掉落
/// 玩家需要点击拾取才真正获得地块
/// </summary>
public class LootDropSystem : MonoBehaviour
{
    public static LootDropSystem Instance { get; private set; }

    // 事件：战利品数据变更
    public event Action OnLootDataChanged;
    
    // 🔧 待拾取战利品数量上限（防止离线太久产出过多）
    private int _maxPendingLootCount = 50; // 默认50个

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadConfig();
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    /// <summary>
    /// 从配置加载待拾取战利品上限
    /// </summary>
    private void LoadConfig()
    {
        var configManager = ConfigSystem.ConfigManager.Instance;
        if (configManager != null)
        {
            _maxPendingLootCount = configManager.GetGlobalConfigInt("MaxPendingLootCount", 100);
            Debug.Log($"[LootDropSystem] ⚙️ 加载配置: 待拾取战利品上限 = {_maxPendingLootCount}");
        }
        else
        {
            Debug.LogWarning("[LootDropSystem] ConfigManager未初始化，使用默认上限: 100");
        }
    }

    /// <summary>
    /// 添加一个战利品掉落（每次都创建新的UI，不累加）
    /// </summary>
    public void AddLootDrop(string landID, int quantity = 1)
    {
        var player = DigManager.Instance?.Player;
        if (player == null)
        {
            Debug.LogError("[LootDropSystem] Player数据为空，无法添加战利品");
            return;
        }

        // 初始化列表
        if (player.PendingLootDrops == null)
        {
            player.PendingLootDrops = new List<LootDropData>();
        }

        // 🔧 检查是否已达到上限
        if (player.PendingLootDrops.Count >= _maxPendingLootCount)
        {
            Debug.LogWarning($"[LootDropSystem] ⚠️ 待拾取战利品已达到上限 ({_maxPendingLootCount})，无法继续产出");
            return;
        }

        // 🔥 每次都创建新的战利品掉落（不累加）
        // 每个地块单独显示为一个UI Item
        var newLoot = new LootDropData
        {
            uniqueID = System.Guid.NewGuid().ToString(), // 唯一ID
            landID = landID,
            quantity = 1, // 固定为1，每个UI显示1个地块
            dropTime = DateTime.Now.ToBinary()
        };
        player.PendingLootDrops.Add(newLoot);
        
        Debug.Log($"[LootDropSystem] 🎁 新增战利品: {landID} (ID: {newLoot.uniqueID}, 当前总数: {player.PendingLootDrops.Count}/{_maxPendingLootCount})");

        DigManager.Instance?.SavePlayerData();
        OnLootDataChanged?.Invoke();
    }

    /// <summary>
    /// 拾取指定的战利品（通过唯一ID）
    /// </summary>
    public bool PickupLoot(string uniqueID)
    {
        var player = DigManager.Instance?.Player;
        if (player == null || player.PendingLootDrops == null)
            return false;

        var loot = player.PendingLootDrops.Find(l => l.uniqueID == uniqueID);
        if (loot == null)
        {
            Debug.LogWarning($"[LootDropSystem] 未找到战利品: {uniqueID}");
            return false;
        }

        // 添加地块到玩家背包（固定1个）
        int currentCount = player.GetLandCount(loot.landID);
        player.SetLandCount(loot.landID, currentCount + 1);
        
        Debug.Log($"[LootDropSystem] ✅ 拾取战利品: {loot.landID} x1 (ID: {uniqueID})");

        // 移除该战利品
        player.PendingLootDrops.Remove(loot);
        DigManager.Instance?.SavePlayerData();
        OnLootDataChanged?.Invoke();

        return true;
    }
    
    /// <summary>
    /// 一键拾取所有战利品
    /// </summary>
    public int PickupAllLoots()
    {
        var player = DigManager.Instance?.Player;
        if (player == null || player.PendingLootDrops == null)
            return 0;

        int totalPicked = 0;
        var lootsCopy = new List<LootDropData>(player.PendingLootDrops);

        foreach (var loot in lootsCopy)
        {
            int currentCount = player.GetLandCount(loot.landID);
            player.SetLandCount(loot.landID, currentCount + 1);
            totalPicked++;
            Debug.Log($"[LootDropSystem] ✅ 拾取: {loot.landID} x1 (ID: {loot.uniqueID})");
        }

        player.PendingLootDrops.Clear();
        DigManager.Instance?.SavePlayerData();
        OnLootDataChanged?.Invoke();

        Debug.Log($"[LootDropSystem] 🎊 拾取完成！共拾取 {totalPicked} 个地块");
        return totalPicked;
    }

    /// <summary>
    /// 获取所有待拾取的战利品
    /// </summary>
    public List<LootDropData> GetAllPendingLoots()
    {
        var player = DigManager.Instance?.Player;
        if (player == null || player.PendingLootDrops == null)
            return new List<LootDropData>();

        return new List<LootDropData>(player.PendingLootDrops);
    }

    /// <summary>
    /// 获取待拾取战利品总数
    /// </summary>
    public int GetTotalPendingCount()
    {
        var player = DigManager.Instance?.Player;
        if (player == null || player.PendingLootDrops == null)
            return 0;

        int total = 0;
        foreach (var loot in player.PendingLootDrops)
        {
            total += loot.quantity;
        }
        return total;
    }
    
    /// <summary>
    /// 触发UI刷新（供外部调用）
    /// </summary>
    public void TriggerRefresh()
    {
        OnLootDataChanged?.Invoke();
        Debug.Log("[LootDropSystem] 触发UI刷新");
    }
    
    /// <summary>
    /// 检查是否已达到待拾取上限
    /// </summary>
    public bool IsAtMaxCapacity()
    {
        var player = DigManager.Instance?.Player;
        if (player == null || player.PendingLootDrops == null)
            return false;
        
        return player.PendingLootDrops.Count >= _maxPendingLootCount;
    }
    
    /// <summary>
    /// 获取待拾取战利品上限
    /// </summary>
    public int GetMaxPendingLootCount()
    {
        return _maxPendingLootCount;
    }
    
    /// <summary>
    /// 获取当前待拾取战利品数量
    /// </summary>
    public int GetCurrentPendingCount()
    {
        var player = DigManager.Instance?.Player;
        if (player == null || player.PendingLootDrops == null)
            return 0;
        
        return player.PendingLootDrops.Count;
    }
}

/// <summary>
/// 战利品数据
/// </summary>
[System.Serializable]
public class LootDropData
{
    public string uniqueID;     // 唯一ID（用于准确拾取）
    public string landID;       // 地块ID
    public int quantity;        // 数量（固定为1）
    public long dropTime;       // 掉落时间（DateTime.ToBinary()）
}

