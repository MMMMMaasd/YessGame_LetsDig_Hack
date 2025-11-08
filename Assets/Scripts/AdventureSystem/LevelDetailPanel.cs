using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ConfigSystem;
using ItemSystem;

namespace AdventureSystem
{
    /// <summary>
    /// 关卡详情弹出面板
    /// </summary>
    public class LevelDetailPanel : MonoBehaviour
    {
        [Header("UI组件")]
        [SerializeField] private GameObject panelRoot;              // 面板根对象
        [SerializeField] private Button closeButton;               // 关闭按钮
        [SerializeField] private Button startBattleButton;         // 行商按钮（开始战斗）
        
        [Header("关卡信息显示")]
        [SerializeField] private TextMeshProUGUI levelNameText;     // 关卡名称
        [SerializeField] private Image enemyIllustrationImage;      // 敌人插画
        [SerializeField] private TextMeshProUGUI enemyNameText;     // 敌人名称
        [SerializeField] private TextMeshProUGUI enemyDescText;     // 敌人描述
        [SerializeField] private TextMeshProUGUI enemyNetWorthText; // 敌人身价
        
        [Header("🎯 玩家信息显示")]
        [SerializeField] private TextMeshProUGUI playerNetWorthText; // 玩家身价
        
        [Header("携带宝物显示")]
        [SerializeField] private Transform treasureContainer;       // 宝物容器（VerticalLayoutGroup）
        [SerializeField] private GameObject treasureItemPrefab;     // 宝物条目预制体（图片+名字+等级）
        
        [Header("关卡奖励显示")]
        [SerializeField] private Transform rewardContainer;         // 奖励容器（GridLayoutGroup）
        [SerializeField] private GameObject itemSlotPrefab;         // ItemSlot预制体（和背包界面使用相同的预制体）
        
        [Header("战斗面板")]
        [SerializeField] private BattlePanel battlePanel;          // 斗宝战斗面板
        
        [Header("物品详情弹窗")]
        [SerializeField] private GameObject itemDetailPopupPrefab; // 物品详情弹窗预制体
        
        private Level currentLevel;
        private System.Action<Level> onStartBattle;
        private System.Action onRefreshAdventure; // 🔧 新增：刷新冒险界面回调
        
        void Awake()
        {
            // 绑定按钮事件
            if (closeButton != null)
                closeButton.onClick.AddListener(ClosePanel);
                
            if (startBattleButton != null)
                startBattleButton.onClick.AddListener(OnStartBattleClick);
        }
        
        void Update()
        {
            // 🎯 实时更新玩家身价显示
            UpdatePlayerNetWorth();
        }
        
        /// <summary>
        /// 🎯 更新玩家身价显示
        /// </summary>
        private void UpdatePlayerNetWorth()
        {
            if (playerNetWorthText != null && DigManager.Instance != null && DigManager.Instance.Player != null)
            {
                playerNetWorthText.text = $"{NetWorthFormatter.FormatNetWorthWithPrefix(DigManager.Instance.Player.NetWorth)}";
            }
        }
        
        /// <summary>
        /// 显示关卡详情（外部调用）
        /// </summary>
        public void ShowLevelDetail(Level level, System.Action<Level> onStartBattleCallback = null, System.Action onRefreshCallback = null)
        {
            if (level == null)
            {
                Debug.LogError("[LevelDetailPanel] 传入的关卡数据为空");
                return;
            }
            
            currentLevel = level;
            onStartBattle = onStartBattleCallback;
            onRefreshAdventure = onRefreshCallback;
            
            // 显示面板
            if (panelRoot != null)
                panelRoot.SetActive(true);
            
            // 设置关卡信息
            SetupLevelInfo();
            
            // 设置敌人信息
            SetupEnemyInfo();
            
            // 设置携带宝物
            SetupCarriedTreasures();
            
            // 设置关卡奖励
            SetupRewards();
            
            Debug.Log($"[LevelDetailPanel] 显示关卡详情: {level.ChapterName}{level.LevelNumber}");
        }
        
        /// <summary>
        /// 关闭面板
        /// </summary>
        public void ClosePanel()
        {
            if (panelRoot != null)
                panelRoot.SetActive(false);
                
            Debug.Log("[LevelDetailPanel] 关闭关卡详情面板");
        }
        
