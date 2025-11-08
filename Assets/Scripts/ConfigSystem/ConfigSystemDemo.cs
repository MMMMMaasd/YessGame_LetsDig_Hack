using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ConfigSystem;

namespace ConfigSystem
{
    /// <summary>
    /// 配置系统Demo界面 - 展示Excel驱动数据框架的所有功能
    /// </summary>
    public class ConfigSystemDemo : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject mainPanel;
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private TextMeshProUGUI playerInfoText;
        [SerializeField] private TextMeshProUGUI resourcesText;
        [SerializeField] private TextMeshProUGUI messageText;

        [Header("Resource Panel")]
        [SerializeField] private Transform resourcesParent;
        [SerializeField] private GameObject resourceItemPrefab;

        [Header("Building Panel")]
        [SerializeField] private Transform buildingsParent;
        [SerializeField] private GameObject buildingItemPrefab;
        [SerializeField] private Button buildMineButton;
        [SerializeField] private Button buildWoodFarmButton;
        [SerializeField] private Button collectAllButton;

        [Header("Equipment Panel")]
        [SerializeField] private Transform equipmentsParent;
        [SerializeField] private GameObject equipmentItemPrefab;
        [SerializeField] private Transform ownedEquipmentsParent;

        [Header("Dig Panel")]
        [SerializeField] private Button digCommonButton;
        [SerializeField] private Button digRareButton;
        [SerializeField] private Button digEpicButton;
        [SerializeField] private TextMeshProUGUI digResultText;

        [Header("Debug Panel")]
        [SerializeField] private Button addResourcesButton;
        [SerializeField] private Button resetDataButton;
        [SerializeField] private Button reloadConfigButton;

        private bool isInitialized = false;

        private void Start()
        {
            InitializeDemo();
        }

        private void InitializeDemo()
        {
            // 等待配置系统加载完成
            if (ConfigManager.Instance.IsLoaded && PlayerDataManager.Instance.PlayerData != null)
            {
                SetupUI();
                isInitialized = true;
                UpdateUI();
            }
            else
            {
                // 监听加载完成事件
                ConfigManager.Instance.OnConfigLoaded += OnConfigLoaded;
                PlayerDataManager.Instance.OnDataLoaded += OnConfigLoaded;
            }

            // 设置按钮事件
            SetupButtonEvents();
        }

        private void OnConfigLoaded()
        {
            if (!isInitialized && ConfigManager.Instance.IsLoaded && PlayerDataManager.Instance.PlayerData != null)
            {
                SetupUI();
                isInitialized = true;
                UpdateUI();
            }
        }

        private void SetupButtonEvents()
        {
            // 建筑按钮
            if (buildMineButton) buildMineButton.onClick.AddListener(() => BuildBuilding(1001));
            if (buildWoodFarmButton) buildWoodFarmButton.onClick.AddListener(() => BuildBuilding(2001));
            if (collectAllButton) collectAllButton.onClick.AddListener(CollectAllBuildings);

            // 挖掘按钮
            if (digCommonButton) digCommonButton.onClick.AddListener(() => PerformDig(1));
            if (digRareButton) digRareButton.onClick.AddListener(() => PerformDig(2));
            if (digEpicButton) digEpicButton.onClick.AddListener(() => PerformDig(3));

            // 调试按钮
            if (addResourcesButton) addResourcesButton.onClick.AddListener(AddTestResources);
            if (resetDataButton) resetDataButton.onClick.AddListener(ResetPlayerData);
            if (reloadConfigButton) reloadConfigButton.onClick.AddListener(ReloadConfig);

            // 监听游戏事件
            if (GameLogicManager.Instance != null)
            {
                GameLogicManager.Instance.OnGameMessage += ShowMessage;
                PlayerDataManager.Instance.OnResourceChanged += OnResourceChanged;
                PlayerDataManager.Instance.OnPlayerLevelUp += OnPlayerLevelUp;
            }
        }

        private void SetupUI()
        {
            CreateResourceItems();
            CreateBuildingItems();
            CreateEquipmentItems();
            UpdateStatus();
        }

        private void Update()
        {
            if (isInitialized && Time.frameCount % 30 == 0) // 每0.5秒更新一次
            {
                UpdateUI();
            }
        }

        private void UpdateUI()
        {
            UpdatePlayerInfo();
            UpdateResources();
            UpdateBuildings();
            UpdateEquipments();
        }

