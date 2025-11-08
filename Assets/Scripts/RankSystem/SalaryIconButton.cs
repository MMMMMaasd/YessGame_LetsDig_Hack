using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UI;

namespace RankSystem
{
    /// <summary>
    /// 俸禄图标按钮组件 - 可点击查看详情
    /// </summary>
    public class SalaryIconButton : MonoBehaviour
    {
        [Header("UI组件")]
        [SerializeField] private Button button;                     // 按钮组件
        [SerializeField] private Image iconImage;                   // 图标Image（子对象）
        [SerializeField] private TextMeshProUGUI quantityText;      // 数量文本
        
        [Header("视觉反馈")]
        [SerializeField] private float pressScale = 0.95f;          // 按下时的缩放
        [SerializeField] private float animDuration = 0.1f;         // 动画时长
        
        // 私有变量
        private string _itemName;
        private int _quantity;
        private string _iconPath;
        private RectTransform _rectTransform;
        private Vector3 _originalScale;
        private GameObject _itemDetailPopupPrefab;
        private bool _iconLoaded = false;
        
        void Awake()
        {
            InitializeComponents();
        }
        
        void InitializeComponents()
        {
            // 获取组件
            if (button == null)
                button = GetComponent<Button>();
            
            if (button == null)
                button = gameObject.AddComponent<Button>();
            
            _rectTransform = GetComponent<RectTransform>();
            _originalScale = _rectTransform.localScale;
            
            // 如果没有指定子对象的Image，尝试自动查找
            if (iconImage == null)
            {
                Debug.Log($"[SalaryIconButton] 开始查找iconImage组件...");
                
                // 查找名为"Icon"的子对象
                var iconChild = transform.Find("Icon");
                if (iconChild != null)
                {
                    iconImage = iconChild.GetComponent<Image>();
                    Debug.Log($"[SalaryIconButton] 通过名称找到Icon: {iconChild.name}");
                }
                else
                {
                    Debug.Log($"[SalaryIconButton] 未找到名为Icon的子对象，查找其他Image组件");
                    
                    // 查找第二个Image组件（跳过根对象的背景）
                    Image[] allImages = GetComponentsInChildren<Image>();
                    Debug.Log($"[SalaryIconButton] 找到 {allImages.Length} 个Image组件");
                    
                    for (int i = 0; i < allImages.Length; i++)
                    {
                        Debug.Log($"[SalaryIconButton] Image[{i}]: {allImages[i].name}");
                    }
                    
                    if (allImages.Length > 1)
                    {
                        iconImage = allImages[1];
                        Debug.Log($"[SalaryIconButton] 使用第二个Image组件: {iconImage.name}");
                    }
                }
            }
            
            if (iconImage != null)
            {
                Debug.Log($"[SalaryIconButton] 最终使用的iconImage: {iconImage.name}");
            }
            else
            {
                Debug.LogError("[SalaryIconButton] 未找到可用的iconImage组件！");
            }
            
            // 查找数量文本
            if (quantityText == null)
                quantityText = GetComponentInChildren<TextMeshProUGUI>();
            
            // 绑定按钮事件
            if (button != null)
            {
                button.onClick.AddListener(OnButtonClick);
                
                // 添加按下和抬起的视觉反馈
                var eventTrigger = gameObject.GetComponent<UnityEngine.EventSystems.EventTrigger>();
                if (eventTrigger == null)
                    eventTrigger = gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
                
                // 按下事件
                var pointerDown = new UnityEngine.EventSystems.EventTrigger.Entry();
                pointerDown.eventID = UnityEngine.EventSystems.EventTriggerType.PointerDown;
                pointerDown.callback.AddListener((data) => { OnPointerDown(); });
                eventTrigger.triggers.Add(pointerDown);
                
                // 抬起事件
                var pointerUp = new UnityEngine.EventSystems.EventTrigger.Entry();
                pointerUp.eventID = UnityEngine.EventSystems.EventTriggerType.PointerUp;
                pointerUp.callback.AddListener((data) => { OnPointerUp(); });
                eventTrigger.triggers.Add(pointerUp);
            }
        }
        