        /// <summary>
        /// 设置关卡基本信息
        /// </summary>
        void SetupLevelInfo()
        {
            if (levelNameText != null)
            {
                levelNameText.text = $"{currentLevel.ChapterName}{currentLevel.LevelNumber}";
            }
        }
        
        /// <summary>
        /// 设置敌人信息
        /// </summary>
        void SetupEnemyInfo()
        {
            // 敌人名称
            if (enemyNameText != null)
            {
                enemyNameText.text = currentLevel.EnemyName;
            }
            
            // 敌人描述
            if (enemyDescText != null)
            {
                enemyDescText.text = currentLevel.EnemyDescription;
            }
            
            // 敌人身价
            if (enemyNetWorthText != null)
            {
                enemyNetWorthText.text = $"身价: {NetWorthFormatter.FormatNetWorth(currentLevel.EnemyNetWorth)}";
            }
            
            // 敌人插画（通过Addressables加载）
            if (enemyIllustrationImage != null && !string.IsNullOrEmpty(currentLevel.EnemyIllustrationPath))
            {
                currentLevel.LoadEnemyIllustration((sprite) =>
                {
                    if (sprite != null && enemyIllustrationImage != null)
                    {
                        enemyIllustrationImage.sprite = sprite;
                    }
                });
            }
        }
        
        /// <summary>
        /// 设置携带宝物显示（垂直列表）
        /// </summary>
        void SetupCarriedTreasures()
        {
            if (treasureContainer == null || treasureItemPrefab == null)
            {
                Debug.LogWarning("[LevelDetailPanel] 宝物容器或预制体未设置");
                return;
            }
            
            // 清空现有宝物条目
            ClearContainer(treasureContainer);
            
            // 获取携带宝物配置
            var treasureConfigs = currentLevel.GetCarriedTreasureConfigs();
            
            for (int i = 0; i < treasureConfigs.Count && i < currentLevel.CarriedTreasureLevels.Count; i++)
            {
                var treasureConfig = treasureConfigs[i];
                int treasureLevel = currentLevel.CarriedTreasureLevels[i];
                
                // 创建宝物条目
                GameObject itemObj = Instantiate(treasureItemPrefab, treasureContainer);
                
                // 设置宝物信息
                SetupTreasureItem(itemObj, treasureConfig, treasureLevel);
            }
        }
        
        /// <summary>
        /// 设置宝物条目信息
        /// </summary>
        void SetupTreasureItem(GameObject itemObj, ConfigSystem.TreasureConfig treasureConfig, int treasureLevel)
        {
            // 查找子组件
            var treasureIcon = itemObj.transform.Find("TreasureIcon")?.GetComponent<Image>();
            var treasureName = itemObj.transform.Find("TreasureName")?.GetComponent<TextMeshProUGUI>();
            var treasureLevelText = itemObj.transform.Find("TreasureLevel")?.GetComponent<TextMeshProUGUI>();
            
            // 🔧 新增：查找背景Image组件并设置稀有度颜色
            var backgroundImage = itemObj.GetComponent<Image>();
            if (backgroundImage != null && GameConfigManager.Instance != null)
            {
                // 将字符串稀有度转换为枚举
                if (System.Enum.TryParse<TreasureRarity>(treasureConfig.Rarity, true, out var rarityEnum))
                {
                    Color rarityColor = GameConfigManager.Instance.GetRarityColor(rarityEnum);
                    backgroundImage.color = rarityColor;
                    Debug.Log($"[LevelDetailPanel] 设置宝物背景颜色: {treasureConfig.DisplayName} ({treasureConfig.Rarity}) -> {rarityColor}");
                }
                else
                {
                    Debug.LogWarning($"[LevelDetailPanel] 无法解析宝物稀有度: {treasureConfig.DisplayName} -> {treasureConfig.Rarity}");
                    backgroundImage.color = Color.white; // 默认白色
                }
            }
            
            // 设置宝物图标
            if (treasureIcon != null)
            {
                LoadTreasureSprite(treasureConfig.DisplayName, (sprite) =>
                {
                    if (sprite != null && treasureIcon != null)
                    {
                        treasureIcon.sprite = sprite;
                    }
                });
            }
            
            // 设置宝物名称
            if (treasureName != null)
            {
                treasureName.text = treasureConfig.DisplayName;
            }
            
            // 设置宝物等级
            if (treasureLevelText != null)
            {
                treasureLevelText.text = $"Lv.{treasureLevel}";
            }
        }
        
