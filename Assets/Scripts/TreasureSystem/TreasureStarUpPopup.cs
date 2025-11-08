using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ItemSystem;

/// <summary>
/// 宝物升星弹窗
/// </summary>
public class TreasureStarUpPopup : MonoBehaviour
{
    [Header("UI引用")]
    [SerializeField] private TextMeshProUGUI currentStarText;   // 当前星级文本
    [SerializeField] private TextMeshProUGUI nextStarText;      // 下一星级文本
    [SerializeField] private TextMeshProUGUI currentIncomeText; // 当前赚金速度
    [SerializeField] private TextMeshProUGUI nextIncomeText;    // 下一星赚金速度
    [SerializeField] private TextMeshProUGUI currentValueText;  // 当前价值
    [SerializeField] private TextMeshProUGUI nextValueText;     // 下一星价值
    
    [Header("道具显示")]
    [SerializeField] private Image essenceImage;               // 宝物灵魄图标
    [SerializeField] private TextMeshProUGUI essenceText;      // 宝物灵魄数量
    [SerializeField] private Image universalImage;             // 太初宝核图标
    [SerializeField] private TextMeshProUGUI universalText;    // 太初宝核数量
    
    [Header("按钮")]
    [SerializeField] private Button starUpButton;              // 升星按钮
    [SerializeField] private Toggle useUniversalToggle;        // "使用太初宝核"开关
    
    [Header("确认弹窗")]
    [SerializeField] private TreasureStarUpConfirmPopup confirmPopup; // 确认弹窗
    
    private TreasureInstance _currentTreasure;
    private int _essenceItemID;      // 宝物灵魄ItemID
    private int _universalItemID = 60; // 太初宝核ItemID
    private int _requiredPoints;     // 升星所需点数
    
    private int _ownedEssence;       // 拥有的宝物灵魄数量
    private int _ownedUniversal;     // 拥有的太初宝核数量
    private bool _useUniversal;      // 是否使用太初宝核
    
    void Awake()
    {
        // 绑定按钮事件
        if (starUpButton != null)
            starUpButton.onClick.AddListener(OnStarUpClicked);
        
        // 绑定Toggle事件
        if (useUniversalToggle != null)
            useUniversalToggle.onValueChanged.AddListener(OnToggleChanged);
    }
    
    void OnEnable()
    {
        // 订阅宝物升级事件
        TreasureUpgradeManager.OnTreasureUpgraded += OnTreasureUpgradedEvent;
    }
    
    void OnDisable()
    {
        // 取消订阅
        TreasureUpgradeManager.OnTreasureUpgraded -= OnTreasureUpgradedEvent;
    }
    
    /// <summary>
    /// 宝物升级事件回调（用于刷新UI）
    /// </summary>
    void OnTreasureUpgradedEvent(TreasureInstance treasure)
    {
        // 只刷新当前正在显示的宝物
        if (treasure == _currentTreasure)
        {
            Debug.Log($"[TreasureStarUpPopup] 收到升级事件，刷新UI");
            RefreshUI();
        }
    }
    
    /// <summary>
    /// 设置宝物并刷新升星面板（统一命名规范）
    /// </summary>
    public void SetTreasure(TreasureInstance treasure)
    {
        if (treasure == null)
        {
            Debug.LogError("[TreasureStarUpPopup] treasure为空！");
            return;
        }
        
        _currentTreasure = treasure;
        _essenceItemID = treasure.GetEssenceItemID();
        _requiredPoints = treasure.GetRequiredProgressForNextStar();
        
        // 获取道具数量
        _ownedEssence = ItemManager.Instance?.GetItemAmount(_essenceItemID) ?? 0;
        _ownedUniversal = ItemManager.Instance?.GetItemAmount(_universalItemID) ?? 0;
        
        // 初始化Toggle状态
        _useUniversal = useUniversalToggle != null && useUniversalToggle.isOn;
        
        Debug.Log($"[TreasureStarUpPopup] 升星面板：{treasure.Template.treasureName}");
        Debug.Log($"[TreasureStarUpPopup] 当前星级：{treasure.Star}星，升星需要：{_requiredPoints}点");
        Debug.Log($"[TreasureStarUpPopup] 拥有灵魄：{_ownedEssence}，拥有太初宝核：{_ownedUniversal}");
        
        RefreshUI();
    }
    
