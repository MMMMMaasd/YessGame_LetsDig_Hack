using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using ConfigSystem;

namespace TreasureSystem
{
    /// <summary>
    /// 宝物淬炼弹窗UI管理器（Toggle版本）
    /// </summary>
    public class TreasureEnhancePopup : MonoBehaviour
    {
        [Header("UI组件")]
        [SerializeField] private TextMeshProUGUI titleText;                 // 标题文本："淬炼"
        
        [Header("淬灵髓液选择（3个Toggle）")]
        [SerializeField] private Toggle lowerEssenceToggle;                 // 下品淬灵髓液Toggle
        [SerializeField] private Toggle middleEssenceToggle;                // 中品淬灵髓液Toggle
        [SerializeField] private Toggle upperEssenceToggle;                 // 上品淬灵髓液Toggle
        [SerializeField] private ToggleGroup essenceToggleGroup;            // Toggle组（确保只能选一个）
        
        [Header("数量显示")]
        [SerializeField] private TextMeshProUGUI lowerEssenceQuantityText;  // 下品数量："拥有: X / 需要: Y"
        [SerializeField] private TextMeshProUGUI middleEssenceQuantityText; // 中品数量："拥有: X / 需要: Y"
        [SerializeField] private TextMeshProUGUI upperEssenceQuantityText;  // 上品数量："拥有: X / 需要: Y"
        
        [Header("品质显示")]
        [SerializeField] private TextMeshProUGUI currentQualityText;        // 当前品质
        [SerializeField] private TextMeshProUGUI afterQualityText;          // 升级后品质
        
        [Header("功能按钮")]
        [SerializeField] private Button useButton;                          // 使用按钮
        [SerializeField] private Toggle tenTimesToggle;                     // 十连使用Toggle
        [SerializeField] private Button backButton;                         // 返回按钮
        
        [Header("不足提示窗口")]
        [SerializeField] private GameObject insufficientItemPopupPrefab;    // 道具不足提示窗口预制体
        
        // 淬灵髓液ID常量
        private const int LOWER_ESSENCE_ID = 13;    // 下品淬灵髓液
        private const int MIDDLE_ESSENCE_ID = 14;   // 中品淬灵髓液
        private const int UPPER_ESSENCE_ID = 15;    // 上品淬灵髓液
        
        // 私有变量
        private TreasureInstance _treasureInstance;
        private System.Action _onEnhanceComplete;
        private ItemConfig _lowerEssence;
        private ItemConfig _middleEssence;
        private ItemConfig _upperEssence;
        
        void Start()
        {
            InitializeUI();
        }
        
        /// <summary>
        /// 初始化UI
        /// </summary>
        void InitializeUI()
        {
            // 设置标题
            if (titleText != null)
                titleText.text = "淬炼";
            
            // 设置Toggle Group
            if (essenceToggleGroup != null)
            {
                if (lowerEssenceToggle != null) lowerEssenceToggle.group = essenceToggleGroup;
                if (middleEssenceToggle != null) middleEssenceToggle.group = essenceToggleGroup;
                if (upperEssenceToggle != null) upperEssenceToggle.group = essenceToggleGroup;
            }
            
            // 绑定Toggle事件
            if (lowerEssenceToggle != null)
                lowerEssenceToggle.onValueChanged.AddListener((isOn) => OnEssenceToggleChanged());
            if (middleEssenceToggle != null)
                middleEssenceToggle.onValueChanged.AddListener((isOn) => OnEssenceToggleChanged());
            if (upperEssenceToggle != null)
                upperEssenceToggle.onValueChanged.AddListener((isOn) => OnEssenceToggleChanged());
            
            // 绑定十连Toggle事件
            if (tenTimesToggle != null)
                tenTimesToggle.onValueChanged.AddListener((isOn) => OnTenTimesToggleChanged(isOn));
            
            // 绑定按钮事件
            if (useButton != null)
                useButton.onClick.AddListener(OnUseButtonClick);
                
            if (backButton != null)
                backButton.onClick.AddListener(OnBackButtonClick);
        }
        
        /// <summary>
        /// 显示淬炼弹窗
        /// </summary>
        public void ShowEnhancePopup(TreasureInstance treasureInstance, System.Action onComplete = null)
        {
            _treasureInstance = treasureInstance;
            _onEnhanceComplete = onComplete;
            
            if (_treasureInstance == null)
            {
                Debug.LogError("[TreasureEnhancePopup] TreasureInstance为空");
                return;
            }
            
            // 加载3种淬灵髓液配置
            LoadEssenceConfigs();
            
            // 默认选择下品淬灵髓液
            if (lowerEssenceToggle != null)
                lowerEssenceToggle.isOn = true;
            
            // 十连默认不勾选
            if (tenTimesToggle != null)
                tenTimesToggle.isOn = false;
            
            // 更新UI显示
            UpdateUI();
            
            // 显示弹窗
            gameObject.SetActive(true);
        }
        
