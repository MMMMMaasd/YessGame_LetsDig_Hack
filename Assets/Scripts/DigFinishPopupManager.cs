using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using ItemSystem;

/// <summary>
/// 宝物升级信息，用于动画显示
/// </summary>
[System.Serializable]
public class TreasureUpgradeInfo
{
    public string treasureName;
    public int oldLevel;
    public int newLevel;
    public int oldExp;
    public int newExp;
    public int expGained;
    public bool hasLevelUp;
}

// 宝物等级信息结构
[System.Serializable]
public struct TreasureLevelInfo
{
    public bool isFirstTime;
    public int oldLevel;
    public int newLevel;
    public string treasureName;
}

// 合并后的宝物信息结构
[System.Serializable]
public struct MergedTreasureInfo
{
    public TreasureInstance treasure;
    public int totalCount;
    public int oldLevel;
    public int newLevel;
    public int expGained;
    public bool hasLevelUp;
}

public class DigFinishPopupManager : MonoBehaviour
{
    [Header("UI References")]
    public Button nextLandButton; // 再挖一块按钮
    public Button closeButton; // 关闭按钮
    public Transform treasureContent; // TreasureObtainPanel下的Content
    public GameObject treasureObtainItemPrefab; // TreasureObtainSingleItem prefab
    
    [Header("观看广告弹窗")]
    public GameObject watchAdPopup;               // 🆕 观看广告弹窗
    public TMP_Text adPopupLandNameText;          // 🆕 弹窗中的地块名称
    public Button watchAdButton;                  // 🆕 观看广告按钮
    public Button exitToLandSelectButton;         // 🆕 退出回到地块选择按钮
    
    // 存储需要更新UI的宝物信息
    private List<(GameObject showLevelExp, string treasureName)> pendingUIUpdates = new List<(GameObject, string)>();
    
    // 存储合并后的宝物信息，用于动画
    private List<MergedTreasureInfo> mergedTreasureInfos = new List<MergedTreasureInfo>();
    
    // 本次挖掘的宝物列表
    private List<TreasureInstance> dugTreasuresInThisSession;
    
    // 本次挖掘的物品列表
    private List<ItemSystem.ItemReward> dugItemsInThisSession;

    void Awake()
    {
        // 自动获取UI引用
        if (nextLandButton == null)
            nextLandButton = transform.Find("NextLandButton")?.GetComponent<Button>();
        if (closeButton == null)
            closeButton = transform.Find("CloseButton")?.GetComponent<Button>();
        if (treasureContent == null)
        {
            Transform treasurePanel = transform.Find("TreasureObtainPanel");
            if (treasurePanel != null)
            {
                Transform viewport = treasurePanel.Find("Viewport");
                if (viewport != null)
                    treasureContent = viewport.Find("Content");
            }
        }
        
        // 加载TreasureObtainSingleItem prefab
        if (treasureObtainItemPrefab == null)
            treasureObtainItemPrefab = Resources.Load<GameObject>("Prefabs/TreasureObtainSingleItem");
    }

    void Start()
    {
        // 设置按钮事件
        if (nextLandButton != null)
            nextLandButton.onClick.AddListener(OnNextLandClick);
        if (closeButton != null)
            closeButton.onClick.AddListener(OnCloseClick);
            
        // 🆕 设置观看广告弹窗按钮事件
        if (watchAdButton != null)
            watchAdButton.onClick.AddListener(OnWatchAdForLandClick);
        if (exitToLandSelectButton != null)
            exitToLandSelectButton.onClick.AddListener(OnExitToLandSelectClick);
    }

    // 设置弹窗内容（原始方法，仅宝物）
    public void SetupPopup(List<TreasureInstance> dugTreasures)
    {
        SetupPopup(dugTreasures, new List<ItemSystem.ItemReward>());
    }
    
    // 设置弹窗内容（新方法，同时支持宝物和物品）
    public void SetupPopup(List<TreasureInstance> dugTreasures, List<ItemSystem.ItemReward> dugItems)
    {
        // 保存本次挖掘的宝物和物品列表
        dugTreasuresInThisSession = dugTreasures;
        dugItemsInThisSession = dugItems;
        
        // 清空之前的待更新UI列表和合并信息
        pendingUIUpdates.Clear();
        mergedTreasureInfos.Clear();
        
        // 设置再挖一块按钮文本
        SetupNextLandButton();
        
        // 清空宝物列表
        ClearTreasureList();
        
        // 合并相同宝物并计算总等级提升
        var mergedTreasures = MergeDuplicateTreasures(dugTreasures);
        
        // 添加合并后的宝物
        foreach (var treasureInfo in mergedTreasures)
        {
            AddTreasureItem(treasureInfo);
        }
        
        // 添加掉落的物品
        foreach (var itemReward in dugItems)
        {
            AddItemReward(itemReward);
        }
        
        // 追踪任务进度
        TrackQuestProgress(dugTreasures);
        
        // 🆕 追踪玩家每日统计数据到PlayerData
        if (DigManager.Instance?.Player != null)
        {
            // 追踪挖掘地块
            DigManager.Instance.Player.AddTodayDigLandCount(1);
            
            // 追踪挖出宝物数量
            if (dugTreasures.Count > 0)
            {
                DigManager.Instance.Player.AddTodayTreasureCount(dugTreasures.Count);
            }
            
            // 保存PlayerData
            DigManager.Instance.SavePlayerData();
            
            Debug.Log($"[DigFinishPopupManager] ✅ 挖掘完成统计 - 地块+1，宝物+{dugTreasures.Count}，物品+{dugItems.Count}");
        }
        
        // 播放放大弹出动画
        PlayShowAnimation();
        
        // 输出调试信息
        if (dugTreasures.Count > 0 || dugItems.Count > 0)
        {
            Debug.Log($"[DigFinishPopupManager] 设置弹窗内容完成 - 宝物:{dugTreasures.Count}个, 物品:{dugItems.Count}个");
        }
    }
    
    /// <summary>
    /// 追踪任务进度
    /// </summary>
    private void TrackQuestProgress(List<TreasureInstance> dugTreasures)
    {
        if (QuestTracker.Instance == null) return;
        
        // 追踪挖掘尝试
        QuestTracker.Instance.TrackDigAttempt();
        
        // 追踪挖掘的宝物
        HashSet<string> uniqueTreasureIDs = new HashSet<string>();
        
        foreach (var treasure in dugTreasures)
        {
            if (treasure?.Template != null)
            {
                // 检查是否是新宝物
                bool isNew = !uniqueTreasureIDs.Contains(treasure.Template.Treasure_ID);
                if (isNew)
                {
                    uniqueTreasureIDs.Add(treasure.Template.Treasure_ID);
                }
                
                // 追踪宝物挖掘
                QuestTracker.Instance.TrackTreasureDug(treasure.Template.treasureName, isNew);
            }
        }
        
        Debug.Log($"[DigFinishPopupManager] 追踪任务进度: 挖掘了{dugTreasures.Count}个宝物，其中{uniqueTreasureIDs.Count}个是新宝物");
    }
    
    /// <summary>
    /// 播放弹窗显示动画
    /// </summary>
    private void PlayShowAnimation()
    {
        // 确保弹窗是激活状态
        gameObject.SetActive(true);
        
        // 使用放大弹出动画
        UIAnimationManager.PopupScaleInWithFade(gameObject, 0.3f, () => {
            Debug.Log("[DigFinishPopupManager] 挖掘完成弹窗显示动画完成");
        });
    }

    // 🆕 设置再挖一块按钮（根据货币类型显示）
    void SetupNextLandButton()
    {
        if (nextLandButton != null && DigManager.Instance != null)
        {
            var player = DigManager.Instance.Player;
            var landID = DigManager.Instance.CurrentLandGradeID;
            
            // 获取当前地块的剩余数量
            int remainingCount = player.GetLandCount(landID);

            var buttonText = nextLandButton.GetComponentInChildren<TMP_Text>();
            if (buttonText != null)
            {
                if (remainingCount > 0)
                {
                    buttonText.text = $"再挖一块（剩余拥有：{remainingCount}）";
                }
                else
                {
                    // 🆕 获取地块配置（包含货币类型和价格）
                    var landConfig = GetLandConfigData(landID);
                    if (landConfig != null)
                    {
                        int price = landConfig.price;
                        
                        if (landConfig.currencyType == GameConfig.CurrencyType.Gold)
                        {
                            // 金币购买
                            long playerGold = player.Gold;
                            if (playerGold >= price)
                            {
                                buttonText.text = $"再挖一块（{FormatNumber(price)}金币）";
                            }
                            else
                            {
                                buttonText.text = $"再挖一块（金币不足）";
                            }
                        }
                        else // LandDeed
                        {
                            // 地契购买
                            int landDeedOwned = ItemManager.Instance != null ? ItemManager.Instance.GetItemQuantity(1) : 0;
                            if (landDeedOwned >= price)
                            {
                                buttonText.text = $"再挖一块（{FormatNumber(price)}地契）";
                            }
                            else
                            {
                                buttonText.text = $"再挖一块（地契不足）";
                            }
                        }
                    }
                    else
                    {
                        buttonText.text = $"再挖一块";
                    }
                }
            }
        }
    }

    // 清空宝物列表
    void ClearTreasureList()
    {
        if (treasureContent != null)
        {
            for (int i = treasureContent.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(treasureContent.GetChild(i).gameObject);
            }
        }
    }

    // 合并相同宝物
    List<MergedTreasureInfo> MergeDuplicateTreasures(List<TreasureInstance> dugTreasures)
    {
        var mergedTreasures = new List<MergedTreasureInfo>();
        var treasureCounts = new Dictionary<string, int>();
        
        // 统计每种宝物的数量
        foreach (var treasure in dugTreasures)
        {
            if (treasure?.Template != null)
            {
                string treasureName = treasure.Template.treasureName;
                if (treasureCounts.ContainsKey(treasureName))
                {
                    treasureCounts[treasureName]++;
                }
                else
                {
                    treasureCounts[treasureName] = 1;
                }
            }
        }
        
        // 为每种宝物创建合并信息
        foreach (var kvp in treasureCounts)
        {
            string treasureName = kvp.Key;
            int count = kvp.Value;
            
            // 找到第一个该宝物的实例作为代表
            TreasureInstance representativeTreasure = null;
            foreach (var treasure in dugTreasures)
            {
                if (treasure?.Template?.treasureName == treasureName)
                {
                    representativeTreasure = treasure;
                    break;
                }
            }
            
            if (representativeTreasure != null)
            {
                // ⭐ 星级系统：不再计算经验，改为显示灵魄获得情况
                var preDigLevelInfo = GetTreasureLevelInfoFromCurrentState(representativeTreasure);
                
                // 获取灵魄ItemID
                int essenceItemID = representativeTreasure.GetEssenceItemID();
                int essenceCount = preDigLevelInfo.isFirstTime ? (count > 1 ? count - 1 : 0) : count;
                
                Debug.Log($"[DigFinishPopupManager] 宝物: {representativeTreasure.Template.treasureName} x{count}");
                if (essenceCount > 0)
                {
                    Debug.Log($"[DigFinishPopupManager] 获得灵魄: {essenceCount}个 (ItemID: {essenceItemID})");
                }
                
                MergedTreasureInfo mergedInfo = new MergedTreasureInfo
                {
                    treasure = representativeTreasure,
                    totalCount = count,
                    oldLevel = preDigLevelInfo.oldLevel,
                    newLevel = preDigLevelInfo.oldLevel, // ⭐ 等级不变
                    expGained = 0, // ⭐ 不再有经验
                    hasLevelUp = false // ⭐ 不再升级
                };
                
                mergedTreasures.Add(mergedInfo);
                
                // 同时存储到动画信息列表
                mergedTreasureInfos.Add(mergedInfo);
                
                // ⭐ 星级系统：不再显示经验和升级信息
                if (essenceCount > 0)
                {
                    Debug.Log($"[DigFinishPopupManager] 合并宝物: {treasureName} x{count}, 获得灵魄: {essenceCount}个");
                }
                else
                {
                    Debug.Log($"[DigFinishPopupManager] 合并宝物: {treasureName} x{count} (首次获得)");
                }
            }
        }
        
        return mergedTreasures;
    }

