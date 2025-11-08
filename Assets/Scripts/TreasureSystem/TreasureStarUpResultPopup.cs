using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 宝物升星结果弹窗
/// </summary>
public class TreasureStarUpResultPopup : MonoBehaviour
{
    [Header("UI引用")]
    [SerializeField] private Image treasureImage;              // 宝物图标
    [SerializeField] private TextMeshProUGUI titleText;        // 标题文本
    [SerializeField] private TextMeshProUGUI starChangeText;   // 星级变化文本
    [SerializeField] private TextMeshProUGUI incomeChangeText; // 金币速度变化
    [SerializeField] private TextMeshProUGUI valueChangeText;  // 价值变化
    [SerializeField] private Button backgroundButton;          // 背景按钮（点击关闭）
    
    void Awake()
    {
        // 绑定背景按钮（点击任意处关闭）
        if (backgroundButton != null)
            backgroundButton.onClick.AddListener(OnCloseClicked);
    }
    
    /// <summary>
    /// 显示结果弹窗
    /// </summary>
    public void Show(TreasureInstance treasure, int oldStar, int newStar, float oldIncome, float newIncome, int oldValue, int newValue)
    {
        Debug.Log($"[TreasureStarUpResultPopup] Show()方法被调用");
        Debug.Log($"[TreasureStarUpResultPopup] 参数：{oldStar}星 → {newStar}星, 金币速度: {oldIncome:F1} → {newIncome:F1}, 价值: {oldValue} → {newValue}");
        
        if (treasure == null)
        {
            Debug.LogError("[TreasureStarUpResultPopup] ❌ treasure为空！");
            return;
        }
        
        Debug.Log($"[TreasureStarUpResultPopup] 宝物: {treasure.Template?.treasureName}");
        
        // 1. 显示标题
        if (titleText != null)
        {
            titleText.text = "升星成功！";
            titleText.color = new Color(0.132f,0.132f,0.132f,1);
        }
        
        // 2. 显示宝物图标
        if (treasureImage != null && treasure.Template != null)
        {
            if (treasure.Template.FullSprite != null)
            {
                treasureImage.sprite = treasure.Template.FullSprite;
            }
        }
        
        // 3. 显示星级变化
        if (starChangeText != null)
        {
            starChangeText.text = $"{oldStar}星 → {newStar}星";
            starChangeText.color = treasure.GetStarColor();
        }
        
        // 4. 显示金币速度变化
        if (incomeChangeText != null)
        {
            incomeChangeText.text = $"宝物金币速度：{oldIncome:F1} → {newIncome:F1}";
            
            // 如果有提升，显示绿色
            if (newIncome > oldIncome)
            {
                incomeChangeText.color = Color.green;
            }
        }
        
        // 5. 显示价值变化
        if (valueChangeText != null)
        {
            valueChangeText.text = $"宝物价值：{oldValue} → {newValue}";
            
            // 如果有提升，显示绿色
            if (newValue > oldValue)
            {
                valueChangeText.color = Color.green;
            }
        }
        
        // 激活弹窗
        Debug.Log($"[TreasureStarUpResultPopup] 准备激活GameObject，当前状态: {gameObject.activeSelf}");
        gameObject.SetActive(true);
        Debug.Log($"[TreasureStarUpResultPopup] ✅ GameObject已激活，当前状态: {gameObject.activeSelf}");
    }
    
    /// <summary>
    /// 关闭弹窗
    /// </summary>
    void OnCloseClicked()
    {
        gameObject.SetActive(false);
    }
}

