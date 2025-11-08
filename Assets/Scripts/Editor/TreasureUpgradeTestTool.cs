using UnityEngine;
using UnityEditor;

/// <summary>
/// 宝物升级系统测试工具
/// </summary>
public class TreasureUpgradeTestTool : EditorWindow
{
    [MenuItem("Tools/测试工具/宝物升级测试")]
    public static void ShowWindow()
    {
        GetWindow<TreasureUpgradeTestTool>("宝物升级测试");
    }

    private void OnGUI()
    {
        GUILayout.Label("宝物升级系统测试工具", EditorStyles.boldLabel);
        GUILayout.Space(10);

        if (GUILayout.Button("添加测试宝物到背包", GUILayout.Height(30)))
        {
            AddTestTreasureToInventory();
        }

        GUILayout.Space(10);

        if (GUILayout.Button("添加大量淬心髓液 (10000个)", GUILayout.Height(30)))
        {
            AddHeartEssence(10000);
        }

        GUILayout.Space(5);

        if (GUILayout.Button("添加凝心露 (100个)", GUILayout.Height(30)))
        {
            AddConcentrationDew(100);
        }

        GUILayout.Space(5);

        if (GUILayout.Button("添加翠心珠 (50个)", GUILayout.Height(30)))
        {
            AddEmeraldPearl(50);
        }

        GUILayout.Space(20);

        if (GUILayout.Button("查看当前背包宝物", GUILayout.Height(30)))
        {
            ShowInventoryTreasures();
        }

        GUILayout.Space(20);
        
        GUILayout.Label("快速设置:", EditorStyles.boldLabel);
        
        if (GUILayout.Button("一键设置：宝物+材料", GUILayout.Height(40)))
        {
            AddTestTreasureToInventory();
            AddHeartEssence(10000);
            AddConcentrationDew(100);
            AddEmeraldPearl(50);
            EditorUtility.DisplayDialog("成功", "已添加测试宝物和全部材料！", "确定");
        }
    }

    private void AddTestTreasureToInventory()
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("错误", "请在Play Mode下运行此工具！", "确定");
            return;
        }

        if (DigManager.Instance == null || DigManager.Instance.Player == null)
        {
            EditorUtility.DisplayDialog("错误", "DigManager或Player未初始化！", "确定");
            return;
        }

        // 创建一个测试宝物实例
        string testTreasureID = "T_01_001"; // 使用第一个宝物ID
        
        // 检查是否已存在
        var existing = DigManager.Instance.Player.Inventory.Find(t => t.TreasureID == testTreasureID);
        if (existing != null)
        {
            EditorUtility.DisplayDialog("提示", 
                $"该宝物已存在于背包中！\n" +
                $"等级: {existing.Level}\n" +
                $"星级: {existing.Star}\n" +
                $"品质: {existing.Quality}\n" +
                $"上限: {existing.MaxLevel}", "确定");
            return;
        }

        var treasure = new TreasureInstance(testTreasureID);
        treasure.Level = 1;
        treasure.Star = 1;
        treasure.Quality = 5;
        treasure.MaxLevel = 100;

        DigManager.Instance.Player.Inventory.Add(treasure);
        DigManager.Instance.SavePlayerData();

        EditorUtility.DisplayDialog("成功", 
            $"已添加测试宝物到背包！\n" +
            $"ID: {testTreasureID}\n" +
            $"等级: {treasure.Level}\n" +
            $"星级: {treasure.Star}\n" +
            $"品质: {treasure.Quality}", "确定");

        Debug.Log($"[TreasureUpgradeTestTool] 添加测试宝物: {testTreasureID}");
    }

    private void AddHeartEssence(int amount)
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("错误", "请在Play Mode下运行此工具！", "确定");
            return;
        }

        if (ItemSystem.ItemManager.Instance == null)
        {
            EditorUtility.DisplayDialog("错误", "ItemManager未初始化！", "确定");
            return;
        }

        // 添加下品淬心髓液 (ID: 43)
        ItemSystem.ItemManager.Instance.AddItem(43, amount);
        DigManager.Instance?.SavePlayerData();

        EditorUtility.DisplayDialog("成功", $"已添加 {amount} 个淬心髓液！", "确定");
        Debug.Log($"[TreasureUpgradeTestTool] 添加淬心髓液: {amount}个");
    }

    private void AddConcentrationDew(int amount)
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("错误", "请在Play Mode下运行此工具！", "确定");
            return;
        }

        if (ItemSystem.ItemManager.Instance == null)
        {
            EditorUtility.DisplayDialog("错误", "ItemManager未初始化！", "确定");
            return;
        }

        // 添加凝心露 (ID: 24)
        ItemSystem.ItemManager.Instance.AddItem(24, amount);
        DigManager.Instance?.SavePlayerData();

        EditorUtility.DisplayDialog("成功", $"已添加 {amount} 个凝心露！", "确定");
        Debug.Log($"[TreasureUpgradeTestTool] 添加凝心露: {amount}个");
    }

    private void AddEmeraldPearl(int amount)
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("错误", "请在Play Mode下运行此工具！", "确定");
            return;
        }

        if (ItemSystem.ItemManager.Instance == null)
        {
            EditorUtility.DisplayDialog("错误", "ItemManager未初始化！", "确定");
            return;
        }

        // 添加翠心珠 (ID: 25)
        ItemSystem.ItemManager.Instance.AddItem(25, amount);
        DigManager.Instance?.SavePlayerData();

        EditorUtility.DisplayDialog("成功", $"已添加 {amount} 个翠心珠！", "确定");
        Debug.Log($"[TreasureUpgradeTestTool] 添加翠心珠: {amount}个");
    }

    private void ShowInventoryTreasures()
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("错误", "请在Play Mode下运行此工具！", "确定");
            return;
        }

        if (DigManager.Instance == null || DigManager.Instance.Player == null)
        {
            EditorUtility.DisplayDialog("错误", "DigManager或Player未初始化！", "确定");
            return;
        }

        var inventory = DigManager.Instance.Player.Inventory;
        if (inventory == null || inventory.Count == 0)
        {
            EditorUtility.DisplayDialog("提示", "背包中没有宝物！", "确定");
            return;
        }

        string info = $"背包中的宝物 (共{inventory.Count}个):\n\n";
        foreach (var treasure in inventory)
        {
            info += $"ID: {treasure.TreasureID}\n";
            info += $"  等级: {treasure.Level}/{treasure.MaxLevel}\n";
            info += $"  星级: {treasure.Star}星\n";
            info += $"  品质: {treasure.Quality}\n";
            info += $"  价值: {treasure.GetActualValue()}\n\n";
        }

        EditorUtility.DisplayDialog("背包宝物", info, "确定");
        Debug.Log($"[TreasureUpgradeTestTool] 背包宝物列表:\n{info}");
    }
}