    // 添加宝物项目
    void AddTreasureItem(MergedTreasureInfo treasureInfo)
    {
        if (treasureObtainItemPrefab == null || treasureContent == null || treasureInfo.treasure?.Template == null)
            return;

        GameObject item = Instantiate(treasureObtainItemPrefab, treasureContent);
        
        // 设置宝物信息
        SetupTreasureItemUI(item, treasureInfo);
    }
    
    // 添加宝物项目（向后兼容）
    void AddTreasureItem(TreasureInstance treasure, int count = 1)
    {
        if (treasureObtainItemPrefab == null || treasureContent == null || treasure?.Template == null)
            return;

        GameObject item = Instantiate(treasureObtainItemPrefab, treasureContent);
        
        // 设置宝物信息
        SetupTreasureItemUI(item, treasure, count);
    }
    
    // 添加掉落的物品到UI显示
    void AddItemReward(ItemSystem.ItemReward itemReward)
    {
        if (treasureObtainItemPrefab == null || treasureContent == null || itemReward == null)
            return;

        GameObject item = Instantiate(treasureObtainItemPrefab, treasureContent);
        
        // 设置物品信息
        SetupItemRewardUI(item, itemReward);
    }

    // 设置单个宝物UI（使用合并信息）
    void SetupTreasureItemUI(GameObject item, MergedTreasureInfo treasureInfo)
    {
        // 宝物插画
        Image fullSprite = item.transform.Find("TreasureIcon")?.GetComponent<Image>();
        if (fullSprite != null && treasureInfo.treasure.Template.FullSprite != null)
        {
            fullSprite.sprite = treasureInfo.treasure.Template.FullSprite;
        }

        // 宝物名称
        TMP_Text nameText = item.transform.Find("TreasureName")?.GetComponent<TMP_Text>();
        if (nameText != null)
        {
            if (treasureInfo.totalCount > 1)
            {
                nameText.text = $"{treasureInfo.treasure.Template.treasureName} x{treasureInfo.totalCount}";
            }
            else
            {
                nameText.text = treasureInfo.treasure.Template.treasureName;
            }
        }

        // 设置品阶图标和颜色（使用当前稀有度，考虑升阶）
        SetupRarityStyle(item, treasureInfo.treasure.GetCurrentRarity());

        // 处理New_Icon和ShowLevelExp
        SetupTreasureProgress(item, treasureInfo);
    }

    // 设置单个宝物UI（向后兼容）
    void SetupTreasureItemUI(GameObject item, TreasureInstance treasure, int count = 1)
    {
        // 宝物插画
        Image fullSprite = item.transform.Find("TreasureIcon")?.GetComponent<Image>();
        if (fullSprite != null && treasure.Template.FullSprite != null)
        {
            fullSprite.sprite = treasure.Template.FullSprite;
        }

        // 宝物名称
        TMP_Text nameText = item.transform.Find("TreasureName")?.GetComponent<TMP_Text>();
        if (nameText != null)
        {
            if (count > 1)
            {
                nameText.text = $"{treasure.Template.treasureName} x{count}";
            }
            else
        {
            nameText.text = treasure.Template.treasureName;
            }
        }

        // 设置品阶图标和颜色（使用当前稀有度，考虑升阶）
        SetupRarityStyle(item, treasure.GetCurrentRarity());

        // 处理New_Icon和ShowLevelExp
        SetupTreasureProgress(item, treasure, count);
    }
    
    // 设置物品奖励UI
    void SetupItemRewardUI(GameObject item, ItemSystem.ItemReward itemReward)
    {
        if (item == null || itemReward == null)
            return;

        // 获取物品配置信息
        var itemConfig = ConfigSystem.ConfigManager.Instance?.GetItemConfig(itemReward.ItemID);
        
        // 设置物品图标
        Image iconImage = item.transform.Find("TreasureIcon")?.GetComponent<Image>();
        if (iconImage != null)
        {
            // 如果有物品配置，使用配置中的图标
            if (itemConfig != null && !string.IsNullOrEmpty(itemConfig.IconPath))
            {
                LoadItemIcon(itemConfig.IconPath, iconImage);
                Debug.Log($"[DigFinishPopupManager] 开始加载物品图标: {itemConfig.IconPath}");
            }
            else
            {
                // 使用默认的物品图标或隐藏
                iconImage.color = new Color(0.8f, 0.8f, 0.8f, 1f); // 灰色显示表示默认图标
                Debug.LogWarning($"[DigFinishPopupManager] 物品配置缺失或IconPath为空: ItemID={itemReward.ItemID}");
            }
        }

        // 设置物品名称和数量
        TMP_Text nameText = item.transform.Find("TreasureName")?.GetComponent<TMP_Text>();
        if (nameText != null)
        {
            string displayName = !string.IsNullOrEmpty(itemReward.Description) 
                ? itemReward.Description 
                : (itemConfig?.DisplayName ?? $"物品ID:{itemReward.ItemID}");
                
            if (itemReward.Amount > 1)
            {
                nameText.text = $"{displayName} x{itemReward.Amount}";
            }
            else
            {
                nameText.text = displayName;
            }
        }

        // 设置物品稀有度样式（如果物品有稀有度信息）
        if (itemConfig != null)
        {
            SetupItemRarityStyle(item, itemConfig);
        }
        else
        {
            // 默认样式 - 隐藏稀有度相关UI
            GameObject rarityParent = item.transform.Find("TreasureRarity")?.gameObject;
            if (rarityParent != null)
            {
                rarityParent.SetActive(false);
            }
        }

        // 隐藏宝物相关的升级信息（物品不需要显示等级经验）
        GameObject newIcon = item.transform.Find("New_Icon")?.gameObject;
        if (newIcon != null) newIcon.SetActive(false);
        
        GameObject showLevelExp = item.transform.Find("ShowLevelExp")?.gameObject;
        if (showLevelExp != null) showLevelExp.SetActive(false);

        Debug.Log($"[DigFinishPopupManager] 设置物品UI: {nameText?.text}");
    }
    
    // 设置物品稀有度样式
    void SetupItemRarityStyle(GameObject item, ConfigSystem.ItemConfig itemConfig)
    {
        if (itemConfig == null) return;
        
        // 获取物品稀有度枚举
        ItemSystem.ItemRarity itemRarity = itemConfig.GetRarity();
        
        // 获取物品专属的稀有度颜色和显示名称
        Color rarityColor;
        string displayName;
        
        if (GameConfigManager.Instance != null && GameConfigManager.Instance.IsItemRarityConfigInitialized())
        {
            rarityColor = GameConfigManager.Instance.GetItemRarityColor(itemRarity);
            displayName = GameConfigManager.Instance.GetItemRarityDisplayName(itemRarity);
            Debug.Log($"[DigFinishPopupManager] 使用物品稀有度配置系统: {itemRarity} -> 颜色:{rarityColor}, 名称:{displayName}");
        }
        else
        {
            // 回退到硬编码颜色和中文名称
            rarityColor = GetItemRarityColor(itemConfig.Rarity);
            displayName = GetItemRarityDisplayName(itemRarity);
            Debug.Log($"[DigFinishPopupManager] 使用硬编码物品配置: {itemRarity} -> 颜色:{rarityColor}, 名称:{displayName}");
        }
        
        // 查找并设置稀有度图标
        Image rarityIcon = item.transform.Find("TreasureRarity/RarityIcon")?.GetComponent<Image>();
        if (rarityIcon != null)
        {
            // 物品稀有度图标设置为纯色背景，不使用宝物的背景图片
            rarityIcon.sprite = null; // 清除宝物的背景图片
            rarityIcon.color = rarityColor; // 设置物品稀有度颜色
            Debug.Log($"[DigFinishPopupManager] 设置物品稀有度图标: 清除sprite, 颜色={rarityColor}");
        }
        else
        {
            Debug.LogWarning("[DigFinishPopupManager] 未找到RarityIcon组件");
        }
        
        // 设置边框颜色
        Image borderImage = item.transform.Find("TreasureRarity")?.GetComponent<Image>();
        if (borderImage != null)
        {
            borderImage.color = rarityColor;
            Debug.Log($"[DigFinishPopupManager] 设置物品边框颜色: {rarityColor}");
        }
        else
        {
            Debug.LogWarning("[DigFinishPopupManager] 未找到TreasureRarity边框组件");
        }
        
        // 设置稀有度文本 - 使用中文名称
        TMP_Text rarityText = item.transform.Find("TreasureRarity/TreasureRarityText")?.GetComponent<TMP_Text>();
        if (rarityText != null)
        {
            rarityText.text = displayName; // 使用中文显示名称
            Debug.Log($"[DigFinishPopupManager] 设置物品稀有度文本: {displayName}");
        }
        else
        {
            Debug.LogWarning("[DigFinishPopupManager] 未找到TreasureRarityText组件");
        }
        
        // 确保稀有度UI是激活的
        GameObject rarityParent = item.transform.Find("TreasureRarity")?.gameObject;
        if (rarityParent != null)
        {
            rarityParent.SetActive(true);
            Debug.Log("[DigFinishPopupManager] 激活物品稀有度UI");
        }
    }
    
    // 获取物品稀有度颜色
    Color GetItemRarityColor(string rarity)
    {
        // 尝试解析为ItemRarity枚举
        if (System.Enum.TryParse<ItemSystem.ItemRarity>(rarity, out var itemRarity))
        {
            // 使用新的物品稀有度配置系统
            if (GameConfigManager.Instance != null && GameConfigManager.Instance.IsItemRarityConfigInitialized())
            {
                return GameConfigManager.Instance.GetItemRarityColor(itemRarity);
            }
        }
        
        // 回退到硬编码颜色 - 兼容多种稀有度名称
        return rarity?.ToLower() switch
        {
            "common" or "普通" => Color.white, // 普通 - 白色
            "rare" or "稀有" or "下品" => Color.blue, // 稀有/下品 - 蓝色
            "epic" or "史诗" or "中品" => Color.magenta, // 史诗/中品 - 紫色
            "legendary" or "传说" or "上品" => new Color(1f, 0.5f, 0f, 1f), // 传说/上品 - 橙色
            "mythic" or "神话" or "无双" or "极品" => Color.red, // 无双/极品 - 红色
            _ => Color.white // 默认白色
        };
    }
    