        // ================== UI 更新方法 ==================

        private void UpdateStatus()
        {
            if (statusText)
            {
                string status = $"配置系统状态: {(ConfigManager.Instance.IsLoaded ? "已加载" : "加载中...")}\n";
                status += $"配置版本: {ConfigManager.Instance.GetConfigVersion()}\n";
                status += $"导出时间: {ConfigManager.Instance.GetConfigExportTime()}";
                statusText.text = status;
            }
        }

        private void UpdatePlayerInfo()
        {
            if (playerInfoText)
            {
            int level = PlayerDataManager.Instance.GetPlayerLevel();
            int exp = PlayerDataManager.Instance.GetResourceAmount(7);
            int expToNext = PlayerDataManager.Instance.GetExpToNextLevel();
                
                var stats = GameLogicManager.Instance.CalculatePlayerStats();
                
                string info = $"玩家等级: {level}\n";
                info += $"经验值: {exp} (距下级: {expToNext})\n";
                info += $"攻击力: {stats.AttackPower}\n";
                info += $"防御力: {stats.DefensePower}\n";
                info += $"挖掘力: {stats.DigPowerBonus}\n";
                info += $"最大体力: {stats.MaxEnergy}";
                
                playerInfoText.text = info;
            }
        }

        private void UpdateResources()
        {
            if (resourcesText)
            {
                string resources = "资源状态:\n";
                foreach (var resourceConfig in ConfigManager.Instance.GetAllResourceConfigs())
                {
                    int amount = PlayerDataManager.Instance.GetResourceAmount(resourceConfig.ID);
                    resources += $"{resourceConfig.DisplayName}: {amount:N0}/{resourceConfig.MaxValue:N0}\n";
                }
                resourcesText.text = resources;
            }
        }

        private void UpdateBuildings()
        {
            // 更新建筑列表显示
            if (buildingsParent)
            {
                foreach (Transform child in buildingsParent)
                {
                    var buildingItem = child.GetComponent<BuildingItemUI>();
                    if (buildingItem != null)
                    {
                        buildingItem.UpdateDisplay();
                    }
                }
            }
        }

        private void UpdateEquipments()
        {
            // 更新装备列表显示
            if (ownedEquipmentsParent)
            {
                // 清空现有显示
                foreach (Transform child in ownedEquipmentsParent)
                {
                    if (child.gameObject.activeInHierarchy)
                        Destroy(child.gameObject);
                }

                // 显示拥有的装备（简化实现）
                var ownedIds = PlayerDataManager.Instance.PlayerData.OwnedEquipmentIds.Split(',');
                foreach (string idStr in ownedIds)
                {
                    if (int.TryParse(idStr, out int equipmentId))
                    {
                        var config = ConfigManager.Instance.GetEquipmentConfig(equipmentId);
                        if (config != null)
                        {
                            CreateOwnedEquipmentItem(config);
                        }
                    }
                }
            }
        }

        // ================== UI 创建方法 ==================

        private void CreateResourceItems()
        {
            if (resourcesParent && resourceItemPrefab)
            {
                foreach (var resourceConfig in ConfigManager.Instance.GetAllResourceConfigs())
                {
                    var item = Instantiate(resourceItemPrefab, resourcesParent);
                    var resourceItem = item.GetComponent<ResourceItemUI>();
                    if (resourceItem != null)
                    {
                        resourceItem.Setup(resourceConfig);
                    }
                }
            }
        }

        private void CreateBuildingItems()
        {
            if (buildingsParent && buildingItemPrefab)
            {
                // 显示玩家拥有的建筑（简化实现）
                for (int i = 1; i <= PlayerDataManager.Instance.PlayerData.BuildingCount; i++)
                {
                    var item = Instantiate(buildingItemPrefab, buildingsParent);
                    var buildingItem = item.GetComponent<BuildingItemUI>();
                    if (buildingItem != null)
                    {
                        buildingItem.Setup(i);
                    }
                }
            }
        }

        private void CreateEquipmentItems()
        {
            if (equipmentsParent && equipmentItemPrefab)
            {
                // 显示可购买的装备
                var availableEquipments = GameLogicManager.Instance.GetAvailableEquipments();
                foreach (var equipment in availableEquipments.Take(10)) // 只显示前10个
                {
                    var item = Instantiate(equipmentItemPrefab, equipmentsParent);
                    var equipmentItem = item.GetComponent<EquipmentItemUI>();
                    if (equipmentItem != null)
                    {
                        equipmentItem.Setup(equipment);
                    }
                }
            }
        }

