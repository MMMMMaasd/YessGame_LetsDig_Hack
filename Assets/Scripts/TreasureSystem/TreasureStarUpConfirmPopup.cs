using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ItemSystem;
using System;

/// <summary>
/// 宝物升星确认弹窗
/// </summary>
public class TreasureStarUpConfirmPopup : MonoBehaviour
{
    [Header("UI引用")]
    [SerializeField] private TextMeshProUGUI messageText;      // 提示信息
    [SerializeField] private Button confirmButton;             // 确认按钮
    [SerializeField] private Button cancelButton;              // 取消按钮
    [SerializeField] private Color textColor;       // 文本颜色：222222
    
    [Header("结果弹窗")]
    [SerializeField] private TreasureStarUpResultPopup resultPopup; // 结果弹窗
    
    private TreasureInstance _treasure;
    private int _useEssence;
    private int _useUniversal;
    private int _essenceItemID;
    private int _universalItemID;
    private Action<bool> _callback;
    
    void Awake()
    {
        // 绑定按钮事件
        if (confirmButton != null)
            confirmButton.onClick.AddListener(OnConfirmClicked);
        
        if (cancelButton != null)
            cancelButton.onClick.AddListener(OnCancelClicked);
    }
    
    /// <summary>
    /// 显示确认弹窗
    /// </summary>
    public void Show(TreasureInstance treasure, int useEssence, int useUniversal, int essenceItemID, int universalItemID, Action<bool> callback)
    {
        _treasure = treasure;
        _useEssence = useEssence;
        _useUniversal = useUniversal;
        _essenceItemID = essenceItemID;
        _universalItemID = universalItemID;
        _callback = callback;
        
        // 设置提示信息
        SetMessage();
        
        gameObject.SetActive(true);
    }
    
    /// <summary>
    /// 设置提示信息
    /// </summary>
    void SetMessage()
    {
        if (messageText == null) return;
        
        string treasureName = _treasure?.Template?.treasureName ?? "未知宝物";
        
        // 检查道具数量是否足够
        int ownedEssence = ItemManager.Instance?.GetItemAmount(_essenceItemID) ?? 0;
        int ownedUniversal = ItemManager.Instance?.GetItemAmount(_universalItemID) ?? 0;
        
        if (_useEssence > ownedEssence || _useUniversal > ownedUniversal)
        {
            // Case 1: 道具数量不足
            messageText.text = $"{treasureName}灵魄和太初宝核数量不足";
            messageText.color = Color.red;
            
            if (confirmButton != null)
                confirmButton.interactable = false;
        }
        else if (_useUniversal > 0 && _useEssence > 0)
        {
            // Case 2: 需要灵魄和太初宝核
            messageText.text = $"是否花费{_useEssence}个{treasureName}灵魄和{_useUniversal}枚太初宝核进行升星？";
            messageText.color = textColor;
            
            if (confirmButton != null)
                confirmButton.interactable = true;
        }
        else if (_useUniversal > 0)
        {
            // Case 3: 只需要太初宝核
            messageText.text = $"是否花费{_useUniversal}枚太初宝核进行升星？";
            messageText.color = textColor;
            
            if (confirmButton != null)
                confirmButton.interactable = true;
        }
        else
        {
            // Case 4: 只需要灵魄
            messageText.text = $"是否花费{_useEssence}个{treasureName}灵魄进行升星？";
            messageText.color = textColor;
            
            if (confirmButton != null)
                confirmButton.interactable = true;
        }
    }
    
    /// <summary>
    /// 点击确认按钮
    /// </summary>
    void OnConfirmClicked()
    {
        if (_treasure == null)
        {
            Debug.LogError("[TreasureStarUpConfirmPopup] treasure为空！");
            return;
        }
        
        // 再次检查道具数量
        int ownedEssence = ItemManager.Instance?.GetItemAmount(_essenceItemID) ?? 0;
        int ownedUniversal = ItemManager.Instance?.GetItemAmount(_universalItemID) ?? 0;
        
        if (_useEssence > ownedEssence || _useUniversal > ownedUniversal)
        {
            Debug.LogWarning("[TreasureStarUpConfirmPopup] 道具数量不足！");
            OnCancelClicked();
            return;
        }
        
        // 记录升星前的数据
        int oldStar = _treasure.Star;
        float oldIncome = _treasure.GetTreasureIncome_WithoutShowcase();
        int oldValue = _treasure.GetActualValue();
        
        // 调用TreasureUpgradeManager执行升星逻辑
        bool success = TreasureUpgradeManager.Instance.TryUpgradeStar(
            _treasure, 
            _useEssence, 
            _useUniversal, 
            _essenceItemID, 
            _universalItemID
        );
        
        if (!success)
        {
            Debug.LogError("[TreasureStarUpConfirmPopup] 升星失败！");
            OnCancelClicked();
            return;
        }
        
        // 记录升星后的数据
        int newStar = _treasure.Star;
        float newIncome = _treasure.GetTreasureIncome_WithoutShowcase();
        int newValue = _treasure.GetActualValue();
        
        Debug.Log($"[TreasureStarUpConfirmPopup] 金币速度：{oldIncome:F1} → {newIncome:F1}");
        Debug.Log($"[TreasureStarUpConfirmPopup] 宝物价值：{oldValue} → {newValue}");
        
        // 关闭确认弹窗（先关闭，再显示结果弹窗）
        gameObject.SetActive(false);
        Debug.Log($"[TreasureStarUpConfirmPopup] 确认弹窗已关闭");
        
        // 显示结果弹窗
        if (resultPopup != null)
        {
            Debug.Log($"[TreasureStarUpConfirmPopup] 准备显示结果弹窗...");
            resultPopup.Show(_treasure, oldStar, newStar, oldIncome, newIncome, oldValue, newValue);
            Debug.Log($"[TreasureStarUpConfirmPopup] ✅ 结果弹窗Show()已调用");
        }
        else
        {
            Debug.LogError("[TreasureStarUpConfirmPopup] ❌ resultPopup未设置！请在Inspector中设置Result Popup参数！");
        }
        
        // 回调
        _callback?.Invoke(true);
    }
    
    /// <summary>
    /// 点击取消按钮
    /// </summary>
    void OnCancelClicked()
    {
        gameObject.SetActive(false);
        _callback?.Invoke(false);
    }
}
