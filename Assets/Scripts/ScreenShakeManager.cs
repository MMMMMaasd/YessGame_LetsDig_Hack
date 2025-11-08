using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// 屏幕抖动管理器
/// 支持任意GameObject抖动，自动处理交互禁用
/// </summary>
public class ScreenShakeManager : MonoBehaviour
{
    public static ScreenShakeManager Instance { get; private set; }
    
    [Header("默认抖动设置")]
    public float defaultDuration = 0.1f;      // 默认抖动持续时间（快速抖动）
    public float defaultIntensity = 10f;      // 默认抖动强度（小幅度）
    public AnimationCurve shakeCurve = AnimationCurve.EaseInOut(0, 1, 1, 0); // 抖动衰减曲线
    
    // 记录所有正在抖动的对象，用于清理和防止重复抖动
    private Dictionary<GameObject, ShakeData> shakingObjects = new Dictionary<GameObject, ShakeData>();
    
    /// <summary>
    /// 抖动数据记录
    /// </summary>
    private class ShakeData
    {
        public Vector3 originalPosition;           // 原始位置
        public bool isRectTransform;               // 是否为RectTransform
        public List<Behaviour> disabledComponents; // 被禁用的交互组件
        public Coroutine shakeCoroutine;           // 抖动协程引用
    }
    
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
    
    void OnDestroy()
    {
        // 清理所有正在抖动的对象
        StopAllShakes();
    }
    
    /// <summary>
    /// 抖动指定的GameObject（主要接口）
    /// </summary>
    /// <param name="target">要抖动的目标对象</param>
    /// <param name="duration">抖动持续时间（默认0.1秒）</param>
    /// <param name="intensity">抖动强度（默认10）</param>
    public void ShakeObject(GameObject target, float duration = -1f, float intensity = -1f)
    {
        if (target == null)
        {
            Debug.LogWarning("ScreenShakeManager: 目标对象为空，无法抖动");
            return;
        }
        
        // 使用默认值
        if (duration < 0) duration = defaultDuration;
        if (intensity < 0) intensity = defaultIntensity;
        
        // 如果该对象已经在抖动，先停止旧的抖动
        if (shakingObjects.ContainsKey(target))
        {
            StopShake(target);
        }
        
        // 开始新的抖动
        Coroutine shakeCoroutine = StartCoroutine(ShakeObjectCoroutine(target, duration, intensity));
        Debug.Log($"ScreenShakeManager: 开始抖动 {target.name} - 持续时间: {duration}s, 强度: {intensity}");
    }
    
    /// <summary>
    /// 抖动对象的核心协程
    /// </summary>
    private IEnumerator ShakeObjectCoroutine(GameObject target, float duration, float intensity)
    {
        ShakeData shakeData = new ShakeData();
        
        try
        {
            // 判断是UI对象还是3D对象
            RectTransform rectTransform = target.GetComponent<RectTransform>();
            Transform transform = target.transform;
            
            if (rectTransform != null)
            {
                // UI对象，使用anchoredPosition
                shakeData.isRectTransform = true;
                shakeData.originalPosition = rectTransform.anchoredPosition;
            }
            else
            {
                // 3D对象，使用localPosition
                shakeData.isRectTransform = false;
                shakeData.originalPosition = transform.localPosition;
            }
            
            // 禁用可交互组件
            shakeData.disabledComponents = DisableInteraction(target);
            
            // 将抖动数据加入字典
            shakingObjects[target] = shakeData;
            
            Debug.Log($"[ScreenShake] 开始抖动 {target.name} - 原始位置: {shakeData.originalPosition}");
            
            // 执行抖动
            float elapsed = 0f;
            while (elapsed < duration)
            {
                // 检查对象是否被销毁
                if (target == null)
                {
                    Debug.LogWarning("[ScreenShake] 目标对象被销毁，中止抖动");
                    yield break;
                }
                
                elapsed += Time.deltaTime;
                float progress = elapsed / duration;
                
                // 使用曲线计算当前强度
                float currentIntensity = intensity * shakeCurve.Evaluate(progress);
                
                // 生成随机偏移
                Vector3 randomOffset = new Vector3(
                    Random.Range(-1f, 1f) * currentIntensity,
                    Random.Range(-1f, 1f) * currentIntensity,
                    0f
                );
                
                // 应用抖动
                if (shakeData.isRectTransform && rectTransform != null)
                {
                    rectTransform.anchoredPosition = (Vector2)(shakeData.originalPosition + randomOffset);
                }
                else if (transform != null)
                {
                    transform.localPosition = shakeData.originalPosition + randomOffset;
                }
                
                yield return null;
            }
            
            Debug.Log($"[ScreenShake] 抖动完成 {target.name}");
        }
        finally
        {
            // 无论如何都要恢复原始状态（确保闭环）
            RestoreObjectState(target, shakeData);
        }
    }
    
