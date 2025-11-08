using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq;
using UnityEngine.SceneManagement;

namespace TreasureSystem
{
    /// <summary>
    /// 宝物升级场景管理器
    /// 管理独立升级场景的初始化、UI更新和交互
    /// 🆕 独立场景版本
    /// </summary>
    public class TreasureUpgradeSceneManager : MonoBehaviour
    {
        public static TreasureUpgradeSceneManager Instance { get; private set; }
        
        [Header("==== 场景引用 ====")]
        [SerializeField] private string previousSceneName = "主界面";  // 返回的场景名称
        
        [Header("==== 宝物展示区 ====")]
        [SerializeField] private Image treasureIcon;                   // 宝物图标
        [SerializeField] private TextMeshProUGUI treasureNameText;     // 宝物名称
        [SerializeField] private TextMeshProUGUI rarityText;           // 稀有度
        [SerializeField] private TextMeshProUGUI levelStarText;        // 等级+星级显示
        
        [Header("==== 属性显示 ====")]
        [SerializeField] private TextMeshProUGUI qualityText;          // 品质
        [SerializeField] private TextMeshProUGUI valueText;            // 价值
        [SerializeField] private TextMeshProUGUI maxLevelText;         // 等级上限
        [SerializeField] private TextMeshProUGUI statusText;           // 状态
        
        [Header("==== 升级控制 ====")]
        [SerializeField] private Slider levelSlider;                   // 等级滑条
        [SerializeField] private TextMeshProUGUI currentLevelText;     // 当前等级
        [SerializeField] private TextMeshProUGUI targetLevelText;      // 目标等级
        [SerializeField] private TextMeshProUGUI upgradeCostText;      // 升级消耗
        [SerializeField] private TextMeshProUGUI materialOwnedText;    // 拥有材料
        [SerializeField] private TextMeshProUGUI upgradePreviewCurrentText;   // 升级预览-当前状态
        [SerializeField] private TextMeshProUGUI upgradePreviewTargetText;    // 升级预览-目标状态
        
        [Header("==== 按钮 ====")]
        [SerializeField] private Button upgradeButton;                 // 升级按钮
        [SerializeField] private Button upgradeMaxButton;              // 升满按钮
        [SerializeField] private Button breakthroughModeButton;        // 切换突破模式按钮
        [SerializeField] private Button breakthroughButton;            // 突破按钮
        [SerializeField] private Button backButton;                    // 返回按钮
        
        [Header("==== 面板 ====")]
        [SerializeField] private GameObject upgradePanel;              // 升级面板
        [SerializeField] private GameObject breakthroughPanel;         // 突破面板
        [SerializeField] private Button backToMainButton;                  // 返回按钮

        [Header("==== 突破显示 ====")]
        [SerializeField] private TextMeshProUGUI breakthroughCurrentLevelText;  // 当前等级上限
        [SerializeField] private TextMeshProUGUI breakthroughTargetLevelText;   // 突破后等级上限
        
        [Header("==== 突破材料 - 凝心露 ====")]
        [SerializeField] private TextMeshProUGUI concentrationDewOwnedText;     // 凝心露-拥有数量
        [SerializeField] private TextMeshProUGUI concentrationDewNeededText;    // 凝心露-需要数量
        
        [Header("==== 突破材料 - 翠心珠 ====")]
        [SerializeField] private TextMeshProUGUI emeraldPearlOwnedText;         // 翠心珠-拥有数量
        [SerializeField] private TextMeshProUGUI emeraldPearlNeededText;        // 翠心珠-需要数量
        
        [Header("==== 特效和音效 ====")]
        [SerializeField] private GameObject upgradeSuccessEffect;      // 升级成功特效
        [SerializeField] private GameObject breakthroughSuccessEffect; // 突破成功特效
        [SerializeField] private AudioClip upgradeSound;               // 升级音效
        [SerializeField] private AudioClip breakthroughSound;          // 突破音效
        private AudioSource audioSource;
        
        // 私有变量
        private TreasureInstance _currentTreasure;
        private int _targetLevel;
        private bool _isBreakthroughMode = false;
        
        private void Awake()
        {
            // 单例
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                return;
            }
            
