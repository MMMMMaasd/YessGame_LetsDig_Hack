using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AddressableAssets;
using TMPro;

namespace GuildSystem
{
    /// <summary>
    /// 公会商店物品配置
    /// </summary>
    [Serializable]
    public class GuildShopItemConfig
    {
        public int ID;
        public string ItemName;
        public int ItemID;
        public string ItemType;
        public int Amount;              // 购买数量
        public string CostType;         // 🆕 货币类型（Contribution=个人贡献点, MineContribution=挖掘贡献点）
        public int CostContribution;    // 贡献点花费
        public string LimitType;        // 限购类型（Daily/Monthly）
        public int LimitCount;          // 限购数量
        public string IconPath;         // 图标路径
        public string Description;      // 描述
    }
    
    /// <summary>
    /// 商店类型枚举
    /// </summary>
    public enum ShopType
    {
        Contribution,      // 个人贡献商店
        MineContribution   // 挖掘贡献商店
    }
    
    /// <summary>
    /// 公会商店UI - 贡献兑换物品
    /// 使用SalaryIconPrefab显示物品
    /// </summary>
    public class GuildShopUI : MonoBehaviour
    {
        [Header("UI组件")]
        public Transform shopItemListContent;     // 商店物品列表容器（3列GridLayout）
        public GameObject shopItemPrefab;         // 商店物品预制体
        public GameObject salaryIconPrefab;       // SalaryIconPrefab（显示物品图标）
        public TMP_Text myContributionText;       // 我的贡献显示
        public Button closeButton;                // 关闭按钮
        
        [Header("🆕 Tab切换")]
        public Button contributionTabButton;      // 个人贡献商店Tab
        public Button mineContributionTabButton;  // 挖掘贡献商店Tab
        public GameObject contributionTabSelected; // 个人贡献Tab选中状态
        public GameObject mineContributionTabSelected; // 挖掘贡献Tab选中状态
        
        [Header("兑换确认弹窗")]
        public GameObject exchangeConfirmPopup;
        public TMP_Text exchangeItemNameText;
        public TMP_Text exchangeAmountText;
        public TMP_Text exchangeCostText;
        public Button confirmExchangeButton;
        public Button cancelExchangeButton;
        
        private List<GuildShopItemConfig> shopConfigs = new List<GuildShopItemConfig>();
        private GuildShopItemConfig selectedItem;
        private ShopType currentShopType = ShopType.Contribution; // 🆕 当前商店类型
        
        private void Start()
        {
            SetupButtons();
            LoadShopConfig();
            SwitchToTab(ShopType.Contribution); // 🆕 默认显示个人贡献商店
            
            if (exchangeConfirmPopup != null)
                exchangeConfirmPopup.SetActive(false);
        }
        
        private void SetupButtons()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(OnCloseClicked);
            
            if (confirmExchangeButton != null)
                confirmExchangeButton.onClick.AddListener(OnConfirmExchange);
            
            if (cancelExchangeButton != null)
                cancelExchangeButton.onClick.AddListener(HideExchangePopup);
            
            // 🆕 设置Tab按钮
            if (contributionTabButton != null)
                contributionTabButton.onClick.AddListener(() => SwitchToTab(ShopType.Contribution));
            
            if (mineContributionTabButton != null)
                mineContributionTabButton.onClick.AddListener(() => SwitchToTab(ShopType.MineContribution));
        }
        
        /// <summary>
        /// 🆕 切换商店Tab
        /// </summary>
        private void SwitchToTab(ShopType shopType)
        {
            currentShopType = shopType;
            
            // 更新Tab选中状态
            if (contributionTabSelected != null)
                contributionTabSelected.SetActive(shopType == ShopType.Contribution);
            
            if (mineContributionTabSelected != null)
                mineContributionTabSelected.SetActive(shopType == ShopType.MineContribution);
            
            // 刷新商店显示
            RefreshShopUI();
            
            Debug.Log($"[GuildShopUI] 切换到{(shopType == ShopType.Contribution ? "个人贡献" : "挖掘贡献")}商店");
        }
        