    /// <summary>
    /// 禁用GameObject上的交互组件
    /// </summary>
    /// <returns>被禁用的组件列表</returns>
    private List<Behaviour> DisableInteraction(GameObject target)
    {
        List<Behaviour> disabledComponents = new List<Behaviour>();
        
        // 禁用Button组件
        Button button = target.GetComponent<Button>();
        if (button != null && button.enabled)
        {
            button.enabled = false;
            disabledComponents.Add(button);
        }
        
        // 禁用GridCell组件（自定义的可交互组件）
        GridCell gridCell = target.GetComponent<GridCell>();
        if (gridCell != null && gridCell.enabled)
        {
            gridCell.enabled = false;
            disabledComponents.Add(gridCell);
        }
        
        // 禁用EventTrigger组件
        EventTrigger eventTrigger = target.GetComponent<EventTrigger>();
        if (eventTrigger != null && eventTrigger.enabled)
        {
            eventTrigger.enabled = false;
            disabledComponents.Add(eventTrigger);
        }
        
        // 禁用所有IPointerClickHandler接口实现（更通用的处理）
        MonoBehaviour[] allBehaviours = target.GetComponents<MonoBehaviour>();
        foreach (MonoBehaviour behaviour in allBehaviours)
        {
            if (behaviour is IPointerClickHandler && behaviour.enabled && !disabledComponents.Contains(behaviour))
            {
                behaviour.enabled = false;
                disabledComponents.Add(behaviour);
            }
        }
        
        if (disabledComponents.Count > 0)
        {
            Debug.Log($"[ScreenShake] 禁用了 {disabledComponents.Count} 个交互组件");
        }
        
        return disabledComponents;
    }
    
    /// <summary>
    /// 恢复对象的原始状态（位置 + 交互组件）
    /// </summary>
    private void RestoreObjectState(GameObject target, ShakeData shakeData)
    {
        if (target == null || shakeData == null)
        {
            // 对象已被销毁，从字典中移除
            if (target != null && shakingObjects.ContainsKey(target))
            {
                shakingObjects.Remove(target);
            }
            return;
        }
        
        // 恢复原始位置
        if (shakeData.isRectTransform)
        {
            RectTransform rectTransform = target.GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                rectTransform.anchoredPosition = shakeData.originalPosition;
                Debug.Log($"[ScreenShake] 恢复UI位置: {target.name} -> {shakeData.originalPosition}");
            }
        }
        else
        {
            Transform transform = target.transform;
            if (transform != null)
            {
                transform.localPosition = shakeData.originalPosition;
                Debug.Log($"[ScreenShake] 恢复3D位置: {target.name} -> {shakeData.originalPosition}");
            }
        }
        
        // 恢复交互组件
        if (shakeData.disabledComponents != null && shakeData.disabledComponents.Count > 0)
        {
            foreach (Behaviour component in shakeData.disabledComponents)
            {
                if (component != null)
                {
                    component.enabled = true;
                }
            }
            Debug.Log($"[ScreenShake] 恢复了 {shakeData.disabledComponents.Count} 个交互组件");
        }
        
        // 从字典中移除
        if (shakingObjects.ContainsKey(target))
        {
            shakingObjects.Remove(target);
        }
    }
    
    /// <summary>
    /// 停止指定对象的抖动
    /// </summary>
    public void StopShake(GameObject target)
    {
        if (target == null) return;
        
        if (shakingObjects.TryGetValue(target, out ShakeData shakeData))
        {
            // 停止协程
            if (shakeData.shakeCoroutine != null)
            {
                StopCoroutine(shakeData.shakeCoroutine);
            }
            
            // 恢复状态
            RestoreObjectState(target, shakeData);
            
            Debug.Log($"[ScreenShake] 停止抖动: {target.name}");
        }
    }
    
    /// <summary>
    /// 停止所有正在抖动的对象
    /// </summary>
    public void StopAllShakes()
    {
        // 复制一份列表避免在迭代时修改字典
        List<GameObject> shakingTargets = new List<GameObject>(shakingObjects.Keys);
        
        foreach (GameObject target in shakingTargets)
        {
            StopShake(target);
        }
        
        Debug.Log($"[ScreenShake] 停止所有抖动，共 {shakingTargets.Count} 个对象");
    }
    
    /// <summary>
    /// 宝物发现专用抖动效果（兼容旧API）
    /// 现在抖动挖掘界面的主Canvas
    /// </summary>
    public void TriggerTreasureFoundShake()
    {
        // 查找挖掘界面的Canvas
        Canvas[] canvases = FindObjectsOfType<Canvas>();
        GameObject targetCanvas = null;
        
        foreach (Canvas canvas in canvases)
        {
            if (canvas.name == "Canvas-Dig" || canvas.name.Contains("Dig"))
            {
                targetCanvas = canvas.gameObject;
                break;
            }
        }
        
        if (targetCanvas != null)
        {
            // 使用更明显的参数：0.3秒，强度30
            ShakeObject(targetCanvas, 0.3f, 30f);
        }
        else
        {
            Debug.LogWarning("[ScreenShake] 未找到挖掘Canvas，无法触发宝物发现抖动");
        }
    }
}
