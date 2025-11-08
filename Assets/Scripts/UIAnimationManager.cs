using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public static class UIAnimationManager
{
    /// <summary>
    /// 放大弹出动画（用于弹窗）
    /// </summary>
    /// <param name="target">目标UI对象</param>
    /// <param name="duration">动画持续时间</param>
    /// <param name="scaleFrom">起始缩放（通常为0）</param>
    /// <param name="scaleTo">目标缩放（通常为1）</param>
    /// <param name="onComplete">动画完成回调</param>
    public static void PopupScaleIn(GameObject target, float duration = 0.3f, float scaleFrom = 0f, float scaleTo = 1f, System.Action onComplete = null)
    {
        if (target == null) return;
        
        MonoBehaviour mono = target.GetComponent<MonoBehaviour>();
        if (mono == null)
        {
            // 如果没有MonoBehaviour，添加一个临时的
            mono = target.AddComponent<UIAnimationHelper>();
        }
        
        mono.StartCoroutine(ScaleInCoroutine(target, duration, scaleFrom, scaleTo, onComplete));
    }
    
    /// <summary>
    /// 缩小消失动画（用于弹窗关闭）
    /// </summary>
    /// <param name="target">目标UI对象</param>
    /// <param name="duration">动画持续时间</param>
    /// <param name="scaleTo">目标缩放（通常为0）</param>
    /// <param name="onComplete">动画完成回调</param>
    public static void PopupScaleOut(GameObject target, float duration = 0.2f, float scaleTo = 0f, System.Action onComplete = null)
    {
        if (target == null) return;
        
        MonoBehaviour mono = target.GetComponent<MonoBehaviour>();
        if (mono == null)
        {
            mono = target.AddComponent<UIAnimationHelper>();
        }
        
        mono.StartCoroutine(ScaleOutCoroutine(target, duration, scaleTo, onComplete));
    }
    
    /// <summary>
    /// 从下往上移动动画（用于面板）
    /// </summary>
    /// <param name="target">目标UI对象</param>
    /// <param name="duration">动画持续时间</param>
    /// <param name="offsetY">Y轴偏移量（负值表示从下方移入）</param>
    /// <param name="onComplete">动画完成回调</param>
    public static void SlideUp(GameObject target, float duration = 0.4f, float offsetY = -500f, System.Action onComplete = null)
    {
        if (target == null) return;
        
        MonoBehaviour mono = target.GetComponent<MonoBehaviour>();
        if (mono == null)
        {
            mono = target.AddComponent<UIAnimationHelper>();
        }
        
        mono.StartCoroutine(SlideUpCoroutine(target, duration, offsetY, onComplete));
    }
    
    /// <summary>
    /// 从上往下移动动画（用于面板关闭）
    /// </summary>
    /// <param name="target">目标UI对象</param>
    /// <param name="duration">动画持续时间</param>
    /// <param name="offsetY">Y轴偏移量（负值表示向下移出）</param>
    /// <param name="onComplete">动画完成回调</param>
    public static void SlideDown(GameObject target, float duration = 0.3f, float offsetY = -500f, System.Action onComplete = null)
    {
        if (target == null) return;
        
        MonoBehaviour mono = target.GetComponent<MonoBehaviour>();
        if (mono == null)
        {
            mono = target.AddComponent<UIAnimationHelper>();
        }
        
        mono.StartCoroutine(SlideDownCoroutine(target, duration, offsetY, onComplete));
    }
    
    /// <summary>
    /// 淡入动画
    /// </summary>
    /// <param name="target">目标UI对象</param>
    /// <param name="duration">动画持续时间</param>
    /// <param name="alphaFrom">起始透明度</param>
    /// <param name="alphaTo">目标透明度</param>
    /// <param name="onComplete">动画完成回调</param>
    public static void FadeIn(GameObject target, float duration = 0.3f, float alphaFrom = 0f, float alphaTo = 1f, System.Action onComplete = null)
    {
        if (target == null) return;
        
        MonoBehaviour mono = target.GetComponent<MonoBehaviour>();
        if (mono == null)
        {
            mono = target.AddComponent<UIAnimationHelper>();
        }
        
        mono.StartCoroutine(FadeInCoroutine(target, duration, alphaFrom, alphaTo, onComplete));
    }
    
    /// <summary>
    /// 淡出动画
    /// </summary>
    /// <param name="target">目标UI对象</param>
    /// <param name="duration">动画持续时间</param>
    /// <param name="alphaTo">目标透明度</param>
    /// <param name="onComplete">动画完成回调</param>
    public static void FadeOut(GameObject target, float duration = 0.3f, float alphaTo = 0f, System.Action onComplete = null)
    {
        if (target == null) return;
        
        MonoBehaviour mono = target.GetComponent<MonoBehaviour>();
        if (mono == null)
        {
            mono = target.AddComponent<UIAnimationHelper>();
        }
        
        mono.StartCoroutine(FadeOutCoroutine(target, duration, alphaTo, onComplete));
    }
    
    /// <summary>
    /// 组合动画：放大弹出 + 淡入
    /// </summary>
    /// <param name="target">目标UI对象</param>
    /// <param name="duration">动画持续时间</param>
    /// <param name="onComplete">动画完成回调</param>
    public static void PopupScaleInWithFade(GameObject target, float duration = 0.3f, System.Action onComplete = null)
    {
        if (target == null) return;
        
        MonoBehaviour mono = target.GetComponent<MonoBehaviour>();
        if (mono == null)
        {
            mono = target.AddComponent<UIAnimationHelper>();
        }
        
        mono.StartCoroutine(PopupScaleInWithFadeCoroutine(target, duration, onComplete));
    }
    
    /// <summary>
    /// 组合动画：缩小消失 + 淡出
    /// </summary>
    /// <param name="target">目标UI对象</param>
    /// <param name="duration">动画持续时间</param>
    /// <param name="onComplete">动画完成回调</param>
    public static void PopupScaleOutWithFade(GameObject target, float duration = 0.2f, System.Action onComplete = null)
    {
        if (target == null) return;
        
        MonoBehaviour mono = target.GetComponent<MonoBehaviour>();
        if (mono == null)
        {
            mono = target.AddComponent<UIAnimationHelper>();
        }
        
        mono.StartCoroutine(PopupScaleOutWithFadeCoroutine(target, duration, onComplete));
    }
    
    /// <summary>
    /// 停止所有动画
    /// </summary>
    /// <param name="target">目标UI对象</param>
    public static void StopAllAnimations(GameObject target)
    {
        if (target == null) return;
        
        UIAnimationHelper helper = target.GetComponent<UIAnimationHelper>();
        if (helper != null)
        {
            helper.StopAllCoroutines();
        }
    }
    
    // 协程实现
    private static IEnumerator ScaleInCoroutine(GameObject target, float duration, float scaleFrom, float scaleTo, System.Action onComplete)
    {
        target.transform.localScale = Vector3.one * scaleFrom;
        
        float elapsedTime = 0f;
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / duration;
            progress = EaseOutBack(progress); // 使用缓动函数
            
            float currentScale = Mathf.Lerp(scaleFrom, scaleTo, progress);
            target.transform.localScale = Vector3.one * currentScale;
            
            yield return null;
        }
        
        target.transform.localScale = Vector3.one * scaleTo;
        onComplete?.Invoke();
    }
    
    private static IEnumerator ScaleOutCoroutine(GameObject target, float duration, float scaleTo, System.Action onComplete)
    {
        Vector3 startScale = target.transform.localScale;
        
        float elapsedTime = 0f;
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / duration;
            progress = EaseInBack(progress); // 使用缓动函数
            
            float currentScale = Mathf.Lerp(startScale.x, scaleTo, progress);
            target.transform.localScale = Vector3.one * currentScale;
            
            yield return null;
        }
        
        target.transform.localScale = Vector3.one * scaleTo;
        onComplete?.Invoke();
    }
    
    private static IEnumerator SlideUpCoroutine(GameObject target, float duration, float offsetY, System.Action onComplete)
    {
        RectTransform rectTransform = target.GetComponent<RectTransform>();
        if (rectTransform == null) yield break;
        
        Vector3 originalPosition = rectTransform.anchoredPosition;
        Vector3 startPosition = new Vector3(originalPosition.x, originalPosition.y + offsetY, originalPosition.z);
        
        rectTransform.anchoredPosition = startPosition;
        
        float elapsedTime = 0f;
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / duration;
            progress = EaseOutCubic(progress); // 使用缓动函数
            
            rectTransform.anchoredPosition = Vector3.Lerp(startPosition, originalPosition, progress);
            
            yield return null;
        }
        
        rectTransform.anchoredPosition = originalPosition;
        onComplete?.Invoke();
    }
    
    private static IEnumerator SlideDownCoroutine(GameObject target, float duration, float offsetY, System.Action onComplete)
    {
        RectTransform rectTransform = target.GetComponent<RectTransform>();
        if (rectTransform == null) yield break;
        
        Vector3 originalPosition = rectTransform.anchoredPosition;
        Vector3 targetPosition = new Vector3(originalPosition.x, originalPosition.y + offsetY, originalPosition.z);
        
        float elapsedTime = 0f;
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / duration;
            progress = EaseInCubic(progress); // 使用缓动函数
            
            rectTransform.anchoredPosition = Vector3.Lerp(originalPosition, targetPosition, progress);
            
            yield return null;
        }
        
        rectTransform.anchoredPosition = targetPosition;
        onComplete?.Invoke();
    }
    
    private static IEnumerator FadeInCoroutine(GameObject target, float duration, float alphaFrom, float alphaTo, System.Action onComplete)
    {
        CanvasGroup canvasGroup = target.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = target.AddComponent<CanvasGroup>();
        }
        
        canvasGroup.alpha = alphaFrom;
        
        float elapsedTime = 0f;
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / duration;
            progress = EaseOutQuad(progress); // 使用缓动函数
            
            canvasGroup.alpha = Mathf.Lerp(alphaFrom, alphaTo, progress);
            
            yield return null;
        }
        
        canvasGroup.alpha = alphaTo;
        onComplete?.Invoke();
    }
    
    private static IEnumerator FadeOutCoroutine(GameObject target, float duration, float alphaTo, System.Action onComplete)
    {
        CanvasGroup canvasGroup = target.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = target.AddComponent<CanvasGroup>();
        }
        
        float alphaFrom = canvasGroup.alpha;
        
        float elapsedTime = 0f;
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / duration;
            progress = EaseInQuad(progress); // 使用缓动函数
            
            canvasGroup.alpha = Mathf.Lerp(alphaFrom, alphaTo, progress);
            
            yield return null;
        }
        
        canvasGroup.alpha = alphaTo;
        onComplete?.Invoke();
    }
    
    private static IEnumerator PopupScaleInWithFadeCoroutine(GameObject target, float duration, System.Action onComplete)
    {
        // 设置初始状态
        target.transform.localScale = Vector3.zero;
        
        CanvasGroup canvasGroup = target.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = target.AddComponent<CanvasGroup>();
        }
        canvasGroup.alpha = 0f;
        
        float elapsedTime = 0f;
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / duration;
            
            // 缩放动画
            float scaleProgress = EaseOutBack(progress);
            float currentScale = Mathf.Lerp(0f, 1f, scaleProgress);
            target.transform.localScale = Vector3.one * currentScale;
            
            // 淡入动画
            float fadeProgress = EaseOutQuad(progress);
            canvasGroup.alpha = Mathf.Lerp(0f, 1f, fadeProgress);
            
            yield return null;
        }
        
        target.transform.localScale = Vector3.one;
        canvasGroup.alpha = 1f;
        onComplete?.Invoke();
    }
    
    private static IEnumerator PopupScaleOutWithFadeCoroutine(GameObject target, float duration, System.Action onComplete)
    {
        CanvasGroup canvasGroup = target.GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = target.AddComponent<CanvasGroup>();
        }
        
        Vector3 startScale = target.transform.localScale;
        float startAlpha = canvasGroup.alpha;
        
        float elapsedTime = 0f;
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / duration;
            
            // 缩放动画
            float scaleProgress = EaseInBack(progress);
            float currentScale = Mathf.Lerp(startScale.x, 0f, scaleProgress);
            target.transform.localScale = Vector3.one * currentScale;
            
            // 淡出动画
            float fadeProgress = EaseInQuad(progress);
            canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, fadeProgress);
            
            yield return null;
        }
        
        target.transform.localScale = Vector3.zero;
        canvasGroup.alpha = 0f;
        onComplete?.Invoke();
    }
    
    // 缓动函数
    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }
    
    private static float EaseInBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return c3 * t * t * t - c1 * t * t;
    }
    
    private static float EaseOutCubic(float t)
    {
        return 1f - Mathf.Pow(1f - t, 3f);
    }
    
    private static float EaseInCubic(float t)
    {
        return t * t * t;
    }
    
    private static float EaseOutQuad(float t)
    {
        return 1f - (1f - t) * (1f - t);
    }
    
    private static float EaseInQuad(float t)
    {
        return t * t;
    }
}

/// <summary>
/// UI动画辅助类，用于执行协程
/// </summary>
public class UIAnimationHelper : MonoBehaviour
{
    // 这个类只是为了能够执行协程，不需要额外功能
}