        /// <summary>
        /// 设置关卡奖励显示（使用ItemSlot预制体）
        /// </summary>
        void SetupRewards()
        {
            if (rewardContainer == null || itemSlotPrefab == null)
            {
                Debug.LogWarning("[LevelDetailPanel] 奖励容器或ItemSlot预制体未设置");
                return;
            }
            
            // 清空现有奖励
            ClearContainer(rewardContainer);
            
            // 获取奖励信息列表
            var rewardInfos = currentLevel.GetRewardInfos();
            
            foreach (var rewardInfo in rewardInfos)
            {
                CreateRewardItemSlot(rewardInfo.rewardName, rewardInfo.iconPath, rewardInfo.range);
            }
            
            Debug.Log($"[LevelDetailPanel] 创建了 {rewardInfos.Count} 个奖励ItemSlot");
        }
        
        /// <summary>
        /// 创建奖励ItemSlot（参考UniversalRewardPopup的SetupItemSlot方法）
        /// </summary>
        void CreateRewardItemSlot(string rewardName, string iconPath, string range)
        {
            GameObject slot = Instantiate(itemSlotPrefab, rewardContainer);
            slot.name = $"RewardSlot_{rewardName}";
            
            // 获取物品配置
            var itemConfig = ConfigSystem.ConfigManager.Instance.GetItemConfigByName(rewardName);
            string displayName = itemConfig != null ? itemConfig.DisplayName : rewardName;
            string rarityString = itemConfig != null ? itemConfig.Rarity : "Common";
            
            // 1. 设置物品图标（路径：RarityBG/IconArea/Icon）
            var iconImage = slot.transform.Find("RarityBG/IconArea/Icon")?.GetComponent<Image>();
            if (iconImage != null && !string.IsNullOrEmpty(iconPath))
            {
                LoadItemSprite(iconPath, (sprite) =>
                {
                    if (sprite != null && iconImage != null)
                    {
                        iconImage.sprite = sprite;
                    }
                });
            }

            // 2. 设置物品名称（路径：Name）
            var nameText = slot.transform.Find("Name")?.GetComponent<TextMeshProUGUI>();
            if (nameText != null)
            {
                nameText.text = displayName;
            }

            // 3. 设置物品数量/区间（路径：RarityBG/TagPos/tag/Quantity）
            var quantityText = slot.transform.Find("RarityBG/TagPos/tag/Quantity")?.GetComponent<TextMeshProUGUI>();
            if (quantityText != null)
            {
                quantityText.text = range; // 显示数量区间，如"1~3"
            }

            // 4. 设置稀有度背景（路径：RarityBG）
            var rarityBg = slot.transform.Find("RarityBG")?.GetComponent<Image>();
            if (rarityBg != null)
            {
                rarityBg.color = GetRewardRarityColor(rewardName, rarityString);
            }
            
            // 5. 根据稀有度设置特效（路径：Glow_Effect）
            var glow_effect = slot.transform.Find("Glow_Effect")?.GetComponent<ParticleSystem>();
            if (glow_effect != null)
            {
                if (System.Enum.TryParse<ItemSystem.ItemRarity>(rarityString, true, out var rarity))
                {
                    if (rarity == ItemSystem.ItemRarity.Mythic || rarity == ItemSystem.ItemRarity.Legendary)
                    {
                        glow_effect.gameObject.SetActive(true);
                        glow_effect.Play();
                    }
                    else
                    {
                        glow_effect.gameObject.SetActive(false);
                    }
                }
            }
            
            // 6. 添加点击事件
            var button = slot.GetComponent<Button>();
            if (button == null)
            {
                button = slot.AddComponent<Button>();
            }
            button.onClick.AddListener(() => OnRewardIconClick(rewardName, range, slot.GetComponent<RectTransform>()));
            
            Debug.Log($"[LevelDetailPanel] 创建奖励ItemSlot: {displayName} ({range})");
        }
        
