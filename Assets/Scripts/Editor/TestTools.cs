using UnityEngine;
using UnityEditor;

/// <summary>
/// 测试工具 - 提供各种快捷测试功能
/// </summary>
public class TestTools : EditorWindow
{
    [MenuItem("Tools/测试工具/打开测试面板")]
    static void OpenTestPanel()
    {
        TestTools window = (TestTools)EditorWindow.GetWindow(typeof(TestTools));
        window.titleContent = new GUIContent("测试工具");
        window.Show();
    }

    private Vector2 scrollPosition;
    private int itemIDToAdd = 60; // 太初宝核
    private int itemQuantity = 1000;

    void OnGUI()
    {
        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);

        GUILayout.Label("物品测试", EditorStyles.boldLabel);
        EditorGUILayout.Space();

        // 添加物品
        EditorGUILayout.BeginVertical("box");
        GUILayout.Label("添加物品到玩家背包", EditorStyles.boldLabel);
        
        itemIDToAdd = EditorGUILayout.IntField("物品ID", itemIDToAdd);
        itemQuantity = EditorGUILayout.IntField("数量", itemQuantity);
        
        EditorGUILayout.HelpBox($"当前设置：添加 {itemQuantity} 个 ID={itemIDToAdd} 的物品", MessageType.Info);
        
        if (GUILayout.Button($"添加 {itemQuantity} 个物品", GUILayout.Height(30)))
        {
            AddItemToPlayer(itemIDToAdd, itemQuantity);
        }
        
        EditorGUILayout.Space();
        
        // 快捷按钮
        GUILayout.Label("快捷测试", EditorStyles.boldLabel);
        
        if (GUILayout.Button("添加 1000个 太初宝核 (ID:60)", GUILayout.Height(25)))
        {
            AddItemToPlayer(60, 1000);
        }
        
        if (GUILayout.Button("添加 100个 太初宝核 (ID:60)", GUILayout.Height(25)))
        {
            AddItemToPlayer(60, 100);
        }
        
        if (GUILayout.Button("添加 10个 太初宝核 (ID:60)", GUILayout.Height(25)))
        {
            AddItemToPlayer(60, 10);
        }
        
        EditorGUILayout.EndVertical();
        
        EditorGUILayout.Space();
        
        // 金币测试
        EditorGUILayout.BeginVertical("box");
        GUILayout.Label("金币测试", EditorStyles.boldLabel);
        
        if (GUILayout.Button("添加 1,000,000 金币", GUILayout.Height(25)))
        {
            AddGoldToPlayer(1000000);
        }
        
        if (GUILayout.Button("添加 10,000,000 金币", GUILayout.Height(25)))
        {
            AddGoldToPlayer(10000000);
        }
        
        EditorGUILayout.EndVertical();
        
        EditorGUILayout.Space();
        
        // 说明
        EditorGUILayout.HelpBox(
            "使用说明：\n" +
            "1. 确保游戏正在运行（Play模式）\n" +
            "2. 点击对应按钮添加物品/金币\n" +
            "3. 物品会立即添加到玩家背包",
            MessageType.Info
        );

        EditorGUILayout.EndScrollView();
    }

    private void AddItemToPlayer(int itemID, int quantity)
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("错误", "请在Play模式下使用此功能", "确定");
            return;
        }

        if (ItemSystem.ItemManager.Instance == null)
        {
            EditorUtility.DisplayDialog("错误", "ItemManager未初始化", "确定");
            return;
        }

        ItemSystem.ItemManager.Instance.AddItem(itemID, quantity);
        
        Debug.Log($"[TestTools] ✅ 成功添加物品: ID={itemID}, 数量={quantity}");
        EditorUtility.DisplayDialog("成功", $"成功添加 {quantity} 个物品（ID: {itemID}）", "确定");
    }

    private void AddGoldToPlayer(int amount)
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("错误", "请在Play模式下使用此功能", "确定");
            return;
        }

        if (DigManager.Instance == null || DigManager.Instance.Player == null)
        {
            EditorUtility.DisplayDialog("错误", "DigManager或Player未初始化", "确定");
            return;
        }

        DigManager.Instance.Player.Gold += amount;
        DigManager.Instance.SavePlayerData();
        
        Debug.Log($"[TestTools] ✅ 成功添加金币: {amount:N0}");
        EditorUtility.DisplayDialog("成功", $"成功添加 {amount:N0} 金币", "确定");
    }
}

