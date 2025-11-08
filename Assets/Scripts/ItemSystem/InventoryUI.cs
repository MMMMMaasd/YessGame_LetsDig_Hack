using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using ConfigSystem;

namespace ItemSystem
{
    /// <summary>
    /// 背包UI管理器 - 商业化级别的背包界面
    /// 支持分类显示、搜索过滤、物品使用等功能
    /// </summary>
    public class InventoryUI : MonoBehaviour
    {
        [Header("背包面板")]
        [SerializeField] private GameObject inventoryPanel;
        [SerializeField] private Button closeButton;

        [Header("分类标签")]
        [SerializeField] private Button allTabButton;
        [SerializeField] private Button currencyTabButton;
        [SerializeField] private Button materialTabButton;
        [SerializeField] private Button fragmentTabButton; // 碎片合成Tab
        [SerializeField] private Button consumableTabButton;

        [Header("物品列表")]
        [SerializeField] private Transform itemListParent;
        [SerializeField] private GameObject itemSlotPrefab;
        [SerializeField] private ScrollRect itemScrollRect;

        [Header("物品详情")]
        [SerializeField] private GameObject itemDetailPanel;
        [SerializeField] private Image itemDetailIcon;
        [SerializeField] private TextMeshProUGUI itemDetailName;
        [SerializeField] private TextMeshProUGUI itemDetailDesTitle;
        [SerializeField] private TextMeshProUGUI itemDetailDescription;
        [SerializeField] private TextMeshProUGUI itemDetailQuantity;
        [SerializeField] private Button useItemButton;
        [SerializeField] private Button closeDetailButton;

        [Header("物品详情")] 
        [SerializeField] private Color item_mythic_color;
        [SerializeField] private Color item_legendary_color;
        [SerializeField] private Color item_epic_color;
        [SerializeField] private Color item_rare_color;
        [SerializeField] private Color item_common_color;
        
        [Header("数量选择器")]
        [SerializeField] private GameObject quantitySelector; // 数量选择器容器
        [SerializeField] private Button decreaseButton; // 减少按钮
        [SerializeField] private Button increaseButton; // 增加按钮
        [SerializeField] private Slider quantitySlider; // 数量滑条
        [SerializeField] private TextMeshProUGUI quantitySelectorText; // 显示"数量x/已拥有数量"
        
        [Header("获取途径")]
        [SerializeField] private Button obtainMethodButton; // 获取途径按钮
        [SerializeField] private GameObject obtainMethodPanel; // 获取途径面板
        [SerializeField] private TextMeshProUGUI obtainMethodText; // 获取途径文本
        [SerializeField] private Button closeObtainMethodButton; // 关闭获取途径按钮
        
        [Header("碎片合成预览")]
        [SerializeField] private GameObject fragmentPreview; // 碎片合成预览容器
        [SerializeField] private Image fragmentResultIcon; // 合成结果图标
        [SerializeField] private TextMeshProUGUI fragmentResultName; // 合成结果名称
        [SerializeField] private TextMeshProUGUI fragmentProgressText; // 合成进度文本

        [Header("搜索功能")]
        [SerializeField] private TMP_InputField searchInput;
        [SerializeField] private Button searchButton;

        [Header("玩家状态显示")]
        [SerializeField] private TextMeshProUGUI goldNumText;      // 金币数量显示
        [SerializeField] private TextMeshProUGUI networthText;     // 净资产显示

        // 当前状态
        private ItemType? _currentFilter = null; // null表示显示全部
        private PlayerItem _selectedItem; // 当前选中的物品
        private List<GameObject> _itemSlots = new List<GameObject>();
        private Dictionary<int, Sprite> _iconCache = new Dictionary<int, Sprite>();
        
        // 数量选择器状态
        private int _selectedQuantity = 1; // 当前选择的数量
        private int _maxSelectableQuantity = 1; // 最大可选择数量

        private void Start()
        {
            SetupUI();
            SetupEvents();
            
            // 等待ItemManager初始化
            if (ItemManager.Instance != null)
            {
                ItemManager.Instance.OnInventoryChanged += RefreshInventory;
                ItemManager.Instance.OnItemChanged += OnItemChanged;
            }
            
            // 注册PlayerData变化监听（静态事件）
            DigManager.OnPlayerDataChanged += RefreshPlayerStatus;
            
            // 立即尝试打开背包和刷新状态
            StartCoroutine(InitializeInventoryImmediate());
        }

        private void SetupUI()
        {
            // 隐藏详情面板
            if (itemDetailPanel != null)
                itemDetailPanel.SetActive(false);
                
            // 确保背包面板可见（因为这是背包场景）
            if (inventoryPanel != null)
                inventoryPanel.SetActive(true);
        }