        /// <summary>
        /// 获取奖励稀有度颜色（参考UniversalRewardPopup）
        /// </summary>
        Color GetRewardRarityColor(string rewardName, string rarityString)
        {
            // 特殊处理金币和元宝
            if (rewardName == "金币")
            {
                return Color.white;
            }
            
            if (rewardName == "元宝")
            {
                return new Color(1f, 0.8f, 0f, 1f);
            }

            // 解析稀有度
            if (System.Enum.TryParse<ItemSystem.ItemRarity>(rarityString, true, out var rarity))
            {
                // 使用GameConfigManager获取颜色
                if (GameConfigManager.Instance != null)
                {
                    return GameConfigManager.Instance.GetItemRarityColor(rarity);
                }
            }
            
            return Color.white;
        }
        
        /// <summary>
        /// 开始战斗按钮点击事件
        /// </summary>
        void OnStartBattleClick()
        {
            Debug.Log($"[LevelDetailPanel] 开始挑战关卡: {currentLevel.ChapterName}{currentLevel.LevelNumber}");
            
            if (battlePanel != null)
            {
                // 显示战斗面板
                battlePanel.ShowBattlePanel(currentLevel, OnBattleComplete);
            }
            else
            {
                Debug.LogError("[LevelDetailPanel] 战斗面板未设置");
                
                // Fallback: 调用原来的回调函数
                onStartBattle?.Invoke(currentLevel);
                ClosePanel();
            }
        }
        
        /// <summary>
        /// 战斗完成回调
        /// </summary>
        void OnBattleComplete(bool playerWon)
        {
            Debug.Log($"[LevelDetailPanel] 战斗完成 - 玩家胜利: {playerWon}");
            
            if (playerWon)
            {
                Debug.Log("[LevelDetailPanel] 玩家胜利，自动加载下一关");
                
                // 刷新冒险界面的关卡解锁状态和玩家头像位置
                onRefreshAdventure?.Invoke();
                
                // 加载下一关
                LoadNextLevel();
            }
            else
            {
                // 失败：保持详情面板打开，显示当前关卡，玩家可以重新挑战
                Debug.Log("[LevelDetailPanel] 挑战失败，保持当前关卡的详情面板打开");
                // 不需要做任何事，面板已经显示当前关卡信息
            }
        }
        
        /// <summary>
        /// 加载下一关
        /// </summary>
        void LoadNextLevel()
        {
            // 从AdventureManager获取当前进度的关卡（已经是下一关了，因为进度已经更新）
            var nextLevel = AdventureManager.Instance.GetCurrentLevel();
            
            if (nextLevel == null)
            {
                Debug.LogWarning("[LevelDetailPanel] 没有下一关了，可能已经通关全部关卡");
                ClosePanel();
                return;
            }
            
            Debug.Log($"[LevelDetailPanel] 加载下一关: {nextLevel.ChapterName}{nextLevel.LevelNumber} - {nextLevel.EnemyName}");
            
            // 更新当前关卡
            currentLevel = nextLevel;
            
            // 刷新详情面板内容
            SetupLevelInfo();
            SetupEnemyInfo();
            SetupCarriedTreasures();
            SetupRewards();
            
            // 保持面板打开，玩家可以继续挑战
        }
        
        /// <summary>
        /// 清空容器中的子对象
        /// </summary>
        void ClearContainer(Transform container)
        {
            if (container == null) return;
            
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(container.GetChild(i).gameObject);
            }
        }
        
        /// <summary>
        /// 加载宝物精灵
        /// </summary>
        void LoadTreasureSprite(string treasureName, System.Action<Sprite> onComplete)
        {
            if (string.IsNullOrEmpty(treasureName))
            {
                onComplete?.Invoke(null);
                return;
            }
            
            // 使用宝物名称作为Addressable Key
            UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(treasureName).Completed += (handle) =>
            {
                if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                {
                    onComplete?.Invoke(handle.Result);
                }
                else
                {
                    Debug.LogWarning($"[LevelDetailPanel] 无法加载宝物图片: {treasureName}");
                    onComplete?.Invoke(null);
                }
            };
        }
        
