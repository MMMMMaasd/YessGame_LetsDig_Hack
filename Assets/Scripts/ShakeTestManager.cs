using UnityEngine;

/// <summary>
/// 屏幕抖动测试管理器
/// 用于测试屏幕抖动和震动是否正常工作
/// 使用键盘快捷键进行测试，无需UI按钮
/// </summary>
public class ShakeTestManager : MonoBehaviour
{
    void Start()
    {
    }
    
    void Update()
    {
        // 键盘快捷键测试（在编辑器中使用）
        if (Input.GetKeyDown(KeyCode.S))
        {
            TestScreenShake();
        }
        
        if (Input.GetKeyDown(KeyCode.V))
        {
            TestVibration();
        }
        
        if (Input.GetKeyDown(KeyCode.B))
        {
            TestBothEffects();
        }
    }
    
    /// <summary>
    /// 测试屏幕抖动
    /// </summary>
    public void TestScreenShake()
    {
        Debug.Log("ShakeTestManager: 手动测试屏幕抖动");
        
        if (ScreenShakeManager.Instance != null)
        {
            ScreenShakeManager.Instance.TriggerTreasureFoundShake();
            Debug.Log("屏幕抖动测试已触发");
        }
        else
        {
            Debug.LogError("ScreenShakeManager实例未找到！请确保已添加到场景中");
        }
    }
    
    /// <summary>
    /// 测试手机震动
    /// </summary>
    public void TestVibration()
    {
        Debug.Log("ShakeTestManager: 手动测试手机震动");
        
        if (VibrationManager.Instance != null)
        {
            VibrationManager.Instance.VibrateTreasureFound();
            Debug.Log("手机震动测试已触发");
        }
        else
        {
            Debug.LogError("VibrationManager实例未找到！请确保已添加到场景中");
        }
    }
    
    /// <summary>
    /// 测试两种效果一起
    /// </summary>
    public void TestBothEffects()
    {
        Debug.Log("ShakeTestManager: 测试屏幕抖动和手机震动");
        TestScreenShake();
        TestVibration();
    }
}
