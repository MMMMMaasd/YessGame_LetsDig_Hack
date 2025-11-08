using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using System.Linq;

namespace TreasureSystem
{
    /// <summary>
    /// 碎片兑换弹窗
    /// 允许玩家用碎片兑换宝物或宝物灵魄
    /// </summary>
    public class FragmentExchangePopup : MonoBehaviour
    {
        [Header("UI组件")]
        [SerializeField] private GameObject exchangePopup;          // 兑换弹窗
        [SerializeField] private Image treasureIcon;                // 宝物图标
        [SerializeField] private TextMeshProUGUI treasureNameText;  // 宝物名称
        [SerializeField] private TextMeshProUGUI ownedStatusText;   // 拥有状态文本
        [SerializeField] private Slider fragmentSlider;             // 碎片进度条
        [SerializeField] private TextMeshProUGUI fragmentProgressText; // 碎片进度文本
        [SerializeField] private TextMeshProUGUI exchangeResultText; // 兑换结果文本（显示可兑换宝物或灵魄）
        [SerializeField] private Button exchangeButton;             // 兑换按钮
        [SerializeField] private Button closeButton;                // 关闭按钮
        
        private TreasureFragmentData _currentFragmentData;
        private TreasureFragmentCollectionUI _collectionUI;
        
        private void Awake()
        {
            if (exchangeButton != null)
            {
                exchangeButton.onClick.AddListener(OnExchangeButtonClick);
            }
            
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(ClosePopup);
            }
        }
        