        /// <summary>
        /// 加载淬灵髓液配置
        /// </summary>
        void LoadEssenceConfigs()
        {
            if (ConfigManager.Instance == null)
            {
                Debug.LogError("[TreasureEnhancePopup] ConfigManager.Instance为空");
                return;
            }
            
            _lowerEssence = ConfigManager.Instance.GetItemConfig(LOWER_ESSENCE_ID);
            _middleEssence = ConfigManager.Instance.GetItemConfig(MIDDLE_ESSENCE_ID);
            _upperEssence = ConfigManager.Instance.GetItemConfig(UPPER_ESSENCE_ID);
            
            if (_lowerEssence == null) Debug.LogWarning($"[TreasureEnhancePopup] 未找到下品淬灵髓液配置 (ID:{LOWER_ESSENCE_ID})");
            if (_middleEssence == null) Debug.LogWarning($"[TreasureEnhancePopup] 未找到中品淬灵髓液配置 (ID:{MIDDLE_ESSENCE_ID})");
            if (_upperEssence == null) Debug.LogWarning($"[TreasureEnhancePopup] 未找到上品淬灵髓液配置 (ID:{UPPER_ESSENCE_ID})");
        }
        
        /// <summary>
        /// 淬灵髓液Toggle状态改变
        /// </summary>
        void OnEssenceToggleChanged()
        {
            UpdateUI();
        }
        
        /// <summary>
        /// 十连使用Toggle状态改变
        /// </summary>
        void OnTenTimesToggleChanged(bool isOn)
        {
            UpdateUI();
        }
        
        /// <summary>
        /// 更新UI显示
        /// </summary>
        void UpdateUI()
        {
            // 获取需要消耗的数量（1或10）
            int requiredAmount = GetRequiredAmount();
            
            // 更新3种淬灵髓液的数量显示
            UpdateEssenceQuantityDisplay(LOWER_ESSENCE_ID, lowerEssenceQuantityText, requiredAmount);
            UpdateEssenceQuantityDisplay(MIDDLE_ESSENCE_ID, middleEssenceQuantityText, requiredAmount);
            UpdateEssenceQuantityDisplay(UPPER_ESSENCE_ID, upperEssenceQuantityText, requiredAmount);
            
            // 更新品质显示
            UpdateQualityDisplay();
            
            // 更新按钮状态
            UpdateUseButtonState();
        }
        
        /// <summary>
        /// 获取需要消耗的数量
        /// </summary>
        int GetRequiredAmount()
        {
            return (tenTimesToggle != null && tenTimesToggle.isOn) ? 10 : 1;
        }
        
        /// <summary>
        /// 更新淬灵髓液数量显示
        /// </summary>
        void UpdateEssenceQuantityDisplay(int essenceId, TextMeshProUGUI quantityText, int requiredAmount)
        {
            if (quantityText == null) return;
            
            int ownedQuantity = GetOwnedQuantity(essenceId);
            quantityText.text = $"{ownedQuantity}/{requiredAmount}";
            
            // 如果数量不足，显示红色
            quantityText.color = (ownedQuantity >= requiredAmount) ? Color.green : Color.red;
        }
        
        /// <summary>
        /// 更新品质显示
        /// </summary>
        void UpdateQualityDisplay()
        {
            if (_treasureInstance == null) return;
            
            int currentQuality = _treasureInstance.Quality;
            int enhanceValue = CalculateEnhanceValue();
            int afterQuality = currentQuality + enhanceValue;
            
            if (currentQualityText != null)
                currentQualityText.text = $"{currentQuality}";
                
            if (afterQualityText != null)
                afterQualityText.text = $"{afterQuality}";
        }
        
        /// <summary>
        /// 计算品质提升值
        /// </summary>
        int CalculateEnhanceValue()
        {
            ItemConfig selectedEssence = GetSelectedEssence();
            if (selectedEssence == null) return 0;
            
            int requiredAmount = GetRequiredAmount();
            return selectedEssence.EffectValue * requiredAmount;
        }
        
        /// <summary>
        /// 获取当前选中的淬灵髓液
        /// </summary>
        ItemConfig GetSelectedEssence()
        {
            if (lowerEssenceToggle != null && lowerEssenceToggle.isOn)
                return _lowerEssence;
            if (middleEssenceToggle != null && middleEssenceToggle.isOn)
                return _middleEssence;
            if (upperEssenceToggle != null && upperEssenceToggle.isOn)
                return _upperEssence;
            
            return null;
        }
        
        /// <summary>
        /// 获取当前选中的淬灵髓液ID
        /// </summary>
        int GetSelectedEssenceId()
        {
            if (lowerEssenceToggle != null && lowerEssenceToggle.isOn)
                return LOWER_ESSENCE_ID;
            if (middleEssenceToggle != null && middleEssenceToggle.isOn)
                return MIDDLE_ESSENCE_ID;
            if (upperEssenceToggle != null && upperEssenceToggle.isOn)
                return UPPER_ESSENCE_ID;
            
            return -1;
        }
        
