using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI动画使用示例
/// 展示如何在现有UI中使用UIAnimationManager
/// </summary>
public class UIAnimationExample : MonoBehaviour
{
    [Header("UI对象引用")]
    public GameObject digFinishPopup; // 挖掘完成弹窗
    public GameObject treasurePanel; // 宝物界面大panel
    public Button showDigFinishButton; // 显示挖掘完成弹窗按钮
    public Button showTreasurePanelButton; // 显示宝物界面按钮
    public Button closeDigFinishButton; // 关闭挖掘完成弹窗按钮
    public Button closeTreasurePanelButton; // 关闭宝物界面按钮
    
    private void Start()
    {
        // 设置按钮事件
        if (showDigFinishButton != null)
            showDigFinishButton.onClick.AddListener(ShowDigFinishPopup);
            
        if (showTreasurePanelButton != null)
            showTreasurePanelButton.onClick.AddListener(ShowTreasurePanel);
            
        if (closeDigFinishButton != null)
            closeDigFinishButton.onClick.AddListener(CloseDigFinishPopup);
            
        if (closeTreasurePanelButton != null)
            closeTreasurePanelButton.onClick.AddListener(CloseTreasurePanel);
    }
    
    /// <summary>
    /// 显示挖掘完成弹窗（放大弹出效果）
    /// </summary>
    public void ShowDigFinishPopup()
    {
        if (digFinishPopup == null) return;
        
        // 激活弹窗
        digFinishPopup.SetActive(true);
        
        // 使用放大弹出动画
        UIAnimationManager.PopupScaleInWithFade(digFinishPopup, 0.3f, () => {
            Debug.Log("[UIAnimationExample] 挖掘完成弹窗显示完成");
        });
    }
    
    /// <summary>
    /// 关闭挖掘完成弹窗（缩小消失效果）
    /// </summary>
    public void CloseDigFinishPopup()
    {
        if (digFinishPopup == null) return;
        
        // 使用缩小消失动画
        UIAnimationManager.PopupScaleOutWithFade(digFinishPopup, 0.2f, () => {
            // 动画完成后隐藏弹窗
            digFinishPopup.SetActive(false);
            Debug.Log("[UIAnimationExample] 挖掘完成弹窗关闭完成");
        });
    }
    
    /// <summary>
    /// 显示宝物界面（从下往上移动效果）
    /// </summary>
    public void ShowTreasurePanel()
    {
        if (treasurePanel == null) return;
        
        // 激活面板
        treasurePanel.SetActive(true);
        
        // 使用从下往上移动动画
        UIAnimationManager.SlideUp(treasurePanel, 0.4f, -500f, () => {
            Debug.Log("[UIAnimationExample] 宝物界面显示完成");
        });
    }
    
    /// <summary>
    /// 关闭宝物界面（从上往下移动效果）
    /// </summary>
    public void CloseTreasurePanel()
    {
        if (treasurePanel == null) return;
        
        // 使用从上往下移动动画
        UIAnimationManager.SlideDown(treasurePanel, 0.3f, -500f, () => {
            // 动画完成后隐藏面板
            treasurePanel.SetActive(false);
            Debug.Log("[UIAnimationExample] 宝物界面关闭完成");
        });
    }
    
    /// <summary>
    /// 示例：组合动画效果
    /// </summary>
    public void ShowComplexAnimation()
    {
        if (digFinishPopup == null) return;
        
        // 先淡入
        digFinishPopup.SetActive(true);
        UIAnimationManager.FadeIn(digFinishPopup, 0.2f, 0f, 1f, () => {
            // 淡入完成后放大弹出
            UIAnimationManager.PopupScaleIn(digFinishPopup, 0.3f, 0.8f, 1f, () => {
                Debug.Log("[UIAnimationExample] 复杂动画完成");
            });
        });
    }
    
    private void OnDestroy()
    {
        // 清理按钮事件
        if (showDigFinishButton != null)
            showDigFinishButton.onClick.RemoveListener(ShowDigFinishPopup);
            
        if (showTreasurePanelButton != null)
            showTreasurePanelButton.onClick.RemoveListener(ShowTreasurePanel);
            
        if (closeDigFinishButton != null)
            closeDigFinishButton.onClick.RemoveListener(CloseDigFinishPopup);
            
        if (closeTreasurePanelButton != null)
            closeTreasurePanelButton.onClick.RemoveListener(CloseTreasurePanel);
    }
}