        private void SetupEvents()
        {
            // 关闭按钮
            if (closeButton != null)
                closeButton.onClick.AddListener(CloseInventory);

            // 分类标签
            if (allTabButton != null)
                allTabButton.onClick.AddListener(() => SetFilterAll());
                
            if (currencyTabButton != null)
                currencyTabButton.onClick.AddListener(() => SetFilter(ItemType.Currency));
                
            if (materialTabButton != null)
                materialTabButton.onClick.AddListener(() => SetFilter(ItemType.Material));
                
            if (fragmentTabButton != null)
                fragmentTabButton.onClick.AddListener(() => SetFilter(ItemType.Fragment));
                
            if (consumableTabButton != null)
                consumableTabButton.onClick.AddListener(() => SetFilter(ItemType.Consumable));

            // 物品详情
            if (useItemButton != null)
                useItemButton.onClick.AddListener(UseSelectedItem);
                
            if (closeDetailButton != null)
                closeDetailButton.onClick.AddListener(CloseItemDetail);
            
            // 数量选择器
            if (decreaseButton != null)
                decreaseButton.onClick.AddListener(() => AdjustQuantity(-1));
                
            if (increaseButton != null)
                increaseButton.onClick.AddListener(() => AdjustQuantity(1));
                
            if (quantitySlider != null)
                quantitySlider.onValueChanged.AddListener(OnQuantitySliderChanged);
            
            // 获取途径
            if (obtainMethodButton != null)
                obtainMethodButton.onClick.AddListener(ShowObtainMethod);
                
            if (closeObtainMethodButton != null)
                closeObtainMethodButton.onClick.AddListener(CloseObtainMethod);

            // 搜索功能
            if (searchButton != null)
                searchButton.onClick.AddListener(PerformSearch);
                
            if (searchInput != null)
                searchInput.onEndEdit.AddListener((text) => PerformSearch());
        }


        /// <summary>
        /// 打开背包
        /// </summary>
        public void OpenInventory()
        {
            if (inventoryPanel != null)
            {
                inventoryPanel.SetActive(true);
                
                // 默认显示全部物品
                SetFilterAll();
                
                Debug.Log("[InventoryUI] 背包已打开，显示全部物品");
            }
        }

        /// <summary>
        /// 关闭背包
        /// </summary>
        public void CloseInventory()
        {
            if (inventoryPanel != null)
            {
                inventoryPanel.SetActive(false);
                CloseItemDetail();
                Debug.Log("[InventoryUI] 背包已关闭");
            }
        }

        /// <summary>
        /// 设置显示全部物品
        /// </summary>
        public void SetFilterAll()
        {
            _currentFilter = null;
            RefreshItemList();
            Debug.Log("[InventoryUI] 切换到 全部 分类");
        }

        /// <summary>
        /// 设置物品类型过滤
        /// </summary>
        public void SetFilter(ItemType filterType)
        {
            _currentFilter = filterType;
            RefreshItemList();
            Debug.Log($"[InventoryUI] 切换到 {filterType} 分类");
        }

        /// <summary>
        /// 刷新背包显示
        /// </summary>
        public void RefreshInventory()
        {
            if (inventoryPanel != null && inventoryPanel.activeInHierarchy)
            {
                RefreshItemList();
            }
        }

        /// <summary>
        /// 刷新物品列表（优化版，减少延迟）
        /// </summary>
        private void RefreshItemList()
        {
            if (ItemManager.Instance == null)
                return;

            // 获取过滤后的物品列表
            var filteredItems = GetFilteredItems();
            
            // 立即清空和创建（使用同步方式确保立即显示）
            ClearItemSlots();
            
            // 直接创建所有物品槽（不使用协程，确保立即显示）
            foreach (var playerItem in filteredItems)
            {
                CreateItemSlot(playerItem);
            }

            Debug.Log($"[InventoryUI] 刷新物品列表完成，显示 {filteredItems.Count} 个物品");
        }

        /// <summary>
        /// 获取过滤后的物品列表
        /// </summary>
        private List<PlayerItem> GetFilteredItems()
        {
            var allItems = ItemManager.Instance.GetAllPlayerItems();
            
            // Debug.Log($"[InventoryUI] 获取到 {allItems.Count} 个物品");
            
            // 根据类型过滤
            List<PlayerItem> filteredItems;
            
            if (_currentFilter == null)
            {
                // 显示全部物品（只显示数量大于0的）
                filteredItems = allItems.Values.Where(item =>
                {
                    var config = ConfigManager.Instance.GetItemConfig(item.ItemID);
                    return config != null && item.Quantity > 0;
                }).ToList();
            }
            else
            {
                // 显示特定类型（只显示数量大于0的）
                filteredItems = allItems.Values.Where(item =>
                {
                    var config = ConfigManager.Instance.GetItemConfig(item.ItemID);
                    return config != null && config.GetItemType() == _currentFilter && item.Quantity > 0;
                }).ToList();
            }

            // 搜索过滤
            if (searchInput != null && !string.IsNullOrEmpty(searchInput.text))
            {
                string searchText = searchInput.text.ToLower();
                filteredItems = filteredItems.Where(item =>
                {
                    var config = ConfigManager.Instance.GetItemConfig(item.ItemID);
                    return config != null && 
                           (config.DisplayName.ToLower().Contains(searchText) ||
                            config.Description.ToLower().Contains(searchText));
                }).ToList();
            }

            // 按稀有度和ID排序
            return filteredItems.OrderByDescending(item =>
            {
                var config = ConfigManager.Instance.GetItemConfig(item.ItemID);
                return config != null ? (int)config.GetRarity() : 0;
            }).ThenBy(item => item.ItemID).ToList();
        }

