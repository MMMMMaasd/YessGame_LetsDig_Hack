using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace YardSystem
{
    /// <summary>
    /// 院子建筑详情弹窗
    /// 显示建筑的详细信息，并提供升级、拆除、移动功能
    /// </summary>
    public class YardBuildingDetailPanel : MonoBehaviour
    {
        public static YardBuildingDetailPanel Instance { get; private set; }

        [Header("UI引用")]
        [SerializeField] private GameObject panelRoot;           // 弹窗根对象
        [SerializeField] private Image buildingIcon;             // 建筑图标
        [SerializeField] private TextMeshProUGUI buildingNameText;  // TMP版本（优先）
        [SerializeField] private Text buildingNameTextLegacy;    // Legacy版本（备用）
        [SerializeField] private TextMeshProUGUI buildingTypeText;  // 🆕 建筑类型
        [SerializeField] private Text buildingTypeTextLegacy;
        [SerializeField] private TextMeshProUGUI levelText;
        [SerializeField] private Text levelTextLegacy;
        [SerializeField] private TextMeshProUGUI attractionText;
        [SerializeField] private Text attractionTextLegacy;
        [SerializeField] private TextMeshProUGUI descriptionText;   // 🆕 建筑描述
        [SerializeField] private Text descriptionTextLegacy;
        [SerializeField] private TextMeshProUGUI effectText;        // 🆕 建筑效果
        [SerializeField] private Text effectTextLegacy;
        [SerializeField] private TextMeshProUGUI upgradeCostText;
        [SerializeField] private Text upgradeCostTextLegacy;

        [Header("按钮")]
        [SerializeField] private Button upgradeButton;           // 升级按钮
        [SerializeField] private Button demolishButton;          // 拆除按钮
        [SerializeField] private Button moveButton;              // 移动按钮
        [SerializeField] private Button closeButton;             // 关闭按钮

        [Header("升级按钮文本")]
        [SerializeField] private TextMeshProUGUI upgradeButtonText;
        [SerializeField] private Text upgradeButtonTextLegacy;

        private YardPlacedObject_Tilemap currentBuilding;        // 当前选中的建筑
        private YardBuildingData currentBuildingData;            // 当前建筑数据

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                Debug.Log("[YardBuildingDetailPanel] ✅ Instance已设置");
            }
            else
            {
                Debug.LogWarning("[YardBuildingDetailPanel] ⚠️ 已存在Instance，销毁重复对象");
                Destroy(gameObject);
                return;
            }

            // 绑定按钮事件
            if (upgradeButton != null)
                upgradeButton.onClick.AddListener(OnUpgradeClick);
            if (demolishButton != null)
                demolishButton.onClick.AddListener(OnDemolishClick);
            if (moveButton != null)
                moveButton.onClick.AddListener(OnMoveClick);
            if (closeButton != null)
                closeButton.onClick.AddListener(Hide);

            // 默认隐藏
            Hide();

            Debug.Log("[YardBuildingDetailPanel] ✅ 初始化完成");
        }

        private void OnEnable()
        {
            // 🎯 如果因为GameObject被禁用导致Awake未执行，OnEnable时补救
            if (Instance == null)
            {
                Instance = this;
                Debug.Log("[YardBuildingDetailPanel] ✅ OnEnable时设置Instance");
            }
        }

        /// <summary>
        /// 显示建筑详情
        /// </summary>
        public void ShowBuildingDetail(YardPlacedObject_Tilemap building)
        {
            Debug.Log($"╔════════════════════════════════════════╗");
            Debug.Log($"║  建筑详情面板 - 完整诊断开始           ║");
            Debug.Log($"╚════════════════════════════════════════╝");
            
            // 1. 检查YardBuildingManager
            Debug.Log($"[1] YardBuildingManager检查:");
            if (YardBuildingManager.Instance == null)
            {
                Debug.LogError($"  ❌ Instance为null");
                return;
            }
            Debug.Log($"  ✅ Instance存在");
            
            // 2. 检查building参数
            Debug.Log($"[2] PlacedObject检查:");
            if (building == null)
            {
                Debug.LogError($"  ❌ building为null");
                return;
            }
            Debug.Log($"  ✅ building存在");
            
            // 3. 获取config
            Debug.Log($"[3] 获取BuildingConfig:");
            YardBuildingConfig config = building.GetBuildingConfig();
            if (config == null)
            {
                Debug.LogError($"  ❌ config为null");
                return;
            }
            Debug.Log($"  ✅ config存在");
            
            // 4. 检查config字段
            Debug.Log($"[4] Config字段值:");
            Debug.Log($"  - ID: {config.ID}");
            Debug.Log($"  - DisplayName: {config.DisplayName}");
            Debug.Log($"  - MaxLevel: {config.MaxLevel} ← 关键");
            Debug.Log($"  - BaseAttraction: {config.BaseAttraction} ← 关键");
            Debug.Log($"  - RarityMultiplier: {config.RarityMultiplier}");
            Debug.Log($"  - BuildingType: {config.BuildingType}");
            
            // 5. 测试直接获取
            Debug.Log($"[5] 测试直接从Manager获取:");
            var testConfig = YardBuildingManager.Instance.GetBuildingByID(config.ID);
            if (testConfig != null)
            {
                Debug.Log($"  - 直接获取的MaxLevel: {testConfig.MaxLevel}");
                Debug.Log($"  - 直接获取的BaseAttraction: {testConfig.BaseAttraction}");
                
                if (testConfig.MaxLevel != config.MaxLevel)
                {
                    Debug.LogError($"  ❌ 数据不一致！Manager中={testConfig.MaxLevel}, PlacedObject中={config.MaxLevel}");
                }
                else
                {
                    Debug.Log($"  ✅ 数据一致");
                }
            }
            else
            {
                Debug.LogError($"  ❌ 无法从Manager获取ID={config.ID}的配置");
            }
            
            Debug.Log($"╔════════════════════════════════════════╗");
            Debug.Log($"║  诊断完成，继续正常流程                ║");
            Debug.Log($"╚════════════════════════════════════════╝");

            currentBuilding = building;
            Vector3Int gridPos = building.GetGridPosition();

            // 🎯 从PlayerData中找到这个建筑的数据
            if (DigManager.Instance != null && DigManager.Instance.Player != null)
            {
                var buildingDataList = DigManager.Instance.Player.YardBuildings;
                
                Debug.Log($"[YardBuildingDetailPanel] 查找建筑数据: BuildingID={config.ID}, Name={config.DisplayName}, GridPos=({gridPos.x},{gridPos.y})");
                Debug.Log($"[YardBuildingDetailPanel] PlayerData中共有 {buildingDataList.Count} 个建筑");
                
                currentBuildingData = buildingDataList.Find(b =>
                    b.BuildingID == config.ID &&
                    b.GridPosition.x == gridPos.x &&
                    b.GridPosition.y == gridPos.y
                );

                if (currentBuildingData == null)
                {
                    Debug.LogError($"[YardBuildingDetailPanel] ❌ 未在PlayerData中找到建筑数据！");
                    Debug.LogError($"  查找条件: BuildingID={config.ID}, GridPos=({gridPos.x},{gridPos.y})");
                    Debug.LogError($"  PlayerData中的建筑列表:");
                    foreach (var b in buildingDataList)
                    {
                        Debug.LogError($"    - BuildingID={b.BuildingID}, Level={b.Level}, GridPos=({b.GridPosition.x},{b.GridPosition.y})");
                    }
                    return;
                }
                
                Debug.Log($"[YardBuildingDetailPanel] ✅ 找到建筑数据: Level={currentBuildingData.Level}");
            }
            else
            {
                Debug.LogWarning("[YardBuildingDetailPanel] DigManager或Player未初始化");
                return;
            }

            // 更新UI
            UpdateUI(config);

            // 显示面板
            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
            }

            Debug.Log($"[YardBuildingDetailPanel] 📋 显示建筑详情: {config.DisplayName}, Lv.{currentBuildingData.Level}");
        }

        /// <summary>
        /// 更新UI显示
        /// </summary>
        private void UpdateUI(YardBuildingConfig config)
        {
            Debug.Log($"[YardBuildingDetailPanel] UpdateUI开始:");
            Debug.Log($"  BuildingID={config.ID}, DisplayName={config.DisplayName}");
            Debug.Log($"  BaseAttraction={config.BaseAttraction}, MaxLevel={config.MaxLevel}");
            Debug.Log($"  RarityMultiplier={config.RarityMultiplier}");
            Debug.Log($"  CurrentLevel={currentBuildingData.Level}");
            
            // 图标
            if (buildingIcon != null && config.icon != null)
            {
                buildingIcon.sprite = config.icon;
                buildingIcon.enabled = true;
            }

            // 建筑名称
            string buildingName = config.DisplayName;
            SetText(buildingNameText, buildingNameTextLegacy, buildingName);

            // 🆕 建筑类型（中文化显示）
            string buildingTypeStr = GetBuildingTypeDisplay(config);
            SetText(buildingTypeText, buildingTypeTextLegacy, buildingTypeStr);

            // 等级
            string levelStr = $"等级: {currentBuildingData.Level}/{config.MaxLevel}";
            SetText(levelText, levelTextLegacy, levelStr);
            Debug.Log($"  等级显示: {levelStr}");

            // 吸引力
            float currentAttraction = config.GetAttractionAtLevel(currentBuildingData.Level);
            string attractionStr = $"吸引力: {currentAttraction:F0}";
            SetText(attractionText, attractionTextLegacy, attractionStr);
            Debug.Log($"  吸引力显示: {attractionStr}");

            // 🆕 建筑描述
            string description = string.IsNullOrEmpty(config.Description) ? "这是一座精美的建筑" : config.Description;
            SetText(descriptionText, descriptionTextLegacy, description);

            // 🆕 建筑效果（动态生成）
            string effectStr = GetBuildingEffectDisplay(config, currentBuildingData.Level);
            SetText(effectText, effectTextLegacy, effectStr);

            // 升级按钮和费用
            bool canUpgrade = currentBuildingData.Level < config.MaxLevel;
            if (upgradeButton != null)
            {
                upgradeButton.interactable = canUpgrade;
            }

            if (canUpgrade)
            {
                long upgradeCost = config.GetUpgradeCost(currentBuildingData.Level);
                string costStr = $"升级费用: {upgradeCost}金";
                SetText(upgradeCostText, upgradeCostTextLegacy, costStr);

                // 检查是否买得起
                if (DigManager.Instance != null && DigManager.Instance.Player != null)
                {
                    bool canAfford = DigManager.Instance.Player.Gold >= upgradeCost;
                    if (upgradeButton != null)
                    {
                        upgradeButton.interactable = canAfford;
                    }

                    string buttonText = canAfford ? "升级" : "金币不足";
                    SetText(upgradeButtonText, upgradeButtonTextLegacy, buttonText);
                }
            }
            else
            {
                SetText(upgradeCostText, upgradeCostTextLegacy, "已满级");
                SetText(upgradeButtonText, upgradeButtonTextLegacy, "已满级");
            }
        }

        /// <summary>
        /// 升级按钮点击
        /// </summary>
        private void OnUpgradeClick()
        {
            if (currentBuildingData == null || currentBuilding == null)
            {
                Debug.LogWarning("[YardBuildingDetailPanel] 当前建筑数据为空");
                return;
            }

            YardBuildingConfig config = currentBuilding.GetBuildingConfig();

            // 检查是否已满级
            if (currentBuildingData.Level >= config.MaxLevel)
            {
                Debug.Log("[YardBuildingDetailPanel] 建筑已满级");
                return;
            }

            // 检查金币
            long upgradeCost = config.GetUpgradeCost(currentBuildingData.Level);
            if (DigManager.Instance.Player.Gold < upgradeCost)
            {
                Debug.Log("[YardBuildingDetailPanel] 金币不足，无法升级");
                // TODO: 显示提示UI
                return;
            }

            // 扣除金币
            DigManager.Instance.AddGold(-upgradeCost);

            // 🎯 升级（同时更新PlayerData和PlacedObject）
            currentBuildingData.Level++;
            currentBuilding.SetLevel(currentBuildingData.Level);  // 🆕 同步到PlacedObject

            // 🎯 保存到PlayerData（包含升级后的等级）
            if (YardBuildingSaveManager_Tilemap.Instance != null)
            {
                YardBuildingSaveManager_Tilemap.Instance.AutoSave();
            }

            Debug.Log($"[YardBuildingDetailPanel] ⬆️ 升级成功: {config.DisplayName} → Lv.{currentBuildingData.Level}，已保存到PlayerData");

            // 刷新UI
            UpdateUI(config);

            // 刷新吸引力显示
            if (YardVisitorUI.Instance != null)
            {
                YardVisitorUI.Instance.UpdateUI();
            }
        }

        /// <summary>
        /// 拆除按钮点击
        /// </summary>
        private void OnDemolishClick()
        {
            Debug.Log($"═══════════════════════════════════════");
            Debug.Log($"[YardBuildingDetailPanel] 🗑️ 拆除按钮被点击！");
            Debug.Log($"═══════════════════════════════════════");
            
            if (currentBuilding == null)
            {
                Debug.LogError("[YardBuildingDetailPanel] ❌ 当前建筑为空，无法拆除");
                return;
            }

            YardBuildingConfig config = currentBuilding.GetBuildingConfig();
            Vector3Int gridPos = currentBuilding.GetGridPosition();
            int level = currentBuilding.GetLevel();

            Debug.Log($"[YardBuildingDetailPanel] 准备拆除建筑:");
            Debug.Log($"  - 名称: {config.DisplayName}");
            Debug.Log($"  - 位置: Grid({gridPos.x}, {gridPos.y})");
            Debug.Log($"  - 等级: Lv.{level}");

            // 🎯 先保存building引用（因为Hide会清空currentBuilding）
            YardPlacedObject_Tilemap buildingToDemolish = currentBuilding;
            Debug.Log($"[YardBuildingDetailPanel] ► 步骤1: 保存building引用: {buildingToDemolish?.name ?? "null"}");

            // 🎯 拆除建筑（在Hide之前！）
            Debug.Log($"[YardBuildingDetailPanel] ► 步骤2: 调用YardGridBuildingSystem_Tilemap.DemolishBuilding");
            if (YardGridBuildingSystem_Tilemap.Instance != null && buildingToDemolish != null)
            {
                YardGridBuildingSystem_Tilemap.Instance.DemolishBuilding(buildingToDemolish);
                Debug.Log($"[YardBuildingDetailPanel] ✅ 建筑已从场景和PlayerData中移除");
            }
            else
            {
                if (YardGridBuildingSystem_Tilemap.Instance == null)
                    Debug.LogError($"[YardBuildingDetailPanel] ❌ YardGridBuildingSystem_Tilemap.Instance为null");
                if (buildingToDemolish == null)
                    Debug.LogError($"[YardBuildingDetailPanel] ❌ buildingToDemolish为null");
            }

            // 🎯 最后关闭弹窗
            Debug.Log($"[YardBuildingDetailPanel] ► 步骤3: 关闭详情面板");
            Hide();

            // 🎯 刷新吸引力显示
            Debug.Log($"[YardBuildingDetailPanel] ► 步骤4: 刷新UI");
            if (YardVisitorUI.Instance != null)
            {
                YardVisitorUI.Instance.UpdateUI();
                Debug.Log($"[YardBuildingDetailPanel] ✅ YardVisitorUI已刷新");
            }
            else
            {
                Debug.LogWarning($"[YardBuildingDetailPanel] ⚠️ YardVisitorUI.Instance为null，无法刷新");
            }

            Debug.Log($"═══════════════════════════════════════");
            Debug.Log($"[YardBuildingDetailPanel] ✅ 拆除流程完成");
            Debug.Log($"═══════════════════════════════════════");
        }

        /// <summary>
        /// 移动按钮点击
        /// </summary>
        private void OnMoveClick()
        {
            if (currentBuilding == null)
            {
                Debug.LogWarning("[YardBuildingDetailPanel] 当前建筑为空");
                return;
            }

            YardBuildingConfig config = currentBuilding.GetBuildingConfig();
            Vector3Int gridPos = currentBuilding.GetGridPosition();
            YardBuildingDir direction = currentBuilding.GetDirection();
            int currentLevel = currentBuilding.GetLevel();  // 🆕 保存当前等级
            Vector2Int originalPosition = new Vector2Int(gridPos.x, gridPos.y);  // 🆕 保存原位置

            Debug.Log($"[YardBuildingDetailPanel] 📦 移动建筑: {config.DisplayName} from ({gridPos.x}, {gridPos.y}), 朝向: {direction}, 等级: Lv.{currentLevel}");

            // 🎯 先拆除当前建筑（直接传入建筑对象）
            if (YardGridBuildingSystem_Tilemap.Instance != null)
            {
                YardGridBuildingSystem_Tilemap.Instance.DemolishBuilding(currentBuilding);
                Debug.Log($"[YardBuildingDetailPanel] ✅ 建筑已拆除，准备进入移动模式");
            }
            else
            {
                Debug.LogError("[YardBuildingDetailPanel] ❌ YardGridBuildingSystem_Tilemap.Instance为null");
            }

            // 🎯 进入移动模式（Ghost会自动跟随，传递原位置和朝向）
            if (YardGridBuildingSystem_Tilemap.Instance != null)
            {
                YardGridBuildingSystem_Tilemap.Instance.SelectBuildingTypeForMove(config, currentLevel, originalPosition, direction);  // 🆕 传递等级、原位置、原朝向
                YardGridBuildingSystem_Tilemap.Instance.ToggleBuildMode(true);
                Debug.Log($"[YardBuildingDetailPanel] ✅ 移动模式已激活，等级: Lv.{currentLevel}, 原位置已记录");
            }

            // 🎯 激活BuildModeButtonsPanel（如果存在）
            var yardUI = FindObjectOfType<YardBuildingUI_Complete>();
            if (yardUI != null)
            {
                // 通过反射或公共方法激活BuildModePanel
                var method = yardUI.GetType().GetMethod("EnterBuildMode", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (method != null)
                {
                    method.Invoke(yardUI, null);
                    Debug.Log($"[YardBuildingDetailPanel] ✅ BuildModeButtonsPanel已激活");
                }
            }

            // 关闭弹窗
            Hide();

            Debug.Log("[YardBuildingDetailPanel] ✅ 已进入移动模式，请重新放置建筑");
        }

        /// <summary>
        /// 隐藏面板
        /// </summary>
        public void Hide()
        {
            if (panelRoot != null)
            {
                panelRoot.SetActive(false);
            }

            currentBuilding = null;
            currentBuildingData = null;
        }

        /// <summary>
        /// 统一设置文本（优先TMP，备用Legacy）
        /// </summary>
        private void SetText(TextMeshProUGUI tmpText, Text legacyText, string text)
        {
            if (tmpText != null)
            {
                tmpText.text = text;
            }
            else if (legacyText != null)
            {
                legacyText.text = text;
            }
        }

        /// <summary>
        /// 🆕 获取建筑类型的中文显示
        /// </summary>
        private string GetBuildingTypeDisplay(YardBuildingConfig config)
        {
            // 优先显示Category（分类），如果为空则显示BuildingType
            if (!string.IsNullOrEmpty(config.Category))
            {
                return $"类型: {config.Category}";
            }

            // 根据BuildingType转换为中文
            string typeStr = config.BuildingType switch
            {
                "Decoration" => "装饰建筑",
                "Garden" => "园艺建筑",
                "Structure" => "结构建筑",
                "Functional" => "功能建筑",
                "Special" => "特殊建筑",
                _ => "普通建筑"
            };

            return $"类型: {typeStr}";
        }

        /// <summary>
        /// 🆕 获取建筑效果的详细描述
        /// </summary>
        private string GetBuildingEffectDisplay(YardBuildingConfig config, int currentLevel)
        {
            // 计算当前等级和下一等级的吸引力
            float currentAttraction = config.GetAttractionAtLevel(currentLevel);
            
            System.Text.StringBuilder effectDesc = new System.Text.StringBuilder();
            
            // 基础效果：吸引力
            effectDesc.AppendLine($"• 提供 {currentAttraction:F0} 点吸引力");
            
            // 下一等级提升
            if (currentLevel < config.MaxLevel)
            {
                float nextAttraction = config.GetAttractionAtLevel(currentLevel + 1);
                float increase = nextAttraction - currentAttraction;
                effectDesc.AppendLine($"• 升级后: +{increase:F0} 吸引力");
            }
            else
            {
                effectDesc.AppendLine($"• 已达到最高等级");
            }
            
            // 根据建筑类型添加特殊效果描述
            string typeEffect = config.BuildingType switch
            {
                "Decoration" => "• 与园艺建筑协同效果更佳",
                "Garden" => "• 与装饰建筑协同效果更佳",
                "Structure" => "• 与功能建筑协同效果更佳",
                "Functional" => "• 与结构建筑协同效果更佳",
                "Special" => "• 与所有建筑协同效果更佳",
                _ => "• 增加院子的整体魅力"
            };
            effectDesc.AppendLine(typeEffect);
            
            // 多样性加成提示
            if (DigManager.Instance != null && DigManager.Instance.Player != null)
            {
                var buildings = DigManager.Instance.Player.YardBuildings;
                var uniqueTypes = new System.Collections.Generic.HashSet<string>();
                foreach (var b in buildings)
                {
                    var cfg = YardBuildingManager.Instance?.GetBuildingByID(b.BuildingID);
                    if (cfg != null)
                    {
                        uniqueTypes.Add(cfg.BuildingType);
                    }
                }
                
                if (uniqueTypes.Count > 1)
                {
                    float diversityBonus = uniqueTypes.Count * 5f;
                    effectDesc.AppendLine($"• 多样性加成: +{diversityBonus:F0}%");
                }
            }
            
            return effectDesc.ToString().TrimEnd();
        }
    }
}

