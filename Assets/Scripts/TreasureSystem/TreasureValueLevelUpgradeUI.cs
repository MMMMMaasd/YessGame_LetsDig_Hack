using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TreasureSystem
{
    /// <summary>
    /// 宝物价值等级升级UI
    /// 负责价值等级提升的交互逻辑（消耗淬心髓液）
    /// </summary>
    public class TreasureValueLevelUpgradeUI : MonoBehaviour
    {
        [Header("==== 宝物信息显示 ====")]
        [SerializeField] private TextMeshProUGUI currentValueLevelText;      // 当前价值等级
        [SerializeField] private TextMeshProUGUI nextValueLevelText;         // 升级后价值等级（+1或+10）
        
        [Header("==== 价值显示 ====")]
        [SerializeField] private TextMeshProUGUI currentValueText;           // 当前价值
        [SerializeField] private TextMeshProUGUI nextValueText;              // 升级后价值
        [SerializeField] private TextMeshProUGUI valueIncreaseText;          // 价值增量显示
        
        [Header("==== 赚金速度影响 ====")]
        [SerializeField] private TextMeshProUGUI currentBaseIncomeText;      // 当前基础赚金速度
        [SerializeField] private TextMeshProUGUI nextBaseIncomeText;         // 升级后基础赚金速度
        [SerializeField] private TextMeshProUGUI incomeIncreaseText;         // 速度增量显示
        
        [Header("==== 材料消耗显示 ====")]
        [SerializeField] private Image materialIcon;                         // 淬心髓液图标
        [SerializeField] private TextMeshProUGUI upgradeCostText;            // 升级所需淬心髓液
        [SerializeField] private TextMeshProUGUI playerMaterialText;         // 玩家当前拥有淬心髓液
        
        [Header("==== 升级控制 ====")]
        [SerializeField] private Button upgradeButton;                       // 升级按钮
        [SerializeField] private Toggle tenTimesToggle;                      // 十连升级勾选框
        [SerializeField] private TextMeshProUGUI upgradeButtonText;          // 升级按钮文本
        
        [Header("==== 突破系统 ====")]
        [SerializeField] private Button breakthroughButton;                  // 突破按钮
        [SerializeField] private TextMeshProUGUI breakthroughButtonText;     // 突破按钮文本
        
        [Header("==== 突破弹窗 ====")]
        [SerializeField] private GameObject breakthroughPopup;               // 突破弹窗GameObject
        [SerializeField] private TextMeshProUGUI currentMaxLevelText;        // 当前上限文本
        [SerializeField] private TextMeshProUGUI nextMaxLevelText;           // 突破后上限文本
        [SerializeField] private TextMeshProUGUI materialNameText;           // 材料名称（凝心露/翠心珠）
        [SerializeField] private TextMeshProUGUI materialCostText;           // 所需材料数量
        [SerializeField] private TextMeshProUGUI materialOwnedText;          // 拥有材料数量
        [SerializeField] private Button popupBreakthroughButton;             // 弹窗中的突破按钮
        [SerializeField] private Button popupCloseButton;                    // 弹窗关闭按钮
        
        [Header("==== 提示系统 ====")]
        [SerializeField] private GameObject notEnoughMaterialPrefab;         // 材料不足提示预制体
        [SerializeField] private Transform notificationParent;               // 提示父对象（可选）
        
        [Header("==== 特效和音效（可选） ====")]
        [SerializeField] private GameObject upgradeSuccessEffect;            // 升级成功特效
        [SerializeField] private AudioClip upgradeSound;                     // 升级音效
        
        // 私有变量
        private TreasureInstance _currentTreasure;
        private bool _isTenTimesMode = false;
        
        private void Start()
        {
            InitializeUI();
        }
        
        private void OnEnable()
        {
            // 每次Panel激活时刷新UI（确保显示最新数据）
            if (_currentTreasure != null)
            {
                RefreshUI();
            }
            
            // 重置十连toggle为不勾选状态
            if (tenTimesToggle != null)
            {
                tenTimesToggle.isOn = false;
                _isTenTimesMode = false;
            }
        }
        
        /// <summary>
        /// 初始化UI
        /// </summary>
        private void InitializeUI()
        {
            // 绑定按钮事件
            if (upgradeButton != null)
                upgradeButton.onClick.AddListener(OnUpgradeButtonClick);
            
            // 绑定勾选框事件
            if (tenTimesToggle != null)
                tenTimesToggle.onValueChanged.AddListener(OnTenTimesToggleChanged);
            
            // 🆕 绑定突破按钮事件
            if (breakthroughButton != null)
                breakthroughButton.onClick.AddListener(OnBreakthroughButtonClick);
            
            // 🆕 绑定弹窗按钮事件
            if (popupBreakthroughButton != null)
                popupBreakthroughButton.onClick.AddListener(OnPopupBreakthroughClick);
            
            if (popupCloseButton != null)
                popupCloseButton.onClick.AddListener(OnPopupCloseClick);
            
            // 🆕 初始隐藏弹窗
            if (breakthroughPopup != null)
                breakthroughPopup.SetActive(false);
            
            // 🆕 订阅统一的宝物变化事件
            TreasureUpgradeManager.OnTreasureUpgraded += OnTreasureUpgraded;
        }
        
        private void OnDestroy()
        {
            // 取消事件订阅
            TreasureUpgradeManager.OnTreasureUpgraded -= OnTreasureUpgraded;
        }
        
        /// <summary>
        /// 设置当前宝物并刷新UI
        /// </summary>
        public void SetTreasure(TreasureInstance treasure)
        {
            _currentTreasure = treasure;
            RefreshUI();
        }
        
        /// <summary>
        /// 刷新所有UI显示
        /// </summary>
        public void RefreshUI()
        {
            if (_currentTreasure == null)
            {
                Debug.LogWarning("[TreasureValueLevelUpgradeUI] 当前宝物为空");
                return;
            }
            
            UpdateValueLevelDisplay();
            UpdateValueDisplay();
            UpdateIncomeDisplay();
            UpdateCostDisplay();
            UpdatePlayerMaterialDisplay();
            UpdateUpgradeButton();
        }
        
        /// <summary>
        /// 🆕 获取实际可升级数（智能限制，不超过上限）
        /// </summary>
        private int GetActualLevelsToAdd()
        {
            if (_currentTreasure == null) return 0;
            
            int levelsToAdd = _isTenTimesMode ? 10 : 1;
            int maxLevel = _currentTreasure.MaxLevel;
            int currentLevel = _currentTreasure.ValueLevel;
            return Mathf.Min(levelsToAdd, maxLevel - currentLevel);
        }
        
        /// <summary>
        /// 更新价值等级显示
        /// </summary>
        private void UpdateValueLevelDisplay()
        {
            if (_currentTreasure == null) return;
            
            int currentLevel = _currentTreasure.ValueLevel;
            int actualLevelsToAdd = GetActualLevelsToAdd();
            
            // 当前等级
            if (currentValueLevelText != null)
            {
                currentValueLevelText.text = $"{currentLevel}级";
            }
            
            // 升级后等级（使用实际可升级数）
            if (nextValueLevelText != null)
            {
                nextValueLevelText.text = $"{currentLevel + actualLevelsToAdd}级";
            }
        }
        
        /// <summary>
        /// 更新价值显示
        /// </summary>
        private void UpdateValueDisplay()
        {
            if (_currentTreasure == null) return;
            
            // 当前价值
            int currentValue = _currentTreasure.GetActualValue();
            
            // 🆕 使用实际可升级数
            int actualLevelsToAdd = GetActualLevelsToAdd();
            int futureValueLevel = _currentTreasure.ValueLevel + actualLevelsToAdd;
            
            // 临时修改价值等级来计算未来价值
            int tempLevel = _currentTreasure.ValueLevel;
            _currentTreasure.ValueLevel = futureValueLevel;
            int futureValue = _currentTreasure.GetActualValue();
            _currentTreasure.ValueLevel = tempLevel; // 恢复原等级
            
            // 计算增量
            int valueIncrease = futureValue - currentValue;
            
            // 当前价值
            if (currentValueText != null)
            {
                currentValueText.text = FormatNumber(currentValue);
            }
            
            // 升级后价值
            if (nextValueText != null)
            {
                nextValueText.text = FormatNumber(futureValue);
            }
            
            // 增量显示
            if (valueIncreaseText != null)
            {
                valueIncreaseText.text = $"<color=green>+{FormatNumber(valueIncrease)}</color>";
            }
        }
        
        /// <summary>
        /// 更新赚金速度显示
        /// </summary>
        private void UpdateIncomeDisplay()
        {
            if (_currentTreasure == null) return;
            
            // 当前基础赚金速度（包含价值等级的影响）
            float currentBaseIncome = TreasureMathSystem_GoldSpeed.CalculateTreasureBaseIncome(_currentTreasure);
            
            // 🆕 使用实际可升级数
            int actualLevelsToAdd = GetActualLevelsToAdd();
            int futureValueLevel = _currentTreasure.ValueLevel + actualLevelsToAdd;
            
            // 临时修改价值等级来计算未来速度
            int tempLevel = _currentTreasure.ValueLevel;
            _currentTreasure.ValueLevel = futureValueLevel;
            float futureBaseIncome = TreasureMathSystem_GoldSpeed.CalculateTreasureBaseIncome(_currentTreasure);
            _currentTreasure.ValueLevel = tempLevel; // 恢复原等级
            
            // 计算增量
            float incomeIncrease = futureBaseIncome - currentBaseIncome;
            
            // 当前速度
            if (currentBaseIncomeText != null)
            {
                currentBaseIncomeText.text = $"{FormatNumber(currentBaseIncome)}/秒";
            }
            
            // 升级后速度
            if (nextBaseIncomeText != null)
            {
                nextBaseIncomeText.text = $"{FormatNumber(futureBaseIncome)}/秒";
            }
            
            // 增量显示
            if (incomeIncreaseText != null)
            {
                incomeIncreaseText.text = $"<color=green>+{FormatNumber(incomeIncrease)}/秒</color>";
            }
        }
        
        /// <summary>
        /// 更新升级消耗显示
        /// </summary>
        private void UpdateCostDisplay()
        {
            if (_currentTreasure == null || TreasureUpgradeManager.Instance == null)
            {
                if (upgradeCostText != null)
                    upgradeCostText.text = "";
                return;
            }
            
            // 🆕 使用实际可升级数
            int actualLevelsToAdd = GetActualLevelsToAdd();
            
            // 使用TreasureUpgradeManager计算总消耗
            int cost = TreasureUpgradeManager.Instance.CalculateTotalUpgradeCost(
                _currentTreasure.GetCurrentRarity(),
                _currentTreasure.ValueLevel,
                _currentTreasure.ValueLevel + actualLevelsToAdd
            );
            
            if (upgradeCostText != null)
            {
                upgradeCostText.text = $"{cost}";
            }
        }
        
        /// <summary>
        /// 更新玩家材料显示
        /// </summary>
        private void UpdatePlayerMaterialDisplay()
        {
            if (TreasureUpgradeManager.Instance == null)
            {
                if (playerMaterialText != null)
                    playerMaterialText.text = "";
                return;
            }
            
            int owned = TreasureUpgradeManager.Instance.GetPlayerHeartEssenceCount();
            
            if (playerMaterialText != null)
            {
                playerMaterialText.text = $"{owned}/";
            }
        }
        
        /// <summary>
        /// 🆕 更新升级/突破按钮状态（智能切换）
        /// </summary>
        private void UpdateUpgradeButton()
        {
            if (_currentTreasure == null || TreasureUpgradeManager.Instance == null) 
                return;
            
            bool reachedMaxLevel = _currentTreasure.ValueLevel >= _currentTreasure.MaxLevel;
            
            // 🎯 智能切换按钮显示
            if (upgradeButton != null)
                upgradeButton.gameObject.SetActive(!reachedMaxLevel);
            
            if (breakthroughButton != null)
                breakthroughButton.gameObject.SetActive(reachedMaxLevel);
            
            // 🆕 智能切换材料显示和十连toggle（达到上限时隐藏）
            if (materialIcon != null)
                materialIcon.gameObject.SetActive(!reachedMaxLevel);
            
            if (upgradeCostText != null)
                upgradeCostText.gameObject.SetActive(!reachedMaxLevel);
            
            if (playerMaterialText != null)
                playerMaterialText.gameObject.SetActive(!reachedMaxLevel);
            
            if (tenTimesToggle != null)
                tenTimesToggle.gameObject.SetActive(!reachedMaxLevel);
            
            // 如果未达到上限，检查材料和按钮状态
            if (!reachedMaxLevel)
            {
                int actualLevels = GetActualLevelsToAdd();
                int cost = TreasureUpgradeManager.Instance.CalculateTotalUpgradeCost(
                    _currentTreasure.GetCurrentRarity(),
                    _currentTreasure.ValueLevel,
                    _currentTreasure.ValueLevel + actualLevels
                );
                int owned = TreasureUpgradeManager.Instance.GetPlayerHeartEssenceCount();
                
                if (upgradeButton != null)
                    upgradeButton.interactable = owned >= cost && actualLevels > 0;
                
                // 更新按钮文本
                if (upgradeButtonText != null)
                {
                    if (actualLevels == 10)
                        upgradeButtonText.text = "升级10级";
                    else if (actualLevels > 1 && actualLevels < 10)
                        upgradeButtonText.text = $"升级{actualLevels}级";
                    else
                        upgradeButtonText.text = "升级";
                }
            }
            else
            {
                // 达到上限，更新突破按钮文本
                if (breakthroughButtonText != null)
                    breakthroughButtonText.text = "突破";
            }
        }
        
        // ========================================
        // UI事件处理
        // ========================================
        
        /// <summary>
        /// 十连升级勾选框变化
        /// </summary>
        private void OnTenTimesToggleChanged(bool isOn)
        {
            _isTenTimesMode = isOn;
            RefreshUI();
        }
        
        /// <summary>
        /// 升级按钮点击
        /// </summary>
        private void OnUpgradeButtonClick()
        {
            if (_currentTreasure == null || TreasureUpgradeManager.Instance == null)
            {
                Debug.LogWarning("[TreasureValueLevelUpgradeUI] 宝物或管理器为空");
                return;
            }
            
            int levelsToAdd = _isTenTimesMode ? 10 : 1;
            
            // 尝试升级（使用TreasureUpgradeManager的升级方法）
            bool success = TreasureUpgradeManager.Instance.TryUpgradeTreasure(_currentTreasure, levelsToAdd);
            
            if (success)
            {
                // 升级成功
                PlayUpgradeEffect();
                ShowSuccessMessage($"升级成功！价值等级提升{levelsToAdd}级");
                
                // UI会通过事件自动刷新
            }
            else
            {
                // 升级失败 - 材料不足
                ShowNotEnoughMaterialNotification();
            }
        }
        
        /// <summary>
        /// 🆕 宝物变化事件处理（统一处理所有变化）
        /// </summary>
        private void OnTreasureUpgraded(TreasureInstance treasure)
        {
            // 如果是当前宝物，刷新UI
            if (treasure == _currentTreasure)
            {
                RefreshUI();
            }
        }
        
        /// <summary>
        /// 🆕 突破按钮点击
        /// </summary>
        private void OnBreakthroughButtonClick()
        {
            if (_currentTreasure == null) return;
            
            // 显示突破弹窗
            ShowBreakthroughPopup();
        }
        
        /// <summary>
        /// 🆕 显示突破弹窗
        /// </summary>
        private void ShowBreakthroughPopup()
        {
            if (breakthroughPopup == null || _currentTreasure == null) return;
            
            int currentMaxLevel = _currentTreasure.MaxLevel;
            int nextMaxLevel = TreasureUpgradeManager.Instance.GetBreakthroughNewMaxLevel(
                _currentTreasure.GetCurrentRarity(),
                currentMaxLevel
            );
            
            // 更新等级上限显示
            if (currentMaxLevelText != null)
                currentMaxLevelText.text = $"{currentMaxLevel}级";
            
            if (nextMaxLevelText != null)
                nextMaxLevelText.text = $"{nextMaxLevel}级";
            
            // 🆕 根据当前上限决定使用哪种材料（300级分界）
            bool usePearl = currentMaxLevel >= 300;
            int materialItemId = usePearl ? 25 : 24; // 25=翠心珠, 24=凝心露
            string materialName = usePearl ? "翠心珠" : "凝心露";
            
            // 获取材料消耗
            var cost = TreasureUpgradeManager.Instance.GetBreakthroughCost(
                _currentTreasure.GetCurrentRarity(),
                currentMaxLevel
            );
            int materialCost = usePearl ? cost.emeraldHeartPearl : cost.concentrationDew;
            
            // 获取玩家拥有数量
            int owned = ItemSystem.ItemManager.Instance?.GetItemAmount(materialItemId) ?? 0;
            
            // 更新材料显示
            if (materialNameText != null)
                materialNameText.text = materialName;
            
            if (materialCostText != null)
                materialCostText.text = $"{materialCost}";
            
            if (materialOwnedText != null)
                materialOwnedText.text = $"{owned}";
            
            // 更新弹窗突破按钮状态
            if (popupBreakthroughButton != null)
                popupBreakthroughButton.interactable = owned >= materialCost;
            
            // 显示弹窗
            breakthroughPopup.SetActive(true);
            
            Debug.Log($"[TreasureValueLevelUpgradeUI] 显示突破弹窗: {currentMaxLevel}→{nextMaxLevel}, 需要{materialName} x{materialCost}, 拥有 x{owned}");
        }
        
        /// <summary>
        /// 🆕 弹窗中的突破按钮点击
        /// </summary>
        private void OnPopupBreakthroughClick()
        {
            if (_currentTreasure == null || TreasureUpgradeManager.Instance == null)
            {
                Debug.LogWarning("[TreasureValueLevelUpgradeUI] 宝物或管理器为空");
                return;
            }
            
            bool success = TreasureUpgradeManager.Instance.TryBreakthroughTreasure(_currentTreasure);
            
            if (success)
            {
                PlayUpgradeEffect();
                ShowSuccessMessage($"突破成功！等级上限提升至{_currentTreasure.MaxLevel}级");
                
                // 关闭弹窗
                if (breakthroughPopup != null)
                    breakthroughPopup.SetActive(false);
                
                // 刷新UI（按钮会自动切换回升级按钮）
                RefreshUI();
            }
            else
            {
                ShowNotEnoughMaterialNotification();
            }
        }
        
        /// <summary>
        /// 🆕 弹窗关闭按钮点击
        /// </summary>
        private void OnPopupCloseClick()
        {
            if (breakthroughPopup != null)
                breakthroughPopup.SetActive(false);
        }
        
        // ========================================
        // 提示和特效
        // ========================================
        
        /// <summary>
        /// 显示材料不足提示
        /// </summary>
        private void ShowNotEnoughMaterialNotification()
        {
            if (notEnoughMaterialPrefab == null)
            {
                // 如果没有提供prefab，使用简单的Debug提示
                Debug.LogWarning("[TreasureValueLevelUpgradeUI] 淬心髓液不足！");
                ShowSuccessMessage("淬心髓液不足，无法升级");
                return;
            }
            
            // 实例化材料不足提示prefab
            Transform parent = notificationParent != null ? notificationParent : transform;
            GameObject notification = Instantiate(notEnoughMaterialPrefab, parent);
            
            // 如果提示有自动销毁脚本，这里不需要手动销毁
            // 否则可以添加延迟销毁
            if (notification.GetComponent<AutoDestroy>() == null)
            {
                Destroy(notification, 3f);
            }
            
            Debug.Log("[TreasureValueLevelUpgradeUI] 显示材料不足提示");
        }
        
        /// <summary>
        /// 播放升级成功特效
        /// </summary>
        private void PlayUpgradeEffect()
        {
            // 播放特效
            if (upgradeSuccessEffect != null)
            {
                GameObject effect = Instantiate(upgradeSuccessEffect, transform);
                Destroy(effect, 2f);
            }
            
            // 播放音效
            if (upgradeSound != null)
            {
                AudioSource audioSource = FindObjectOfType<AudioSource>();
                if (audioSource != null)
                {
                    audioSource.PlayOneShot(upgradeSound);
                }
                else
                {
                    AudioSource.PlayClipAtPoint(upgradeSound, Camera.main.transform.position);
                }
            }
        }
        
        /// <summary>
        /// 显示成功消息
        /// </summary>
        private void ShowSuccessMessage(string message)
        {
            Debug.Log($"[TreasureValueLevelUpgradeUI] {message}");
            
            // 这里可以集成到现有的提示系统
            // 例如：UIManager.Instance?.ShowMessage(message);
        }
        
        // ========================================
        // 工具方法
        // ========================================
        
        /// <summary>
        /// 格式化数字显示
        /// </summary>
        private string FormatNumber(float number)
        {
            return TreasureMathSystem_Value.FormatNumber(number);
        }
        
        /// <summary>
        /// 格式化数字显示（int版本）
        /// </summary>
        private string FormatNumber(int number)
        {
            return TreasureMathSystem_Value.FormatNumber(number);
        }
    }
}
