using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using ItemSystem;

/// <summary>
/// 土地神界面UI - 金币兑换地契（带滑条功能）
/// </summary>
public class LandGodUI : MonoBehaviour
{
    [Header("货币显示")]
    [SerializeField] private TextMeshProUGUI goldAmountText;      // 玩家金币数量
    [SerializeField] private TextMeshProUGUI ingotAmountText;     // 玩家元宝数量
    [SerializeField] private TextMeshProUGUI landDeedAmountText;  // 玩家地契数量
    
    [Header("兑换信息")]
    [SerializeField] private TextMeshProUGUI exchangeRateText;    // 兑换比例显示
    [SerializeField] private TextMeshProUGUI costPreviewText;     // 消费预览
    
    [Header("数量选择")]
    [SerializeField] private Slider quantitySlider;              // 数量滑条
    [SerializeField] private TMP_InputField quantityInputField;  // 数量输入框
    [SerializeField] private Button decreaseButton;              // 减少按钮
    [SerializeField] private Button increaseButton;              // 增加按钮
    [SerializeField] private Button maxButton;                   // 一键最大按钮
    
    [Header("操作按钮")]
    [SerializeField] private Button exchangeButton;              // 兑换按钮
    [SerializeField] private Button backButton;                  // 返回按钮
    
    // 兑换配置从MasterParams加载
    private int _goldToLandDeedRate = 1500;  // 默认值
    
    private int currentExchangeAmount = 1;
    private bool isUpdatingUI = false;  // 防止循环更新
    
