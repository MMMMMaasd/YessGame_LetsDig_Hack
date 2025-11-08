using UnityEngine;

/// <summary>
/// AuspiciousDayManager测试脚本
/// </summary>
public class AuspiciousDayManagerTester : MonoBehaviour
{
    [Header("测试设置")]
    public bool testOnStart = true;
    public bool showDetailedLogs = true;
    
    private void Start()
    {
        if (testOnStart)
        {
            TestAuspiciousDayManager();
        }
    }
    
    [ContextMenu("测试AuspiciousDayManager")]
    public void TestAuspiciousDayManager()
    {
        Debug.Log("========== AuspiciousDayManager测试开始 ==========");
        
        // 测试单例获取
        var manager = AuspiciousDayManager.EnsureInstance();
        
        if (manager != null)
        {
            Debug.Log("✅ AuspiciousDayManager实例获取成功");
            
            // 测试基本功能
            var todayType = manager.GetTodayType();
            var modifier = manager.GetTodayProbabilityModifier();
            
            Debug.Log($"今日类型: {todayType}");
            Debug.Log($"今日修正值: {modifier}%");
            
            if (showDetailedLogs)
            {
                // 测试配置
                var configs = manager.dayTypeConfigs;
                if (configs != null && configs.Length > 0)
                {
                    Debug.Log($"配置数量: {configs.Length}");
                    foreach (var config in configs)
                    {
                        Debug.Log($"  {config.dayType}: {config.probabilityModifier}%");
                    }
                }
                else
                {
                    Debug.LogWarning("⚠️ 配置为空或未初始化");
                }
            }
        }
        else
        {
            Debug.LogError("❌ 无法获取AuspiciousDayManager实例");
        }
        
        Debug.Log("========== AuspiciousDayManager测试结束 ==========");
    }
    
    private void Update()
    {
        // 按T键手动测试
        if (Input.GetKeyDown(KeyCode.T))
        {
            TestAuspiciousDayManager();
        }
    }
}