    /// <summary>
    /// 刷新UI显示
    /// </summary>
    void RefreshUI()
    {
        if (_currentTreasure == null) return;
        
        // 保存原始星级，用于临时模拟
        int originalStar = _currentTreasure.Star;
        
        // 1. 显示当前星级和下一星级
        int currentStar = _currentTreasure.Star;
        int nextStar = currentStar + 1;
        bool isMaxStar = currentStar >= 20; // 🔧 修复：检查是否已满星
        
        if (currentStarText != null)
        {
            currentStarText.text = $"{currentStar}星";
            currentStarText.color = _currentTreasure.GetStarColor();
        }
        
        if (nextStarText != null)
        {
            if (isMaxStar)
            {
                // 🔧 修复：满星显示"已满星"
                nextStarText.text = "已满星";
                nextStarText.color = Color.yellow;
            }
            else
            {
                // 临时模拟下一星级
                _currentTreasure.Star = nextStar;
                nextStarText.text = $"{nextStar}星";
                nextStarText.color = _currentTreasure.GetStarColor();
                _currentTreasure.Star = originalStar; // 恢复
            }
        }

        // 2. 显示赚金速度（分成2个Text组件）
        float currentIncome = _currentTreasure.GetTreasureIncome_WithoutShowcase();
        
        if (currentIncomeText != null)
        {
            currentIncomeText.text = $"{currentIncome:F1}/秒";
        }
        
        if (nextIncomeText != null)
        {
            if (isMaxStar)
            {
                nextIncomeText.text = "已满星";
            }
            else
            {
                // 临时模拟升星后的金币速度
                _currentTreasure.Star = nextStar;
                float nextIncome = _currentTreasure.GetTreasureIncome_WithoutShowcase();
                _currentTreasure.Star = originalStar; // 恢复
                nextIncomeText.text = $"{nextIncome:F1}/秒";
            }
        }
        
        // 3. 显示价值（分成2个Text组件）
        int currentValue = _currentTreasure.GetActualValue();
        
        if (currentValueText != null)
        {
            currentValueText.text = $"{currentValue}";
        }
        
        if (nextValueText != null)
        {
            if (isMaxStar)
            {
                nextValueText.text = "已满星";
            }
            else
            {
                // 临时模拟升星后的价值
                _currentTreasure.Star = nextStar;
                int nextValue = _currentTreasure.GetActualValue();
                _currentTreasure.Star = originalStar; // 恢复
                nextValueText.text = $"{nextValue}";
            }
        }
        
        // 5. 显示道具信息和状态
        RefreshItemDisplay();
    }
    
    /// <summary>
    /// 刷新道具显示
    /// </summary>
    void RefreshItemDisplay()
    {
        // 检查是否已满星
        bool isMaxStar = _currentTreasure.Star >= 20;
        
        // 检查是否拥有宝物
        bool ownsTreasure = DigManager.Instance?.Player?.Inventory?.Contains(_currentTreasure) ?? false;
        
        // 判断是否可以升星
        bool canStarUp;
        Color essenceColor;
        Color universalColor;
        
        if (_useUniversal)
        {
            // 勾选：灵魄+太初宝核总数 >= 需求
            int totalOwned = _ownedEssence + _ownedUniversal;
            bool hasEnough = totalOwned >= _requiredPoints;
            canStarUp = !isMaxStar && ownsTreasure && hasEnough;
            
            // 都变红或都变绿
            essenceColor = hasEnough ? Color.green : Color.red;
            universalColor = hasEnough ? Color.green : Color.red;
        }
        else
        {
            // 未勾选：只看灵魄是否足够
            bool hasEnough = _ownedEssence >= _requiredPoints;
            canStarUp = !isMaxStar && ownsTreasure && hasEnough;
            
            // 灵魄：够=绿，不够=红
            essenceColor = hasEnough ? Color.green : Color.red;
            // 太初宝核：灰色
            universalColor = Color.gray;
        }
        
        // 设置升星按钮状态
        if (starUpButton != null)
        {
            starUpButton.interactable = canStarUp;
        }
        
        // 显示道具数量：拥有量/需求量
        if (essenceText != null)
        {
            essenceText.text = $"{_ownedEssence}/{_requiredPoints}";
            essenceText.color = essenceColor;
        }
        
        if (universalText != null)
        {
            universalText.text = $"{_ownedUniversal}/{_requiredPoints}";
            universalText.color = universalColor;
        }
        
        // 加载道具图标
        LoadItemIcons();
        
        Debug.Log($"[TreasureStarUpPopup] 是否拥有: {ownsTreasure}, 灵魄: {_ownedEssence}/{_requiredPoints}, 太初宝核: {_ownedUniversal}/{_requiredPoints}, 使用太初宝核: {_useUniversal}, 可升星: {canStarUp}");
    }
    