        /// <summary>
        /// 设置俸禄数据
        /// </summary>
        public void SetSalaryData(string itemName, int quantity, string iconPath, GameObject itemDetailPopupPrefab = null)
        {
            // 🔧 修复：确保组件已初始化
            if (iconImage == null)
            {
                Debug.Log($"[SalaryIconButton] iconImage为null，强制重新初始化组件");
                InitializeComponents();
            }
            
            // 检查是否需要重新加载图标
            bool needLoadIcon = !_iconLoaded || _iconPath != iconPath;
            
            _itemName = itemName;
            _quantity = quantity;
            _iconPath = iconPath;
            _itemDetailPopupPrefab = itemDetailPopupPrefab;
            
            // 🆕 设置背景颜色（根据物品稀有度）
            SetBackgroundColor(itemName);
            
            // 设置数量文本
            if (quantityText == null)
                quantityText = GetComponentInChildren<TextMeshProUGUI>();
                
            if (quantityText != null)
            {
                quantityText.text = FormatNumber(quantity);
            }
            
            // 加载图标
            if (iconImage != null && !string.IsNullOrEmpty(iconPath))
            {
                if (needLoadIcon)
                {
                    Debug.Log($"[SalaryIconButton] 准备加载图标: {iconPath} for {itemName}");
                    LoadIcon();
                }
                else
                {
                    Debug.Log($"[SalaryIconButton] 图标已加载，跳过: {iconPath} for {itemName}");
                }
            }
            else
            {
                if (iconImage == null)
                    Debug.LogError($"[SalaryIconButton] 初始化后iconImage仍为null，检查SalaryIconPrefab结构: {itemName}");
                if (string.IsNullOrEmpty(iconPath))
                    Debug.LogError($"[SalaryIconButton] iconPath为空，无法加载图标: {itemName}");
            }
            
            Debug.Log($"[SalaryIconButton] 设置俸禄数据: {itemName} x{quantity}, 需要加载图标: {needLoadIcon}");
        }
        
        /// <summary>
        /// 设置背景颜色（根据物品类型和稀有度）
        /// </summary>
        void SetBackgroundColor(string itemName)
        {
            var bgImage = GetComponent<Image>();
            if (bgImage == null)
            {
                Debug.LogError($"[SalaryIconButton] GetComponent<Image>() 返回null！{itemName}");
                return;
            }
            
            // 金币使用金色
            if (itemName == "金币" || itemName.Contains("Gold") || itemName.Contains("gold"))
            {
                bgImage.color = new Color(1f, 0.84f, 0f, 1f); // 金色
                Debug.Log($"[SalaryIconButton] ✅ 设置金色背景: {itemName}");
                return;
            }
            
            // 🔴 从ItemManager获取物品配置（使用ItemRarity系统）
            if (ItemSystem.ItemManager.Instance != null)
            {
                // 通过ItemManager获取所有物品配置
                for (int itemId = 1; itemId <= 100; itemId++) // 假设物品ID范围在1-100
                {
                    var itemConfig = ItemSystem.ItemManager.Instance.GetItemConfig(itemId);
                    if (itemConfig != null && itemConfig.Name == itemName)
                    {
                        // 🆕 使用ItemRarity系统而非TreasureRarity
                        if (System.Enum.TryParse<ItemSystem.ItemRarity>(itemConfig.Rarity, out var itemRarity))
                        {
                            // 🆕 从GameConfigManager获取物品稀有度颜色（注意使用GetItemRarityColor）
                            if (GameConfigManager.Instance != null && GameConfigManager.Instance.IsItemRarityConfigInitialized())
                            {
                                var rarityColor = GameConfigManager.Instance.GetItemRarityColor(itemRarity);
                                bgImage.color = rarityColor;
                                Debug.Log($"[SalaryIconButton] ✅ 设置物品背景颜色: {itemName} (ID:{itemId}) -> 稀有度{itemConfig.Rarity} -> {rarityColor}");
                                return;
                            }
                            else
                            {
                                Debug.LogWarning($"[SalaryIconButton] GameConfigManager未初始化ItemRarityConfig！");
                            }
                        }
                        else
                        {
                            Debug.LogWarning($"[SalaryIconButton] 无法解析物品稀有度: {itemConfig.Rarity}");
                            bgImage.color = Color.white;
                        }
                        return;
                    }
                }
                Debug.LogWarning($"[SalaryIconButton] 未找到物品配置: {itemName}");
            }
            else
            {
                Debug.LogWarning($"[SalaryIconButton] ItemManager.Instance 为 null！");
            }
            
            // 默认白色
            bgImage.color = Color.white;
            Debug.Log($"[SalaryIconButton] ⚪ 使用默认白色背景: {itemName}");
        }
        
