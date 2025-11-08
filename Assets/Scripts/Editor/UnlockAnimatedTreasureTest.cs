using UnityEngine;
using UnityEditor;

/// <summary>
/// 临时测试工具：强制解锁方天画戟的动画表现
/// 使用方式：菜单栏 → 测试工具 → 解锁方天画戟动画
/// </summary>
public class UnlockAnimatedTreasureTest : MonoBehaviour
{
    [MenuItem("测试工具/解锁方天画戟动画 ⭐")]
    public static void UnlockFangTianHuaJiAnimation()
    {
        Debug.Log("========== 开始解锁方天画戟动画 ==========");
        
        var player = DigManager.Instance?.Player;
        if (player == null || player.Inventory == null)
        {
            Debug.LogError("❌ PlayerData或Inventory为空！");
            return;
        }
        
        // 查找方天画戟
        var fangTian = player.Inventory.Find(t => t.TreasureID == "T_FangTianHuaJi");
        
        if (fangTian == null)
        {
            Debug.LogWarning("⚠️ 未找到方天画戟，正在创建测试实例...");
            
            // 创建一个测试用的方天画戟
            fangTian = new TreasureInstance
            {
                TreasureID = "T_FangTianHuaJi",
                Level = 1,
                Quality = 40,
                Star = 0,
                IsAnimatedUnlocked = true,
                IsInInventory = true,
                IsDug = true
            };
            
            player.Inventory.Add(fangTian);
            Debug.Log("✅ 已创建测试用方天画戟");
        }
        else
        {
            // 解锁现有的方天画戟动画
            fangTian.IsAnimatedUnlocked = true;
            Debug.Log("✅ 已解锁现有方天画戟的动画");
        }
        
        Debug.Log($"[方天画戟状态]:");
        Debug.Log($"  - TreasureID: {fangTian.TreasureID}");
        Debug.Log($"  - Level: {fangTian.Level}");
        Debug.Log($"  - Quality: {fangTian.Quality}");
        Debug.Log($"  - IsAnimatedUnlocked: {fangTian.IsAnimatedUnlocked}");
        
        // 保存PlayerData
        DigManager.Instance?.SavePlayerData();
        Debug.Log("✅ PlayerData已保存");
        
        Debug.Log("========== 解锁完成！请重新加载宝物界面或战斗编队界面查看动画效果 ==========");
        
        EditorUtility.DisplayDialog("解锁成功", 
            "方天画戟动画已解锁！\n\n请重新打开宝物界面或战斗编队界面查看动画效果。\n\n查看Console日志了解详细信息。", 
            "确定");
    }
    