    // 获取物品稀有度显示名称（硬编码回退）
    string GetItemRarityDisplayName(ItemSystem.ItemRarity rarity)
    {
        return rarity switch
        {
            ItemSystem.ItemRarity.Common => "普通",
            ItemSystem.ItemRarity.Rare => "稀有",
            ItemSystem.ItemRarity.Epic => "史诗",
            ItemSystem.ItemRarity.Legendary => "传说",
            ItemSystem.ItemRarity.Mythic => "无双",
            _ => "普通"
        };
    }

    // 加载物品图标（异步）
    private void LoadItemIcon(string iconPath, Image targetImage)
    {
        if (string.IsNullOrEmpty(iconPath) || targetImage == null)
        {
            Debug.LogWarning($"[DigFinishPopupManager] LoadItemIcon: iconPath或targetImage为空");
            return;
        }

        // 使用Addressable异步加载图标
        UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(iconPath).Completed += (handle) =>
        {
            if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
            {
                if (targetImage != null) // 确保Image还存在
                {
                    targetImage.sprite = handle.Result;
                    targetImage.color = Color.white; // 恢复正常颜色
                    Debug.Log($"[DigFinishPopupManager] ✅ 成功加载物品图标: {iconPath}");
                }
            }
            else
            {
                Debug.LogError($"[DigFinishPopupManager] ❌ 加载物品图标失败: {iconPath}, 错误: {handle.OperationException}");
                if (targetImage != null)
                {
                    // 加载失败时保持灰色显示
                    targetImage.color = new Color(0.8f, 0.8f, 0.8f, 1f);
                }
            }
        };
    }

    // 设置品阶样式
    void SetupRarityStyle(GameObject item, TreasureRarity treasureRarity)
    {
        // 检查GameConfigManager是否可用
        if (GameConfigManager.Instance == null || !GameConfigManager.Instance.IsRarityConfigInitialized())
        {
            Debug.LogWarning("DigFinishPopupManager: GameConfigManager或品阶配置未初始化");
            return;
        }
        
        // 获取品阶配置
        Sprite rarityBgSprite = GameConfigManager.Instance.GetRarityBackgroundTag(treasureRarity);
        Color rarityColor = GameConfigManager.Instance.GetRarityColor(treasureRarity);
        
        // 查找并设置品阶图标
        Image rarityIcon = item.transform.Find("TreasureRarity/RarityIcon")?.GetComponent<Image>();
        if (rarityIcon != null && rarityBgSprite != null)
        {
            rarityIcon.sprite = rarityBgSprite;
            Debug.LogWarning("已设置：稀有度tag");
        }
        else
        {
            Debug.LogWarning("未找到稀有度tag sprite");
        }
        
        // 宝物稀有度Text
        TMP_Text rarityText = item.transform.Find("TreasureRarity/TreasureRarityText")?.GetComponent<TMP_Text>();
        if (rarityText != null)
        {
            rarityText.text = treasureRarity.ToString();
            Debug.LogWarning("已设置：稀有度text内容");
        }
        else
        {
            Debug.LogWarning("未找到稀有度text");
        }
        
        /*// 应用品阶颜色到稀有度文本
        TMP_Text rarityText = item.transform.Find("TreasureRarityText")?.GetComponent<TMP_Text>();
        if (rarityText != null)
        {
            rarityText.color = rarityColor;
        }*/
    }

    // 设置宝物获取进度（使用合并信息）
    void SetupTreasureProgress(GameObject item, MergedTreasureInfo treasureInfo)
    {
        GameObject newIcon = item.transform.Find("New_Icon")?.gameObject;
        GameObject showLevelExp = item.transform.Find("ShowLevelExp")?.gameObject;

        if (newIcon == null || showLevelExp == null)
            return;

        // 检查是否是第一次获得这个宝物
        bool isFirstTime = treasureInfo.oldLevel == 0;

        Debug.Log($"[DigFinishPopupManager] ⭐ 设置宝物进度: {treasureInfo.treasure.Template.treasureName}, 数量: {treasureInfo.totalCount}, 是否第一次: {isFirstTime}");

        if (isFirstTime)
        {
            // 第一次获得，显示"新"图标，隐藏灵魄显示
            newIcon.SetActive(true);
            showLevelExp.SetActive(false);
            Debug.Log($"[DigFinishPopupManager] 显示新图标: {treasureInfo.treasure.Template.treasureName}");
        }
        else
        {
            // ⭐ 星级系统：重复宝物显示灵魄获得
            newIcon.SetActive(false);
            showLevelExp.SetActive(true);
            
            // 显示灵魄获得信息
            SetupEssenceDisplay(showLevelExp, treasureInfo.treasure, treasureInfo.totalCount);
            
            Debug.Log($"[DigFinishPopupManager] ⭐ 重复宝物: {treasureInfo.treasure.Template.treasureName}，显示灵魄获得 x{treasureInfo.totalCount}");
        }
    }

    // 设置宝物获取进度（向后兼容）
    void SetupTreasureProgress(GameObject item, TreasureInstance treasure, int count = 1)
    {
        GameObject newIcon = item.transform.Find("New_Icon")?.gameObject;
        GameObject showLevelExp = item.transform.Find("ShowLevelExp")?.gameObject;

        if (newIcon == null || showLevelExp == null)
            return;

        // 检查是否是第一次获得这个宝物并获取等级信息
        var levelInfo = GetTreasureLevelInfo(treasure);

        if (levelInfo.isFirstTime)
        {
            // 第一次获得，显示"新"图标，隐藏灵魄显示
            newIcon.SetActive(true);
            showLevelExp.SetActive(false);
            Debug.Log($"[DigFinishPopupManager] 显示新图标: {treasure.Template.treasureName}");
        }
        else
        {
            // ⭐ 星级系统：重复宝物显示灵魄获得
            newIcon.SetActive(false);
            showLevelExp.SetActive(true);
            
            // 显示灵魄获得信息
            SetupEssenceDisplay(showLevelExp, treasure, count);
            
            Debug.Log($"[DigFinishPopupManager] ⭐ 重复宝物: {treasure.Template.treasureName}，显示灵魄获得 x{count}");
        }
    }
    
    /// <summary>
    /// 设置灵魄获得显示（手动UI版本）
    /// </summary>
    void SetupEssenceDisplay(GameObject showLevelExp, TreasureInstance treasure, int count)
    {
        if (showLevelExp == null || treasure == null) return;
        
        // 隐藏所有旧的经验条UI
        Transform lvCurrent = showLevelExp.transform.Find("Lv_current");
        Transform lvNext = showLevelExp.transform.Find("Lv_next");
        Transform expProgress = showLevelExp.transform.Find("ExpProgressFilled");
        Transform currentExp = showLevelExp.transform.Find("CurrentExpText");
        
        if (lvCurrent != null) lvCurrent.gameObject.SetActive(false);
        if (lvNext != null) lvNext.gameObject.SetActive(false);
        if (expProgress != null) expProgress.gameObject.SetActive(false);
        if (currentExp != null) currentExp.gameObject.SetActive(false);
        
        // 查找手动创建的UI元素
        Transform essenceIconTransform = showLevelExp.transform.Find("EssenceIcon");
        Transform essenceTextTransform = showLevelExp.transform.Find("EssenceText");
        
        Image essenceIcon = essenceIconTransform?.GetComponent<Image>();
        TMP_Text essenceText = essenceTextTransform?.GetComponent<TMP_Text>();
        
        if (essenceIcon == null || essenceText == null)
        {
            Debug.LogError($"[DigFinishPopupManager] ❌ ShowLevelExp缺少EssenceIcon或EssenceText！请手动添加到Prefab中。");
            return;
        }
        
        // 显示灵魄UI
        essenceIconTransform.gameObject.SetActive(true);
        essenceTextTransform.gameObject.SetActive(true);
        
        // 设置文本
        string treasureName = treasure.Template?.treasureName ?? "宝物";
        essenceText.text = $"获得 {treasureName}灵魄 x{count}";
        
        // 加载灵魄图标（使用宝物图标）
        if (treasure.Template?.FullSprite != null)
        {
            essenceIcon.sprite = treasure.Template.FullSprite;
            Debug.Log($"[DigFinishPopupManager] ✅ 灵魄图标已设置（使用宝物图标）");
        }
        else
        {
            // 尝试通过Addressable加载
            int essenceItemID = treasure.GetEssenceItemID();
            var itemConfig = ItemSystem.ItemManager.Instance?.GetItemConfig(essenceItemID);
            if (itemConfig != null && !string.IsNullOrEmpty(itemConfig.IconPath))
            {
                LoadEssenceIcon(itemConfig.IconPath, essenceIcon);
            }
            else
            {
                Debug.LogWarning($"[DigFinishPopupManager] 无法加载灵魄图标: ItemID={essenceItemID}");
            }
        }
        
        Debug.Log($"[DigFinishPopupManager] ✅ 灵魄显示已设置: {treasureName}灵魄 x{count}");
    }
    
    /// <summary>
    /// 加载灵魄图标（Addressable异步加载）
    /// </summary>
    void LoadEssenceIcon(string iconPath, Image targetImage)
    {
        if (string.IsNullOrEmpty(iconPath) || targetImage == null) return;
        
        UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(iconPath).Completed += handle =>
        {
            if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
            {
                if (targetImage != null)
                {
                    targetImage.sprite = handle.Result;
                    Debug.Log($"[DigFinishPopupManager] ✅ 灵魄图标加载成功: {iconPath}");
                }
            }
            else
            {
                Debug.LogError($"[DigFinishPopupManager] ❌ 灵魄图标加载失败: {iconPath}");
            }
        };
    }

