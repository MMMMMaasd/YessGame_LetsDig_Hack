using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace RankSystem
{
    /// <summary>
    /// 官爵行UI组件
    /// </summary>
    public class RankRowUI : MonoBehaviour
    {
        [Header("基础信息")]
        [SerializeField] private Image rankIcon;                    // 官爵图标
        [SerializeField] private TextMeshProUGUI rankNameText;      // 官爵名称
        [SerializeField] private TextMeshProUGUI requirementText;   // 升官条件文本
        [SerializeField] private GameObject currentRankIndicator;  // 当前官爵指示器
        
        [Header("每日俸禄")]
        [SerializeField] private Transform salaryContainer;         // 俸禄容器
        [SerializeField] private GameObject salaryIconPrefab;       // 俸禄图标预制体
        
        [Header("解锁地块")]
        [SerializeField] private Transform landContainer;           // 地块容器
        [SerializeField] private GameObject landIconPrefab;         // 地块图标预制体
        
        // 私有变量
        private RankConfig _rankConfig;
        private RankManager _rankManager;
        private bool _isCurrentRank = false;
        private GameObject _itemDetailPopupPrefab;
        
        /// <summary>
        /// 设置官爵行数据
        /// </summary>
        public void SetupRankRow(RankConfig rankConfig, Sprite currentRankTag, GameObject itemDetailPopupPrefab = null)
        {
            _rankConfig = rankConfig;
            _rankManager = RankManager.Instance;
            _itemDetailPopupPrefab = itemDetailPopupPrefab;
            
            if (_rankConfig == null || _rankManager == null) return;
            
            // 设置基础信息
            if (rankNameText != null)
                rankNameText.text = _rankConfig.DisplayName;
                
            // 设置官爵图标 (通过Addressables加载)
            LoadRankIcon();
            
            // 创建俸禄图标
            CreateSalaryIcons();
            
            // 创建地块图标
            CreateLandIcons();
            
            // 刷新显示
            RefreshDisplay();
        }
        
        /// <summary>
        /// 刷新显示状态
        /// </summary>
        public void RefreshDisplay()
        {
            if (_rankConfig == null || _rankManager == null) return;
            
            // 检查是否为当前官爵
            var currentRank = _rankManager.GetCurrentRank();
            _isCurrentRank = (currentRank != null && currentRank.ID == _rankConfig.ID);
            
            // 更新当前官爵指示器
            if (currentRankIndicator != null)
                currentRankIndicator.SetActive(_isCurrentRank);
            
            // 更新升官条件文本
            UpdateRequirementText();
        }
        
        /// <summary>
        /// 加载官爵图标
        /// </summary>
        void LoadRankIcon()
        {
            if (rankIcon == null || string.IsNullOrEmpty(_rankConfig.IconPath)) return;
            
            // 使用Addressables加载官爵图标
            UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(_rankConfig.IconPath).Completed += (handle) =>
            {
                if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                {
                    if (rankIcon != null) rankIcon.sprite = handle.Result;
                }
                else
                {
                    Debug.LogWarning($"[RankRowUI] 加载官爵图标失败: {_rankConfig.IconPath}");
                }
            };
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
            
            var salaries = _rankConfig.GetDailySalaryDict();
            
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
                
                // 设置俸禄数据到按钮组件，传递弹窗预制体
                salaryButton.SetSalaryData(salary.Key, salary.Value, iconPath, _itemDetailPopupPrefab);
                
                Debug.Log($"[RankRowUI] 创建俸禄按钮: {salary.Key} x{salary.Value}, 图标路径: {iconPath}");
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
            
            var lands = _rankConfig.GetUnlockedLandsList();
            
            foreach (var landID in lands)
            {
                var iconObj = Instantiate(landIconPrefab, landContainer);
                
                // 🆕 背景Image（LandIconPrefab自己的Image组件）
                var backgroundImage = iconObj.GetComponent<Image>();
                
                // 🆕 图标Image（Icon子物体的Image组件）
                var iconTransform = iconObj.transform.Find("Icon");
                var iconImage = iconTransform != null ? iconTransform.GetComponent<Image>() : null;
                
                // 🆕 地块名称Text（LandName子物体的TextMeshProUGUI组件）
                var landNameTransform = iconObj.transform.Find("LandName");
                var landNameText = landNameTransform != null ? landNameTransform.GetComponent<TextMeshProUGUI>() : null;
                if (landNameText != null)
                {
                    // 获取地块配置并设置名称
                    var landConfig = GetLandConfigByID(landID);
                    if (landConfig != null)
                    {
                        landNameText.text = landConfig.landName;
                    }
                }
                
                // 🔧 为地块图标添加Button组件和点击事件
                var button = iconObj.GetComponent<Button>();
                if (button == null)
                {
                    button = iconObj.AddComponent<Button>();
                }
                
                // 绑定点击事件
                string capturedLandID = landID; // 捕获变量
                button.onClick.RemoveAllListeners();
                button.onClick.AddListener(() => OnLandIconClicked(capturedLandID, iconObj));
                
                /*// 🆕 设置背景颜色（根据地块稀有度）——暂时弃用
                if (backgroundImage != null)
                {
                    var landConfigData = ConfigSystem.ConfigManager.Instance?.GetLandConfig(landID);
                    if (landConfigData != null)
                    {
                        backgroundImage.color = landConfigData.GetRarityColor();
                        Debug.Log($"[RankRowUI] 设置地块背景颜色: {landID}, 稀有度: {landConfigData.Rarity}, 颜色: {landConfigData.GetRarityColor()}");
                    }
                }*/
                
                // 🆕 加载地块图标到Icon子物体
                if (iconImage != null)
                {
                    LoadLandIcon(iconImage, landID);
                }
                else
                {
                    Debug.LogWarning($"[RankRowUI] 未找到Icon子物体，地块ID: {landID}");
                }
            }
        }
        
        /// <summary>
        /// 更新升官条件文本
        /// </summary>
        void UpdateRequirementText()
        {
            if (requirementText == null) return;
            
            if (_isCurrentRank)
            {
                requirementText.text = "当前官爵";
                requirementText.color = Color.blue;
                return;
            }
            
            // 检查是否已经超过当前官爵
            var currentRank = _rankManager.GetCurrentRank();
            if (currentRank != null && _rankConfig.ID < currentRank.ID)
            {
                requirementText.text = "已获得";
                requirementText.color = Color.gray;
                return;
            }
            
            // 显示升官条件
            var player = DigManager.Instance?.Player;
            if (player == null) return;
            
            var conditions = new List<string>();
            
            // 身价条件
            long currentNetworth = DigManager.Instance.Player.NetWorth;
            string networthColor = currentNetworth >= _rankConfig.RequiredNetworth ? "green" : "red";
            conditions.Add($"身价：<color={networthColor}>{FormatNumber((int)currentNetworth)}/{FormatNumber(_rankConfig.RequiredNetworth)}</color>");
            
            // 功德条件
            string meritColor = player.Merit >= _rankConfig.RequiredMeritPoints ? "green" : "red";
            conditions.Add($"功德：<color={meritColor}>{player.Merit}/{_rankConfig.RequiredMeritPoints}</color>");
            
            // 物品条件
            var requiredItems = _rankConfig.GetRequiredItemsDict();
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
            
            // 处理其他物品
            var itemConfig = ConfigSystem.ConfigManager.Instance.GetItemConfigByName(itemName);
            if (itemConfig != null && !string.IsNullOrEmpty(itemConfig.IconPath))
            {
                return itemConfig.IconPath;
            }
            else
            {
                Debug.LogWarning($"[RankRowUI] 未找到物品配置或图标路径: {itemName}");
                return "";
            }
        }
        
        /// <summary>
        /// 加载俸禄图标（已废弃，保留用于兼容）
        /// </summary>
        void LoadSalaryIcon(Image iconImage, string itemName)
        {
            string iconPath = "";
            
            Debug.Log($"[RankRowUI] 开始加载俸禄图标: {itemName}");
            
            // 特殊处理金币
            if (itemName == "金币")
            {
                iconPath = "gold_icon";
                Debug.Log($"[RankRowUI] 金币图标路径: {iconPath}");
            }
            else
            {
                // 处理其他物品
                var itemConfig = ConfigSystem.ConfigManager.Instance.GetItemConfigByName(itemName);
                if (itemConfig != null && !string.IsNullOrEmpty(itemConfig.IconPath))
                {
                    iconPath = itemConfig.IconPath;
                    Debug.Log($"[RankRowUI] 找到物品 {itemName} 的图标路径: {iconPath}");
                }
                else
                {
                    Debug.LogWarning($"[RankRowUI] 未找到物品配置或图标路径: {itemName}");
                    if (itemConfig == null)
                        Debug.LogWarning($"[RankRowUI] ItemConfig为null: {itemName}");
                    else if (string.IsNullOrEmpty(itemConfig.IconPath))
                        Debug.LogWarning($"[RankRowUI] IconPath为空: {itemName}");
                    return;
                }
            }
            
            // 使用Addressables加载图标
            Debug.Log($"[RankRowUI] 开始从Addressables加载: {iconPath} 到组件: {iconImage.gameObject.name}");
            UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(iconPath).Completed += (handle) =>
            {
                if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                {
                    if (iconImage != null) 
                    {
                        iconImage.sprite = handle.Result;
                        Debug.Log($"[RankRowUI] 成功加载俸禄图标: {iconPath} for {itemName} 到 {iconImage.gameObject.name}");
                    }
                    else
                    {
                        Debug.LogWarning($"[RankRowUI] iconImage已为null，无法设置sprite: {iconPath}");
                    }
                }
                else
                {
                    Debug.LogError($"[RankRowUI] 加载俸禄图标失败: {iconPath} for {itemName}, Status: {handle.Status}");
                    if (handle.OperationException != null)
                        Debug.LogError($"[RankRowUI] 异常信息: {handle.OperationException}");
                }
            };
        }
        
        /// <summary>
        /// 加载地块图标（从Addressables异步加载）
        /// </summary>
        void LoadLandIcon(Image iconImage, string landID)
        {
            if (iconImage == null) return;
            
            // 🆕 从ConfigManager获取LandConfigData，使用Addressables加载图标
            var landConfigData = ConfigSystem.ConfigManager.Instance?.GetLandConfig(landID);
            if (landConfigData != null)
            {
                landConfigData.LoadIcon((sprite) => {
                    if (iconImage != null)
                    {
                        if (sprite != null)
                        {
                            iconImage.sprite = sprite;
                            iconImage.color = Color.white; // 确保Icon显示正常（白色不影响图标原色）
                            Debug.Log($"[RankRowUI] 从Addressables加载地块图标成功: {landID}");
                        }
                        else
                        {
                            // 如果加载失败，清空sprite，但不改变颜色
                            // 颜色由LandIconPrefab自己的背景Image组件控制
                            iconImage.sprite = null;
                            iconImage.color = Color.white; // 保持白色
                            Debug.LogWarning($"[RankRowUI] Addressables加载地块图标失败: {landID}");
                        }
                    }
                });
            }
            else
            {
                // 如果没有找到配置，清空sprite，颜色由背景控制
                iconImage.sprite = null;
                iconImage.color = Color.white; // Icon child保持白色，不影响背景
                Debug.LogWarning($"[RankRowUI] 地块配置不存在: {landID}");
            }
        }
        
        /// <summary>
        /// 地块图标点击事件
        /// </summary>
        void OnLandIconClicked(string landID, GameObject iconObj)
        {
            Debug.Log($"[RankRowUI] 点击地块图标: {landID}");
            
            // 获取地块配置
            var landConfig = GetLandConfigByID(landID);
            if (landConfig == null)
            {
                Debug.LogError($"[RankRowUI] 找不到地块配置: {landID}");
                return;
            }
            
            // 显示地块详情面板
            ShowLandDetailPopup(landConfig, iconObj);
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
        /// 显示地块详情弹窗（使用RankUI的landDetailPanelPrefab）
        /// </summary>
        void ShowLandDetailPopup(GameConfig.LandGradeConfig landConfig, GameObject anchorObj)
        {
            // 获取RankUI组件来获取地块详情面板预制体
            var rankUI = GetComponentInParent<RankUI>();
            if (rankUI == null)
            {
                Debug.LogError("[RankRowUI] 找不到RankUI组件");
                return;
            }
            
            var landDetailPanelPrefab = rankUI.GetLandDetailPanelPrefab();
            if (landDetailPanelPrefab == null)
            {
                Debug.LogError("[RankRowUI] RankUI的landDetailPanelPrefab为空，请在Inspector中设置");
                return;
            }
            
            // 获取Canvas
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("[RankRowUI] 找不到Canvas组件");
                return;
            }
            
            // 创建地块详情弹窗
            CreateLandDetailPopup(landConfig, anchorObj, landDetailPanelPrefab, canvas);
        }
        
        /// <summary>
        /// 创建地块详情弹窗（类似UniversalSelectPanel的逻辑）
        /// </summary>
        void CreateLandDetailPopup(GameConfig.LandGradeConfig landConfig, GameObject anchorObj, GameObject landDetailPanelPrefab, Canvas canvas)
        {
            // 清除之前的弹窗
            var existingPopup = canvas.transform.Find("LandDetailPopup(Clone)");
            if (existingPopup != null)
            {
                Destroy(existingPopup.gameObject);
            }
            
            // 实例化地块详情面板
            var landDetailPopup = Instantiate(landDetailPanelPrefab, canvas.transform);
            landDetailPopup.name = "LandDetailPopup(Clone)";
            
            // 获取面板的RectTransform
            var popupRect = landDetailPopup.GetComponent<RectTransform>();
            if (popupRect == null)
            {
                Debug.LogError("[RankRowUI] 地块详情面板预制体没有RectTransform组件");
                return;
            }
            
            // 设置弹窗位置（在点击的图标附近）
            SetPopupPosition(popupRect, anchorObj, canvas);
            
            // 查找并隐藏购买和挖掘按钮
            HideBuyAndDigButtons(landDetailPopup);
            
            // 设置地块信息
            SetLandDetailPopupContent(landConfig, landDetailPopup);
            
            // 设置关闭按钮事件
            SetupCloseButton(landDetailPopup);
            
            Debug.Log($"[RankRowUI] 创建地块详情弹窗: {landConfig.landName}");
        }
        
        /// <summary>
        /// 设置弹窗位置（在Canvas中间，类似UniversalRewardPopup）
        /// </summary>
        void SetPopupPosition(RectTransform popupRect, GameObject anchorObj, Canvas canvas)
        {
            // 🔧 修改为Canvas中心显示，类似UniversalRewardPopup
            // 设置锚点为中心
            popupRect.anchorMin = new Vector2(0.5f, 0.5f);
            popupRect.anchorMax = new Vector2(0.5f, 0.5f);
            popupRect.pivot = new Vector2(0.5f, 0.5f);
            
            // 设置位置为中心
            popupRect.anchoredPosition = Vector2.zero;
            
            // 确保缩放正常
            popupRect.localScale = Vector3.one;
            
            Debug.Log($"[RankRowUI] 设置弹窗居中位置: {popupRect.anchoredPosition}");
        }
        
        /// <summary>
        /// 隐藏购买和挖掘按钮
        /// </summary>
        void HideBuyAndDigButtons(GameObject popup)
        {
            Debug.Log("[RankRowUI] 开始查找并隐藏购买和挖掘按钮");
            
            // 获取所有按钮组件
            var buttons = popup.GetComponentsInChildren<Button>(true); // 包括非活跃的
            Debug.Log($"[RankRowUI] 找到 {buttons.Length} 个按钮");
            
            foreach (var button in buttons)
            {
                // 检查按钮名称
                string buttonName = button.name.ToLower();
                Debug.Log($"[RankRowUI] 检查按钮: {button.name}");
                
                // 通过按钮名称隐藏
                if (buttonName.Contains("buy") || buttonName.Contains("dig") || 
                    buttonName.Contains("购买") || buttonName.Contains("挖掘"))
                {
                    button.gameObject.SetActive(false);
                    Debug.Log($"[RankRowUI] 通过名称隐藏按钮: {button.name}");
                    continue;
                }
                
                // 通过按钮文本隐藏
                var buttonTexts = button.GetComponentsInChildren<TMPro.TextMeshProUGUI>();
                foreach (var textComp in buttonTexts)
                {
                    if (textComp != null)
                    {
                        string text = textComp.text;
                        Debug.Log($"[RankRowUI] 按钮文本: '{text}'");
                        
                        if (text.Contains("购买") || text.Contains("挖掘") || 
                            text.Contains("Buy") || text.Contains("Dig") ||
                            text.Contains("再挖一块"))
                        {
                            button.gameObject.SetActive(false);
                            Debug.Log($"[RankRowUI] 通过文本隐藏按钮: {text}");
                            break;
                        }
                    }
                }
                
                // 也检查Text组件（非TextMeshPro）
                var legacyTexts = button.GetComponentsInChildren<UnityEngine.UI.Text>();
                foreach (var textComp in legacyTexts)
                {
                    if (textComp != null)
                    {
                        string text = textComp.text;
                        Debug.Log($"[RankRowUI] 按钮Legacy文本: '{text}'");
                        
                        if (text.Contains("购买") || text.Contains("挖掘") || 
                            text.Contains("Buy") || text.Contains("Dig") ||
                            text.Contains("再挖一块"))
                        {
                            button.gameObject.SetActive(false);
                            Debug.Log($"[RankRowUI] 通过Legacy文本隐藏按钮: {text}");
                            break;
                        }
                    }
                }
            }
        }
        
        /// <summary>
        /// 设置地块详情弹窗内容（完全复制BuyLandUI的ShowLandDetail逻辑）
        /// </summary>
        void SetLandDetailPopupContent(GameConfig.LandGradeConfig landConfig, GameObject popup)
        {
            Debug.Log($"[RankRowUI] 设置地块详情内容: {landConfig.landName}");
            
            // 🔧 修复：根据实际的DetailPanel_Land结构查找组件
            var landIcon = FindComponentByName<Image>(popup, "Icon");
            var landNameText = FindComponentByName<TMPro.TextMeshProUGUI>(popup, "Title");
            var ownedText = FindComponentByName<TMPro.TextMeshProUGUI>(popup, "OwnedText");
            
            // 查找价格显示组件（根据实际路径）
            // 🆕 重命名为更明确的名称
            var currencyPriceText = FindComponentByName<TMPro.TextMeshProUGUI>(popup, "LanddeedText"); // 🆕 通用货币价格文本（原landDeedText位置）
            var unusedIngotText = FindComponentByName<TMPro.TextMeshProUGUI>(popup, "IngotText"); // 🆕 标记为不使用的元宝文本
            
            // 🔧 增强组件查找，添加更多调试信息
            Debug.Log($"[RankRowUI] 开始查找宝物概率面板组件...");
            var treasureProbPanelContent = FindGameObjectByName(popup, "TreasureProbPanelContent");
            var treasureProbSingleItem = FindGameObjectByName(popup, "TreasureProbSingleItem");
            
            // 根据实际结构查找宝物概率容器：RatePanel/Viewport/Content
            treasureProbPanelContent = FindGameObjectByName(popup, "Content"); // 这是实际的宝物列表容器
            
            if (treasureProbSingleItem == null)
            {
                Debug.Log("[RankRowUI] TreasureProbSingleItem未找到，尝试其他名称...");
                treasureProbSingleItem = FindGameObjectByName(popup, "TreasureItem");
                if (treasureProbSingleItem == null)
                    treasureProbSingleItem = FindGameObjectByName(popup, "Item");
            }
            
            Debug.Log($"[RankRowUI] 组件查找结果:");
            Debug.Log($"[RankRowUI]   treasureProbPanelContent: {(treasureProbPanelContent != null ? treasureProbPanelContent.name : "null")}");
            Debug.Log($"[RankRowUI]   treasureProbSingleItem: {(treasureProbSingleItem != null ? treasureProbSingleItem.name : "null")}");
            
            // 🔧 调试：列出弹窗中的所有GameObject
            LogAllGameObjectsInPopup(popup);
            
            // 设置地块名称
            if (landNameText != null)
            {
                landNameText.text = landConfig.landName;
                Debug.Log($"[RankRowUI] 设置地块名称: {landConfig.landName}");
            }
            
            // 🆕 根据货币类型显示价格（使用规范命名的currencyPriceText）
            if (currencyPriceText != null)
            {
                if (landConfig.currencyType == GameConfig.CurrencyType.Gold)
                {
                    currencyPriceText.text = FormatNumber(landConfig.price) + " 金币";
                    Debug.Log($"[RankRowUI] 设置金币价格: {landConfig.price}");
                }
                else // LandDeed
                {
                    currencyPriceText.text = FormatNumber(landConfig.price) + " 地契";
                    Debug.Log($"[RankRowUI] 设置地契价格: {landConfig.price}");
                }
                currencyPriceText.gameObject.SetActive(true);
            }
            
            // 隐藏不使用的元宝文本
            if (unusedIngotText != null)
            {
                unusedIngotText.gameObject.SetActive(false);
            }
            
            // 设置拥有数量（只显示数字，和地块购买界面一样）
            if (ownedText != null)
            {
                int ownedCount = GetLandOwnedCount(landConfig.landID);
                ownedText.text = ownedCount.ToString();
                Debug.Log($"[RankRowUI] 设置拥有数量: {ownedCount}");
            }
            
            // 🆕 设置地块图标（从Addressables异步加载）
            if (landIcon != null)
            {
                var landConfigData = ConfigSystem.ConfigManager.Instance?.GetLandConfig(landConfig.landID);
                if (landConfigData != null)
                {
                    landConfigData.LoadIcon((sprite) => {
                        if (landIcon != null && sprite != null)
                        {
                            landIcon.sprite = sprite;
                            Debug.Log($"[RankRowUI] 弹窗中从Addressables加载地块图标成功: {landConfig.landID}");
                        }
                        else
                        {
                            Debug.LogWarning($"[RankRowUI] 弹窗中Addressables加载地块图标失败: {landConfig.landID}");
                        }
                    });
                }
                else
                {
                    Debug.LogWarning($"[RankRowUI] 弹窗中地块配置不存在: {landConfig.landID}");
                }
            }
            
            // 🔧 关键：设置宝物概率信息
            // 从RankUI获取TreasureProbSingleItem预制体
            var rankUI = GetComponentInParent<RankUI>();
            GameObject treasureProbSingleItemPrefab = null;
            
            if (rankUI != null)
            {
                treasureProbSingleItemPrefab = rankUI.GetTreasureProbSingleItemPrefab();
                if (treasureProbSingleItemPrefab != null)
                {
                    Debug.Log("[RankRowUI] 从RankUI获取TreasureProbSingleItem预制体成功");
                }
                else
                {
                    Debug.LogError("[RankRowUI] RankUI的treasureProbSingleItemPrefab为空，请在Inspector中设置");
                }
            }
            else
            {
                Debug.LogError("[RankRowUI] 找不到RankUI组件");
            }
            
            SetTreasureProbabilityPanel(landConfig, treasureProbPanelContent, treasureProbSingleItemPrefab);
        }
        
        /// <summary>
        /// 查找指定名称的组件
        /// </summary>
        T FindComponentByName<T>(GameObject parent, string componentName) where T : Component
        {
            var allComponents = parent.GetComponentsInChildren<T>(true);
            foreach (var component in allComponents)
            {
                if (component.name == componentName)
                {
                    return component;
                }
            }
            
            // 如果找不到，尝试包含名称的匹配
            foreach (var component in allComponents)
            {
                if (component.name.ToLower().Contains(componentName.ToLower()))
                {
                    Debug.Log($"[RankRowUI] 通过部分匹配找到组件: {component.name} (查找: {componentName})");
                    return component;
                }
            }
            
            Debug.LogWarning($"[RankRowUI] 未找到组件: {componentName}");
            return null;
        }
        
        /// <summary>
        /// 查找指定名称的GameObject
        /// </summary>
        GameObject FindGameObjectByName(GameObject parent, string gameObjectName)
        {
            var allTransforms = parent.GetComponentsInChildren<Transform>(true);
            foreach (var transform in allTransforms)
            {
                if (transform.name == gameObjectName)
                {
                    return transform.gameObject;
                }
            }
            
            // 如果找不到，尝试包含名称的匹配
            foreach (var transform in allTransforms)
            {
                if (transform.name.ToLower().Contains(gameObjectName.ToLower()))
                {
                    Debug.Log($"[RankRowUI] 通过部分匹配找到GameObject: {transform.name} (查找: {gameObjectName})");
                    return transform.gameObject;
                }
            }
            
            Debug.LogWarning($"[RankRowUI] 未找到GameObject: {gameObjectName}");
            return null;
        }
        
        /// <summary>
        /// 调试：列出弹窗中的所有GameObject
        /// </summary>
        void LogAllGameObjectsInPopup(GameObject popup)
        {
            Debug.Log($"[RankRowUI] ========== 弹窗结构调试 ==========");
            var allTransforms = popup.GetComponentsInChildren<Transform>(true);
            foreach (var transform in allTransforms)
            {
                string path = GetGameObjectPath(transform);
                Debug.Log($"[RankRowUI] GameObject: {path}");
            }
            Debug.Log($"[RankRowUI] ========== 弹窗结构调试结束 ==========");
        }
        
        /// <summary>
        /// 获取GameObject的完整路径
        /// </summary>
        string GetGameObjectPath(Transform transform)
        {
            string path = transform.name;
            Transform parent = transform.parent;
            while (parent != null)
            {
                path = parent.name + "/" + path;
                parent = parent.parent;
            }
            return path;
        }
        
        /// <summary>
        /// 数字格式化（复制BuyLandUI的方法）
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
        /// 设置宝物概率面板（完全复制BuyLandUI的逻辑）
        /// </summary>
        void SetTreasureProbabilityPanel(GameConfig.LandGradeConfig landConfig, GameObject treasureProbPanelContent, GameObject treasureProbSingleItemPrefab)
        {
            if (treasureProbPanelContent == null || treasureProbSingleItemPrefab == null)
            {
                Debug.LogError("[RankRowUI] 宝物概率面板组件未找到");
                return;
            }
            
            Debug.Log($"[RankRowUI] ========== 设置宝物概率面板 ==========");
            Debug.Log($"[RankRowUI] 地块: {landConfig.landName}");
            
            // 清除现有的宝物项目（修复：删除所有TreasureProbSingleItem(Clone)）
            List<GameObject> childrenToDestroy = new List<GameObject>();
            foreach (Transform child in treasureProbPanelContent.transform)
            {
                // 删除所有克隆的宝物项目，保留固定的UI元素
                if (child.name.Contains("TreasureProbSingleItem") || child.name.Contains("Clone"))
                {
                    childrenToDestroy.Add(child.gameObject);
                }
            }
            foreach (var child in childrenToDestroy)
            {
                Destroy(child);
            }
            Debug.Log($"[RankRowUI] 清除了 {childrenToDestroy.Count} 个旧的宝物项目");
            
            // 确保所有宝物配置都已解析（表驱动）
            foreach (var drop in landConfig.treasureDrops)
            {
                if (drop.treasure == null && !string.IsNullOrEmpty(drop.treasureID))
                {
                    drop.ResolveTreasure();
                }
            }
            
            // 显示原始配置
            Debug.Log($"[RankRowUI] 原始宝物配置 ({landConfig.treasureDrops.Count}个):");
            foreach (var drop in landConfig.treasureDrops)
            {
                if (drop.treasure != null)
                {
                    Debug.Log($"[RankRowUI]   {drop.treasure.treasureName} ({drop.treasure.Rarity}): {drop.probability:F4} ({drop.probability * 100:F2}%)");
                }
                else if (!string.IsNullOrEmpty(drop.treasureID))
                {
                    Debug.LogWarning($"[RankRowUI]   无法解析宝物ID: {drop.treasureID}");
                }
            }
            
            // 🆕 使用统一概率系统获取最终概率（包含所有加成）
            var (treasureDrops, itemDrops) = UnifiedProbabilitySystem.CalculateFinalProbabilities(landConfig, landConfig.landID);
            
            // 合并宝物和物品显示（如果需要在同一个面板显示）
            List<GameConfig.TreasureDropConfig> dropsToUse = treasureDrops;
            
            // 创建宝物概率UI项目
            foreach (var treasureDrop in dropsToUse)
            {
                // 确保宝物已解析
                if (treasureDrop.treasure == null && !string.IsNullOrEmpty(treasureDrop.treasureID))
                {
                    treasureDrop.ResolveTreasure();
                }
                
                if (treasureDrop.treasure != null)
                {
                    GameObject item = Instantiate(treasureProbSingleItemPrefab, treasureProbPanelContent.transform);
                    var itemScript = item.GetComponent<TreasureProbSingleItem>();
                    if (itemScript != null)
                    {
                        itemScript.SetItem(treasureDrop.treasure, treasureDrop.probability);
                        Debug.Log($"[RankRowUI]   创建UI项: {treasureDrop.treasure.treasureName} - {treasureDrop.probability * 100:F2}%");
                    }
                    else
                    {
                        Debug.LogError($"[RankRowUI] TreasureProbSingleItem脚本未找到");
                    }
                }
                else
                {
                    Debug.LogWarning($"[RankRowUI]   跳过无效宝物配置: treasureID={treasureDrop.treasureID}");
                }
            }
            Debug.Log($"[RankRowUI] ========== 宝物概率面板设置完成 ==========");
        }
        
        /// <summary>
        /// 设置关闭按钮事件
        /// </summary>
        void SetupCloseButton(GameObject popup)
        {
            Debug.Log("[RankRowUI] 设置关闭按钮事件");
            
            var buttons = popup.GetComponentsInChildren<Button>(true);
            foreach (var button in buttons)
            {
                string buttonName = button.name.ToLower();
                Debug.Log($"[RankRowUI] 检查关闭按钮: {button.name}");
                
                // 查找关闭按钮
                if (buttonName.Contains("close") || buttonName.Contains("关闭"))
                {
                    button.onClick.RemoveAllListeners();
                    button.onClick.AddListener(() => {
                        Debug.Log("[RankRowUI] 关闭地块详情弹窗");
                        Destroy(popup);
                    });
                    Debug.Log($"[RankRowUI] 设置关闭按钮事件: {button.name}");
                    return;
                }
                
                // 也检查按钮文本
                var buttonTexts = button.GetComponentsInChildren<TMPro.TextMeshProUGUI>();
                foreach (var textComp in buttonTexts)
                {
                    if (textComp != null && (textComp.text.Contains("关闭") || textComp.text.Contains("Close")))
                    {
                        button.onClick.RemoveAllListeners();
                        button.onClick.AddListener(() => {
                            Debug.Log("[RankRowUI] 关闭地块详情弹窗");
                            Destroy(popup);
                        });
                        Debug.Log($"[RankRowUI] 通过文本设置关闭按钮事件: {textComp.text}");
                        return;
                    }
                }
                
                // 也检查Legacy Text
                var legacyTexts = button.GetComponentsInChildren<UnityEngine.UI.Text>();
                foreach (var textComp in legacyTexts)
                {
                    if (textComp != null && (textComp.text.Contains("关闭") || textComp.text.Contains("Close")))
                    {
                        button.onClick.RemoveAllListeners();
                        button.onClick.AddListener(() => {
                            Debug.Log("[RankRowUI] 关闭地块详情弹窗");
                            Destroy(popup);
                        });
                        Debug.Log($"[RankRowUI] 通过Legacy文本设置关闭按钮事件: {textComp.text}");
                        return;
                    }
                }
            }
            
            Debug.LogWarning("[RankRowUI] 未找到关闭按钮");
        }
        
        /// <summary>
        /// 获取玩家拥有的地块数量
        /// </summary>
        int GetLandOwnedCount(string landID)
        {
            if (DigManager.Instance != null && DigManager.Instance.Player != null)
            {
                var landData = DigManager.Instance.Player.PlayerOwnedLandCount.Find(x => x.LandID == landID);
                return landData?.Count ?? 0;
            }
            return 0;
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
    }
}
