using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TreasureSystem
{
    /// <summary>
    /// 宝物碎片收集UI管理器
    /// 显示所有宝物的碎片收集进度
    /// </summary>
    public class TreasureFragmentCollectionUI : MonoBehaviour
    {
        [Header("UI组件")]
        [SerializeField] private GameObject fragmentPopup;              // 碎片收集弹窗
        [SerializeField] private Transform fragmentGridContent;         // 碎片网格内容区
        [SerializeField] private GameObject fragmentItemPrefab;         // 碎片Item预制体
        [SerializeField] private Button closeButton;                    // 关闭按钮
        
        [Header("碎片兑换弹窗")]
        [SerializeField] private FragmentExchangePopup exchangePopup;   // 兑换弹窗
        
        private List<GameObject> _spawnedItems = new List<GameObject>();
        private List<TreasureFragmentData> _fragmentDataList = new List<TreasureFragmentData>();
        
        private void Awake()
        {
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(ClosePopup);
            }
        }
        
        private void OnEnable()
        {
            // 🎯 订阅ItemManager的库存变化事件，实时更新碎片数量
            if (ItemSystem.ItemManager.Instance != null)
            {
                ItemSystem.ItemManager.Instance.OnInventoryChanged += OnInventoryChanged;
                Debug.Log("[TreasureFragmentCollectionUI] ✅ 已订阅ItemManager.OnInventoryChanged事件");
            }
            
            // 🎯 订阅PlayerData变化事件，实时更新宝物拥有状态
            DigManager.OnPlayerDataChanged += OnPlayerDataChanged;
        }
        
        private void OnDisable()
        {
            // 🎯 取消订阅，防止内存泄漏
            if (ItemSystem.ItemManager.Instance != null)
            {
                ItemSystem.ItemManager.Instance.OnInventoryChanged -= OnInventoryChanged;
            }
            
            DigManager.OnPlayerDataChanged -= OnPlayerDataChanged;
        }
        
        private void OnDestroy()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(ClosePopup);
            }
            
            // 🎯 确保取消订阅
            if (ItemSystem.ItemManager.Instance != null)
            {
                ItemSystem.ItemManager.Instance.OnInventoryChanged -= OnInventoryChanged;
            }
            
            DigManager.OnPlayerDataChanged -= OnPlayerDataChanged;
        }
        
        /// <summary>
        /// 🎯 当物品库存变化时自动刷新UI
        /// </summary>
        private void OnInventoryChanged()
        {
            // 只有在弹窗打开时才刷新
            if (fragmentPopup != null && fragmentPopup.activeSelf)
            {
                Debug.Log("[TreasureFragmentCollectionUI] 📦 检测到物品库存变化，自动刷新碎片UI");
                RefreshGrid();
            }
        }
        
        /// <summary>
        /// 🎯 当玩家数据变化时自动刷新UI（例如获得新宝物）
        /// </summary>
        private void OnPlayerDataChanged()
        {
            // 只有在弹窗打开时才刷新
            if (fragmentPopup != null && fragmentPopup.activeSelf)
            {
                Debug.Log("[TreasureFragmentCollectionUI] 💎 检测到玩家数据变化，自动刷新碎片UI");
                RefreshGrid();
            }
        }
        
        /// <summary>
        /// 打开碎片收集弹窗
        /// </summary>
        public void OpenPopup()
        {
            Debug.Log("[TreasureFragmentCollectionUI] 打开碎片收集弹窗");
            
            if (fragmentPopup != null)
            {
                fragmentPopup.SetActive(true);
            }
            
            LoadFragmentData();
            GenerateFragmentGrid();
        }
        
        /// <summary>
        /// 关闭碎片收集弹窗
        /// </summary>
        public void ClosePopup()
        {
            Debug.Log("[TreasureFragmentCollectionUI] 关闭碎片收集弹窗");
            
            if (fragmentPopup != null)
            {
                fragmentPopup.SetActive(false);
            }
        }
        
        /// <summary>
        /// 🎯 加载所有宝物的碎片数据（从ItemManager实时获取）
        /// </summary>
        private void LoadFragmentData()
        {
            _fragmentDataList.Clear();
            
            // 获取所有宝物配置
            var allTreasures = ConfigSystem.ConfigManager.Instance?.GetAllTreasureConfigs();
            if (allTreasures == null || !allTreasures.Any())
            {
                Debug.LogWarning("[TreasureFragmentCollectionUI] 没有宝物配置数据");
                return;
            }
            
            // 获取玩家数据
            var playerData = DigManager.Instance?.Player;
            if (playerData == null)
            {
                Debug.LogError("[TreasureFragmentCollectionUI] 无法获取玩家数据");
                return;
            }
            
            Debug.Log($"[TreasureFragmentCollectionUI] ========== 开始加载碎片数据 ==========");
            
            int totalFragmentsFound = 0;
            foreach (var treasureConfig in allTreasures)
            {
                // 获取碎片ItemID
                int fragmentItemID = treasureConfig.FragmentItemID;
                if (fragmentItemID <= 0) 
                {
                    // 该宝物没有碎片系统，跳过
                    continue;
                }
                
                // 🎯 从ItemManager实时获取玩家拥有的碎片数量
                int ownedFragments = 0;
                if (ItemSystem.ItemManager.Instance != null)
                {
                    ownedFragments = ItemSystem.ItemManager.Instance.GetItemAmount(fragmentItemID);
                }
                
                // 检查玩家是否已拥有该宝物
                bool isOwned = playerData.Inventory.Exists(t => t.Template?.Treasure_ID == treasureConfig.Name);
                
                // 创建碎片数据
                var fragmentData = new TreasureFragmentData
                {
                    TreasureID = treasureConfig.ID,
                    TreasureName = treasureConfig.DisplayName,
                    IconPath = treasureConfig.IconPath,
                    FragmentItemID = fragmentItemID,
                    OwnedFragments = ownedFragments,
                    RequiredFragments = treasureConfig.RequiredFragments,
                    IsOwned = isOwned,
                    Rarity = treasureConfig.Rarity // 🆕 添加稀有度
                };
                
                _fragmentDataList.Add(fragmentData);
                
                // 🎯 调试日志：显示每个宝物的碎片状态
                if (ownedFragments > 0)
                {
                    Debug.Log($"[TreasureFragmentCollectionUI]    📦 {treasureConfig.DisplayName}: {ownedFragments}/{treasureConfig.RequiredFragments} 碎片 (ItemID: {fragmentItemID}, 已拥有宝物: {isOwned})");
                    totalFragmentsFound++;
                }
            }
            
            // 🎯 排序：按稀有度降序（先天→完美→极品→上品→中品→下品→凡品）
            _fragmentDataList = _fragmentDataList
                .OrderBy(d => GetRarityOrder(d.Rarity))  // 稀有度优先
                .ThenByDescending(d => d.OwnedFragments) // 然后按拥有数量
                .ThenBy(d => d.TreasureName)             // 最后按名称
                .ToList();
            
            Debug.Log($"[TreasureFragmentCollectionUI] ✅ 加载完成：共 {_fragmentDataList.Count} 个宝物，其中 {totalFragmentsFound} 个有碎片");
            Debug.Log($"[TreasureFragmentCollectionUI] ==========================================");
        }
        
        /// <summary>
        /// 生成碎片网格
        /// </summary>
        private void GenerateFragmentGrid()
        {
            // 清空旧的Item
            foreach (var item in _spawnedItems)
            {
                if (item != null) Destroy(item);
            }
            _spawnedItems.Clear();
            
            if (fragmentItemPrefab == null || fragmentGridContent == null)
            {
                Debug.LogError("[TreasureFragmentCollectionUI] 预制体或容器未设置");
                return;
            }
            
            // 生成新的Item
            foreach (var fragmentData in _fragmentDataList)
            {
                GameObject itemObj = Instantiate(fragmentItemPrefab, fragmentGridContent);
                var fragmentItem = itemObj.GetComponent<TreasureFragmentItem>();
                
                if (fragmentItem != null)
                {
                    fragmentItem.Initialize(fragmentData, this);
                }
                
                _spawnedItems.Add(itemObj);
            }
            
            Debug.Log($"[TreasureFragmentCollectionUI] 生成了 {_spawnedItems.Count} 个碎片Item");
        }
        
        /// <summary>
        /// 打开碎片兑换弹窗
        /// </summary>
        public void OpenExchangePopup(TreasureFragmentData fragmentData)
        {
            Debug.Log($"[TreasureFragmentCollectionUI] 打开兑换弹窗: {fragmentData.TreasureName}");
            
            if (exchangePopup != null)
            {
                exchangePopup.OpenPopup(fragmentData);
            }
            else
            {
                Debug.LogError("[TreasureFragmentCollectionUI] 兑换弹窗未设置");
            }
        }
        
        /// <summary>
        /// 刷新碎片网格（兑换后调用）
        /// </summary>
        public void RefreshGrid()
        {
            Debug.Log("[TreasureFragmentCollectionUI] 刷新碎片网格");
            LoadFragmentData();
            GenerateFragmentGrid();
        }
        
        /// <summary>
        /// 🆕 获取稀有度排序值（数值越小越稀有）
        /// 先天 > 完美 > 极品 > 上品 > 中品 > 下品 > 凡品
        /// </summary>
        private int GetRarityOrder(string rarity)
        {
            switch (rarity)
            {
                case "先天": return 0;  // 最稀有
                case "完美": return 1;
                case "极品": return 2;
                case "上品": return 3;
                case "中品": return 4;
                case "下品": return 5;
                case "凡品": return 6;
                default: return 999; // 未知稀有度排最后
            }
        }
    }
    
    /// <summary>
    /// 宝物碎片数据
    /// </summary>
    [System.Serializable]
    public class TreasureFragmentData
    {
        public int TreasureID;              // 宝物ID
        public string TreasureName;         // 宝物名称
        public string IconPath;             // 图标路径
        public int FragmentItemID;          // 碎片ItemID
        public int OwnedFragments;          // 玩家拥有的碎片数量
        public int RequiredFragments;       // 合成所需碎片数量
        public bool IsOwned;                // 是否已拥有该宝物
        public string Rarity;               // 🆕 宝物稀有度
    }
}

