using UnityEngine;
using UnityEditor;

/// <summary>
/// PlayerData调试工具 - 用于排查数据丢失问题
/// </summary>
public class PlayerDataDebugger : EditorWindow
{
    private string playerID = "11123erfd";
    private Vector2 scrollPosition;
    
    [MenuItem("Debug/PlayerData调试器")]
    public static void ShowWindow()
    {
        GetWindow<PlayerDataDebugger>("PlayerData调试器");
    }
    
    private void OnGUI()
    {
        GUILayout.Label("🔍 PlayerData调试工具", EditorStyles.boldLabel);
        GUILayout.Space(10);
        
        EditorGUILayout.HelpBox("这个工具帮助你排查玩家数据丢失的问题", MessageType.Info);
        GUILayout.Space(10);
        
        // PlayerID输入
        playerID = EditorGUILayout.TextField("Player ID:", playerID);
        GUILayout.Space(10);
        
        // 检查当前PlayerData
        if (GUILayout.Button("🔍 检查当前PlayerData（运行时）", GUILayout.Height(40)))
        {
            CheckCurrentPlayerData();
        }
        
        GUILayout.Space(5);
        
        // 检查PlayerPrefs
        if (GUILayout.Button("📂 检查PlayerPrefs存档", GUILayout.Height(40)))
        {
            CheckPlayerPrefs();
        }
        
        GUILayout.Space(5);
        
        // 对比运行时和存档
        if (GUILayout.Button("⚖️ 对比运行时vs存档", GUILayout.Height(40)))
        {
            CompareRuntimeAndSaved();
        }
        
        GUILayout.Space(20);
        
        EditorGUILayout.HelpBox("⚠️ 危险操作", MessageType.Warning);
        
        if (GUILayout.Button("❌ 清空PlayerPrefs（危险！）", GUILayout.Height(30)))
        {
            if (EditorUtility.DisplayDialog("确认", "确定要清空PlayerPrefs吗？这会删除所有玩家数据！", "确定", "取消"))
            {
                PlayerPrefs.DeleteAll();
                PlayerPrefs.Save();
                Debug.Log("✅ PlayerPrefs已清空");
            }
        }
    }
    
    private void CheckCurrentPlayerData()
    {
        Debug.Log("========================================");
        Debug.Log("🔍 检查当前PlayerData（运行时）");
        Debug.Log("========================================");
        
        if (!Application.isPlaying)
        {
            Debug.LogWarning("⚠️ 游戏未运行！请先运行游戏。");
            return;
        }
        
        if (DigManager.Instance == null)
        {
            Debug.LogError("❌ DigManager.Instance为null！");
            return;
        }
        
        if (DigManager.Instance.Player == null)
        {
            Debug.LogError("❌ DigManager.Instance.Player为null！");
            return;
        }
        
        var player = DigManager.Instance.Player;
        
        Debug.Log($"✅ PlayerData存在");
        Debug.Log($"  - PlayerID: {player.PlayerID}");
        Debug.Log($"  - PlayerName: {player.PlayerName}");
        Debug.Log($"  - Gold: {player.Gold}");
        Debug.Log($"  - Ingots: {player.Ingots}");
        Debug.Log($"  - TutorialCompleted: {player.TutorialCompleted}");
        Debug.Log($"  - ItemSystemInitialized: {player.ItemSystemInitialized}");
        Debug.Log($"  - PlayerItems.Count: {player.PlayerItems?.Count ?? 0}");
        Debug.Log($"  - LastDailyResetDate: {player.LastDailyResetDate}");
        
        Debug.Log("\n📊 物品列表:");
        if (player.PlayerItems != null && player.PlayerItems.Count > 0)
        {
            foreach (var kvp in player.PlayerItems)
            {
                Debug.Log($"  - 物品ID {kvp.Key}: 数量 {kvp.Value.Quantity}");
            }
        }
        else
        {
            Debug.Log("  - (无物品)");
        }
        
        Debug.Log("========================================\n");
    }
    
