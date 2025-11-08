using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

namespace UI
{
    /// <summary>
    /// 通用物品详情弹窗 - 显示物品详细信息
    /// </summary>
    public class UniversalItemDetailPopup : MonoBehaviour
    {
        [Header("弹窗组件")]
        [SerializeField] private GameObject popupPanel;              // 弹窗面板
        [SerializeField] private GameObject contentPanel;            // 内容面板（点击不关闭）
        [SerializeField] private Button backgroundButton;           // 背景按钮（点击关闭）
        
        [Header("物品信息显示")]
        [SerializeField] private Image itemIcon;                    // 物品图标
        [SerializeField] private TextMeshProUGUI itemNameText;       // 物品名称
        [SerializeField] private TextMeshProUGUI itemDescText;       // 物品描述
        [SerializeField] private TextMeshProUGUI itemOwnedCountText; // 拥有数量
        
        [Header("动画设置")]
        [SerializeField] private float fadeInTime = 0.2f;           // 淡入时间
        [SerializeField] private float fadeOutTime = 0.2f;          // 淡出时间
        [SerializeField] private float scaleAnimTime = 0.3f;        // 缩放动画时间
        
        // 私有变量
        private bool _isShowing = false;
        private CanvasGroup _canvasGroup;
        private RectTransform _contentRect;
        
        // 公开属性
        public bool IsShowing => _isShowing;
        
        // 物品详情数据结构
        [System.Serializable]
        public class ItemDetailData
        {
            public string itemName;           // 物品名称
            public string displayName;        // 显示名称
            public string description;        // 描述
            public string iconPath;          // 图标路径
            public int ownedCount;           // 拥有数量
        }
        
        
        void Awake()
        {
            Debug.Log("[UniversalItemDetailPopup] Awake被调用");
            InitializeComponents();
        }
        
        void InitializeComponents()
        {
            // 获取组件
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            
            if (contentPanel != null)
                _contentRect = contentPanel.GetComponent<RectTransform>();
            
            // 绑定背景按钮事件
            if (backgroundButton != null)
                backgroundButton.onClick.AddListener(ClosePopup);
            
            // 为内容面板添加点击阻止组件 - 阻止事件冒泡到背景按钮
            if (contentPanel != null)
            {
                // 确保内容面板有Image组件（用于接收射线检测）
                var contentImage = contentPanel.GetComponent<Image>();
                if (contentImage == null)
                {
                    contentImage = contentPanel.AddComponent<Image>();
                    contentImage.color = Color.clear; // 透明但可接收点击
                }
                
                var eventTrigger = contentPanel.GetComponent<EventTrigger>();
                if (eventTrigger == null)
                    eventTrigger = contentPanel.AddComponent<EventTrigger>();
                
                // 清除旧的触发器
                eventTrigger.triggers.Clear();
                
                // 添加点击事件，阻止事件冒泡
                var clickEntry = new EventTrigger.Entry();
                clickEntry.eventID = EventTriggerType.PointerClick;
                clickEntry.callback.AddListener((data) => { 
                    Debug.Log("[UniversalItemDetailPopup] 点击了内容面板，阻止关闭");
                    // 停止事件传播
                    data.Use();
                });
                eventTrigger.triggers.Add(clickEntry);
                
                // 添加指针按下事件，也阻止冒泡
                var downEntry = new EventTrigger.Entry();
                downEntry.eventID = EventTriggerType.PointerDown;
                downEntry.callback.AddListener((data) => { 
                    Debug.Log("[UniversalItemDetailPopup] 指针按下内容面板");
                    data.Use();
                });
                eventTrigger.triggers.Add(downEntry);
            }
            
            // 初始状态隐藏
            if (popupPanel != null)
                popupPanel.SetActive(false);
        }
        
        /// <summary>
        /// 显示物品详情弹窗（在屏幕中央）
        /// </summary>
        public void ShowItemDetail(ItemDetailData itemData)
        {
            ShowItemDetailAtPosition(itemData, Vector2.zero, false);
        }
        
        /// <summary>
        /// 在指定位置附近显示物品详情弹窗
        /// </summary>
        public void ShowItemDetailAtPosition(ItemDetailData itemData, Vector2 localPosition, bool usePosition = true)
        {
            if (_isShowing) return;
            
            Debug.Log($"[UniversalItemDetailPopup] 显示物品详情: {itemData.itemName}");
            _isShowing = true;
            
            // 设置物品信息
            SetItemInfo(itemData);
            
            // 设置弹窗位置
            if (usePosition && _contentRect != null)
            {
                SetPopupPosition(localPosition);
            }
            
            // 直接显示弹窗，不用复杂动画
            if (popupPanel != null)
                popupPanel.SetActive(true);
                
            // 设置初始状态
            if (_canvasGroup != null)
                _canvasGroup.alpha = 1f;
                
            if (_contentRect != null)
                _contentRect.localScale = Vector3.one;
        }
        