    /// <summary>
    /// 加载道具图标
    /// </summary>
    void LoadItemIcons()
    {
        // 加载宝物灵魄图标（使用宝物自身图标）
        if (essenceImage != null && _currentTreasure != null && _currentTreasure.Template != null)
        {
            if (_currentTreasure.Template.FullSprite != null)
            {
                essenceImage.sprite = _currentTreasure.Template.FullSprite;
            }
        }
        
        // 加载太初宝核图标
        if (universalImage != null)
        {
            var universalItem = ItemManager.Instance?.GetItemConfig(_universalItemID);
            if (universalItem != null && !string.IsNullOrEmpty(universalItem.IconPath))
            {
                Debug.Log($"[TreasureStarUpPopup] 开始加载太初宝核图标: {universalItem.IconPath}");
                
                // 使用Addressables加载
                UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(universalItem.IconPath).Completed += handle =>
                {
                    if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                    {
                        universalImage.sprite = handle.Result;
                        Debug.Log($"[TreasureStarUpPopup] 太初宝核图标加载成功");
                    }
                    else
                    {
                        Debug.LogWarning($"[TreasureStarUpPopup] 太初宝核图标加载失败: {universalItem.IconPath}");
                    }
                };
            }
            else
            {
                Debug.LogWarning($"[TreasureStarUpPopup] 道具ID {_universalItemID} 的IconPath为空或未找到配置");
            }
        }
    }
    
    /// <summary>
    /// 点击升星按钮
    /// </summary>
    void OnStarUpClicked()
    {
        if (_currentTreasure == null) return;
        
        int useEssence = 0;
        int useUniversal = 0;
        
        if (_useUniversal)
        {
            // 勾选：优先灵魄，不足用太初宝核
            useEssence = Mathf.Min(_ownedEssence, _requiredPoints);
            useUniversal = Mathf.Max(0, _requiredPoints - useEssence);
        }
        else
        {
            // 未勾选：只用灵魄
            if (_ownedEssence >= _requiredPoints)
            {
                useEssence = _requiredPoints;
                useUniversal = 0;
            }
            else
            {
                Debug.LogWarning("[TreasureStarUpPopup] 灵魄数量不足！");
                return;
            }
        }
        
        Debug.Log($"[TreasureStarUpPopup] 升星按钮点击：需要{_requiredPoints}点，灵魄{useEssence}，太初宝核{useUniversal}");
        
        // 显示确认弹窗
        if (confirmPopup != null)
        {
            confirmPopup.Show(_currentTreasure, useEssence, useUniversal, _essenceItemID, _universalItemID, OnConfirmStarUp);
        }
        else
        {
            Debug.LogError("[TreasureStarUpPopup] confirmPopup未设置！");
        }
    }
    
    /// <summary>
    /// 确认升星回调
    /// </summary>
    void OnConfirmStarUp(bool success)
    {
        if (success)
        {
            // 刷新道具数量（从玩家数据中重新读取）
            _ownedEssence = ItemManager.Instance?.GetItemAmount(_essenceItemID) ?? 0;
            _ownedUniversal = ItemManager.Instance?.GetItemAmount(_universalItemID) ?? 0;
            _requiredPoints = _currentTreasure.GetRequiredProgressForNextStar();
            
            Debug.Log($"[TreasureStarUpPopup] 刷新后道具数量 - 灵魄: {_ownedEssence}, 太初宝核: {_ownedUniversal}, 下次升星需要: {_requiredPoints}");
            
            // UI会通过事件订阅自动刷新（OnTreasureUpgradedEvent）
            
            // 如果已经满星，提示玩家
            if (_currentTreasure.Star >= 20)
            {
                Debug.Log("[TreasureStarUpPopup] 🎉 宝物已达满星20星！");
            }
        }
    }
    
    /// <summary>
    /// Toggle切换回调
    /// </summary>
    void OnToggleChanged(bool isOn)
    {
        _useUniversal = isOn;
        Debug.Log($"[TreasureStarUpPopup] Toggle状态变更：使用太初宝核 = {isOn}");
        RefreshItemDisplay();  // 刷新按钮状态和道具颜色
    }
}
