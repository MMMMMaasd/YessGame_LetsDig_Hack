using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TreasureSystem
{
    /// <summary>
    /// 宝物详情Scene的UI管理器
    /// </summary>
    public class TreasureDetailSceneUI : MonoBehaviour
    {
    [Header("宝物信息显示")]
    [SerializeField] private Image treasureIcon;                // 宝物插画（中间大图）
    [SerializeField] private TextMeshProUGUI treasureNameText;  // 宝物名称（上方）
    [SerializeField] private Image rarityNameTag;               // 品阶/稀有度图片标签（上方）
    [SerializeField] private TextMeshProUGUI valueText;         // 宝物价值文本（下方）
    [SerializeField] private TextMeshProUGUI incomeText;        // 赚钱速度文本（下方）
    [SerializeField] private TextMeshProUGUI qualityText;       // 品质文本（下方）
    [SerializeField] private TextMeshProUGUI goldLevelText;     // 🆕 赚金等级文本
    [SerializeField] private TextMeshProUGUI valueLevelText;    // 🆕 价值等级文本
        
        [Header("功能按钮")]
        [SerializeField] private Button makeMoneyButton;            // 赚钱按钮（默认选中）
        [SerializeField] private Button upgradeButton;              // 升级按钮
        [SerializeField] private Button enhanceButton;              // 淬炼按钮
        [SerializeField] private Button rankUpButton;               // 升阶按钮
        [SerializeField] private Button starUpButton;               // 升星按钮
        [SerializeField] private Button skillButton;                // 技能按钮
        [SerializeField] private Button backButton;                 // 返回按钮
        
        [Header("界面面板（6个面板占据同一区域）")]
        [SerializeField] private GameObject makeMoneyPopup;         // 赚钱界面（默认显示）
        [SerializeField] private GameObject upgradePopup;           // 升级界面
        [SerializeField] private GameObject enhancePopup;           // 淬炼界面
        [SerializeField] private GameObject rankUpPopup;            // 升阶界面
        [SerializeField] private GameObject starUpPopup;            // 升星界面
        [SerializeField] private GameObject skillPopup;             // 技能界面
        
        [Header("宝物技能系统 🆕")]
        [SerializeField] private TreasureSkillUI treasureSkillUI;   // 宝物技能UI 🆕
        
        [Header("特效系统")]
        [SerializeField] private ParticleSystem rarityParticleSystem;   // 品阶特效粒子系统
        [SerializeField] private Material xianPinMaterial;              // 仙品品阶专用材质
        
        // 私有变量
        private object _treasureData;
        private bool _isOwned;
        
        void Start()
        {
            InitializeUI();
            LoadTreasureData();
            
            // 🆕 订阅宝物属性变化事件
            TreasureUpgradeManager.OnTreasureUpgraded += OnTreasureStatsChanged;        // 统一事件
            
            // 🆕 设置初始状态：默认显示赚钱界面
            SwitchToPanel(makeMoneyPopup);
        }
        
        private void OnDestroy()
        {
            // 🆕 取消事件订阅，防止内存泄漏
            TreasureUpgradeManager.OnTreasureUpgraded -= OnTreasureStatsChanged;
        }
        
        /// <summary>
        /// 🆕 宝物属性变化后的通用刷新回调
        /// 当赚金等级、价值等级、品质等属性变化时调用
        /// </summary>
        private void OnTreasureStatsChanged(TreasureInstance treasure)
        {
            // 检查是否是当前显示的宝物
            if (_treasureData is TreasureInstance currentTreasure && currentTreasure == treasure)
            {
                Debug.Log($"[TreasureDetailSceneUI] 检测到宝物属性变化，刷新UI");
                RefreshUI();  // 刷新整个详情界面（价值、收入等所有信息）
            }
        }
        
        /// <summary>
        /// 初始化UI
        /// </summary>
        void InitializeUI()
        {
            // 绑定按钮事件 - 切换到对应界面
            if (makeMoneyButton != null)
                makeMoneyButton.onClick.AddListener(() => SwitchToPanel(makeMoneyPopup));
                
            if (upgradeButton != null)
                upgradeButton.onClick.AddListener(() => SwitchToPanel(upgradePopup));
                
            if (enhanceButton != null)
                enhanceButton.onClick.AddListener(OnEnhanceButtonClick);
                
            if (rankUpButton != null)
                rankUpButton.onClick.AddListener(() => SwitchToPanel(rankUpPopup));
                
            if (starUpButton != null)
                starUpButton.onClick.AddListener(() => SwitchToPanel(starUpPopup));
                
            if (skillButton != null)
                skillButton.onClick.AddListener(() => SwitchToPanel(skillPopup));
                
            if (backButton != null)
                backButton.onClick.AddListener(OnBackButtonClick);
        }
        
        /// <summary>
        /// 🆕 切换到指定界面（隐藏其他所有界面），并自动设置宝物实例
        /// </summary>
        void SwitchToPanel(GameObject targetPanel)
        {
            if (targetPanel == null)
            {
                Debug.LogWarning("[TreasureDetailSceneUI] 目标界面为空，无法切换");
                return;
            }
            
            // 隐藏所有界面
            if (makeMoneyPopup != null) makeMoneyPopup.SetActive(false);
            if (upgradePopup != null) upgradePopup.SetActive(false);
            if (enhancePopup != null) enhancePopup.SetActive(false);
            if (rankUpPopup != null) rankUpPopup.SetActive(false);
            if (starUpPopup != null) starUpPopup.SetActive(false);
            if (skillPopup != null) skillPopup.SetActive(false);
            
            // 显示目标界面
            targetPanel.SetActive(true);
            
            // 🆕 自动设置宝物实例（只对已拥有的宝物）
            if (_isOwned && _treasureData is TreasureInstance treasureInstance)
            {
                SetTreasureToPanel(targetPanel, treasureInstance);
            }
            
            Debug.Log($"[TreasureDetailSceneUI] 切换到界面: {targetPanel.name}");
        }
        
    /// <summary>
    /// 🆕 为Panel设置宝物实例（支持多种Panel类型）
    /// </summary>
    private void SetTreasureToPanel(GameObject panel, TreasureInstance treasure)
    {
        if (panel == null || treasure == null)
            return;
        
        // 尝试获取赚金等级升级UI
        var goldLevelUI = panel.GetComponent<TreasureSystem.TreasureGoldLevelUpgradeUI>();
        if (goldLevelUI != null)
        {
            goldLevelUI.SetTreasure(treasure);
            Debug.Log($"[TreasureDetailSceneUI] 已设置宝物实例到 TreasureGoldLevelUpgradeUI: {treasure.Template?.treasureName}");
            return;
        }
        
        // 🆕 尝试获取价值等级升级UI
        var valueLevelUI = panel.GetComponent<TreasureSystem.TreasureValueLevelUpgradeUI>();
        if (valueLevelUI != null)
        {
            valueLevelUI.SetTreasure(treasure);
            Debug.Log($"[TreasureDetailSceneUI] 已设置宝物实例到 TreasureValueLevelUpgradeUI: {treasure.Template?.treasureName}");
            return;
        }
        
        // 🆕 尝试获取升星UI
        var starUpUI = panel.GetComponent<TreasureStarUpPopup>();
        if (starUpUI != null)
        {
            starUpUI.SetTreasure(treasure);
            Debug.Log($"[TreasureDetailSceneUI] 已设置宝物实例到 TreasureStarUpPopup: {treasure.Template?.treasureName}");
            return;
        }
    }
        
        /// <summary>
        /// 加载宝物数据
        /// </summary>
        void LoadTreasureData()
        {
            // 从静态数据获取宝物信息
            _treasureData = TreasureDetailSceneData.GetTreasureData();
            _isOwned = TreasureDetailSceneData.IsOwned();
            
            if (_treasureData == null)
            {
                Debug.LogError("[TreasureDetailSceneUI] 宝物数据为空");
                return;
            }
            
            // 设置宝物信息
            SetupTreasureInfo();
            
            // 更新按钮状态
            UpdateButtonStates();
        }
        
        /// <summary>
        /// 🆕 刷新UI（用于升星、升阶等操作后更新显示）
        /// </summary>
        public void RefreshUI()
        {
            Debug.Log("[TreasureDetailSceneUI] 刷新UI");
            
            // 重新设置宝物信息
            SetupTreasureInfo();
            
            // 更新按钮状态
            UpdateButtonStates();
        }
        
        /// <summary>
        /// 设置宝物信息
        /// </summary>
        void SetupTreasureInfo()
        {
            if (_isOwned && _treasureData is TreasureInstance treasureInstance)
            {
                SetupOwnedTreasureInfo(treasureInstance);
            }
            else if (!_isOwned && _treasureData is Treasure treasure)
            {
                SetupUnownedTreasureInfo(treasure);
            }
        }
        
        /// <summary>
        /// 设置已拥有宝物的信息
        /// </summary>
        void SetupOwnedTreasureInfo(TreasureInstance treasureInstance)
        {
            var template = treasureInstance.Template;
            if (template == null) return;
            
            // ✅ 使用TreasureIconLoader加载图标（支持动态宝物）
            if (treasureIcon != null)
            {
                var iconLoader = treasureIcon.GetComponent<TreasureIconLoader>();
                if (iconLoader != null)
                {
                    iconLoader.LoadTreasureIcon(treasureInstance);
                }
                else if (template.FullSprite != null)
                {
                    treasureIcon.sprite = template.FullSprite;
                    Debug.LogWarning($"[TreasureDetailSceneUI] treasureIcon缺少TreasureIconLoader组件");
                }
            }
            
            // 设置宝物名称
            if (treasureNameText != null)
                treasureNameText.text = template.treasureName;
            
            // 设置品阶/稀有度图片标签（使用实际稀有度）
            if (rarityNameTag != null)
            {
                TreasureRarity currentRarity = treasureInstance.GetCurrentRarity();
                SetRarityNameTag(currentRarity);
            }
            
            // 设置宝物价值
            if (valueText != null)
            {
                // 🔧 修复：使用TreasureInstance的GetActualValue方法
                int actualValue = treasureInstance.GetActualValue();
                valueText.text = $"{actualValue}";
            }
            
            // 设置赚钱速度
            if (incomeText != null)
            {
                // 🔧 修复：使用TreasureInstance的GetIncomePerVisitor方法（考虑等级、品质、星级、稀有度）
                float income = treasureInstance.GetTreasureIncome_WithoutShowcase();
                incomeText.text = $"赚金:{income:F1}/秒";
            }
            
            // 设置品质
            if (qualityText != null)
            {
                // 🔧 修复：显示TreasureInstance的品质而不是Template的品质
                qualityText.text = $"品质:{treasureInstance.Quality}";
            }
            
            // 🆕 设置赚金等级
            if (goldLevelText != null)
            {
                goldLevelText.text = $"赚金等级:{treasureInstance.GoldLevel}";
            }
            
            // 🆕 设置价值等级
            if (valueLevelText != null)
            {
                valueLevelText.text = $"价值等级:{treasureInstance.ValueLevel}";
            }
            
            // 🆕 显示宝物技能
            if (treasureSkillUI != null)
            {
                // 通过Treasure_ID获取TreasureConfig，再获取整数ID
                var treasureConfig = ConfigSystem.ConfigManager.Instance?.GetTreasureConfigByName(template.Treasure_ID);
                if (treasureConfig != null)
                {
                    Debug.Log($"[TreasureDetailSceneUI] 调用 treasureSkillUI.ShowTreasureSkills({treasureConfig.ID})");
                    treasureSkillUI.ShowTreasureSkills(treasureConfig.ID);
                }
                else
                {
                    Debug.LogWarning($"[TreasureDetailSceneUI] ⚠️ 无法找到宝物配置: {template.Treasure_ID}");
                }
            }
            else
            {
                Debug.LogWarning("[TreasureDetailSceneUI] ⚠️ treasureSkillUI 为 null！请在Inspector中拖拽赋值！");
            }
            
            // 🆕 根据品阶设置粒子特效材质
            TreasureRarity currentRarity_p = treasureInstance.GetCurrentRarity();
            if (currentRarity_p == TreasureRarity.仙品)
            {
                SetRarityParticleMaterial();
            }
        }
        
        /// <summary>
        /// 设置未拥有宝物的信息
        /// </summary>
        void SetupUnownedTreasureInfo(Treasure treasure)
        {
            // 设置宝物图标（灰色）
            if (treasureIcon != null && treasure.FullSprite != null)
            {
                treasureIcon.sprite = treasure.FullSprite;
                treasureIcon.color = Color.gray;
            }
            
            // 设置宝物名称
            if (treasureNameText != null)
            {
                treasureNameText.text = treasure.treasureName;
                treasureNameText.color = Color.gray;
            }
            
            // 设置品阶/稀有度图片标签
            if (rarityNameTag != null)
            {
                SetRarityNameTag(treasure.Rarity);
                rarityNameTag.color = Color.gray; // 未拥有的宝物显示为灰色
            }
            
            // 设置宝物价值（基础价值）
            if (valueText != null)
            {
                valueText.text = $"{treasure.BaseValue}";
                valueText.color = Color.gray;
            }
            
            // 设置赚钱速度
            if (incomeText != null)
            {
                incomeText.text = $"金币: {treasure.PassiveIncome:F1}/秒";
                incomeText.color = Color.gray;
            }
            
            // 设置品质
            if (qualityText != null)
            {
                qualityText.text = $"品质: {treasure.Quality}";
                qualityText.color = Color.gray;
            }
            
            // 🆕 显示宝物技能
            if (treasureSkillUI != null)
            {
                // 通过Treasure_ID获取TreasureConfig，再获取整数ID
                var treasureConfig = ConfigSystem.ConfigManager.Instance?.GetTreasureConfigByName(treasure.Treasure_ID);
                if (treasureConfig != null)
                {
                    Debug.Log($"[TreasureDetailSceneUI] 调用 treasureSkillUI.ShowTreasureSkills({treasureConfig.ID})");
                    treasureSkillUI.ShowTreasureSkills(treasureConfig.ID);
                }
                else
                {
                    Debug.LogWarning($"[TreasureDetailSceneUI] ⚠️ 无法找到宝物配置: {treasure.Treasure_ID}");
                }
            }
            else
            {
                Debug.LogWarning("[TreasureDetailSceneUI] ⚠️ treasureSkillUI 为 null！请在Inspector中拖拽赋值！");
            }
        }
        
        /// <summary>
        /// 更新按钮状态
        /// </summary>
        void UpdateButtonStates()
        {
            // 赚钱按钮始终可用
            if (makeMoneyButton != null)
            {
                makeMoneyButton.gameObject.SetActive(_isOwned);
                makeMoneyButton.interactable = true;
            }
            
            // 升级按钮只对已拥有的宝物可用
            if (upgradeButton != null)
            {
                upgradeButton.gameObject.SetActive(_isOwned);
                upgradeButton.interactable = _isOwned;
            }
            
            // 淬炼按钮只对已拥有的宝物可用
            if (enhanceButton != null)
            {
                enhanceButton.gameObject.SetActive(_isOwned);
                enhanceButton.interactable = _isOwned;
            }
            
            // 升阶按钮只对已拥有的宝物可用（且能升阶）
            if (rankUpButton != null)
            {
                rankUpButton.gameObject.SetActive(_isOwned);
                // rankUpButton.interactable = _isOwned && CanRankUp();
                rankUpButton.interactable = false;
            }
            
            // 升星按钮只对已拥有的宝物可用
            if (starUpButton != null)
            {
                starUpButton.gameObject.SetActive(_isOwned);
                starUpButton.interactable = _isOwned;
            }
            
            // 技能按钮始终可用
            if (skillButton != null)
            {
                skillButton.gameObject.SetActive(_isOwned);
                skillButton.interactable = false;
            }
        }
        
        /// <summary>
        /// 检查是否可以升阶
        /// </summary>
        bool CanRankUp()
        {
            if (!_isOwned || !(_treasureData is TreasureInstance treasureInstance))
                return false;
                
            if (treasureInstance.Template == null)
                return false;
                
            // 至宝无法升阶（使用实际稀有度）
            if (treasureInstance.GetCurrentRarity() == TreasureRarity.至宝)
                return false;
                
            return true;
        }
        
        /// <summary>
        /// 淬炼按钮点击
        /// </summary>
        void OnEnhanceButtonClick()
        {
            if (!_isOwned || !(_treasureData is TreasureInstance treasureInstance))
            {
                Debug.LogWarning("[TreasureDetailSceneUI] 只有已拥有的宝物才能淬炼");
                return;
            }
            
            // 切换到淬炼界面
            SwitchToPanel(enhancePopup);
            
            // 获取淬炼弹窗组件并调用初始化方法
            if (enhancePopup != null)
            {
                var enhancePopupComponent = enhancePopup.GetComponent<TreasureEnhancePopup>();
                if (enhancePopupComponent != null)
                {
                    enhancePopupComponent.ShowEnhancePopup(treasureInstance, RefreshUI);
                    Debug.Log($"[TreasureDetailSceneUI] 打开淬炼界面，传入宝物: {treasureInstance.Template?.treasureName}");
                }
                else
                {
                    Debug.LogError("[TreasureDetailSceneUI] enhancePopup上没有找到TreasureEnhancePopup组件！");
                }
            }
        }
        
        /// <summary>
        /// 返回按钮点击
        /// </summary>
        void OnBackButtonClick()
        {
            Debug.Log("[TreasureDetailSceneUI] 返回宝物界面");
            
            // 清除静态数据
            TreasureDetailSceneData.ClearData();
            
            // 返回宝物界面
            UnityEngine.SceneManagement.SceneManager.LoadScene("宝物界面");
        }
        
        /// <summary>
        /// 获取宝物名称
        /// </summary>
        string GetTreasureName()
        {
            if (_treasureData is TreasureInstance treasureInstance && treasureInstance.Template != null)
                return treasureInstance.Template.treasureName;
            else if (_treasureData is Treasure treasure)
                return treasure.treasureName;
            else
                return "未知宝物";
        }
        
        /// <summary>
        /// 设置品阶名称标签图片
        /// </summary>
        void SetRarityNameTag(TreasureRarity rarity)
        {
            if (rarityNameTag == null)
                return;
            
            // 从GameConfigManager获取RarityConfig
            if (GameConfigManager.Instance != null && GameConfigManager.Instance.rarityConfig != null)
            {
                var rarityConfig = GameConfigManager.Instance.rarityConfig.GetRarityConfig(rarity);
                if (rarityConfig != null && rarityConfig.treasureNameTag != null)
                {
                    rarityNameTag.sprite = rarityConfig.treasureNameTag;
                    rarityNameTag.color = Color.white; // 已拥有的宝物显示原色
                    Debug.Log($"[TreasureDetailSceneUI] 设置品阶图片标签: {rarity} -> {rarityConfig.treasureNameTag.name}");
                }
                else
                {
                    Debug.LogWarning($"[TreasureDetailSceneUI] 未找到品阶 {rarity} 的treasureNameTag图片资源");
                    rarityNameTag.sprite = null;
                }
            }
            else
            {
                Debug.LogWarning("[TreasureDetailSceneUI] GameConfigManager或RarityConfig未设置");
                rarityNameTag.sprite = null;
            }
        }
        
        /// <summary>
        /// 设置品阶粒子特效材质（仙品专用）
        /// </summary>
        void SetRarityParticleMaterial()
        {
            if (rarityParticleSystem == null)
            {
                Debug.LogWarning("[TreasureDetailSceneUI] rarityParticleSystem未设置");
                return;
            }
            
            if (xianPinMaterial == null)
            {
                Debug.LogWarning("[TreasureDetailSceneUI] xianPinMaterial未设置");
                return;
            }
            
            // 获取ParticleSystemRenderer组件并设置材质
            ParticleSystemRenderer psRenderer = rarityParticleSystem.GetComponent<ParticleSystemRenderer>();
            if (psRenderer != null)
            {
                psRenderer.sharedMaterial = xianPinMaterial;
                Debug.Log($"[TreasureDetailSceneUI] 已设置仙品粒子特效材质: {xianPinMaterial.name}");
            }
            else
            {
                Debug.LogError("[TreasureDetailSceneUI] ParticleSystem上未找到ParticleSystemRenderer组件");
            }
        }
        
        /// <summary>
        /// 格式化数字显示
        /// </summary>
        string FormatNumber(int number)
        {
            if (number >= 10000000) // 千万
                return (number / 10000000f).ToString("F1") + "千万";
            else if (number >= 1000000) // 百万
                return (number / 1000000f).ToString("F1") + "百万";
            else if (number >= 10000) // 万
                return (number / 10000f).ToString("F1") + "万";
            else if (number >= 1000) // 千
                return (number / 1000f).ToString("F1") + "千";
            else
                return number.ToString();
        }
    }
}
