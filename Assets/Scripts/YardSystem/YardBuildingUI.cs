using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace YardSystem
{
    /// <summary>
    /// 院子建筑UI管理器
    /// 管理建筑选择面板、按钮等UI交互
    /// </summary>
    public class YardBuildingUI : MonoBehaviour
    {
        [Header("分类过滤")]
        [SerializeField] private string currentCategoryFilter = "";  // 当前分类过滤（空=显示全部）

        [Header("UI组件")]
        [SerializeField] private GameObject buildingSelectionPanel;
        [SerializeField] private Transform buildingButtonContainer;
        [SerializeField] private GameObject buildingButtonPrefab;
        [SerializeField] private Button closePanelButton;
        [SerializeField] private Button rotateBuildingButton;
        [SerializeField] private Button demolishModeButton;

        [Header("信息显示")]
        [SerializeField] private TMP_Text selectedBuildingNameText;
        [SerializeField] private TMP_Text buildCostText;
        [SerializeField] private Image selectedBuildingIcon;

        [Header("开启建造模式按钮")]
        [SerializeField] private Button openBuildModeButton;

        private List<GameObject> spawnedButtons = new List<GameObject>();
        private bool isDemolishMode = false;

        private void Start()
        {
            InitializeUI();
            LoadPlayerBuildings();
        }

        private void OnEnable()
        {
            if (buildingSelectionPanel != null)
            {
                buildingSelectionPanel.SetActive(false);
            }
        }

        private void InitializeUI()
        {
            // 设置按钮事件
            closePanelButton?.onClick.AddListener(CloseBuildingSelectionPanel);
            rotateBuildingButton?.onClick.AddListener(OnRotateButtonClick);
            demolishModeButton?.onClick.AddListener(OnDemolishModeButtonClick);
            openBuildModeButton?.onClick.AddListener(OpenBuildingSelectionPanel);

            // 订阅建筑系统事件
            if (YardGridBuildingSystem_UI.Instance != null)
            {
                YardGridBuildingSystem_UI.Instance.OnSelectedChanged += OnBuildingSelectionChanged;
                YardGridBuildingSystem_UI.Instance.OnObjectPlaced += OnBuildingPlaced;
                YardGridBuildingSystem_UI.Instance.OnObjectDemolished += OnBuildingDemolished;
            }
        }

        private void OnDestroy()
        {
            if (YardGridBuildingSystem_UI.Instance != null)
            {
                YardGridBuildingSystem_UI.Instance.OnSelectedChanged -= OnBuildingSelectionChanged;
                YardGridBuildingSystem_UI.Instance.OnObjectPlaced -= OnBuildingPlaced;
                YardGridBuildingSystem_UI.Instance.OnObjectDemolished -= OnBuildingDemolished;
            }
        }

        /// <summary>
        /// 打开建筑选择面板
        /// </summary>
        public void OpenBuildingSelectionPanel()
        {
            if (buildingSelectionPanel == null)
            {
                Debug.LogError("[YardBuildingUI] buildingSelectionPanel未设置");
                return;
            }

            buildingSelectionPanel.SetActive(true);
            PopulateBuildingButtons();

            Debug.Log("[YardBuildingUI] 打开建筑选择面板");
        }

        /// <summary>
        /// 关闭建筑选择面板
        /// </summary>
        public void CloseBuildingSelectionPanel()
        {
            if (buildingSelectionPanel != null)
            {
                buildingSelectionPanel.SetActive(false);
            }

            // 退出建造模式
            if (YardGridBuildingSystem_UI.Instance != null)
            {
                YardGridBuildingSystem_UI.Instance.ToggleBuildMode(false);
            }

            isDemolishMode = false;

            Debug.Log("[YardBuildingUI] 关闭建筑选择面板");
        }

        /// <summary>
        /// 填充建筑按钮（CSV驱动）
        /// </summary>
        private void PopulateBuildingButtons()
        {
            if (YardBuildingManager.Instance == null || !YardBuildingManager.Instance.IsConfigLoaded())
            {
                Debug.LogError("[YardBuildingUI] YardBuildingManager未初始化");
                return;
            }

            // 清除现有按钮
            foreach (var btn in spawnedButtons)
            {
                Destroy(btn);
            }
            spawnedButtons.Clear();

            // 🎯 获取建筑列表（支持分类过滤）
            List<YardBuildingConfig> buildings;
            if (string.IsNullOrEmpty(currentCategoryFilter))
            {
                buildings = YardBuildingManager.Instance.GetAllBuildings();
            }
            else
            {
                buildings = YardBuildingManager.Instance.GetBuildingsByCategory(currentCategoryFilter);
            }

            // 创建建筑按钮
            foreach (var building in buildings)
            {
                CreateBuildingButton(building);
            }

            Debug.Log($"[YardBuildingUI] 创建了 {buildings.Count} 个建筑按钮（分类: {(string.IsNullOrEmpty(currentCategoryFilter) ? "全部" : currentCategoryFilter)}）");
        }

        /// <summary>
        /// 设置分类过滤
        /// </summary>
        public void SetCategoryFilter(string category)
        {
            currentCategoryFilter = category;
            PopulateBuildingButtons();
        }

        /// <summary>
        /// 创建单个建筑按钮
        /// </summary>
        private void CreateBuildingButton(YardBuildingConfig building)
        {
            if (buildingButtonPrefab == null || buildingButtonContainer == null)
            {
                Debug.LogError("[YardBuildingUI] buildingButtonPrefab或buildingButtonContainer未设置");
                return;
            }

            GameObject buttonObj = Instantiate(buildingButtonPrefab, buildingButtonContainer);
            spawnedButtons.Add(buttonObj);

            // 设置图标
            Image icon = buttonObj.transform.Find("Icon")?.GetComponent<Image>();
            if (icon != null)
            {
                if (building.icon != null)
                {
                    icon.sprite = building.icon;
                }
                else if (YardBuildingManager.Instance != null)
                {
                    YardBuildingManager.Instance.LoadBuildingIcon(building, (sprite) =>
                    {
                        if (icon != null && sprite != null)
                        {
                            icon.sprite = sprite;
                        }
                    });
                }
            }

            // 设置名称
            TMP_Text nameText = buttonObj.transform.Find("NameText")?.GetComponent<TMP_Text>();
            if (nameText != null)
            {
                nameText.text = building.DisplayName;
            }

            // 设置价格
            TMP_Text priceText = buttonObj.transform.Find("PriceText")?.GetComponent<TMP_Text>();
            if (priceText != null)
            {
                priceText.text = building.BuildCost > 0 ? building.BuildCost.ToString() : "免费";
            }

            // 设置按钮点击事件
            Button btn = buttonObj.GetComponent<Button>();
            if (btn != null)
            {
                btn.onClick.AddListener(() => OnBuildingButtonClick(building));
            }
        }

        /// <summary>
        /// 建筑按钮点击
        /// </summary>
        private void OnBuildingButtonClick(YardBuildingConfig building)
        {
            // 检查玩家是否有足够金币
            if (building.BuildCost > 0)
            {
                if (DigManager.Instance.Player.Gold < building.BuildCost)
                {
                    Debug.Log($"[YardBuildingUI] 金币不足: 需要{building.BuildCost}, 拥有{DigManager.Instance.Player.Gold}");
                    // 可以显示提示UI
                    return;
                }
            }

            // 检查是否需要物品
            if (building.RequiredItemID > 0)
            {
                int ownedCount = ItemSystem.ItemManager.Instance.GetItemQuantity(building.RequiredItemID);
                if (ownedCount < building.RequiredItemCount)
                {
                    Debug.Log($"[YardBuildingUI] 物品不足: 需要{building.RequiredItemCount}, 拥有{ownedCount}");
                    return;
                }
            }

            // 选择建筑
            if (YardGridBuildingSystem_UI.Instance != null)
            {
                YardGridBuildingSystem_UI.Instance.SelectBuildingType(building);
                YardGridBuildingSystem_UI.Instance.ToggleBuildMode(true);
            }

            // 关闭面板（或保持打开，由设计决定）
            // CloseBuildingSelectionPanel();

            Debug.Log($"[YardBuildingUI] 选择建筑: {building.DisplayName}");
        }

        /// <summary>
        /// 旋转按钮点击
        /// </summary>
        private void OnRotateButtonClick()
        {
            if (YardGridBuildingSystem_UI.Instance != null)
            {
                YardGridBuildingSystem_UI.Instance.RotateBuilding();
            }
        }

        /// <summary>
        /// 拆除模式按钮点击
        /// </summary>
        private void OnDemolishModeButtonClick()
        {
            isDemolishMode = !isDemolishMode;

            if (isDemolishMode)
            {
                // 进入拆除模式
                if (YardGridBuildingSystem_UI.Instance != null)
                {
                    YardGridBuildingSystem_UI.Instance.DeselectBuildingType();
                }

                Debug.Log("[YardBuildingUI] 进入拆除模式");
                // 可以更新按钮文字/颜色
            }
            else
            {
                Debug.Log("[YardBuildingUI] 退出拆除模式");
            }
        }

        /// <summary>
        /// 建筑选择变化回调
        /// </summary>
        private void OnBuildingSelectionChanged(object sender, System.EventArgs e)
        {
            UpdateSelectedBuildingDisplay();
        }

        /// <summary>
        /// 建筑放置回调
        /// </summary>
        private void OnBuildingPlaced(object sender, System.EventArgs e)
        {
            var selectedBuilding = YardGridBuildingSystem_UI.Instance?.GetSelectedBuildingType();
            if (selectedBuilding == null) return;

            // 扣除金币
            if (selectedBuilding.BuildCost > 0)
            {
                DigManager.Instance.Player.Gold -= selectedBuilding.BuildCost;
            }

            // 扣除物品
            if (selectedBuilding.RequiredItemID > 0)
            {
                ItemSystem.ItemManager.Instance.RemoveItem(selectedBuilding.RequiredItemID, selectedBuilding.RequiredItemCount);
            }

            // 保存建筑数据
            SaveBuildings();

            Debug.Log($"[YardBuildingUI] 建筑放置完成: {selectedBuilding.DisplayName}");
        }

        /// <summary>
        /// 建筑拆除回调
        /// </summary>
        private void OnBuildingDemolished(object sender, System.EventArgs e)
        {
            // 保存建筑数据
            SaveBuildings();

            Debug.Log("[YardBuildingUI] 建筑拆除完成");
        }

        /// <summary>
        /// 更新选中建筑显示
        /// </summary>
        private void UpdateSelectedBuildingDisplay()
        {
            var selectedBuilding = YardGridBuildingSystem_UI.Instance?.GetSelectedBuildingType();

            if (selectedBuilding != null)
            {
                if (selectedBuildingNameText != null)
                {
                    selectedBuildingNameText.text = selectedBuilding.DisplayName;
                }

                if (buildCostText != null)
                {
                    buildCostText.text = selectedBuilding.BuildCost > 0 ? 
                        selectedBuilding.BuildCost.ToString() : "免费";
                }

                if (selectedBuildingIcon != null)
                {
                    if (selectedBuilding.icon != null)
                    {
                        selectedBuildingIcon.sprite = selectedBuilding.icon;
                        selectedBuildingIcon.gameObject.SetActive(true);
                    }
                    else if (YardBuildingManager.Instance != null)
                    {
                        YardBuildingManager.Instance.LoadBuildingIcon(selectedBuilding, (sprite) =>
                        {
                            if (selectedBuildingIcon != null && sprite != null)
                            {
                                selectedBuildingIcon.sprite = sprite;
                                selectedBuildingIcon.gameObject.SetActive(true);
                            }
                        });
                    }
                }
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

                if (selectedBuildingIcon != null)
                {
                    selectedBuildingIcon.gameObject.SetActive(false);
                }
            }
        }

        /// <summary>
        /// 保存建筑数据
        /// </summary>
        private void SaveBuildings()
        {
            if (YardBuildingSaveManager_UI.Instance != null)
            {
                YardBuildingSaveManager_UI.Instance.SaveBuildings();
            }
        }

        /// <summary>
        /// 加载建筑数据
        /// </summary>
        private void LoadPlayerBuildings()
        {
            if (YardBuildingSaveManager_UI.Instance != null)
            {
                YardBuildingSaveManager_UI.Instance.LoadBuildings();
            }
        }
    }
}