    /// <summary>
    /// 从MasterParams加载金币换地契汇率
    /// </summary>
    private void LoadMasterParams()
    {
        try
        {
            string jsonPath = System.IO.Path.Combine(Application.streamingAssetsPath, "Config", "MasterParams.json");
            if (!System.IO.File.Exists(jsonPath))
            {
                Debug.LogWarning($"[LandGodUI] MasterParams.json不存在，使用默认值1500");
                return;
            }
            
            string jsonText = System.IO.File.ReadAllText(jsonPath);
            string wrappedJson = "{\"items\":" + jsonText + "}";
            var wrapper = JsonUtility.FromJson<MasterParamsWrapper>(wrappedJson);
            
            if (wrapper != null && wrapper.items != null)
            {
                foreach (var param in wrapper.items)
                {
                    if (param.Category == "GoldSystem" && param.ParamKey == "goldToLandDeedCost")
                    {
                        _goldToLandDeedRate = (int)param.ParamValue;
                        Debug.Log($"[LandGodUI] 从MasterParams读取: goldToLandDeedCost = {_goldToLandDeedRate}金币/地契");
                        break;
                    }
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[LandGodUI] 加载MasterParams失败: {e.Message}");
        }
    }
    
    // 从配置表获取兑换参数
    private int GetGoldToLandDeedRate()
    {
        return _goldToLandDeedRate;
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
    
    private int GetMinExchangeAmount()
    {
        return ConfigSystem.ConfigManager.Instance?.GetGlobalConfigInt("LandDeedExchangeMinAmount", 1) ?? 1;
    }
    
    private int GetMaxExchangeAmount()
    {
        return ConfigSystem.ConfigManager.Instance?.GetGlobalConfigInt("LandDeedExchangeMaxAmount", 10000) ?? 10000;
    }
    
    private void Start()
    {
        LoadMasterParams();  // 首先加载配置
        InitializeUI();
        RefreshDisplay();
    }
    
    private void InitializeUI()
    {
        // 设置兑换比例显示
        if (exchangeRateText != null)
        {
            int rate = GetGoldToLandDeedRate();
            exchangeRateText.text = $"兑换比例: {rate}金币 = 1地契";
        }
        
        // 初始化滑条
        if (quantitySlider != null)
        {
            int minAmount = GetMinExchangeAmount();
            int maxAmount = GetMaxExchangeAmount();
            quantitySlider.minValue = minAmount;
            quantitySlider.maxValue = maxAmount;
            quantitySlider.value = minAmount;
            quantitySlider.wholeNumbers = true;
            quantitySlider.onValueChanged.AddListener(OnSliderValueChanged);
        }
        
        // 初始化输入框
        if (quantityInputField != null)
        {
            int minAmount = GetMinExchangeAmount();
            quantityInputField.text = minAmount.ToString();
            quantityInputField.contentType = TMP_InputField.ContentType.IntegerNumber;
            quantityInputField.onValueChanged.AddListener(OnInputValueChanged);
            quantityInputField.onEndEdit.AddListener(OnInputEndEdit);
        }
        
        // 绑定按钮事件
        if (decreaseButton != null)
            decreaseButton.onClick.AddListener(OnDecreaseButtonClicked);
        
        if (increaseButton != null)
            increaseButton.onClick.AddListener(OnIncreaseButtonClicked);
        
        if (maxButton != null)
            maxButton.onClick.AddListener(OnMaxButtonClicked);
        
        if (exchangeButton != null)
            exchangeButton.onClick.AddListener(OnExchangeButtonClicked);
        
        if (backButton != null)
            backButton.onClick.AddListener(OnBackButtonClicked);
        
        // 初始化显示
        SetExchangeAmount(GetMinExchangeAmount());
        
        Debug.Log("[LandGodUI] 土地神界面初始化完成");
    }
    
    /// <summary>
    /// 刷新界面显示
    /// </summary>
    private void RefreshDisplay()
    {
        if (DigManager.Instance?.Player == null)
        {
            Debug.LogError("[LandGodUI] DigManager或Player未初始化");
            return;
        }
        
        var player = DigManager.Instance.Player;
        
        // 更新玩家资源显示
        if (goldAmountText != null)
        {
            goldAmountText.text = NumberFormatter.FormatNumber(player.Gold);
        }
        
        if (ingotAmountText != null)
        {
            ingotAmountText.text = NumberFormatter.FormatNumber(player.Ingots);
        }
        
        if (landDeedAmountText != null && ItemManager.Instance != null)
        {
            int landDeedCount = ItemManager.Instance.GetItemQuantity(1); // 地契ID=1
            landDeedAmountText.text = NumberFormatter.FormatNumber(landDeedCount);
        }
        
        // 更新消费预览
        UpdateCostPreview();
    }
    
    /// <summary>
    /// 滑条值改变时调用
    /// </summary>
    private void OnSliderValueChanged(float value)
    {
        if (isUpdatingUI) return;
        
        int intValue = Mathf.RoundToInt(value);
        SetExchangeAmount(intValue);
    }

    /// <summary>
    /// 输入框值改变时调用
    /// </summary>
    private void OnInputValueChanged(string value)
    {
        if (isUpdatingUI) return;
        
        if (int.TryParse(value, out int intValue))
        {
            intValue = Mathf.Clamp(intValue, GetMinExchangeAmount(), GetMaxExchangeAmount());
            SetExchangeAmount(intValue);
        }
    }

    /// <summary>
    /// 输入框编辑结束时调用
    /// </summary>
    private void OnInputEndEdit(string value)
    {
        if (string.IsNullOrEmpty(value) || !int.TryParse(value, out int intValue))
        {
            // 输入无效，重置为当前值
            SetExchangeAmount(currentExchangeAmount);
        }
        else
        {
            intValue = Mathf.Clamp(intValue, GetMinExchangeAmount(), GetMaxExchangeAmount());
            SetExchangeAmount(intValue);
        }
    }

    /// <summary>
    /// 减少按钮点击
    /// </summary>
    private void OnDecreaseButtonClicked()
    {
        int newValue = Mathf.Max(GetMinExchangeAmount(), currentExchangeAmount - 1);
        SetExchangeAmount(newValue);
    }

    /// <summary>
    /// 增加按钮点击
    /// </summary>
    private void OnIncreaseButtonClicked()
    {
        int newValue = Mathf.Min(GetMaxExchangeAmount(), currentExchangeAmount + 1);
        SetExchangeAmount(newValue);
    }

    /// <summary>
    /// 一键最大按钮点击
    /// </summary>
    private void OnMaxButtonClicked()
    {
        int maxAffordable = CalculateMaxAffordableAmount();
        SetExchangeAmount(maxAffordable);
        
        Debug.Log($"[LandGodUI] 一键最大：自动设置为 {maxAffordable} 地契");
    }

    /// <summary>
    /// 计算玩家当前能兑换的最大地契数量
    /// </summary>
    private int CalculateMaxAffordableAmount()
    {
        if (DigManager.Instance?.Player == null)
        {
            Debug.LogWarning("[LandGodUI] Player未初始化，返回最小值");
            return GetMinExchangeAmount();
        }
        
        int playerGold = (int)DigManager.Instance.Player.Gold;
        int exchangeRate = GetGoldToLandDeedRate();
        int maxConfig = GetMaxExchangeAmount();
        
        // 计算玩家金币能兑换的最大数量
        int maxAffordable = playerGold / exchangeRate;
        
        // 限制在配置的最大值和最小值之间
        maxAffordable = Mathf.Clamp(maxAffordable, GetMinExchangeAmount(), maxConfig);
        
        Debug.Log($"[LandGodUI] 计算最大可兑换: 玩家金币={playerGold}, 兑换率={exchangeRate}, 最大可兑换={maxAffordable}");
        
        return maxAffordable;
    }

    /// <summary>
    /// 设置兑换数量（统一更新UI）
    /// </summary>
    private void SetExchangeAmount(int amount)
    {
        currentExchangeAmount = amount;
        isUpdatingUI = true;
        
        // 更新滑条
        if (quantitySlider != null)
            quantitySlider.value = amount;
        
        // 更新输入框
        if (quantityInputField != null)
            quantityInputField.text = amount.ToString();
        
        // 更新消费预览
        UpdateCostPreview();
        
        isUpdatingUI = false;
    }
    
    /// <summary>
    /// 更新消费预览
    /// </summary>
    private void UpdateCostPreview()
    {
        int totalCost = currentExchangeAmount * GetGoldToLandDeedRate();
        
        if (costPreviewText != null)
        {
            // 显示完整的金币数量，不使用格式化
            costPreviewText.text = $"消费: {totalCost}金币";
        }
        
        // 检查是否有足够的金币
        if (exchangeButton != null && DigManager.Instance?.Player != null)
        {
            bool canAfford = DigManager.Instance.Player.Gold >= totalCost;
            exchangeButton.interactable = canAfford;
            
            if (!canAfford && costPreviewText != null)
            {
                costPreviewText.text += " <color=red>(金币不足)</color>";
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
            Debug.LogError("[LandGodUI] 系统未初始化，无法兑换");
            return;
        }
        
        var player = DigManager.Instance.Player;
        int totalCost = currentExchangeAmount * GetGoldToLandDeedRate();
        
        // 检查金币是否足够
        if (player.Gold < totalCost)
        {
            Debug.LogWarning("[LandGodUI] 金币不足，无法兑换");
            // 可以在这里显示提示弹窗
            return;
        }
        
        // 执行兑换
        bool success = DigManager.Instance.SpendGold(totalCost);
        if (success)
        {
            // 添加地契到物品系统
            ItemManager.Instance.AddItem(1, currentExchangeAmount); // 地契ID=1
            
            Debug.Log($"[LandGodUI] 兑换成功: {totalCost}金币 → {currentExchangeAmount}地契");
            
            // 刷新显示
            RefreshDisplay();
            
            // 重置为初始值
            SetExchangeAmount(GetMinExchangeAmount());
        }
        else
        {
            Debug.LogError("[LandGodUI] 金币扣除失败");
        }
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
