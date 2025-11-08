using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

/// <summary>
/// 新手玩家测试工具 - 快速给玩家添加资源
/// </summary>
public class NewPlayerTestTool : EditorWindow
{
    private int itemAmount = 1000;
    private int goldAmount = 999999;
    private int ingotAmount = 10000;
    
    [MenuItem("Tools/测试工具/新手玩家资源包")]
    public static void ShowWindow()
    {
        GetWindow<NewPlayerTestTool>("新手资源包");
    }

    private void OnGUI()
    {
        GUILayout.Label("新手玩家测试工具", EditorStyles.boldLabel);
        GUILayout.Label("快速给玩家添加测试资源", EditorStyles.miniLabel);
        GUILayout.Space(10);

        // 配置项
        EditorGUILayout.LabelField("配置:", EditorStyles.boldLabel);
        itemAmount = EditorGUILayout.IntField("每种物品数量:", itemAmount);
        goldAmount = EditorGUILayout.IntField("金币数量:", goldAmount);
        ingotAmount = EditorGUILayout.IntField("元宝数量:", ingotAmount);
        
        GUILayout.Space(10);

        // 一键完整设置
        if (GUILayout.Button("🎁 一键设置完整新手资源包", GUILayout.Height(50)))
        {
            SetupCompleteNewPlayerPackage();
        }

        GUILayout.Space(10);
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        GUILayout.Space(10);

        // 分项设置
        EditorGUILayout.LabelField("单项设置:", EditorStyles.boldLabel);

        if (GUILayout.Button("添加所有物品", GUILayout.Height(35)))
        {
            AddAllItems();
        }

        GUILayout.Space(5);

        if (GUILayout.Button("添加测试宝物", GUILayout.Height(35)))
        {
            AddTestTreasure();
        }

        GUILayout.Space(5);

        if (GUILayout.Button("🎁 添加所有宝物 (每个1件)", GUILayout.Height(35)))
        {
            AddAllTreasures();
        }

        GUILayout.Space(5);

        if (GUILayout.Button("💰 拉满所有道具和货币", GUILayout.Height(35)))
        {
            MaxOutAllItemsAndCurrency();
        }

        GUILayout.Space(5);

        if (GUILayout.Button("添加金币和元宝", GUILayout.Height(35)))
        {
            AddCurrency();
        }

        GUILayout.Space(5);

        if (GUILayout.Button("🔥 添加淬心髓液 (升级材料)", GUILayout.Height(35)))
        {
            AddHeartEssences();
        }

        GUILayout.Space(5);

        if (GUILayout.Button("🔷 添加100个碧海青鳞碎片 (合成测试)", GUILayout.Height(35)))
        {
            AddAzureSeaScaleFragments();
        }

        GUILayout.Space(10);
        EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
        GUILayout.Space(10);

        // 清空功能
        EditorGUILayout.LabelField("危险操作:", EditorStyles.boldLabel);
        GUI.color = Color.red;
        if (GUILayout.Button("❌ 清空所有数据", GUILayout.Height(30)))
        {
            if (EditorUtility.DisplayDialog("警告", "确定要清空所有玩家数据吗？这个操作不可逆！", "确定清空", "取消"))
            {
                ClearAllData();
            }
        }
        GUI.color = Color.white;
    }

