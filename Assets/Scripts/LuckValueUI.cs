using UnityEngine;
using TMPro;

/// <summary>
/// 幸运值UI显示管理器
/// </summary>
public class LuckValueUI : MonoBehaviour
{
    [Header("幸运值显示")]
    public TMP_Text luckValueText; // 当前幸运值文本
    public TMP_Text luckBonusText; // 当前加成文本
    public TMP_Text progressText; // 进度文本 (例如: "5/10")
    
    [Header("火焰特效")]
    public LuckValueFlameEffect flameEffect; // 火焰特效组件
    
    [Header("颜色配置")]
    public Color normalColor = Color.white;
    public Color bonusActiveColor = Color.yellow;
    public Color nextThresholdColor = Color.green;
    
    // 记录上一次的幸运值，用于检测阈值突破
    private int previousLuckValue = 0;
    
    private void Start()
    {
        // 自动获取火焰特效组件
        if (flameEffect == null)
        {
            flameEffect = GetComponentInChildren<LuckValueFlameEffect>();
        }
        
        // 注册数据变化事件
        if (DigManager.Instance != null)
        {
            DigManager.OnPlayerDataChanged += RefreshUI;
        }
        
        // 初始化上一次幸运值
        if (DigManager.Instance?.Player != null)
        {
            previousLuckValue = DigManager.Instance.Player.CurrentLuckValue;
        }
        
        RefreshUI();
    }
    
    private void OnDestroy()
    {
        // 取消注册事件
        if (DigManager.Instance != null)
        {
            DigManager.OnPlayerDataChanged -= RefreshUI;
        }
    }
    
    /// <summary>
    /// 刷新UI显示
    /// </summary>
    public void RefreshUI()
    {
        if (LuckValueManager.Instance == null) return;
        
        var progressInfo = LuckValueManager.Instance.GetLuckProgress();
        int currentLuck = progressInfo.currentLuck;
        
        // 检测是否突破了新的阈值
        bool thresholdBreakthrough = CheckThresholdBreakthrough(currentLuck);
        
        // 更新幸运值文本
        if (luckValueText != null)
        {
            luckValueText.text = $"幸运值: {currentLuck}";
            luckValueText.color = Color.black; // 确保是黑色
        }
        
        // 更新加成文本
        if (luckBonusText != null)
        {
            if (progressInfo.currentBonus > 0f)
            {
                luckBonusText.text = $"概率加成: +{progressInfo.currentBonus:F1}%";
                luckBonusText.color = Color.black; // 确保是黑色
            }
            else
            {
                luckBonusText.text = "概率加成: 无";
                luckBonusText.color = Color.black; // 确保是黑色
            }
        }
        
        // 更新进度文本
        if (progressText != null)
        {
            if (progressInfo.hasNextThreshold)
            {
                progressText.text = $"{currentLuck}/{progressInfo.nextThreshold}";
            }
            else
            {
                progressText.text = "已最高";
            }
            progressText.color = Color.black; // 确保是黑色
        }
        
        // 更新火焰特效
        if (flameEffect != null)
        {
            flameEffect.UpdateFlameEffect();
            
            // 如果突破了新阈值，播放激活特效
            if (thresholdBreakthrough)
            {
                flameEffect.PlayFlameActivationEffect();
                Debug.Log($"[LuckValueUI] 突破幸运值阈值！当前幸运值: {currentLuck}");
            }
        }
        
        // 更新上一次的幸运值
        previousLuckValue = currentLuck;
    }
    
    /// <summary>
    /// 检测是否突破了新的阈值
    /// </summary>
    /// <param name="currentLuck">当前幸运值</param>
    /// <returns>是否突破了新阈值</returns>
    private bool CheckThresholdBreakthrough(int currentLuck)
    {
        if (LuckValueManager.Instance == null) return false;
        
        // 获取上一次和当前的火焰配置
        var previousConfig = GetFlameConfigForLuck(previousLuckValue);
        var currentConfig = GetFlameConfigForLuck(currentLuck);
        
        // 如果从没有配置变成有配置，或者配置的阈值发生了变化，说明突破了新阈值
        if (previousConfig == null && currentConfig != null)
        {
            return true; // 第一次达到阈值
        }
        
        if (previousConfig != null && currentConfig != null && 
            previousConfig.threshold != currentConfig.threshold)
        {
            return true; // 达到了更高的阈值
        }
        
        return false;
    }
    