    // 直接从当前宝物状态获取等级信息（作为挖掘前状态）
    TreasureLevelInfo GetTreasureLevelInfoFromCurrentState(TreasureInstance treasure)
    {
        TreasureLevelInfo info = new TreasureLevelInfo();
        info.treasureName = treasure?.Template?.treasureName ?? "Unknown";
        
        if (treasure?.Template == null)
        {
            info.isFirstTime = true;
            info.oldLevel = 0;
            info.newLevel = 1;
            return info;
        }
        
        // 检查玩家库存中是否已经有这个宝物（判断是否第一次）
        bool foundInInventory = false;
        if (DigManager.Instance?.Player?.Inventory != null)
        {
            foreach (var invTreasure in DigManager.Instance.Player.Inventory)
            {
                if (invTreasure?.Template != null && 
                    invTreasure.Template.treasureName == treasure.Template.treasureName)
                {
                    foundInInventory = true;
                    // 使用库存中宝物的状态作为挖掘前状态
                    info.oldLevel = invTreasure.Level;
                    info.newLevel = invTreasure.Level;
                    Debug.Log($"[DigFinishPopupManager] 在库存中找到宝物: {treasure.Template.treasureName}, 库存等级: {invTreasure.Level}, 库存经验: {invTreasure.Exp}");
                    Debug.Log($"[DigFinishPopupManager] 库存宝物详细状态检查: Template.Level={invTreasure.Template?.Level}");
                    break;
                }
            }
        }
        
        if (foundInInventory)
        {
            info.isFirstTime = false;
        }
        else
        {
            // 第一次获得这个宝物
            info.isFirstTime = true;
            info.oldLevel = 0;
            info.newLevel = 1;
            Debug.Log($"[DigFinishPopupManager] 第一次获得宝物: {treasure.Template.treasureName}");
        }
        
        Debug.Log($"[DigFinishPopupManager] 使用当前宝物状态作为挖掘前状态: {treasure.Template.treasureName}, 等级: {info.oldLevel}, 经验: {treasure.Exp}");
        return info;
    }

    // 获取挖掘前的宝物等级信息（在宝物被收集到数据库之前判断）
    TreasureLevelInfo GetPreDigTreasureLevelInfoBeforeCollection(TreasureInstance treasure)
    {
        TreasureLevelInfo info = new TreasureLevelInfo();
        info.treasureName = treasure?.Template?.treasureName ?? "Unknown";
        
        if (DigManager.Instance?.Player?.Inventory == null || treasure?.Template == null)
        {
            info.isFirstTime = true;
            info.oldLevel = 0;
            info.newLevel = 1;
            return info;
        }

        // 检查玩家库存中是否已经有这个宝物
        foreach (var invTreasure in DigManager.Instance.Player.Inventory)
        {
            if (invTreasure?.Template != null && 
                invTreasure.Template.treasureName == treasure.Template.treasureName)
            {
                // 找到了库存中的宝物，说明是重复宝物
                info.isFirstTime = false;
                info.oldLevel = invTreasure.Level;
                info.newLevel = invTreasure.Level; // 暂时设为相同，后续会更新
                Debug.Log($"[DigFinishPopupManager] 找到库存宝物: {treasure.Template.treasureName}, 当前等级: {info.oldLevel}");
                return info;
            }
        }
        
        // 如果没有找到库存中的宝物，说明是第一次获得
        info.isFirstTime = true;
        info.oldLevel = 0;
        info.newLevel = 1;
        Debug.Log($"[DigFinishPopupManager] 未找到库存宝物，第一次获得: {treasure.Template.treasureName}");
        return info;
    }

    // 获取挖掘前的宝物等级信息（不包含本次挖掘的升级）
    TreasureLevelInfo GetPreDigTreasureLevelInfo(TreasureInstance treasure)
    {
        TreasureLevelInfo info = new TreasureLevelInfo();
        info.treasureName = treasure?.Template?.treasureName ?? "Unknown";
        
        if (DigManager.Instance?.Player?.Inventory == null || treasure?.Template == null)
        {
            info.isFirstTime = true;
            info.oldLevel = 0;
            info.newLevel = 1;
            return info;
        }

        // 检查玩家库存中是否已经有这个宝物
        // 由于宝物在弹窗显示前已经被批量收集，我们需要通过宝物名称来查找
        foreach (var invTreasure in DigManager.Instance.Player.Inventory)
        {
            if (invTreasure?.Template != null && 
                invTreasure.Template.treasureName == treasure.Template.treasureName)
            {
                // 找到了库存中的宝物
                // 由于宝物已经被批量收集，我们需要通过计算来推断挖掘前的等级
                // 这里我们需要知道本次挖掘获得了多少个相同宝物
                int dugCount = GetDugTreasureCount(treasure.Template.treasureName);
                
                if (dugCount > 0)
                {
                    // 计算挖掘前的等级和经验值
                    int preDigExp = invTreasure.Exp - (dugCount * 100); // 减去本次挖掘获得的经验值
                    int preDigLevel = 1; // 默认1级
                    
                    // 根据挖掘前的经验值计算等级
                    if (preDigExp > 0)
                    {
                        var expConfig = TreasureExpManager.Instance?.GetExpConfig();
                        if (expConfig != null)
                        {
                            // 🔧 使用当前实际稀有度（考虑升阶）
                            preDigLevel = expConfig.CalculateLevelFromExp(treasure.GetCurrentRarity(), preDigExp);
                        }
                    }
                    
                    if (preDigLevel == 1 && preDigExp == 0)
                    {
                        // 挖掘前等级为1且经验为0，说明是第一次获得
                        info.isFirstTime = true;
                        info.oldLevel = 0;
                        info.newLevel = 1;
                        Debug.Log($"[DigFinishPopupManager] 第一次获得宝物: {treasure.Template.treasureName} x{dugCount} (挖掘前等级0)");
                    }
                    else
                    {
                        // 挖掘前等级大于0，说明是升级情况
                        info.isFirstTime = false;
                        info.oldLevel = preDigLevel;
                        info.newLevel = invTreasure.Level;
                        Debug.Log($"[DigFinishPopupManager] 找到库存宝物: {treasure.Template.treasureName}, 挖掘前等级: {info.oldLevel}, 挖掘后等级: {info.newLevel}, 本次获得: x{dugCount}");
                    }
                }
                else
                {
                    // 无法确定获得数量，使用默认逻辑
                    if (invTreasure.Level == 1 && invTreasure.Exp == 0)
                    {
                        info.isFirstTime = true;
                        info.oldLevel = 0;
                        info.newLevel = 1;
                    }
                    else
                    {
                        info.isFirstTime = false;
                        info.oldLevel = invTreasure.Level - 1;
                        info.newLevel = invTreasure.Level;
                    }
                }
                return info;
            }
        }
        
        // 库存中没有找到，说明是第一次获得
        info.isFirstTime = true;
        info.oldLevel = 0;
        info.newLevel = 1;
        Debug.Log($"[DigFinishPopupManager] 第一次获得宝物: {treasure.Template.treasureName} (库存中未找到)");
        return info;
    }

    // 获取本次挖掘中指定宝物的数量
    private int GetDugTreasureCount(string treasureName)
    {
        int count = 0;
        foreach (var treasure in dugTreasuresInThisSession)
        {
            if (treasure?.Template?.treasureName == treasureName)
            {
                count++;
            }
        }
        return count;
    }

    // 计算给予经验值后的等级（不实际修改宝物）
    private int CalculateLevelAfterExp(TreasureInstance treasure, int expToAdd)
    {
        if (treasure?.Template == null) return 1;
        
        int currentExp = treasure.Exp;
        int newExp = currentExp + expToAdd;
        
        Debug.Log($"[DigFinishPopupManager] CalculateLevelAfterExp: 宝物={treasure.Template.treasureName}, 当前经验={currentExp}, 添加经验={expToAdd}, 新总经验={newExp}");
        
        var expConfig = TreasureExpManager.Instance?.GetExpConfig();
        if (expConfig != null)
        {
            // 🔧 使用当前实际稀有度（考虑升阶）
            int calculatedLevel = expConfig.CalculateLevelFromExp(treasure.GetCurrentRarity(), newExp);
            Debug.Log($"[DigFinishPopupManager] CalculateLevelFromExp结果: {calculatedLevel}");
            return calculatedLevel;
        }
        return 1;
    }
    
    // 基于当前经验计算升级后等级（正确的方法）
    private int CalculateLevelAfterExpFromCurrentExp(int currentExp, TreasureRarity rarity, int expToAdd)
    {
        var expConfig = TreasureExpManager.Instance?.GetExpConfig();
        if (expConfig == null) return 1;
        
        // 当前经验 + 新增经验 = 最终经验
        int newTotalExp = currentExp + expToAdd;
        
        int calculatedLevel = expConfig.CalculateLevelFromExp(rarity, newTotalExp);
        
        Debug.Log($"[DigFinishPopupManager] CalculateLevelAfterExpFromCurrentExp: 稀有度={rarity}");
        Debug.Log($"  - 当前经验: {currentExp}");
        Debug.Log($"  - 添加经验: {expToAdd}");
        Debug.Log($"  - 新总经验: {newTotalExp}");
        Debug.Log($"  - 计算后等级: {calculatedLevel}");
        
        return calculatedLevel;
    }

    // 基于挖掘前的等级和稀有度计算升级后等级（旧方法，保留以防需要）
    private int CalculateLevelAfterExpFromBase(int baseLevel, TreasureRarity rarity, int expToAdd)
    {
        var expConfig = TreasureExpManager.Instance?.GetExpConfig();
        if (expConfig == null) return baseLevel;
        
        // 计算基础等级的总经验
        int baseExp = expConfig.GetTotalExpRequiredForLevel(rarity, baseLevel);
        int newTotalExp = baseExp + expToAdd;
        
        int calculatedLevel = expConfig.CalculateLevelFromExp(rarity, newTotalExp);
        
        Debug.Log($"[DigFinishPopupManager] CalculateLevelAfterExpFromBase: 基础等级={baseLevel}, 稀有度={rarity}");
        Debug.Log($"  - 基础等级总经验: {baseExp}");
        Debug.Log($"  - 添加经验: {expToAdd}");
        Debug.Log($"  - 新总经验: {newTotalExp}");
        Debug.Log($"  - 计算后等级: {calculatedLevel}");
        
        return calculatedLevel;
    }

    // 获取宝物等级信息（基于本次挖掘前的状态）
    TreasureLevelInfo GetTreasureLevelInfo(TreasureInstance treasure)
    {
        TreasureLevelInfo info = new TreasureLevelInfo();
        info.treasureName = treasure?.Template?.treasureName ?? "Unknown";
        
        if (DigManager.Instance?.Player?.Inventory == null || treasure?.Template == null)
        {
            info.isFirstTime = true;
            info.oldLevel = 0;
            info.newLevel = 1;
            return info;
        }

        // 检查玩家库存中是否已经有这个宝物
        foreach (var invTreasure in DigManager.Instance.Player.Inventory)
        {
            if (invTreasure?.Template != null && 
                invTreasure.Template.treasureName == treasure.Template.treasureName)
            {
                // 找到了库存中的宝物，获取挖掘前的等级
                info.isFirstTime = false;
                info.oldLevel = invTreasure.Level; // 挖掘前的等级
                info.newLevel = invTreasure.Level; // 这里会被后续的合并逻辑覆盖
                Debug.Log($"[DigFinishPopupManager] 找到库存宝物: {treasure.Template.treasureName}, 当前等级: {invTreasure.Level}");
                return info;
            }
        }
        
        // 库存中没有找到，说明是第一次获得
        info.isFirstTime = true;
        info.oldLevel = 0;
        info.newLevel = 1;
        Debug.Log($"[DigFinishPopupManager] 第一次获得宝物: {treasure.Template.treasureName}");
        return info;
    }
    
