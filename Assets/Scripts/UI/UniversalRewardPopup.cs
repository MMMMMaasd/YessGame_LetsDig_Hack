using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;
using ItemSystem;

namespace UI
{
    /// <summary>
    /// 通用奖励弹窗 - 显示"恭喜获得"类型的奖励
    /// </summary>
    public class UniversalRewardPopup : MonoBehaviour
    {
        [Header("弹窗组件")]
        [SerializeField] private GameObject popupPanel;              // 弹窗面板
        [SerializeField] private TextMeshProUGUI titleText;          // 标题文本（如"恭喜获得"）
        [SerializeField] private Transform rewardContainer;          // 奖励物品容器（GridLayoutGroup）
        [SerializeField] private GameObject itemSlotPrefab;          // ItemSlot预制体（和背包界面使用相同的预制体）
        [SerializeField] private Button backgroundButton;           // 背景按钮（用于点击关闭）
        
        [Header("动画设置")]
        [SerializeField] private float showDuration = 2f;           // 显示时长（秒）
        [SerializeField] private float fadeInTime = 0.3f;           // 淡入时间
        [SerializeField] private float fadeOutTime = 0.3f;          // 淡出时间
        
        [Header("音效")]
        [SerializeField] private string rewardSoundKey = "reward_sound"; // 奖励音效Key
        
        // 私有变量
        private bool _canClose = false;
        private bool _isShowing = false;
        private CanvasGroup _canvasGroup;
        
        // 奖励数据结构
        [System.Serializable]
        public class RewardData
        {
            public string itemName;        // 物品名称
            public int quantity;           // 数量
            public string iconPath;        // 图标路径（Addressables）
            public string displayName;     // 显示名称
            public string rarityString;    // 稀有度字符串
            public bool isTreasure;        // 是否是宝物（用于区分宝物和道具）
        }
        
        
        void Awake()
        {
            Debug.Log("[UniversalRewardPopup] Awake被调用");
            InitializeComponents();
        }
        
        void InitializeComponents()
        {
            // 获取CanvasGroup组件
            _canvasGroup = GetComponent<CanvasGroup>();
            if (_canvasGroup == null)
                _canvasGroup = gameObject.AddComponent<CanvasGroup>();
            
            // 🔥 确保 rewardContainer 是场景实例，不是 Prefab Asset
            if (rewardContainer == null || string.IsNullOrEmpty(rewardContainer.gameObject.scene.name))
            {
                Debug.LogWarning("[UniversalRewardPopup] ⚠️ rewardContainer 为null或不是场景实例，尝试自动查找...");
                
                // 尝试通过路径查找
                Transform scrollView = transform.Find("RewardScrollView");
                if (scrollView == null)
                    scrollView = transform.Find("ScrollView");
                
                if (scrollView != null)
                {
                    Transform viewport = scrollView.Find("Viewport");
                    if (viewport != null)
                    {
                        Transform content = viewport.Find("Content");
                        if (content != null)
                        {
                            rewardContainer = content;
                            Debug.Log($"[UniversalRewardPopup] ✅ 自动找到 rewardContainer: {GetGameObjectPath(rewardContainer.gameObject)}");
                        }
                    }
                }
                
                if (rewardContainer == null || string.IsNullOrEmpty(rewardContainer.gameObject.scene.name))
                {
                    Debug.LogError("[UniversalRewardPopup] ❌ rewardContainer 不是场景实例！");
                    if (rewardContainer != null)
                    {
                        Debug.LogError($"  - rewardContainer路径: {GetGameObjectPath(rewardContainer.gameObject)}");
                    }
                    Debug.LogError($"  - 请确保在 Inspector 中拖拽的是 场景中的对象，而不是 Prefab！");
                }
            }
            else
            {
                Debug.Log($"[UniversalRewardPopup] ✅ rewardContainer 检查通过: {GetGameObjectPath(rewardContainer.gameObject)}");
            }
            
            // 绑定背景按钮事件
            if (backgroundButton != null)
                backgroundButton.onClick.AddListener(OnBackgroundClick);
            
            // 🔧 确保弹窗在Canvas中居中显示
            SetupCenterPosition();
            
            // 初始状态隐藏
            if (popupPanel != null)
                popupPanel.SetActive(false);
        }
        
