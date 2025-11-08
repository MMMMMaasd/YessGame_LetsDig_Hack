using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 宝物赠予工具 - 快速给予玩家指定宝物
/// </summary>
public class TreasureGiveToolEditor : EditorWindow
{
    // 要赠予的宝物ID列表
    private static readonly string[] TREASURE_IDS = new string[]
    {
        // 先天宝物
        "T_FangTianHuaJi",        // 方天画戟
        "T_QingLongYanYueDao",    // 青龙偃月刀
        "T_PhoenixMirror",        // 凤御天镜
        "T_ChuanguoYuxi",         // 传国玉玺
        
        // 完美宝物
        "T_MagicBrush",           // 神笔
        
        // 新增的8个上品宝物
        "T_AzureDragonSword",     // 青霜龙剑
        "T_JadeFlute",            // 碧玉箫
        "T_JadeDragon",           // 翡翠灵龙
        "T_PurpleGourd",          // 紫金葫芦
        "T_FrostPipa",            // 霜花琵琶
        "T_XuanwuCauldron",       // 玄武鼎
        "T_JadeFan",              // 玉骨扇
        "T_PhoenixHairpin",       // 梅花金簪
    };

    private Vector2 scrollPosition;
    private bool autoSave = true;

    [MenuItem("Tools/宝物工具/赠予指定宝物 ⭐")]
    public static void ShowWindow()
    {
        TreasureGiveToolEditor window = GetWindow<TreasureGiveToolEditor>("赠予宝物工具");
        window.minSize = new Vector2(400, 600);
        window.Show();
    }

    [MenuItem("Tools/宝物工具/快速赠予所有宝物 🎁", priority = 1)]
    public static void QuickGiveAllTreasures()
    {
        if (!EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("错误", "请在游戏运行时使用此工具！", "确定");
            return;
        }

        if (EditorUtility.DisplayDialog("确认", 
            $"确定要获得 {TREASURE_IDS.Length} 个指定宝物吗？", 
            "确定", "取消"))
        {
            GiveAllTreasures();
        }
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(10);

        // 标题
        GUIStyle titleStyle = new GUIStyle(EditorStyles.boldLabel);
        titleStyle.fontSize = 16;
        titleStyle.alignment = TextAnchor.MiddleCenter;
        EditorGUILayout.LabelField("🎁 宝物赠予工具", titleStyle);

        EditorGUILayout.Space(5);

        // 说明
        EditorGUILayout.HelpBox(
            "此工具用于快速给予玩家指定的高级宝物。\n" +
            "包括：先天宝物(4个)、完美宝物(1个)、新增上品宝物(8个)。\n\n" +
            "⚠️ 注意：必须在游戏运行时使用！",
            MessageType.Info
        );

        EditorGUILayout.Space(10);

        // 状态检查
        bool isPlaying = EditorApplication.isPlaying;
        bool digManagerExists = DigManager.Instance != null;
        bool playerExists = digManagerExists && DigManager.Instance.Player != null;

        DrawStatusPanel(isPlaying, digManagerExists, playerExists);

        EditorGUILayout.Space(10);

        // 设置选项
        EditorGUILayout.LabelField("设置", EditorStyles.boldLabel);
        autoSave = EditorGUILayout.Toggle("自动保存数据", autoSave);

        EditorGUILayout.Space(10);

        // 宝物列表
        EditorGUILayout.LabelField($"将要获得的宝物 (共 {TREASURE_IDS.Length} 个)", EditorStyles.boldLabel);

        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.Height(300));

        DrawTreasureList();

        EditorGUILayout.EndScrollView();

        EditorGUILayout.Space(10);

        // 按钮区
        GUI.enabled = isPlaying && playerExists;

        if (GUILayout.Button("🎁 获得所有宝物", GUILayout.Height(40)))
        {
            if (EditorUtility.DisplayDialog("确认", 
                $"确定要获得 {TREASURE_IDS.Length} 个指定宝物吗？", 
                "确定", "取消"))
            {
                GiveAllTreasures();
            }
        }

        GUI.enabled = true;

        EditorGUILayout.Space(5);

