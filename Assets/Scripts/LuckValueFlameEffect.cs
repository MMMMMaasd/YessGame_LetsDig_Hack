using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// 幸运值火焰特效管理器
/// </summary>
public class LuckValueFlameEffect : MonoBehaviour
{
    [Header("火焰特效组件")]
    [Tooltip("火焰特效Image组件")]
    public Image flameImage;
    
    [Header("旋转动画配置")]
    [Tooltip("火焰旋转速度（度/秒）")]
    [Range(10f, 180f)]
    public float baseRotationSpeed = 60f;
    
    [Tooltip("旋转摆动幅度（度）")]
    [Range(0f, 20f)]
    public float rotationWobbleAmount = 10f;
    
    // 当前火焰配置
    private LuckValueManager.LuckBonusConfig currentFlameConfig;
    
    // 动画状态
    private bool isAnimating = false;
    private Vector3 originalScale;
    private Color originalColor;
    
    // 动画协程
    private Coroutine flameAnimationCoroutine;
    
    // 连续旋转状态（保持旋转的连续性）
    private float continuousRotationAngle = 0f; // 当前累积的旋转角度
    private bool hasEverStarted = false; // 是否曾经启动过动画
    private float currentSpeed = 1f; // 当前旋转速度（用于平滑过渡）
    private float targetSpeed = 1f; // 目标旋转速度
    
    // 全局时间追踪（确保绝对连续性）
    private static float globalRotationTime = 0f; // 全局旋转时间，永不重置
    private static bool isGlobalTimeInitialized = false;
    
    /// <summary>
    /// 重置全局旋转时间（仅在幸运值清零时调用）
    /// </summary>
    public static void ResetGlobalRotationTime()
    {
        globalRotationTime = 0f;
        isGlobalTimeInitialized = false;
        Debug.Log("[LuckValueFlameEffect] 全局旋转时间已重置");
    }
    
    private void Awake()
    {
        // 自动获取Image组件
        if (flameImage == null)
        {
            flameImage = GetComponent<Image>();
        }
        
        if (flameImage != null)
        {
            originalScale = flameImage.transform.localScale;
            originalColor = flameImage.color;
            
            // 初始状态隐藏flameImage，但保持FlameEffect GameObject激活
            flameImage.gameObject.SetActive(false);
        }
        
        // 确保FlameEffect GameObject本身是激活的，这样才能响应事件和启动协程
        if (!gameObject.activeInHierarchy)
        {
            // 激活火焰特效GameObject
            gameObject.SetActive(true);
        }
    }
    
    private void Start()
    {
        // 注册幸运值变化事件
        if (DigManager.Instance != null)
        {
            DigManager.OnPlayerDataChanged += OnLuckValueChanged;
        }
        
        // 初始化火焰状态
        UpdateFlameEffect();
    }
    
    private void OnDestroy()
    {
        // 取消注册事件
        if (DigManager.Instance != null)
        {
            DigManager.OnPlayerDataChanged -= OnLuckValueChanged;
        }
        
        // 停止动画协程
        if (flameAnimationCoroutine != null)
        {
            StopCoroutine(flameAnimationCoroutine);
        }
    }
    
    /// <summary>
    /// 幸运值变化时的回调
    /// </summary>
    private void OnLuckValueChanged()
    {
        UpdateFlameEffect();
    }
    
