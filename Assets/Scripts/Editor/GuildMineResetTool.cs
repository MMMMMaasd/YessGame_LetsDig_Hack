using UnityEngine;
using UnityEditor;
using GuildSystem;
using System.Threading.Tasks;
using System.Collections.Generic;

/// <summary>
/// 公会矿山重置工具
/// 在Unity Editor中提供手动重置所有公会矿山的功能
/// </summary>
public class GuildMineResetTool : EditorWindow
{
    [MenuItem("Tools/公会系统/重置所有公会矿山")]
    public static void ShowWindow()
    {
        GetWindow<GuildMineResetTool>("重置公会矿山");
    }
    
    private void OnGUI()
    {
        GUILayout.Label("公会矿山重置工具", EditorStyles.boldLabel);
        GUILayout.Space(10);
        
        EditorGUILayout.HelpBox(
            "📋 本地测试工具 - 仅用于开发阶段\n\n" +
            "点击下方按钮将会：\n" +
            "1. 为所有现有公会重置矿山数据\n" +
            "2. 每层(20x20)生成5-8个对象（宝物+物品，按权重随机）\n" +
            "3. 立即保存到本地数据库（PlayerPrefs）\n\n" +
            "⚠️ 此操作会覆盖现有矿山数据！\n\n" +
            "🌐 上线后：每日12点由服务器自动全局重制，无需手动操作",
            MessageType.Warning
        );
        
        GUILayout.Space(10);
        
        // 显示当前状态
        if (Application.isPlaying)
        {
            if (GuildMineManager.Instance != null && GuildMineManager.Instance.IsLoaded())
            {
                EditorGUILayout.HelpBox("✅ 系统就绪，可以执行重置", MessageType.Info);
            }
            else if (GuildMineManager.Instance != null)
            {
                EditorGUILayout.HelpBox("⏳ GuildMineManager配置加载中...", MessageType.Info);
            }
            else
            {
                EditorGUILayout.HelpBox("❌ GuildMineManager未初始化！请检查场景中是否有GuildSystemInitializer", MessageType.Error);
            }
        }
        else
        {
            EditorGUILayout.HelpBox("⚠️ 请先运行游戏（进入Play Mode）", MessageType.Warning);
        }
        
        GUILayout.Space(10);
        
        if (GUILayout.Button("🔄 重置所有公会矿山", GUILayout.Height(40)))
        {
            ResetAllGuildMines();
        }
        
        GUILayout.Space(10);
        
        if (GUILayout.Button("🗑️ 清空所有矿山数据（测试用）", GUILayout.Height(30)))
        {
            if (EditorUtility.DisplayDialog("确认清空", "确定要清空所有公会的矿山数据吗？", "确定", "取消"))
            {
                ClearAllGuildMines();
            }
        }
    }
    
    /// <summary>
    /// 重置所有公会的矿山
    /// </summary>
    private async void ResetAllGuildMines()
    {
        if (!Application.isPlaying)
        {
            EditorUtility.DisplayDialog("错误", "请在运行模式下使用此工具！", "确定");
            return;
        }
        
        Debug.Log("========== 开始重置所有公会矿山 ==========");
        
        try
        {
            // 等待GuildMineManager初始化
            int waitCount = 0;
            while (GuildMineManager.Instance == null && waitCount < 100)
            {
                await Task.Delay(100);
                waitCount++;
            }
            
            if (GuildMineManager.Instance == null)
            {
                EditorUtility.DisplayDialog(
                    "错误", 
                    "GuildMineManager未初始化！\n\n" +
                    "解决方法：\n" +
                    "1. 确保场景中有 GuildSystemInitializer 脚本\n" +
                    "2. 或者手动在Hierarchy中创建GameObject并添加GuildMineManager组件\n" +
                    "3. 等待几秒让系统初始化完成后再试",
                    "确定"
                );
                return;
            }
            
            // 等待配置加载
            waitCount = 0;
            while (!GuildMineManager.Instance.IsLoaded() && waitCount < 100)
            {
                await Task.Delay(100);
                waitCount++;
            }
            
            if (!GuildMineManager.Instance.IsLoaded())
            {
                EditorUtility.DisplayDialog("错误", "GuildMineManager配置未加载！", "确定");
                return;
            }
            
            // 获取所有公会
            var guilds = await GetAllGuilds();
            if (guilds == null || guilds.Count == 0)
            {
                EditorUtility.DisplayDialog("提示", "没有找到任何公会！", "确定");
                return;
            }
            
            Debug.Log($"[GuildMineResetTool] 找到{guilds.Count}个公会");
            
            int successCount = 0;
            foreach (var guild in guilds)
            {
                try
                {
                    // 生成新矿山
                    var newMine = GuildMineManager.Instance.GenerateNewMine(
                        guild.guildID,
                        1,  // 保留原等级或重置为1
                        0   // 重置经验
                    );
                    
                    if (newMine != null && newMine.spawnedTreasures.Count > 0)
                    {
                        // 保存到数据库
                        await GuildManager.Instance.UpdateGuildMineInfo(newMine);
                        
                        Debug.Log($"[GuildMineResetTool] ✅ {guild.guildName} 矿山已重置：" +
                                  $"宝物{newMine.spawnedTreasures.Count}个，" +
                                  $"物品{newMine.spawnedItems.Count}个");
                        successCount++;
                    }
                    else
                    {
                        Debug.LogWarning($"[GuildMineResetTool] ⚠️ {guild.guildName} 矿山生成失败（没有宝物）");
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[GuildMineResetTool] ❌ {guild.guildName} 重置失败: {e.Message}");
                }
            }
            
            Debug.Log($"========== 重置完成！成功: {successCount}/{guilds.Count} ==========");
            
            EditorUtility.DisplayDialog("完成", 
                $"成功重置 {successCount}/{guilds.Count} 个公会的矿山！\n查看Console获取详细信息。", 
                "确定");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[GuildMineResetTool] 重置失败: {e.Message}\n{e.StackTrace}");
            EditorUtility.DisplayDialog("错误", $"重置失败：{e.Message}", "确定");
        }
    }
    
    /// <summary>
    /// 清空所有公会的矿山数据
    /// </summary>
    private void ClearAllGuildMines()
    {
        // 遍历所有可能的公会ID并清除
        for (int i = 0; i < 1000; i++)
        {
            string guildID = $"guild_{i:D3}";
            string key = $"GuildMine_{guildID}";
            if (PlayerPrefs.HasKey(key))
            {
                PlayerPrefs.DeleteKey(key);
                Debug.Log($"[GuildMineResetTool] 清除公会矿山数据: {guildID}");
            }
        }
        
        PlayerPrefs.Save();
        EditorUtility.DisplayDialog("完成", "已清空所有矿山数据！", "确定");
    }
    
    /// <summary>
    /// 获取所有公会列表
    /// </summary>
    private async Task<List<GuildInfo>> GetAllGuilds()
    {
        if (GuildManager.Instance != null)
        {
            return await GuildManager.Instance.GetAllGuilds();
        }
        return new List<GuildInfo>();
    }
}