        private void OnDestroy()
        {
            if (exchangeButton != null)
            {
                exchangeButton.onClick.RemoveListener(OnExchangeButtonClick);
            }
            
            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(ClosePopup);
            }
        }
        
        /// <summary>
        /// 打开兑换弹窗
        /// </summary>
        public void OpenPopup(TreasureFragmentData fragmentData)
        {
            _currentFragmentData = fragmentData;
            _collectionUI = GetComponentInParent<TreasureFragmentCollectionUI>();
            
            if (exchangePopup != null)
            {
                exchangePopup.SetActive(true);
            }
            
            RefreshUI();
        }
        
        /// <summary>
        /// 关闭兑换弹窗
        /// </summary>
        public void ClosePopup()
        {
            if (exchangePopup != null)
            {
                exchangePopup.SetActive(false);
            }
        }
        
        /// <summary>
        /// 刷新UI显示
        /// </summary>
        private void RefreshUI()
        {
            if (_currentFragmentData == null) return;
            
            // 设置宝物名称
            if (treasureNameText != null)
            {
                treasureNameText.text = _currentFragmentData.TreasureName;
            }
            
            // 设置拥有状态
            if (ownedStatusText != null)
            {
                ownedStatusText.text = _currentFragmentData.IsOwned ? "已拥有" : "未拥有";
                ownedStatusText.color = _currentFragmentData.IsOwned ? Color.green : Color.red;
            }
            
            // 设置碎片进度
            if (fragmentSlider != null)
            {
                fragmentSlider.maxValue = _currentFragmentData.RequiredFragments;
                fragmentSlider.value = _currentFragmentData.OwnedFragments;
            }
            
            if (fragmentProgressText != null)
            {
                fragmentProgressText.text = $"{_currentFragmentData.OwnedFragments}/{_currentFragmentData.RequiredFragments}";
            }
            
            // 加载宝物图标
            LoadTreasureIcon();
            
            // 判断是否可兑换
            bool canExchange = _currentFragmentData.OwnedFragments >= _currentFragmentData.RequiredFragments;
            
            if (exchangeButton != null)
            {
                exchangeButton.interactable = canExchange;
            }
            
            // 设置兑换结果文本
            if (exchangeResultText != null)
            {
                if (canExchange)
                {
                    if (_currentFragmentData.IsOwned)
                    {
                        // 已拥有宝物，兑换灵魄
                        var treasureConfig = ConfigSystem.ConfigManager.Instance?.GetTreasureConfig(_currentFragmentData.TreasureID);
                        if (treasureConfig != null)
                        {
                            // 获取灵魄ItemID（假设是EssenceItemID，需要从Item.csv中获取）
                            string essenceItemName = $"{_currentFragmentData.TreasureName}灵魄";
                            var itemConfigs = ConfigSystem.ConfigManager.Instance?.GetAllItemConfigs();
                            var essenceItem = itemConfigs?.FirstOrDefault(item => item.DisplayName == essenceItemName);
                            
                            if (essenceItem != null)
                            {
                                exchangeResultText.text = $"可兑换: {essenceItemName} x1";
                            }
                            else
                            {
                                exchangeResultText.text = $"可兑换: {_currentFragmentData.TreasureName}灵魄 x1";
                            }
                        }
                        else
                        {
                            exchangeResultText.text = $"可兑换: {_currentFragmentData.TreasureName}灵魄 x1";
                        }
                    }
                    else
                    {
                        // 未拥有宝物，兑换宝物
                        exchangeResultText.text = $"可兑换: {_currentFragmentData.TreasureName}";
                    }
                }
                else
                {
                    int needed = _currentFragmentData.RequiredFragments - _currentFragmentData.OwnedFragments;
                    exchangeResultText.text = $"还需 {needed} 个碎片";
                    exchangeResultText.color = Color.red;
                }
            }
            
            Debug.Log($"[FragmentExchangePopup] 刷新UI: {_currentFragmentData.TreasureName}, 可兑换: {canExchange}");
        }
        
        /// <summary>
        /// 加载宝物图标
        /// </summary>
        private void LoadTreasureIcon()
        {
            if (treasureIcon == null || string.IsNullOrEmpty(_currentFragmentData.IconPath))
            {
                return;
            }
            
            // 从IconPath中提取key
            string iconKey = _currentFragmentData.IconPath;
            if (iconKey.Contains("/"))
            {
                iconKey = iconKey.Substring(iconKey.LastIndexOf('/') + 1);
            }
            
            Addressables.LoadAssetAsync<Sprite>(iconKey).Completed += (handle) =>
            {
                if (handle.Status == AsyncOperationStatus.Succeeded && treasureIcon != null)
                {
                    treasureIcon.sprite = handle.Result;
                }
            };
        }
        
        /// <summary>
        /// 点击兑换按钮
        /// </summary>
        private void OnExchangeButtonClick()
        {
            if (_currentFragmentData == null) return;
            
            Debug.Log($"[FragmentExchangePopup] 兑换: {_currentFragmentData.TreasureName}");
            
            // 检查碎片是否足够
            if (_currentFragmentData.OwnedFragments < _currentFragmentData.RequiredFragments)
            {
                Debug.LogWarning("[FragmentExchangePopup] 碎片数量不足");
                return;
            }
            
            // 消耗碎片
            if (ItemSystem.ItemManager.Instance != null)
            {
                ItemSystem.ItemManager.Instance.RemoveItem(_currentFragmentData.FragmentItemID, _currentFragmentData.RequiredFragments);
                Debug.Log($"[FragmentExchangePopup] 消耗碎片 x{_currentFragmentData.RequiredFragments}");
            }
            
            if (_currentFragmentData.IsOwned)
            {
                // 已拥有宝物，兑换灵魄
                ExchangeForEssence();
            }
            else
            {
                // 未拥有宝物，兑换宝物
                ExchangeForTreasure();
            }
            
            // 🎯 保存数据并触发全局事件
            if (DigManager.Instance != null)
            {
                DigManager.Instance.SavePlayerData();
                DigManager.Instance.NotifyPlayerDataChanged(); // 触发全局事件，通知所有界面更新
                Debug.Log("[FragmentExchangePopup] 📡 已触发OnPlayerDataChanged事件");
            }
            
            // 🎯 刷新收集UI（会自动通过事件触发，但手动调用确保立即刷新）
            if (_collectionUI != null)
            {
                _collectionUI.RefreshGrid();
            }
            
            // 关闭弹窗
            ClosePopup();
        }
        
        /// <summary>
        /// 兑换宝物
        /// </summary>
        private void ExchangeForTreasure()
        {
            var treasureConfig = ConfigSystem.ConfigManager.Instance?.GetTreasureConfig(_currentFragmentData.TreasureID);
            if (treasureConfig == null)
            {
                Debug.LogError($"[FragmentExchangePopup] 找不到宝物配置: {_currentFragmentData.TreasureID}");
                return;
            }
            
            // 创建宝物实例
            var treasure = CreateTreasureInstance(treasureConfig);
            
            // 添加到玩家库存
            if (DigManager.Instance?.Player != null)
            {
                DigManager.Instance.Player.Inventory.Add(treasure);
                Debug.Log($"[FragmentExchangePopup] ✅ 兑换宝物成功: {_currentFragmentData.TreasureName}");
            }
        }
        
        /// <summary>
        /// 兑换灵魄
        /// </summary>
        private void ExchangeForEssence()
        {
            // 获取灵魄ItemID
            string essenceItemName = $"{_currentFragmentData.TreasureName}灵魄";
            var itemConfigs = ConfigSystem.ConfigManager.Instance?.GetAllItemConfigs();
            var essenceItem = itemConfigs?.FirstOrDefault(item => item.DisplayName == essenceItemName);
            
            if (essenceItem != null && ItemSystem.ItemManager.Instance != null)
            {
                ItemSystem.ItemManager.Instance.AddItem(essenceItem.ID, 1);
                Debug.Log($"[FragmentExchangePopup] ✅ 兑换灵魄成功: {essenceItemName}");
            }
            else
            {
                Debug.LogWarning($"[FragmentExchangePopup] 找不到灵魄配置: {essenceItemName}");
            }
        }
        
        /// <summary>
        /// 创建宝物实例（从TreasureConfig）
        /// </summary>
        private TreasureInstance CreateTreasureInstance(ConfigSystem.TreasureConfig config)
        {
            // 使用构造函数创建宝物实例
            var treasure = new TreasureInstance(config.Name)
            {
                Level = 1,
                Quality = config.Quality,
                HasRankUp = false,
                CurrentRarity = TreasureRarity.凡品, // 默认从凡品开始
                Star = 0,
                StarProgress = 0,
                QualityFromEssence = 0
            };
            
            // 尝试解析稀有度
            if (System.Enum.TryParse<TreasureRarity>(config.Rarity, out var rarity))
            {
                treasure.CurrentRarity = rarity;
            }
            
            return treasure;
        }
    }
}