        private void CreateOwnedEquipmentItem(EquipmentConfig config)
        {
            if (equipmentItemPrefab && ownedEquipmentsParent)
            {
                var item = Instantiate(equipmentItemPrefab, ownedEquipmentsParent);
                var equipmentItem = item.GetComponent<EquipmentItemUI>();
                if (equipmentItem != null)
                {
                    equipmentItem.SetupOwned(config);
                }
            }
        }

        // ================== 游戏操作方法 ==================

        private void BuildBuilding(int buildingConfigId)
        {
            var result = GameLogicManager.Instance.BuildBuilding(buildingConfigId);
            ShowMessage(result.Message);
            
            if (result.Success)
            {
                // 刷新建筑显示
                CreateBuildingItems();
            }
        }

        private void CollectAllBuildings()
        {
            GameLogicManager.Instance.AutoCollectAllBuildings();
            ShowMessage("收集完成！");
        }

        private void PerformDig(int landType)
        {
            var stats = GameLogicManager.Instance.CalculatePlayerStats();
            var result = GameLogicManager.Instance.PerformDig(landType, 
                                                             PlayerDataManager.Instance.GetPlayerLevel(), 
                                                             stats.DigPowerBonus);
            
            string resultText = result.Message + "\n";
            if (result.Success && result.DroppedItems.Count > 0)
            {
                resultText += "获得物品:\n";
                foreach (var (itemId, amount) in result.DroppedItems)
                {
                    if (itemId >= 10000) // 装备
                    {
                        var equipConfig = ConfigManager.Instance.GetEquipmentConfig(itemId);
                        resultText += $"- {equipConfig?.DisplayName ?? itemId.ToString()}\n";
                    }
                    else // 资源
                    {
                        var resourceConfig = ConfigManager.Instance.GetResourceConfig(itemId);
                        resultText += $"- {resourceConfig?.DisplayName ?? itemId.ToString()} x{amount}\n";
                    }
                }
                resultText += $"获得经验: {result.ExperienceGained}";
            }

            if (digResultText)
                digResultText.text = resultText;
            
            ShowMessage(result.Message);
        }

        private void PurchaseEquipment(int equipmentId)
        {
            var result = GameLogicManager.Instance.PurchaseEquipment(equipmentId);
            ShowMessage(result.Message);
            
            if (result.Success)
            {
                UpdateEquipments();
            }
        }

        // ================== 调试方法 ==================

        private void AddTestResources()
        {
            PlayerDataManager.Instance.AddResource(1, 10000); // 金币
            PlayerDataManager.Instance.AddResource(2, 100);   // 钻石
            PlayerDataManager.Instance.AddResource(4, 1000);  // 木材
            PlayerDataManager.Instance.AddResource(5, 500);   // 石头
            PlayerDataManager.Instance.AddResource(6, 100);   // 铁矿
            ShowMessage("添加测试资源完成！");
        }

        private void ResetPlayerData()
        {
            PlayerDataManager.Instance.ResetPlayerData();
            ShowMessage("玩家数据已重置！");
            
            // 重新初始化UI
            isInitialized = false;
            InitializeDemo();
        }

        private void ReloadConfig()
        {
            ConfigManager.Instance.ReloadConfigs();
            ShowMessage("配置已重新加载！");
        }

        // ================== 事件处理 ==================

        private void OnResourceChanged(int resourceId, int newAmount)
        {
            // 资源变化时自动更新UI
        }

        private void OnPlayerLevelUp(int newLevel)
        {
            ShowMessage($"恭喜！升级到 {newLevel} 级！");
        }

        private void ShowMessage(string message)
        {
            if (messageText)
            {
                messageText.text = $"[{DateTime.Now:HH:mm:ss}] {message}";
            }
            Debug.Log($"[ConfigSystemDemo] {message}");
        }

        // ================== UI 组件类 ==================

        [System.Serializable]
        public class ResourceItemUI : MonoBehaviour
        {
            [SerializeField] private TextMeshProUGUI nameText;
            [SerializeField] private TextMeshProUGUI amountText;
            [SerializeField] private Slider progressBar;
            
            private ResourceConfig config;
            