    // 检查是否是第一次获得这个宝物（保留向后兼容）
    bool IsFirstTimeTreasure(TreasureInstance treasure)
    {
        return GetTreasureLevelInfo(treasure).isFirstTime;
    }

    // 设置等级提升显示
    // 设置动态显示（经验值或等级）
    void SetupDynamicDisplay(GameObject showLevelExp, TreasureLevelInfo levelInfo, int expGained, bool hasLevelUp)
    {
        if (showLevelExp == null)
        {
            Debug.LogError("[DigFinishPopupManager] showLevelExp为空！");
            return;
        }
            
        Debug.Log($"[DigFinishPopupManager] SetupDynamicDisplay开始 - 宝物: {levelInfo.treasureName}");
        
        // 存储UI更新信息，等待弹窗激活后更新
        pendingUIUpdates.Add((showLevelExp, levelInfo.treasureName));
        Debug.Log($"[DigFinishPopupManager] 添加待更新UI: {levelInfo.treasureName}");
    }
    
    /// <summary>
    /// 弹窗激活后更新所有待更新的UI
    /// </summary>
    public void UpdateUIAfterActivation()
    {
        Debug.Log($"[DigFinishPopupManager] UpdateUIAfterActivation开始，待更新UI数量: {pendingUIUpdates.Count}");
        
        foreach (var (showLevelExp, treasureName) in pendingUIUpdates)
        {
            if (showLevelExp != null)
            {
                Debug.Log($"[DigFinishPopupManager] 更新UI: {treasureName}");
                SetupExpDisplayDirect(showLevelExp, treasureName);
            }
        }
        
        // 清空待更新列表
        pendingUIUpdates.Clear();
    }
    
    /// <summary>
    /// 延迟设置经验值显示，等待宝物收集完成
    /// </summary>
    IEnumerator DelayedSetupExpDisplay(GameObject showLevelExp, string treasureName)
    {
        // 等待宝物收集完成（在DigStatusManager中，收集发生在SetupPopup之后）
        yield return new WaitForSeconds(0.2f);
        
        Debug.Log($"[DigFinishPopupManager] 延迟设置开始 - 宝物: {treasureName}");
        SetupExpDisplayDirect(showLevelExp, treasureName);
    }
    
    /// <summary>
    /// 设置经验值显示，包含动态动画效果
    /// </summary>
    void SetupExpDisplayDirect(GameObject showLevelExp, string treasureName)
    {
        if (showLevelExp == null)
        {
            Debug.LogError("[DigFinishPopupManager] showLevelExp为空！");
            return;
        }
        
        // 从玩家数据中获取宝物的真实当前状态（升级后）
        var treasure = GetRealTreasureFromPlayerData(treasureName);
        if (treasure == null)
        {
            Debug.LogWarning($"[DigFinishPopupManager] 未找到宝物实例: {treasureName}");
            return;
        }
        
        // 强制检查升级状态确保是最新的
        treasure.CheckLevelUp();
        
        // 获取升级前的状态信息
        var preUpgradeInfo = GetPreUpgradeInfo(treasureName);
        if (preUpgradeInfo == null)
        {
            Debug.LogWarning($"[DigFinishPopupManager] 未找到升级前信息: {treasureName}，使用静态显示");
            SetupStaticExpDisplay(showLevelExp, treasure);
            return;
        }
        
        Debug.Log($"[DigFinishPopupManager] 开始动态经验显示 - 宝物: {treasureName}");
        Debug.Log($"  升级前: Lv.{preUpgradeInfo.oldLevel}, {preUpgradeInfo.oldExp}EXP");
        Debug.Log($"  升级后: Lv.{treasure.Level}, {treasure.Exp}EXP");
        Debug.Log($"  获得经验: {preUpgradeInfo.expGained}EXP");
        
        // 启动动态显示协程
        StartCoroutine(AnimateExpDisplay(showLevelExp, treasure, preUpgradeInfo));
    }
    
    /// <summary>
    /// 获取升级前的信息
    /// </summary>
    private TreasureUpgradeInfo GetPreUpgradeInfo(string treasureName)
    {
        // 从存储的升级信息中查找
        foreach (var mergedInfo in mergedTreasureInfos)
        {
            if (mergedInfo.treasure?.Template?.treasureName == treasureName)
            {
                // 正确计算升级前的经验状态
                var expConfig = TreasureExpManager.Instance?.GetExpConfig();
                int correctOldExp = 0;
                if (expConfig != null)
                {
                    // 更精确的升级前经验计算
                    // 查找库存中的实际经验作为升级前经验
                    int inventoryExp = 0;
                    if (DigManager.Instance?.Player?.Inventory != null)
                    {
                        foreach (var invTreasure in DigManager.Instance.Player.Inventory)
                        {
                            if (invTreasure?.Template != null && 
                                invTreasure.Template.treasureName == treasureName)
                            {
                                inventoryExp = invTreasure.Exp;
                                Debug.Log($"[DigFinishPopupManager] 找到库存中的经验: {inventoryExp}, 等级: {invTreasure.Level}");
                                Debug.Log($"[DigFinishPopupManager] 库存宝物完整状态: Level={invTreasure.Level}, Exp={invTreasure.Exp}, Template.Level={invTreasure.Template?.Level}");
                                break;
                            }
                        }
                    }
                    
                    // CRITICAL FIX: inventoryExp现在是收集后的经验，需要减去本次获得的经验
                    correctOldExp = inventoryExp - mergedInfo.expGained;
                    correctOldExp = Mathf.Max(0, correctOldExp); // 确保不为负数
                    
                    Debug.Log($"[DigFinishPopupManager] 关键修复 - 计算升级前经验:");
                    Debug.Log($"  - 库存当前经验(收集后): {inventoryExp}");
                    Debug.Log($"  - 本次获得经验: {mergedInfo.expGained}");
                    Debug.Log($"  - 计算升级前经验: {correctOldExp}");
                    
                    // 🔧 使用当前实际稀有度（考虑升阶）
                    // 验证这个经验是否合理（应该对应升级前的等级）
                    TreasureRarity currentRarity = mergedInfo.treasure.GetCurrentRarity();
                    int verifyLevel = expConfig.CalculateLevelFromExp(currentRarity, correctOldExp);
                    if (verifyLevel != mergedInfo.oldLevel)
                    {
                        Debug.LogWarning($"[DigFinishPopupManager] 经验计算不匹配！计算经验{correctOldExp}对应等级{verifyLevel}，但期望等级{mergedInfo.oldLevel}");
                        // 如果不匹配，使用等级起始经验作为备选
                        int levelStartExp = expConfig.GetTotalExpRequiredForLevel(currentRarity, mergedInfo.oldLevel);
                        correctOldExp = levelStartExp;
                        Debug.Log($"[DigFinishPopupManager] 使用等级起始经验作为fallback: {correctOldExp}");
                    }
                    
                    Debug.Log($"[DigFinishPopupManager] 升级前经验计算:");
                    Debug.Log($"  - 升级前等级: {mergedInfo.oldLevel}");
                    Debug.Log($"  - 当前总经验: {mergedInfo.treasure.Exp}");
                    Debug.Log($"  - 获得经验: {mergedInfo.expGained}");
                    Debug.Log($"  - 库存中的经验: {inventoryExp}");
                    Debug.Log($"  - 最终升级前经验: {correctOldExp}");
                }
                
                return new TreasureUpgradeInfo
                {
                    treasureName = treasureName,
                    oldLevel = mergedInfo.oldLevel,
                    newLevel = mergedInfo.newLevel,
                    oldExp = correctOldExp,
                    newExp = mergedInfo.treasure.Exp,
                    expGained = mergedInfo.expGained,
                    hasLevelUp = mergedInfo.hasLevelUp
                };
            }
        }
        return null;
    }
    
    /// <summary>
    /// 静态显示（无动画）
    /// </summary>
    private void SetupStaticExpDisplay(GameObject showLevelExp, TreasureInstance treasure)
    {
        // 查找UI组件
        TMP_Text lvCurrentText = showLevelExp.transform.Find("Lv_current")?.GetComponent<TMP_Text>();
        TMP_Text lvNextText = showLevelExp.transform.Find("Lv_next")?.GetComponent<TMP_Text>();
        Image expProgressFilled = showLevelExp.transform.Find("ExpProgressFilled")?.GetComponent<Image>();
        TMP_Text currentExpText = showLevelExp.transform.Find("CurrentExpText")?.GetComponent<TMP_Text>();
        
        Debug.Log($"[DigFinishPopupManager] UI组件查找结果:");
        Debug.Log($"  - Lv_current: {(lvCurrentText != null ? "找到" : "未找到")}");
        Debug.Log($"  - Lv_next: {(lvNextText != null ? "找到" : "未找到")}");
        Debug.Log($"  - ExpProgressFilled: {(expProgressFilled != null ? "找到" : "未找到")}");
        Debug.Log($"  - CurrentExpText: {(currentExpText != null ? "找到" : "未找到")}");
        
        // 如果ExpProgressFilled未找到，列出所有子对象
        if (expProgressFilled == null)
        {
            Debug.LogWarning("[DigFinishPopupManager] ExpProgressFilled未找到！列出showLevelExp的所有子对象:");
            for (int i = 0; i < showLevelExp.transform.childCount; i++)
            {
                Transform child = showLevelExp.transform.GetChild(i);
                Debug.Log($"  子对象[{i}]: {child.name}");
            }
        }
        
        // 更新当前等级
        if (lvCurrentText != null)
        {
            lvCurrentText.text = $"Lv.{treasure.Level}";
            Debug.Log($"[DigFinishPopupManager] 设置当前等级: Lv.{treasure.Level}");
        }
        
        // 更新下一等级
        if (lvNextText != null)
        {
            lvNextText.text = $"Lv.{treasure.Level + 1}";
            Debug.Log($"[DigFinishPopupManager] 设置下一等级: Lv.{treasure.Level + 1}");
        }
        
        // 获取当前等级的经验值信息
        int currentExp = treasure.GetCurrentLevelExp();
        int expRequired = treasure.GetExpRequiredForNextLevel();
        
        Debug.Log($"[DigFinishPopupManager] 经验值计算: 宝物={treasure.Template?.treasureName}, 等级={treasure.Level}, 总经验={treasure.Exp}");
        Debug.Log($"[DigFinishPopupManager] 当前等级经验: {currentExp}, 下级所需经验: {expRequired}");
        
        // 更新经验值文本显示
        if (currentExpText != null)
        {
            currentExpText.text = $"{currentExp}/{expRequired} EXP";
            Debug.Log($"[DigFinishPopupManager] 设置经验文本: {currentExp}/{expRequired} EXP");
        }
        
        // 更新经验值进度条
        if (expProgressFilled != null)
        {
            float progress = treasure.GetExpProgressForCurrentLevel();
            Debug.Log($"[DigFinishPopupManager] 进度条组件找到，设置前fillAmount: {expProgressFilled.fillAmount}");
            expProgressFilled.fillAmount = progress;
            Debug.Log($"[DigFinishPopupManager] 进度条组件设置后fillAmount: {expProgressFilled.fillAmount}, 设置的progress: {progress}");
            
            // 🔧 使用当前实际稀有度（考虑升阶）
            // 详细调试信息
            var debugExpConfig = TreasureExpManager.Instance?.GetExpConfig();
            if (debugExpConfig != null)
            {
                TreasureRarity currentRarity = treasure.GetCurrentRarity();
                int expForCurrentLevel = debugExpConfig.GetTotalExpRequiredForLevel(currentRarity, treasure.Level);
                int expForNextLevel = debugExpConfig.GetTotalExpRequiredForLevel(currentRarity, treasure.Level + 1);
                int expNeededForNextLevel = expForNextLevel - expForCurrentLevel;
                int currentLevelExp = treasure.Exp - expForCurrentLevel;
                
                Debug.Log($"[DigFinishPopupManager] 进度条详细信息:");
                Debug.Log($"  - 当前等级: {treasure.Level}, 总经验: {treasure.Exp}");
                Debug.Log($"  - 当前等级开始经验: {expForCurrentLevel}");
                Debug.Log($"  - 下一等级开始经验: {expForNextLevel}");
                Debug.Log($"  - 当前等级需要经验: {expNeededForNextLevel}");
                Debug.Log($"  - 当前等级已获得经验: {currentLevelExp}");
                Debug.Log($"  - 计算进度: {currentLevelExp}/{expNeededForNextLevel} = {(float)currentLevelExp/expNeededForNextLevel:F2}");
                Debug.Log($"  - 最终进度: {progress:F2}");
            }
            
            Debug.Log($"[DigFinishPopupManager] 设置进度条: {progress:F2} ({currentExp}/{expRequired})");
        }
    }
    
