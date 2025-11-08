using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using ItemSystem;

/// <summary>
/// 凝练界面UI - 金币兑换淬心髓液
/// </summary>
public class ConcentrationUI : MonoBehaviour
{
    [Header("玩家当前货币显示")]
    [SerializeField] private TextMeshProUGUI playerGoldText;         // 玩家当前拥有的金币数量
    [SerializeField] private TextMeshProUGUI playerIngotText;        // 玩家当前拥有的元宝数量
    
    [Header("兑换信息显示")]
    [SerializeField] private TextMeshProUGUI goldAmountText;         // 金币消耗显示（根据兑换数量变化）
    [SerializeField] private TextMeshProUGUI essenceAmountText;      // 淬心髓液获得显示（根据兑换数量变化）
    
    [Header("中间消费预览")]
    [SerializeField] private TextMeshProUGUI costPreviewText;        // 消费预览文本（如：1000金币 → 1淬心髓液）
    
    [Header("兑换选项")]
    [SerializeField] private Toggle tenToggle;                       // 十连勾选框
    [SerializeField] private Toggle hundredToggle;                   // 百连勾选框
    
    [Header("操作按钮")]
    [SerializeField] private Button exchangeButton;                  // 兑换按钮
    [SerializeField] private Button backButton;                      // 返回按钮
    
    [Header("奖励弹窗")]
    [SerializeField] private GameObject rewardPopupPrefab;           // UniversalRewardPopup预制体
    
    // 兑换配置（从MasterParams加载）
    [Header("兑换配置")]
    private int baseGoldCost = 1000;                                 // 单个淬心髓液的金币成本（从MasterParams加载）
    [SerializeField] private int essenceItemID = 43;                 // 淬心髓液的物品ID（默认下品）
    
    private int currentExchangeAmount = 1;                           // 当前兑换数量（1/10/100）
    