        /// <summary>
        /// 更新使用按钮状态
        /// </summary>
        void UpdateUseButtonState()
        {
            if (useButton == null) return;
            
            int selectedEssenceId = GetSelectedEssenceId();
            if (selectedEssenceId == -1)
            {
                useButton.interactable = false;
                return;
            }
            
            int requiredAmount = GetRequiredAmount();
            int ownedQuantity = GetOwnedQuantity(selectedEssenceId);
            
            useButton.interactable = (ownedQuantity >= requiredAmount);
        }
        
        /// <summary>
        /// 获取拥有的物品数量
        /// </summary>
        int GetOwnedQuantity(int itemId)
        {
            if (DigManager.Instance?.Player?.PlayerItems == null) return 0;
            
            if (DigManager.Instance.Player.PlayerItems.TryGetValue(itemId, out var playerItem))
                return playerItem.Quantity;
                
            return 0;
        }
        
        /// <summary>
        /// 使用按钮点击
        /// </summary>
        void OnUseButtonClick()
        {
            if (_treasureInstance == null)
            {
                Debug.LogWarning("[TreasureEnhancePopup] TreasureInstance为空");
                return;
            }
            
            int selectedEssenceId = GetSelectedEssenceId();
            if (selectedEssenceId == -1)
            {
                Debug.LogWarning("[TreasureEnhancePopup] 没有选中任何淬灵髓液");
                return;
            }
            
            int requiredAmount = GetRequiredAmount();
            int ownedQuantity = GetOwnedQuantity(selectedEssenceId);
            
            // 检查数量是否足够
            if (ownedQuantity < requiredAmount)
            {
                ShowInsufficientItemPopup();
                return;
            }
            
            // 执行淬炼
            PerformEnhancement(selectedEssenceId, requiredAmount);
        }
        
        /// <summary>
        /// 执行宝物淬炼
        /// </summary>
        void PerformEnhancement(int essenceId, int amount)
        {
            ItemConfig essence = GetSelectedEssence();
            if (essence == null)
            {
                Debug.LogError("[TreasureEnhancePopup] 无法获取选中的淬灵髓液配置");
                return;
            }
            
            // 计算品质提升值
            int enhanceValue = essence.EffectValue * amount;
            int oldQuality = _treasureInstance.Quality;
            int newQuality = oldQuality + enhanceValue;
            
            // 更新宝物品质
            _treasureInstance.Quality = newQuality;
            
            // 消耗物品
            ConsumeItems(essenceId, amount);
            
            // 保存数据
            DigManager.Instance?.SavePlayerData();
            
            Debug.Log($"[TreasureEnhancePopup] 淬炼成功！使用 {essence.DisplayName} x{amount}，品质从 {oldQuality} 提升到 {newQuality}");
            
            // 调用完成回调
            _onEnhanceComplete?.Invoke();
            
            // 刷新UI显示
            UpdateUI();
        }
        
        /// <summary>
        /// 消耗物品
        /// </summary>
        void ConsumeItems(int itemId, int amount)
        {
            if (DigManager.Instance?.Player?.PlayerItems == null) return;
            
            if (DigManager.Instance.Player.PlayerItems.TryGetValue(itemId, out var playerItem))
            {
                playerItem.Quantity = Mathf.Max(0, playerItem.Quantity - amount);
                
                // 如果数量为0，移除物品
                if (playerItem.Quantity == 0)
                {
                    DigManager.Instance.Player.PlayerItems.Remove(itemId);
                }
                
                Debug.Log($"[TreasureEnhancePopup] 消耗物品: {itemId} x{amount}，剩余: {playerItem.Quantity}");
            }
        }
        
        /// <summary>
        /// 显示道具不足提示窗口
        /// </summary>
        void ShowInsufficientItemPopup()
        {
            if (insufficientItemPopupPrefab == null)
            {
                Debug.LogWarning("[TreasureEnhancePopup] insufficientItemPopupPrefab未设置，使用Debug.Log提示");
                Debug.Log("道具数量不足！");
                return;
            }
            
            // 查找Canvas
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                canvas = FindObjectOfType<Canvas>();
            }
            
            if (canvas == null)
            {
                Debug.LogError("[TreasureEnhancePopup] 找不到Canvas，无法实例化提示窗口");
                return;
            }
            
            // 实例化道具不足提示窗口
            GameObject popupObj = Instantiate(insufficientItemPopupPrefab, canvas.transform);
            Debug.Log("[TreasureEnhancePopup] 显示道具不足提示窗口");
        }
        
        /// <summary>
        /// 返回按钮点击
        /// </summary>
        void OnBackButtonClick()
        {
            Debug.Log("[TreasureEnhancePopup] 关闭淬炼弹窗");
            
            // 隐藏弹窗
            gameObject.SetActive(false);
            
            // 销毁弹窗对象
            Destroy(gameObject);
        }
    }
}