    /// <summary>
    /// 获取指定幸运值对应的火焰配置
    /// </summary>
    /// <param name="luckValue">幸运值</param>
    /// <returns>火焰配置</returns>
    private LuckValueManager.LuckBonusConfig GetFlameConfigForLuck(int luckValue)
    {
        if (LuckValueManager.Instance == null) return null;
        
        // 使用LuckValueManager的方法更准确（会自动考虑enableFlameEffect开关）
        var tempLuck = DigManager.Instance?.Player?.CurrentLuckValue ?? 0;
        if (DigManager.Instance?.Player != null)
        {
            DigManager.Instance.Player.CurrentLuckValue = luckValue;
            var result = LuckValueManager.Instance.GetCurrentFlameConfig();
            DigManager.Instance.Player.CurrentLuckValue = tempLuck; // 恢复原值
            return result;
        }
        
        return null;
    }
    
    
    /// <summary>
    /// 显示幸运值获得动画
    /// </summary>
    /// <param name="gained">获得的幸运值</param>
    public void ShowLuckGainedAnimation(int gained = 1)
    {
        if (gained <= 0) return;
        
        // 创建飘字效果
        StartCoroutine(ShowFloatingText($"+{gained} 幸运值"));
    }
    
    /// <summary>
    /// 显示飘字效果
    /// </summary>
    /// <param name="text">飘字内容</param>
    private System.Collections.IEnumerator ShowFloatingText(string text)
    {
        // 创建临时文本对象
        GameObject floatingText = new GameObject("FloatingLuckText");
        floatingText.transform.SetParent(transform, false);
        
        var textComponent = floatingText.AddComponent<TMP_Text>();
        textComponent.text = text;
        textComponent.color = bonusActiveColor;
        textComponent.fontSize = 24;
        textComponent.fontStyle = FontStyles.Bold;
        textComponent.alignment = TextAlignmentOptions.Center;
        
        var rectTransform = floatingText.GetComponent<RectTransform>();
        rectTransform.anchoredPosition = Vector2.zero;
        
        // 动画效果
        Vector3 startPos = rectTransform.localPosition;
        Vector3 endPos = startPos + Vector3.up * 50f;
        Color startColor = textComponent.color;
        Color endColor = new Color(startColor.r, startColor.g, startColor.b, 0f);
        
        float duration = 1.5f;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            
            rectTransform.localPosition = Vector3.Lerp(startPos, endPos, t);
            textComponent.color = Color.Lerp(startColor, endColor, t);
            
            yield return null;
        }
        
        Destroy(floatingText);
    }
    
    /// <summary>
    /// 重置幸运值（调试用）
    /// </summary>
    [ContextMenu("重置幸运值")]
    public void ResetLuckValue()
    {
        if (DigManager.Instance?.Player != null)
        {
            DigManager.Instance.Player.CurrentLuckValue = 0;
            DigManager.Instance.Player.LandsThatGaveLuck.Clear();
            DigManager.Instance.SavePlayerData();
            RefreshUI();
            Debug.Log("[LuckValueUI] 幸运值已重置");
        }
    }
    
    /// <summary>
    /// 增加幸运值（调试用）
    /// </summary>
    [ContextMenu("增加幸运值")]
    public void AddLuckValue()
    {
        if (DigManager.Instance?.Player != null)
        {
            DigManager.Instance.Player.CurrentLuckValue++;
            DigManager.Instance.SavePlayerData();
            RefreshUI();
            ShowLuckGainedAnimation(1);
            Debug.Log($"[LuckValueUI] 幸运值增加至: {DigManager.Instance.Player.CurrentLuckValue}");
        }
    }
}