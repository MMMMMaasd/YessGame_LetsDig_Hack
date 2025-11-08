using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TreasureSystem
{
    /// <summary>
    /// 宝物赚金等级升级UI
    /// 负责赚金等级提升的交互逻辑（消耗金币）
    /// </summary>
    public class TreasureGoldLevelUpgradeUI : MonoBehaviour
    {
        [Header("==== 宝物信息显示 ====")]
        [SerializeField] private TextMeshProUGUI currentGoldLevelText;      // 当前赚金等级
        [SerializeField] private TextMeshProUGUI nextGoldLevelText;         // 升级后赚金等级（+1或+10）
        
        [Header("==== 赚金速度显示 ====")]
        [SerializeField] private TextMeshProUGUI currentIncomeText;         // 当前赚金基础速度
        [SerializeField] private TextMeshProUGUI nextIncomeText;            // 升级后赚金基础速度
        [SerializeField] private TextMeshProUGUI incomeIncreaseText;        // 速度增量显示
        
        [Header("==== 金币消耗显示 ====")]
        [SerializeField] private TextMeshProUGUI upgradeCostText;           // 升级所需金币
        [SerializeField] private TextMeshProUGUI playerGoldText;            // 玩家当前金币
        
        [Header("==== 升级控制 ====")]
        [SerializeField] private Button upgradeButton;                      // 升级按钮
        [SerializeField] private Toggle tenTimesToggle;                     // 十连升级勾选框
        [SerializeField] private TextMeshProUGUI upgradeButtonText;         // 升级按钮文本
        
        [Header("==== 提示系统 ====")]
        [SerializeField] private GameObject notEnoughGoldPrefab;            // 金币不足提示预制体
        [SerializeField] private Transform notificationParent;              // 提示父对象（可选）
        
        [Header("==== 特效和音效（可选） ====")]
        [SerializeField] private GameObject upgradeSuccessEffect;           // 升级成功特效
        [SerializeField] private AudioClip upgradeSound;                    // 升级音效
        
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
            
            // 订阅升级成功事件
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
                Debug.LogWarning("[TreasureGoldLevelUpgradeUI] 当前宝物为空");
                return;
            }
            
            UpdateGoldLevelDisplay();
            UpdateIncomeDisplay();
            UpdateCostDisplay();
            UpdatePlayerGoldDisplay();
            UpdateUpgradeButton();
        }
        
        /// <summary>
        /// 更新赚金等级显示
        /// </summary>
        private void UpdateGoldLevelDisplay()
        {
            if (_currentTreasure == null) return;
            
            int currentLevel = _currentTreasure.GoldLevel;
            int levelsToAdd = _isTenTimesMode ? 10 : 1;
            
            // 当前等级
            if (currentGoldLevelText != null)
            {
                currentGoldLevelText.text = $"{currentLevel}级";
            }
            
            // 升级后等级
            if (nextGoldLevelText != null)
            {
                nextGoldLevelText.text = $"{currentLevel+levelsToAdd}级";
            }
        }
        
        /// <summary>
        /// 更新赚金速度显示
        /// </summary>
        private void UpdateIncomeDisplay()
        {
            if (_currentTreasure == null) return;
            
            // 当前赚金基础速度
            float currentIncome = TreasureMathSystem_GoldSpeed.CalculateTreasureBaseIncome(_currentTreasure);
            
            // 升级后赚金基础速度（模拟升级后的等级）
            int levelsToAdd = _isTenTimesMode ? 10 : 1;
            int futureGoldLevel = _currentTreasure.GoldLevel + levelsToAdd;
            float futureIncome = TreasureMathSystem_GoldSpeed.CalculateGoldLevelIncome(
                futureGoldLevel,
                _currentTreasure.GetCurrentRarity()
            );
            
            // 计算增量（只计算赚金等级带来的增量，不包括星级、价值等其他因素）
            float currentLevelIncome = TreasureMathSystem_GoldSpeed.CalculateGoldLevelIncome(
                _currentTreasure.GoldLevel,
                _currentTreasure.GetCurrentRarity()
            );
            float increase = futureIncome - currentLevelIncome;
            
            // 当前速度
            if (currentIncomeText != null)
            {
                currentIncomeText.text = $"{FormatNumber(currentIncome)}/秒";
            }
            
            // 升级后速度（使用实际的完整速度计算）
            if (nextIncomeText != null)
            {
                // 计算升级后的完整速度（包括星级、价值等）
                float futureCompleteIncome = currentIncome - currentLevelIncome + futureIncome;
                nextIncomeText.text = $"{FormatNumber(futureCompleteIncome)}/秒";
            }
            
            // 增量显示
            if (incomeIncreaseText != null)
            {
                incomeIncreaseText.text = $"<color=green>+{FormatNumber(increase)}/秒</color>";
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
            
            int levelsToAdd = _isTenTimesMode ? 10 : 1;
            long cost = TreasureUpgradeManager.Instance.CalculateGoldLevelUpgradeCost(_currentTreasure, levelsToAdd);
            
            if (upgradeCostText != null)
            {
                upgradeCostText.text = $"{FormatNumber(cost)}";
            }
        }
        
        /// <summary>
        /// 更新玩家金币显示
        /// </summary>
        private void UpdatePlayerGoldDisplay()
        {
            if (DigManager.Instance == null || DigManager.Instance.Player == null)
            {
                if (playerGoldText != null)
                    playerGoldText.text = "";
                return;
            }
            
            long playerGold = DigManager.Instance.Player.Gold;
            
            if (playerGoldText != null)
            {
                playerGoldText.text = $"{FormatNumber(playerGold)}";
            }
        }
        
        /// <summary>
        /// 更新升级按钮状态
        /// </summary>
        private void UpdateUpgradeButton()
        {
            if (_currentTreasure == null || upgradeButton == null) return;
            
            int levelsToAdd = _isTenTimesMode ? 10 : 1;
            bool canAfford = TreasureUpgradeManager.Instance.CanAffordGoldLevelUpgrade(_currentTreasure, levelsToAdd);
            
            // 更新按钮可用性
            upgradeButton.interactable = canAfford;
            
            // 更新按钮文本
            if (upgradeButtonText != null)
            {
                upgradeButtonText.text = _isTenTimesMode ? "升级10级" : "升级";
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
                Debug.LogWarning("[TreasureGoldLevelUpgradeUI] 宝物或管理器为空");
                return;
            }
            
            int levelsToAdd = _isTenTimesMode ? 10 : 1;
            
            // 尝试升级
            bool success = TreasureUpgradeManager.Instance.TryUpgradeGoldLevel(_currentTreasure, levelsToAdd);
            
            if (success)
            {
                // 升级成功
                PlayUpgradeEffect();
                ShowSuccessMessage($"升级成功！赚金等级提升{levelsToAdd}级");
                
                // UI会通过事件自动刷新
            }
            else
            {
                // 升级失败 - 金币不足
                ShowNotEnoughGoldNotification();
            }
        }
        
        /// <summary>
        /// 赚金等级升级成功事件处理
        /// </summary>
        private void OnTreasureUpgraded(TreasureInstance treasure)
        {
            // 如果是当前宝物，刷新UI
            if (treasure == _currentTreasure)
            {
                RefreshUI();
            }
        }
        
        // ========================================
        // 提示和特效
        // ========================================
        
        /// <summary>
        /// 显示金币不足提示
        /// </summary>
        private void ShowNotEnoughGoldNotification()
        {
            if (notEnoughGoldPrefab == null)
            {
                // 如果没有提供prefab，使用简单的Debug提示
                Debug.LogWarning("[TreasureGoldLevelUpgradeUI] 金币不足！");
                ShowSuccessMessage("金币不足，无法升级");
                return;
            }
            
            // 实例化金币不足提示prefab
            Transform parent = notificationParent != null ? notificationParent : transform;
            GameObject notification = Instantiate(notEnoughGoldPrefab, parent);
            
            // 如果提示有自动销毁脚本，这里不需要手动销毁
            // 否则可以添加延迟销毁
            if (notification.GetComponent<AutoDestroy>() == null)
            {
                Destroy(notification, 3f);
            }
            
            Debug.Log("[TreasureGoldLevelUpgradeUI] 显示金币不足提示");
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
            Debug.Log($"[TreasureGoldLevelUpgradeUI] {message}");
            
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
        /// 格式化数字显示（long版本）
        /// </summary>
        private string FormatNumber(long number)
        {
            return TreasureMathSystem_Value.FormatNumber(number);
        }
    }
    
    /// <summary>
    /// 自动销毁组件（可选）
    /// 如果金币不足提示prefab需要自动销毁，可以添加这个组件
    /// </summary>
    public class AutoDestroy : MonoBehaviour
    {
        [SerializeField] private float destroyDelay = 2f;
        
        private void Start()
        {
            Destroy(gameObject, destroyDelay);
        }
    }
}
