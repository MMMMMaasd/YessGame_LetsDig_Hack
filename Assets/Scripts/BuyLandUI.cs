using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;
using ItemSystem;

public class BuyLandUI : MonoBehaviour
{
    // 重要存储字段
    private List<GameConfig.LandGradeConfig> landConfigs;   // 存放从 GameConfig 中获取的当前所有地块实例
    private GameConfig.LandGradeConfig currentLandGradeConfig;   // 存放当前选中的LandGradeConfig
    private List<GameObject> generatedLandOptions = new List<GameObject>();
    
    [Header("自动生成设置")]
    public GameObject selectLandUIPrefab;  // SelectLandUI预制体
    public Transform landOptionsContent;   // LandOptions的content
    public Button GoBack;
    
    [Header("UI显示")]
    public TMP_Text goldText;
    public TMP_Text ingotText;      // 元宝显示
    public TMP_Text landDeedText;   // 地契显示
    
    [Header("地块详情弹窗")]
    public GameObject landDetailPanel;
    public Image landIcon;
    public TMP_Text landNameText;
    public TMP_Text priceText;            // 🆕 价格数字显示
    public Image priceIcon;               // 🆕 价格货币图标显示
    public TMP_Text landOwnedText;
    public GameObject TreasureProbSingleItem; // 单个宝物爆率Panel
    public GameObject TreasureProbPanelContent; // 宝物爆率Panel
    public Button buyButton;
    public Button digButton;
    public Button closeButton;
    
    [Header("地块经验显示")]
    public LandExpUI landExpUI;           // 地块经验UI组件
    
    
    [Header("一键开启功能")]
    public GameObject batchDigPopupPrefab;        // 一键开启弹窗Prefab
    public Button batchDigButton;                 // 一键开启按钮
    private BatchDigPopup batchDigPopupInstance;  // 弹窗实例
    
    

    void Start()
    {
        if (GoBack != null) GoBack.onClick.AddListener(GoBackToMain);
        
        if (buyButton != null) buyButton.onClick.AddListener(OnBuyLand);  // 🆕 简化为直接购买
        if (digButton != null) digButton.onClick.AddListener(OnDigLand);
        if (closeButton != null) closeButton.onClick.AddListener(OnCloseDetail);

        // 🆕 一键开启按钮事件
        if (batchDigButton != null) batchDigButton.onClick.AddListener(OnBatchDigButtonClick);

        StartCoroutine(WaitForDigManagerAndGenerateLandOptions());
    }
    
    void OnEnable()
    {
        // 🔧 新增：每次界面激活时确保地块解锁状态正确
        StartCoroutine(RefreshLandUnlockStatusOnEnable());
    }
    
    /// <summary>
    /// 界面激活时刷新地块解锁状态
    /// </summary>
    System.Collections.IEnumerator RefreshLandUnlockStatusOnEnable()
    {
        // 🔧 简化：只在已有地块选项时才刷新解锁状态
        if (generatedLandOptions.Count == 0)
        {
            Debug.Log("[BuyLandUI] 还没有生成地块选项，跳过OnEnable刷新");
            yield break;
        }
        
        // 等待必要组件初始化
        while (DigManager.Instance == null || DigManager.Instance.Player == null)
            yield return null;
        
        // 🔧 修复：直接刷新解锁状态，不依赖RankManager
        Debug.Log("[BuyLandUI] OnEnable刷新地块解锁状态");
        RefreshGeneratedLandOptions();
        
        Debug.Log("[BuyLandUI] OnEnable地块解锁状态刷新完成");
    }

    private void Update()
    {
        RefreshCurrencyDisplay();
        
        // 实时更新购买按钮状态
        if (currentLandGradeConfig != null && buyButton != null)
        {
            UpdateBuyButtonState();
        }
    }

    void GetCurrentLandGradeConfigsFromGameConfig()
    {
        if (GameConfigManager.Instance == null)
        {
            Debug.LogError("GameConfigManager未找到！");
            return;
        }
        
        if (GameConfigManager.Instance.gameConfig == null)
        {
            Debug.LogError("GameConfigManager中的gameConfig配置实例丢失！");
            return;
        }
        
        // 在这里，所有的地块配置信息
        // 流入：
        // ↓
        // landConfigs
        landConfigs = GameConfigManager.Instance.gameConfig.landGradeConfigs;
        
        if (landConfigs == null || landConfigs.Count <= 1)
            Debug.LogError("GameConfig 游戏配置中的 LandGradeConfigs 未从 Resource 文件夹中正确读取");
    }
    