    /// <summary>
    /// 一键设置完整新手资源包
    /// </summary>
    private void SetupCompleteNewPlayerPackage()
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("错误", "请在Play Mode下运行此工具！", "确定");
            return;
        }

        if (!CheckManagers())
            return;

        int itemCount = 0;
        int treasureCount = 0;

        // 拉满所有物品（而不是添加固定数量）
        itemCount = MaxOutAllItemsInternal();

        // 添加所有宝物
        treasureCount = AddAllTreasuresInternal();

        // 拉满货币
        MaxOutCurrencyInternal();

        // 保存数据
        DigManager.Instance?.SavePlayerData();

        // 验证升级材料是否成功添加
        int spiritEssence = ItemSystem.ItemManager.Instance.GetItemAmount(43);  // 润灵浆
        int qualityLow = ItemSystem.ItemManager.Instance.GetItemAmount(13);     // 下品淬灵髓液
        int qualityMid = ItemSystem.ItemManager.Instance.GetItemAmount(15);     // 中品淬灵髓液

        string message = $"✅ 新手资源包设置完成！\n\n" +
                        $"📦 拉满了 {itemCount} 种物品\n" +
                        $"💎 添加了 {treasureCount} 个宝物\n" +
                        $"💰 金币: {DigManager.Instance.Player.Gold:N0}\n" +
                        $"💎 元宝: {DigManager.Instance.Player.Ingots:N0}\n\n" +
                        $"🔥 升级材料验证：\n" +
                        $"润灵浆(价值等级升级): {spiritEssence}\n" +
                        $"下品淬灵髓液(品质提升): {qualityLow}\n" +
                        $"中品淬灵髓液(品质提升): {qualityMid}\n\n" +
                        $"祝测试愉快！";

        EditorUtility.DisplayDialog("成功", message, "太棒了！");
        Debug.Log($"[NewPlayerTestTool] {message}");
    }

    /// <summary>
    /// 添加所有物品
    /// </summary>
    private void AddAllItems()
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("错误", "请在Play Mode下运行此工具！", "确定");
            return;
        }

        if (!CheckManagers())
            return;

        int count = AddAllItemsInternal();
        DigManager.Instance?.SavePlayerData();

        EditorUtility.DisplayDialog("成功", $"已添加 {count} 种物品，每种 {itemAmount} 个！", "确定");
        Debug.Log($"[NewPlayerTestTool] 添加了{count}种物品");
    }

    /// <summary>
    /// 内部方法：添加所有物品
    /// </summary>
    private int AddAllItemsInternal()
    {
        // 所有物品ID列表
        int[] itemIDs = new int[]
        {
            1,   // 地契
            12,  // 炫灵魂珠碎片
            13,  // 下品淬灵髓液
            14,  // 功德簿
            15,  // 中品淬灵髓液
            16,  // 上品淬灵髓液
            17,  // 极品淬灵髓液
            18,  // 淬灵宝箱
            20,  // 锄头图纸
            21,  // 锄头图纸残页
            22,  // 大功德簿
            23,  // 地契（新）
            24,  // 凝心露
            25,  // 翠心珠
            26,  // 蕴心丹
            27,  // 小体力丹
            28,  // 中体力丹
            29,  // 碧海青鳞碎片
            30,  // 极品碎片宝箱
            31,  // 拜神贴
            32,  // 如意金箍棒碎片
            33,  // 庚金弯刀碎片
            34,  // 焰灵魂珠碎片
            35,  // 紫焰灵石碎片
            36,  // 紫雷双生锏碎片
            37,  // 红玉三叉戟碎片
            38,  // 金兽焚香匣碎片
            39,  // 金龙玉印碎片
            40,  // 黄金宝匣碎片
            41,  // 龙纹古剑碎片
            42,  // 混合宝箱
            43,  // 下品淬心髓液
            44,  // 中品淬心髓液
            45,  // 上品淬心髓液
            46,  // 极品淬心髓液
            99,  // 测试卡
        };

        int successCount = 0;
        foreach (int itemID in itemIDs)
        {
            try
            {
                ItemSystem.ItemManager.Instance.AddItem(itemID, itemAmount);
                successCount++;
                
                // 特别记录淬心髓液的添加
                if (itemID >= 43 && itemID <= 46)
                {
                    string itemName = itemID switch
                    {
                        43 => "下品淬心髓液",
                        44 => "中品淬心髓液",
                        45 => "上品淬心髓液",
                        46 => "极品淬心髓液",
                        _ => $"物品{itemID}"
                    };
                    Debug.Log($"[NewPlayerTestTool] ✅ 成功添加: {itemName} (ID:{itemID}) x{itemAmount}");
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[NewPlayerTestTool] ❌ 添加物品{itemID}失败: {e.Message}");
            }
        }

        Debug.Log($"[NewPlayerTestTool] 总计成功添加 {successCount}/{itemIDs.Length} 种物品");
        return successCount;
    }

    /// <summary>
    /// 添加测试宝物
    /// </summary>
    private void AddTestTreasure()
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("错误", "请在Play Mode下运行此工具！", "确定");
            return;
        }

        if (!CheckManagers())
            return;

        int count = AddTestTreasureInternal();
        DigManager.Instance?.SavePlayerData();

        EditorUtility.DisplayDialog("成功", $"已添加 {count} 个测试宝物！", "确定");
    }

    /// <summary>
    /// 内部方法：添加测试宝物
    /// </summary>
    private int AddTestTreasureInternal()
    {
        // 添加一个初级宝物用于测试
        string testTreasureID = "T_SilverBracelet"; // 银手镯
        
        // 检查是否已存在
        var existing = DigManager.Instance.Player.Inventory.Find(t => t.TreasureID == testTreasureID);
        if (existing != null)
        {
            Debug.Log($"[NewPlayerTestTool] 宝物 {testTreasureID} 已存在，跳过添加");
            return 0;
        }

        var treasure = new TreasureInstance(testTreasureID);
        treasure.Level = 1;
        treasure.Star = 1;
        treasure.Quality = 5;
        treasure.MaxLevel = 100;

        DigManager.Instance.Player.Inventory.Add(treasure);

        Debug.Log($"[NewPlayerTestTool] 添加测试宝物: {testTreasureID}");
        return 1;
    }

    /// <summary>
    /// 添加货币
    /// </summary>
    private void AddCurrency()
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("错误", "请在Play Mode下运行此工具！", "确定");
            return;
        }

        if (!CheckManagers())
            return;

        AddCurrencyInternal();
        DigManager.Instance?.SavePlayerData();

        EditorUtility.DisplayDialog("成功", 
            $"已添加货币！\n" +
            $"金币: {goldAmount}\n" +
            $"元宝: {ingotAmount}", "确定");
    }

    /// <summary>
    /// 内部方法：添加货币
    /// </summary>
    private void AddCurrencyInternal()
    {
        DigManager.Instance.Player.Gold += goldAmount;
        DigManager.Instance.Player.Ingots += ingotAmount;

        Debug.Log($"[NewPlayerTestTool] 添加金币: {goldAmount}, 元宝: {ingotAmount}");
    }

    /// <summary>
    /// 添加淬心髓液（宝物升级材料）
    /// </summary>
    private void AddHeartEssences()
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("错误", "请在Play Mode下运行此工具！", "确定");
            return;
        }

        if (!CheckManagers())
            return;

        Debug.LogWarning("[NewPlayerTestTool] ========== 开始添加淬心髓液 ==========");

        // 添加所有品级的淬心髓液
        int[] itemIds = { 43, 44, 45, 46 };
        string[] itemNames = { "下品淬心髓液", "中品淬心髓液", "上品淬心髓液", "极品淬心髓液" };
        int successCount = 0;

        for (int i = 0; i < itemIds.Length; i++)
        {
            int itemId = itemIds[i];
            string itemName = itemNames[i];
            
            // 检查配置是否存在
            var config = ItemSystem.ItemManager.Instance.GetItemConfig(itemId);
            if (config == null)
            {
                Debug.LogError($"[NewPlayerTestTool] ❌ 物品配置不存在: {itemName} (ID:{itemId})");
                Debug.LogError($"    → 请检查 StreamingAssets/Config/Item.csv 是否包含ID {itemId}");
                continue;
            }
            
            Debug.Log($"[NewPlayerTestTool] ✅ 找到配置: {itemName} (ID:{itemId}) - {config.DisplayName}");
            
            // 尝试添加物品
            bool result = ItemSystem.ItemManager.Instance.AddItem(itemId, itemAmount, showMessage: false);
            if (result)
            {
                successCount++;
                int currentAmount = ItemSystem.ItemManager.Instance.GetItemAmount(itemId);
                Debug.LogWarning($"[NewPlayerTestTool] ✅ 添加成功: {itemName} x{itemAmount}, 当前总数: {currentAmount}");
            }
            else
            {
                Debug.LogError($"[NewPlayerTestTool] ❌ 添加失败: {itemName} (ID:{itemId})");
            }
        }

        // 保存
        DigManager.Instance?.SavePlayerData();
        Debug.LogWarning($"[NewPlayerTestTool] ========== 添加完成: 成功{successCount}/{itemIds.Length} ==========");

        string message = $"添加完成！\n成功: {successCount}/{itemIds.Length}\n\n";
        for (int i = 0; i < itemIds.Length; i++)
        {
            int amount = ItemSystem.ItemManager.Instance.GetItemAmount(itemIds[i]);
            message += $"{itemNames[i]}: {amount}\n";
        }
        
        EditorUtility.DisplayDialog(successCount == itemIds.Length ? "成功" : "部分失败", message, "确定");
    }

    /// <summary>
    /// 添加碧海青鳞碎片（合成测试）
    /// </summary>
    private void AddAzureSeaScaleFragments()
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("错误", "请在Play Mode下运行此工具！", "确定");
            return;
        }

        if (!CheckManagers())
            return;

        Debug.Log("[NewPlayerTestTool] ========== 开始添加碧海青鳞碎片 ==========");

        // 碧海青鳞碎片ID = 29
        int fragmentID = 29;
        int fragmentAmount = 100;
        string fragmentName = "碧海青鳞碎片";

        // 检查配置是否存在
        var config = ItemSystem.ItemManager.Instance.GetItemConfig(fragmentID);
        if (config == null)
        {
            Debug.LogError($"[NewPlayerTestTool] ❌ 物品配置不存在: {fragmentName} (ID:{fragmentID})");
            EditorUtility.DisplayDialog("错误", $"找不到物品配置！\n{fragmentName} (ID:{fragmentID})", "确定");
            return;
        }

        Debug.Log($"[NewPlayerTestTool] ✅ 找到配置: {fragmentName} (ID:{fragmentID}) - {config.DisplayName}");

        // 尝试添加物品
        bool result = ItemSystem.ItemManager.Instance.AddItem(fragmentID, fragmentAmount, showMessage: false);
        if (result)
        {
            int currentAmount = ItemSystem.ItemManager.Instance.GetItemAmount(fragmentID);
            Debug.Log($"[NewPlayerTestTool] ✅ 添加成功: {fragmentName} x{fragmentAmount}, 当前总数: {currentAmount}");
            
            // 保存
            DigManager.Instance?.SavePlayerData();
            Debug.Log($"[NewPlayerTestTool] ========== 添加完成 ==========");

            string message = $"添加成功！\n\n{fragmentName} x{fragmentAmount}\n当前总数: {currentAmount}";
            EditorUtility.DisplayDialog("成功", message, "确定");
        }
        else
        {
            Debug.LogError($"[NewPlayerTestTool] ❌ 添加失败: {fragmentName} (ID:{fragmentID})");
            EditorUtility.DisplayDialog("失败", $"添加失败！\n{fragmentName} (ID:{fragmentID})", "确定");
        }
    }

    /// <summary>
    /// 清空所有数据
    /// </summary>
    private void ClearAllData()
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("错误", "请在Play Mode下运行此工具！", "确定");
            return;
        }

        if (!CheckManagers())
            return;

        // 清空背包
        DigManager.Instance.Player.Inventory.Clear();

        // 清空物品
        if (ItemSystem.ItemManager.Instance != null)
        {
            // 注意：这里需要根据实际的ItemManager实现来清空物品
            Debug.Log("[NewPlayerTestTool] 物品系统暂不支持清空操作");
        }

        // 重置货币
        DigManager.Instance.Player.Gold = 0;
        DigManager.Instance.Player.Ingots = 0;

        DigManager.Instance.SavePlayerData();

        EditorUtility.DisplayDialog("完成", "所有数据已清空！", "确定");
        Debug.Log("[NewPlayerTestTool] 所有数据已清空");
    }

    /// <summary>
    /// 检查管理器是否存在
    /// </summary>
    private bool CheckManagers()
    {
        if (DigManager.Instance == null || DigManager.Instance.Player == null)
        {
            EditorUtility.DisplayDialog("错误", "DigManager或Player未初始化！\n请确保游戏已正确启动。", "确定");
            return false;
        }

        if (ItemSystem.ItemManager.Instance == null)
        {
            EditorUtility.DisplayDialog("错误", "ItemManager未初始化！\n请确保游戏已正确启动。", "确定");
            return false;
        }

        return true;
    }

    /// <summary>
    /// 添加所有宝物
    /// </summary>
    private void AddAllTreasures()
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("错误", "请在Play Mode下运行此工具！", "确定");
            return;
        }

        if (!CheckManagers())
            return;

        int count = AddAllTreasuresInternal();
        DigManager.Instance?.SavePlayerData();

        EditorUtility.DisplayDialog("成功", $"已添加 {count} 个宝物到背包！", "确定");
        Debug.Log($"[NewPlayerTestTool] 添加了{count}个宝物");
    }

    /// <summary>
    /// 内部方法：添加所有宝物
    /// </summary>
    private int AddAllTreasuresInternal()
    {
        int successCount = 0;

        try
        {
            // 使用TreasureAdapter获取所有宝物配置
            var allTreasures = ConfigSystem.ConfigManager.Instance.GetAllTreasureConfigs();
            
            if (allTreasures == null)
            {
                Debug.LogError("[NewPlayerTestTool] 无法获取宝物配置列表");
                return 0;
            }

            foreach (var treasureConfig in allTreasures)
            {
                try
                {
                    // 检查是否已存在该宝物
                    var existing = DigManager.Instance.Player.Inventory.Find(t => t.TreasureID == treasureConfig.Name);
                    if (existing != null)
                    {
                        Debug.Log($"[NewPlayerTestTool] 宝物 {treasureConfig.DisplayName} 已存在，跳过");
                        continue;
                    }

                    // 创建宝物实例
                    var treasure = new TreasureInstance(treasureConfig.Name);
                    treasure.Level = 1;
                    treasure.Star = 1;
                    treasure.Quality = treasureConfig.Quality;
                    treasure.MaxLevel = 100;
                    treasure.Exp = 0;

                    // 添加到背包
                    DigManager.Instance.Player.Inventory.Add(treasure);
                    successCount++;

                    Debug.Log($"[NewPlayerTestTool] ✅ 添加宝物: {treasureConfig.DisplayName} (ID:{treasureConfig.Name})");
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[NewPlayerTestTool] ❌ 添加宝物失败 {treasureConfig.DisplayName}: {e.Message}");
                }
            }

            Debug.Log($"[NewPlayerTestTool] 总计成功添加 {successCount} 个宝物");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[NewPlayerTestTool] ❌ 获取宝物列表失败: {e.Message}");
        }

        return successCount;
    }

    /// <summary>
    /// 拉满所有道具和货币
    /// </summary>
    private void MaxOutAllItemsAndCurrency()
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("错误", "请在Play Mode下运行此工具！", "确定");
            return;
        }

        if (!CheckManagers())
            return;

        int itemCount = MaxOutAllItemsInternal();
        MaxOutCurrencyInternal();

        DigManager.Instance?.SavePlayerData();

        string message = $"✅ 拉满完成！\n\n" +
                        $"📦 拉满了 {itemCount} 种物品\n" +
                        $"💰 金币: {DigManager.Instance.Player.Gold:N0}\n" +
                        $"💎 元宝: {DigManager.Instance.Player.Ingots:N0}";

        EditorUtility.DisplayDialog("成功", message, "确定");
        Debug.Log($"[NewPlayerTestTool] {message}");
    }

    /// <summary>
    /// 内部方法：拉满所有物品
    /// </summary>
    private int MaxOutAllItemsInternal()
    {
        int successCount = 0;

        try
        {
            // 获取所有物品配置
            var allItems = ConfigSystem.ConfigManager.Instance.GetAllItemConfigs();

            foreach (var itemConfig in allItems)
            {
                try
                {
                    // 跳过测试物品
                    if (itemConfig.ID == 99)
                        continue;

                    // 根据MaxStack设置数量
                    int maxAmount = itemConfig.MaxStack;
                    
                    // 添加物品
                    ItemSystem.ItemManager.Instance.AddItem(itemConfig.ID, maxAmount, showMessage: false);
                    successCount++;

                    Debug.Log($"[NewPlayerTestTool] ✅ 拉满物品: {itemConfig.DisplayName} (ID:{itemConfig.ID}) x{maxAmount}");
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[NewPlayerTestTool] ❌ 拉满物品失败 {itemConfig.DisplayName}: {e.Message}");
                }
            }

            Debug.Log($"[NewPlayerTestTool] 总计成功拉满 {successCount} 种物品");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[NewPlayerTestTool] ❌ 获取物品列表失败: {e.Message}");
        }

        return successCount;
    }

    /// <summary>
    /// 内部方法：拉满货币
    /// </summary>
    private void MaxOutCurrencyInternal()
    {
        // 设置金币为最大值 (999,999,999)
        DigManager.Instance.Player.Gold = 999999999;
        
        // 设置元宝为最大值 (999,999)
        DigManager.Instance.Player.Ingots = 999999;

        Debug.Log($"[NewPlayerTestTool] 💰 拉满货币: 金币={DigManager.Instance.Player.Gold:N0}, 元宝={DigManager.Instance.Player.Ingots:N0}");
    }
}