        /// <summary>
        /// 清空物品槽（优化版，立即清理）
        /// </summary>
        private void ClearItemSlots()
        {
            foreach (var slot in _itemSlots)
            {
                if (slot != null)
                {
                    // 立即销毁，避免延迟
                    DestroyImmediate(slot);
                }
            }
            _itemSlots.Clear();
        }

        /// <summary>
        /// 创建物品槽
        /// </summary>
        private void CreateItemSlot(PlayerItem playerItem)
        {
            if (itemSlotPrefab == null || itemListParent == null)
                return;

            var config = ConfigManager.Instance.GetItemConfig(playerItem.ItemID);
            if (config == null)
                return;

            GameObject slot = Instantiate(itemSlotPrefab, itemListParent);
            slot.name = $"ItemSlot_{playerItem.ItemID}"; // 设置名称以支持实时更新
            _itemSlots.Add(slot);

            // 设置物品信息
            SetupItemSlot(slot, playerItem, config);
        }

        /// <summary>
        /// 设置物品槽信息
        /// </summary>
        private void SetupItemSlot(GameObject slot, PlayerItem playerItem, ConfigSystem.ItemConfig config)
        {
            // 设置物品图标
            var iconImage = slot.transform.Find("RarityBG/IconArea/Icon")?.GetComponent<Image>();
            if (iconImage != null)
            {
                LoadItemIcon(config.IconPath, iconImage);
            }

            // 设置物品名称
            var nameText = slot.transform.Find("Name")?.GetComponent<TextMeshProUGUI>();
            if (nameText != null)
            {
                nameText.text = config.DisplayName;
            }

            // 设置物品数量（使用中文格式化）
            var quantityText = slot.transform.Find("RarityBG/TagPos/tag/Quantity")?.GetComponent<TextMeshProUGUI>();
            if (quantityText != null)
            {
                // 🔧 直接使用实时数量，确保数据准确
                int actualQuantity = ItemManager.Instance.GetItemQuantity(playerItem.ItemID);
                quantityText.text = NumberFormatter.FormatNumber(actualQuantity);
            }

            // 设置稀有度背景
            var rarityBg = slot.transform.Find("RarityBG")?.GetComponent<Image>();
            if (rarityBg != null)
            {
                rarityBg.color = GetRarityColor(config.GetRarity());
            }
            
            // 根据稀有度设置特效
            var glow_effect = slot.transform.Find("Glow_Effect")?.GetComponent<ParticleSystem>();
            if (glow_effect != null)
            {
                if (config.GetRarity() == ItemRarity.Mythic || config.GetRarity() == ItemRarity.Legendary)
                {
                    glow_effect.gameObject.SetActive(true);
                    glow_effect.Play();
                }
                else
                {
                    glow_effect.gameObject.SetActive(false);
                }
            }

            // 设置点击事件
            var button = slot.GetComponent<Button>();
            if (button != null)
            {
                button.onClick.AddListener(() => ShowItemDetail(playerItem));
            }

            // 移除UsableIcon相关代码
        }

        /// <summary>
        /// 加载物品图标（Addressables专业版）
        /// CSV中的IconPath → Addressables加载图片资源
        /// </summary>
        private void LoadItemIcon(string iconPath, Image targetImage)
        {
            if (string.IsNullOrEmpty(iconPath) || targetImage == null)
                return;

            // 从CSV的IconPath提取Addressables Key
            // 例如：Icons/gold → gold_icon
            string addressableKey = ExtractAddressableKey(iconPath);

            // 检查缓存
            if (_iconCache.TryGetValue(addressableKey.GetHashCode(), out Sprite cachedSprite))
            {
                targetImage.sprite = cachedSprite;
                return;
            }

            // 从Addressables加载图标
            var handle = Addressables.LoadAssetAsync<Sprite>(addressableKey);
            handle.Completed += (AsyncOperationHandle<Sprite> operation) =>
            {
                if (operation.Status == AsyncOperationStatus.Succeeded && targetImage != null)
                {
                    targetImage.sprite = operation.Result;
                    _iconCache[addressableKey.GetHashCode()] = operation.Result;
                    Debug.Log($"[InventoryUI] 成功加载物品图标: {addressableKey}");
                }
                else
                {
                    Debug.LogWarning($"[InventoryUI] 加载物品图标失败: {addressableKey}");
                    // 设置默认图标
                    SetDefaultIcon(targetImage);
                }
            };
        }

        /// <summary>
        /// 从CSV路径提取Addressables Key
        /// </summary>
        private string ExtractAddressableKey(string iconPath)
        {
            // 🎯 宝物路径处理：Treasures/炫灵魂珠 → 炫灵魂珠
            if (iconPath.StartsWith("Treasures/"))
            {
                return iconPath.Substring(10); // 移除"Treasures/"，直接返回宝物名称
            }
            
            // 普通物品图标：Icons/gold → gold_icon
            if (iconPath.StartsWith("Icons/"))
            {
                string iconName = iconPath.Substring(6); // 移除"Icons/"
                return $"{iconName}_icon"; // 添加"_icon"后缀
            }
            
            // 如果格式不匹配，直接使用原路径
            return iconPath;
        }

        /// <summary>
        /// 设置默认图标
        /// </summary>
        private void SetDefaultIcon(Image targetImage)
        {
            // 可以设置一个默认的物品图标
            // targetImage.sprite = defaultItemSprite;
        }