    // 自动生成地块选项
    void GenerateLandOptions()
    {
        Debug.Log("[BuyLandUI] 开始生成地块选项");
        
        // 清理之前生成的选项
        ClearGeneratedOptions();
        
        if (selectLandUIPrefab == null || landOptionsContent == null)
        {
            Debug.LogError("SelectLandUI预制体或landOptionsContent未设置！");
            return;
        }

        // 加载地块配置信息
        GetCurrentLandGradeConfigsFromGameConfig();
        
        if (landConfigs == null)
        {
            Debug.LogError("[BuyLandUI] landConfigs为null，无法生成地块选项");
            return;
        }
        
        Debug.Log($"[BuyLandUI] 找到 {landConfigs.Count} 个地块配置");
        
        foreach (var landConfig in landConfigs)
        {
            if (landConfig == null)
            {
                Debug.LogWarning("[BuyLandUI] 跳过空的landConfig");
                continue;
            }
            
            Debug.Log($"[BuyLandUI] 生成地块选项: {landConfig.landName} (ID: {landConfig.landID})");
            
            GameObject landOption = Instantiate(selectLandUIPrefab, landOptionsContent);
            generatedLandOptions.Add(landOption);
            
            // 设置地块选项的UI组件
            SetupLandOptionUI(landOption, landConfig);
        }
        
        Debug.Log($"[BuyLandUI] 地块选项生成完成，共生成 {generatedLandOptions.Count} 个");
    }
    
    // 设置地块选项的UI组件
    void SetupLandOptionUI(GameObject landOption, GameConfig.LandGradeConfig landConfig)
    {
        // 获取UI组件引用
        var titleText = landOption.transform.Find("Title")?.GetComponent<TMP_Text>();
        var landIconImage = landOption.transform.Find("landIcon")?.GetComponent<Image>();
        var landIconBackImage = landOption.transform.Find("landIcon_backimage")?.GetComponent<Image>();
        var priceText = landOption.transform.Find("Cost_Text")?.GetComponent<TMP_Text>(); // 🆕 重命名为priceText（通用价格文本）
        var priceIconImage = landOption.transform.Find("Currency_Icon")?.GetComponent<Image>();
        var ownNumberUI = landOption.transform.Find("ownNumber_UI")?.gameObject;
        var ownNumberText = landOption.transform.Find("ownNumber_UI/ownNumber_Text")?.GetComponent<TMP_Text>();
        var button = landOption.GetComponent<Button>();
        
        var lock_blackscreen = landOption.transform.Find("Lock_Blackscreen").gameObject;
        
        if (titleText != null)
        {
            titleText.text = $"{landConfig.landName}";
        }
        
        // 🆕 使用addressables异步加载icon和background
        if (landIconImage != null)
        {
            // 从ConfigManager获取LandConfig数据
            var landConfigData = ConfigSystem.ConfigManager.Instance?.GetLandConfig(landConfig.landID);
            if (landConfigData != null)
            {
                landConfigData.LoadIcon((sprite) => {
                    if (landIconImage != null)
                    {
                        landIconImage.sprite = sprite;
                    }
                });
            }
        }
        
        if (landIconBackImage != null)
        {
            // 从ConfigManager获取LandConfig数据
            var landConfigData = ConfigSystem.ConfigManager.Instance?.GetLandConfig(landConfig.landID);
            if (landConfigData != null && !string.IsNullOrEmpty(landConfigData.BackgroundPath))
            {
                landConfigData.LoadBackground((sprite) => {
                    if (landIconBackImage != null)
                    {
                        landIconBackImage.sprite = sprite;
                        landIconBackImage.gameObject.SetActive(sprite != null);
                        if (sprite != null)
                        {
                            landIconBackImage.color = Color.white;
                        }
                    }
                });
            }
            else
            {
                landIconBackImage.gameObject.SetActive(false);
            }
        }
        
        // 🆕 显示价格数字和货币图标
        if (priceText != null)
        {
            priceText.text = FormatNumber(landConfig.price);
            priceText.gameObject.SetActive(true);
        }
        
        // 🆕 加载并显示货币图标
        
        if (priceIconImage != null)
        {
            LoadCurrencyIcon(priceIconImage, landConfig.currencyType);
        }

        // 检查玩家是否拥有该地块
        int ownedCount = GetLandOwnedCount(landConfig.landID);
        if (ownNumberUI != null)
        {
            ownNumberUI.SetActive(ownedCount > 0);
            if (ownedCount > 0 && ownNumberText != null)
            {
                ownNumberText.text = ownedCount.ToString();
            }
        }
        
        // 🔧 新增：检查地块是否解锁
        bool isUnlocked = IsLandUnlocked(landConfig.landID);
        
        // 绑定按钮点击事件
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            
            if (isUnlocked)
            {
                // 解锁状态：正常点击显示详情
                button.onClick.AddListener(() => ShowLandDetail(landConfig));
                button.interactable = true;
            }
            else
            {
                // 未解锁状态：显示解锁提示
                button.onClick.AddListener(() => ShowUnlockHint(landConfig));
                button.interactable = true; // 保持可点击以显示提示
            }
        }
        