        /// <summary>
        /// 根据物品名称显示详情（从配置中获取信息）
        /// </summary>
        public void ShowItemDetailByName(string itemName)
        {
            ItemDetailData itemData = CreateItemDetailData(itemName);
            if (itemData != null)
            {
                ShowItemDetail(itemData);
            }
        }
        
        /// <summary>
        /// 在指定UI元素附近显示物品详情
        /// </summary>
        public void ShowItemDetailByNameNearUI(string itemName, RectTransform targetUI)
        {
            ItemDetailData itemData = CreateItemDetailData(itemName);
            if (itemData != null && targetUI != null)
            {
                // 将UI位置转换为世界坐标
                Vector3 worldPos = targetUI.position;
                ShowItemDetailAtPosition(itemData, worldPos, true);
            }
        }
        
        /// <summary>
        /// 智能创建物品详情数据（可被任何系统调用）
        /// </summary>
        public ItemDetailData CreateItemDetailData(string itemName)
        {
            ItemDetailData itemData = new ItemDetailData();
            
            // 特殊处理金币
            if (itemName == "金币")
            {
                itemData.itemName = "金币";
                itemData.displayName = "金币";
                itemData.description = "通用货币，用于购买各种物品和服务";
                itemData.iconPath = "gold_icon";
                
                // 获取玩家拥有的金币数量
                var player = DigManager.Instance?.Player;
                itemData.ownedCount = player != null ? (int)player.Gold : 0;
                return itemData;
            }
            
            // 特殊处理元宝
            if (itemName == "元宝")
            {
                itemData.itemName = "元宝";
                itemData.displayName = "元宝";
                itemData.description = "珍贵的充值货币，用于购买高级物品";
                itemData.iconPath = "ingot_icon";
                
                // 获取玩家拥有的元宝数量
                var player = DigManager.Instance?.Player;
                itemData.ownedCount = player != null ? (int)player.Ingots : 0;
                return itemData;
            }
            
            // 地契也是Item，通过ItemManager获取
            
            // 从ItemConfig获取信息
            var itemConfig = ConfigSystem.ConfigManager.Instance.GetItemConfigByName(itemName);
            if (itemConfig != null)
            {
                itemData.itemName = itemConfig.Name;
                itemData.displayName = itemConfig.DisplayName;
                itemData.description = itemConfig.Description;
                itemData.iconPath = itemConfig.IconPath;
                
                // 获取玩家拥有的物品数量
                itemData.ownedCount = ItemSystem.ItemManager.Instance.GetItemQuantity(itemConfig.ID);
                return itemData;
            }
            
            Debug.LogWarning($"[UniversalItemDetailPopup] 未找到物品配置: {itemName}");
            return null;
        }
        
        /// <summary>
        /// 显示自定义物品详情（允许外部传入完整数据）
        /// </summary>
        public void ShowCustomItemDetail(string itemName, string displayName, string description, string iconPath, int ownedCount)
        {
            ItemDetailData itemData = new ItemDetailData
            {
                itemName = itemName,
                displayName = displayName,
                description = description,
                iconPath = iconPath,
                ownedCount = ownedCount
            };
            
            ShowItemDetail(itemData);
        }
        
        /// <summary>
        /// 设置物品信息
        /// </summary>
        void SetItemInfo(ItemDetailData itemData)
        {
            // 设置文本信息
            if (itemNameText != null)
                itemNameText.text = itemData.displayName;
                
            if (itemDescText != null)
                itemDescText.text = itemData.description;
                
            if (itemOwnedCountText != null)
                itemOwnedCountText.text = $"拥有 {FormatNumber(itemData.ownedCount)}";
            
            // 加载物品图标
            if (itemIcon != null && !string.IsNullOrEmpty(itemData.iconPath))
            {
                LoadItemIcon(itemData.iconPath, itemData.itemName);
            }
        }
        
        /// <summary>
        /// 加载物品图标
        /// </summary>
        void LoadItemIcon(string iconPath, string itemName)
        {
            UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(iconPath).Completed += (handle) =>
            {
                if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                {
                    if (itemIcon != null)
                    {
                        itemIcon.sprite = handle.Result;
                        Debug.Log($"[UniversalItemDetailPopup] 成功加载物品图标: {iconPath} for {itemName}");
                    }
                }
                else
                {
                    Debug.LogWarning($"[UniversalItemDetailPopup] 加载物品图标失败: {iconPath} for {itemName}");
                }
            };
        }
        
        /// <summary>
        /// 显示弹窗协程
        /// </summary>
        IEnumerator ShowPopupCoroutine()
        {
            // 显示面板
            if (popupPanel != null)
                popupPanel.SetActive(true);
            
            // 同时进行淡入和缩放动画
            StartCoroutine(FadeIn());
            yield return StartCoroutine(ScaleIn());
        }
        
        /// <summary>
        /// 淡入动画
        /// </summary>
        IEnumerator FadeIn()
        {
            float elapsed = 0f;
            _canvasGroup.alpha = 0f;
            
            while (elapsed < fadeInTime)
            {
                elapsed += Time.deltaTime;
                _canvasGroup.alpha = Mathf.Lerp(0f, 1f, elapsed / fadeInTime);
                yield return null;
            }
            
            _canvasGroup.alpha = 1f;
        }
        
