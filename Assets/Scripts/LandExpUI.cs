using UnityEngine;
using TMPro;
using UnityEngine.UI;

/// <summary>
/// 地块经验UI显示组件
/// 用于在地块详情面板中显示地块等级、经验和加成信息
/// </summary>
public class LandExpUI : MonoBehaviour
{
    [Header("UI元素")]
    [Tooltip("显示地块等级的文本")]
    public TMP_Text landLevelText;
    
    [Tooltip("显示经验进度的文本")]
    public TMP_Text landExpText;
    
    [Tooltip("显示经验进度的滑动条")]
    public Slider landExpSlider;
    
    [Tooltip("显示等级加成信息的文本")]
    public TMP_Text landBonusText;
    
    [Tooltip("显示总挖掘次数的文本")]
    public TMP_Text totalDigCountText;

    [Header("显示设置")]
    [Tooltip("是否显示详细的经验数值和进度条")]
    public bool showDetailedExp = true;
    
    [Tooltip("是否显示等级加成信息")]
    public bool showBonusInfo = true;
    
    [Tooltip("是否显示挖掘次数统计")]
    public bool showDigCount = true;

    private string _currentLandID;

    /// <summary>
    /// 设置显示模式
    /// </summary>
    /// <param name="showExp">是否显示详细经验（等级/经验/进度条）</param>
    /// <param name="showBonus">是否显示加成信息</param>
    /// <param name="showCount">是否显示挖掘次数</param>
    public void SetDisplayMode(bool showExp, bool showBonus, bool showCount = true)
    {
        showDetailedExp = showExp;
        showBonusInfo = showBonus;
        showDigCount = showCount;
        RefreshDisplay();
    }

    /// <summary>
    /// 更新地块经验显示
    /// </summary>
    /// <param name="landID">要显示的地块ID</param>
    public void UpdateLandExpDisplay(string landID)
    {
        _currentLandID = landID;
        
        // 🔍 调试日志：验证传入的地块ID
        Debug.Log($"[LandExpUI] 更新地块经验显示，地块ID: '{landID}'");
        
        if (string.IsNullOrEmpty(landID))
        {
            Debug.LogWarning("[LandExpUI] 传入的地块ID为空！");
            SetUIActive(false);
            return;
        }
        
        RefreshDisplay();
    }