        /// <summary>
        /// 获取GameObject的完整路径
        /// </summary>
        private string GetGameObjectPath(GameObject obj)
        {
            string path = obj.name;
            Transform parent = obj.transform.parent;
            while (parent != null)
            {
                path = parent.name + "/" + path;
                parent = parent.parent;
            }
            return path;
        }
        
        /// <summary>
        /// 设置弹窗填充整个Canvas（作为全屏覆盖层）
        /// </summary>
        void SetupCenterPosition()
        {
            RectTransform rectTransform = GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                // 设置锚点填充整个父容器（Canvas）
                rectTransform.anchorMin = Vector2.zero;
                rectTransform.anchorMax = Vector2.one;
                
                // 设置偏移为0，使其完全填充
                rectTransform.offsetMin = Vector2.zero;
                rectTransform.offsetMax = Vector2.zero;
                
                // 确保缩放和位置正常
                rectTransform.localScale = Vector3.one;
                rectTransform.localPosition = Vector3.zero;
                
                Debug.Log($"[UniversalRewardPopup] 设置弹窗填充整个Canvas");
            }
        }
        
        /// <summary>
        /// 显示奖励弹窗
        /// </summary>
        /// <param name="title">标题文本</param>
        /// <param name="rewards">奖励列表</param>
        /// <param name="onComplete">完成回调</param>
        public void ShowRewardPopup(string title, List<RewardData> rewards, System.Action onComplete = null)
        {
            if (_isShowing) return;
            
            Debug.Log($"[UniversalRewardPopup] 显示奖励弹窗: {title}");
            _isShowing = true;
            _canClose = true; // 立即允许关闭
            
            // 设置标题
            if (titleText != null)
                titleText.text = title;
            
            // 创建奖励物品显示
            CreateRewardItems(rewards);
            
            // 确保居中位置
            SetupCenterPosition();
            
            // 直接显示弹窗，无复杂动画
            if (popupPanel != null)
                popupPanel.SetActive(true);
                
            // 设置透明度
            if (_canvasGroup != null)
                _canvasGroup.alpha = 1f;
            
            // 保存完成回调
            if (onComplete != null)
            {
                StartCoroutine(WaitForClose(onComplete));
            }
        }
        
        /// <summary>
        /// 等待弹窗关闭后执行回调
        /// </summary>
        System.Collections.IEnumerator WaitForClose(System.Action onComplete)
        {
            while (_isShowing)
            {
                yield return null;
            }
            onComplete?.Invoke();
        }
        
        /// <summary>
        /// 创建奖励物品显示 - 使用ItemSlot预制体（和背包界面一样）
        /// </summary>
        void CreateRewardItems(List<RewardData> rewards)
        {
            if (rewardContainer == null || itemSlotPrefab == null) 
            {
                Debug.LogError("[UniversalRewardPopup] rewardContainer或itemSlotPrefab未设置");
                return;
            }
            
            // 清除现有物品
            foreach (Transform child in rewardContainer)
            {
                Destroy(child.gameObject);
            }
            
            // 创建新的奖励物品 - 使用ItemSlot预制体
            foreach (var reward in rewards)
            {
                GameObject slot = Instantiate(itemSlotPrefab, rewardContainer);
                slot.name = $"RewardSlot_{reward.itemName}";
                
                // 设置ItemSlot（参考InventoryUI.SetupItemSlot）
                SetupItemSlot(slot, reward);
                
                Debug.Log($"[UniversalRewardPopup] 创建奖励ItemSlot: {reward.displayName} x{reward.quantity}");
            }
        }
        