        /// <summary>
        /// 从JSON加载商店配置
        /// </summary>
        private void LoadShopConfig()
        {
            try
            {
                string configPath = Path.Combine(Application.streamingAssetsPath, "Config", "GuildShop.json");
                
                if (File.Exists(configPath))
                {
                    string json = File.ReadAllText(configPath);
                    var wrapper = JsonUtility.FromJson<GuildShopConfigWrapper>("{\"items\":" + json + "}");
                    shopConfigs = new List<GuildShopItemConfig>(wrapper.items);
                    
                    Debug.Log($"[GuildShopUI] 加载商店配置成功: {shopConfigs.Count}个物品");
                }
                else
                {
                    Debug.LogError($"[GuildShopUI] 配置文件不存在: {configPath}");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildShopUI] 加载配置失败: {e.Message}");
            }
        }
        
        /// <summary>
        /// 刷新商店UI
        /// </summary>
        private void RefreshShopUI()
        {
            // 🆕 根据当前Tab更新货币显示
            var myMember = GuildManager.Instance.GetMyMemberInfo();
            var player = DigManager.Instance?.Player;
            if (myMember != null && player != null && myContributionText != null)
            {
                if (currentShopType == ShopType.Contribution)
                {
                    myContributionText.text = $"我的个人贡献：{myMember.contribution}";
                }
                else
                {
                    myContributionText.text = $"我的挖掘贡献：{player.TotalMineContribution}";
                }
            }
            
            // 清空列表
            if (shopItemListContent != null)
            {
                foreach (Transform child in shopItemListContent)
                {
                    Destroy(child.gameObject);
                }
            }
            
            // 🆕 根据当前Tab过滤并创建商店项
            string targetCostType = currentShopType == ShopType.Contribution ? "Contribution" : "MineContribution";
            var filteredConfigs = shopConfigs.Where(c => c.CostType == targetCostType).ToList();
            
            Debug.Log($"[GuildShopUI] 当前Tab: {currentShopType}, 过滤后商品数量: {filteredConfigs.Count}");
            
            foreach (var config in filteredConfigs)
            {
                CreateShopItem(config);
            }
        }
        
        /// <summary>
        /// 创建商店项
        /// </summary>
        private void CreateShopItem(GuildShopItemConfig config)
        {
            if (shopItemPrefab == null || shopItemListContent == null) return;
            
            GameObject item = Instantiate(shopItemPrefab, shopItemListContent);
            
            // 🔴 使用SalaryIconPrefab显示物品图标和数量
            var salaryIconParent = item.transform.Find("SalaryIconParent");
            if (salaryIconParent != null && salaryIconPrefab != null)
            {
                GameObject salaryIcon = Instantiate(salaryIconPrefab, salaryIconParent);
                
                // 🆕 设置RectTransform：铺满父对象
                var rectTransform = salaryIcon.GetComponent<RectTransform>();
                if (rectTransform != null)
                {
                    rectTransform.anchorMin = Vector2.zero;
                    rectTransform.anchorMax = Vector2.one;
                    rectTransform.offsetMin = Vector2.zero;
                    rectTransform.offsetMax = Vector2.zero;
                    rectTransform.localScale = Vector3.one;
                    rectTransform.localPosition = Vector3.zero;
                }
                
                // 设置物品数据
                var salaryButton = salaryIcon.GetComponent<RankSystem.SalaryIconButton>();
                if (salaryButton != null)
                {
                    // 获取物品配置
                    var itemConfig = ItemSystem.ItemManager.Instance?.GetItemConfig(config.ItemID);
                    if (itemConfig != null)
                    {
                        Debug.Log($"[GuildShopUI] 设置物品图标: {itemConfig.Name}, 数量:{config.Amount}, 图标:{itemConfig.IconPath}");
                        salaryButton.SetSalaryData(
                            itemConfig.Name,
                            config.Amount,
                            itemConfig.IconPath
                        );
                    }
                    else
                    {
                        Debug.LogWarning($"[GuildShopUI] 无法获取物品配置！ItemID: {config.ItemID}");
                    }
                }
                else
                {
                    Debug.LogError($"[GuildShopUI] SalaryIconPrefab上没有SalaryIconButton组件！");
                }
            }
            else
            {
                if (salaryIconParent == null)
                    Debug.LogWarning("[GuildShopUI] ShopItemPrefab中找不到SalaryIconParent！");
                if (salaryIconPrefab == null)
                    Debug.LogWarning("[GuildShopUI] 未拖入SalaryIconPrefab！");
            }
            
            // 物品名称
            var nameText = item.transform.Find("NameText")?.GetComponent<TMP_Text>();
            if (nameText != null)
                nameText.text = config.ItemName;
            
            // 🆕 ContributionIcon：根据当前货币类型加载对应图标
            var contributionIcon = item.transform.Find("ContributionIcon")?.GetComponent<Image>();
            if (contributionIcon != null)
            {
                string iconKey = currentShopType == ShopType.Contribution ? "guild_contribution" : "guild_mine_contribution";
                StartCoroutine(LoadContributionIcon(contributionIcon, iconKey));
            }
            
            // 🆕 限购文本
            var limitedText = item.transform.Find("LimitedText")?.GetComponent<TMP_Text>();
            if (limitedText != null)
            {
                int purchasedCount = GetPurchasedCount(config);
                string limitTypeText = config.LimitType == "Daily" ? "每日限购" : "每月限购";
                limitedText.text = $"{limitTypeText} {purchasedCount}/{config.LimitCount}";
            }
            
            // 购买按钮（显示价格）
            var buyButton = item.transform.Find("BuyButton")?.GetComponent<Button>();
            if (buyButton != null)
            {
                var buttonText = buyButton.GetComponentInChildren<TMP_Text>();
                if (buttonText != null)
                {
                    buttonText.text = config.CostContribution.ToString();
                }
                
                // 🆕 检查是否可以购买（对应货币足够 + 未达到限购）
                var myMember = GuildManager.Instance.GetMyMemberInfo();
                var player = DigManager.Instance?.Player;
                int purchasedCount = GetPurchasedCount(config);
                
                // 根据CostType检查对应货币是否足够
                bool hasEnoughCurrency = false;
                if (config.CostType == "MineContribution")
                {
                    hasEnoughCurrency = player != null && player.TotalMineContribution >= config.CostContribution;
                }
                else // Contribution
                {
                    hasEnoughCurrency = myMember != null && myMember.contribution >= config.CostContribution;
                }
                bool hasEnoughContribution = hasEnoughCurrency;
                bool notReachedLimit = purchasedCount < config.LimitCount;
                bool canBuy = hasEnoughContribution && notReachedLimit;
                
                buyButton.interactable = canBuy;
                
                // 如果达到限购，显示"已售罄"
                if (!notReachedLimit && buttonText != null)
                {
                    buttonText.text = "售罄";
                }
                
                buyButton.onClick.AddListener(() => OnBuyClicked(config));
            }
            
            Debug.Log($"[GuildShopUI] 创建商店项: {config.ItemName} x{config.Amount}, 价格:{config.CostContribution}贡献, 限购:{config.LimitType} {config.LimitCount}");
        }
        