    // 延迟启动检查升级的协程
    IEnumerator DelayedStartCheckLevelUp(GameObject showLevelExp, TreasureLevelInfo levelInfo, int expGained, int preUpgradeLevel, int realUpgradedLevel)
    {
        Debug.Log($"[DelayedStartCheckLevelUp] 开始延迟启动，等待弹窗激活...");
        
        // 等待弹窗激活
        yield return new WaitForSeconds(0.5f);
        
        Debug.Log($"[DelayedStartCheckLevelUp] 延迟完成，开始检查升级...");
        
        // 启动检查升级协程
        StartCoroutine(CheckLevelUpAfterDelay(showLevelExp, levelInfo, expGained, preUpgradeLevel, realUpgradedLevel));
    }
    
    // 延迟检查升级的协程
    IEnumerator CheckLevelUpAfterDelay(GameObject showLevelExp, TreasureLevelInfo levelInfo, int expGained, int preUpgradeLevel, int realUpgradedLevel)
    {
        Debug.Log($"[CheckLevelUpAfterDelay] 开始延迟检查升级...");
        
        // 等待0.5秒
        yield return new WaitForSeconds(0.5f);
        
        Debug.Log($"[CheckLevelUpAfterDelay] 延迟等待完成，开始更新UI到真实等级...");
        
        // 直接使用真实的升级后等级进行UI更新
        if (realUpgradedLevel > preUpgradeLevel)
        {
            // 宝物升级了，更新UI显示
            Debug.Log($"[CheckLevelUpAfterDelay] 发现升级，开始更新UI...");
            UpdateUIForLevelUp(showLevelExp, preUpgradeLevel, realUpgradedLevel);
            Debug.Log($"宝物 {levelInfo.treasureName} 动态更新UI: {preUpgradeLevel} → {realUpgradedLevel}");
        }
        else
        {
            Debug.Log($"宝物 {levelInfo.treasureName} 未升级，保持原显示: {preUpgradeLevel} = {realUpgradedLevel}");
        }
    }
    
    // 在本次挖掘的宝物中查找指定名称的宝物
    private TreasureInstance FindTreasureInSession(string treasureName)
    {
        foreach (var treasure in dugTreasuresInThisSession)
        {
            if (treasure?.Template?.treasureName == treasureName)
            {
                return treasure;
            }
        }
        return null;
    }
    
    // 从玩家数据中获取宝物的真实当前状态
    private TreasureInstance GetRealTreasureFromPlayerData(string treasureName)
    {
        if (DigManager.Instance?.Player?.Inventory == null)
            return null;
            
        foreach (var treasure in DigManager.Instance.Player.Inventory)
        {
            if (treasure?.Template?.treasureName == treasureName)
            {
                Debug.Log($"[DigFinishPopupManager] 从玩家数据找到宝物: {treasureName}, 等级: {treasure.Level}, 经验: {treasure.Exp}");
                return treasure;
            }
        }
        
        Debug.LogWarning($"[DigFinishPopupManager] 在玩家数据中未找到宝物: {treasureName}");
        return null;
    }
    
    // 从玩家数据中获取宝物的真实当前等级
    private int GetRealCurrentLevel(string treasureName)
    {
        if (DigManager.Instance?.Player?.Inventory == null)
            return 1;
            
        foreach (var treasure in DigManager.Instance.Player.Inventory)
        {
            if (treasure?.Template?.treasureName == treasureName)
            {
                Debug.Log($"[DigFinishPopupManager] 获取真实等级: {treasureName} = {treasure.Level}");
                return treasure.Level;
            }
        }
        
        // 如果没找到，说明是新宝物，等级为1
        Debug.Log($"[DigFinishPopupManager] 未找到宝物，使用默认等级1: {treasureName}");
        return 1;
    }
    
    // 计算升级前的等级（当前等级就是升级前等级）
    private int CalculatePreUpgradeLevel(string treasureName, int expGained)
    {
        if (DigManager.Instance?.Player?.Inventory == null)
            return 1;
            
        foreach (var treasure in DigManager.Instance.Player.Inventory)
        {
            if (treasure?.Template?.treasureName == treasureName)
            {
                // 当前等级就是升级前等级
                int preUpgradeLevel = treasure.Level;
                
                Debug.Log($"[DigFinishPopupManager] 计算升级前等级: {treasureName}, 当前等级: {treasure.Level}, 升级前等级: {preUpgradeLevel}");
                return preUpgradeLevel;
            }
        }
        
        // 如果没找到，说明是新宝物，等级为1
        Debug.Log($"[DigFinishPopupManager] 未找到宝物，使用默认等级1: {treasureName}");
        return 1;
    }
    
    // 更新UI显示升级
    private void UpdateUIForLevelUp(GameObject showLevelExp, int oldLevel, int newLevel)
    {
        TMP_Text lvCurrentText = showLevelExp.transform.Find("Lv_current")?.GetComponent<TMP_Text>();
        TMP_Text lvNextText = showLevelExp.transform.Find("Lv_next")?.GetComponent<TMP_Text>();
        
        Transform plusExpTransform = showLevelExp.transform.Find("+Exp");
        TMP_Text numText = plusExpTransform?.Find("Num")?.GetComponent<TMP_Text>();
        TMP_Text expText = plusExpTransform?.Find("EXP")?.GetComponent<TMP_Text>();
        
        // 更新等级显示：currentLevel = 升级后的等级，nextLevel = 升级后等级 + 1
        if (lvCurrentText != null)
        {
            lvCurrentText.text = $"Lv.{newLevel}";
        }
        
        if (lvNextText != null)
        {
            lvNextText.text = $"Lv.{newLevel + 1}";
        }
        
        // 更新经验值显示为等级提升
        if (numText != null)
        {
            int levelIncrease = newLevel - oldLevel;
            numText.text = $"+{levelIncrease}";
        }
        
        if (expText != null)
        {
            expText.text = "等级";
        }
        
        Debug.Log($"UI更新升级显示: {oldLevel} → {newLevel}, 显示: Lv.{newLevel}, Lv.{newLevel + 1}, +{newLevel - oldLevel}等级");
    }
    
    void SetupLevelUpDisplay(GameObject showLevelExp, TreasureLevelInfo levelInfo)
    {
        if (showLevelExp == null)
            return;
            
        // 延迟更新，确保宝物已经升级完成
        StartCoroutine(DelayedUpdateExpDisplay(showLevelExp, levelInfo.treasureName));
    }
    
    /// <summary>
    /// 延迟更新经验值显示，确保宝物升级完成
    /// </summary>
    private System.Collections.IEnumerator DelayedUpdateExpDisplay(GameObject showLevelExp, string treasureName)
    {
        // 等待更长时间确保宝物升级完成
        yield return new WaitForSeconds(0.1f);
        
        // 从玩家数据中获取宝物的真实当前状态
        var treasure = GetRealTreasureFromPlayerData(treasureName);
        if (treasure == null)
        {
            Debug.LogWarning($"[DigFinishPopupManager] 未找到宝物实例: {treasureName}");
            yield break;
        }
        
        Debug.Log($"[DigFinishPopupManager] 延迟更新经验值显示 - 宝物: {treasureName}, 等级: {treasure.Level}, 总经验: {treasure.Exp}");
        
        // 直接使用DetailPanel_Treasure的UpdateExpDisplay逻辑
        UpdateExpDisplay(showLevelExp, treasure);
    }
    
    /// <summary>
    /// 更新经验值显示（直接复制DetailPanel_Treasure的逻辑）
    /// </summary>
    private void UpdateExpDisplay(GameObject showLevelExp, TreasureInstance treasure)
    {
        if (treasure == null) return;
        
        // 查找UI组件
        TMP_Text lvCurrentText = showLevelExp.transform.Find("Lv_current")?.GetComponent<TMP_Text>();
        TMP_Text lvNextText = showLevelExp.transform.Find("Lv_next")?.GetComponent<TMP_Text>();
        Image expProgressFill = showLevelExp.transform.Find("ExpProgressFilled")?.GetComponent<Image>();
        TMP_Text currentExpText = showLevelExp.transform.Find("CurrentExpText")?.GetComponent<TMP_Text>();
        
        Debug.Log($"[DigFinishPopupManager] 更新经验值显示 - 宝物: {treasure.Template?.treasureName}, 等级: {treasure.Level}, 总经验: {treasure.Exp}");
        
        // 更新当前等级
        if (lvCurrentText != null)
        {
            lvCurrentText.text = $"Lv.{treasure.Level}";
        }
        
        // 更新下一等级
        if (lvNextText != null)
        {
            lvNextText.text = $"Lv.{treasure.Level + 1}";
        }
        
        // 获取当前等级的经验值信息
        int currentExp = treasure.GetCurrentLevelExp();
        int expRequired = treasure.GetExpRequiredForNextLevel();
        
        Debug.Log($"[DigFinishPopupManager] 经验值计算: 宝物={treasure.Template?.treasureName}, 等级={treasure.Level}, 总经验={treasure.Exp}");
        Debug.Log($"[DigFinishPopupManager] 当前等级经验: {currentExp}, 下级所需经验: {expRequired}");
        
        // 更新经验值文本显示
        if (currentExpText != null)
        {
            currentExpText.text = $"{currentExp}/{expRequired} EXP";
        }
        
        // 更新经验值进度条
        if (expProgressFill != null)
        {
            float progress = treasure.GetExpProgressForCurrentLevel();
            expProgressFill.fillAmount = progress;
            
            Debug.Log($"[DigFinishPopupManager] 更新经验值进度: {currentExp}/{expRequired} EXP, 进度: {progress:F2}");
        }
    }
    