    /// <summary>
    /// 刷新显示
    /// </summary>
    public void RefreshDisplay()
    {
        // 🔍 调试日志：验证刷新条件
        Debug.Log($"[LandExpUI] 开始刷新显示，当前地块ID: '{_currentLandID}'");
        
        if (string.IsNullOrEmpty(_currentLandID))
        {
            Debug.LogWarning("[LandExpUI] 当前地块ID为空，隐藏UI");
            SetUIActive(false);
            return;
        }
        
        if (LandLevelManager.Instance == null)
        {
            Debug.LogError("[LandExpUI] LandLevelManager.Instance 为 null！");
            SetUIActive(false);
            return;
        }

        var landExpData = LandLevelManager.Instance.GetLandExperience(_currentLandID);
        if (landExpData == null)
        {
            Debug.LogWarning($"[LandExpUI] 地块 '{_currentLandID}' 没有经验数据，尝试创建新数据");
            // 尝试创建新的经验数据
            landExpData = DigManager.Instance?.Player?.GetOrCreateLandExperience(_currentLandID);
            if (landExpData == null)
            {
                Debug.LogError($"[LandExpUI] 无法为地块 '{_currentLandID}' 创建经验数据");
                SetUIActive(false);
                return;
            }
        }
        
        // 🔍 调试日志：显示获取到的数据
        Debug.Log($"[LandExpUI] 刷新显示 - 地块: {_currentLandID}, 等级: {landExpData.currentLevel}, 经验: {landExpData.currentExp}, 挖掘次数: {landExpData.totalDigCount}");

        SetUIActive(true);

        // 更新等级文本
        if (landLevelText != null)
        {
            var levelData = LandLevelManager.Instance.GetLandLevelData(_currentLandID);
            landLevelText.text = $"等级{landExpData.currentLevel})";
        }

        // 更新经验文本和进度条
        if (showDetailedExp)
        {
            UpdateExpDisplay(landExpData);
        }
        else
        {
            if (landExpText != null)
            {
                landExpText.gameObject.SetActive(false);
            }
            if (landExpSlider != null)
            {
                landExpSlider.gameObject.SetActive(false);
            }
        }

        // 更新加成信息
        if (showBonusInfo)
        {
            UpdateBonusDisplay();
        }
        else
        {
            if (landBonusText != null)
            {
                landBonusText.gameObject.SetActive(false);
            }
        }

        // 更新总挖掘次数
        if (showDigCount && totalDigCountText != null)
        {
            totalDigCountText.gameObject.SetActive(true);
            totalDigCountText.text = $"挖掘次数: {landExpData.totalDigCount}";
        }
        else if (totalDigCountText != null)
        {
            totalDigCountText.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 更新经验显示
    /// </summary>
    private void UpdateExpDisplay(LandExperienceData landExpData)
    {
        if (LandLevelManager.Instance.levelConfig == null) return;

        // 如果已经是最高等级
        if (landExpData.currentLevel >= LandLevelManager.Instance.levelConfig.maxLevel)
        {
            if (landExpText != null)
            {
                landExpText.gameObject.SetActive(true);
                landExpText.text = "经验: 已满级";
            }
            if (landExpSlider != null)
            {
                landExpSlider.gameObject.SetActive(true);
                landExpSlider.value = 1f;
            }
            return;
        }

        // 计算当前等级和下一等级的经验需求
        int currentLevelExp = LandLevelManager.Instance.levelConfig.GetRequiredExpForLevel(landExpData.currentLevel);
        int nextLevelExp = LandLevelManager.Instance.levelConfig.GetRequiredExpForLevel(landExpData.currentLevel + 1);
        
        int expInCurrentLevel = landExpData.currentExp - currentLevelExp;
        int expNeededForNextLevel = nextLevelExp - currentLevelExp;

        // 更新经验文本
        if (landExpText != null)
        {
            landExpText.gameObject.SetActive(true);
            landExpText.text = $"{expInCurrentLevel}/{expNeededForNextLevel}";
        }

        // 更新经验进度条
        if (landExpSlider != null)
        {
            landExpSlider.gameObject.SetActive(true);
            landExpSlider.minValue = 0;
            landExpSlider.maxValue = expNeededForNextLevel > 0 ? expNeededForNextLevel : 1;
            landExpSlider.value = expInCurrentLevel;
        }
    }

    /// <summary>
    /// 更新加成信息显示
    /// </summary>
    private void UpdateBonusDisplay()
    {
        if (landBonusText == null) return;

        var levelBonus = LandLevelManager.Instance.GetLandLevelBonus(_currentLandID);
        
        landBonusText.gameObject.SetActive(true);
        landBonusText.text = $"高品质掉落: +{levelBonus.levelBonus * 100:F1}%";
    }

    /// <summary>
    /// 设置UI元素的激活状态
    /// </summary>
    private void SetUIActive(bool active)
    {
        if (landLevelText != null) 
            landLevelText.gameObject.SetActive(active);
        
        if (landExpText != null) 
            landExpText.gameObject.SetActive(active && showDetailedExp);
        
        if (landExpSlider != null) 
            landExpSlider.gameObject.SetActive(active && showDetailedExp);
        
        if (landBonusText != null) 
            landBonusText.gameObject.SetActive(active && showBonusInfo);
        
        if (totalDigCountText != null) 
            totalDigCountText.gameObject.SetActive(active && showDigCount);
    }

    /// <summary>
    /// 当地块升级时调用此方法来播放升级效果
    /// </summary>
    public void PlayLevelUpEffect()
    {
        // 先强制刷新显示，确保显示最新数据
        RefreshDisplay();
        
        // 可以在这里添加升级特效，比如闪烁、粒子效果等
        if (landLevelText != null)
        {
            // 简单的颜色闪烁效果
            StartCoroutine(FlashText(landLevelText, Color.yellow, 0.5f));
        }
        
        Debug.Log($"[LandExpUI] 播放地块 {_currentLandID} 的升级特效");
    }

    /// <summary>
    /// 文本闪烁效果
    /// </summary>
    private System.Collections.IEnumerator FlashText(TMP_Text text, Color flashColor, float duration)
    {
        Color originalColor = text.color;
        float elapsed = 0f;
        
        while (elapsed < duration)
        {
            text.color = Color.Lerp(originalColor, flashColor, Mathf.PingPong(elapsed * 4, 1));
            elapsed += Time.deltaTime;
            yield return null;
        }
        
        text.color = originalColor;
    }

    /// <summary>
    /// 在编辑器中预览时自动查找UI元素
    /// </summary>
    private void Reset()
    {
        // 自动查找子对象中的UI组件
        if (landLevelText == null)
            landLevelText = transform.Find("LandLevelText")?.GetComponent<TMP_Text>();
        
        if (landExpText == null)
            landExpText = transform.Find("LandExpText")?.GetComponent<TMP_Text>();
        
        if (landExpSlider == null)
            landExpSlider = transform.Find("LandExpSlider")?.GetComponent<Slider>();
        
        if (landBonusText == null)
            landBonusText = transform.Find("LandBonusText")?.GetComponent<TMP_Text>();
        
        if (totalDigCountText == null)
            totalDigCountText = transform.Find("TotalDigCountText")?.GetComponent<TMP_Text>();
    }
}