        // 🔧 新增：视觉上表示未解锁状态
        if (!isUnlocked)
        {
            if (lock_blackscreen != null)
            {
                lock_blackscreen.SetActive(true);
            }
            
            // 将地块图标变灰
            if (landIconImage != null)
            {
                landIconImage.color = Color.gray;
            }
            
            // 价格文字变灰
            if (priceText != null)
            {
                priceText.color = Color.gray;
            }
        }
        else
        {
            if (lock_blackscreen != null)
            {
                lock_blackscreen.SetActive(false);
            }
            
            // 确保解锁地块的颜色正常
            if (landIconImage != null)
            {
                landIconImage.color = Color.white;
            }
            if (priceText != null)
            {
                priceText.color = Color.black;
            }
        }
    }
    
    // 清理生成的选项
    void ClearGeneratedOptions()
    {
        foreach (var option in generatedLandOptions)
        {
            if (option != null)
            {
                DestroyImmediate(option);
            }
        }
        generatedLandOptions.Clear();
    }

    System.Collections.IEnumerator WaitForDigManagerAndGenerateLandOptions()
    {
        // 等待DigManager和Player初始化
        while (DigManager.Instance == null || DigManager.Instance.Player == null)
            yield return null;
        
        Debug.Log("[BuyLandUI] DigManager和Player已初始化");
        
        // 🔧 修复：简化初始化，不依赖RankManager
        Debug.Log("[BuyLandUI] 开始初始化地块解锁状态");
        EnsureLandUnlockStatusInitialized();
        
        GenerateLandOptions();
        RefreshUIandLandOptions();
    }
    
    /// <summary>
    /// 确保地块解锁状态已正确初始化（基于PlayerData）
    /// </summary>
    void EnsureLandUnlockStatusInitialized()
    {
        var player = DigManager.Instance?.Player;
        
        if (player == null)
        {
            Debug.LogWarning("[BuyLandUI] Player为空，无法检查地块解锁状态");
            return;
        }
        
        Debug.Log($"[BuyLandUI] 当前官爵ID: {player.CurrentRankID}");
        Debug.Log($"[BuyLandUI] 当前解锁地块数量: {player.UnlockedLandIDs?.Count ?? 0}");
        
        // ✅ 修复：如果UnlockedLandIDs为空，从配置表读取布衣官爵的默认地块
        if (player.UnlockedLandIDs == null || player.UnlockedLandIDs.Count == 0)
        {
            Debug.Log("[BuyLandUI] 地块解锁列表为空，从配置表读取布衣官爵地块");
            
            if (player.UnlockedLandIDs == null)
                player.UnlockedLandIDs = new List<string>();
            
            // ✅ 从配置表读取
            var lands = RankSystem.RankManager.GetUnlockedLandsFromConfig(player.CurrentRankID);
            if (lands.Count > 0)
            {
                player.UnlockedLandIDs.AddRange(lands);
                DigManager.Instance.SavePlayerData();
                Debug.Log($"[BuyLandUI] 从配置读取地块解锁: {player.UnlockedLandIDs.Count}个");
            }
            else
            {
                Debug.LogError("[BuyLandUI] 无法从配置表读取地块！");
            }
        }
        
        Debug.Log($"[BuyLandUI] 最终解锁地块列表: [{string.Join(", ", player.UnlockedLandIDs)}]");
    }

    public void RefreshUIandLandOptions()
    {
        if (goldText != null && DigManager.Instance != null && DigManager.Instance.Player != null)
            goldText.text = $"{DigManager.Instance.Player.Gold}";
            
        // 刷新生成的地块选项
        RefreshGeneratedLandOptions();
        
        // 不再自动显示第一个地块详情，等待玩家点击选择
    }

    /// <summary>
    /// 刷新所有货币显示（金币、元宝、地契）
    /// </summary>
    void RefreshCurrencyDisplay()
    {
        if (DigManager.Instance != null && DigManager.Instance.Player != null)
        {
            var player = DigManager.Instance.Player;
            
            // 更新主界面货币显示
            if (goldText != null)
            {
                goldText.text = NumberFormatter.FormatNumber(player.Gold);
            }
            
            if (ingotText != null)
            {
                ingotText.text = NumberFormatter.FormatNumber(player.Ingots);
            }
            
            if (landDeedText != null && ItemManager.Instance != null)
            {
                int landDeedCount = ItemManager.Instance.GetItemQuantity(1);
                landDeedText.text = NumberFormatter.FormatNumber(landDeedCount);
            }
            
            // 详情弹窗不显示玩家货币，只显示购买需求
            // 购买需求在ShowLandDetail中更新
        }
    }
    
    // 刷新生成的地块选项
    void RefreshGeneratedLandOptions()
    {
        GetCurrentLandGradeConfigsFromGameConfig();
        // landConfigs更新了
        
        for (int i = 0; i < generatedLandOptions.Count && i < landConfigs.Count; i++)
        {
            var landOption = generatedLandOptions[i];
            var landConfig = landConfigs[i];
            
            if (landOption != null)
            {
                SetupLandOptionUI(landOption, landConfig);
            }
        }
    }

    GameConfig.LandGradeConfig GetLocalLandConfigFromID(string landID)
    {
        GameConfig.LandGradeConfig config = null;
        if (landConfigs != null && landConfigs.Count > 0)
        {
            foreach (var land in landConfigs)
            {
                if (land.landID == landID)
                    config = land;
            }

            if (config != null)
            {
                return config;
            }
            else
            {
                Debug.LogWarning($"BuyLandUI：未找到ID为{landID}的地块");
                return null;
            }
        }
        else
        {
            Debug.LogError("BuyLandUI：本脚本中的landConfigs未扒取/丢失，或者landConfig List中没有元素");
            return null;
        }
    }


    /// <summary>
    /// 格式化数字显示（千、万、十万等）
    /// </summary>
    /// <param name="number">要格式化的数字</param>
    /// <returns>格式化后的字符串</returns>
    string FormatNumber(int number)
    {
        if (number >= 100000000) // 1亿以上
        {
            int yi = number / 100000000;
            return $"{yi}亿";
        }
        else if (number >= 10000000) // 1千万以上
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
    /// 检查地块是否已解锁（直接从PlayerData读取）
    /// </summary>
    bool IsLandUnlocked(string landId)
    {
        var player = DigManager.Instance?.Player;
        if (player == null)
        {
            Debug.LogWarning($"[BuyLandUI] Player数据为空，默认锁定地块: {landId}");
            return false;
        }
        
        // ✅ 修复：直接从PlayerData.UnlockedLandIDs检查
        if (player.UnlockedLandIDs != null && player.UnlockedLandIDs.Contains(landId))
        {
            return true;
        }
        
        // ✅ 移除硬编码备用逻辑：UnlockedLandIDs应在前面已初始化
        // 如果为空，说明初始化失败，应该返回false
        if (player.UnlockedLandIDs == null || player.UnlockedLandIDs.Count == 0)
        {
            Debug.LogError($"[BuyLandUI] UnlockedLandIDs为空！地块{landId}默认锁定");
        }
        
        return false;
    }
    
    /// <summary>
    /// 显示未解锁提示
    /// </summary>
    void ShowUnlockHint(GameConfig.LandGradeConfig landConfig)
    {
        var player = DigManager.Instance?.Player;
        if (player == null) return;
        
        var rankManager = RankSystem.RankManager.Instance;
        if (rankManager == null) return;
        
        // 找到解锁该地块需要的最低官爵
        string requiredRankName = "未知官爵";
        for (int rankId = player.CurrentRankID + 1; rankId <= 10; rankId++) // 假设最多10个官爵
        {
            var rankConfig = rankManager.GetRankConfig(rankId);
            if (rankConfig != null)
            {
                var unlockedLands = ParseUnlockedLands(rankConfig.UnlockedLands);
                if (unlockedLands.Contains(landConfig.landID))
                {
                    requiredRankName = rankConfig.DisplayName;
                    break;
                }
            }
        }
        
        Debug.Log($"[BuyLandUI] 地块未解锁: {landConfig.landName}，需要官爵: {requiredRankName}");
        
        // 这里可以显示一个提示UI，暂时用Debug.Log
        // TODO: 添加UI提示弹窗
    }
    
    /// <summary>
    /// 解析解锁地块字符串（与RankManager中的方法一致）
    /// </summary>
    private List<string> ParseUnlockedLands(string unlockedLandsStr)
    {
        var result = new List<string>();
        
        if (string.IsNullOrEmpty(unlockedLandsStr))
            return result;
        
        var landIds = unlockedLandsStr.Split(';');
        foreach (var landId in landIds)
        {
            var trimmedId = landId.Trim();
            if (!string.IsNullOrEmpty(trimmedId))
            {
                result.Add(trimmedId);
            }
        }
        
        return result;
    }
    
    /// <summary>
    /// 获取地契价格（仅数字）
    /// </summary>
    int GetLandDeedPrice(int price)
    {
        return price;
    }
    
    string FormatPrice(int price)
    {
        // 地契价格显示
        string landDeedPrice;
        if (price >= 10000)
        {
            int wan = price / 10000;
            landDeedPrice = $"{wan}万地契";
        }
        else
        {
            landDeedPrice = $"{price}地契";
        }
        
        // 检查玩家地契数量，如果不足则显示元宝价格
        int landDeedOwned = ItemManager.Instance != null ? ItemManager.Instance.GetItemQuantity(1) : 0;
        if (landDeedOwned < price)
        {
            int ingotPrice = price * 10;
            string ingotPriceText;
            if (ingotPrice >= 10000)
            {
                int wan = ingotPrice / 10000;
                ingotPriceText = $"{wan}万元宝";
            }
            else
            {
                ingotPriceText = $"{ingotPrice}元宝";
            }
            return $"{landDeedPrice}\n或 {ingotPriceText}";
        }
        
        return landDeedPrice;
    }
    
    /// <summary>
    /// 🆕 更新购买按钮状态和文本（基于货币类型）
    /// </summary>
    void UpdateBuyButtonState()
    {
        if (currentLandGradeConfig == null || buyButton == null) return;
        
        bool canBuy = false;
        
        // 根据货币类型检查是否可购买
        if (currentLandGradeConfig.price == 0)
        {
            canBuy = true; // 免费地块总是可购买
        }
        else if (currentLandGradeConfig.currencyType == GameConfig.CurrencyType.Gold)
        {
            // 金币购买：检查金币是否足够
            canBuy = DigManager.Instance.Player.Gold >= currentLandGradeConfig.price;
        }
        else // LandDeed
        {
            // 地契购买：检查地契是否足够
            int landDeedOwned = ItemManager.Instance != null ? ItemManager.Instance.GetItemQuantity(1) : 0;
            canBuy = landDeedOwned >= currentLandGradeConfig.price;
        }
        
        buyButton.interactable = canBuy;
        
        // 购买按钮始终显示"购买"
        var buyButtonText = buyButton.GetComponentInChildren<TMP_Text>();
        if (buyButtonText != null)
        {
            buyButtonText.text = "购买";
        }
    }
    
    
    
    // 这里要重新写：不能靠枚举，而是读取Player数据，可能有一个玩家拥有的地块Dictionary<地块ID，数量>，读那个
    // 已经修改完成：使用List<string,int>存储玩家地块拥有数量
    
    int GetLandOwnedCount(string landID)
    {
        if (DigManager.Instance != null && DigManager.Instance.Player != null)
        {
            return DigManager.Instance.Player.GetLandCount(landID);
        }
        return 0;
    }
    
    void ShowLandDetail(GameConfig.LandGradeConfig landGradeConfig)
    {
        currentLandGradeConfig = landGradeConfig;
        
        if (landDetailPanel != null)
        {
            landDetailPanel.SetActive(true);
            
            // 设置地块信息
            if (landNameText != null)
            {
                landNameText.text = $"{currentLandGradeConfig.landName}";
            }
            
            // 🆕 显示价格数字
            if (priceText != null)
            {
                priceText.text = FormatNumber(currentLandGradeConfig.price);
            }
            
            // 🆕 加载并显示货币图标
            if (priceIcon != null)
            {
                LoadCurrencyIcon(priceIcon, currentLandGradeConfig.currencyType);
            }
                
            if (landOwnedText != null)
            {
                int ownedCount = GetLandOwnedCount(currentLandGradeConfig.landID);
                landOwnedText.text = $"{ownedCount}";
            }
            
            // 🆕 更新地块经验显示
            if (landExpUI != null)
            {
                landExpUI.SetDisplayMode(true, true); // 显示详细信息和加成信息
                landExpUI.UpdateLandExpDisplay(currentLandGradeConfig.landID);
                Debug.Log($"[BuyLandUI] 更新地块 {currentLandGradeConfig.landID} 的经验显示");
            }
            
            // 设置宝物概率信息（应用黄道吉日修正）
            if (TreasureProbPanelContent != null && TreasureProbSingleItem != null)
            {
                foreach (Transform child in TreasureProbPanelContent.transform)
                {
                    if (child.GetComponent(typeof(TMP_Text)) == null)
                        Destroy(child.gameObject);
                }
                
                // 获取修正后的概率配置
                Debug.Log($"[BuyLandUI] ========== 地块购买界面概率显示 ==========");
                Debug.Log($"[BuyLandUI] 地块: {landGradeConfig.landName}");
                
                // 🆕 使用统一概率系统获取最终概率（包含所有加成）
                var (treasureDrops, itemDrops) = UnifiedProbabilitySystem.CalculateFinalProbabilities(landGradeConfig, landGradeConfig.landID);
                
                // 合并宝物和物品显示（如果需要在同一个面板显示）
                List<GameConfig.TreasureDropConfig> dropsToUse = treasureDrops;
                
                Debug.Log($"[BuyLandUI] 创建UI显示项...");
                foreach (var treasureDrop in dropsToUse)
                {
                    // 确保宝物已解析
                    if (treasureDrop.treasure == null && !string.IsNullOrEmpty(treasureDrop.treasureID))
                    {
                        treasureDrop.ResolveTreasure();
                    }
                    
                    if (treasureDrop.treasure != null)
                    {
                        GameObject item = Instantiate(TreasureProbSingleItem, TreasureProbPanelContent.transform);
                        var itemScript = item.GetComponent<TreasureProbSingleItem>();
                        itemScript.SetItem(treasureDrop.treasure, treasureDrop.probability);
                        Debug.Log($"[BuyLandUI]   创建UI项: {treasureDrop.treasure.treasureName} - {treasureDrop.probability * 100:F2}%");
                    }
                    else
                    {
                        Debug.LogWarning($"[BuyLandUI]   跳过无效宝物配置: treasureID={treasureDrop.treasureID}");
                    }
                }
                Debug.Log($"[BuyLandUI] ========== 地块购买界面概率显示完成 ==========");
            }
            else
            {
                Debug.LogError("BuyLandUI：宝物爆率panel或item prefab未找到");
            }
            
            // 设置地块图标
            if (landIcon != null)
            {
                // 🆕 使用addressables加载icon
                var landConfigData = ConfigSystem.ConfigManager.Instance?.GetLandConfig(currentLandGradeConfig.landID);
                if (landConfigData != null)
                {
                    landConfigData.LoadIcon((sprite) => {
                        if (landIcon != null)
                        {
                            landIcon.sprite = sprite;
                        }
                    });
                }
            }
            
            // 设置按钮状态
            if (buyButton != null)
            {
                UpdateBuyButtonState();
            }
            
            if (digButton != null)
            {
                int ownedCount = GetLandOwnedCount(currentLandGradeConfig.landID);
                digButton.interactable = ownedCount > 0;
                digButton.GetComponentInChildren<TMP_Text>().text = "开挖";
            }
            
        }
    }

    
    //string GetLandRarityText(LandGrade grade)
    //{
    //    switch (grade)
    //    {
    //        case LandGrade.D: return "普通";
    //        case LandGrade.C: return "稀有";
    //        case LandGrade.B: return "史诗";
    //        case LandGrade.A: return "传说";
    //        case LandGrade.S: return "神话";
    //        case LandGrade.SSS: return "至尊";
    //        default: return "未知";
    //    }
    //}
    
    Sprite GetLandIconFromConfig(string landID)
    {
        if (GameConfigManager.Instance != null && GameConfigManager.Instance.gameConfig != null)
        {
            var config = GameConfigManager.Instance.gameConfig.GetLandGradeConfig(landID);
            if (config != null && config.landIcon != null)
            {
                return config.landIcon;
            }
        }
        return null;
    }
    
    string GetLandProbabilities(string landID)
    {
        if (GameConfigManager.Instance != null)
        {
            var treasureDrops = GameConfigManager.Instance.GetLandTreasureDrops(landID);
            if (treasureDrops != null && treasureDrops.Count > 0)
            {
                string result = "可抽取宝物:\n";
                foreach (var drop in treasureDrops)
                {
                    // 优先使用已解析的treasure实例，如果没有则尝试通过ID查找
                    Treasure treasure = drop.treasure;
                    if (treasure != null)
                    {
                        result += $"{treasure.treasureName} ({treasure.Rarity}): {drop.probability * 100:F1}%\n";
                    }
                    else
                    {
                        Debug.LogError($"BuyLandUI：地块{landID}中的宝物配置List中有宝物实例未设置/未正常加载");
                    }
                }
                return result;
            }
        }
        
        return "该地块暂未配置宝物抽取列表";
    }
    
    
    /// <summary>
    /// 🆕 购买地块（根据货币类型自动选择支付方式）
    /// </summary>
    void OnBuyLand()
    {
        if (currentLandGradeConfig == null) return;
        
        // 特殊处理：0价格地块直接获得
        if (currentLandGradeConfig.price == 0)
        {
            CompletePurchase("免费");
            return;
        }
        
        // 根据货币类型扣除相应货币
        if (currentLandGradeConfig.currencyType == GameConfig.CurrencyType.Gold)
        {
            // 使用金币购买
            if (DigManager.Instance.Player.Gold >= currentLandGradeConfig.price)
            {
                DigManager.Instance.Player.Gold -= currentLandGradeConfig.price;
                CompletePurchase($"{FormatNumber(currentLandGradeConfig.price)}金币");
                Debug.Log($"[BuyLandUI] 使用{currentLandGradeConfig.price}金币购买地块");
            }
            else
            {
                Debug.LogError("[BuyLandUI] 金币不足，无法购买");
            }
        }
        else // LandDeed
        {
            // 使用地契购买
            if (ItemManager.Instance != null && ItemManager.Instance.RemoveItem(1, currentLandGradeConfig.price))
            {
                CompletePurchase($"{FormatNumber(currentLandGradeConfig.price)}地契");
                Debug.Log($"[BuyLandUI] 使用{currentLandGradeConfig.price}地契购买地块");
            }
            else
            {
                Debug.LogError("[BuyLandUI] 地契不足，无法购买");
            }
        }
    }
    
    /// <summary>
    /// 🆕 完成购买流程（简化版，无确认弹窗）
    /// </summary>
    void CompletePurchase(string purchaseMethod)
    {
        if (currentLandGradeConfig == null) return;
        
        // 增加地块拥有数量
        AddLandToPlayer(currentLandGradeConfig.landID, 1);
        
        DigManager.Instance.SavePlayerData();
        DigManager.Instance.NotifyPlayerDataChanged();
        
        // 刷新UI和生成的地块选项
        RefreshUIandLandOptions();
        
        // 更新详情面板
        ShowLandDetail(currentLandGradeConfig);
        
        Debug.Log($"购买了{currentLandGradeConfig.landName}地块，消费：{purchaseMethod}");
    }
    
    void OnDigLand()
    {
        int ownedCount = GetLandOwnedCount(currentLandGradeConfig.landID);
        if (ownedCount > 0)
        {
            // 减少地块拥有数量
            AddLandToPlayer(currentLandGradeConfig.landID, -1);
            
            // 刷新生成的地块选项（因为拥有数量发生了变化）
            RefreshGeneratedLandOptions();
            
            // 设置当前地块等级并进入挖掘
            DigManager.Instance.CurrentLandGradeID = currentLandGradeConfig.landID;
            if (DigStatusManager.Instance != null)
                DigStatusManager.Instance.ResetStaminaForNewLand();
            
            // 输出当前地块的宝物抽取配置
            var player = DigManager.Instance.Player;
            var landID = currentLandGradeConfig.landID;
            
            // 进入地块挖掘界面
            
            if (GameConfigManager.Instance != null)
            {
                var treasureDrops = GameConfigManager.Instance.GetLandTreasureDrops(landID);
                if (treasureDrops != null && treasureDrops.Count > 0)
                {
                    // 确保所有宝物都已解析
                    foreach (var drop in treasureDrops)
                    {
                        if (drop.treasure == null && !string.IsNullOrEmpty(drop.treasureID))
                        {
                            drop.ResolveTreasure();
                        }
                    }
                    
                    // 地块宝物配置检查
                    foreach (var drop in treasureDrops)
                    {
                        if (drop.treasure != null)
                        {
                            // 宝物配置记录
                        }
                    }
                }
                else
                {
                    Debug.LogWarning($"地块{landID}没有配置宝物抽取列表");
                }
            }
            
            // 进入地块挖掘界面时重置幸运值为0
            DigManager.Instance.ResetLuckValue();
            // 进入地块挖掘界面，幸运值重置
            
            DigManager.Instance.SavePlayerData();
            
            // 关闭详情面板
            if (landDetailPanel != null)
                landDetailPanel.SetActive(false);
                
            // 加载挖掘场景
            SceneManager.LoadScene("地块挖掘界面");
        }
    }
    
    void AddLandToPlayer(string landID, int amount)
    {
        // 增加对应地块的数量
        DigManager.Instance.Player.AddLandCount(landID, amount);
    }
    
    void OnCloseDetail()
    {
        if (landDetailPanel != null)
            landDetailPanel.SetActive(false);
    }

    /// <summary>
    /// 🆕 一键开启按钮点击
    /// </summary>
    public void OnBatchDigButtonClick()
    {
        Debug.Log("[BuyLandUI] 🔥 点击一键开启按钮");

        if (batchDigPopupPrefab == null)
        {
            Debug.LogError("[BuyLandUI] batchDigPopupPrefab未设置！请在Inspector中拖拽BatchDigPopup Prefab！");
            return;
        }

        // 如果已经有实例，直接显示
        if (batchDigPopupInstance != null)
        {
            Debug.Log("[BuyLandUI] 使用已有的BatchDigPopup实例");
            batchDigPopupInstance.Show();
            return;
        }

        // 🔥 实例化弹窗到Canvas下
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null)
        {
            canvas = FindObjectOfType<Canvas>();
        }

        if (canvas == null)
        {
            Debug.LogError("[BuyLandUI] 找不到Canvas！无法实例化BatchDigPopup！");
            return;
        }

        Debug.Log($"[BuyLandUI] 在Canvas下实例化BatchDigPopup: {canvas.name}");
        GameObject popupGO = Instantiate(batchDigPopupPrefab, canvas.transform);
        batchDigPopupInstance = popupGO.GetComponent<BatchDigPopup>();

        if (batchDigPopupInstance != null)
        {
            Debug.Log("[BuyLandUI] ✅ BatchDigPopup实例化成功");
            
            // 🔥 设置批量挖掘完成后的回调（刷新地块列表）
            batchDigPopupInstance.SetOnBatchDigCompleteCallback(() =>
            {
                Debug.Log("[BuyLandUI] 批量挖掘完成，刷新地块列表");
                RefreshUIandLandOptions();
            });
            
            batchDigPopupInstance.Show();
        }
        else
        {
            Debug.LogError("[BuyLandUI] BatchDigPopup组件未找到！");
            Destroy(popupGO);
        }
    }

    /// <summary>
    /// 🆕 加载货币图标（金币或地契）
    /// </summary>
    void LoadCurrencyIcon(Image iconImage, GameConfig.CurrencyType currencyType)
    {
        if (iconImage == null) return;
        
        string iconPath = "";
        
        if (currencyType == GameConfig.CurrencyType.Gold)
        {
            // 金币图标
            iconPath = "gold_icon";
        }
        else // LandDeed
        {
            // 地契图标 - 从Item配置中获取
            var landDeedItem = ConfigSystem.ConfigManager.Instance?.GetItemConfig(1); // 地契ItemID=1
            if (landDeedItem != null && !string.IsNullOrEmpty(landDeedItem.IconPath))
            {
                iconPath = landDeedItem.IconPath;
            }
            else
            {
                Debug.LogWarning("[BuyLandUI] 未找到地契图标配置");
                return;
            }
        }
        
        // 使用Addressables加载图标
        UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(iconPath).Completed += (handle) =>
        {
            if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
            {
                if (iconImage != null)
                {
                    iconImage.sprite = handle.Result;
                    iconImage.gameObject.SetActive(true);
                    Debug.Log($"[BuyLandUI] 成功加载货币图标: {iconPath}");
                }
            }
            else
            {
                Debug.LogError($"[BuyLandUI] 加载货币图标失败: {iconPath}");
            }
        };
    }
    
    void GoBackToMain()
    {
        SceneManager.LoadScene("主界面"); 
    }
}
