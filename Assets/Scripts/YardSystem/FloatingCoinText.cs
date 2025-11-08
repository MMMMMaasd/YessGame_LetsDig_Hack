using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ItemSystem;

/// <summary>
/// 浮动金币文本特效 - 显示在NPC头顶的"+金币"弹出动画
/// </summary>
public class FloatingCoinText : MonoBehaviour
{
    [Header("动画参数")]
    [Tooltip("向上移动的距离（世界单位）")]
    [SerializeField] private float floatDistance = 1.5f;
    
    [Tooltip("动画持续时间（秒）")]
    [SerializeField] private float duration = 1.5f;
    
    [Tooltip("淡出开始时间（占总时间的比例，0-1）")]
    [SerializeField] private float fadeStartRatio = 0.5f;
    
    [Header("UI组件引用")]
    [SerializeField] private Image coinIcon;
    [SerializeField] private TextMeshProUGUI coinText;
    
    [Header("可选：Canvas Group用于淡出")]
    [SerializeField] private CanvasGroup canvasGroup;
    
    private RectTransform rectTransform;
    private Vector3 startPosition;
    private float elapsedTime = 0f;
    
    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        
        if (rectTransform == null)
        {
            Debug.LogError("[FloatingCoinText] ❌ RectTransform组件未找到！");
            return;
        }
        
        // 如果没有Canvas Group，自动添加一个
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
        