        /// <summary>
        /// 缩放进入动画
        /// </summary>
        IEnumerator ScaleIn()
        {
            if (_contentRect == null) yield break;
            
            float elapsed = 0f;
            Vector3 startScale = Vector3.zero;
            Vector3 targetScale = Vector3.one;
            
            _contentRect.localScale = startScale;
            
            while (elapsed < scaleAnimTime)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / scaleAnimTime;
                
                // 使用缓动函数让动画更自然
                float easedProgress = Mathf.Sin(progress * Mathf.PI * 0.5f);
                _contentRect.localScale = Vector3.Lerp(startScale, targetScale, easedProgress);
                yield return null;
            }
            
            _contentRect.localScale = targetScale;
        }
        
        /// <summary>
        /// 淡出动画
        /// </summary>
        IEnumerator FadeOut()
        {
            float elapsed = 0f;
            float startAlpha = _canvasGroup.alpha;
            
            while (elapsed < fadeOutTime)
            {
                elapsed += Time.deltaTime;
                _canvasGroup.alpha = Mathf.Lerp(startAlpha, 0f, elapsed / fadeOutTime);
                yield return null;
            }
            
            _canvasGroup.alpha = 0f;
        }
        
        /// <summary>
        /// 缩放退出动画
        /// </summary>
        IEnumerator ScaleOut()
        {
            if (_contentRect == null) yield break;
            
            float elapsed = 0f;
            Vector3 startScale = _contentRect.localScale;
            Vector3 targetScale = Vector3.zero;
            
            while (elapsed < scaleAnimTime)
            {
                elapsed += Time.deltaTime;
                float progress = elapsed / scaleAnimTime;
                _contentRect.localScale = Vector3.Lerp(startScale, targetScale, progress);
                yield return null;
            }
            
            _contentRect.localScale = targetScale;
        }
        
        /// <summary>
        /// 关闭弹窗
        /// </summary>
        public void ClosePopup()
        {
            if (!_isShowing) return;
            
            Debug.Log("[UniversalItemDetailPopup] 关闭弹窗并销毁");
            _isShowing = false;
            
            // 直接销毁对象
            if (gameObject != null)
            {
                Destroy(gameObject);
            }
        }
        
        /// <summary>
        /// 关闭弹窗协程
        /// </summary>
        IEnumerator ClosePopupCoroutine()
        {
            // 同时进行淡出和缩放动画
            StartCoroutine(FadeOut());
            yield return StartCoroutine(ScaleOut());
            
            // 隐藏面板
            if (popupPanel != null)
                popupPanel.SetActive(false);
            
            _isShowing = false;
            
            Debug.Log("[UniversalItemDetailPopup] 物品详情弹窗已关闭");
        }
        
        /// <summary>
        /// 设置弹窗位置
        /// </summary>
        void SetPopupPosition(Vector2 targetLocalPosition)
        {
            if (_contentRect == null) return;
            
            Debug.Log($"[UniversalItemDetailPopup] 设置弹窗位置，目标本地坐标: {targetLocalPosition}");
            
            // 获取弹窗尺寸
            Vector2 popupSize = _contentRect.sizeDelta;
            
            // 获取Canvas信息用于边界检查
            Canvas canvas = GetComponentInParent<Canvas>();
            RectTransform canvasRect = canvas?.transform as RectTransform;
            Vector2 canvasSize = canvasRect?.sizeDelta ?? new Vector2(1920, 1080);
            
            // 计算偏移位置（在目标UI的右侧显示，类似未解锁banner）
            Vector2 offset = new Vector2(popupSize.x * 0.6f, 20f); // 向右偏移，稍微向上
            Vector2 desiredPosition = targetLocalPosition + offset;
            
            // 边界检查 - 确保弹窗不超出屏幕
            float halfWidth = popupSize.x * 0.5f;
            float halfHeight = popupSize.y * 0.5f;
            
            // 水平边界检查
            if (desiredPosition.x + halfWidth > canvasSize.x * 0.5f)
            {
                // 如果右侧超出，显示在左侧
                desiredPosition.x = targetLocalPosition.x - popupSize.x * 0.6f;
            }
            if (desiredPosition.x - halfWidth < -canvasSize.x * 0.5f)
            {
                // 如果左侧也超出，居中显示
                desiredPosition.x = 0;
            }
            
            // 垂直边界检查
            if (desiredPosition.y + halfHeight > canvasSize.y * 0.5f)
            {
                desiredPosition.y = canvasSize.y * 0.5f - halfHeight - 20f;
            }
            if (desiredPosition.y - halfHeight < -canvasSize.y * 0.5f)
            {
                desiredPosition.y = -canvasSize.y * 0.5f + halfHeight + 20f;
            }
            
            // 设置弹窗位置
            _contentRect.anchoredPosition = desiredPosition;
            
            Debug.Log($"[UniversalItemDetailPopup] 最终弹窗位置: {desiredPosition}");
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