    [MenuItem("测试工具/🔄 强制重新加载配置")]
    public static void ForceReloadConfigs()
    {
        Debug.Log("========== 强制重新加载配置 ==========");
        
        // 强制重新加载ConfigManager
        var configManager = ConfigSystem.ConfigManager.Instance;
        if (configManager != null)
        {
            // 使用反射强制重新加载
            var loadMethod = typeof(ConfigSystem.ConfigManager).GetMethod("LoadAllConfigs", 
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            
            if (loadMethod != null)
            {
                loadMethod.Invoke(configManager, null);
                Debug.Log("✅ 配置已强制重新加载");
            }
        }
        
        EditorUtility.DisplayDialog("重新加载完成", "配置已重新加载！\n\n请再次运行'检查宝物动画配置'验证。", "确定");
        
        Debug.Log("========== 重新加载完成 ==========");
    }
    
    [MenuItem("测试工具/检查宝物动画配置 🔍")]
    public static void CheckTreasureAnimationConfig()
    {
        Debug.Log("========== 检查宝物动画配置 ==========");
        
        var config = ConfigSystem.ConfigManager.Instance?.GetTreasureConfigByName("T_FangTianHuaJi");
        
        if (config == null)
        {
            Debug.LogError("❌ 无法找到方天画戟配置！");
            Debug.LogError("请检查：");
            Debug.LogError("1. Treasure.json是否存在");
            Debug.LogError("2. Python导出是否成功");
            Debug.LogError("3. ConfigManager是否正确加载");
            Debug.LogError("4. 尝试使用'强制重新加载配置'工具");
            return;
        }
        
        Debug.Log("✅ 方天画戟配置读取成功：");
        Debug.Log($"  - ID: {config.ID}");
        Debug.Log($"  - Name: {config.Name}");
        Debug.Log($"  - DisplayName: {config.DisplayName}");
        Debug.Log($"  - IsAnimated: {config.IsAnimated}");
        Debug.Log($"  - AnimatorPath: {config.AnimatorPath ?? "null"}");
        Debug.Log($"  - IconPath: {config.IconPath}");
        
        // 🆕 额外检查：直接读取JSON文件验证
        Debug.Log("========== 直接验证JSON文件 ==========");
        string jsonPath = System.IO.Path.Combine(UnityEngine.Application.streamingAssetsPath, "Config/Treasure.json");
        if (System.IO.File.Exists(jsonPath))
        {
            string jsonContent = System.IO.File.ReadAllText(jsonPath);
            bool jsonHasIsAnimated = jsonContent.Contains("\"IsAnimated\": true");
            bool jsonHasAnimatorPath = jsonContent.Contains("\"AnimatorPath\": \"TreasureAnimators");
            
            Debug.Log($"  - JSON文件存在: ✅");
            Debug.Log($"  - JSON包含IsAnimated=true: {(jsonHasIsAnimated ? "✅" : "❌")}");
            Debug.Log($"  - JSON包含AnimatorPath: {(jsonHasAnimatorPath ? "✅" : "❌")}");
            
            if (jsonHasIsAnimated && jsonHasAnimatorPath && !config.IsAnimated)
            {
                Debug.LogError("❌❌❌ 严重问题：JSON正确但ConfigManager未读取！");
                Debug.LogError("解决方案：");
                Debug.LogError("1. 点击菜单'测试工具 → 🔄 强制重新加载配置'");
                Debug.LogError("2. 重启Unity编辑器");
            }
        }
        else
        {
            Debug.LogError($"❌ JSON文件不存在: {jsonPath}");
        }
        
        if (config.IsAnimated)
        {
            Debug.Log("✅ 配置正确：方天画戟被标记为动态宝物");
            
            if (!string.IsNullOrEmpty(config.AnimatorPath))
            {
                Debug.Log($"✅ AnimatorPath已配置: {config.AnimatorPath}");
            }
            else
            {
                Debug.LogError("❌ AnimatorPath为空！");
            }
        }
        else
        {
            Debug.LogWarning("⚠️⚠️⚠️ 配置异常：方天画戟未被标记为动态宝物");
            Debug.LogWarning("请尝试：");
            Debug.LogWarning("1. 点击菜单'测试工具 → 🔄 强制重新加载配置'");
            Debug.LogWarning("2. 如果仍然失败，重启Unity编辑器");
        }
        
        Debug.Log("========== 检查完成 ==========");
        
        string message = config.IsAnimated && !string.IsNullOrEmpty(config.AnimatorPath)
            ? $"✅ 配置正确！\n\nIsAnimated: {config.IsAnimated}\nAnimatorPath: {config.AnimatorPath}"
            : $"❌ 配置异常！\n\nIsAnimated: {config.IsAnimated}\nAnimatorPath: {config.AnimatorPath ?? "null"}\n\n请点击'🔄 强制重新加载配置'\n或重启Unity编辑器";
        
        EditorUtility.DisplayDialog("配置检查完成", message, "确定");
    }
    
    [MenuItem("测试工具/列出所有动态宝物 📋")]
    public static void ListAllAnimatedTreasures()
    {
        Debug.Log("========== 所有动态宝物列表 ==========");
        
        var configManager = ConfigSystem.ConfigManager.Instance;
        if (configManager == null)
        {
            Debug.LogError("❌ ConfigManager未初始化！");
            return;
        }
        
        int animatedCount = 0;
        
        // 遍历所有宝物配置（正确的字段名是 _treasureConfigs，Key是int）
        var treasureConfigs = configManager.GetType()
            .GetField("_treasureConfigs", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)?
            .GetValue(configManager) as System.Collections.Generic.Dictionary<int, ConfigSystem.TreasureConfig>;
        
        if (treasureConfigs != null)
        {
            Debug.Log($"[ListAllAnimatedTreasures] 共有 {treasureConfigs.Count} 个宝物配置");
            
            foreach (var kvp in treasureConfigs)
            {
                var config = kvp.Value;
                
                // Debug每个宝物的IsAnimated状态（前3个）
                if (animatedCount == 0 && kvp.Key <= 1003)
                {
                    Debug.Log($"[Debug] {config.DisplayName}: IsAnimated={config.IsAnimated}, AnimatorPath={config.AnimatorPath ?? "null"}");
                }
                
                if (config.IsAnimated)
                {
                    animatedCount++;
                    Debug.Log($"✅ {animatedCount}. {config.DisplayName} ({config.Name})");
                    Debug.Log($"   - ID: {config.ID}");
                    Debug.Log($"   - AnimatorPath: {config.AnimatorPath}");
                }
            }
        }
        else
        {
            Debug.LogError("❌ 无法通过反射获取_treasureConfigs字段！");
        }
        
        if (animatedCount == 0)
        {
            Debug.LogWarning("⚠️ 未找到任何动态宝物配置");
        }
        else
        {
            Debug.Log($"========== 共找到 {animatedCount} 个动态宝物 ==========");
        }
        
        EditorUtility.DisplayDialog("动态宝物列表", 
            animatedCount > 0 
                ? $"找到 {animatedCount} 个动态宝物\n\n查看Console了解详情" 
                : "未找到任何动态宝物\n\n请检查Treasure.csv配置", 
            "确定");
    }
}