        startPosition = rectTransform.anchoredPosition;
    }
    
    private void Update()
    {
        if (rectTransform == null) return;
        
        elapsedTime += Time.deltaTime;
        float progress = Mathf.Clamp01(elapsedTime / duration);
        
        // 向上移动（使用Ease Out曲线）
        float easedProgress = 1f - Mathf.Pow(1f - progress, 3f);
        Vector3 newPosition = startPosition + Vector3.up * floatDistance * easedProgress;
        rectTransform.anchoredPosition = newPosition;
        
        // 淡出效果
        if (progress >= fadeStartRatio && canvasGroup != null)
        {
            float fadeProgress = (progress - fadeStartRatio) / (1f - fadeStartRatio);
            canvasGroup.alpha = 1f - fadeProgress;
        }
        
        // 动画结束，销毁对象
        if (progress >= 1f)
        {
            Destroy(gameObject);
        }
    }
    
    /// <summary>
    /// 设置显示的金币数量
    /// </summary>
    public void SetCoinAmount(long amount)
    {
        if (coinText != null)
        {
            coinText.text = $"+{NumberFormatter.FormatNumber(amount)}";
        }
        else
        {
            Debug.LogWarning("[FloatingCoinText] ⚠️ CoinText组件未设置！");
        }
    }
    
    /// <summary>
    /// 设置金币图标
    /// </summary>
    public void SetCoinIcon(Sprite iconSprite)
    {
        if (coinIcon != null && iconSprite != null)
        {
            coinIcon.sprite = iconSprite;
        }
    }
    
    /// <summary>
    /// 静态方法：在指定的世界坐标创建浮动金币文本
    /// </summary>
    /// <param name="prefab">FloatingCoinText预制体</param>
    /// <param name="worldPosition">世界坐标（NPC头顶位置）</param>
    /// <param name="amount">金币数量</param>
    /// <param name="canvas">目标Canvas（通常是院子场景的Canvas）</param>
    /// <returns>创建的FloatingCoinText实例</returns>
    public static FloatingCoinText Create(GameObject prefab, Vector3 worldPosition, long amount, Canvas canvas)
    {
        if (prefab == null)
        {
            Debug.LogError("[FloatingCoinText] ❌ 预制体为空！");
            return null;
        }
        
        if (canvas == null)
        {
            Debug.LogError("[FloatingCoinText] ❌ Canvas为空！");
            return null;
        }
        
        // 实例化预制体
        GameObject instance = Instantiate(prefab, canvas.transform);
        FloatingCoinText floatingText = instance.GetComponent<FloatingCoinText>();
        
        if (floatingText == null)
        {
            Debug.LogError("[FloatingCoinText] ❌ 预制体上没有FloatingCoinText组件！");
            Destroy(instance);
            return null;
        }
        
        // 🔍 调试：Canvas信息
        Debug.Log($"[FloatingCoinText] 🔍 Canvas信息: Name={canvas.name}, RenderMode={canvas.renderMode}, WorldCamera={canvas.worldCamera?.name ?? "null"}");
        
        // 将世界坐标转换为Canvas上的UI坐标
        RectTransform canvasRect = canvas.GetComponent<RectTransform>();
        Camera camera = null;
        
        // 🎯 关键修复：无论Canvas是什么模式，世界坐标转屏幕坐标都需要相机！
        // 但ScreenPointToLocalPointInRectangle的第三个参数要根据Canvas模式决定
        Camera cameraForWorldToScreen = Camera.main; // 世界坐标转屏幕坐标始终需要相机
        Camera cameraForScreenToLocal = null;        // 屏幕坐标转UI坐标根据Canvas模式决定
        
        if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            // Screen Space - Overlay：
            // - 世界→屏幕：需要相机
            // - 屏幕→UI：不需要相机（传null）
            cameraForWorldToScreen = Camera.main;
            cameraForScreenToLocal = null;
            Debug.Log($"[FloatingCoinText] 📐 Screen Space - Overlay模式，使用相机: {cameraForWorldToScreen?.name ?? "null"}");
        }
        else if (canvas.renderMode == RenderMode.ScreenSpaceCamera)
        {
            // Screen Space - Camera：两步都需要相机
            camera = canvas.worldCamera ?? Camera.main;
            cameraForWorldToScreen = camera;
            cameraForScreenToLocal = camera;
            Debug.Log($"[FloatingCoinText] 📐 Screen Space - Camera模式，使用相机: {camera?.name ?? "null"}");
        }
        else // RenderMode.WorldSpace
        {
            camera = Camera.main;
            cameraForWorldToScreen = camera;
            cameraForScreenToLocal = camera;
            Debug.Log($"[FloatingCoinText] 📐 World Space模式，使用相机: {camera?.name ?? "null"}");
        }
        
        if (cameraForWorldToScreen == null)
        {
            Debug.LogError($"[FloatingCoinText] ❌ Camera.main为null！无法进行坐标转换！");
            return null;
        }
        
        // 步骤1：世界坐标 → 屏幕坐标（始终需要相机）
        Vector2 screenPosition = RectTransformUtility.WorldToScreenPoint(cameraForWorldToScreen, worldPosition);
        Debug.Log($"[FloatingCoinText] 🔍 世界坐标 {worldPosition} → 屏幕坐标 {screenPosition} (相机: {cameraForWorldToScreen.name})");
        
        // 步骤2：屏幕坐标 → Canvas UI坐标（根据Canvas模式决定是否需要相机）
        Vector2 localPosition;
        bool success = RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect, 
            screenPosition, 
            cameraForScreenToLocal,  // Screen Space - Overlay传null，其他传相机
            out localPosition
        );
        
        if (!success)
        {
            Debug.LogError($"[FloatingCoinText] ❌ 屏幕坐标转UI坐标失败！");
        }
        
        Debug.Log($"[FloatingCoinText] 🔍 屏幕坐标 {screenPosition} → UI坐标 {localPosition}");
        Debug.Log($"[FloatingCoinText] 🔍 Canvas RectTransform: Size={canvasRect.sizeDelta}, Rect={canvasRect.rect}");
        
        // 设置位置
        RectTransform rectTransform = instance.GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = localPosition;
            floatingText.startPosition = localPosition; // 更新起始位置
        }
        
        // 设置金币数量
        floatingText.SetCoinAmount(amount);
        
        Debug.Log($"[FloatingCoinText] ✅ 创建浮动金币文本: +{amount}金币，世界坐标:{worldPosition}, UI坐标:{localPosition}");
        
        return floatingText;
    }
}

