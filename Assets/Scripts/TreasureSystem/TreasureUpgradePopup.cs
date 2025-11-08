using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TreasureSystem
{
    /// <summary>
    /// 宝物升级弹窗 - 用于宝物升级和突破
    /// 🆕 宝物改革系统UI
    /// </summary>
    public class TreasureUpgradePopup : MonoBehaviour
    {
        [Header("==== 宝物信息显示 ====")]
        [SerializeField] private Image treasureIcon;                    // 宝物图标
        [SerializeField] private TextMeshProUGUI treasureNameText;      // 宝物名称
        [SerializeField] private TextMeshProUGUI treasureRarityText;    // 宝物稀有度
        
        [Header("==== 宝物属性显示 ====")]
        [SerializeField] private TextMeshProUGUI levelText;             // 当前等级（大字号）
        [SerializeField] private TextMeshProUGUI starText;              // 当前星级（大字号）
        [SerializeField] private TextMeshProUGUI qualityText;           // 当前品质
        [SerializeField] private TextMeshProUGUI valueText;             // 当前价值
        [SerializeField] private TextMeshProUGUI maxLevelText;          // 等级上限显示
        
        [Header("==== 升级相关 ====")]
        [SerializeField] private GameObject upgradePanel;               // 升级面板
        [SerializeField] private Slider levelSlider;                    // 升级目标等级滑条
        [SerializeField] private TextMeshProUGUI targetLevelText;       // 目标等级显示
        [SerializeField] private TextMeshProUGUI upgradeCostText;       // 升级消耗显示
        [SerializeField] private TextMeshProUGUI materialCountText;     // 当前拥有材料数量
        [SerializeField] private Button upgradeButton;                  // 升级按钮
        [SerializeField] private Button upgradeMaxButton;               // 升满按钮
        [SerializeField] private TextMeshProUGUI upgradePreviewText;    // 升级预览（等级、价值变化）
        
        [Header("==== 突破相关 ====")]
        [SerializeField] private GameObject breakthroughPanel;          // 突破面板
        [SerializeField] private TextMeshProUGUI breakthroughInfoText;  // 突破信息（当前上限→新上限）
        [SerializeField] private TextMeshProUGUI breakthroughCostText;  // 突破消耗显示
        [SerializeField] private TextMeshProUGUI breakthroughMaterialText; // 突破材料拥有数量
        [SerializeField] private Button breakthroughButton;             // 突破按钮
        [SerializeField] private TextMeshProUGUI breakthroughTipText;   // 突破提示文本
        
        [Header("==== 通用按钮 ====")]
        [SerializeField] private Button closeButton;                    // 关闭按钮
        [SerializeField] private Toggle modeToggle;                     // 模式切换（升级/突破）
        [SerializeField] private TextMeshProUGUI modeToggleLabel;       // 模式切换标签
        
        [Header("==== 特效和音效（可选） ====")]
        [SerializeField] private GameObject upgradeSuccessEffect;       // 升级成功特效
        [SerializeField] private GameObject breakthroughSuccessEffect;  // 突破成功特效
        [SerializeField] private AudioClip upgradeSound;                // 升级音效
        [SerializeField] private AudioClip breakthroughSound;           // 突破音效
        
        // 私有变量
        private TreasureInstance _currentTreasure;
        private int _targetLevel;
        private bool _isUpgradeMode = true;
        private System.Action _onComplete;
        
        private void Start()
        {
            InitializeUI();
        }
        
        /// <summary>
        /// 初始化UI
        /// </summary>
        private void InitializeUI()
        {
            // 绑定按钮事件
            if (upgradeButton != null)
                upgradeButton.onClick.AddListener(OnUpgradeButtonClick);
                
            if (upgradeMaxButton != null)
                upgradeMaxButton.onClick.AddListener(OnUpgradeMaxButtonClick);
                
            if (breakthroughButton != null)
                breakthroughButton.onClick.AddListener(OnBreakthroughButtonClick);
                
            if (closeButton != null)
                closeButton.onClick.AddListener(OnCloseButtonClick);
                
            if (modeToggle != null)
                modeToggle.onValueChanged.AddListener(OnModeToggleChanged);
            
            // 绑定滑条事件
            if (levelSlider != null)
                levelSlider.onValueChanged.AddListener(OnLevelSliderChanged);
                
            // 默认隐藏
            gameObject.SetActive(false);
        }
        
        /// <summary>
        /// 显示宝物升级弹窗
        /// </summary>
        public void ShowPopup(TreasureInstance treasure, System.Action onComplete = null)
        {
            if (treasure == null)
            {
                Debug.LogError("[TreasureUpgradePopup] treasure为空");
                return;
            }
            
            _currentTreasure = treasure;
            _onComplete = onComplete;
            _targetLevel = treasure.Level;
            
            // 显示弹窗
            gameObject.SetActive(true);
            
            // 更新UI
            UpdateAllUI();
            
            // 默认显示升级面板
            SwitchToUpgradeMode();
        }
        
        /// <summary>
        /// 更新所有UI
        /// </summary>
        private void UpdateAllUI()
        {
            UpdateTreasureInfo();
            UpdateTreasureStats();
            UpdateUpgradeUI();
            UpdateBreakthroughUI();
        }
        
        /// <summary>
        /// 更新宝物基础信息
        /// </summary>
        private void UpdateTreasureInfo()
        {
            if (_currentTreasure == null || _currentTreasure.Template == null) return;
            
            // 宝物名称
            if (treasureNameText != null)
                treasureNameText.text = _currentTreasure.Template.treasureName;
            
            // 稀有度（使用当前稀有度，考虑升阶）
            if (treasureRarityText != null)
                treasureRarityText.text = _currentTreasure.GetCurrentRarity().ToString();
            
            // 宝物图标
            if (treasureIcon != null)
                LoadTreasureIcon();
        }
        
        /// <summary>
        /// 加载宝物图标
        /// </summary>
        private void LoadTreasureIcon()
        {
            if (_currentTreasure?.Template == null) return;
            
            // 使用Addressables加载图标
            // 使用FullSprite作为图标
            var iconSprite = _currentTreasure.Template.FullSprite;
            if (iconSprite == null && _currentTreasure.Template.PartSprites != null && _currentTreasure.Template.PartSprites.Count > 0)
            {
                iconSprite = _currentTreasure.Template.PartSprites[0];
            }
            
            string iconPath = iconSprite != null ? iconSprite.name : null;
                
            if (string.IsNullOrEmpty(iconPath)) return;
            
            UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(iconPath).Completed += (handle) =>
            {
                if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded && treasureIcon != null)
                {
                    treasureIcon.sprite = handle.Result;
                }
            };
        }
        
        /// <summary>
        /// 更新宝物属性显示
        /// </summary>
        private void UpdateTreasureStats()
        {
            if (_currentTreasure == null) return;
            
            // 等级
            if (levelText != null)
                levelText.text = $"Lv.{_currentTreasure.Level}";
            
            // 星级
            if (starText != null)
                starText.text = $"★{_currentTreasure.Star}";
            
            // 品质
            if (qualityText != null)
                qualityText.text = $"品质: {_currentTreasure.Quality}";
            
            // 价值
            if (valueText != null)
                valueText.text = $"价值: {_currentTreasure.GetActualValue()}";
            
            // 等级上限
            if (maxLevelText != null)
                maxLevelText.text = $"上限: {_currentTreasure.MaxLevel}级";
        }
        
        /// <summary>
        /// 更新升级UI
        /// </summary>
        private void UpdateUpgradeUI()
        {
            if (_currentTreasure == null) return;
            
            bool canUpgrade = _currentTreasure.CanUpgrade();
            
            // 升级滑条
            if (levelSlider != null)
            {
                levelSlider.minValue = _currentTreasure.Level;
                levelSlider.maxValue = _currentTreasure.MaxLevel;
                levelSlider.value = _targetLevel;
                levelSlider.interactable = canUpgrade;
            }
            
            // 目标等级
            if (targetLevelText != null)
                targetLevelText.text = _targetLevel.ToString();
            
            // 升级消耗
            UpdateUpgradeCost();
            
            // 材料数量
            UpdateMaterialCount();
            
            // 升级预览
            UpdateUpgradePreview();
            
            // 按钮状态
            UpdateUpgradeButtons();
        }
        
        /// <summary>
        /// 更新升级消耗显示
        /// </summary>
        private void UpdateUpgradeCost()
        {
            if (TreasureUpgradeManager.Instance == null || _currentTreasure == null)
            {
                if (upgradeCostText != null)
                    upgradeCostText.text = "消耗: -";
                return;
            }
            
            // 🔧 使用当前稀有度（考虑升阶）
            int cost = TreasureUpgradeManager.Instance.CalculateTotalUpgradeCost(
                _currentTreasure.GetCurrentRarity(),
                _currentTreasure.Level, 
                _targetLevel
            );
            
            if (upgradeCostText != null)
            {
                // 确保cost有效
                if (cost >= 0)
                {
                    upgradeCostText.text = $"消耗: <color=yellow>{cost}</color> 淬心髓液";
                }
                else
                {
                    upgradeCostText.text = "消耗: <color=yellow>0</color> 淬心髓液";
                }
            }
        }
        
        /// <summary>
        /// 更新材料数量显示
        /// </summary>
        private void UpdateMaterialCount()
        {
            if (TreasureUpgradeManager.Instance == null)
            {
                if (materialCountText != null)
                    materialCountText.text = "拥有: -";
                return;
            }
            
            int owned = TreasureUpgradeManager.Instance.GetPlayerHeartEssenceCount();
            if (materialCountText != null)
            {
                // 确保owned有效
                if (owned >= 0)
                {
                    materialCountText.text = $"拥有: <color=green>{owned}</color>";
                }
                else
                {
                    materialCountText.text = "拥有: <color=green>0</color>";
                }
            }
        }
        
        /// <summary>
        /// 更新升级预览
        /// </summary>
        private void UpdateUpgradePreview()
        {
            if (_currentTreasure == null || upgradePreviewText == null) return;
            
            int currentLevel = _currentTreasure.Level;
            int currentValue = _currentTreasure.GetActualValue();
            
            // 计算升级后的价值
            int tempLevel = _currentTreasure.Level;
            _currentTreasure.Level = _targetLevel;
            int newValue = _currentTreasure.GetActualValue();
            _currentTreasure.Level = tempLevel; // 恢复原等级
            
            int levelIncrease = _targetLevel - currentLevel;
            int valueIncrease = newValue - currentValue;
            
            // 确保值有效
            if (levelIncrease > 0 && _targetLevel > 0 && newValue >= 0)
            {
                upgradePreviewText.text = 
                    $"等级: {currentLevel} → <color=green>{_targetLevel}</color> (+{levelIncrease})\n" +
                    $"价值: {currentValue} → <color=green>{newValue}</color> (+{valueIncrease})";
            }
            else if (levelIncrease <= 0)
            {
                upgradePreviewText.text = "请选择目标等级";
            }
            else
            {
                // 异常情况
                upgradePreviewText.text = "数据异常，请重试";
                Debug.LogWarning($"[TreasureUpgradePopup] 升级预览数据异常: _targetLevel={_targetLevel}, newValue={newValue}");
            }
        }
        
        /// <summary>
        /// 更新升级按钮状态
        /// </summary>
        private void UpdateUpgradeButtons()
        {
            if (TreasureUpgradeManager.Instance == null || _currentTreasure == null) return;
            
            // 🔧 使用当前稀有度（考虑升阶）
            int cost = TreasureUpgradeManager.Instance.CalculateTotalUpgradeCost(
                _currentTreasure.GetCurrentRarity(),
                _currentTreasure.Level, 
                _targetLevel
            );
            int owned = TreasureUpgradeManager.Instance.GetPlayerHeartEssenceCount();
            
            bool canAfford = owned >= cost && _targetLevel > _currentTreasure.Level;
            
            if (upgradeButton != null)
                upgradeButton.interactable = canAfford;
            
            if (upgradeMaxButton != null)
            {
                int maxLevel = TreasureUpgradeManager.Instance.GetMaxAffordableLevel(_currentTreasure);
                upgradeMaxButton.interactable = maxLevel > _currentTreasure.Level;
            }
        }
        
        /// <summary>
        /// 更新突破UI
        /// </summary>
        private void UpdateBreakthroughUI()
        {
            if (_currentTreasure == null || TreasureUpgradeManager.Instance == null) return;
            
            bool needsBreakthrough = _currentTreasure.NeedsBreakthrough();
            int currentMaxLevel = _currentTreasure.MaxLevel;
            // 🔧 使用当前稀有度（考虑升阶）
            int nextMaxLevel = TreasureUpgradeManager.Instance.GetBreakthroughNewMaxLevel(_currentTreasure.GetCurrentRarity(), currentMaxLevel);
            
            // 突破信息
            if (breakthroughInfoText != null)
            {
                // 确保nextMaxLevel有效
                if (nextMaxLevel > 0)
                {
                    if (needsBreakthrough)
                    {
                        breakthroughInfoText.text = 
                            $"<size=24>等级上限突破</size>\n\n" +
                            $"{currentMaxLevel}级 → <color=green>{nextMaxLevel}级</color>";
                    }
                    else
                    {
                        breakthroughInfoText.text = 
                            $"<size=24>等级上限突破</size>\n\n" +
                            $"<color=#808080>需要达到{currentMaxLevel}级才能突破\n下一级上限：{nextMaxLevel}级</color>";
                    }
                }
                else
                {
                    // 如果nextMaxLevel无效
                    breakthroughInfoText.text = 
                        $"<size=24>等级上限突破</size>\n\n" +
                        $"<color=#808080>需要达到{currentMaxLevel}级才能突破</color>";
                }
            }
            
            // 突破消耗（从Manager获取）
            UpdateBreakthroughCost();
            
            // 突破材料数量
            UpdateBreakthroughMaterialCount();
            
            // 突破按钮状态
            UpdateBreakthroughButton();
            
            // 突破提示
            UpdateBreakthroughTip();
        }
        
        /// <summary>
        /// 更新突破消耗显示
        /// </summary>
        private void UpdateBreakthroughCost()
        {
            if (breakthroughCostText == null) return;
            
            // 这里简化显示，实际从TreasureBreakthrough.csv读取
            // 可以调用TreasureUpgradeManager的相应方法
            breakthroughCostText.text = "消耗:\n凝心露 x1\n翠心珠 x0";
        }
        
        /// <summary>
        /// 更新突破材料数量
        /// </summary>
        private void UpdateBreakthroughMaterialCount()
        {
            if (breakthroughMaterialText == null) return;
            
            // 获取凝心露和翠心珠数量
            int dewCount = ItemSystem.ItemManager.Instance?.GetItemAmount(24) ?? 0;
            int pearlCount = ItemSystem.ItemManager.Instance?.GetItemAmount(25) ?? 0;
            
            breakthroughMaterialText.text = 
                $"拥有:\n" +
                $"凝心露 <color=green>{dewCount}</color>\n" +
                $"翠心珠 <color=green>{pearlCount}</color>";
        }
        
        /// <summary>
        /// 更新突破按钮状态
        /// </summary>
        private void UpdateBreakthroughButton()
        {
            if (breakthroughButton == null || _currentTreasure == null) return;
            
            bool needsBreakthrough = _currentTreasure.NeedsBreakthrough();
            // 🔧 使用当前稀有度（考虑升阶）
            bool canAfford = TreasureUpgradeManager.Instance?.CanAffordBreakthrough(_currentTreasure.GetCurrentRarity(), _currentTreasure.MaxLevel) ?? false;
            
            breakthroughButton.interactable = needsBreakthrough && canAfford;
        }
        
        /// <summary>
        /// 更新突破提示
        /// </summary>
        private void UpdateBreakthroughTip()
        {
            if (breakthroughTipText == null || _currentTreasure == null) return;
            
            if (_currentTreasure.Level < _currentTreasure.MaxLevel)
            {
                breakthroughTipText.text = $"<color=orange>需要达到{_currentTreasure.MaxLevel}级才能突破</color>";
            }
            // 🔧 使用当前稀有度（考虑升阶）
            else if (!TreasureUpgradeManager.Instance.CanAffordBreakthrough(_currentTreasure.GetCurrentRarity(), _currentTreasure.MaxLevel))
            {
                breakthroughTipText.text = "<color=red>突破材料不足</color>";
            }
            else
            {
                breakthroughTipText.text = "<color=green>可以进行突破！</color>";
            }
        }
        
        // ========================================
        // UI事件处理
        // ========================================
        
        /// <summary>
        /// 等级滑条变化
        /// </summary>
        private void OnLevelSliderChanged(float value)
        {
            _targetLevel = Mathf.RoundToInt(value);
            UpdateUpgradeUI();
        }
        
        /// <summary>
        /// 升级按钮点击
        /// </summary>
        private void OnUpgradeButtonClick()
        {
            if (_currentTreasure == null || TreasureUpgradeManager.Instance == null) return;
            
            int levelsToUpgrade = _targetLevel - _currentTreasure.Level;
            if (levelsToUpgrade <= 0) return;
            
            bool success = TreasureUpgradeManager.Instance.TryUpgradeTreasure(_currentTreasure, levelsToUpgrade);
            
            if (success)
            {
                // 播放升级成功特效
                PlayUpgradeEffect();
                
                // 显示成功提示
                ShowMessage($"升级成功！宝物升至{_currentTreasure.Level}级");
                
                // 更新UI
                _targetLevel = _currentTreasure.Level;
                UpdateAllUI();
                
                // 调用回调
                _onComplete?.Invoke();
            }
            else
            {
                ShowMessage("升级失败！材料不足或已达上限");
            }
        }
        
        /// <summary>
        /// 升满按钮点击
        /// </summary>
        private void OnUpgradeMaxButtonClick()
        {
            if (_currentTreasure == null || TreasureUpgradeManager.Instance == null) return;
            
            int maxLevel = TreasureUpgradeManager.Instance.GetMaxAffordableLevel(_currentTreasure);
            _targetLevel = maxLevel;
            
            if (levelSlider != null)
                levelSlider.value = _targetLevel;
            
            UpdateUpgradeUI();
        }
        
        /// <summary>
        /// 突破按钮点击
        /// </summary>
        private void OnBreakthroughButtonClick()
        {
            if (_currentTreasure == null || TreasureUpgradeManager.Instance == null) return;
            
            bool success = TreasureUpgradeManager.Instance.TryBreakthroughTreasure(_currentTreasure);
            
            if (success)
            {
                // 播放突破成功特效
                PlayBreakthroughEffect();
                
                // 显示成功提示
                ShowMessage($"突破成功！等级上限提升至{_currentTreasure.MaxLevel}级");
                
                // 更新UI
                UpdateAllUI();
                
                // 切换到升级模式
                SwitchToUpgradeMode();
                
                // 调用回调
                _onComplete?.Invoke();
            }
            else
            {
                ShowMessage("突破失败！材料不足或未达到突破条件");
            }
        }
        
        /// <summary>
        /// 模式切换
        /// </summary>
        private void OnModeToggleChanged(bool isOn)
        {
            _isUpgradeMode = !isOn;
            
            if (_isUpgradeMode)
                SwitchToUpgradeMode();
            else
                SwitchToBreakthroughMode();
        }
        
        /// <summary>
        /// 切换到升级模式
        /// </summary>
        private void SwitchToUpgradeMode()
        {
            _isUpgradeMode = true;
            
            if (upgradePanel != null)
                upgradePanel.SetActive(true);
                
            if (breakthroughPanel != null)
                breakthroughPanel.SetActive(false);
                
            if (modeToggleLabel != null)
                modeToggleLabel.text = "升级模式";
        }
        
        /// <summary>
        /// 切换到突破模式
        /// </summary>
        private void SwitchToBreakthroughMode()
        {
            _isUpgradeMode = false;
            
            if (upgradePanel != null)
                upgradePanel.SetActive(false);
                
            if (breakthroughPanel != null)
                breakthroughPanel.SetActive(true);
                
            if (modeToggleLabel != null)
                modeToggleLabel.text = "突破模式";
        }
        
        /// <summary>
        /// 关闭按钮点击
        /// </summary>
        private void OnCloseButtonClick()
        {
            gameObject.SetActive(false);
        }
        
        // ========================================
        // 辅助方法
        // ========================================
        
        /// <summary>
        /// 播放升级特效
        /// </summary>
        private void PlayUpgradeEffect()
        {
            if (upgradeSuccessEffect != null)
            {
                GameObject effect = Instantiate(upgradeSuccessEffect, transform);
                Destroy(effect, 2f);
            }
            
            if (upgradeSound != null && AudioSource.FindObjectOfType<AudioSource>() != null)
            {
                AudioSource.PlayClipAtPoint(upgradeSound, Camera.main.transform.position);
            }
        }
        
        /// <summary>
        /// 播放突破特效
        /// </summary>
        private void PlayBreakthroughEffect()
        {
            if (breakthroughSuccessEffect != null)
            {
                GameObject effect = Instantiate(breakthroughSuccessEffect, transform);
                Destroy(effect, 2f);
            }
            
            if (breakthroughSound != null && AudioSource.FindObjectOfType<AudioSource>() != null)
            {
                AudioSource.PlayClipAtPoint(breakthroughSound, Camera.main.transform.position);
            }
        }
        
        /// <summary>
        /// 显示提示消息
        /// </summary>
        private void ShowMessage(string message)
        {
            Debug.Log($"[TreasureUpgradePopup] {message}");
            
            // 这里可以集成到现有的提示系统
            // UIManager.Instance?.ShowMessage(message);
        }
    }
}