    // 保留旧方法用于向后兼容
    void SetupExperienceDisplay(GameObject showLevelExp, TreasureInstance treasure)
    {
        // 使用新的等级显示逻辑
        var levelInfo = GetTreasureLevelInfo(treasure);
        SetupLevelUpDisplay(showLevelExp, levelInfo);
    }

    // 🆕 再挖一块按钮事件（根据货币类型处理）
    void OnNextLandClick()
    {
        if (DigManager.Instance == null || DigManager.Instance.Player == null)
            return;

        var player = DigManager.Instance.Player;
        var landID = DigManager.Instance.CurrentLandGradeID;
        
        // 检查是否有剩余地块
        int remainingCount = player.GetLandCount(landID);
        
        if (remainingCount > 0)
        {
            // 有剩余地块，直接继续
            ProceedToNextLand();
        }
        else
        {
            // 🆕 没有剩余地块，需要购买
            TryBuyLandForNextDig(landID);
        }
    }
    
    // 继续到下一块地
    void ProceedToNextLand()
    {
        if (DigStatusManager.Instance != null)
        {
            // 开始新的地块实例（重要：为幸运值系统标记新地块）
            if (LuckValueManager.Instance != null)
            {
                LuckValueManager.Instance.StartNewLandInstance();
            }
            
            // 关闭弹窗和黑色背景
            gameObject.SetActive(false);
            if (DigStatusManager.Instance.blackBackground != null)
            {
                DigStatusManager.Instance.blackBackground.SetActive(false);
            }
            
            // 调用原有的OnNextLand逻辑
            DigStatusManager.Instance.OnNextLand();
        }
    }
    
    // 关闭按钮事件
    void OnCloseClick()
    {
        // 播放关闭动画
        PlayHideAnimation(() => {
            // 动画完成后执行关闭逻辑
            ExecuteCloseLogic();
        });
    }
    
    /// <summary>
    /// 播放弹窗关闭动画
    /// </summary>
    private void PlayHideAnimation(System.Action onComplete)
    {
        UIAnimationManager.PopupScaleOutWithFade(gameObject, 0.2f, () => {
            onComplete?.Invoke();
        });
    }
    
    /// <summary>
    /// 执行关闭逻辑
    /// </summary>
    private void ExecuteCloseLogic()
    {
        // 退出地块界面时清零幸运值
        DigStatusManager.ClearLuckValueOnExit();
        
        // 隐藏黑色背景
        if (DigStatusManager.Instance != null && DigStatusManager.Instance.blackBackground != null)
        {
            DigStatusManager.Instance.blackBackground.SetActive(false);
        }
        
        // 返回地块购买界面
        SceneManager.LoadScene("地块购买");
    }
    
    /// <summary>
    /// 动态经验显示动画协程
    /// </summary>
    private IEnumerator AnimateExpDisplay(GameObject showLevelExp, TreasureInstance treasure, TreasureUpgradeInfo upgradeInfo)
    {
        // 查找UI组件
        TMP_Text lvCurrentText = showLevelExp.transform.Find("Lv_current")?.GetComponent<TMP_Text>();
        TMP_Text lvNextText = showLevelExp.transform.Find("Lv_next")?.GetComponent<TMP_Text>();
        Image expProgressFilled = showLevelExp.transform.Find("ExpProgressFilled")?.GetComponent<Image>();
        TMP_Text currentExpText = showLevelExp.transform.Find("CurrentExpText")?.GetComponent<TMP_Text>();
        
        if (expProgressFilled == null || currentExpText == null)
        {
            Debug.LogWarning("[DigFinishPopupManager] 关键UI组件未找到，使用静态显示");
            SetupStaticExpDisplay(showLevelExp, treasure);
            yield break;
        }
        
        Debug.Log($"[DigFinishPopupManager] 开始动画 - {upgradeInfo.treasureName}");
        
        // 🔧 使用当前实际稀有度（考虑升阶）
        // 第一步：显示升级前状态
        var expConfig = TreasureExpManager.Instance?.GetExpConfig();
        if (expConfig == null) yield break;
        
        TreasureRarity currentRarity = treasure.GetCurrentRarity();
        
        // 计算升级前的显示信息
        int oldLevelStartExp = expConfig.GetTotalExpRequiredForLevel(currentRarity, upgradeInfo.oldLevel);
        int oldLevelEndExp = expConfig.GetTotalExpRequiredForLevel(currentRarity, upgradeInfo.oldLevel + 1);
        int oldLevelRequiredExp = oldLevelEndExp - oldLevelStartExp;
        int oldCurrentLevelExp = upgradeInfo.oldExp - oldLevelStartExp;
        
        // 确保计算结果合理
        oldCurrentLevelExp = Mathf.Max(0, oldCurrentLevelExp);
        oldLevelRequiredExp = Mathf.Max(1, oldLevelRequiredExp); // 避免除零
        float oldProgress = Mathf.Clamp01((float)oldCurrentLevelExp / oldLevelRequiredExp);
        
        Debug.Log($"[DigFinishPopupManager] 升级前计算:");
        Debug.Log($"  - 升级前总经验: {upgradeInfo.oldExp}");
        Debug.Log($"  - 升级前等级: {upgradeInfo.oldLevel}");
        Debug.Log($"  - 等级开始经验: {oldLevelStartExp}");
        Debug.Log($"  - 等级结束经验: {oldLevelEndExp}");
        Debug.Log($"  - 当前等级经验: {oldCurrentLevelExp}/{oldLevelRequiredExp}");
        Debug.Log($"  - 进度: {oldProgress:F2}");
        
        // 设置初始状态（升级前）
        if (lvCurrentText != null) lvCurrentText.text = $"Lv.{upgradeInfo.oldLevel}";
        if (lvNextText != null) lvNextText.text = $"Lv.{upgradeInfo.oldLevel + 1}";
        currentExpText.text = $"{oldCurrentLevelExp}/{oldLevelRequiredExp} EXP";
        expProgressFilled.fillAmount = oldProgress;
        
        Debug.Log($"[DigFinishPopupManager] 初始状态: Lv.{upgradeInfo.oldLevel}, {oldCurrentLevelExp}/{oldLevelRequiredExp} EXP, 进度:{oldProgress:F2}");
        
        // 等待0.3秒让玩家看到初始状态
        yield return new WaitForSeconds(0.3f);
        
        // 第二步：动画增加经验
        float animationDuration = 1.0f; // 动画持续时间
        float elapsedTime = 0f;
        
        int startExp = oldCurrentLevelExp;
        int targetExp = startExp + upgradeInfo.expGained;
        float startProgress = oldProgress;
        
        // 如果会升级，先动画到满格，然后处理升级
        if (upgradeInfo.hasLevelUp)
        {
            // 第一阶段：动画到当前等级满格
            Debug.Log($"[DigFinishPopupManager] 升级动画第一阶段：填满当前等级");
            while (elapsedTime < animationDuration * 0.6f) // 60%的时间用于填满当前等级
            {
                elapsedTime += Time.deltaTime;
                float t = elapsedTime / (animationDuration * 0.6f);
                
                int currentAnimExp = Mathf.RoundToInt(Mathf.Lerp(startExp, oldLevelRequiredExp, t));
                float currentAnimProgress = Mathf.Lerp(startProgress, 1.0f, t);
                
                currentExpText.text = $"{currentAnimExp}/{oldLevelRequiredExp} EXP";
                expProgressFilled.fillAmount = currentAnimProgress;
                
                yield return null;
            }
            
            // 显示满格状态
            currentExpText.text = $"{oldLevelRequiredExp}/{oldLevelRequiredExp} EXP";
            expProgressFilled.fillAmount = 1.0f;
            
            yield return new WaitForSeconds(0.2f);
            
            // 第二阶段：升级效果
            Debug.Log($"[DigFinishPopupManager] 升级动画第二阶段：显示升级提示");
            currentExpText.text = $"+{upgradeInfo.newLevel - upgradeInfo.oldLevel}等级";
            
            // 更新等级显示
            if (lvCurrentText != null) lvCurrentText.text = $"Lv.{upgradeInfo.newLevel}";
            if (lvNextText != null) lvNextText.text = $"Lv.{upgradeInfo.newLevel + 1}";
            
            yield return new WaitForSeconds(0.5f);
            
            // 第三阶段：重置进度条并显示新等级状态
            Debug.Log($"[DigFinishPopupManager] 升级动画第三阶段：显示新等级经验状态");
            
            // 最后显示新等级的经验状态
            // 重新计算升级后的正确状态
            int newCurrentLevelExp, newExpRequired;
            float newProgress;
            
            // 计算升级后剩余的经验
            var finalExpConfig = TreasureExpManager.Instance?.GetExpConfig();
            if (finalExpConfig != null)
            {
                // 🔧 使用当前实际稀有度（考虑升阶）
                // 计算新等级的经验状态
                int newLevelStartExp = finalExpConfig.GetTotalExpRequiredForLevel(currentRarity, upgradeInfo.newLevel);
                int newLevelEndExp = finalExpConfig.GetTotalExpRequiredForLevel(currentRarity, upgradeInfo.newLevel + 1);
                newExpRequired = newLevelEndExp - newLevelStartExp;
                
                // 升级后剩余的经验 = 总经验 - 新等级开始经验
                newCurrentLevelExp = treasure.Exp - newLevelStartExp;
                newCurrentLevelExp = Mathf.Max(0, newCurrentLevelExp); // 确保不为负数
                
                // 计算进度
                newProgress = newExpRequired > 0 ? Mathf.Clamp01((float)newCurrentLevelExp / newExpRequired) : 0f;
                
                Debug.Log($"[DigFinishPopupManager] 升级后经验重新计算:");
                Debug.Log($"  - 新等级: {upgradeInfo.newLevel}");
                Debug.Log($"  - 宝物总经验: {treasure.Exp}");
                Debug.Log($"  - 新等级开始经验: {newLevelStartExp}");
                Debug.Log($"  - 新等级结束经验: {newLevelEndExp}");
                Debug.Log($"  - 新等级需要经验: {newExpRequired}");
                Debug.Log($"  - 新等级当前经验: {newCurrentLevelExp}");
                Debug.Log($"  - 新等级进度: {newProgress:F2}");
            }
            else
            {
                // 如果配置不可用，使用宝物自带的方法
                newCurrentLevelExp = treasure.GetCurrentLevelExp();
                newExpRequired = treasure.GetExpRequiredForNextLevel();
                newProgress = treasure.GetExpProgressForCurrentLevel();
            }
            
            Debug.Log($"[DigFinishPopupManager] 升级后状态检查:");
            Debug.Log($"  - 宝物当前等级: {treasure.Level}");
            Debug.Log($"  - 宝物总经验: {treasure.Exp}");
            Debug.Log($"  - 当前等级经验: {newCurrentLevelExp}");
            Debug.Log($"  - 下级所需经验: {newExpRequired}");
            Debug.Log($"  - 进度: {newProgress:F2}");
            Debug.Log($"  - upgradeInfo显示的新等级: {upgradeInfo.newLevel}");
            
            // 🔧 使用当前实际稀有度（考虑升阶）
            // 详细验证经验计算
            var debugExpConfig = TreasureExpManager.Instance?.GetExpConfig();
            if (debugExpConfig != null)
            {
                int levelStartExp = debugExpConfig.GetTotalExpRequiredForLevel(currentRarity, treasure.Level);
                int levelEndExp = debugExpConfig.GetTotalExpRequiredForLevel(currentRarity, treasure.Level + 1);
                int levelRequiredExp = levelEndExp - levelStartExp;
                int calculatedCurrentExp = treasure.Exp - levelStartExp;
                
                Debug.Log($"[DigFinishPopupManager] 经验计算验证:");
                Debug.Log($"  - 等级{treasure.Level}开始经验: {levelStartExp}");
                Debug.Log($"  - 等级{treasure.Level + 1}开始经验: {levelEndExp}");
                Debug.Log($"  - 等级{treasure.Level}需要经验: {levelRequiredExp}");
                Debug.Log($"  - 计算当前等级经验: {calculatedCurrentExp} (总经验{treasure.Exp} - 开始经验{levelStartExp})");
                Debug.Log($"  - GetCurrentLevelExp()返回: {newCurrentLevelExp}");
                Debug.Log($"  - GetExpRequiredForNextLevel()返回: {newExpRequired}");
            }
            
            currentExpText.text = $"{newCurrentLevelExp}/{newExpRequired} EXP";
            expProgressFilled.fillAmount = newProgress;
            
            Debug.Log($"[DigFinishPopupManager] 升级完成: Lv.{upgradeInfo.newLevel}, {newCurrentLevelExp}/{newExpRequired} EXP, 进度:{newProgress:F2}");
        }
        else
        {
            // 没有升级，直接动画增加经验
            // 计算最终的当前等级经验（仍在同一等级内）
            int finalCurrentLevelExp = oldCurrentLevelExp + upgradeInfo.expGained;
            float finalProgress = Mathf.Clamp01((float)finalCurrentLevelExp / oldLevelRequiredExp);
            
            Debug.Log($"[DigFinishPopupManager] 无升级动画:");
            Debug.Log($"  - 开始经验: {startExp}/{oldLevelRequiredExp}");
            Debug.Log($"  - 获得经验: {upgradeInfo.expGained}");
            Debug.Log($"  - 最终经验: {finalCurrentLevelExp}/{oldLevelRequiredExp}");
            Debug.Log($"  - 最终进度: {finalProgress:F2}");
            
            while (elapsedTime < animationDuration)
            {
                elapsedTime += Time.deltaTime;
                float t = elapsedTime / animationDuration;
                
                int currentAnimExp = Mathf.RoundToInt(Mathf.Lerp(startExp, finalCurrentLevelExp, t));
                float currentAnimProgress = Mathf.Lerp(startProgress, finalProgress, t);
                
                currentExpText.text = $"{currentAnimExp}/{oldLevelRequiredExp} EXP";
                expProgressFilled.fillAmount = currentAnimProgress;
                
                yield return null;
            }
            
            // 确保最终状态正确
            currentExpText.text = $"{finalCurrentLevelExp}/{oldLevelRequiredExp} EXP";
            expProgressFilled.fillAmount = finalProgress;
            
            Debug.Log($"[DigFinishPopupManager] 经验增加完成: {finalCurrentLevelExp}/{oldLevelRequiredExp} EXP, 进度:{finalProgress:F2}");
        }
        
        Debug.Log($"[DigFinishPopupManager] 动画完成 - {upgradeInfo.treasureName}");
    }
    