    private void CheckPlayerPrefs()
    {
        Debug.Log("========================================");
        Debug.Log("📂 检查PlayerPrefs存档");
        Debug.Log("========================================");
        
        string key = $"PlayerData_{playerID}";
        
        if (!PlayerPrefs.HasKey(key))
        {
            Debug.LogWarning($"⚠️ PlayerPrefs中没有找到key: {key}");
            Debug.LogWarning("这是一个新玩家，或者存档已被删除");
            return;
        }
        
        string json = PlayerPrefs.GetString(key);
        
        Debug.Log($"✅ 找到存档");
        Debug.Log($"  - Key: {key}");
        Debug.Log($"  - JSON长度: {json.Length} 字符");
        Debug.Log($"\n📄 JSON前500字符:");
        Debug.Log(json.Substring(0, Mathf.Min(500, json.Length)));
        
        // 尝试解析JSON
        try
        {
            PlayerData data = JsonUtility.FromJson<PlayerData>(json);
            data.RestoreAfterDeserialization();
            
            Debug.Log($"\n✅ JSON解析成功");
            Debug.Log($"  - PlayerID: {data.PlayerID}");
            Debug.Log($"  - PlayerName: {data.PlayerName}");
            Debug.Log($"  - Gold: {data.Gold}");
            Debug.Log($"  - Ingots: {data.Ingots}");
            Debug.Log($"  - TutorialCompleted: {data.TutorialCompleted}");
            Debug.Log($"  - ItemSystemInitialized: {data.ItemSystemInitialized}");
            Debug.Log($"  - PlayerItems.Count: {data.PlayerItems?.Count ?? 0}");
            Debug.Log($"  - LastDailyResetDate: {data.LastDailyResetDate}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"❌ JSON解析失败: {e.Message}");
        }
        
        Debug.Log("========================================\n");
    }
    
    private void CompareRuntimeAndSaved()
    {
        Debug.Log("========================================");
        Debug.Log("⚖️ 对比运行时vs存档");
        Debug.Log("========================================");
        
        if (!Application.isPlaying)
        {
            Debug.LogWarning("⚠️ 游戏未运行！请先运行游戏。");
            return;
        }
        
        // 检查运行时
        if (DigManager.Instance == null || DigManager.Instance.Player == null)
        {
            Debug.LogError("❌ 运行时PlayerData不可用！");
            return;
        }
        
        var runtimePlayer = DigManager.Instance.Player;
        
        // 检查存档
        string key = $"PlayerData_{playerID}";
        if (!PlayerPrefs.HasKey(key))
        {
            Debug.LogWarning($"⚠️ PlayerPrefs中没有找到存档");
            return;
        }
        
        string json = PlayerPrefs.GetString(key);
        PlayerData savedPlayer = JsonUtility.FromJson<PlayerData>(json);
        savedPlayer.RestoreAfterDeserialization();
        
        // 对比
        Debug.Log("\n📊 对比结果:");
        
        CompareField("PlayerID", runtimePlayer.PlayerID, savedPlayer.PlayerID);
        CompareField("Gold", runtimePlayer.Gold, savedPlayer.Gold);
        CompareField("Ingots", runtimePlayer.Ingots, savedPlayer.Ingots);
        CompareField("TutorialCompleted", runtimePlayer.TutorialCompleted, savedPlayer.TutorialCompleted);
        CompareField("ItemSystemInitialized", runtimePlayer.ItemSystemInitialized, savedPlayer.ItemSystemInitialized);
        CompareField("PlayerItems.Count", runtimePlayer.PlayerItems?.Count ?? 0, savedPlayer.PlayerItems?.Count ?? 0);
        CompareField("LastDailyResetDate", runtimePlayer.LastDailyResetDate, savedPlayer.LastDailyResetDate);
        
        Debug.Log("\n========================================\n");
    }
    
    private void CompareField<T>(string fieldName, T runtimeValue, T savedValue)
    {
        bool match = runtimeValue.Equals(savedValue);
        string icon = match ? "✅" : "❌";
        
        if (match)
        {
            Debug.Log($"  {icon} {fieldName}: {runtimeValue}");
        }
        else
        {
            Debug.LogWarning($"  {icon} {fieldName}:");
            Debug.LogWarning($"     运行时: {runtimeValue}");
            Debug.LogWarning($"     存档:   {savedValue}");
        }
    }
}

