using UnityEngine;

public class NetWorthFormatterTest : MonoBehaviour
{
    [Header("测试设置")]
    public bool runTestOnStart = true;
    
    void Start()
    {
        if (runTestOnStart)
        {
            Invoke("TestNetWorthFormatter", 1f);
        }
    }
    
    [ContextMenu("测试身价格式化")]
    public void TestNetWorthFormatter()
    {
        Debug.Log("=== 测试身价格式化功能 ===");
        
        // 测试负数（欠债）
        TestNegativeValues();
        
        // 测试正数
        TestPositiveValues();
        
        // 测试边界值
        TestBoundaryValues();
        
        Debug.Log("=== 测试完成 ===");
    }
    
    private void TestNegativeValues()
    {
        Debug.Log("--- 测试负数（欠债）---");
        
        int[] testValues = { -1000000, -900000, -500000, -100000, -50000, -10000, -5000, -1000, -500, -100 };
        
        foreach (int value in testValues)
        {
            string formatted = NetWorthFormatter.FormatNetWorth(value);
            Debug.Log($"原始值: {value} -> 格式化: {formatted}");
        }
    }
    
    private void TestPositiveValues()
    {
        Debug.Log("--- 测试正数 ---");
        
        int[] testValues = { 100, 500, 1000, 5000, 10000, 50000, 100000, 500000, 1000000, 5000000 };
        
        foreach (int value in testValues)
        {
            string formatted = NetWorthFormatter.FormatNetWorth(value);
            Debug.Log($"原始值: {value} -> 格式化: {formatted}");
        }
    }
    
    private void TestBoundaryValues()
    {
        Debug.Log("--- 测试边界值 ---");
        
        // 测试0
        Debug.Log($"0 -> {NetWorthFormatter.FormatNetWorth(0)}");
        
        // 测试接近1万的边界值
        Debug.Log($"9999 -> {NetWorthFormatter.FormatNetWorth(9999)}");
        Debug.Log($"10000 -> {NetWorthFormatter.FormatNetWorth(10000)}");
        Debug.Log($"10001 -> {NetWorthFormatter.FormatNetWorth(10001)}");
        
        // 测试接近1万的负数边界值
        Debug.Log($"-9999 -> {NetWorthFormatter.FormatNetWorth(-9999)}");
        Debug.Log($"-10000 -> {NetWorthFormatter.FormatNetWorth(-10000)}");
        Debug.Log($"-10001 -> {NetWorthFormatter.FormatNetWorth(-10001)}");
    }
    
    [ContextMenu("测试带前缀的格式化")]
    public void TestFormatWithPrefix()
    {
        Debug.Log("=== 测试带前缀的格式化 ===");
        
        int[] testValues = { -1000000, -500000, -10000, 0, 10000, 500000, 1000000 };
        
        foreach (int value in testValues)
        {
            string formatted = NetWorthFormatter.FormatNetWorthWithPrefix(value);
            Debug.Log($"身价: {value} -> {formatted}");
        }
        
        // 测试自定义前缀
        Debug.Log($"自定义前缀测试: {NetWorthFormatter.FormatNetWorthWithPrefix(1000000, "总价值：")}");
    }
    
    [ContextMenu("测试价值格式化")]
    public void TestValueFormatting()
    {
        Debug.Log("=== 测试价值格式化 ===");
        
        int[] testValues = { 100, 500, 1000, 5000, 10000, 50000, 100000, 500000, 1000000 };
        
        foreach (int value in testValues)
        {
            string formatted = NetWorthFormatter.FormatValue(value);
            Debug.Log($"价值: {value} -> {formatted}");
        }
        
        // 测试自定义前缀
        Debug.Log($"自定义前缀测试: {NetWorthFormatter.FormatValue(1000000, "物品价值：")}");
    }
} 