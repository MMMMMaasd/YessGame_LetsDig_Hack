using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace RankSystem
{
    /// <summary>
    /// 升官确认弹窗 - 显示下一个官爵的详细信息和升级条件
    /// </summary>
    public class RankUpgradePopup : MonoBehaviour
    {
        [Header("弹窗组件")]
        [SerializeField] private GameObject popupPanel;              // 弹窗面板
        [SerializeField] private GameObject maskPanel;               // 遮罩面板（阻止背景点击）
        
        [Header("官爵信息显示")]
        [SerializeField] private TextMeshProUGUI titleText;          // 标题："升级官爵至"
        [SerializeField] private Image nextRankIcon;                 // 下一个官爵图标
        [SerializeField] private TextMeshProUGUI nextRankNameText;   // 下一个官爵名称
        [SerializeField] private TextMeshProUGUI requirementText;    // 升级条件文本
        
        [Header("解锁奖励显示")]
        [SerializeField] private Transform rewardIconContainer;      // 奖励图标容器
        [SerializeField] private GameObject rewardIconPrefab;        // 奖励图标预制体
        
        [Header("俸禄和地块显示")]
        [SerializeField] private Transform salaryContainer;          // 俸禄图标容器（SalarySection下的SalaryContainer）
        [SerializeField] private GameObject salaryIconPrefab;        // 俸禄图标预制体
        [SerializeField] private Transform landContainer;            // 地块图标容器（LandSection下的LandContainer）
        [SerializeField] private GameObject landIconPrefab;          // 地块图标预制体
        
        [Header("操作按钮")]
        [SerializeField] private Button upgradeButton;              // 升官按钮
        [SerializeField] private Button backButton;                 // 返回按钮
        
        [Header("弹窗预制体")]
        [SerializeField] private GameObject itemDetailPopupPrefab;    // 物品详情弹窗预制体
        
        // 私有变量
        private RankManager _rankManager;
        private RankConfig _nextRankConfig;
        private bool _isShowing = false;
        
        void Awake()
        {
            InitializeComponents();
        }
        
        void InitializeComponents()
        {
            // 绑定按钮事件
            if (upgradeButton != null)
                upgradeButton.onClick.AddListener(OnUpgradeButtonClick);
                
            if (backButton != null)
                backButton.onClick.AddListener(ClosePopup);
            
            // 初始状态隐藏
            if (maskPanel != null)
                maskPanel.SetActive(false);
                
            if (popupPanel != null)
                popupPanel.SetActive(false);
        }
        
        /// <summary>
        /// 显示升官确认弹窗
        /// </summary>
        public void ShowUpgradePopup(RankManager rankManager)
        {
            if (_isShowing) return;
            
            _rankManager = rankManager;
            if (_rankManager == null)
            {
                Debug.LogError("[RankUpgradePopup] RankManager为空");
                return;
            }
            
            // 获取下一个官爵配置
            _nextRankConfig = _rankManager.GetNextRank();
            if (_nextRankConfig == null)
            {
                Debug.LogError("[RankUpgradePopup] 已达到最高官爵，无法升级");
                return;
            }
            
            _isShowing = true;
            
            // 设置弹窗位置（居中显示）
            SetupPopupPosition();
            
            // 设置弹窗内容
            SetupPopupContent();
            
            // 显示遮罩和弹窗
            if (maskPanel != null)
                maskPanel.SetActive(true);
                
            if (popupPanel != null)
                popupPanel.SetActive(true);
                
            Debug.Log($"[RankUpgradePopup] 显示升官确认弹窗: {_nextRankConfig.DisplayName}");
        }
        
        /// <summary>
        /// 设置弹窗在Canvas中撑满屏幕
        /// </summary>
        void SetupPopupPosition()
        {
            RectTransform rectTransform = GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                rectTransform.anchorMin = Vector2.zero;
                rectTransform.anchorMax = Vector2.one;
                rectTransform.offsetMin = Vector2.zero;
                rectTransform.offsetMax = Vector2.zero;
                rectTransform.localScale = Vector3.one;
                rectTransform.localPosition = Vector3.zero;
            }
        }
        
        /// <summary>
        /// 设置弹窗内容
        /// </summary>
        void SetupPopupContent()
        {
            // 设置标题
            if (titleText != null)
                titleText.text = $"升级官爵至";
            
            // 设置下一个官爵名称
            if (nextRankNameText != null)
                nextRankNameText.text = _nextRankConfig.DisplayName;
            
            // 加载下一个官爵图标
            LoadNextRankIcon();
            
            // 设置升级条件文本
            SetRequirementText();
            
            // 创建俸禄图标
            CreateSalaryIcons();
            
            // 创建地块图标
            CreateLandIcons();
            
            // 创建解锁奖励显示
            CreateUnlockRewardDisplay();
            
            // 更新升官按钮状态
            UpdateUpgradeButtonState();
        }
        
        /// <summary>
        /// 加载下一个官爵图标
        /// </summary>
        void LoadNextRankIcon()
        {
            if (nextRankIcon == null || string.IsNullOrEmpty(_nextRankConfig.IconPath)) return;
            
            // 使用Addressables加载官爵图标
            UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(_nextRankConfig.IconPath).Completed += (handle) =>
            {
                if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                {
                    if (nextRankIcon != null) nextRankIcon.sprite = handle.Result;
                }
                else
                {
                    Debug.LogWarning($"[RankUpgradePopup] 加载官爵图标失败: {_nextRankConfig.IconPath}");
                }
            };
        }
        
        /// <summary>
        /// 设置升级条件文本
        /// </summary>
        void SetRequirementText()
        {
            if (requirementText == null) return;
            
            var player = DigManager.Instance?.Player;
            if (player == null) return;
            
            var conditions = new List<string>();
            
            // 身价条件
            long currentNetworth = DigManager.Instance.Player.NetWorth;
            string networthColor = currentNetworth >= _nextRankConfig.RequiredNetworth ? "green" : "red";
            conditions.Add($"身价：<color={networthColor}>{FormatNumber((int)currentNetworth)}/{FormatNumber(_nextRankConfig.RequiredNetworth)}</color>");
            
            // 功德条件
            string meritColor = player.Merit >= _nextRankConfig.RequiredMeritPoints ? "green" : "red";
            conditions.Add($"功德：<color={meritColor}>{player.Merit}/{_nextRankConfig.RequiredMeritPoints}</color>");
            
            // 物品条件
            var requiredItems = _nextRankConfig.GetRequiredItemsDict();
            foreach (var item in requiredItems)
            {
                var itemConfig = ConfigSystem.ConfigManager.Instance.GetItemConfigByName(item.Key);
                if (itemConfig != null)
                {
                    int playerAmount = ItemSystem.ItemManager.Instance.GetItemQuantity(itemConfig.ID);
                    string itemColor = playerAmount >= item.Value ? "green" : "red";
                    conditions.Add($"{item.Key}：<color={itemColor}>{playerAmount}/{item.Value}</color>");
                }
            }
            
            requirementText.text = string.Join("\n", conditions);
        }
        
        /// <summary>
        /// 创建俸禄图标
        /// </summary>
        void CreateSalaryIcons()
        {
            if (salaryContainer == null || salaryIconPrefab == null) return;
            
            // 清除现有图标
            foreach (Transform child in salaryContainer)
            {
                Destroy(child.gameObject);
            }
            
            var salaries = _nextRankConfig.GetDailySalaryDict();
            Debug.Log($"[RankUpgradePopup] 下一官爵 {_nextRankConfig.DisplayName} 的俸禄: {salaries.Count}项");
            
            foreach (var salary in salaries)
            {
                var iconObj = Instantiate(salaryIconPrefab, salaryContainer);
                
                // 获取或添加SalaryIconButton组件
                var salaryButton = iconObj.GetComponent<SalaryIconButton>();
                if (salaryButton == null)
                {
                    salaryButton = iconObj.AddComponent<SalaryIconButton>();
                }
                
                // 获取图标路径
                string iconPath = GetItemIconPath(salary.Key);
                
                // 设置俸禄数据（传入物品详情弹窗预制体）
                salaryButton.SetSalaryData(salary.Key, salary.Value, iconPath, itemDetailPopupPrefab);
                
                Debug.Log($"[RankUpgradePopup] 创建俸禄图标: {salary.Key} x{salary.Value}");
            }
        }
        
        /// <summary>
        /// 创建地块图标
        /// </summary>
        void CreateLandIcons()
        {
            if (landContainer == null || landIconPrefab == null) return;
            
            // 清除现有图标
            foreach (Transform child in landContainer)
            {
                Destroy(child.gameObject);
            }
            
            var lands = _nextRankConfig.GetUnlockedLandsList();
            Debug.Log($"[RankUpgradePopup] 下一官爵 {_nextRankConfig.DisplayName} 的解锁地块: {lands.Count}个");
            Debug.Log($"[RankUpgradePopup] 地块列表: [{string.Join(", ", lands)}]");
            
            foreach (var landID in lands)
            {
                var iconObj = Instantiate(landIconPrefab, landContainer);
                var iconImage = iconObj.GetComponent<Image>();
                
                if (iconImage != null)
                {
                    // 加载地块图标
                    LoadLandIcon(iconImage, landID);
                }
                
                Debug.Log($"[RankUpgradePopup] 创建地块图标: {landID}");
            }
        }
        
        /// <summary>
        /// 加载地块图标
        /// </summary>
        void LoadLandIcon(Image iconImage, string landID)
        {
            if (iconImage == null) return;
            
            // 通过地块ID获取对应的LandConfig
            var landConfig = GetLandConfigByID(landID);
            if (landConfig != null && landConfig.landIcon != null)
            {
                iconImage.sprite = landConfig.landIcon;
                iconImage.color = Color.white;
            }
            else
            {
                // 使用颜色作为备选方案
                iconImage.color = GetLandColor(landID);
            }
        }
        
        /// <summary>
        /// 创建解锁奖励显示
        /// </summary>
        void CreateUnlockRewardDisplay()
        {

            // 创建奖励图标（简化版）
            if (rewardIconContainer != null && rewardIconPrefab != null)
            {
                // 清除现有图标
                foreach (Transform child in rewardIconContainer)
                {
                    Destroy(child.gameObject);
                }
                
                var pickaxeReward = _nextRankConfig.GetPickaxeRewardDict();
                foreach (var reward in pickaxeReward)
                {
                    var iconObj = Instantiate(rewardIconPrefab, rewardIconContainer);
                    
                    // 设置基本的俸禄数据（使用SalaryIconButton的SetSalaryData方法）
                    var salaryButton = iconObj.GetComponent<SalaryIconButton>();
                    if (salaryButton == null)
                    {
                        salaryButton = iconObj.AddComponent<SalaryIconButton>();
                    }
                    
                    string iconPath = GetItemIconPath(reward.Key);
                    salaryButton.SetSalaryData(reward.Key, reward.Value, iconPath, itemDetailPopupPrefab);
                    
                    Debug.Log($"[RankUpgradePopup] 创建解锁奖励图标: {reward.Key} x{reward.Value}");
                }
            }
        }
        
        /// <summary>
        /// 获取物品的中文名称
        /// </summary>
        string GetChineseItemName(string itemKey)
        {
            // 特殊处理常见物品
            switch (itemKey)
            {
                case "金币":
                case "Gold":
                    return "金币";
                case "地契":
                case "LandDeed":
                    return "地契";
                case "功德簿":
                case "MeritBook":
                    return "功德簿";
                case "大功德簿":
                case "MeritBookLarge":
                    return "大功德簿";
                case "锄头图纸":
                case "PickaxeBlueprint":
                    return "锄头图纸";
                case "锄头图纸残页":
                case "PickaxeBlueprintFragment":
                    return "锄头图纸残页";
                case "元宝":
                case "Ingot":
                    return "元宝";
                case "拜神贴":
                case "WorshipTicket":
                    return "拜神贴";
                default:
                    // 从ItemConfig获取中文名
                    var itemConfig = ConfigSystem.ConfigManager.Instance?.GetItemConfigByName(itemKey);
                    if (itemConfig != null)
                    {
                        return itemConfig.DisplayName;
                    }
                    
                    // 如果找不到，返回原始Key
                    return itemKey;
            }
        }
        
        /// <summary>
        /// 根据地块ID获取LandConfig
        /// </summary>
        GameConfig.LandGradeConfig GetLandConfigByID(string landID)
        {
            if (GameConfigManager.Instance?.gameConfig?.landGradeConfigs == null)
                return null;
            
            foreach (var config in GameConfigManager.Instance.gameConfig.landGradeConfigs)
            {
                if (config.landID == landID)
                {
                    return config;
                }
            }
            
            return null;
        }
        
        /// <summary>
        /// 获取物品图标路径
        /// </summary>
        string GetItemIconPath(string itemName)
        {
            // 特殊处理金币
            if (itemName == "金币")
            {
                return "gold_icon";
            }
            
            // 特殊处理元宝
            if (itemName == "元宝")
            {
                return "ingot_icon";
            }
            
            // 从ItemConfig获取图标路径
            var itemConfig = ConfigSystem.ConfigManager.Instance.GetItemConfigByName(itemName);
            if (itemConfig != null && !string.IsNullOrEmpty(itemConfig.IconPath))
            {
                return itemConfig.IconPath;
            }
            
            Debug.LogWarning($"[RankUpgradePopup] 未找到物品图标路径: {itemName}");
            return "";
        }
        
        /// <summary>
        /// 更新升官按钮状态
        /// </summary>
        void UpdateUpgradeButtonState()
        {
            if (upgradeButton == null) return;
            
            var upgradeCheck = _rankManager.CheckUpgradeRequirements();
            bool canUpgrade = upgradeCheck.CanUpgrade;
            
            upgradeButton.interactable = canUpgrade;
            
            // 设置按钮文本和颜色（始终显示"升官"）
            var buttonText = upgradeButton.GetComponentInChildren<TextMeshProUGUI>();
            if (buttonText != null)
            {
                buttonText.text = "升官"; // 始终显示"升官"
                buttonText.color = canUpgrade ? Color.white : Color.gray;
            }
            
            // 设置按钮颜色
            var buttonImage = upgradeButton.GetComponent<Image>();
            if (buttonImage != null)
            {
                buttonImage.color = canUpgrade ? new Color(1f, 0.8f, 0f, 1f) : Color.gray; // 金色或灰色
            }
        }
        
        /// <summary>
        /// 升官按钮点击事件
        /// </summary>
        void OnUpgradeButtonClick()
        {
            if (_rankManager == null) return;
            
            var result = _rankManager.TryUpgradeRank();
            
            if (result.Success)
            {
                Debug.Log($"[RankUpgradePopup] 升官成功: {result.Message}");
                
                // 升官成功后，刷新弹窗显示下一个官爵（如果还有的话）
                var nextRank = _rankManager.GetNextRank();
                if (nextRank != null)
                {
                    _nextRankConfig = nextRank;
                    SetupPopupContent(); // 刷新显示
                    Debug.Log($"[RankUpgradePopup] 刷新显示下一个官爵: {nextRank.DisplayName}");
                }
                else
                {
                    // 已达到最高官爵，关闭弹窗
                    ClosePopup();
                    Debug.Log("[RankUpgradePopup] 已达到最高官爵，关闭弹窗");
                }
            }
            else
            {
                Debug.Log($"[RankUpgradePopup] 升官失败: {result.Message}");
                
                // 升官失败，刷新条件显示
                SetRequirementText();
                UpdateUpgradeButtonState();
            }
        }
        
        /// <summary>
        /// 关闭弹窗
        /// </summary>
        public void ClosePopup()
        {
            if (!_isShowing) return;
            
            _isShowing = false;
            
            if (maskPanel != null)
                maskPanel.SetActive(false);
                
            if (popupPanel != null)
                popupPanel.SetActive(false);
            
            // 销毁弹窗对象
            if (gameObject != null)
                Destroy(gameObject);
                
            Debug.Log("[RankUpgradePopup] 升官弹窗已关闭");
        }
        
        /// <summary>
        /// 根据Level ID获取正确的关卡显示文本（Chapter-Level格式）
        /// </summary>
        string GetLevelDisplayText(int levelId)
        {
            // 通过ConfigManager获取Level配置
            var levelConfig = ConfigSystem.ConfigManager.Instance?.GetLevelConfig(levelId);
            if (levelConfig != null)
            {
                return $"{levelConfig.ChapterNumber}-{levelConfig.LevelNumber}";
            }
            
            // 如果无法获取配置，使用fallback逻辑
            if (levelId <= 0) return "0-0";
            
            // 简单的fallback计算（根据CSV数据，每章10关）
            int chapter = ((levelId - 1) / 10) + 1;
            int level = ((levelId - 1) % 10) + 1;
            return $"{chapter}-{level}";
        }
        
        /// <summary>
        /// 格式化数字显示
        /// </summary>
        string FormatNumber(int number)
        {
            if (number >= 10000000) // 1000万以上
            {
                int qianwan = number / 10000000;
                return $"{qianwan}千万";
            }
            else if (number >= 1000000) // 100万以上
            {
                int baiwan = number / 1000000;
                return $"{baiwan}百万";
            }
            else if (number >= 100000) // 10万以上
            {
                int shiwan = number / 100000;
                return $"{shiwan}十万";
            }
            else if (number >= 10000) // 1万以上
            {
                int wan = number / 10000;
                return $"{wan}万";
            }
            else if (number >= 1000) // 1千以上
            {
                int qian = number / 1000;
                return $"{qian}千";
            }
            else
            {
                return number.ToString();
            }
        }
        
        /// <summary>
        /// 根据地块ID获取颜色（临时方案）
        /// </summary>
        Color GetLandColor(string landID)
        {
            // 根据地块ID的哈希值生成颜色
            int hash = landID.GetHashCode();
            Random.State oldState = Random.state;
            Random.InitState(hash);
            
            Color color = new Color(
                Random.Range(0.3f, 1f),
                Random.Range(0.3f, 1f),
                Random.Range(0.3f, 1f),
                1f
            );
            
            Random.state = oldState;
            return color;
        }
        
        /// <summary>
        /// 获取物品详情弹窗预制体
        /// </summary>
        public GameObject GetItemDetailPopupPrefab()
        {
            return itemDetailPopupPrefab;
        }
    }
}
