using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI按钮音效组件 - 为按钮添加统一的音效支持
/// 使用方法：将此组件添加到任何Button上，会自动播放点击音效
/// </summary>
[RequireComponent(typeof(Button))]
public class UIButtonSFX : MonoBehaviour
{
    [Header("音效设置")]
    [SerializeField] private string sfxName = "UI_ButtonClick";  // 音效名称
    [SerializeField] private bool playOnClick = true;            // 是否在点击时播放
    [SerializeField] private bool playOnHover = false;           // 是否在悬停时播放
    [SerializeField] private string hoverSfxName = "UI_ButtonHover"; // 悬停音效名称
    
    [Header("音效参数")]
    [Range(0f, 1f)]
    [SerializeField] private float volume = 1f;                  // 音量倍数
    [Range(0.1f, 3f)]
    [SerializeField] private float pitch = 1f;                   // 音调倍数
    
    private Button button;
    
    private void Awake()
    {
        button = GetComponent<Button>();
        
        // 添加点击事件监听
        if (playOnClick)
        {
            button.onClick.AddListener(OnButtonClick);
        }
        
        // 添加悬停事件监听（如果需要）
        if (playOnHover)
        {
            // 可以通过EventTrigger添加悬停事件
            var eventTrigger = gameObject.GetComponent<UnityEngine.EventSystems.EventTrigger>();
            if (eventTrigger == null)
            {
                eventTrigger = gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            }
            
            // 添加鼠标进入事件
            var pointerEnter = new UnityEngine.EventSystems.EventTrigger.Entry();
            pointerEnter.eventID = UnityEngine.EventSystems.EventTriggerType.PointerEnter;
            pointerEnter.callback.AddListener((data) => { OnButtonHover(); });
            eventTrigger.triggers.Add(pointerEnter);
        }
    }
    
    private void OnDestroy()
    {
        // 移除事件监听，防止内存泄漏
        if (button != null && playOnClick)
        {
            button.onClick.RemoveListener(OnButtonClick);
        }
    }
    
    /// <summary>
    /// 按钮点击时播放音效
    /// </summary>
    private void OnButtonClick()
    {
        if (!string.IsNullOrEmpty(sfxName))
        {
            if (volume != 1f || pitch != 1f)
            {
                SFXManager.PlaySFX(sfxName, volume, pitch);
            }
            else
            {
                SFXManager.PlaySFX(sfxName);
            }
        }
    }
    
    /// <summary>
    /// 按钮悬停时播放音效
    /// </summary>
    private void OnButtonHover()
    {
        if (!string.IsNullOrEmpty(hoverSfxName))
        {
            if (volume != 1f || pitch != 1f)
            {
                SFXManager.PlaySFX(hoverSfxName, volume, pitch);
            }
            else
            {
                SFXManager.PlaySFX(hoverSfxName);
            }
        }
    }
    
    /// <summary>
    /// 手动播放点击音效（供外部调用）
    /// </summary>
    public void PlayClickSFX()
    {
        OnButtonClick();
    }
    
    /// <summary>
    /// 手动播放悬停音效（供外部调用）
    /// </summary>
    public void PlayHoverSFX()
    {
        OnButtonHover();
    }
    
    /// <summary>
    /// 设置音效名称
    /// </summary>
    public void SetSFXName(string newSfxName)
    {
        sfxName = newSfxName;
    }
    
    /// <summary>
    /// 设置悬停音效名称
    /// </summary>
    public void SetHoverSFXName(string newHoverSfxName)
    {
        hoverSfxName = newHoverSfxName;
    }
    
    /// <summary>
    /// 设置音量
    /// </summary>
    public void SetVolume(float newVolume)
    {
        volume = Mathf.Clamp01(newVolume);
    }
    
    /// <summary>
    /// 设置音调
    /// </summary>
    public void SetPitch(float newPitch)
    {
        pitch = Mathf.Clamp(newPitch, 0.1f, 3f);
    }
    
    /// <summary>
    /// 启用/禁用点击音效
    /// </summary>
    public void SetClickSFXEnabled(bool enabled)
    {
        if (playOnClick == enabled) return;
        
        playOnClick = enabled;
        
        if (button != null)
        {
            if (enabled)
            {
                button.onClick.AddListener(OnButtonClick);
            }
            else
            {
                button.onClick.RemoveListener(OnButtonClick);
            }
        }
    }
    
    /// <summary>
    /// 启用/禁用悬停音效
    /// </summary>
    public void SetHoverSFXEnabled(bool enabled)
    {
        playOnHover = enabled;
        // 悬停事件的动态添加/移除比较复杂，这里简化处理
        // 实际项目中可以根据需要实现更完整的逻辑
    }
}