        /// <summary>
        /// 加载图标
        /// </summary>
        void LoadIcon()
        {
            Debug.Log($"[SalaryIconButton] 开始加载图标: {_iconPath} for {_itemName}");
            Debug.Log($"[SalaryIconButton] iconImage组件状态: {(iconImage != null ? iconImage.name : "null")}");
            
            _iconLoaded = true; // 标记为已加载，避免重复
            
            UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(_iconPath).Completed += (handle) =>
            {
                if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                {
                    if (iconImage != null)
                    {
                        iconImage.sprite = handle.Result;
                        Debug.Log($"[SalaryIconButton] 成功设置图标到 {iconImage.name}: {_iconPath} for {_itemName}");
                        Debug.Log($"[SalaryIconButton] 图标Sprite名称: {handle.Result.name}");
                    }
                    else
                    {
                        Debug.LogError($"[SalaryIconButton] iconImage为null，无法设置图标: {_iconPath} for {_itemName}");
                    }
                }
                else
                {
                    Debug.LogWarning($"[SalaryIconButton] 加载俸禄图标失败: {_iconPath} for {_itemName}, 状态: {handle.Status}");
                }
            };
        }
        
        /// <summary>
        /// 按钮点击事件
        /// </summary>
        void OnButtonClick()
        {
            Debug.Log($"[SalaryIconButton] 点击俸禄图标: {_itemName}");
            
            // 动态实例化物品详情弹窗
            if (_itemDetailPopupPrefab != null)
            {
                // 找到当前界面的Canvas
                Canvas currentCanvas = GetComponentInParent<Canvas>();
                if (currentCanvas == null)
                {
                    Debug.LogError("[SalaryIconButton] 无法找到父Canvas");
                    return;
                }
                
                // 在Canvas下创建弹窗
                GameObject popupObj = Instantiate(_itemDetailPopupPrefab, currentCanvas.transform);
                var itemDetailPopup = popupObj.GetComponent<UI.UniversalItemDetailPopup>();
                
                if (itemDetailPopup != null)
                {
                    // 创建物品数据并显示
                    var itemData = itemDetailPopup.CreateItemDetailData(_itemName);
                    if (itemData != null)
                    {
                        Debug.Log($"[SalaryIconButton] 显示物品详情: {_itemName}");
                        // 在当前UI位置附近显示弹窗
                        itemDetailPopup.ShowItemDetailAtPosition(itemData, _rectTransform.anchoredPosition, true);
                    }
                    else
                    {
                        Debug.LogWarning($"[SalaryIconButton] 无法创建物品数据: {_itemName}");
                        Destroy(popupObj);
                    }
                }
                else
                {
                    Debug.LogError("[SalaryIconButton] 弹窗预制体上没有UniversalItemDetailPopup组件");
                    Destroy(popupObj);
                }
            }
            else
            {
                Debug.LogWarning("[SalaryIconButton] ItemDetailPopupPrefab未设置");
            }
        }
        
        /// <summary>
        /// 指针按下事件
        /// </summary>
        void OnPointerDown()
        {
            StopAllCoroutines();
            StartCoroutine(ScaleAnimation(_originalScale * pressScale));
        }
        
        /// <summary>
        /// 指针抬起事件
        /// </summary>
        void OnPointerUp()
        {
            StopAllCoroutines();
            StartCoroutine(ScaleAnimation(_originalScale));
        }
        
        /// <summary>
        /// 缩放动画
        /// </summary>
        System.Collections.IEnumerator ScaleAnimation(Vector3 targetScale)
        {
            Vector3 startScale = _rectTransform.localScale;
            float elapsed = 0f;
            
            while (elapsed < animDuration)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / animDuration;
                _rectTransform.localScale = Vector3.Lerp(startScale, targetScale, progress);
                yield return null;
            }
            
            _rectTransform.localScale = targetScale;
        }
        
        /// <summary>
        /// 格式化数字显示
        /// </summary>
        string FormatNumber(int number)
        {
            if (number >= 10000000) // 千万
                return (number / 10000000f).ToString("F1") + "千万";
            else if (number >= 1000000) // 百万
                return (number / 1000000f).ToString("F1") + "百万";
            else if (number >= 10000) // 万
                return (number / 10000f).ToString("F1") + "万";
            else if (number >= 1000) // 千
                return (number / 1000f).ToString("F1") + "千";
            else
                return number.ToString();
        }
    }
}