    /// <summary>
    /// 🆕 尝试购买地块以继续挖掘（根据货币类型）
    /// </summary>
    void TryBuyLandForNextDig(string landID)
    {
        var landConfig = GetLandConfigData(landID);
        if (landConfig == null)
        {
            Debug.LogError($"[DigFinishPopupManager] 未找到地块配置: {landID}");
            return;
        }
        
        int price = landConfig.price;
        var player = DigManager.Instance.Player;
        
        // 特殊处理：0价格地块（免费）
        if (price == 0)
        {
            Debug.Log($"[DigFinishPopupManager] 免费地块{landID}，直接进入下一块");
            CompletePurchaseAndProceed(landConfig, "免费");
            return;
        }
        
        // 根据货币类型检查并扣除
        bool canAfford = false;
        string currencyName = "";
        
        if (landConfig.currencyType == GameConfig.CurrencyType.Gold)
        {
            // 金币购买
            canAfford = player.Gold >= price;
            currencyName = "金币";
        }
        else // LandDeed
        {
            // 地契购买
            int landDeedOwned = ItemManager.Instance != null ? ItemManager.Instance.GetItemQuantity(1) : 0;
            canAfford = landDeedOwned >= price;
            currencyName = "地契";
        }
        
        if (canAfford)
        {
            // 货币足够，直接购买
            if (landConfig.currencyType == GameConfig.CurrencyType.Gold)
            {
                player.Gold -= price;
                Debug.Log($"[DigFinishPopupManager] 使用{price}金币购买地块");
            }
            else
            {
                ItemManager.Instance.RemoveItem(1, price);
                Debug.Log($"[DigFinishPopupManager] 使用{price}地契购买地块");
            }
            
            CompletePurchaseAndProceed(landConfig, $"{FormatNumber(price)}{currencyName}");
        }
        else
        {
            // 货币不足，显示观看广告弹窗
            ShowWatchAdPopup(landConfig);
        }
    }
    
    /// <summary>
    /// 🆕 完成购买并继续挖掘（新版本）
    /// </summary>
    void CompletePurchaseAndProceed(GameConfig.LandGradeConfig landConfig, string purchaseMethod)
    {
        // 增加地块拥有数量
        DigManager.Instance.Player.AddLandCount(landConfig.landID, 1);
        
        DigManager.Instance.SavePlayerData();
        DigManager.Instance.NotifyPlayerDataChanged();
        
        // 继续挖掘
        ProceedToNextLand();
        
        Debug.Log($"[DigFinishPopupManager] 购买了{landConfig.landName}地块，消费：{purchaseMethod}");
    }
    
    /// <summary>
    /// 🆕 显示观看广告弹窗（货币不足时）
    /// </summary>
    void ShowWatchAdPopup(GameConfig.LandGradeConfig landConfig)
    {
        if (watchAdPopup == null)
        {
            Debug.LogError("[DigFinishPopupManager] watchAdPopup未设置！请在Inspector中指定");
            // 回退：直接返回地块选择界面
            OnExitToLandSelectClick();
            return;
        }
        
        // 设置弹窗中的地块名称
        if (adPopupLandNameText != null)
        {
            adPopupLandNameText.text = $"是否观看广告来获取 {landConfig.landName} x5？";
        }
        
        // 显示弹窗
        watchAdPopup.SetActive(true);
        
        Debug.Log($"[DigFinishPopupManager] 显示观看广告弹窗: {landConfig.landName}");
    }
    
    /// <summary>
    /// 🆕 观看广告按钮点击（获取地块x5）
    /// </summary>
    void OnWatchAdForLandClick()
    {
        var landID = DigManager.Instance?.CurrentLandGradeID;
        if (string.IsNullOrEmpty(landID))
        {
            Debug.LogError("[DigFinishPopupManager] CurrentLandGradeID为空");
            return;
        }
        
        Debug.Log($"[DigFinishPopupManager] 点击观看广告按钮，地块: {landID}");
        
        // TODO: 🔥 接入广告API
        // 广告观看成功后的回调中执行以下代码：
        // OnAdWatchedSuccessfully(landID);
        
        // 临时测试代码（编辑器中模拟广告观看成功）
        #if UNITY_EDITOR
        Debug.Log("[DigFinishPopupManager] 【编辑器测试】模拟广告观看成功");
        OnAdWatchedSuccessfully(landID);
        #else
        // 生产环境：需要接入真实的广告SDK
        Debug.LogWarning("[DigFinishPopupManager] 广告API未接入，请在此处调用广告SDK");
        #endif
    }
    
    /// <summary>
    /// 🆕 广告观看成功回调
    /// </summary>
    void OnAdWatchedSuccessfully(string landID)
    {
        // 给玩家5个地块
        DigManager.Instance.Player.AddLandCount(landID, 5);
        
        DigManager.Instance.SavePlayerData();
        DigManager.Instance.NotifyPlayerDataChanged();
        
        // 关闭广告弹窗
        if (watchAdPopup != null)
        {
            watchAdPopup.SetActive(false);
        }
        
        // 继续挖掘第一个地块
        ProceedToNextLand();
        
        var landConfig = GetLandConfigData(landID);
        string landName = landConfig != null ? landConfig.landName : landID;
        Debug.Log($"[DigFinishPopupManager] 观看广告成功，获得 {landName} x5");
    }
    
    /// <summary>
    /// 🆕 退出到地块选择界面按钮点击
    /// </summary>
    void OnExitToLandSelectClick()
    {
        Debug.Log("[DigFinishPopupManager] 退出到地块选择界面");
        
        // 退出地块界面时清零幸运值
        DigStatusManager.ClearLuckValueOnExit();
        
        // 关闭所有弹窗
        if (watchAdPopup != null)
            watchAdPopup.SetActive(false);
        gameObject.SetActive(false);
        if (DigStatusManager.Instance != null && DigStatusManager.Instance.blackBackground != null)
            DigStatusManager.Instance.blackBackground.SetActive(false);
        
        // 返回地块购买界面
        SceneManager.LoadScene("地块购买");
    }
    
    /// <summary>
    /// 🆕 获取地块配置数据
    /// </summary>
    GameConfig.LandGradeConfig GetLandConfigData(string landID)
    {
        // 通过GameConfigManager获取GameConfig实例
        if (GameConfigManager.Instance != null && GameConfigManager.Instance.gameConfig != null)
        {
            return GameConfigManager.Instance.gameConfig.GetLandGradeConfig(landID);
        }
        return null;
    }
    
    /// <summary>
    /// 🆕 格式化数字显示
    /// </summary>
    string FormatNumber(int number)
    {
        if (number >= 1000000)
        {
            return $"{number / 1000000}百万";
        }
        else if (number >= 10000)
        {
            return $"{number / 10000}万";
        }
        else if (number >= 1000)
        {
            return $"{number / 1000}千";
        }
        else
        {
            return number.ToString();
        }
    }
}