    /// <summary>
    /// 更新火焰特效
    /// </summary>
    public void UpdateFlameEffect()
    {
        if (flameImage == null)
        {
            Debug.LogError("[LuckValueFlameEffect] flameImage为空！请在Inspector中设置火焰图片组件");
            return;
        }
        
        if (LuckValueManager.Instance == null)
        {
            Debug.LogError("[LuckValueFlameEffect] LuckValueManager.Instance为空！");
            return;
        }
        
        // 获取当前幸运值
        int currentLuck = DigManager.Instance?.Player?.CurrentLuckValue ?? 0;
        // Debug.Log($"[LuckValueFlameEffect] 当前幸运值: {currentLuck}");
        
        // 如果幸运值为0，立即隐藏火焰
        if (currentLuck <= 0)
        {
            // 幸运值为0，隐藏火焰特效
            StopFlameAnimation();
            flameImage.gameObject.SetActive(false);
            currentFlameConfig = null;
            return;
        }
        
        // 获取当前火焰配置
        var flameConfig = LuckValueManager.Instance.GetCurrentFlameConfig();
        
        if (flameConfig == null)
        {
            // 没有达到阈值，隐藏火焰
            // Debug.Log($"[LuckValueFlameEffect] 幸运值{currentLuck}未达到任何启用火焰的阈值，隐藏火焰");
            StopFlameAnimation();
            flameImage.gameObject.SetActive(false);
            currentFlameConfig = null;
        }
        else
        {
            // 达到阈值，显示并配置火焰
            // Debug.Log($"[LuckValueFlameEffect] 幸运值{currentLuck}达到阈值{flameConfig.threshold}，显示火焰特效");
            currentFlameConfig = flameConfig;
            
            // 首先确保FlameEffect GameObject本身是激活的
            if (!gameObject.activeInHierarchy)
            {
                Debug.Log("[LuckValueFlameEffect] 激活FlameEffect GameObject");
                gameObject.SetActive(true);
            }
            
            // 然后激活火焰Image
            flameImage.gameObject.SetActive(true);
            
            // 确保Image有sprite，如果没有就创建一个临时的
            EnsureFlameSprite();
            
            // 应用火焰配置
            ApplyFlameConfig(flameConfig);
            
            // 开始火焰动画
            StartFlameAnimation();
        }
    }
    
    /// <summary>
    /// 确保火焰有可见的Sprite
    /// </summary>
    private void EnsureFlameSprite()
    {
        if (flameImage == null) return;
        
        // 如果没有sprite，创建一个临时的圆形sprite用于测试
        if (flameImage.sprite == null)
        {
            Debug.LogWarning("[LuckValueFlameEffect] 没有设置火焰Sprite，创建临时测试图片");
            
            // 创建一个简单的圆形纹理作为临时火焰
            Texture2D tempTexture = CreateCircleTexture(128, 128);
            Sprite tempSprite = Sprite.Create(tempTexture, new Rect(0, 0, 128, 128), Vector2.one * 0.5f);
            flameImage.sprite = tempSprite;
        }
    }
    
    /// <summary>
    /// 创建圆形纹理（临时测试用）
    /// </summary>
    private Texture2D CreateCircleTexture(int width, int height)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[width * height];
        
        Vector2 center = new Vector2(width * 0.5f, height * 0.5f);
        float radius = Mathf.Min(width, height) * 0.4f;
        
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                Vector2 pos = new Vector2(x, y);
                float distance = Vector2.Distance(pos, center);
                