        /// <summary>
        /// 获取稀有度颜色
        /// </summary>
        private Color GetRarityColor(ItemSystem.ItemRarity rarity)
        {
            /*// 使用新的物品稀有度配置系统
            if (GameConfigManager.Instance != null && GameConfigManager.Instance.IsItemRarityConfigInitialized())
            {
                return GameConfigManager.Instance.GetItemRarityColor(rarity);
            }*/
            
            // 回退到硬编码颜色 - 使用正确的颜色标准
            return rarity switch
            {
                ItemSystem.ItemRarity.Common => item_common_color, // 普通 - 白色
                ItemSystem.ItemRarity.Rare => item_rare_color, // 稀有/下品 - 蓝色
                ItemSystem.ItemRarity.Epic => item_epic_color, // 史诗/中品 - 紫色
                ItemSystem.ItemRarity.Legendary => item_legendary_color, // 传说/上品 - 橙色
                ItemSystem.ItemRarity.Mythic => item_mythic_color, // 无双/极品 - 红色
                _ => Color.white // 默认白色
            };
        }

        /// <summary>
        /// 显示物品详情
        /// </summary>
        public void ShowItemDetail(PlayerItem playerItem)
        {
            _selectedItem = playerItem;
            var config = ConfigManager.Instance.GetItemConfig(playerItem.ItemID);
            
            if (config == null || itemDetailPanel == null)
                return;

            itemDetailPanel.SetActive(true);

            // 设置详情信息
            if (itemDetailIcon != null)
                LoadItemIcon(config.IconPath, itemDetailIcon);

            if (itemDetailName != null)
                itemDetailName.text = config.DisplayName;

            if (itemDetailDescription != null)
                itemDetailDescription.text = config.Description;

            if (itemDetailQuantity != null)
                itemDetailQuantity.text = $"拥有: {NumberFormatter.FormatNumber(playerItem.Quantity)}";

            // 设置数量选择器（只有可使用的物品才显示）
            SetupQuantitySelector(config, playerItem);

            // 设置使用按钮（所有物品都显示按钮，但文字不同）
            if (useItemButton != null)
            {
                useItemButton.gameObject.SetActive(true); // 总是显示按钮
                
                var buttonText = useItemButton.GetComponentInChildren<TextMeshProUGUI>();
                if (buttonText != null)
                {
                    buttonText.text = GetUseButtonText(config);
                }
            }

            // 🎯 获取途径按钮始终显示（由ResourceSourcePopup系统处理）
            if (obtainMethodButton != null)
            {
                obtainMethodButton.gameObject.SetActive(true);
            }

            Debug.Log($"[InventoryUI] 显示物品详情: {config.DisplayName}");
        }

        /// <summary>
        /// 获取使用按钮文本
        /// </summary>
        private string GetUseButtonText(ConfigSystem.ItemConfig config)
        {
            // 特殊处理碎片类型
            if (config.SubType == "Fragment")
            {
                return "合成";
            }
            
            return config.GetUseType() switch
            {
                ItemSystem.ItemUseType.Immediate => "使用", // 可直接使用的物品
                ItemSystem.ItemUseType.SpecialUI => "确定", // 需要特定界面使用的物品
                ItemSystem.ItemUseType.Synthesis => "合成", // 用于合成的物品
                _ => "确定"
            };
        }

        /// <summary>
        /// 使用选中的物品
        /// </summary>
        public void UseSelectedItem()
        {
            if (_selectedItem == null)
            {
                Debug.LogError("[InventoryUI] UseSelectedItem: _selectedItem为null");
                return;
            }

            if (ConfigManager.Instance == null)
            {
                Debug.LogError("[InventoryUI] UseSelectedItem: ConfigManager.Instance为null");
                return;
            }
            
            if (ItemManager.Instance == null)
            {
                Debug.LogError("[InventoryUI] UseSelectedItem: ItemManager.Instance为null");
                return;
            }

            var config = ConfigManager.Instance.GetItemConfig(_selectedItem.ItemID);
            if (config == null)
            {
                Debug.LogError($"[InventoryUI] UseSelectedItem: 找不到物品配置，ItemID={_selectedItem.ItemID}");
                return;
            }

            // 根据物品类型处理点击
            var useType = config.GetUseType();
            Debug.Log($"[InventoryUI] UseSelectedItem: ItemID={_selectedItem.ItemID}, UseType={useType}, SelectedQuantity={_selectedQuantity}");
            
            if (useType == ItemSystem.ItemUseType.Immediate || useType == ItemSystem.ItemUseType.Synthesis)
            {
                // 可直接使用的物品（如宝箱）或可合成的物品（如碎片）
                var result = ItemManager.Instance.UseItem(_selectedItem.ItemID, _selectedQuantity);
                
                Debug.Log($"[InventoryUI] UseItem结果: Success={result.Success}, Message={result.Message}");
                
                if (result.Success)
                {
                    ShowMessage($"{(useType == ItemSystem.ItemUseType.Synthesis ? "合成成功" : "使用成功")}: {result.Message}");
                    
                    // 🔧 修复：检查_selectedItem是否为null
                    if (_selectedItem != null)
                    {
                        // 如果物品用完了，关闭详情面板
                        if (ItemManager.Instance.GetItemQuantity(_selectedItem.ItemID) <= 0)
                        {
                            CloseItemDetail();
                            Debug.Log($"[InventoryUI] 物品用完，关闭详情面板");
                        }
                        else
                        {
                            // 更新详情面板的数量显示
                            _selectedItem.Quantity = ItemManager.Instance.GetItemQuantity(_selectedItem.ItemID);
                            ShowItemDetail(_selectedItem);
                            Debug.Log($"[InventoryUI] 更新详情面板，剩余数量: {_selectedItem.Quantity}");
                        }
                    }
                    
                    RefreshItemList();
                }
                else
                {
                    ShowMessage($"{(useType == ItemSystem.ItemUseType.Synthesis ? "合成失败" : "使用失败")}: {result.Message}");
                }
            }
            else
            {
                // 不可直接使用的物品（特定界面使用的物品）
                // 点击"确定"只是关闭详情面板
                Debug.Log($"[InventoryUI] 不可使用的物品，关闭详情面板");
                CloseItemDetail();
            }
        }

