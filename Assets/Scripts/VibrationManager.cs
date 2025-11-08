using UnityEngine;

/// <summary>
/// 手机震动管理器
/// 支持不同强度和时长的震动效果
/// </summary>
public class VibrationManager : MonoBehaviour
{
    public static VibrationManager Instance { get; private set; }
    
    [Header("震动设置")]
    public bool vibrationEnabled = true; // 是否启用震动
    
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    /// <summary>
    /// 轻微震动（短促）
    /// </summary>
    public void VibrateLight()
    {
        if (!vibrationEnabled) return;
        
        #if UNITY_ANDROID && !UNITY_EDITOR
        // Android平台使用系统震动
        Handheld.Vibrate();
        Debug.Log("VibrationManager: 轻微震动");
        #elif UNITY_IOS && !UNITY_EDITOR
        // iOS平台使用系统震动
        Handheld.Vibrate();
        Debug.Log("VibrationManager: 轻微震动");
        #else
        Debug.Log("VibrationManager: 轻微震动 (编辑器模式)");
        #endif
    }
    
    /// <summary>
    /// 中等震动
    /// </summary>
    public void VibrateMedium()
    {
        if (!vibrationEnabled) return;
        
        #if UNITY_ANDROID && !UNITY_EDITOR
        // Android平台可以使用更复杂的震动模式
        AndroidVibrate(200); // 200毫秒
        Debug.Log("VibrationManager: 中等震动");
        #elif UNITY_IOS && !UNITY_EDITOR
        // iOS平台使用系统震动
        Handheld.Vibrate();
        Debug.Log("VibrationManager: 中等震动");
        #else
        Debug.Log("VibrationManager: 中等震动 (编辑器模式)");
        #endif
    }
    
    /// <summary>
    /// 强烈震动
    /// </summary>
    public void VibrateStrong()
    {
        if (!vibrationEnabled) return;
        
        #if UNITY_ANDROID && !UNITY_EDITOR
        // Android平台使用长时间震动
        AndroidVibrate(400); // 400毫秒
        Debug.Log("VibrationManager: 强烈震动");
        #elif UNITY_IOS && !UNITY_EDITOR
        // iOS平台使用系统震动
        Handheld.Vibrate();
        Debug.Log("VibrationManager: 强烈震动");
        #else
        Debug.Log("VibrationManager: 强烈震动 (编辑器模式)");
        #endif
    }
    
    /// <summary>
    /// 宝物发现专用震动效果
    /// </summary>
    public void VibrateTreasureFound()
    {
        if (!vibrationEnabled) return;
        
        // 宝物发现使用中等强度震动
        VibrateMedium();
        Debug.Log("VibrationManager: 宝物发现震动");
    }
    
    /// <summary>
    /// 设置震动开关
    /// </summary>
    /// <param name="enabled">是否启用震动</param>
    public void SetVibrationEnabled(bool enabled)
    {
        vibrationEnabled = enabled;
        Debug.Log($"VibrationManager: 震动设置为 {(enabled ? "开启" : "关闭")}");
    }
    
    #if UNITY_ANDROID && !UNITY_EDITOR
    /// <summary>
    /// Android平台自定义震动时长
    /// </summary>
    /// <param name="milliseconds">震动时长（毫秒）</param>
    private void AndroidVibrate(long milliseconds)
    {
        using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        {
            using (AndroidJavaObject currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                using (AndroidJavaObject vibrator = currentActivity.Call<AndroidJavaObject>("getSystemService", "vibrator"))
                {
                    vibrator.Call("vibrate", milliseconds);
                }
            }
        }
    }
    #endif
}
