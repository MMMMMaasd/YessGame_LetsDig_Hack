using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace GuildSystem
{
    /// <summary>
    /// 砍价商人弹窗UI
    /// </summary>
    public class GuildBargainPopup : MonoBehaviour
    {
        [Header("UI组件")]
        [SerializeField] private GameObject popupPanel;
        [SerializeField] private Button closeButton;
        [SerializeField] private TextMeshProUGUI titleText;
        
        [Header("商人和商品")]
        [SerializeField] private Image merchantIcon;
        [SerializeField] private Transform itemSlotsContainer;
        [SerializeField] private GameObject itemSlotPrefab;
        
        [Header("价格信息")]
        [SerializeField] private TextMeshProUGUI originalPriceText;
        [SerializeField] private TextMeshProUGUI currentPriceText;
        [SerializeField] private TextMeshProUGUI discountText;
        
        [Header("砍价记录")]
        [SerializeField] private TextMeshProUGUI bargainTitleText;
        [SerializeField] private Transform bargainRecordContent;
        [SerializeField] private GameObject bargainRecordPrefab;
        [SerializeField] private TextMeshProUGUI totalBargainText;
        
        [Header("按钮")]
        [SerializeField] private Button myBargainButton;
        [SerializeField] private TextMeshProUGUI myBargainButtonText;
        [SerializeField] private Button purchaseButton;
        [SerializeField] private TextMeshProUGUI purchaseButtonText;
        
        [Header("配置")]
        [SerializeField] private string merchantIconKey = "merchant_icon";  // Addressables Key (Group: UI)
        [SerializeField] private int bargainAmountMin = 20;      // 单次砍价最小金额
        [SerializeField] private int bargainAmountMax = 100;     // 单次砍价最大金额
        [SerializeField] private float autoRefreshInterval = 5f;  // 自动刷新间隔（秒）
        [SerializeField] private GameObject itemDetailPopupPrefab; // 物品详情弹窗预制体
        
        private GuildBargainData _currentBargainData;
        private List<GameObject> _spawnedItemSlots = new List<GameObject>();
        private List<GameObject> _spawnedRecords = new List<GameObject>();
        
        private void Awake()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(Hide);
                
            if (myBargainButton != null)
                myBargainButton.onClick.AddListener(OnBargainClicked);
                
            if (purchaseButton != null)
                purchaseButton.onClick.AddListener(OnPurchaseClicked);
                
            // 🔴 监听公会砍价数据更新事件
            if (GuildManager.Instance != null)
            {
                GuildManager.Instance.OnBargainDataUpdated += OnBargainDataUpdated;
                Debug.Log("[GuildBargainPopup] 已注册OnBargainDataUpdated事件监听");
            }
                
            // 初始隐藏弹窗面板
            if (popupPanel != null)
                popupPanel.SetActive(false);
        }
        
        private void OnDestroy()
        {
            // 🔴 取消事件监听
            if (GuildManager.Instance != null)
            {
                GuildManager.Instance.OnBargainDataUpdated -= OnBargainDataUpdated;
                Debug.Log("[GuildBargainPopup] 已取消OnBargainDataUpdated事件监听");
            }
        }
        
        /// <summary>
        /// 当砍价数据更新时的回调（由GuildManager触发）
        /// </summary>
        private void OnBargainDataUpdated(GuildBargainData updatedData)
        {
            // 🔴 只有当前显示的砍价活动被更新时才刷新UI
            if (_currentBargainData != null && updatedData != null && 
                _currentBargainData.bargainID == updatedData.bargainID)
            {
                Debug.Log($"[GuildBargainPopup] 🔔 收到砍价数据更新通知，刷新UI");
                Debug.Log($"  - 砍价ID: {updatedData.bargainID}");
                Debug.Log($"  - 当前价格: {updatedData.currentPrice}元宝");
                Debug.Log($"  - 砍价人数: {updatedData.bargainRecords.Count}");
                
                // 更新本地数据引用
                _currentBargainData = updatedData;
                
                // 刷新UI
                RefreshUI();
            }
        }
        
        /// <summary>
        /// 显示砍价弹窗
        /// </summary>
        public void Show(GuildBargainData bargainData)
        {
            if (bargainData == null)
            {
                Debug.LogError("[GuildBargainPopup] 砍价数据为空！");
                return;
            }
            
            _currentBargainData = bargainData;
            
            if (popupPanel != null)
                popupPanel.SetActive(true);
                
            RefreshUI();
            
            // 🔴 启动定时刷新（模拟实时更新，接入服务器后可用WebSocket替代）
            StartAutoRefresh();
            
            Debug.Log($"[GuildBargainPopup] 显示砍价弹窗 - 商品数量: {bargainData.items.Count}");
        }
        
        /// <summary>
        /// 隐藏弹窗
        /// </summary>
        public void Hide()
        {
            if (popupPanel != null)
                popupPanel.SetActive(false);
            
            // 🔴 停止定时刷新
            StopAutoRefresh();
                
            Debug.Log("[GuildBargainPopup] 关闭砍价商人弹窗");
        }
        
        /// <summary>
        /// 启动自动刷新
        /// </summary>
        private void StartAutoRefresh()
        {
            StopAutoRefresh();  // 先停止之前的刷新
            if (autoRefreshInterval > 0)
            {
                InvokeRepeating(nameof(AutoRefreshData), autoRefreshInterval, autoRefreshInterval);
                Debug.Log($"[GuildBargainPopup] 启动自动刷新，间隔: {autoRefreshInterval}秒");
            }
        }
        
        /// <summary>
        /// 停止自动刷新
        /// </summary>
        private void StopAutoRefresh()
        {
            CancelInvoke(nameof(AutoRefreshData));
        }
        
        /// <summary>
        /// 自动刷新数据（定时调用）
        /// </summary>
        private async void AutoRefreshData()
        {
            if (_currentBargainData == null || GuildManager.Instance == null)
                return;
            
            // 🔴 从GuildManager刷新数据（如果有服务器会自动同步）
            var refreshedData = await GuildManager.Instance.RefreshBargainData(_currentBargainData.bargainID);
            
            if (refreshedData != null && refreshedData.bargainID == _currentBargainData.bargainID)
            {
                // 🔴 检查是否有变化
                bool hasChanges = refreshedData.currentPrice != _currentBargainData.currentPrice ||
                                  refreshedData.bargainRecords.Count != _currentBargainData.bargainRecords.Count ||
                                  refreshedData.isPurchased != _currentBargainData.isPurchased;
                
                if (hasChanges)
                {
                    Debug.Log($"[GuildBargainPopup] 🔄 检测到砍价数据变化，自动刷新UI");
                    _currentBargainData = refreshedData;
                    RefreshUI();
                }
            }
        }
        
        /// <summary>
        /// 刷新UI
        /// </summary>
        private void RefreshUI()
        {
            if (_currentBargainData == null) return;
            
            // 设置标题
            if (titleText != null)
                titleText.text = "砍价商人";
                
            // 加载商人图标
            LoadMerchantIcon();
            
            // 创建商品槽位
            CreateItemSlots();
            
            // 更新价格信息
            UpdatePriceInfo();
            
            // 更新砍价记录
            UpdateBargainRecords();
            
            // 更新按钮状态
            UpdateButtonStates();
        }
        
        /// <summary>
        /// 加载商人图标
        /// </summary>
        private void LoadMerchantIcon()
        {
            if (merchantIcon == null) return;
            
            Addressables.LoadAssetAsync<Sprite>(merchantIconKey).Completed += (handle) =>
            {
                if (handle.Status == AsyncOperationStatus.Succeeded && merchantIcon != null)
                {
                    merchantIcon.sprite = handle.Result;
                    Debug.Log($"[GuildBargainPopup] ✅ 商人图标加载成功: {merchantIconKey}");
                }
                else
                {
                    Debug.LogWarning($"[GuildBargainPopup] ⚠️ 商人图标加载失败: {merchantIconKey}，将隐藏图标");
                    if (merchantIcon != null)
                        merchantIcon.gameObject.SetActive(false);  // 隐藏图标而不是让弹窗消失
                }
            };
        }
        
        /// <summary>
        /// 创建商品槽位
        /// </summary>
        private void CreateItemSlots()
        {
            // 清除旧的槽位
            foreach (var slot in _spawnedItemSlots)
            {
                Destroy(slot);
            }
            _spawnedItemSlots.Clear();
            
            if (itemSlotsContainer == null || itemSlotPrefab == null) return;
            
            // 创建新的槽位
            foreach (var itemData in _currentBargainData.items)
            {
                var slotObj = Instantiate(itemSlotPrefab, itemSlotsContainer);
                _spawnedItemSlots.Add(slotObj);
                
                // 获取子物体组件
                var iconImage = slotObj.transform.Find("ItemIcon")?.GetComponent<Image>();
                var countText = slotObj.transform.Find("ItemCountText")?.GetComponent<TextMeshProUGUI>();
                
                // 设置数量文本
                if (countText != null)
                    countText.text = $"x{itemData.quantity}";
                    
                // 加载物品图标到子物体ItemIcon
                if (iconImage != null)
                {
                    LoadItemIcon(itemData.itemID, iconImage);
                }
                
                // 添加Button点击事件显示物品详情
                var button = slotObj.GetComponent<Button>();
                if (button != null)
                {
                    int capturedItemID = itemData.itemID; // 捕获变量
                    button.onClick.RemoveAllListeners();
                    button.onClick.AddListener(() => ShowItemDetailPopup(capturedItemID, slotObj.transform.position));
                }
            }
        }
        
        /// <summary>
        /// 加载物品图标
        /// </summary>
        private void LoadItemIcon(int itemID, Image targetImage)
        {
            var itemConfig = ConfigSystem.ConfigManager.Instance?.GetItemConfig(itemID);
            if (itemConfig != null && !string.IsNullOrEmpty(itemConfig.IconPath))
            {
                Addressables.LoadAssetAsync<Sprite>(itemConfig.IconPath).Completed += (handle) =>
                {
                    if (handle.Status == AsyncOperationStatus.Succeeded && targetImage != null)
                    {
                        targetImage.sprite = handle.Result;
                        Debug.Log($"[GuildBargainPopup] ✅ 物品图标加载成功: {itemConfig.DisplayName}");
                    }
                    else
                    {
                        Debug.LogWarning($"[GuildBargainPopup] ⚠️ 物品图标加载失败: {itemConfig.IconPath}，将隐藏图标");
                        if (targetImage != null)
                            targetImage.gameObject.SetActive(false);  // 隐藏图标而不是让弹窗消失
                    }
                };
            }
            else
            {
                Debug.LogWarning($"[GuildBargainPopup] ⚠️ 物品配置未找到或IconPath为空: ItemID {itemID}");
                if (targetImage != null)
                    targetImage.gameObject.SetActive(false);
            }
        }
        
        /// <summary>
        /// 更新价格信息
        /// </summary>
        private void UpdatePriceInfo()
        {
            if (originalPriceText != null)
                originalPriceText.text = $"原价：{_currentBargainData.originalPrice}元宝";
                
            if (currentPriceText != null)
                currentPriceText.text = $"当前价：{_currentBargainData.currentPrice}元宝";
                
            if (discountText != null)
            {
                float discount = _currentBargainData.GetDiscountPercent();
                discountText.text = $"已砍价：{discount:F1}%";
            }
        }
        
        /// <summary>
        /// 更新砍价记录
        /// </summary>
        private void UpdateBargainRecords()
        {
            // 清除旧记录
            foreach (var record in _spawnedRecords)
            {
                Destroy(record);
            }
            _spawnedRecords.Clear();
            
            if (bargainRecordContent == null || bargainRecordPrefab == null) return;
            
            // 更新标题
            if (bargainTitleText != null)
            {
                int count = _currentBargainData.bargainRecords.Count;
                int maxCount = _currentBargainData.maxBargainCount;
                bargainTitleText.text = $"砍价记录 ({count}/{maxCount})";
            }
            
            // 创建记录项（倒序显示，最新的在上面）
            for (int i = _currentBargainData.bargainRecords.Count - 1; i >= 0; i--)
            {
                var record = _currentBargainData.bargainRecords[i];
                var recordObj = Instantiate(bargainRecordPrefab, bargainRecordContent);
                _spawnedRecords.Add(recordObj);
                
                // 设置记录信息
                var playerNameText = recordObj.transform.Find("PlayerNameText")?.GetComponent<TextMeshProUGUI>();
                var bargainAmountText = recordObj.transform.Find("BargainAmountText")?.GetComponent<TextMeshProUGUI>();
                
                if (playerNameText != null)
                    playerNameText.text = record.playerName;
                    
                if (bargainAmountText != null)
                    bargainAmountText.text = $"砍了{record.bargainAmount}元宝";
            }
            
            // 更新总砍价金额
            if (totalBargainText != null)
            {
                int totalBargain = _currentBargainData.GetTotalBargainAmount();
                totalBargainText.text = $"共砍价：{totalBargain}元宝";
            }
        }
        
        /// <summary>
        /// 检查玩家今天是否已经砍价
        /// </summary>
        private bool HasPlayerBargainedToday()
        {
            var player = DigManager.Instance?.Player;
            if (player == null || _currentBargainData == null)
                return false;
            
            // 检查 PlayerData 中的砍价记录
            if (!player.GuildBargainRecords.TryGetValue(_currentBargainData.bargainID, out long lastBargainTime))
                return false;
            
            // 检查是否是今天砍的价
            var lastBargainDate = DateTimeOffset.FromUnixTimeSeconds(lastBargainTime).LocalDateTime.Date;
            var today = DateTime.Now.Date;
            
            return lastBargainDate == today;
        }
        
        /// <summary>
        /// 检查玩家是否已购买当前礼包（个人购买状态）
        /// </summary>
        private bool HasPlayerPurchased()
        {
            var player = DigManager.Instance?.Player;
            if (player == null || _currentBargainData == null)
                return false;
            
            return player.PurchasedBargainIDs.Contains(_currentBargainData.bargainID);
        }
        
        /// <summary>
        /// 更新按钮状态
        /// </summary>
        private void UpdateButtonStates()
        {
            var playerID = DigManager.Instance?.Player?.PlayerID ?? "";
            bool hasBargainedToday = HasPlayerBargainedToday();
            
            // 砍价按钮
            if (myBargainButton != null)
            {
                // 🔴 关键逻辑：每天只能砍价一次
                bool canBargain = _currentBargainData.CanBargain() && 
                                  !_currentBargainData.HasPlayerBargained(playerID) &&
                                  !hasBargainedToday;  // 🔴 检查今天是否已砍价
                                  
                myBargainButton.interactable = canBargain;
                
                if (myBargainButtonText != null)
                {
                    if (hasBargainedToday)
                        myBargainButtonText.text = "今日已砍价";
                    else if (_currentBargainData.HasPlayerBargained(playerID))
                        myBargainButtonText.text = "已砍价";
                    else if (_currentBargainData.IsExpired())
                        myBargainButtonText.text = "已过期";
                    else
                        myBargainButtonText.text = "帮忙砍价";
                }
            }
            
            // 购买按钮（个人购买状态）
            if (purchaseButton != null)
            {
                bool playerHasPurchased = HasPlayerPurchased();  // 🔴 检查玩家个人购买状态
                bool canPurchase = !playerHasPurchased && !_currentBargainData.IsExpired();
                                   
                purchaseButton.interactable = canPurchase;
                
                if (purchaseButtonText != null)
                {
                    if (playerHasPurchased)  // 🔴 显示玩家个人购买状态
                        purchaseButtonText.text = "已购买";
                    else if (_currentBargainData.IsExpired())
                        purchaseButtonText.text = "已过期";
                    else
                        purchaseButtonText.text = $"购买 ({_currentBargainData.currentPrice}元宝)";
                }
            }
        }
        
        /// <summary>
        /// 点击砍价按钮
        /// </summary>
        private void OnBargainClicked()
        {
            var player = DigManager.Instance?.Player;
            if (player == null)
            {
                ShowMessage("玩家数据异常！");
                return;
            }
            
            var playerID = player.PlayerID;
            var playerName = GuildManager.Instance?.GetMyMemberInfo()?.playerName ?? $"玩家{playerID.Substring(0, Math.Min(4, playerID.Length))}";
            
            // 🔴 检查今日是否已砍价
            if (HasPlayerBargainedToday())
            {
                ShowMessage("今日已经帮忙砍过价了！");
                return;
            }
            
            if (_currentBargainData.HasPlayerBargained(playerID))
            {
                ShowMessage("你已经帮忙砍过价了！");
                return;
            }
            
            if (!_currentBargainData.CanBargain())
            {
                ShowMessage("当前无法砍价！");
                return;
            }
            
            // 计算随机砍价金额
            int bargainAmount = UnityEngine.Random.Range(bargainAmountMin, bargainAmountMax + 1);
            
            // 确保不会低于最低价
            int newPrice = Mathf.Max(_currentBargainData.currentPrice - bargainAmount, 
                                     _currentBargainData.minPrice);
            int actualBargainAmount = _currentBargainData.currentPrice - newPrice;
            
            // 添加砍价记录
            var record = new BargainRecord
            {
                playerID = playerID,
                playerName = playerName,
                bargainAmount = actualBargainAmount,
                timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };
            
            _currentBargainData.bargainRecords.Add(record);
            _currentBargainData.currentPrice = newPrice;
            
            // 🔴 记录到 PlayerData（每日砍价记录）
            player.GuildBargainRecords[_currentBargainData.bargainID] = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            
            // 🔴 保存 PlayerData
            DigManager.Instance?.SavePlayerData();
            
            // 🔴 保存砍价数据到公会系统
            GuildManager.Instance?.SaveBargainData(_currentBargainData);
            
            ShowMessage($"砍价成功！帮忙砍了{actualBargainAmount}元宝");
            
            // 刷新UI
            RefreshUI();
            
            Debug.Log($"[GuildBargainPopup] ✅ 玩家 {playerName} 砍价 {actualBargainAmount}元宝，已记录到PlayerData和公会系统");
        }
        
        /// <summary>
        /// 点击购买按钮
        /// </summary>
        private void OnPurchaseClicked()
        {
            var player = DigManager.Instance?.Player;
            if (player == null)
            {
                ShowMessage("玩家数据异常！");
                return;
            }
            
            // 🔴 检查玩家是否已购买（个人购买状态）
            if (HasPlayerPurchased())
            {
                ShowMessage("你已经购买过了！");
                return;
            }
            
            if (_currentBargainData.IsExpired())
            {
                ShowMessage("该活动已过期！");
                return;
            }
            
            // 检查元宝是否足够
            if (player.Ingots < _currentBargainData.currentPrice)
            {
                ShowMessage("元宝不足！");
                return;
            }
            
            // 扣除元宝
            player.Ingots -= _currentBargainData.currentPrice;
            
            // 发放商品
            foreach (var itemData in _currentBargainData.items)
            {
                ItemSystem.ItemManager.Instance?.AddItem(itemData.itemID, itemData.quantity);
            }
            
            // 🔴 记录玩家个人购买状态（不修改公会共享的 isPurchased）
            if (!player.PurchasedBargainIDs.Contains(_currentBargainData.bargainID))
            {
                player.PurchasedBargainIDs.Add(_currentBargainData.bargainID);
            }
            
            // 保存玩家数据
            DigManager.Instance?.SavePlayerData();
            
            ShowMessage($"购买成功！花费{_currentBargainData.currentPrice}元宝");
            
            // 刷新UI（显示"已购买"状态）
            RefreshUI();
            
            Debug.Log($"[GuildBargainPopup] ✅ 玩家购买成功");
            Debug.Log($"  - 价格: {_currentBargainData.currentPrice}元宝");
            Debug.Log($"  - 商品数: {_currentBargainData.items.Count}");
            Debug.Log($"  - BargainID: {_currentBargainData.bargainID}");
        }
        
        /// <summary>
        /// 显示提示消息
        /// </summary>
        private void ShowMessage(string message)
        {
            Debug.Log($"[GuildBargainPopup] {message}");
            // TODO: 显示Toast提示
        }
        
        /// <summary>
        /// 显示物品详情弹窗
        /// </summary>
        private void ShowItemDetailPopup(int itemID, Vector3 clickPosition)
        {
            if (itemDetailPopupPrefab == null)
            {
                Debug.LogWarning("[GuildBargainPopup] ItemDetailPopupPrefab未设置！");
                return;
            }
            
            var itemConfig = ConfigSystem.ConfigManager.Instance?.GetItemConfig(itemID);
            if (itemConfig == null)
            {
                Debug.LogWarning($"[GuildBargainPopup] 未找到物品配置: ItemID {itemID}");
                return;
            }
            
            // 获取玩家拥有的物品数量
            int ownedCount = ItemSystem.ItemManager.Instance?.GetItemAmount(itemID) ?? 0;
            
            // 实例化弹窗
            var popupObj = Instantiate(itemDetailPopupPrefab, transform.parent);
            var popup = popupObj.GetComponent<UI.UniversalItemDetailPopup>();
            
            if (popup != null)
            {
                // 使用ShowCustomItemDetail方法显示物品详情
                popup.ShowCustomItemDetail(
                    itemConfig.Name,           // itemName
                    itemConfig.DisplayName,    // displayName
                    itemConfig.Description,    // description
                    itemConfig.IconPath,       // iconPath
                    ownedCount                 // ownedCount
                );
                
                Debug.Log($"[GuildBargainPopup] 显示物品详情: {itemConfig.DisplayName}, 拥有数量: {ownedCount}");
            }
            else
            {
                Debug.LogError("[GuildBargainPopup] ItemDetailPopupPrefab上没有UniversalItemDetailPopup组件！");
                Destroy(popupObj);
            }
        }
        
        /// <summary>
        /// 创建测试数据（用于测试）
        /// </summary>
        public static GuildBargainData CreateTestData()
        {
            var data = new GuildBargainData
            {
                bargainID = "bargain_001",
                guildID = "guild_test",
                startTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                endTime = DateTimeOffset.UtcNow.AddDays(7).ToUnixTimeSeconds(),
                originalPrice = 1000,
                currentPrice = 1000,
                minPrice = 500,
                maxBargainCount = 30
            };
            
            // 添加测试商品
            data.items.Add(new BargainItemData { itemID = 1, quantity = 500 });  // 地契 x500
            data.items.Add(new BargainItemData { itemID = 13, quantity = 50 }); // 淬灵髓液 x50
            data.items.Add(new BargainItemData { itemID = 22, quantity = 10 }); // 大功德簿 x10
            data.items.Add(new BargainItemData { itemID = 60, quantity = 5 });  // 太初宝核 x5
            
            // 添加一些测试砍价记录
            for (int i = 0; i < 5; i++)
            {
                data.bargainRecords.Add(new BargainRecord
                {
                    playerID = $"player_{i}",
                    playerName = $"玩家{i + 1}",
                    bargainAmount = UnityEngine.Random.Range(20, 100),
                    timestamp = DateTimeOffset.UtcNow.AddMinutes(-i * 10).ToUnixTimeSeconds()
                });
                data.currentPrice -= data.bargainRecords[i].bargainAmount;
            }
            
            return data;
        }
    }
}

