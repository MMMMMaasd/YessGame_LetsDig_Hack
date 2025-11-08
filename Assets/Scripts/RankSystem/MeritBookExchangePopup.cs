using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ItemSystem;

namespace RankSystem
{
    /// <summary>
    /// 功德簿兑换弹窗（滑动条版本）
    /// 通过滑动条选择兑换数量
    /// </summary>
    public class MeritBookExchangePopup : MonoBehaviour
    {
        [Header("UI组件 - 显示")]
        [SerializeField] private Image meritBookIcon;              // 功德簿图标
        [SerializeField] private TextMeshProUGUI currentMeritText; // 当前功德（仅数字）
        [SerializeField] private TextMeshProUGUI ownedCountText;   // 拥有数量（"拥有：XX"）
        
        [Header("UI组件 - 滑动条")]
        [SerializeField] private Slider exchangeSlider;            // 兑换数量滑动条
        [SerializeField] private TextMeshProUGUI sliderValueText;  // 滑动条上方文本（"当前/总数"）
        [SerializeField] private Button decreaseButton;            // "-" 按钮
        [SerializeField] private Button increaseButton;            // "+" 按钮
        
        [Header("操作按钮")]
        [SerializeField] private Button exchangeButton;            // 兑换按钮
        [SerializeField] private Button closeButton;               // 关闭按钮
        
        [Header("配置")]
        [SerializeField] private int meritBookItemID = 14;         // 功德簿物品ID
        [SerializeField] private int meritBookValue = 50;          // 1个功德簿=50功德值
        
        // 私有变量
        private int _currentSelectedCount = 0;  // 当前选择的兑换数量
        private int _maxAvailableCount = 0;     // 最大可用数量
        
        void Start()
        {
            InitializeUI();
        }
        
        void OnEnable()
        {
            RefreshDisplay();
        }
        
        /// <summary>
        /// 初始化UI
        /// </summary>
        void InitializeUI()
        {
            // 绑定按钮事件
            if (exchangeButton != null)
                exchangeButton.onClick.AddListener(OnExchangeButtonClick);
            
            if (closeButton != null)
                closeButton.onClick.AddListener(OnCloseButtonClick);
            
            if (decreaseButton != null)
                decreaseButton.onClick.AddListener(OnDecreaseButtonClick);
            
            if (increaseButton != null)
                increaseButton.onClick.AddListener(OnIncreaseButtonClick);
            
            // 绑定滑动条事件
            if (exchangeSlider != null)
            {
                exchangeSlider.onValueChanged.AddListener(OnSliderValueChanged);
            }
            
            // 加载功德簿图标
            LoadMeritBookIcon();
            
            RefreshDisplay();
        }
        
        /// <summary>
        /// 加载功德簿图标
        /// </summary>
        void LoadMeritBookIcon()
        {
            if (meritBookIcon == null) return;
            
            // 从ItemConfig获取图标路径
            var itemConfig = ConfigSystem.ConfigManager.Instance?.GetItemConfig(meritBookItemID);
            if (itemConfig != null && !string.IsNullOrEmpty(itemConfig.IconPath))
            {
                // 使用Addressables加载图标
                UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(itemConfig.IconPath).Completed += (handle) =>
                {
                    if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                    {
                        if (meritBookIcon != null)
                        {
                            meritBookIcon.sprite = handle.Result;
                            Debug.Log($"[MeritBookExchangePopup] 成功加载功德簿图标: {itemConfig.IconPath}");
                        }
                    }
                    else
                    {
                        Debug.LogWarning($"[MeritBookExchangePopup] 加载功德簿图标失败: {itemConfig.IconPath}");
                    }
                };
            }
            else
            {
                Debug.LogWarning($"[MeritBookExchangePopup] 未找到功德簿图标配置，ItemID: {meritBookItemID}");
            }
        }
        
        /// <summary>
        /// 刷新界面显示
        /// </summary>
        void RefreshDisplay()
        {
            if (DigManager.Instance?.Player == null || ItemManager.Instance == null)
            {
                Debug.LogWarning("[MeritBookExchangePopup] 系统未初始化");
                return;
            }
            
            // 获取当前功德（仅数字）
            long currentMerit = DigManager.Instance.Player.Merit;
            
            // 获取拥有的功德簿数量
            _maxAvailableCount = ItemManager.Instance.GetItemQuantity(meritBookItemID);
            
            // 更新当前功德显示（仅数字）
            if (currentMeritText != null)
                currentMeritText.text = currentMerit.ToString();
            
            // 更新拥有数量显示
            if (ownedCountText != null)
                ownedCountText.text = $"拥有：{_maxAvailableCount}";
            
            // 更新滑动条
            UpdateSlider();
            
            // 更新按钮状态
            UpdateButtonStates();
        }
        