        if (!isPlaying)
        {
            EditorGUILayout.HelpBox("⚠️ 请先运行游戏！", MessageType.Warning);
        }
        else if (!playerExists)
        {
            EditorGUILayout.HelpBox("⚠️ 玩家数据未加载！", MessageType.Warning);
        }
    }

    private void DrawStatusPanel(bool isPlaying, bool digManagerExists, bool playerExists)
    {
        EditorGUILayout.LabelField("系统状态", EditorStyles.boldLabel);

        EditorGUILayout.BeginVertical(EditorStyles.helpBox);

        DrawStatusLine("游戏运行", isPlaying);
        DrawStatusLine("DigManager", digManagerExists);
        DrawStatusLine("Player数据", playerExists);

        if (playerExists)
        {
            var player = DigManager.Instance.Player;
            EditorGUILayout.Space(3);
            EditorGUILayout.LabelField($"当前拥有宝物: {player.Inventory.Count} 个", EditorStyles.miniLabel);
        }

        EditorGUILayout.EndVertical();
    }

    private void DrawStatusLine(string label, bool status)
    {
        EditorGUILayout.BeginHorizontal();

        EditorGUILayout.LabelField(label, GUILayout.Width(120));

        GUIStyle statusStyle = new GUIStyle(EditorStyles.label);
        statusStyle.normal.textColor = status ? Color.green : Color.red;
        statusStyle.fontStyle = FontStyle.Bold;

        EditorGUILayout.LabelField(status ? "✅ 正常" : "❌ 未就绪", statusStyle);

        EditorGUILayout.EndHorizontal();
    }

    private void DrawTreasureList()
    {
        // 分类显示
        DrawTreasureCategory("🌟 先天宝物", 0, 4, new Color(1f, 0.5f, 0f));
        EditorGUILayout.Space(5);
        DrawTreasureCategory("💎 完美宝物", 4, 5, new Color(1f, 0f, 1f));
        EditorGUILayout.Space(5);
        DrawTreasureCategory("⭐ 新增上品宝物", 5, 13, new Color(0.5f, 1f, 0.5f));
    }

    private void DrawTreasureCategory(string title, int startIndex, int endIndex, Color color)
    {
        GUIStyle categoryStyle = new GUIStyle(EditorStyles.boldLabel);
        categoryStyle.normal.textColor = color;
        EditorGUILayout.LabelField(title, categoryStyle);

        for (int i = startIndex; i < endIndex && i < TREASURE_IDS.Length; i++)
        {
            string treasureID = TREASURE_IDS[i];
            string displayName = GetTreasureDisplayName(treasureID);

            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);

            EditorGUILayout.LabelField($"  {i + 1}.", GUILayout.Width(30));
            EditorGUILayout.LabelField(displayName, GUILayout.Width(120));
            EditorGUILayout.LabelField($"({treasureID})", EditorStyles.miniLabel);

            EditorGUILayout.EndHorizontal();
        }
    }

    private string GetTreasureDisplayName(string treasureID)
    {
        return treasureID switch
        {
            "T_FangTianHuaJi" => "方天画戟",
            "T_QingLongYanYueDao" => "青龙偃月刀",
            "T_PhoenixMirror" => "凤御天镜",
            "T_ChuanguoYuxi" => "传国玉玺",
            "T_MagicBrush" => "神笔",
            "T_AzureDragonSword" => "青霜龙剑",
            "T_JadeFlute" => "碧玉箫",
            "T_JadeDragon" => "翡翠灵龙",
            "T_PurpleGourd" => "紫金葫芦",
            "T_FrostPipa" => "霜花琵琶",
            "T_XuanwuCauldron" => "玄武鼎",
            "T_JadeFan" => "玉骨扇",
            "T_PhoenixHairpin" => "梅花金簪",
            _ => treasureID
        };
    }

    private static void GiveAllTreasures()
    {
        if (DigManager.Instance == null || DigManager.Instance.Player == null)
        {
            Debug.LogError("[TreasureGiveTool] ❌ 玩家数据未加载！");
            EditorUtility.DisplayDialog("错误", "玩家数据未加载！", "确定");
            return;
        }

        var player = DigManager.Instance.Player;
        int successCount = 0;
        int skipCount = 0;
        List<string> failedTreasures = new List<string>();

        Debug.Log("========================================");
        Debug.Log("[TreasureGiveTool] 🎁 开始赠予宝物...");
        Debug.Log("========================================");

        foreach (string treasureID in TREASURE_IDS)
        {
            // 检查是否已拥有
            bool alreadyOwned = player.Inventory.Any(t => t != null && t.Template != null && t.Template.Treasure_ID == treasureID);
            if (alreadyOwned)
            {
                Debug.Log($"[TreasureGiveTool] ⏩ 跳过已拥有的宝物: {treasureID}");
                skipCount++;
                continue;
            }

            // 尝试创建宝物实例
            try
            {
                TreasureInstance treasure = new TreasureInstance(treasureID);
                
                if (treasure.Template == null)
                {
                    Debug.LogError($"[TreasureGiveTool] ❌ 获取失败: {treasureID} - 找不到宝物配置");
                    failedTreasures.Add(treasureID);
                    continue;
                }
                
                // 添加到背包
                player.Inventory.Add(treasure);
                
                Debug.Log($"[TreasureGiveTool] ✅ 成功获得: {treasure.Template.treasureName} ({treasureID})");
                successCount++;
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[TreasureGiveTool] ❌ 获取失败: {treasureID} - {e.Message}");
                failedTreasures.Add(treasureID);
            }
        }

        Debug.Log("========================================");
        Debug.Log($"[TreasureGiveTool] 📊 统计:");
        Debug.Log($"  成功: {successCount} 个");
        Debug.Log($"  跳过: {skipCount} 个");
        Debug.Log($"  失败: {failedTreasures.Count} 个");
        Debug.Log("========================================");

        // 保存数据
        if (successCount > 0)
        {
            DigManager.Instance.SavePlayerData();
            Debug.Log("[TreasureGiveTool] 💾 数据已保存！");
            
            // 触发数据变更事件，通知所有UI刷新
            DigManager.Instance.NotifyPlayerDataChanged();
            Debug.Log("[TreasureGiveTool] 🔄 UI刷新事件已触发！");
        }

        // 显示结果对话框
        string message = $"赠予完成！\n\n" +
                        $"✅ 成功获得: {successCount} 个\n" +
                        $"⏩ 已拥有跳过: {skipCount} 个";

        if (failedTreasures.Count > 0)
        {
            message += $"\n❌ 失败: {failedTreasures.Count} 个\n\n失败列表:\n";
            foreach (var treasure in failedTreasures)
            {
                message += $"  • {treasure}\n";
            }
        }

        EditorUtility.DisplayDialog("赠予完成", message, "确定");
    }
}