            public void Setup(ResourceConfig resourceConfig)
            {
                config = resourceConfig;
                if (nameText) nameText.text = config.DisplayName;
                UpdateDisplay();
            }
            
            public void UpdateDisplay()
            {
                if (config == null) return;
                
                int amount = PlayerDataManager.Instance.GetResourceAmount(config.ID);
                if (amountText) amountText.text = $"{amount:N0}/{config.MaxValue:N0}";
                if (progressBar) progressBar.value = (float)amount / config.MaxValue;
            }
        }

        [System.Serializable]
        public class BuildingItemUI : MonoBehaviour
        {
            [SerializeField] private TextMeshProUGUI nameText;
            [SerializeField] private TextMeshProUGUI levelText;
            [SerializeField] private TextMeshProUGUI productionText;
            [SerializeField] private Button upgradeButton;
            [SerializeField] private Button collectButton;
            
            private int buildingId;
            private BuildingConfig config;
            
            public void Setup(int id)
            {
                buildingId = id;
                config = ConfigManager.Instance.GetBuildingConfig(1001); // 默认金矿配置
                
                if (nameText) nameText.text = config?.DisplayName ?? "建筑";
                if (levelText) levelText.text = $"Lv.1";
                
                if (upgradeButton)
                {
                    upgradeButton.onClick.AddListener(UpgradeBuilding);
                }
                
                if (collectButton)
                {
                    collectButton.onClick.AddListener(CollectBuilding);
                }
                
                UpdateDisplay();
            }
            
            public void UpdateDisplay()
            {
                if (productionText)
                    productionText.text = "可收集: 10";
            }
            
            private void UpgradeBuilding()
            {
                GameLogicManager.Instance.UpgradeBuilding(buildingId);
            }
            
            private void CollectBuilding()
            {
                GameLogicManager.Instance.CollectBuilding(buildingId);
            }
        }

        [System.Serializable]
        public class EquipmentItemUI : MonoBehaviour
        {
            [SerializeField] private TextMeshProUGUI nameText;
            [SerializeField] private TextMeshProUGUI priceText;
            [SerializeField] private TextMeshProUGUI statsText;
            [SerializeField] private Button purchaseButton;
            [SerializeField] private Button equipButton;
            
            private EquipmentConfig config;
            private bool isOwned = false;
            
            public void Setup(EquipmentConfig equipmentConfig)
            {
                config = equipmentConfig;
                isOwned = false;
                UpdateDisplay();
                
                if (purchaseButton)
                {
                    purchaseButton.onClick.AddListener(PurchaseEquipment);
                    purchaseButton.gameObject.SetActive(true);
                }
                
                if (equipButton)
                {
                    equipButton.gameObject.SetActive(false);
                }
            }
            
            public void SetupOwned(EquipmentConfig equipmentConfig)
            {
                config = equipmentConfig;
                isOwned = true;
                UpdateDisplay();
                
                if (purchaseButton)
                {
                    purchaseButton.gameObject.SetActive(false);
                }
                
                if (equipButton)
                {
                    equipButton.onClick.AddListener(EquipItem);
                    equipButton.gameObject.SetActive(true);
                }
            }
            
            private void UpdateDisplay()
            {
                if (config == null) return;
                
                if (nameText) nameText.text = $"{config.DisplayName} ({config.Rarity})";
                
                if (priceText && !isOwned)
                {
                    string price = "";
                    if (config.PriceGold > 0) price += $"{config.PriceGold} 金币 ";
                    if (config.PriceDiamond > 0) price += $"{config.PriceDiamond} 钻石";
                    priceText.text = price;
                }
                else if (priceText)
                {
                    priceText.text = "已拥有";
                }
                
                if (statsText)
                {
                    string stats = "";
                    if (config.AttackPower > 0) stats += $"攻击+{config.AttackPower} ";
                    if (config.DefensePower > 0) stats += $"防御+{config.DefensePower} ";
                    if (!string.IsNullOrEmpty(config.SpecialEffect)) stats += $"{config.SpecialEffect}";
                    statsText.text = stats;
                }
            }
            
            private void PurchaseEquipment()
            {
                var demo = FindObjectOfType<ConfigSystemDemo>();
                if (demo != null)
                {
                    demo.PurchaseEquipment(config.ID);
                }
            }
            
            private void EquipItem()
            {
                PlayerDataManager.Instance.EquipItem(config.ID);
            }
        }
    }
}
