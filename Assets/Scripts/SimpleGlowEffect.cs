using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 简单的UI闪光效果组件
/// 可以附加到Image组件上创建闪光动画
/// </summary>
[RequireComponent(typeof(Image))]
public class SimpleGlowEffect : MonoBehaviour
{
    [Header("闪光效果配置")]
    [SerializeField] private bool autoStart = true; // 自动开始闪光
    [SerializeField] private float glowSpeed = 2f; // 闪光速度
    [SerializeField] private float minAlpha = 0.3f; // 最小透明度
    [SerializeField] private float maxAlpha = 1f; // 最大透明度
    [SerializeField] private AnimationCurve glowCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f); // 闪光曲线
    
    private Image glowImage;
    private Color baseColor;
    private float time;
    private bool isGlowing = false;
    
    void Start()
    {
        glowImage = GetComponent<Image>();
        baseColor = glowImage.color;
        
        if (autoStart)
        {
            StartGlow();
        }
    }
    
    void Update()
    {
        if (isGlowing && glowImage != null)
        {
            time += Time.deltaTime * glowSpeed;
            
            // 使用动画曲线计算闪光强度
            float curveValue = glowCurve.Evaluate(Mathf.PingPong(time, 1f));
            float alpha = Mathf.Lerp(minAlpha, maxAlpha, curveValue);
            
            // 应用透明度到颜色
            Color newColor = baseColor;
            newColor.a = alpha;
            glowImage.color = newColor;
        }
    }
    
    /// <summary>
    /// 开始闪光效果
    /// </summary>
    public void StartGlow()
    {
        isGlowing = true;
        time = 0f;
    }
    
    /// <summary>
    /// 停止闪光效果
    /// </summary>
    public void StopGlow()
    {
        isGlowing = false;
        if (glowImage != null)
        {
            glowImage.color = baseColor;
        }
    }
    
    /// <summary>
    /// 设置闪光颜色
    /// </summary>
    /// <param name="color">新的闪光颜色</param>
    public void SetGlowColor(Color color)
    {
        baseColor = color;
        if (glowImage != null && !isGlowing)
        {
            glowImage.color = baseColor;
        }
    }
    
    /// <summary>
    /// 设置闪光参数
    /// </summary>
    /// <param name="speed">闪光速度</param>
    /// <param name="minAlpha">最小透明度</param>
    /// <param name="maxAlpha">最大透明度</param>
    public void SetGlowParameters(float speed, float minAlpha, float maxAlpha)
    {
        this.glowSpeed = speed;
        this.minAlpha = minAlpha;
        this.maxAlpha = maxAlpha;
    }
    
    private void OnDestroy()
    {
        StopGlow();
    }
}