            // 获取AudioSource
            audioSource = GetComponent<AudioSource>();
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
            }
        }
        
        private void Start()
        {
            Debug.Log($"[TreasureUpgradeSceneManager] ========== Start 开始执行 ==========");
            
            // 🔧 确保TreasureUpgradeManager存在
            EnsureTreasureUpgradeManager();
            
            Debug.Log($"[TreasureUpgradeSceneManager] → 调用 InitializeScene()");
            InitializeScene();
            
            Debug.Log($"[TreasureUpgradeSceneManager] → 调用 BindButtons()");
            BindButtons();
            
            Debug.Log($"[TreasureUpgradeSceneManager] ========== Start 执行完成 ==========");
        }
        
        /// <summary>
        /// 初始化场景
        /// </summary>
        private void InitializeScene()
        {
            Debug.Log($"[InitializeScene] ========== 开始初始化场景 ==========");
            
            // 从数据传递获取宝物
            Debug.Log($"[InitializeScene] → 获取传递的宝物数据");
            _currentTreasure = TreasureSceneTransition.GetTransferredTreasure();
            
            if (_currentTreasure == null)
            {
                Debug.LogError("[TreasureUpgradeSceneManager] 未找到宝物数据，返回上一场景");
                ReturnToPreviousScene();
                return;
            }
            
            Debug.Log($"[InitializeScene] → 宝物ID: {_currentTreasure?.TreasureID}");
            
            // 🔧 确保我们操作的是PlayerData中的宝物实例（引用）
            _currentTreasure = GetTreasureFromPlayerData(_currentTreasure.TreasureID);
            
            if (_currentTreasure == null)
            {
                Debug.LogError("[InitializeScene] ❌ 在PlayerData中未找到宝物！初始化失败！");
                ReturnToPreviousScene();
                return;
            }
            
            Debug.Log($"[InitializeScene] ✅ 宝物数据获取成功: {_currentTreasure.Template?.treasureName}");
            
            _targetLevel = _currentTreasure.Level;
            
            // 🔧 输出调试信息
            Debug.Log($"[TreasureUpgradeSceneManager] 场景初始化完成: {_currentTreasure.TreasureID}");
            Debug.Log($"  等级: {_currentTreasure.Level}, 星级: {_currentTreasure.Star}");
            Debug.Log($"  品质: {_currentTreasure.Quality}, 价值: {_currentTreasure.GetActualValue()}");
            Debug.Log($"  上限: {_currentTreasure.MaxLevel}");
            
            // 初始化UI
            Debug.Log($"[InitializeScene] → 调用 UpdateAllUI()");
            UpdateAllUI();
            
            // 默认显示升级模式
            Debug.Log($"[InitializeScene] → 切换到升级模式");
            SwitchToUpgradeMode();
            
            Debug.Log($"[InitializeScene] ========== 场景初始化完成 ==========");
        }
        
        /// <summary>
        /// 绑定所有按钮事件
        /// </summary>
        private void BindButtons()
        {
            if (upgradeButton != null)
                upgradeButton.onClick.AddListener(OnUpgradeClick);
                
            if (upgradeMaxButton != null)
                upgradeMaxButton.onClick.AddListener(OnUpgradeMaxClick);
                
            if (breakthroughModeButton != null)
                breakthroughModeButton.onClick.AddListener(ToggleMode);
                
            if (breakthroughButton != null)
                breakthroughButton.onClick.AddListener(OnBreakthroughClick);
                
            if (backButton != null)
                backButton.onClick.AddListener(OnBackButtonClick);

            if (backToMainButton != null)
                backToMainButton.onClick.AddListener(OnBackButtonMainClicked);

            if (levelSlider != null)
            {
                // 🔧 强制设置滑条为可交互（如果在Inspector中误设置为non-interactive）
                if (!levelSlider.interactable)
                {
                    Debug.LogWarning("[BindButtons] ⚠️ 滑条被设置为non-interactive，正在强制启用...");
                    levelSlider.interactable = true;
                }
                
                levelSlider.onValueChanged.AddListener(OnLevelSliderChanged);
                Debug.Log($"[BindButtons] ✅ 滑条事件已绑定 - interactable: {levelSlider.interactable}");
            }
            else
            {
                Debug.LogError("[BindButtons] ❌ levelSlider未连接到Inspector！");
            }
        }
        
        /// <summary>
        /// 更新所有UI
        /// </summary>
        private void UpdateAllUI()
        {
            Debug.Log($"[UpdateAllUI] ========== 开始更新所有UI ==========");
            
            Debug.Log($"[UpdateAllUI] → 1. 更新宝物显示");
            UpdateTreasureDisplay();
            
            Debug.Log($"[UpdateAllUI] → 2. 更新属性显示");
            UpdateAttributesDisplay();
            
            Debug.Log($"[UpdateAllUI] → 3. 更新升级UI");
            UpdateUpgradeUI();
            
            Debug.Log($"[UpdateAllUI] → 4. 更新突破UI");
            UpdateBreakthroughUI();
            
            Debug.Log($"[UpdateAllUI] ========== 所有UI更新完成 ==========");
        }
        
        /// <summary>
        /// 更新宝物展示
        /// </summary>
        private void UpdateTreasureDisplay()
        {
            if (_currentTreasure == null || _currentTreasure.Template == null) return;
            
            // 宝物名称
            if (treasureNameText != null)
                treasureNameText.text = _currentTreasure.Template.treasureName;
            
            // 稀有度（使用实际稀有度，考虑升阶）
            if (rarityText != null)
            {
                TreasureRarity actualRarity = _currentTreasure.GetCurrentRarity();
                rarityText.text = actualRarity.ToString();
                rarityText.color = GetRarityColor(actualRarity);
            }
            
            // 等级+星级
            if (levelStarText != null)
            {
                levelStarText.text = $"Lv.{_currentTreasure.Level}  {_currentTreasure.Star}星";
            }
            
            // 加载图标
            LoadTreasureIcon();
        }
        
        /// <summary>
        /// 加载宝物图标
        /// </summary>
        private void LoadTreasureIcon()
        {
            // 🔧 详细的调试信息
            if (treasureIcon == null)
            {
                Debug.LogError("[TreasureUpgradeSceneManager] treasureIcon Image组件未连接！请在Inspector中连接");
                return;
            }
            
            if (_currentTreasure == null)
            {
                Debug.LogError("[TreasureUpgradeSceneManager] _currentTreasure为空");
                return;
            }
            
            if (_currentTreasure.Template == null)
            {
                Debug.LogError($"[TreasureUpgradeSceneManager] 宝物 {_currentTreasure.TreasureID} 的Template为空！");
                Debug.LogError("可能原因：1) TreasureAdapter未初始化 2) CSV配置中没有此宝物 3) TreasureID不匹配");
                return;
            }
            
            Debug.Log($"[LoadIcon] 开始加载图标，宝物ID: {_currentTreasure.TreasureID}");
            Debug.Log($"[LoadIcon] Template名称: {_currentTreasure.Template.treasureName}");
            
            // 🔧 优先使用FullSprite
            var iconSprite = _currentTreasure.Template.FullSprite;
            
            if (iconSprite != null)
            {
                // 直接使用已加载的Sprite
                treasureIcon.sprite = iconSprite;
                Debug.Log($"[LoadIcon] ✅ 使用FullSprite显示图标: {iconSprite.name}");
            }
            else if (_currentTreasure.Template.PartSprites != null && _currentTreasure.Template.PartSprites.Count > 0)
            {
                // 使用第一个部件图标
                treasureIcon.sprite = _currentTreasure.Template.PartSprites[0];
                Debug.Log($"[LoadIcon] ✅ 使用PartSprite[0]显示图标: {_currentTreasure.Template.PartSprites[0].name}");
            }
            else
            {
                Debug.LogError($"[LoadIcon] ❌ 宝物 {_currentTreasure.TreasureID} 没有可用的图标！");
                Debug.LogError($"  FullSprite: {(iconSprite == null ? "null" : "有")}");
                Debug.LogError($"  PartSprites: {(_currentTreasure.Template.PartSprites == null ? "null" : $"Count={_currentTreasure.Template.PartSprites.Count}")}");
            }
        }

        private void OnBackButtonMainClicked()
        {
            // 🔧 修复：返回详情界面前设置宝物数据
            if (_currentTreasure != null)
            {
                TreasureDetailSceneData.SetTreasureData(_currentTreasure, true);
                Debug.Log($"[TreasureUpgradeSceneManager] 返回详情界面，已设置宝物数据: {_currentTreasure.TreasureID}");
            }
            
            // 返回上个界面
            SceneManager.LoadScene("宝物详情界面");
        }
        
        /// <summary>
        /// 更新属性显示
        /// </summary>
        private void UpdateAttributesDisplay()
        {
            if (_currentTreasure == null) return;
            
            if (qualityText != null)
                qualityText.text = $"品质: {_currentTreasure.Quality}";
            
            if (valueText != null)
                valueText.text = $"价值: {_currentTreasure.GetActualValue()}";
            
            if (maxLevelText != null)
                maxLevelText.text = $"上限: {_currentTreasure.MaxLevel}级";
            
            if (statusText != null)
            {
                if (_currentTreasure.NeedsBreakthrough())
                    statusText.text = "<color=orange>需要突破</color>";
                else if (_currentTreasure.CanUpgrade())
                    statusText.text = "<color=green>可升级</color>";
                else
                    statusText.text = "<color=#808080>已满级</color>";
            }
        }
        
        /// <summary>
        /// 更新升级UI
        /// </summary>
        private void UpdateUpgradeUI()
        {
            Debug.Log($"[UpdateUpgradeUI] ============ 开始更新升级UI ============");
            
            if (_currentTreasure == null)
            {
                Debug.LogError("[UpdateUpgradeUI] ❌ _currentTreasure为空！");
                return;
            }
            
            Debug.Log($"[UpdateUpgradeUI] ✅ 当前宝物: {_currentTreasure.Template?.treasureName}, 等级:{_currentTreasure.Level}, 目标等级:{_targetLevel}");
            
            // 检查所有UI组件
            Debug.Log($"[UpdateUpgradeUI] UI组件检查:");
            Debug.Log($"  - upgradeCostText: {(upgradeCostText != null ? "✅" : "❌")}");
            Debug.Log($"  - materialOwnedText: {(materialOwnedText != null ? "✅" : "❌")}");
            Debug.Log($"  - upgradePreviewCurrentText: {(upgradePreviewCurrentText != null ? "✅" : "❌")}");
            Debug.Log($"  - upgradePreviewTargetText: {(upgradePreviewTargetText != null ? "✅" : "❌")}");
            
            // 更新滑条
            if (levelSlider != null)
            {
                // 🔧 暂时移除value设置事件的绑定，避免循环触发
                levelSlider.onValueChanged.RemoveListener(OnLevelSliderChanged);
                
                levelSlider.minValue = _currentTreasure.Level;
                levelSlider.maxValue = _currentTreasure.MaxLevel;
                levelSlider.value = _targetLevel;
                levelSlider.interactable = _currentTreasure.CanUpgrade();
                
                // 重新绑定
                levelSlider.onValueChanged.AddListener(OnLevelSliderChanged);
                
                Debug.Log($"[UpdateUpgradeUI] 滑条设置: min={levelSlider.minValue}, max={levelSlider.maxValue}, value={levelSlider.value}, interactable={levelSlider.interactable}");
            }
            else
            {
                Debug.LogWarning("[UpdateUpgradeUI] levelSlider未连接！");
            }
            
            // 当前等级
            if (currentLevelText != null)
                currentLevelText.text = _currentTreasure.Level.ToString();
            
            // 目标等级
            if (targetLevelText != null)
                targetLevelText.text = _targetLevel.ToString();
            
            // 升级消耗
            Debug.Log($"[UpdateUpgradeUI] → 步骤1: 更新升级消耗");
            UpdateUpgradeCost();
            
            // 拥有材料
            Debug.Log($"[UpdateUpgradeUI] → 步骤2: 更新拥有材料");
            UpdateMaterialOwned();
            
            // 升级预览
            Debug.Log($"[UpdateUpgradeUI] → 步骤3: 更新升级预览");
            UpdateUpgradePreview();
            
            // 按钮状态
            Debug.Log($"[UpdateUpgradeUI] → 步骤4: 更新按钮状态");
            UpdateUpgradeButtons();
            
            Debug.Log($"[UpdateUpgradeUI] ============ 升级UI更新完成 ============");
        }
        
        /// <summary>
        /// 更新升级消耗
        /// </summary>
        private void UpdateUpgradeCost()
        {
            if (upgradeCostText == null)
            {
                Debug.LogError("[UpdateUpgradeCost] ❌ upgradeCostText未连接！");
                return;
            }
            
            if (TreasureUpgradeManager.Instance == null)
            {
                Debug.LogError("[UpdateUpgradeCost] ❌ TreasureUpgradeManager.Instance为空！请在场景中添加TreasureUpgradeManager组件！");
                EnsureTreasureUpgradeManager();
                return;
            }
            
            int currentLevel = _currentTreasure.Level;
            int targetLevel = _targetLevel;
            
            Debug.Log($"[UpdateUpgradeCost] 计算消耗: 从Lv.{currentLevel} → Lv.{targetLevel}");
            
            // 🆕 使用带稀有度的成本计算
            int cost = TreasureUpgradeManager.Instance.CalculateTotalUpgradeCostWithRarity(
                _currentTreasure, 
                targetLevel
            );
            
            Debug.Log($"[UpdateUpgradeCost] ✅ 总消耗: {cost} 淬心髓液");
            
            // 确保cost有效
            if (cost >= 0)
            {
                upgradeCostText.text = $"消耗：   <color=yellow>{cost}</color> 淬心髓液";
            }
            else
            {
                upgradeCostText.text = "消耗：   <color=yellow>0</color> 淬心髓液";
            }
        }
        
        /// <summary>
        /// 更新材料拥有量
        /// </summary>
        private void UpdateMaterialOwned()
        {
            if (materialOwnedText == null)
            {
                Debug.LogError("[UpdateMaterialOwned] ❌ materialOwnedText未连接！");
                return;
            }
            
            if (TreasureUpgradeManager.Instance == null)
            {
                Debug.LogError("[UpdateMaterialOwned] ❌ TreasureUpgradeManager.Instance为空！");
                EnsureTreasureUpgradeManager();
                return;
            }
            
            int owned = TreasureUpgradeManager.Instance.GetPlayerHeartEssenceCount();
            // 确保owned有效（应该总是非负数）
            if (owned >= 0)
            {
                materialOwnedText.text = $"（拥有：<color=green>{owned}</color>）";
            }
            else
            {
                materialOwnedText.text = "（拥有：<color=green>0</color>）";
            }
        }
        
        /// <summary>
        /// 更新升级预览
        /// </summary>
        private void UpdateUpgradePreview()
        {
            if (_currentTreasure == null)
            {
                Debug.LogWarning("[TreasureUpgradeSceneManager] UpdateUpgradePreview: _currentTreasure为空");
                return;
            }
            
            int currentLevel = _currentTreasure.Level;
            int currentValue = _currentTreasure.GetActualValue();
            
            // 🔧 修复：先保存原始等级，再计算目标价值
            int originalLevel = _currentTreasure.Level;
            _currentTreasure.Level = _targetLevel;
            int targetValue = _currentTreasure.GetActualValue();
            _currentTreasure.Level = originalLevel; // 恢复原始等级
            
            // 🔧 调试输出
            Debug.Log($"[Preview] 当前等级: {currentLevel}, 目标等级: {_targetLevel}");
            Debug.Log($"[Preview] 当前价值: {currentValue}, 目标价值: {targetValue}");
            
            // 🆕 显示当前状态
            if (upgradePreviewCurrentText != null)
            {
                string currentText = $"等级: {currentLevel}\n\n价值: {currentValue}";
                upgradePreviewCurrentText.text = currentText;
                Debug.Log($"[Preview] ✅ Current Text设置为: {currentText.Replace("\n", " ")}");
            }
            else
            {
                Debug.LogError("[Preview] ❌ upgradePreviewCurrentText未连接！请在Inspector中连接");
            }
            
            // 🆕 显示目标状态
            if (upgradePreviewTargetText != null)
            {
                int levelIncrease = _targetLevel - currentLevel;
                string targetText;
                
                // 确保值有效
                if (levelIncrease > 0 && _targetLevel > 0 && targetValue >= 0)
                {
                    targetText = $"等级: <color=green>{_targetLevel}</color>\n\n价值: <color=green>{targetValue}</color>";
                }
                else if (levelIncrease <= 0)
                {
                    // 如果没有选择升级，显示当前状态
                    targetText = $"等级: {currentLevel}\n\n价值: {currentValue}";
                }
                else
                {
                    // 异常情况
                    targetText = "等级: --\n\n价值: --";
                    Debug.LogWarning($"[Preview] 数据异常: _targetLevel={_targetLevel}, targetValue={targetValue}");
                }
                
                upgradePreviewTargetText.text = targetText;
                Debug.Log($"[Preview] ✅ Target Text设置为: {targetText.Replace("\n", " ").Replace("<color=green>", "").Replace("</color>", "")}");
            }
            else
            {
                Debug.LogError("[Preview] ❌ upgradePreviewTargetText未连接！请在Inspector中连接");
            }
        }
        
        /// <summary>
        /// 更新升级按钮状态
        /// </summary>
        private void UpdateUpgradeButtons()
        {
            if (TreasureUpgradeManager.Instance == null || _currentTreasure == null) return;
            
            // 🔧 使用当前稀有度（考虑升阶）计算成本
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
            
            // 🆕 显示当前等级上限
            if (breakthroughCurrentLevelText != null)
            {
                breakthroughCurrentLevelText.text = $"{currentMaxLevel}";
            }
            
            // 🆕 显示突破后等级上限
            if (breakthroughTargetLevelText != null)
            {
                // 确保nextMaxLevel有效
                if (nextMaxLevel > 0)
                {
                    if (needsBreakthrough)
                    {
                        breakthroughTargetLevelText.text = $"<color=green>{nextMaxLevel}</color>";
                    }
                    else
                    {
                        breakthroughTargetLevelText.text = $"<color=#808080>{nextMaxLevel}</color>";
                    }
                }
                else
                {
                    // 如果nextMaxLevel无效，显示提示信息
                    breakthroughTargetLevelText.text = "<color=#808080>--</color>";
                }
            }
            
            // 突破材料显示
            UpdateBreakthroughMaterials();
            
            // 突破按钮状态（使用当前稀有度）
            if (breakthroughButton != null)
            {
                bool canAfford = TreasureUpgradeManager.Instance.CanAffordBreakthrough(_currentTreasure.GetCurrentRarity(), currentMaxLevel);
                breakthroughButton.interactable = needsBreakthrough && canAfford;
            }
        }
        
        /// <summary>
        /// 更新突破材料显示
        /// </summary>
        private void UpdateBreakthroughMaterials()
        {
            if (_currentTreasure == null || TreasureUpgradeManager.Instance == null) return;
            
            // 🔧 从配置中读取实际消耗（传入当前稀有度，考虑升阶）
            var cost = TreasureUpgradeManager.Instance.GetBreakthroughCost(_currentTreasure.GetCurrentRarity(), _currentTreasure.MaxLevel);
            
            // 确保cost有效
            if (cost.concentrationDew < 0 || cost.emeraldHeartPearl < 0 || cost.heartEssencePill < 0)
            {
                Debug.LogWarning($"[UpdateBreakthroughMaterials] 突破消耗数据异常: 凝心露={cost.concentrationDew}, 翠心珠={cost.emeraldHeartPearl}, 蕴心丹={cost.heartEssencePill}");
                cost = (0, 0, 0); // 使用默认值
            }
            
            // 获取凝心露和翠心珠数量
            int dewOwned = ItemSystem.ItemManager.Instance?.GetItemAmount(24) ?? 0;
            int pearlOwned = ItemSystem.ItemManager.Instance?.GetItemAmount(25) ?? 0;
            
            // 确保拥有数量有效
            dewOwned = dewOwned < 0 ? 0 : dewOwned;
            pearlOwned = pearlOwned < 0 ? 0 : pearlOwned;
            
            // 🆕 凝心露 - 拥有数量
            if (concentrationDewOwnedText != null)
            {
                string dewColor = dewOwned >= cost.concentrationDew ? "green" : "red";
                concentrationDewOwnedText.text = $"<color={dewColor}>{dewOwned}</color>";
            }
            
            // 🆕 凝心露 - 需要数量
            if (concentrationDewNeededText != null)
            {
                concentrationDewNeededText.text = $"<color=yellow>{cost.concentrationDew}</color>";
            }
            
            // 🆕 翠心珠 - 拥有数量
            if (emeraldPearlOwnedText != null)
            {
                string pearlColor = pearlOwned >= cost.emeraldHeartPearl ? "green" : "red";
                emeraldPearlOwnedText.text = $"<color={pearlColor}>{pearlOwned}</color>";
            }
            
            // 🆕 翠心珠 - 需要数量
            if (emeraldPearlNeededText != null)
            {
                emeraldPearlNeededText.text = $"<color=yellow>{cost.emeraldHeartPearl}</color>";
            }
        }
        
        // ========================================
        // UI事件处理
        // ========================================
        
        private void OnLevelSliderChanged(float value)
        {
            _targetLevel = Mathf.RoundToInt(value);
            Debug.Log($"[Slider] 滑条变化: {value} → 目标等级: {_targetLevel}");
            UpdateUpgradeUI();
        }
        
        private void OnUpgradeClick()
        {
            if (_currentTreasure == null || TreasureUpgradeManager.Instance == null) return;
            
            int levelsToUpgrade = _targetLevel - _currentTreasure.Level;
            if (levelsToUpgrade <= 0) return;
            
            bool success = TreasureUpgradeManager.Instance.TryUpgradeTreasure(_currentTreasure, levelsToUpgrade);
            
            if (success)
            {
                PlayUpgradeEffect();
                PlaySound(upgradeSound);
                ShowMessage($"升级成功！{_currentTreasure.Template?.treasureName} 升至{_currentTreasure.Level}级");
                
                _targetLevel = _currentTreasure.Level;
                UpdateAllUI();
            }
            else
            {
                ShowMessage("升级失败！材料不足或已达上限");
            }
        }
        
        private void OnUpgradeMaxClick()
        {
            if (_currentTreasure == null || TreasureUpgradeManager.Instance == null) return;
            
            int maxLevel = TreasureUpgradeManager.Instance.GetMaxAffordableLevel(_currentTreasure);
            _targetLevel = maxLevel;
            
            if (levelSlider != null)
                levelSlider.value = _targetLevel;
            
            UpdateUpgradeUI();
        }
        
        private void OnBreakthroughClick()
        {
            if (_currentTreasure == null || TreasureUpgradeManager.Instance == null) return;
            
            bool success = TreasureUpgradeManager.Instance.TryBreakthroughTreasure(_currentTreasure);
            
            if (success)
            {
                PlayBreakthroughEffect();
                PlaySound(breakthroughSound);
                ShowMessage($"突破成功！等级上限提升至{_currentTreasure.MaxLevel}级");
                
                UpdateAllUI();
                SwitchToUpgradeMode();
            }
            else
            {
                ShowMessage("突破失败！材料不足或未达到突破条件");
            }
        }
        
        private void ToggleMode()
        {
            _isBreakthroughMode = !_isBreakthroughMode;
            
            if (_isBreakthroughMode)
                SwitchToBreakthroughMode();
            else
                SwitchToUpgradeMode();
        }
        
        private void SwitchToUpgradeMode()
        {
            _isBreakthroughMode = false;
            
            if (upgradePanel != null)
                upgradePanel.SetActive(true);
                
            if (breakthroughPanel != null)
                breakthroughPanel.SetActive(false);
                
            if (breakthroughModeButton != null)
            {
                var text = breakthroughModeButton.GetComponentInChildren<TextMeshProUGUI>();
                if (text != null) text.text = "突破模式";
            }
        }
        
        private void SwitchToBreakthroughMode()
        {
            _isBreakthroughMode = true;
            
            if (upgradePanel != null)
                upgradePanel.SetActive(false);
                
            if (breakthroughPanel != null)
                breakthroughPanel.SetActive(true);
                
            if (breakthroughModeButton != null)
            {
                var text = breakthroughModeButton.GetComponentInChildren<TextMeshProUGUI>();
                if (text != null) text.text = "升级模式";
            }
            
            UpdateBreakthroughUI();
        }
        
        /// <summary>
        /// 返回按钮点击 - 智能处理
        /// </summary>
        private void OnBackButtonClick()
        {
            // 🔧 如果在突破模式，则只关闭突破面板，返回升级模式
            if (_isBreakthroughMode)
            {
                SwitchToUpgradeMode();
            }
            else
            {
                // 否则返回上一场景
                ReturnToPreviousScene();
            }
        }
        
        /// <summary>
        /// 返回上一场景
        /// </summary>
        private void ReturnToPreviousScene()
        {
            TreasureSceneTransition.ReturnToPreviousScene(previousSceneName);
        }
        
        // ========================================
        // 辅助方法
        // ========================================
        
        /// <summary>
        /// 确保场景中有TreasureUpgradeManager
        /// </summary>
        private void EnsureTreasureUpgradeManager()
        {
            if (TreasureUpgradeManager.Instance == null)
            {
                Debug.LogWarning("[TreasureUpgradeSceneManager] 场景中没有TreasureUpgradeManager，正在自动创建...");
                
                GameObject managerGO = new GameObject("TreasureUpgradeManager");
                managerGO.AddComponent<TreasureUpgradeManager>();
                
                Debug.Log("[TreasureUpgradeSceneManager] ✅ 已自动创建TreasureUpgradeManager");
            }
        }
        
        private void PlayUpgradeEffect()
        {
            if (upgradeSuccessEffect != null)
            {
                GameObject effect = Instantiate(upgradeSuccessEffect, transform);
                Destroy(effect, 2f);
            }
        }
        
        private void PlayBreakthroughEffect()
        {
            if (breakthroughSuccessEffect != null)
            {
                GameObject effect = Instantiate(breakthroughSuccessEffect, transform);
                Destroy(effect, 3f);
            }
        }
        
        private void PlaySound(AudioClip clip)
        {
            if (audioSource != null && clip != null)
            {
                audioSource.PlayOneShot(clip);
            }
        }
        
        private void ShowMessage(string message)
        {
            Debug.Log($"[TreasureUpgradeScene] {message}");
            // 可以在这里集成UI提示系统
        }
        
        /// <summary>
        /// 🆕 从PlayerData中获取宝物实例（确保引用一致）
        /// </summary>
        private TreasureInstance GetTreasureFromPlayerData(string treasureID)
        {
            if (DigManager.Instance == null || DigManager.Instance.Player == null)
            {
                Debug.LogError("[TreasureUpgradeSceneManager] DigManager或Player为空");
                return null;
            }
            
            // 在PlayerData的Inventory中查找匹配的宝物
            var treasure = DigManager.Instance.Player.Inventory.FirstOrDefault(t => t.TreasureID == treasureID);
            
            if (treasure == null)
            {
                Debug.LogWarning($"[TreasureUpgradeSceneManager] 在PlayerData中未找到宝物: {treasureID}");
                // 尝试在Showcases中查找
                treasure = DigManager.Instance.Player.Showcases?.FirstOrDefault(t => t != null && t.TreasureID == treasureID);
            }
            
            return treasure;
        }
        
        private Color GetRarityColor(TreasureRarity rarity)
        {
            switch (rarity)
            {
                case TreasureRarity.凡品: return new Color(0.8f, 0.8f, 0.8f); // 灰白
                case TreasureRarity.下品: return new Color(0.5f, 1f, 0.5f);    // 绿色
                case TreasureRarity.中品: return new Color(0.5f, 0.5f, 1f);    // 蓝色
                case TreasureRarity.上品: return new Color(0.8f, 0.5f, 1f);    // 紫色
                case TreasureRarity.极品: return new Color(1f, 0.6f, 0f);      // 橙色
                case TreasureRarity.仙品: return new Color(1f, 0.8f, 0f);      // 金色
                case TreasureRarity.完美: return new Color(1f, 0.3f, 0.3f);    // 红色
                case TreasureRarity.先天: return new Color(0.3f, 1f, 1f);      // 青色
                case TreasureRarity.至宝: return new Color(1f, 1f, 0.5f);      // 明黄
                default: return Color.white;
            }
        }
    }
}