    /// <summary>
    /// 从MasterParams加载金币换淬心髓液汇率
    /// </summary>
    private void LoadMasterParams()
    {
        try
        {
            string jsonPath = System.IO.Path.Combine(Application.streamingAssetsPath, "Config", "MasterParams.json");
            if (!System.IO.File.Exists(jsonPath))
            {
                Debug.LogWarning($"[ConcentrationUI] MasterParams.json不存在，使用默认值1000");
                return;
            }
            
            string jsonText = System.IO.File.ReadAllText(jsonPath);
            string wrappedJson = "{\"items\":" + jsonText + "}";
            var wrapper = JsonUtility.FromJson<MasterParamsWrapper>(wrappedJson);
            
            if (wrapper != null && wrapper.items != null)
            {
                foreach (var param in wrapper.items)
                {
                    if (param.Category == "GoldSystem" && param.ParamKey == "goldToEssenceCost")
                    {
                        baseGoldCost = (int)param.ParamValue;
                        Debug.Log($"[ConcentrationUI] 从MasterParams读取: goldToEssenceCost = {baseGoldCost}金币/淬心髓液");
                        break;
                    }
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[ConcentrationUI] 加载MasterParams失败: {e.Message}");
        }
    }
    
    [System.Serializable]
    private class MasterParam
    {
        public string Category;
        public string ParamKey;
        public float ParamValue;
    }
    
    [System.Serializable]
    private class MasterParamsWrapper
    {
        public MasterParam[] items;
    }
    
    private void Start()
    {
        LoadMasterParams();  // 首先加载配置
        InitializeUI();
        RefreshDisplay();
    }
    
    private void InitializeUI()
    {
        // 初始化Toggle并设置颜色
        if (tenToggle != null)
        {
            tenToggle.isOn = false;
            tenToggle.onValueChanged.AddListener(OnTenToggleChanged);
        }
        
        if (hundredToggle != null)
        {
            hundredToggle.isOn = false;
            hundredToggle.onValueChanged.AddListener(OnHundredToggleChanged);
        }
        
        // 绑定按钮事件
        if (exchangeButton != null)
            exchangeButton.onClick.AddListener(OnExchangeButtonClicked);
        
        if (backButton != null)
            backButton.onClick.AddListener(OnBackButtonClicked);
        
        // 设置初始兑换数量
        currentExchangeAmount = 1;
        
        Debug.Log("[ConcentrationUI] 凝练界面初始化完成");
    }
    
    private void Update()
    {
        // 实时更新玩家货币显示
        UpdatePlayerCurrency();
        
        // 实时更新Toggle颜色
        UpdateToggleColors();
    }
    
    /// <summary>
    /// 更新Toggle颜色（根据选中状态）
    /// </summary>
    private void UpdateToggleColors()
    {
        // 更新十连Toggle颜色
        if (tenToggle != null)
        {
            var tenBg = tenToggle.targetGraphic;
            if (tenBg != null)
            {
                tenBg.color = tenToggle.isOn 
                    ? new Color(0.2f, 0.8f, 0.2f, 1f)  // 绿色（选中）
                    : new Color(0.5f, 0.5f, 0.5f, 1f); // 灰色（未选中）
            }
        }
        
        // 更新百连Toggle颜色
        if (hundredToggle != null)
        {
            var hundredBg = hundredToggle.targetGraphic;
            if (hundredBg != null)
            {
                hundredBg.color = hundredToggle.isOn 
                    ? new Color(0.2f, 0.8f, 0.2f, 1f)  // 绿色（选中）
                    : new Color(0.5f, 0.5f, 0.5f, 1f); // 灰色（未选中）
            }
        }
    }
    
    /// <summary>
    /// 刷新界面显示
    /// </summary>
    private void RefreshDisplay()
    {
        UpdatePlayerCurrency();
        UpdateExchangeDisplay();
    }
    
    /// <summary>
    /// 更新玩家当前货币显示
    /// </summary>
    private void UpdatePlayerCurrency()
    {
        if (DigManager.Instance?.Player == null)
        {
            Debug.LogError("[ConcentrationUI] DigManager或Player未初始化");
            return;
        }
        
        var player = DigManager.Instance.Player;
        
        // 更新玩家当前金币显示
        if (playerGoldText != null)
        {
            playerGoldText.text = NumberFormatter.FormatNumber(player.Gold);
        }
        
        // 更新玩家当前元宝显示
        if (playerIngotText != null)
        {
            playerIngotText.text = NumberFormatter.FormatNumber(player.Ingots);
        }
    }
    
    /// <summary>
    /// 十连Toggle改变
    /// </summary>
    private void OnTenToggleChanged(bool isOn)
    {
        if (isOn)
        {
            // 取消百连
            if (hundredToggle != null)
                hundredToggle.isOn = false;
            
            currentExchangeAmount = 10;
            UpdateExchangeDisplay();
            
            Debug.Log("[ConcentrationUI] 切换到十连");
        }
        else if (!hundredToggle.isOn)
        {
            // 如果两个都不勾选，回到单次
            currentExchangeAmount = 1;
            UpdateExchangeDisplay();
        }
    }
    
    /// <summary>
    /// 百连Toggle改变
    /// </summary>
    private void OnHundredToggleChanged(bool isOn)
    {
        if (isOn)
        {
            // 取消十连
            if (tenToggle != null)
                tenToggle.isOn = false;
            
            currentExchangeAmount = 100;
            UpdateExchangeDisplay();
            
            Debug.Log("[ConcentrationUI] 切换到百连");
        }
        else if (!tenToggle.isOn)
        {
            // 如果两个都不勾选，回到单次
            currentExchangeAmount = 1;
            UpdateExchangeDisplay();
        }
    }
    
    /// <summary>
    /// 更新兑换显示
    /// </summary>
    private void UpdateExchangeDisplay()
    {
        int totalCost = currentExchangeAmount * baseGoldCost;
        
        // 更新顶部金币消耗显示
        if (goldAmountText != null)
        {
            goldAmountText.text = NumberFormatter.FormatNumber(totalCost);
        }
        
        // 更新顶部淬心髓液获得显示
        if (essenceAmountText != null)
        {
            essenceAmountText.text = NumberFormatter.FormatNumber(currentExchangeAmount);
        }
        
        // 更新中间消费预览
        if (costPreviewText != null)
        {
            costPreviewText.text = $"{NumberFormatter.FormatNumber(totalCost)}";
        }
        
        // 检查是否有足够的金币
        if (exchangeButton != null && DigManager.Instance?.Player != null)
        {
            bool canAfford = DigManager.Instance.Player.Gold >= totalCost;
            exchangeButton.interactable = canAfford;
            
            if (!canAfford && costPreviewText != null)
            {
                costPreviewText.text = $"{NumberFormatter.FormatNumber(totalCost)}";
            }
        }
    }
    
    /// <summary>
    /// 兑换按钮点击
    /// </summary>
    private void OnExchangeButtonClicked()
    {
        if (DigManager.Instance?.Player == null || ItemManager.Instance == null)
        {
            Debug.LogError("[ConcentrationUI] 系统未初始化，无法兑换");
            return;
        }
        
        var player = DigManager.Instance.Player;
        int totalCost = currentExchangeAmount * baseGoldCost;
        
        // 检查金币是否足够
        if (player.Gold < totalCost)
        {
            Debug.LogWarning("[ConcentrationUI] 金币不足，无法兑换");
            return;
        }
        
        // 执行兑换
        bool success = DigManager.Instance.SpendGold(totalCost);
        if (success)
        {
            // 添加淬心髓液到物品系统
            ItemManager.Instance.AddItem(essenceItemID, currentExchangeAmount);
            
            Debug.Log($"[ConcentrationUI] 兑换成功: {totalCost}金币 → {currentExchangeAmount}个淬心髓液");
            
            // 刷新显示（包括玩家当前货币）
            RefreshDisplay();
            
            // 显示奖励弹窗
            ShowRewardPopup();
            
            // 重置Toggle
            ResetToggles();
        }
        else
        {
            Debug.LogError("[ConcentrationUI] 金币扣除失败");
        }
    }
    
    /// <summary>
    /// 显示奖励弹窗 - 使用全局RewardPopupManager
    /// </summary>
    private void ShowRewardPopup()
    {
        // 使用新的全局奖励弹窗管理器
        RewardPopupManager.ShowSingleItemReward(essenceItemID, currentExchangeAmount, "恭喜获得");
        
        Debug.Log($"[ConcentrationUI] 调用RewardPopupManager显示奖励: 淬心髓液 x{currentExchangeAmount}");
    }
    
    /// <summary>
    /// 重置Toggle到初始状态
    /// </summary>
    private void ResetToggles()
    {
        if (tenToggle != null)
            tenToggle.isOn = false;
        
        if (hundredToggle != null)
            hundredToggle.isOn = false;
        
        currentExchangeAmount = 1;
        UpdateExchangeDisplay();
    }
    
    /// <summary>
    /// 返回按钮点击
    /// </summary>
    private void OnBackButtonClicked()
    {
        // 返回主界面
        SceneManager.LoadScene("主界面");
    }
    
    /// <summary>
    /// 外部调用：刷新界面
    /// </summary>
    public void OnEnable()
    {
        RefreshDisplay();
    }
}