        /// <summary>
        /// 加载物品精灵
        /// </summary>
        void LoadItemSprite(string iconPath, System.Action<Sprite> onComplete)
        {
            if (string.IsNullOrEmpty(iconPath))
            {
                onComplete?.Invoke(null);
                return;
            }
            
            // 使用图标路径作为Addressable Key
            UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(iconPath).Completed += (handle) =>
            {
                if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                {
                    onComplete?.Invoke(handle.Result);
                }
                else
                {
                    Debug.LogWarning($"[LevelDetailPanel] 无法加载物品图片: {iconPath}");
                    onComplete?.Invoke(null);
                }
            };
        }
        
        /// <summary>
        /// 设置奖励背景颜色
        /// </summary>
        void SetRewardBackgroundColor(Image backgroundImage, string rewardName)
        {
            if (backgroundImage == null || GameConfigManager.Instance == null) return;
            
            // 特殊处理金币和元宝
            if (rewardName == "金币")
            {
                backgroundImage.color = Color.yellow; // 金币用黄色
                return;
            }
            
            if (rewardName == "元宝")
            {
                backgroundImage.color = new Color(1f, 0.8f, 0f, 1f); // 元宝用金黄色
                return;
            }
            
            // 从ItemConfig获取物品稀有度
            var itemConfig = ConfigSystem.ConfigManager.Instance.GetItemConfigByName(rewardName);
            if (itemConfig != null)
            {
                // 解析稀有度字符串到枚举
                if (System.Enum.TryParse<ItemSystem.ItemRarity>(itemConfig.Rarity, true, out var rarity))
                {
                    Color rarityColor = GameConfigManager.Instance.GetItemRarityColor(rarity);
                    backgroundImage.color = rarityColor;
                    Debug.Log($"[LevelDetailPanel] 设置奖励背景颜色: {rewardName} ({itemConfig.Rarity}) -> {rarityColor}");
                }
                else
                {
                    Debug.LogWarning($"[LevelDetailPanel] 无法解析物品稀有度: {rewardName} -> {itemConfig.Rarity}");
                    backgroundImage.color = Color.white; // 默认白色
                }
            }
            else
            {
                Debug.LogWarning($"[LevelDetailPanel] 未找到物品配置: {rewardName}");
                backgroundImage.color = Color.white; // 默认白色
            }
        }
        
        /// <summary>
        /// 奖励图标点击事件
        /// </summary>
        void OnRewardIconClick(string rewardName, string range, RectTransform clickedIconRect)
        {
            Debug.Log($"[LevelDetailPanel] 点击奖励图标: {rewardName} ({range})");
            
            // 动态实例化物品详情弹窗（和官爵界面相同的逻辑）
            if (itemDetailPopupPrefab != null)
            {
                // 找到当前界面的Canvas
                Canvas currentCanvas = GetComponentInParent<Canvas>();
                if (currentCanvas == null)
                {
                    Debug.LogError("[LevelDetailPanel] 无法找到父Canvas");
                    return;
                }
                
                // 在Canvas下创建弹窗
                GameObject popupObj = Instantiate(itemDetailPopupPrefab, currentCanvas.transform);
                var itemDetailPopup = popupObj.GetComponent<UI.UniversalItemDetailPopup>();
                
                if (itemDetailPopup != null)
                {
                    // 创建物品数据并显示
                    var itemData = itemDetailPopup.CreateItemDetailData(rewardName);
                    if (itemData != null)
                    {
                        Debug.Log($"[LevelDetailPanel] 显示物品详情: {rewardName}");
                        // 在点击的图标旁边显示弹窗（和官爵界面相同的逻辑）
                        itemDetailPopup.ShowItemDetailAtPosition(itemData, clickedIconRect.anchoredPosition, true);
                    }
                    else
                    {
                        Debug.LogWarning($"[LevelDetailPanel] 无法创建物品数据: {rewardName}");
                        Destroy(popupObj);
                    }
                }
                else
                {
                    Debug.LogError("[LevelDetailPanel] 弹窗预制体上没有UniversalItemDetailPopup组件");
                    Destroy(popupObj);
                }
            }
            else
            {
                Debug.LogError("[LevelDetailPanel] itemDetailPopupPrefab未设置，请在Inspector中拖拽UniversalItemDetailPopup预制体");
            }
        }
    }
}