        /// <summary>
        /// 更新滑动条
        /// </summary>
        void UpdateSlider()
        {
            if (exchangeSlider == null) return;
            
            if (_maxAvailableCount <= 0)
            {
                // 没有功德簿
                exchangeSlider.minValue = 0;
                exchangeSlider.maxValue = 0;
                exchangeSlider.value = 0;
                exchangeSlider.interactable = false;
                _currentSelectedCount = 0;
            }
            else
            {
                // 有功德簿
                exchangeSlider.minValue = 1;
                exchangeSlider.maxValue = _maxAvailableCount;
                exchangeSlider.wholeNumbers = true; // 确保只能选择整数
                exchangeSlider.interactable = true;
                
                // 如果当前选择的数量超过最大值，重置为最大值
                if (_currentSelectedCount > _maxAvailableCount)
                    _currentSelectedCount = _maxAvailableCount;
                else if (_currentSelectedCount < 1)
                    _currentSelectedCount = 1;
                
                exchangeSlider.value = _currentSelectedCount;
            }
            
            // 更新滑动条上方文本
            UpdateSliderValueText();
        }
        
        /// <summary>
        /// 更新滑动条数值文本
        /// </summary>
        void UpdateSliderValueText()
        {
            if (sliderValueText == null) return;
            
            if (_maxAvailableCount <= 0)
            {
                sliderValueText.text = "0/0";
            }
            else
            {
                sliderValueText.text = $"{_currentSelectedCount}/{_maxAvailableCount}";
            }
        }
        
        /// <summary>
        /// 更新按钮状态
        /// </summary>
        void UpdateButtonStates()
        {
            // 减少按钮：当前选择 > 1 且有功德簿时可用
            if (decreaseButton != null)
                decreaseButton.interactable = (_currentSelectedCount > 1 && _maxAvailableCount > 0);
            
            // 增加按钮：当前选择 < 最大值时可用
            if (increaseButton != null)
                increaseButton.interactable = (_currentSelectedCount < _maxAvailableCount && _maxAvailableCount > 0);
            
            // 兑换按钮：有功德簿时可用
            if (exchangeButton != null)
                exchangeButton.interactable = (_maxAvailableCount > 0);
        }
        
        /// <summary>
        /// 滑动条值变化事件
        /// </summary>
        void OnSliderValueChanged(float value)
        {
            _currentSelectedCount = Mathf.RoundToInt(value);
            UpdateSliderValueText();
            UpdateButtonStates();
        }
        
        /// <summary>
        /// 减少按钮点击
        /// </summary>
        void OnDecreaseButtonClick()
        {
            if (_currentSelectedCount > 1)
            {
                _currentSelectedCount--;
                if (exchangeSlider != null)
                    exchangeSlider.value = _currentSelectedCount;
            }
        }
        
        /// <summary>
        /// 增加按钮点击
        /// </summary>
        void OnIncreaseButtonClick()
        {
            if (_currentSelectedCount < _maxAvailableCount)
            {
                _currentSelectedCount++;
                if (exchangeSlider != null)
                    exchangeSlider.value = _currentSelectedCount;
            }
        }
        
        /// <summary>
        /// 兑换按钮点击
        /// </summary>
        void OnExchangeButtonClick()
        {
            if (_currentSelectedCount > 0 && _currentSelectedCount <= _maxAvailableCount)
            {
                ExchangeMeritBooks(_currentSelectedCount);
            }
        }
        
        /// <summary>
        /// 兑换功德簿
        /// </summary>
        void ExchangeMeritBooks(int count)
        {
            if (DigManager.Instance?.Player == null || ItemManager.Instance == null)
            {
                Debug.LogError("[MeritBookExchangePopup] 系统未初始化，无法兑换");
                return;
            }
            
            // 检查是否有足够的功德簿
            int ownedCount = ItemManager.Instance.GetItemQuantity(meritBookItemID);
            if (ownedCount < count)
            {
                Debug.LogWarning($"[MeritBookExchangePopup] 功德簿数量不足: 需要{count}个，拥有{ownedCount}个");
                return;
            }
            
            // 扣除功德簿
            bool success = ItemManager.Instance.RemoveItem(meritBookItemID, count, false);
            if (!success)
            {
                Debug.LogError("[MeritBookExchangePopup] 扣除功德簿失败");
                return;
            }
            
            // 增加功德值
            int totalMerit = count * meritBookValue;
            long oldMerit = DigManager.Instance.Player.Merit;
            DigManager.Instance.Player.Merit += totalMerit;
            DigManager.Instance.SavePlayerData();
            
            Debug.Log($"[MeritBookExchangePopup] ✅ 兑换成功！使用{count}个功德簿，获得{totalMerit}功德 (从{oldMerit}增加到{DigManager.Instance.Player.Merit})");
            
            // 刷新显示
            RefreshDisplay();
        }
        
        /// <summary>
        /// 关闭按钮点击
        /// </summary>
        void OnCloseButtonClick()
        {
            gameObject.SetActive(false);
        }
        
        /// <summary>
        /// 格式化数字显示
        /// </summary>
        string FormatNumber(long number)
        {
            if (number >= 10000)
                return $"{number / 10000f:F1}万";
            else if (number >= 1000)
                return $"{number / 1000f:F1}千";
            else
                return number.ToString();
        }
    }
}