        /// <summary>
        /// 点击购买
        /// </summary>
        private void OnBuyClicked(GuildShopItemConfig config)
        {
            selectedItem = config;
            ShowExchangeConfirmPopup(config);
        }
        
        /// <summary>
        /// 显示兑换确认弹窗
        /// </summary>
        private void ShowExchangeConfirmPopup(GuildShopItemConfig config)
        {
            if (exchangeConfirmPopup == null) return;
            
            exchangeConfirmPopup.SetActive(true);
            
            if (exchangeItemNameText != null)
                exchangeItemNameText.text = config.ItemName;
            
            if (exchangeAmountText != null)
                exchangeAmountText.text = $"数量: x{config.Amount}";
            
            if (exchangeCostText != null)
            {
                string currencyType = config.CostType == "MineContribution" ? "挖掘贡献" : "个人贡献";
                exchangeCostText.text = $"消耗{currencyType}: {config.CostContribution}";
            }
        }
        
        /// <summary>
        /// 隐藏兑换弹窗
        /// </summary>
        private void HideExchangePopup()
        {
            if (exchangeConfirmPopup != null)
                exchangeConfirmPopup.SetActive(false);
        }
        
        /// <summary>
        /// 确认兑换
        /// </summary>
        private void OnConfirmExchange()
        {
            if (selectedItem == null) return;
            
            var myMember = GuildManager.Instance.GetMyMemberInfo();
            var player = DigManager.Instance?.Player;
            if (myMember == null || player == null)
            {
                Debug.LogError("[GuildShopUI] 无法获取成员或玩家信息！");
                HideExchangePopup();
                return;
            }
            
            // 🆕 根据CostType检查对应货币是否足够
            bool hasEnoughCurrency = false;
            if (selectedItem.CostType == "MineContribution")
            {
                hasEnoughCurrency = player.TotalMineContribution >= selectedItem.CostContribution;
                if (!hasEnoughCurrency)
                {
                    Debug.LogWarning($"[GuildShopUI] 挖掘贡献不足！需要:{selectedItem.CostContribution}, 当前:{player.TotalMineContribution}");
                    HideExchangePopup();
                    return;
                }
            }
            else // Contribution
            {
                hasEnoughCurrency = myMember.contribution >= selectedItem.CostContribution;
                if (!hasEnoughCurrency)
                {
                    Debug.LogWarning($"[GuildShopUI] 个人贡献不足！需要:{selectedItem.CostContribution}, 当前:{myMember.contribution}");
                    HideExchangePopup();
                    return;
                }
            }
            
            // 🆕 检查是否达到限购
            int purchasedCount = GetPurchasedCount(selectedItem);
            if (purchasedCount >= selectedItem.LimitCount)
            {
                Debug.LogWarning($"[GuildShopUI] 已达到限购数量！{selectedItem.LimitType} 限购 {selectedItem.LimitCount} 次");
                HideExchangePopup();
                return;
            }
            
            // 🆕 扣除对应货币
            if (selectedItem.CostType == "MineContribution")
            {
                player.TotalMineContribution -= selectedItem.CostContribution;
                Debug.Log($"[GuildShopUI] 扣除挖掘贡献: -{selectedItem.CostContribution} → 剩余:{player.TotalMineContribution}");
            }
            else
            {
                myMember.contribution -= selectedItem.CostContribution;
                Debug.Log($"[GuildShopUI] 扣除个人贡献: -{selectedItem.CostContribution} → 剩余:{myMember.contribution}");
            }
            
            // 🔴 给玩家物品
            if (ItemSystem.ItemManager.Instance != null)
            {
                ItemSystem.ItemManager.Instance.AddItem(selectedItem.ItemID, selectedItem.Amount);
                Debug.Log($"[GuildShopUI] ✅ 兑换成功！获得 {selectedItem.ItemName} x{selectedItem.Amount}");
            }
            
            // 🆕 记录购买次数
            AddPurchaseRecord(selectedItem);
            
            // 🔴 保存成员数据
            var task = GuildManager.Instance.SaveGuildMemberData(myMember);
            
            // 🔴 保存PlayerData（如果ItemManager会修改）
            DigManager.Instance?.SavePlayerData();
            
            HideExchangePopup();
            RefreshShopUI();
        }
        