        /// <summary>
        /// 设置ItemSlot（完全参考InventoryUI的SetupItemSlot方法，使用相同的路径）
        /// </summary>
        private void SetupItemSlot(GameObject slot, RewardData reward)
        {
            // 1. 设置物品图标（路径：RarityBG/IconArea/Icon）
            var iconImage = slot.transform.Find("RarityBG/IconArea/Icon")?.GetComponent<Image>();
            if (iconImage != null && !string.IsNullOrEmpty(reward.iconPath))
            {
                LoadItemIcon(reward.iconPath, iconImage);
            }

            // 2. 设置物品名称（路径：Name）
            var nameText = slot.transform.Find("Name")?.GetComponent<TextMeshProUGUI>();
            if (nameText != null)
            {
                nameText.text = reward.displayName;
            }

            // 3. 设置物品数量（路径：RarityBG/TagPos/tag/Quantity）
            var quantityText = slot.transform.Find("RarityBG/TagPos/tag/Quantity")?.GetComponent<TextMeshProUGUI>();
            if (quantityText != null)
            {
                quantityText.text = NumberFormatter.FormatNumber(reward.quantity);
            }

            // 4. 设置稀有度背景（路径：RarityBG）
            var rarityBg = slot.transform.Find("RarityBG")?.GetComponent<Image>();
            if (rarityBg != null)
            {
                rarityBg.color = GetRarityColor(reward);
            }
            
            // 5. 根据稀有度设置特效（路径：Glow_Effect）
            var glow_effect = slot.transform.Find("Glow_Effect")?.GetComponent<ParticleSystem>();
            if (glow_effect != null)
            {
                ItemSystem.ItemRarity rarity = ParseItemRarity(reward.rarityString);
                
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
        
        /// <summary>
        /// 加载物品图标（参考InventoryUI.LoadItemIcon）
        /// </summary>
        private void LoadItemIcon(string iconPath, Image targetImage)
        {
            if (string.IsNullOrEmpty(iconPath) || targetImage == null)
                return;

            // 从CSV的IconPath提取Addressables Key（参考InventoryUI）
            string addressableKey = ExtractAddressableKey(iconPath);

            // 从Addressables加载图标
            var handle = UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(addressableKey);
            handle.Completed += (operation) =>
            {
                if (operation.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded && targetImage != null)
                {
                    targetImage.sprite = operation.Result;
                    Debug.Log($"[UniversalRewardPopup] 成功加载物品图标: {addressableKey}");
                }
                else
                {
                    Debug.LogWarning($"[UniversalRewardPopup] 加载物品图标失败: {addressableKey}");
                }
            };
        }

        /// <summary>
        /// 从CSV路径提取Addressables Key（参考InventoryUI）
        /// </summary>
        private string ExtractAddressableKey(string iconPath)
        {
            // 宝物路径处理：Treasures/炫灵魂珠 → 炫灵魂珠
            if (iconPath.StartsWith("Treasures/"))
            {
                return iconPath.Substring(10);
            }
            
            // 普通物品图标：Icons/gold → gold_icon
            if (iconPath.StartsWith("Icons/"))
            {
                string iconName = iconPath.Substring(6);
                return $"{iconName}_icon";
            }
            
            // 如果格式不匹配，直接使用原路径
            return iconPath;
        }

        /// <summary>
        /// 获取稀有度颜色（参考InventoryUI.GetRarityColor）
        /// </summary>
        private Color GetRarityColor(RewardData reward)
        {
            // 特殊处理金币和元宝
            if (reward.itemName == "金币")
            {
                return Color.white;
            }
            
            if (reward.itemName == "元宝")
            {
                return new Color(1f, 0.8f, 0f, 1f);
            }

            // 解析稀有度
            ItemSystem.ItemRarity rarity = ParseItemRarity(reward.rarityString);
            
            // 使用GameConfigManager获取颜色
            if (GameConfigManager.Instance != null)
            {
                return GameConfigManager.Instance.GetItemRarityColor(rarity);
            }
            
            // 回退到默认颜色
            return rarity switch
            {
                ItemSystem.ItemRarity.Common => new Color(1f, 1f, 1f, 1f),      // 白色
                ItemSystem.ItemRarity.Rare => new Color(0.2f, 0.6f, 1f, 1f),    // 蓝色
                ItemSystem.ItemRarity.Epic => new Color(0.6f, 0.2f, 1f, 1f),    // 紫色
                ItemSystem.ItemRarity.Legendary => new Color(1f, 0.6f, 0f, 1f), // 橙色
                ItemSystem.ItemRarity.Mythic => new Color(1f, 0.2f, 0.2f, 1f),  // 红色
                _ => Color.white
            };
        }

        /// <summary>
        /// 解析物品稀有度字符串
        /// </summary>
        private ItemSystem.ItemRarity ParseItemRarity(string rarityString)
        {
            if (string.IsNullOrEmpty(rarityString))
                return ItemSystem.ItemRarity.Common;

            if (System.Enum.TryParse<ItemSystem.ItemRarity>(rarityString, true, out var rarity))
            {
                return rarity;
            }

            return ItemSystem.ItemRarity.Common;
        }
        
        /// <summary>
        /// 设置奖励背景颜色（根据稀有度）
        /// </summary>
        void SetRewardBackgroundColor(Image backgroundImage, RewardData reward)
        {
            if (backgroundImage == null || GameConfigManager.Instance == null) return;
            
            // 特殊处理金币和元宝
            if (reward.itemName == "金币")
            {
                backgroundImage.color = Color.white;
                return;
            }
            
            if (reward.itemName == "元宝")
            {
                backgroundImage.color = new Color(1f, 0.8f, 0f, 1f);
                return;
            }
            
            // 🔥 如果有稀有度字符串，优先使用
            if (!string.IsNullOrEmpty(reward.rarityString))
            {
                if (reward.isTreasure)
                {
                    // ✅ 宝物：使用 TreasureRarityConfig
                    if (System.Enum.TryParse<TreasureRarity>(reward.rarityString, true, out var treasureRarity))
                    {
                        Color rarityColor = GameConfigManager.Instance.GetRarityColor(treasureRarity); // ✅ 正确的方法名
                        backgroundImage.color = rarityColor;
                        Debug.Log($"[UniversalRewardPopup] 设置宝物背景颜色: {reward.itemName} ({reward.rarityString}) -> {rarityColor}");
                        return;
                    }
                }
                else
                {
                    // ✅ 道具（包括灵魄）：使用 ItemRarityConfig
                    if (System.Enum.TryParse<ItemSystem.ItemRarity>(reward.rarityString, true, out var itemRarity))
                    {
                        Color rarityColor = GameConfigManager.Instance.GetItemRarityColor(itemRarity);
                        backgroundImage.color = rarityColor;
                        Debug.Log($"[UniversalRewardPopup] 设置道具背景颜色: {reward.itemName} ({reward.rarityString}) -> {rarityColor}");
                        return;
                    }
                }
            }
            
            // 回退方案：从配置中查找
            var itemConfig = ConfigSystem.ConfigManager.Instance.GetItemConfigByName(reward.itemName);
            if (itemConfig != null)
            {
                if (System.Enum.TryParse<ItemSystem.ItemRarity>(itemConfig.Rarity, true, out var rarity))
                {
                    Color rarityColor = GameConfigManager.Instance.GetItemRarityColor(rarity);
                    backgroundImage.color = rarityColor;
                    Debug.Log($"[UniversalRewardPopup] 设置奖励背景颜色(回退): {reward.itemName} ({itemConfig.Rarity}) -> {rarityColor}");
                }
                else
                {
                    Debug.LogWarning($"[UniversalRewardPopup] 无法解析物品稀有度: {reward.itemName} -> {itemConfig.Rarity}");
                    backgroundImage.color = Color.white;
                }
            }
            else
            {
                Debug.LogWarning($"[UniversalRewardPopup] 未找到物品配置: {reward.itemName}");
                backgroundImage.color = Color.white;
            }
        }
        
        /// <summary>
        /// 显示弹窗协程
        /// </summary>
        IEnumerator ShowPopupCoroutine(System.Action onComplete)
        {
            // 播放奖励音效
            if (!string.IsNullOrEmpty(rewardSoundKey))
            {
                // TODO: 播放音效
                // AudioManager.Instance.PlaySound(rewardSoundKey);
            }
            
            // 显示面板
            if (popupPanel != null)
                popupPanel.SetActive(true);
            
            // 淡入动画
            yield return StartCoroutine(FadeIn());
            
            // 等待指定时间后允许关闭
            yield return new WaitForSeconds(showDuration);
            _canClose = true;
            
            Debug.Log("[UniversalRewardPopup] 弹窗现在可以关闭了");
            
            // 如果有完成回调，调用它
            onComplete?.Invoke();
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
        /// 背景点击事件
        /// </summary>
        void OnBackgroundClick()
        {
            if (_canClose)
            {
                ClosePopup();
            }
            else
            {
                Debug.Log("[UniversalRewardPopup] 弹窗还不能关闭，请稍等...");
            }
        }
        
        /// <summary>
        /// 关闭弹窗
        /// </summary>
        public void ClosePopup()
        {
            if (!_isShowing) return;
            
            Debug.Log("[UniversalRewardPopup] 关闭弹窗并销毁");
            _isShowing = false;
            _canClose = false;
            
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
            // 淡出动画
            yield return StartCoroutine(FadeOut());
            
            // 隐藏面板
            if (popupPanel != null)
                popupPanel.SetActive(false);
            
            _isShowing = false;
            _canClose = false;
            
            Debug.Log("[UniversalRewardPopup] 弹窗已关闭");
        }
        
        /// <summary>
        /// 便捷方法：显示单个物品奖励
        /// </summary>
        public void ShowSingleReward(string itemName, int quantity, string iconPath, string displayName, System.Action onComplete = null)
        {
            var rewards = new List<RewardData>
            {
                new RewardData
                {
                    itemName = itemName,
                    quantity = quantity,
                    iconPath = iconPath,
                    displayName = displayName
                }
            };
            
            ShowRewardPopup("恭喜获得", rewards, onComplete);
        }
        
        /// <summary>
        /// 便捷方法：显示俸禄奖励
        /// </summary>
        public void ShowSalaryRewards(Dictionary<string, int> salaryDict, System.Action onComplete = null)
        {
            ShowItemRewards("俸禄发放", salaryDict, onComplete);
        }
        
        /// <summary>
        /// 通用方法：显示物品奖励（可被任何界面调用）
        /// </summary>
        public void ShowItemRewards(string title, Dictionary<string, int> itemDict, System.Action onComplete = null)
        {
            var rewards = new List<RewardData>();
            
            foreach (var item in itemDict)
            {
                string iconPath = GetItemIconPath(item.Key);
                string displayName = GetItemDisplayName(item.Key);
                
                if (!string.IsNullOrEmpty(iconPath))
                {
                    rewards.Add(new RewardData
                    {
                        itemName = item.Key,
                        quantity = item.Value,
                        iconPath = iconPath,
                        displayName = displayName
                    });
                }
            }
            
            if (rewards.Count > 0)
            {
                ShowRewardPopup(title, rewards, onComplete);
            }
            else
            {
                Debug.LogWarning($"[UniversalRewardPopup] 没有有效的奖励数据可显示");
            }
        }
        
        /// <summary>
        /// 智能获取物品图标路径
        /// </summary>
        string GetItemIconPath(string itemName)
        {
            // 特殊处理金币
            if (itemName == "金币")
            {
                return "gold_icon";
            }
            
            // 特殊处理元宝
            if (itemName == "元宝")
            {
                return "ingot_icon";
            }
            
            // 其他所有物品都通过ItemConfig获取图标路径
            var itemConfig = ConfigSystem.ConfigManager.Instance.GetItemConfigByName(itemName);
            if (itemConfig != null && !string.IsNullOrEmpty(itemConfig.IconPath))
            {
                return itemConfig.IconPath;
            }
            
            Debug.LogWarning($"[UniversalRewardPopup] 未找到物品图标路径: {itemName}");
            return "";
        }
        
        /// <summary>
        /// 智能获取物品显示名称
        /// </summary>
        string GetItemDisplayName(string itemName)
        {
            // 特殊处理金币和元宝
            if (itemName == "金币" || itemName == "元宝")
            {
                return itemName;
            }
            
            // 从ItemConfig获取显示名称
            var itemConfig = ConfigSystem.ConfigManager.Instance.GetItemConfigByName(itemName);
            if (itemConfig != null && !string.IsNullOrEmpty(itemConfig.DisplayName))
            {
                return itemConfig.DisplayName;
            }
            
            // 如果找不到配置，返回原始名称
            return itemName;
        }
    }
}