                if (distance <= radius)
                {
                    // 内圈透明，外圈有颜色，模拟火焰环
                    float alpha = distance > radius * 0.7f ? 1f : 0f;
                    pixels[y * width + x] = new Color(1f, 1f, 1f, alpha);
                }
                else
                {
                    pixels[y * width + x] = Color.clear;
                }
            }
        }
        
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }
    
    /// <summary>
    /// 应用火焰配置
    /// </summary>
    /// <param name="config">火焰配置</param>
    private void ApplyFlameConfig(LuckValueManager.LuckBonusConfig config)
    {
        if (flameImage == null) return;
        
        // 确保颜色的透明度不会太低
        Color flameColor = config.flameColor;
        if (flameColor.a < 0.5f)
        {
            flameColor.a = 0.8f; // 确保至少有80%透明度
            // Debug.Log($"[LuckValueFlameEffect] 调整火焰透明度从 {config.flameColor.a} 到 {flameColor.a}");
        }
        
        // 应用颜色
        flameImage.color = flameColor;
        
        // 应用缩放
        Vector3 newScale = originalScale * config.flameScale;
        flameImage.transform.localScale = newScale;
        
        // Debug.Log($"[LuckValueFlameEffect] 应用火焰配置 - 阈值:{config.threshold}, 火焰开关:{config.enableFlameEffect}");
        // Debug.Log($"[LuckValueFlameEffect] - 最终颜色:{flameColor}, 强度:{config.flameIntensity}, 缩放:{config.flameScale}, 速度:{config.flameSpeed}");
        // Debug.Log($"[LuckValueFlameEffect] - GameObject激活状态:{flameImage.gameObject.activeInHierarchy}, Image启用状态:{flameImage.enabled}");
        // Debug.Log($"[LuckValueFlameEffect] - Sprite存在:{flameImage.sprite != null}, 当前缩放:{flameImage.transform.localScale}");
    }
    
    /// <summary>
    /// 开始火焰动画（支持连续旋转）
    /// </summary>
    private void StartFlameAnimation()
    {
        if (currentFlameConfig == null) return;
        
        // 确保GameObject是激活状态才能启动协程
        if (!gameObject.activeInHierarchy)
        {
            Debug.LogWarning("[LuckValueFlameEffect] GameObject未激活，无法启动火焰动画");
            return;
        }
        
        // 如果已经在动画中，只需要更新配置即可（速度会平滑变化）
        if (isAnimating)
        {
            // Debug.Log($"[LuckValueFlameEffect] 火焰动画已在运行，平滑切换到新配置 - 阈值:{currentFlameConfig.threshold}");
            // 不需要重新启动协程，当前协程会读取新的currentFlameConfig
            return;
        }
        
        // 如果是第一次启动，记录当前旋转角度
        if (flameImage != null && !hasEverStarted)
        {
            continuousRotationAngle = flameImage.transform.eulerAngles.z;
        }
        
        isAnimating = true;
        hasEverStarted = true;
        
        // 停止之前的动画协程（如果有的话）
        if (flameAnimationCoroutine != null)
        {
            StopCoroutine(flameAnimationCoroutine);
        }
        
        // 开始新的动画协程
        flameAnimationCoroutine = StartCoroutine(FlameAnimationCoroutine());
    }
    
    /// <summary>
    /// 停止火焰动画（全局时间继续运行，确保下次启动连续）
    /// </summary>
    private void StopFlameAnimation()
    {
        isAnimating = false;
        
        if (flameAnimationCoroutine != null)
        {
            StopCoroutine(flameAnimationCoroutine);
            flameAnimationCoroutine = null;
        }
        
        // 重置缩放，但不重置旋转（全局时间会保证连续性）
        if (flameImage != null)
        {
            flameImage.transform.localScale = originalScale;
            // Debug.Log($"[LuckValueFlameEffect] 停止动画，全局时间继续: {globalRotationTime:F1}秒");
        }
    }
    
    /// <summary>
    /// 火焰动画协程 - 绝对连续旋转（基于全局时间）
    /// </summary>
    private IEnumerator FlameAnimationCoroutine()
    {
        if (flameImage == null || currentFlameConfig == null) 
        {
            Debug.LogError("[LuckValueFlameEffect] 火焰动画协程启动失败 - 组件或配置为空");
            yield break;
        }
        
        // 初始化全局时间
        if (!isGlobalTimeInitialized)
        {
            globalRotationTime = Time.time;
            isGlobalTimeInitialized = true;
            Debug.Log("[LuckValueFlameEffect] 初始化全局旋转时间");
        }
        
        // Debug.Log($"[LuckValueFlameEffect] 开始绝对连续旋转动画 - 配置阈值:{currentFlameConfig.threshold}");
        
        Vector3 fixedScale = originalScale * currentFlameConfig.flameScale;
        Color fixedColor = currentFlameConfig.flameColor;
        
        // 确保透明度足够可见
        if (fixedColor.a < 0.5f) fixedColor.a = 0.8f;
        
        // 设置固定大小和颜色
        flameImage.transform.localScale = fixedScale;
        flameImage.color = fixedColor;
        
        // 初始化速度
        targetSpeed = currentFlameConfig.flameSpeed;
        if (!hasEverStarted)
        {
            currentSpeed = targetSpeed;
            hasEverStarted = true;
        }
        
        while (isAnimating)
        {
            float deltaTime = Time.deltaTime;
            
            // 更新全局时间（永不重置）
            globalRotationTime += deltaTime;
            
            // 平滑过渡速度
            targetSpeed = currentFlameConfig.flameSpeed;
            currentSpeed = Mathf.Lerp(currentSpeed, targetSpeed, deltaTime * 2f); // 2秒内过渡
            
            // 基于全局时间的绝对连续旋转（无任何跳跃）
            float baseRotation = globalRotationTime * baseRotationSpeed * currentSpeed;
            
            // 丝滑的摆动效果（基于全局时间）
            float wobble1 = Mathf.Sin(globalRotationTime * 1.2f) * rotationWobbleAmount * currentFlameConfig.flameIntensity;
            float wobble2 = Mathf.Sin(globalRotationTime * 2.1f) * (rotationWobbleAmount * 0.3f) * currentFlameConfig.flameIntensity;
            
            // 最终角度 = 基础旋转 + 摆动
            float finalRotation = baseRotation + wobble1 + wobble2;
            
            // 应用旋转（无需手动管理角度范围，Unity会自动处理）
            flameImage.transform.rotation = Quaternion.Euler(0, 0, finalRotation);
            
            yield return null;
        }
        
        // Debug.Log($"[LuckValueFlameEffect] 绝对连续旋转动画结束 - 全局时间:{globalRotationTime:F1}秒");
    }
    
    /// <summary>
    /// 播放火焰激活特效
    /// </summary>
    public void PlayFlameActivationEffect()
    {
        if (flameImage == null) return;
        
        // 确保GameObject是激活状态才能启动协程
        if (!gameObject.activeInHierarchy)
        {
            Debug.LogWarning("[LuckValueFlameEffect] GameObject未激活，无法播放火焰激活特效");
            return;
        }
        
        StartCoroutine(FlameActivationEffectCoroutine());
    }
    
    /// <summary>
    /// 火焰激活特效协程
    /// </summary>
    private IEnumerator FlameActivationEffectCoroutine()
    {
        if (flameImage == null) yield break;
        
        // 从小到大的缩放动画
        Vector3 targetScale = flameImage.transform.localScale;
        Vector3 startScale = targetScale * 0.3f;
        
        flameImage.transform.localScale = startScale;
        
        float duration = 0.5f;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            
            // 使用缓出曲线
            float easedT = 1f - Mathf.Pow(1f - t, 3f);
            
            flameImage.transform.localScale = Vector3.Lerp(startScale, targetScale, easedT);
            
            yield return null;
        }
        
        flameImage.transform.localScale = targetScale;
    }
    
    /// <summary>
    /// 手动测试火焰特效（调试用）
    /// </summary>
    [ContextMenu("测试火焰特效")]
    public void TestFlameEffect()
    {
        Debug.Log("[LuckValueFlameEffect] 开始手动测试火焰特效");
        
        if (flameImage == null)
        {
            Debug.LogError("[LuckValueFlameEffect] flameImage为空，无法测试");
            return;
        }
        
        if (LuckValueManager.Instance != null)
        {
            // 模拟达到第一个阈值
            if (DigManager.Instance?.Player != null)
            {
                DigManager.Instance.Player.CurrentLuckValue = 5;
                Debug.Log("[LuckValueFlameEffect] 设置幸运值为5进行测试");
                UpdateFlameEffect();
                PlayFlameActivationEffect();
            }
            else
            {
                Debug.LogError("[LuckValueFlameEffect] DigManager或Player为空");
            }
        }
        else
        {
            Debug.LogError("[LuckValueFlameEffect] LuckValueManager.Instance为空");
        }
    }
    
    /// <summary>
    /// 强制显示火焰（调试用）
    /// </summary>
    [ContextMenu("强制显示火焰")]
    public void ForceShowFlame()
    {
        Debug.Log("[LuckValueFlameEffect] 强制显示火焰进行测试");
        
        if (flameImage == null)
        {
            Debug.LogError("[LuckValueFlameEffect] flameImage为空，无法强制显示");
            return;
        }
        
        // 首先确保FlameEffect GameObject本身是激活的
        if (!gameObject.activeInHierarchy)
        {
            gameObject.SetActive(true);
            Debug.Log("[LuckValueFlameEffect] 强制激活FlameEffect GameObject");
        }
        
        // 强制激活并设置可见
        flameImage.gameObject.SetActive(true);
        
        // 确保有sprite
        EnsureFlameSprite();
        
        // 设置明显的颜色和大小
        flameImage.color = Color.red;
        flameImage.transform.localScale = Vector3.one * 2f; // 放大2倍便于观察
        
        // 创建临时配置进行测试
        var testConfig = new LuckValueManager.LuckBonusConfig
        {
            threshold = 999,
            enableFlameEffect = true,
            flameColor = Color.red,
            flameIntensity = 1.5f,
            flameScale = 2.0f,
            flameSpeed = 2.0f
        };
        
        currentFlameConfig = testConfig;
        
        // 开始动画
        StartFlameAnimation();
        
        // Debug.Log($"[LuckValueFlameEffect] 强制显示完成 - 颜色:{flameImage.color}, 缩放:{flameImage.transform.localScale}, 激活:{flameImage.gameObject.activeInHierarchy}");
    }
}