        /// <summary>
        /// 获取购买记录的Key
        /// </summary>
        private string GetPurchaseKey(GuildShopItemConfig config)
        {
            string playerID = DigManager.Instance?.Player?.PlayerID ?? "unknown";
            string timeKey = "";
            
            if (config.LimitType == "Daily")
            {
                // 每日限购：格式 yyyy-MM-dd
                timeKey = System.DateTime.Now.ToString("yyyy-MM-dd");
            }
            else // Monthly
            {
                // 每月限购：格式 yyyy-MM
                timeKey = System.DateTime.Now.ToString("yyyy-MM");
            }
            
            return $"GuildShopBuy_{playerID}_{config.ItemID}_{timeKey}";
        }
        
        /// <summary>
        /// 获取已购买数量
        /// </summary>
        private int GetPurchasedCount(GuildShopItemConfig config)
        {
            string key = GetPurchaseKey(config);
            return PlayerPrefs.GetInt(key, 0);
        }
        
        /// <summary>
        /// 记录购买
        /// </summary>
        private void AddPurchaseRecord(GuildShopItemConfig config)
        {
            string key = GetPurchaseKey(config);
            int currentCount = PlayerPrefs.GetInt(key, 0);
            currentCount++;
            PlayerPrefs.SetInt(key, currentCount);
            PlayerPrefs.Save();
            
            Debug.Log($"[GuildShopUI] 记录购买: {config.ItemName}, {config.LimitType} 已购买 {currentCount}/{config.LimitCount}");
        }
        
        /// <summary>
        /// 🆕 加载货币图标（Addressables）
        /// </summary>
        private IEnumerator LoadContributionIcon(Image iconImage, string iconKey)
        {
            var handle = Addressables.LoadAssetAsync<Sprite>(iconKey);
            yield return handle;
            
            if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
            {
                iconImage.sprite = handle.Result;
                Debug.Log($"[GuildShopUI] 成功加载货币图标: {iconKey}");
            }
            else
            {
                Debug.LogWarning($"[GuildShopUI] 加载货币图标失败: {iconKey}");
            }
        }
        
        /// <summary>
        /// 关闭商店
        /// </summary>
        private void OnCloseClicked()
        {
            gameObject.SetActive(false);
        }
        
        [Serializable]
        private class GuildShopConfigWrapper
        {
            public GuildShopItemConfig[] items;
        }
    }
}
