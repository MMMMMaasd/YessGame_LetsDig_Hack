using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace YardSystem
{
    /// <summary>
    /// 院子建筑完整UI系统
    /// 包含：建造按钮 → 选择面板 → 分类筛选 → 购买 → 拖拽放置
    /// </summary>
    public class YardBuildingUI_Complete : MonoBehaviour
    {
        [Header("主按钮")]
        [SerializeField] private Button openBuildingPanelButton;  // "建造"按钮

        [Header("建筑选择面板")]
        [SerializeField] private GameObject buildingSelectionPanel;
        [SerializeField] private Button closePanelButton;
        [SerializeField] private Transform categoryButtonContainer;  // 分类按钮容器
        [SerializeField] private GameObject categoryButtonPrefab;   // 分类按钮Prefab
        [SerializeField] private Transform buildingListContainer;   // 建筑列表容器
        [SerializeField] private GameObject buildingItemPrefab;     // 建筑项Prefab

        [Header("面板内的建造按钮")]
        [SerializeField] private Button startBuildButton;           // 面板内的"建造"按钮（确认选择）

        [Header("建造模式操作按钮（在Canvas上）")]
        [SerializeField] private GameObject buildModeButtonsPanel;  // 建造模式按钮容器
        [SerializeField] private Button rotateBuildingButton;       // 旋转按钮
        [SerializeField] private Button cancelBuildButton;          // 取消按钮
        [SerializeField] private Button confirmPlacementButton;     // 确认放置按钮（可选）

        [Header("信息显示")]
        [SerializeField] private TMP_Text selectedBuildingNameText;
        [SerializeField] private Image selectedBuildingIcon;
        [SerializeField] private TMP_Text buildCostText;
        [SerializeField] private TMP_Text buildingInfoText;
        [SerializeField] private TMP_Text netWorthText;  // 🆕 身价显示

        [Header("玩家状态显示")]
        [SerializeField] private TMP_Text playerGoldText;      // 玩家金币
        [SerializeField] private TMP_Text playerIngotText;     // 玩家元宝
        [SerializeField] private TMP_Text playerNetWorthText;  // 玩家总身价

        private List<GameObject> spawnedCategoryButtons = new List<GameObject>();
        private List<GameObject> spawnedBuildingItems = new List<GameObject>();
        private string currentCategory = "";  // 当前选中的分类（空=全部）
        private YardBuildingConfig selectedBuilding;  // 当前选中的建筑

        private void Start()
        {
            InitializeUI();
            
            // 订阅PlayerData变化事件
            if (DigManager.Instance != null)
            {
                DigManager.OnPlayerDataChanged += UpdatePlayerStats;
            }
            
            // 初始更新
            UpdatePlayerStats();
        }
        
        private void OnEnable()
        {
            // 每次激活时更新玩家状态
            UpdatePlayerStats();
        }

        private void InitializeUI()
        {
            // 设置按钮事件
            openBuildingPanelButton?.onClick.AddListener(OnOpenBuildingPanel);
            closePanelButton?.onClick.AddListener(OnClosePanel);
            startBuildButton?.onClick.AddListener(OnStartBuildMode);  // 🎯 面板内的"建造"按钮
            rotateBuildingButton?.onClick.AddListener(OnRotateBuilding);
            cancelBuildButton?.onClick.AddListener(OnCancelBuild);
            confirmPlacementButton?.onClick.AddListener(OnConfirmPlacement);

            // 初始隐藏面板和建造模式按钮
            if (buildingSelectionPanel != null)
            {
                buildingSelectionPanel.SetActive(false);
            }

            if (buildModeButtonsPanel != null)
            {
                buildModeButtonsPanel.SetActive(false);  // 🎯 初始隐藏建造模式按钮
            }

            // 订阅建筑系统事件
            if (YardGridBuildingSystem_UI.Instance != null)
            {
                YardGridBuildingSystem_UI.Instance.OnSelectedChanged += OnBuildingSelectionChanged;
                YardGridBuildingSystem_UI.Instance.OnObjectPlaced += OnBuildingPlaced;
            }
        }

        private void OnDestroy()
        {
            // 取消订阅BuildingSystem事件
            if (YardGridBuildingSystem_UI.Instance != null)
            {
                YardGridBuildingSystem_UI.Instance.OnSelectedChanged -= OnBuildingSelectionChanged;
                YardGridBuildingSystem_UI.Instance.OnObjectPlaced -= OnBuildingPlaced;
            }

            // 取消订阅DigManager事件
            if (DigManager.Instance != null)
            {
                DigManager.OnPlayerDataChanged -= UpdatePlayerStats;
            }
        }

        /// <summary>
        /// 打开建筑面板
        /// </summary>
        private void OnOpenBuildingPanel()
        {
            if (YardBuildingManager.Instance == null || !YardBuildingManager.Instance.IsConfigLoaded())
            {
                Debug.LogError("[YardBuildingUI_Complete] YardBuildingManager未初始化");
                return;
            }

            buildingSelectionPanel?.SetActive(true);

            // 🎯 Step 1: 创建分类按钮
            CreateCategoryButtons();

            // 🎯 Step 2: 显示所有建筑（默认）
            ShowBuildingsByCategory("");
            
            // 🆕 禁用isometric view的滑动
            if (IsometricCameraController.Instance != null)
            {
                IsometricCameraController.Instance.SetInputBlocked(true);
            }

            Debug.Log("[YardBuildingUI_Complete] 打开建筑选择面板");
        }

        /// <summary>
        /// 创建分类按钮
        /// </summary>
        private void CreateCategoryButtons()
        {
            // 清除现有按钮
            foreach (var btn in spawnedCategoryButtons)
            {
                Destroy(btn);
            }
            spawnedCategoryButtons.Clear();

            if (categoryButtonPrefab == null || categoryButtonContainer == null) return;

            // "全部"按钮
            CreateCategoryButton("全部", "");

            // 从CSV获取所有分类
            List<string> categories = YardBuildingManager.Instance.GetAllCategories();
            foreach (var category in categories)
            {
                CreateCategoryButton(category, category);
            }

            Debug.Log($"[YardBuildingUI_Complete] 创建了 {categories.Count + 1} 个分类按钮");
        }

        /// <summary>
        /// 创建单个分类按钮
        /// </summary>
        private void CreateCategoryButton(string displayName, string categoryFilter)
        {
            GameObject buttonObj = Instantiate(categoryButtonPrefab, categoryButtonContainer);
            spawnedCategoryButtons.Add(buttonObj);

            // 设置文字
            TMP_Text text = buttonObj.GetComponentInChildren<TMP_Text>();
            if (text != null)
            {
                text.text = displayName;
            }

            // 设置点击事件
            Button btn = buttonObj.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.AddListener(() => OnCategoryButtonClick(categoryFilter));
            }
        }

        /// <summary>
        /// 分类按钮点击
        /// </summary>
        private void OnCategoryButtonClick(string category)
        {
            currentCategory = category;
            ShowBuildingsByCategory(category);

            Debug.Log($"[YardBuildingUI_Complete] 切换分类: {(string.IsNullOrEmpty(category) ? "全部" : category)}");
        }

        /// <summary>
        /// 显示指定分类的建筑列表
        /// </summary>
        private void ShowBuildingsByCategory(string category)
        {
            // 清除现有建筑项
            foreach (var item in spawnedBuildingItems)
            {
                Destroy(item);
            }
            spawnedBuildingItems.Clear();

            if (buildingItemPrefab == null || buildingListContainer == null) return;

            // 获取建筑列表
            List<YardBuildingConfig> buildings;
            if (string.IsNullOrEmpty(category))
            {
                buildings = YardBuildingManager.Instance.GetAllBuildings();
            }
            else
            {
                buildings = YardBuildingManager.Instance.GetBuildingsByCategory(category);
            }

            // 创建建筑项
            foreach (var building in buildings)
            {
                CreateBuildingItem(building);
            }

            Debug.Log($"[YardBuildingUI_Complete] 显示了 {buildings.Count} 个建筑");
        }

        /// <summary>
        /// 创建单个建筑项
        /// </summary>
        private void CreateBuildingItem(YardBuildingConfig building)
        {
            GameObject itemObj = Instantiate(buildingItemPrefab, buildingListContainer);
            spawnedBuildingItems.Add(itemObj);

            // 🆕 设置背景颜色（根据稀有度）
            Image bgImage = itemObj.GetComponent<Image>();
            if (bgImage != null)
            {
                ItemSystem.ItemRarity itemRarity = ConvertRarityStringToEnum(building.Rarity);
                Color rarityColor = GetRarityColor(itemRarity);
                bgImage.color = rarityColor;
            }

            // 设置图标
            Image icon = itemObj.transform.Find("Icon")?.GetComponent<Image>();
            if (icon != null)
            {
                YardBuildingManager.Instance.LoadBuildingIcon(building, (sprite) =>
                {
                    if (icon != null && sprite != null)
                    {
                        icon.sprite = sprite;
                    }
                });
            }

            // 设置名称
            TMP_Text nameText = itemObj.transform.Find("NameText")?.GetComponent<TMP_Text>();
            if (nameText != null)
            {
                nameText.text = building.DisplayName;
            }

            // 设置价格
            TMP_Text priceText = itemObj.transform.Find("PriceText")?.GetComponent<TMP_Text>();
            if (priceText != null)
            {
                priceText.text = $"{building.BuildCost}金";
            }

            // 设置尺寸信息
            TMP_Text sizeText = itemObj.transform.Find("SizeText")?.GetComponent<TMP_Text>();
            if (sizeText != null)
            {
                sizeText.text = $"{building.Width}×{building.Height}";
            }

            // 设置按钮点击事件
            Button btn = itemObj.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.AddListener(() => OnBuildingItemClick(building));
            }
        }

        /// <summary>
        /// 建筑项点击（只选择，不立即进入建造模式）
        /// </summary>
        private void OnBuildingItemClick(YardBuildingConfig building)
        {
            // 🎯 只是选中建筑，显示信息
            selectedBuilding = building;
            
            // 更新UI显示选中的建筑信息
            UpdateSelectedBuildingDisplay(building);

            Debug.Log($"[YardBuildingUI_Complete] 选中建筑: {building.DisplayName}");
        }

        /// <summary>
        /// 点击面板内的"建造"按钮（确认开始建造）
        /// </summary>
        private void OnStartBuildMode()
        {
            if (selectedBuilding == null)
            {
                Debug.LogWarning("[YardBuildingUI_Complete] 未选择建筑");
                return;
            }

            // 检查金币
            if (selectedBuilding.BuildCost > 0)
            {
                if (DigManager.Instance.Player.Gold < selectedBuilding.BuildCost)
                {
                    Debug.Log($"[YardBuildingUI_Complete] ❌ 金币不足: 需要{selectedBuilding.BuildCost}, 拥有{DigManager.Instance.Player.Gold}");
                    // TODO: 显示提示UI
                    return;
                }
            }

            // 检查物品
            if (selectedBuilding.RequiredItemID > 0)
            {
                int ownedCount = ItemSystem.ItemManager.Instance.GetItemQuantity(selectedBuilding.RequiredItemID);
                if (ownedCount < selectedBuilding.RequiredItemCount)
                {
                    Debug.Log($"[YardBuildingUI_Complete] ❌ 物品不足: 需要{selectedBuilding.RequiredItemCount}, 拥有{ownedCount}");
                    return;
                }
            }

            // 🎯 进入建造模式
            EnterBuildMode();

            Debug.Log($"[YardBuildingUI_Complete] ✅ 进入建造模式: {selectedBuilding.DisplayName}");
        }

        /// <summary>
        /// 进入建造模式（同时支持UI和Tilemap版本）
        /// </summary>
        private void EnterBuildMode()
        {
            // 🎯 隐藏BuildingSelectionPanel
            if (buildingSelectionPanel != null)
            {
                buildingSelectionPanel.SetActive(false);
            }

            // 🎯 显示建造模式操作按钮
            if (buildModeButtonsPanel != null)
            {
                buildModeButtonsPanel.SetActive(true);
            }
            
            // 🆕 重新启用isometric view的滑动（进入建造模式后允许滑动）
            if (IsometricCameraController.Instance != null)
            {
                IsometricCameraController.Instance.SetInputBlocked(false);
            }

            // 🎯 激活Grid系统的建造模式
            if (selectedBuilding != null)
            {
                // 优先使用Tilemap版本
                if (YardGridBuildingSystem_Tilemap.Instance != null)
                {
                    YardGridBuildingSystem_Tilemap.Instance.SelectBuildingType(selectedBuilding);
                    YardGridBuildingSystem_Tilemap.Instance.ToggleBuildMode(true);
                }
                // 回退到UI版本
                else if (YardGridBuildingSystem_UI.Instance != null)
                {
                    YardGridBuildingSystem_UI.Instance.SelectBuildingType(selectedBuilding);
                    YardGridBuildingSystem_UI.Instance.ToggleBuildMode(true);
                }
            }

            Debug.Log("[YardBuildingUI_Complete] 🏗️ 建造模式已激活");
        }

        /// <summary>
        /// 退出建造模式（同时支持UI和Tilemap版本）
        /// </summary>
        private void ExitBuildMode()
        {
            // 🎯 隐藏建造模式操作按钮
            if (buildModeButtonsPanel != null)
            {
                buildModeButtonsPanel.SetActive(false);
            }

            // 🎯 关闭Grid系统的建造模式
            if (YardGridBuildingSystem_Tilemap.Instance != null)
            {
                YardGridBuildingSystem_Tilemap.Instance.DeselectBuildingType();
                YardGridBuildingSystem_Tilemap.Instance.ToggleBuildMode(false);
            }
            else if (YardGridBuildingSystem_UI.Instance != null)
            {
                YardGridBuildingSystem_UI.Instance.DeselectBuildingType();
                YardGridBuildingSystem_UI.Instance.ToggleBuildMode(false);
            }

            Debug.Log("[YardBuildingUI_Complete] 🏗️ 建造模式已退出");
        }

        /// <summary>
        /// 旋转建筑（同时支持UI和Tilemap版本）
        /// </summary>
        private void OnRotateBuilding()
        {
            // 🎯 检查UI版本的Ghost
            var ghostUI = FindObjectOfType<YardBuildingGhost_V2>();
            if (ghostUI != null && ghostUI.IsPrePlaced())
            {
                ghostUI.RotatePrePlaced();
                return;
            }

            // 🎯 检查Tilemap版本的Ghost
            var ghostTilemap = FindObjectOfType<YardBuildingGhost_Tilemap>();
            if (ghostTilemap != null && ghostTilemap.IsPrePlaced())
            {
                ghostTilemap.RotatePrePlaced();
                return;
            }

            // 🎯 未预放置时，旋转系统
            if (YardGridBuildingSystem_UI.Instance != null)
            {
                YardGridBuildingSystem_UI.Instance.RotateBuilding();
            }
            else if (YardGridBuildingSystem_Tilemap.Instance != null)
            {
                YardGridBuildingSystem_Tilemap.Instance.RotateBuilding();
            }
        }

        /// <summary>
        /// 取消建造（直接退出建造模式）
        /// </summary>
        private void OnCancelBuild()
        {
            // 🎯 无论是否预放置，点击取消都直接退出建造模式
            Debug.Log("[YardBuildingUI_Complete] 点击取消，退出建造模式");

            // 🎯 退出建造模式
            ExitBuildMode();

            // 🎯 重新打开BuildingSelectionPanel
            if (buildingSelectionPanel != null)
            {
                buildingSelectionPanel.SetActive(true);
            }

            Debug.Log("[YardBuildingUI_Complete] 重新打开选择面板");
        }

        /// <summary>
        /// 确认放置（同时支持UI和Tilemap版本）
        /// </summary>
        private void OnConfirmPlacement()
        {
            // 🎯 UI版本
            var ghostUI = FindObjectOfType<YardBuildingGhost_V2>();
            if (ghostUI != null)
            {
                ghostUI.ConfirmPlacement();
                return;
            }

            // 🎯 Tilemap版本
            var ghostTilemap = FindObjectOfType<YardBuildingGhost_Tilemap>();
            if (ghostTilemap != null)
            {
                ghostTilemap.ConfirmPlacement();
                return;
            }

            Debug.LogWarning("[YardBuildingUI_Complete] ⚠️ 未找到任何Ghost组件");
        }

        /// <summary>
        /// 关闭面板（X按钮）
        /// </summary>
        private void OnClosePanel()
        {
            buildingSelectionPanel?.SetActive(false);
            selectedBuilding = null;
            UpdateSelectedBuildingDisplay(null);
            
            // 🆕 重新启用isometric view的滑动
            if (IsometricCameraController.Instance != null)
            {
                IsometricCameraController.Instance.SetInputBlocked(false);
            }

            Debug.Log("[YardBuildingUI_Complete] 关闭建筑选择面板");
        }

        /// <summary>
        /// 建筑选择变化回调
        /// </summary>
        private void OnBuildingSelectionChanged(object sender, System.EventArgs e)
        {
            YardBuildingConfig selected = null;
            
            if (YardGridBuildingSystem_Tilemap.Instance != null)
            {
                selected = YardGridBuildingSystem_Tilemap.Instance.GetSelectedBuildingType();
            }
            else if (YardGridBuildingSystem_UI.Instance != null)
            {
                selected = YardGridBuildingSystem_UI.Instance.GetSelectedBuildingType();
            }
            
            UpdateSelectedBuildingDisplay(selected);
        }

        /// <summary>
        /// 建筑放置回调（真正放置时才扣金币）
        /// </summary>
        private void OnBuildingPlaced(object sender, System.EventArgs e)
        {
            YardBuildingConfig placedBuilding = null;
            
            if (YardGridBuildingSystem_Tilemap.Instance != null)
            {
                placedBuilding = YardGridBuildingSystem_Tilemap.Instance.GetSelectedBuildingType();
            }
            else if (YardGridBuildingSystem_UI.Instance != null)
            {
                placedBuilding = YardGridBuildingSystem_UI.Instance.GetSelectedBuildingType();
            }
            
            if (placedBuilding == null) return;

            // 🎯 扣除金币（真正放置时才扣）
            if (placedBuilding.BuildCost > 0)
            {
                DigManager.Instance.Player.Gold -= placedBuilding.BuildCost;
                DigManager.Instance.SavePlayerData();
                Debug.Log($"[YardBuildingUI_Complete] 💰 扣除金币: -{placedBuilding.BuildCost}");
            }

            // 🎯 扣除物品
            if (placedBuilding.RequiredItemID > 0)
            {
                ItemSystem.ItemManager.Instance.RemoveItem(placedBuilding.RequiredItemID, placedBuilding.RequiredItemCount);
                Debug.Log($"[YardBuildingUI_Complete] 📦 扣除物品: ID={placedBuilding.RequiredItemID}, 数量={placedBuilding.RequiredItemCount}");
            }

            // 🎯 保存建筑
            YardBuildingSaveManager_UI.Instance?.SaveBuildings();

            Debug.Log($"[YardBuildingUI_Complete] ✅ 建筑真正放置完成: {placedBuilding.DisplayName}");

            // 🎯 放置后自动退出建造模式，重新打开面板（可连续建造）
            ExitBuildMode();
            
            if (buildingSelectionPanel != null)
            {
                buildingSelectionPanel.SetActive(true);
            }
            
            // 清除选中状态
            selectedBuilding = null;
            UpdateSelectedBuildingDisplay(null);
        }

        /// <summary>
        /// 更新选中建筑显示
        /// </summary>
        private void UpdateSelectedBuildingDisplay(YardBuildingConfig building)
        {
            if (building != null)
            {
                if (selectedBuildingNameText != null)
                {
                    selectedBuildingNameText.text = building.DisplayName;
                }

                if (buildCostText != null)
                {
                    buildCostText.text = $"{building.BuildCost}金";
                }

                if (buildingInfoText != null)
                {
                    string buildingTypeDisplay = GetBuildingTypeDisplay(building.GetBuildingType());
                    float baseAttraction = building.BaseAttraction;
                    buildingInfoText.text = $"{buildingTypeDisplay} | 尺寸:{building.Width}×{building.Height}\n" +
                                           $"吸引力: +{baseAttraction:F1} | 稀有度:{building.Rarity}";
                }
                
                if (netWorthText != null)
                {
                    netWorthText.text = $"身价: {FormatNumber(building.NetWorthValue)}";
                }

                if (selectedBuildingIcon != null)
                {
                    YardBuildingManager.Instance.LoadBuildingIcon(building, (sprite) =>
                    {
                        if (selectedBuildingIcon != null && sprite != null)
                        {
                            selectedBuildingIcon.sprite = sprite;
                            selectedBuildingIcon.gameObject.SetActive(true);
                        }
                    });
                }

                // 显示操作按钮
                rotateBuildingButton?.gameObject.SetActive(true);
                cancelBuildButton?.gameObject.SetActive(true);
            }
            else
            {
                if (selectedBuildingNameText != null)
                {
                    selectedBuildingNameText.text = "未选择";
                }

                if (buildCostText != null)
                {
                    buildCostText.text = "-";
                }

                if (buildingInfoText != null)
                {
                    buildingInfoText.text = "";
                }
                
                if (netWorthText != null)
                {
                    netWorthText.text = "";
                }

                if (selectedBuildingIcon != null)
                {
                    selectedBuildingIcon.gameObject.SetActive(false);
                }

                // 隐藏操作按钮
                rotateBuildingButton?.gameObject.SetActive(false);
                cancelBuildButton?.gameObject.SetActive(false);
            }
        }
        
        /// <summary>
        /// 将建筑稀有度字符串转换为ItemRarity枚举
        /// </summary>
        private ItemSystem.ItemRarity ConvertRarityStringToEnum(string rarityStr)
        {
            return rarityStr switch
            {
                "凡品" => ItemSystem.ItemRarity.Common,
                "下品" => ItemSystem.ItemRarity.Rare,
                "中品" => ItemSystem.ItemRarity.Epic,
                "上品" => ItemSystem.ItemRarity.Legendary,
                "极品" => ItemSystem.ItemRarity.Mythic,
                "仙品" => ItemSystem.ItemRarity.Mythic,  // 仙品映射到Mythic
                "完美" => ItemSystem.ItemRarity.Mythic,  // 完美映射到Mythic
                _ => ItemSystem.ItemRarity.Common
            };
        }
        
        /// <summary>
        /// 获取稀有度颜色
        /// </summary>
        private Color GetRarityColor(ItemSystem.ItemRarity rarity)
        {
            return rarity switch
            {
                ItemSystem.ItemRarity.Common => new Color(0.8f, 0.8f, 0.8f, 1f),      // 凡品 - 灰白色
                ItemSystem.ItemRarity.Rare => new Color(0.38f, 0.64f, 1f, 1f),        // 下品 - 蓝色
                ItemSystem.ItemRarity.Epic => new Color(0.5f, 0.3f, 1f, 1f),          // 中品 - 紫色
                ItemSystem.ItemRarity.Legendary => new Color(1f, 0.87f, 0.14f, 1f),   // 上品 - 橙色
                ItemSystem.ItemRarity.Mythic => new Color(1f, 0.35f, 0.35f, 1f),      // 极品/仙品/完美 - 红色
                _ => Color.white
            };
        }
        
        /// <summary>
        /// 获取建筑类型的中文显示
        /// </summary>
        private string GetBuildingTypeDisplay(YardBuildingType type)
        {
            return type switch
            {
                YardBuildingType.Viewing => "观赏建筑",
                YardBuildingType.Decoration => "装饰建筑",
                YardBuildingType.Functional => "功能建筑",
                YardBuildingType.Cultural => "文化建筑",
                YardBuildingType.Natural => "自然建筑",
                _ => "未知类型"
            };
        }
        
        /// <summary>
        /// 格式化数字（K、M显示）
        /// </summary>
        private string FormatNumber(long number)
        {
            if (number >= 1000000)
            {
                return $"{number / 1000000f:F1}M";
            }
            else if (number >= 1000)
            {
                return $"{number / 1000f:F1}K";
            }
            else
            {
                return number.ToString();
            }
        }

        /// <summary>
        /// 更新玩家状态显示（金币、元宝、身价）
        /// </summary>
        private void UpdatePlayerStats()
        {
            if (DigManager.Instance == null || DigManager.Instance.Player == null)
            {
                Debug.LogWarning("[YardBuildingUI] ⚠️ DigManager或Player未初始化");
                return;
            }

            PlayerData player = DigManager.Instance.Player;

            // 更新金币
            if (playerGoldText != null)
            {
                playerGoldText.text = $"金币: {FormatNumber(player.Gold)}";
            }
            else
            {
                Debug.LogWarning("[YardBuildingUI] ⚠️ playerGoldText未设置！");
            }

            // 更新元宝
            if (playerIngotText != null)
            {
                playerIngotText.text = $"元宝: {FormatNumber(player.Ingots)}";
            }
            else
            {
                Debug.LogWarning("[YardBuildingUI] ⚠️ playerIngotText未设置！");
            }

            // 🎯 更新总身价（NetWorth已包含宝物+建筑）
            if (playerNetWorthText != null)
            {
                long netWorth = player.NetWorth; // NetWorth的getter自动计算宝物+建筑
                string formatted = FormatNumber(netWorth);
                playerNetWorthText.text = $"身价: {formatted}";
                Debug.Log($"[YardBuildingUI] 💎 身价更新: NetWorth={netWorth} (其中建筑身价={player.BuildingNetWorth}), 格式化后='{formatted}', UI显示='{playerNetWorthText.text}'");
            }
            else
            {
                Debug.LogWarning("[YardBuildingUI] ⚠️ playerNetWorthText未设置！请在Inspector中拖拽UI元素！");
            }

            Debug.Log($"[YardBuildingUI] 🔄 更新玩家状态 - 金币: {player.Gold}, 元宝: {player.Ingots}, 总身价: {player.NetWorth} (其中建筑身价:{player.BuildingNetWorth})");
        }
    }
}