        /// <summary>
        /// 关闭物品详情
        /// </summary>
        public void CloseItemDetail()
        {
            if (itemDetailPanel != null)
            {
                itemDetailPanel.SetActive(false);
            }
            _selectedItem = null;
        }

        /// <summary>
        /// 执行搜索
        /// </summary>
        public void PerformSearch()
        {
            RefreshItemList();
        }

        /// <summary>
        /// 物品变化事件处理
        /// </summary>
        private void OnItemChanged(int itemId, int oldAmount, int newAmount)
        {
            Debug.Log($"[InventoryUI] 物品 {itemId} 数量变化: {oldAmount} -> {newAmount}");
            
            // 实时更新对应的ItemSlot数量显示
            UpdateItemSlotQuantity(itemId, newAmount);
            
            // 如果当前显示的物品发生变化，更新详情面板
            if (_selectedItem != null && _selectedItem.ItemID == itemId)
            {
                _selectedItem.Quantity = newAmount;
                if (newAmount <= 0)
                {
                    CloseItemDetail();
                }
                else
                {
                    UpdateItemDetailQuantity(newAmount);
                }
            }
            
            // 如果物品数量变为0，需要刷新列表移除该物品
            if (newAmount <= 0)
            {
                RefreshItemList();
            }
        }

        /// <summary>
        /// 实时更新特定物品的数量显示
        /// </summary>
        private void UpdateItemSlotQuantity(int itemId, int newAmount)
        {
            foreach (var slot in _itemSlots)
            {
                if (slot == null) continue;
                
                // 检查这个slot是否显示目标物品
                var button = slot.GetComponent<Button>();
                if (button != null)
                {
                    // 从按钮的onClick事件中获取物品信息（通过名称标识）
                    if (slot.name.Contains($"ItemSlot_{itemId}"))
                    {
                        var quantityText = slot.transform.Find("Quantity")?.GetComponent<TextMeshProUGUI>();
                        if (quantityText != null)
                        {
                            quantityText.text = NumberFormatter.FormatNumber(newAmount);
                            Debug.Log($"[InventoryUI] 实时更新物品{itemId}数量显示: {NumberFormatter.FormatNumber(newAmount)}");
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 实时更新详情面板的数量显示
        /// </summary>
        private void UpdateItemDetailQuantity(int newAmount)
        {
            if (itemDetailQuantity != null)
            {
                itemDetailQuantity.text = $"拥有: {NumberFormatter.FormatNumber(newAmount)}";
                Debug.Log($"[InventoryUI] 实时更新详情面板数量: {NumberFormatter.FormatNumber(newAmount)}");
            }
        }

        /// <summary>
        /// 立即初始化背包界面（无延迟）
        /// </summary>
        private System.Collections.IEnumerator InitializeInventoryImmediate()
        {
            // 等待关键系统初始化（最多等待几帧）
            int maxWaitFrames = 10;
            int waitFrames = 0;
            
            while ((DigManager.Instance?.Player == null || ItemManager.Instance == null) && waitFrames < maxWaitFrames)
            {
                yield return null;
                waitFrames++;
            }
            
            // 🔧 强制同步PlayerData到ItemManager，确保数据一致性
            if (ItemPlayerDataBridge.Instance != null)
            {
                ItemPlayerDataBridge.Instance.SyncPlayerDataToItems();
                Debug.Log("[InventoryUI] 强制同步PlayerData到ItemManager");
            }
            
            // 再等待一帧，确保同步完成
            yield return null;
            
            // 立即打开背包
            OpenInventory();
            
            // 立即刷新玩家状态
            RefreshPlayerStatus();
            
            Debug.Log($"[InventoryUI] 背包界面初始化完成，等待了{waitFrames + 1}帧");
        }

        /// <summary>
        /// 刷新玩家状态显示（金币和净资产）
        /// </summary>
        public void RefreshPlayerStatus()
        {
            if (DigManager.Instance?.Player == null)
            {
                Debug.LogWarning("[InventoryUI] DigManager或Player未初始化，跳过状态刷新");
                return;
            }

            var player = DigManager.Instance.Player;

            // 更新金币显示（金币不再是Item，直接从PlayerData读取）
            if (goldNumText != null)
            {
                goldNumText.text = NumberFormatter.FormatNumber(player.Gold);
                Debug.Log($"[InventoryUI] 刷新金币显示: {NumberFormatter.FormatNumber(player.Gold)}");
            }

            // 更新净资产显示
            if (networthText != null)
            {
                networthText.text = NumberFormatter.FormatNumber(player.NetWorth);
                Debug.Log($"[InventoryUI] 刷新净资产显示: {NumberFormatter.FormatNumber(player.NetWorth)}");
            }
        }

        /// <summary>
        /// 显示消息
        /// </summary>
        private void ShowMessage(string message)
        {
            Debug.Log($"[InventoryUI] {message}");
            // 这里可以显示UI提示
        }

        /// <summary>
        /// 设置数量选择器
        /// </summary>
        private void SetupQuantitySelector(ConfigSystem.ItemConfig config, PlayerItem playerItem)
        {
            bool showQuantitySelector = config.CanUse && 
                (config.GetUseType() == ItemSystem.ItemUseType.Immediate || 
                 config.GetUseType() == ItemSystem.ItemUseType.Synthesis);
            
            if (quantitySelector != null)
            {
                quantitySelector.SetActive(showQuantitySelector);
            }
            
            // 设置碎片合成预览
            SetupFragmentPreview(config, playerItem);
            
            if (showQuantitySelector)
            {
                _maxSelectableQuantity = playerItem.Quantity;
                
                // 碎片类型的特殊处理
                if (config.SubType == "Fragment")
                {
                    // 解析EffectData JSON字符串
                    var effectData = new Dictionary<string, string>();
                    if (!string.IsNullOrEmpty(config.EffectData))
                    {
                        try
                        {
                            var cleanJson = config.EffectData.Replace("\"", "").Replace("{", "").Replace("}", "");
                            var pairs = cleanJson.Split(',');
                            foreach (var pair in pairs)
                            {
                                var keyValue = pair.Split(':');
                                if (keyValue.Length == 2)
                                {
                                    effectData[keyValue[0].Trim()] = keyValue[1].Trim();
                                }
                            }
                        }
                        catch (System.Exception e)
                        {
                            Debug.LogError($"解析EffectData失败: {e.Message}");
                        }
                    }
                    if (effectData.TryGetValue("requiredAmount", out var requiredStr))
                    {
                        int requiredAmount = int.Parse(requiredStr);
                        _maxSelectableQuantity = Mathf.FloorToInt(playerItem.Quantity / requiredAmount);
                        
                        // 🔧 修复：如果碎片不够合成一个，设置maxValue为0
                        if (_maxSelectableQuantity <= 0)
                        {
                            _maxSelectableQuantity = 0;
                            _selectedQuantity = 0;
                        }
                        else
                        {
                            _selectedQuantity = 1;
                        }
                        
                        // 设置滑条
                        if (quantitySlider != null)
                        {
                            quantitySlider.minValue = _maxSelectableQuantity > 0 ? 1 : 0;
                            quantitySlider.maxValue = Mathf.Max(1, _maxSelectableQuantity); // 至少为1避免slider错误
                            quantitySlider.value = _selectedQuantity;
                            quantitySlider.wholeNumbers = true;
                            quantitySlider.interactable = _maxSelectableQuantity > 0; // 碎片不够时禁用slider
                        }
                    }
                    else
                    {
                        _selectedQuantity = 1;
                        if (quantitySlider != null)
                        {
                            quantitySlider.minValue = 1;
                            quantitySlider.maxValue = _maxSelectableQuantity;
                            quantitySlider.value = _selectedQuantity;
                            quantitySlider.wholeNumbers = true;
                        }
                    }
                }
                else
                {
                    _selectedQuantity = 1;
                    // 设置滑条
                    if (quantitySlider != null)
                    {
                        quantitySlider.minValue = 1;
                        quantitySlider.maxValue = _maxSelectableQuantity;
                        quantitySlider.value = _selectedQuantity;
                        quantitySlider.wholeNumbers = true;
                    }
                }
                
                // 更新数量文本
                UpdateQuantitySelectorText();
                
                // 设置按钮状态
                UpdateQuantityButtons();
            }
        }

        /// <summary>
        /// 调整选择数量
        /// </summary>
        private void AdjustQuantity(int delta)
        {
            _selectedQuantity = Mathf.Clamp(_selectedQuantity + delta, 1, _maxSelectableQuantity);
            
            if (quantitySlider != null)
                quantitySlider.value = _selectedQuantity;
                
            UpdateQuantitySelectorText();
            UpdateQuantityButtons();
        }

        /// <summary>
        /// 滑条数量变化回调
        /// </summary>
        private void OnQuantitySliderChanged(float value)
        {
            _selectedQuantity = Mathf.RoundToInt(value);
            UpdateQuantitySelectorText();
            UpdateQuantityButtons();
        }

        /// <summary>
        /// 更新数量选择器文本
        /// </summary>
        private void UpdateQuantitySelectorText()
        {
            if (quantitySelectorText != null)
            {
                // 🔧 修复：对于碎片合成，显示"想合成x个/最多能合成y个"
                if (_selectedItem != null)
                {
                    var config = ConfigManager.Instance.GetItemConfig(_selectedItem.ItemID);
                    if (config != null && config.SubType == "Fragment")
                    {
                        quantitySelectorText.text = $"{_selectedQuantity}/{_maxSelectableQuantity}";
                    }
                    else
                    {
                        quantitySelectorText.text = $"数量 {_selectedQuantity}/{_maxSelectableQuantity}";
                    }
                }
                else
                {
                    quantitySelectorText.text = $"数量 {_selectedQuantity}/{_maxSelectableQuantity}";
                }
            }
        }

        /// <summary>
        /// 更新数量按钮状态
        /// </summary>
        private void UpdateQuantityButtons()
        {
            if (decreaseButton != null)
                decreaseButton.interactable = _selectedQuantity > 1;
                
            if (increaseButton != null)
                increaseButton.interactable = _selectedQuantity < _maxSelectableQuantity;
        }

        /// <summary>
        /// 显示获取途径（使用新的ResourceSourcePopup系统）
        /// </summary>
        private void ShowObtainMethod()
        {
            if (_selectedItem == null)
                return;

            // 🎯 使用新的全局ResourceSourcePopup系统，传递按钮的transform用于智能识别Canvas层级
            ResourceSourcePopup.ShowItemSourceByID(_selectedItem.ItemID, obtainMethodButton?.transform);
            
            Debug.Log($"[InventoryUI] 显示获取途径: ItemID={_selectedItem.ItemID}");
        }

        /// <summary>
        /// 关闭获取途径面板
        /// </summary>
        private void CloseObtainMethod()
        {
            if (obtainMethodPanel != null)
            {
                obtainMethodPanel.SetActive(false);
                Debug.Log("[InventoryUI] 获取途径面板已关闭");
            }
        }

        /// <summary>
        /// 设置碎片合成预览
        /// </summary>
        private void SetupFragmentPreview(ConfigSystem.ItemConfig config, PlayerItem playerItem)
        {
            bool isFragment = config.SubType == "Fragment";
            
            if (fragmentPreview != null)
            {
                fragmentPreview.SetActive(isFragment);
            }

            if (isFragment)
            {
                itemDetailDescription.text = "";
                itemDetailDesTitle.text = "合成物品";
            }
            else
            {
                itemDetailDesTitle.text = "物品详情";
            }
            
            if (isFragment)
            {
                // 解析EffectData JSON字符串
                var effectData = new Dictionary<string, string>();
                if (!string.IsNullOrEmpty(config.EffectData))
                {
                    try
                    {
                        Debug.Log($"[InventoryUI] 原始EffectData: {config.EffectData}");
                        var cleanJson = config.EffectData.Replace("\"", "").Replace("{", "").Replace("}", "");
                        Debug.Log($"[InventoryUI] 清理后的JSON: {cleanJson}");
                        var pairs = cleanJson.Split(',');
                        foreach (var pair in pairs)
                        {
                            var keyValue = pair.Split(':');
                            if (keyValue.Length == 2)
                            {
                                effectData[keyValue[0].Trim()] = keyValue[1].Trim();
                                Debug.Log($"[InventoryUI] 解析键值对: {keyValue[0].Trim()} = {keyValue[1].Trim()}");
                            }
                        }
                    }
                    catch (System.Exception e)
                    {
                        Debug.LogError($"解析EffectData失败: {e.Message}");
                    }
                }
                
                // 获取所需碎片数量
                int requiredAmount = 20; // 默认值
                if (effectData.TryGetValue("requiredAmount", out var requiredStr))
                {
                    requiredAmount = int.Parse(requiredStr);
                    Debug.Log($"[InventoryUI] 从CSV读取到requiredAmount: {requiredAmount}");
                }
                else
                {
                    Debug.LogWarning($"[InventoryUI] 无法从EffectData读取requiredAmount，使用默认值: {requiredAmount}");
                    Debug.LogWarning($"[InventoryUI] EffectData内容: {config.EffectData}");
                    Debug.LogWarning($"[InventoryUI] 解析后的effectData: {string.Join(", ", effectData.Select(kvp => $"{kvp.Key}={kvp.Value}"))}");
                }
                
                // 获取合成结果名称
                string resultName = "未知宝物";
                if (effectData.TryGetValue("resultName", out var nameStr))
                {
                    resultName = nameStr;
                }
                
                // 检查合成目标类型：宝物还是物品
                string resultTreasureID = null;
                int resultItemID = 0;
                
                if (effectData.TryGetValue("resultTreasureID", out var treasureIDStr))
                {
                    resultTreasureID = treasureIDStr;
                }
                else if (effectData.TryGetValue("resultItemID", out var itemIDStr))
                {
                    if (int.TryParse(itemIDStr, out resultItemID))
                    {
                        Debug.Log($"[InventoryUI] 合成目标是物品，ID: {resultItemID}");
                    }
                }
                
                // 设置合成结果名称
                if (fragmentResultName != null)
                {
                    fragmentResultName.text = resultName;
                }
                
                // 设置合成进度（显示玩家拥有数量/合成一个所需要的数量）
                if (fragmentProgressText != null)
                {
                    int currentAmount = playerItem.Quantity;
                    fragmentProgressText.text = $"{currentAmount}/{requiredAmount}";
                }
                
                // 设置合成结果图标
                if (!string.IsNullOrEmpty(resultTreasureID))
                {
                    // 合成目标是宝物
                    LoadTreasureIcon(resultTreasureID);
                }
                else if (resultItemID > 0)
                {
                    // 合成目标是物品
                    LoadItemIcon(resultItemID);
                }
                
                Debug.Log($"[InventoryUI] 碎片合成预览: {config.DisplayName} -> {resultName}");
            }
        }

        /// <summary>
        /// 加载宝物图标（支持字符串ID）
        /// </summary>
        private void LoadTreasureIcon(string treasureID)
        {
            if (fragmentResultIcon == null || string.IsNullOrEmpty(treasureID)) 
                return;
            
            // 🎯 直接使用优化的加载方法，跳过LoadItemIcon
            LoadFragmentTargetIconDirect(treasureID);
        }
        
        /// <summary>
        /// 加载物品图标（用于合成预览）
        /// </summary>
        private void LoadItemIcon(int itemID)
        {
            if (fragmentResultIcon == null || itemID <= 0)
                return;
            
            var itemConfig = ConfigManager.Instance.GetItemConfig(itemID);
            if (itemConfig == null)
            {
                Debug.LogError($"[InventoryUI] 找不到物品配置，ID: {itemID}");
                return;
            }
            
            if (string.IsNullOrEmpty(itemConfig.IconPath))
            {
                Debug.LogError($"[InventoryUI] 物品图标路径为空，ID: {itemID}");
                return;
            }
            
            Debug.Log($"[InventoryUI] 开始加载物品图标，ID: {itemID}, Path: {itemConfig.IconPath}");
            
            // 使用Addressables加载物品图标
            UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(itemConfig.IconPath).Completed += (handle) =>
            {
                if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                {
                    if (fragmentResultIcon != null) // 确保组件还存在
                    {
                        fragmentResultIcon.sprite = handle.Result;
                        Debug.Log($"[InventoryUI] ✅ 成功加载物品图标: {itemConfig.IconPath}");
                    }
                }
                else
                {
                    Debug.LogError($"[InventoryUI] ❌ 加载物品图标失败: {itemConfig.IconPath}");
                }
            };
        }
        
        /// <summary>
        /// 直接从Addressables加载碎片目标图标
        /// </summary>
        private async void LoadFragmentTargetIconDirect(string treasureID)
        {
            if (fragmentResultIcon == null || string.IsNullOrEmpty(treasureID))
                return;
                
            // 获取宝物配置以获取显示名称
            var treasureConfig = ConfigSystem.ConfigManager.Instance?.GetTreasureConfigByName(treasureID);
            if (treasureConfig == null)
                return;

            // 🎯 按照实际Addressables Key格式尝试加载
            string[] possiblePaths = {
                treasureConfig.DisplayName,                    // 直接使用显示名: "炫灵魂珠" ⭐
                treasureConfig.DisplayName + ".PNG",          // 显示名+扩展名: "炫灵魂珠.PNG"
                "Treasures/" + treasureConfig.DisplayName,    // 带路径: "Treasures/炫灵魂珠"
                treasureConfig.IconPath,                      // 原始路径: "Treasures/炫灵魂珠"
                treasureConfig.IconPath + ".PNG",             // 原始路径+扩展名
                treasureID,                                   // 直接用ID: "T_GoldStarAltar"
                "Treasures/" + treasureID                     // ID+路径: "Treasures/T_GoldStarAltar"
            };

            foreach (var path in possiblePaths)
            {
                try
                {
                    Debug.Log($"[InventoryUI] 尝试加载碎片目标图标: {path}");
                    var handle = UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(path);
                    var sprite = await handle.Task;
                    if (sprite != null)
                    {
                        fragmentResultIcon.sprite = sprite;
                        Debug.Log($"[InventoryUI] ✅ 成功加载碎片目标图标: {path}");
                        return;
                    }
                }
                catch (System.Exception e)
                {
                    Debug.Log($"[InventoryUI] ❌ 加载失败: {path} - {e.Message}");
                }
            }
            
            Debug.LogWarning($"[InventoryUI] 所有路径都无法加载碎片目标图标: {treasureID}");
        }

        private void OnDestroy()
        {
            // 清理事件监听
            if (ItemManager.Instance != null)
            {
                ItemManager.Instance.OnInventoryChanged -= RefreshInventory;
                ItemManager.Instance.OnItemChanged -= OnItemChanged;
            }
            
            // 清理PlayerData变化监听（静态事件）
            DigManager.OnPlayerDataChanged -= RefreshPlayerStatus;

            // 释放图标缓存
            foreach (var sprite in _iconCache.Values)
            {
                if (sprite != null)
                    Addressables.Release(sprite);
            }
            _iconCache.Clear();
        }

        // ================== 调试接口 ==================

        [ContextMenu("打开背包")]
        public void OpenInventoryFromMenu()
        {
            OpenInventory();
        }

        [ContextMenu("添加测试物品")]
        public void AddTestItemsFromMenu()
        {
            if (ItemManager.Instance != null)
            {
                ItemManager.Instance.AddTestItems();
            }
        }
    }
}
