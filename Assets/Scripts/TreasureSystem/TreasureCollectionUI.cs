using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TreasureSystem
{
    /// <summary>
    /// 宝物收藏界面 - 类似大掌柜门客的界面
    /// </summary>
    public class TreasureCollectionUI : MonoBehaviour
    {
        [Header("主要UI组件")]
        [SerializeField] private ScrollRect treasureScrollRect;      // 宝物滚动视图
        [SerializeField] private Transform treasureListContent;      // 宝物列表内容容器
        [SerializeField] private GameObject treasureItemPrefab;      // 宝物项预制体
        [SerializeField] private GameObject separatorPrefab;         // 分割线预制体
        
        [Header("顶部信息")]
        [SerializeField] private TextMeshProUGUI totalValueText;     // 总价值显示
        [SerializeField] private TextMeshProUGUI ownedCountText;     // 拥有数量显示
        [SerializeField] private TextMeshProUGUI totalIncomeText;    // 总收入显示（金币/访客）
        
        [Header("功能按钮")]
        [SerializeField] private Button showcaseButton;             // 展柜按钮
        [SerializeField] private Button fragmentButton;             // 碎片按钮 🆕
        
        [Header("碎片系统 🆕")]
        [SerializeField] private TreasureFragmentCollectionUI fragmentCollectionUI; // 碎片收集UI
        
        // 移除弹窗预制体，改为场景切换
        
        // 私有变量
        private List<TreasureInstance> _allTreasures = new List<TreasureInstance>();
        private List<TreasureInstance> _ownedTreasures = new List<TreasureInstance>();
        private List<Treasure> _unownedTreasures = new List<Treasure>();
        
        void Start()
        {
            InitializeUI();
        }
        
        void OnEnable()
        {
            RefreshTreasureCollection();
        }
        
        /// <summary>
        /// 初始化UI
        /// </summary>
        void InitializeUI()
        {
            // 绑定按钮事件
            if (showcaseButton != null)
                showcaseButton.onClick.AddListener(OnShowcaseButtonClick);
            
            // 🆕 绑定碎片按钮事件
            if (fragmentButton != null)
                fragmentButton.onClick.AddListener(OnFragmentButtonClick);
        }
        
        /// <summary>
        /// 刷新宝物收藏
        /// </summary>
        public void RefreshTreasureCollection()
        {
            LoadTreasureData();
            CreateTreasureItems();
            UpdateTopInfo();
        }
        
        /// <summary>
        /// 加载宝物数据
        /// </summary>
        void LoadTreasureData()
        {
            _ownedTreasures.Clear();
            _unownedTreasures.Clear();
            
            var player = DigManager.Instance?.Player;
            if (player == null) return;
            
            // 获取玩家拥有的宝物
            if (player.Inventory != null)
            {
                _ownedTreasures.AddRange(player.Inventory);
            }
            
            // 获取所有宝物配置，找出未拥有的
            var allTreasureConfigs = GetAllTreasureConfigs();
            foreach (var treasureConfig in allTreasureConfigs)
            {
                bool isOwned = _ownedTreasures.Any(owned => owned.TreasureID == treasureConfig.Treasure_ID);
                if (!isOwned)
                {
                    _unownedTreasures.Add(treasureConfig);
                }
            }
            
            Debug.Log($"[TreasureCollectionUI] 加载宝物数据: 拥有{_ownedTreasures.Count}个, 未拥有{_unownedTreasures.Count}个");
        }
        
        /// <summary>
        /// 获取所有宝物配置
        /// </summary>
        List<Treasure> GetAllTreasureConfigs()
        {
            var result = new List<Treasure>();
            
            // 从ConfigSystem获取宝物配置
            if (ConfigSystem.ConfigManager.Instance != null)
            {
                var treasureConfigs = ConfigSystem.ConfigManager.Instance.GetAllTreasureConfigs();
                foreach (var config in treasureConfigs)
                {
                    var treasure = TreasureAdapter.GetTreasureByID(config.Name);
                    if (treasure != null)
                    {
                        result.Add(treasure);
                    }
                }
            }
            
            return result;
        }
        
        /// <summary>
        /// 创建宝物项目UI
        /// </summary>
        void CreateTreasureItems()
        {
            if (treasureListContent == null || treasureItemPrefab == null) return;
            
            // 清除现有项目
            foreach (Transform child in treasureListContent)
            {
                Destroy(child.gameObject);
            }
            
            // 🔧 修改：对拥有的宝物进行排序（最稀有到最不稀有，同稀有度按等级高到低）
            var sortedOwnedTreasures = _ownedTreasures
                .OrderByDescending(t => (int)(t.Template?.Rarity ?? TreasureRarity.凡品))
                .ThenByDescending(t => t.Level)
                .ToList();
            
            // 显示拥有的宝物
            foreach (var ownedTreasure in sortedOwnedTreasures)
            {
                CreateTreasureItem(ownedTreasure, true);
            }
            
            // 🔧 移除分割线，直接显示未拥有宝物
            
            // 🔧 修改：对未拥有的宝物进行排序（最不稀有到最稀有）
            var sortedUnownedTreasures = _unownedTreasures
                .OrderBy(t => (int)t.Rarity)
                .ToList();
            
            // 显示未拥有的宝物（灰色）
            foreach (var unownedTreasure in sortedUnownedTreasures)
            {
                CreateTreasureItem(unownedTreasure, false);
            }
        }
        
        
        /// <summary>
        /// 创建单个宝物项目
        /// </summary>
        void CreateTreasureItem(object treasureData, bool isOwned)
        {
            var itemObj = Instantiate(treasureItemPrefab, treasureListContent);
            var treasureItem = itemObj.GetComponent<TreasureCollectionItem>();
            
            if (treasureItem != null)
            {
                treasureItem.SetupTreasureItem(treasureData, isOwned, OnTreasureItemClick);
            }
            else
            {
                Debug.LogError("[TreasureCollectionUI] TreasureCollectionItem组件未找到");
            }
        }
        
        /// <summary>
        /// 宝物项目点击事件
        /// </summary>
        void OnTreasureItemClick(object treasureData, bool isOwned)
        {
            Debug.Log($"[TreasureCollectionUI] 点击宝物项目: {(isOwned ? "已拥有" : "未拥有")}");
            
            // 🔧 修改：切换到宝物详情Scene
            SwitchToTreasureDetailScene(treasureData, isOwned);
        }
        
        /// <summary>
        /// 切换到宝物详情Scene
        /// </summary>
        void SwitchToTreasureDetailScene(object treasureData, bool isOwned)
        {
            // 保存当前选中的宝物数据到静态变量
            TreasureDetailSceneData.SetTreasureData(treasureData, isOwned);
            
            // 切换到宝物详情界面
            UnityEngine.SceneManagement.SceneManager.LoadScene("宝物详情界面");
        }
        
        /// <summary>
        /// 更新顶部信息
        /// </summary>
        void UpdateTopInfo()
        {
            // 计算总价值（所有拥有的宝物）
            int totalValue = 0;
            float showcaseIncome = 0f; // 🔧 修复：只计算showcase中的宝物收入
            
            foreach (var treasure in _ownedTreasures)
            {
                // 🔧 修复：使用TreasureInstance的GetActualValue方法
                totalValue += treasure.GetActualValue();
            }
            
            // 🔧 修复：只计算showcase中的宝物收入（使用与院子界面相同的计算方式）
            if (DigManager.Instance?.Player?.Showcases != null)
            {
                foreach (var showcaseTreasure in DigManager.Instance.Player.Showcases)
                {
                    if (showcaseTreasure != null && showcaseTreasure.Template != null)
                    {
                        // 🎯 使用与院子界面相同的计算方式
                        float incomePerVisitor = 0f; // 新系统不使用此方法
                        /*TreasureValueSystem_Improved.CalculateIncomePerVisitor(
                            showcaseTreasure.Template.PassiveIncome,
                            showcaseTreasure.Level,
                            showcaseTreasure.Quality,
                            showcaseTreasure.Star,
                            showcaseTreasure.GetCurrentRarity()
                        );*/
                        showcaseIncome += incomePerVisitor;
                    }
                }
            }
            
            // 更新总价值显示
            if (totalValueText != null)
            {
                totalValueText.text = $"总价值: {FormatNumber(totalValue)}";
            }
            
            // 更新拥有数量显示
            if (ownedCountText != null)
            {
                int totalTreasures = _ownedTreasures.Count + _unownedTreasures.Count;
                ownedCountText.text = $"宝物: {_ownedTreasures.Count}/{totalTreasures}";
            }
            
            // 🎯 修复：显示门票价格（与院子界面/主界面一致）
            if (totalIncomeText != null)
            {
                // 格式化显示（与其他界面一致）
                string formattedIncome = FormatIncomeValue(showcaseIncome);
                totalIncomeText.text = $"{formattedIncome}/访客";
            }
        }
        
        /// <summary>
        /// 展柜按钮点击
        /// </summary>
        void OnShowcaseButtonClick()
        {
            Debug.Log("[TreasureCollectionUI] 点击展柜按钮，切换到展览界面");
            
            // 🎯 记录当前场景，用于返回
            string currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            YardSystem.YardSceneTracker.RecordCurrentScene(currentScene);
            
            // 🔧 修复：切换到独立的展览界面
            UnityEngine.SceneManagement.SceneManager.LoadScene("展览界面");
        }
        
        /// <summary>
        /// 🆕 碎片按钮点击
        /// </summary>
        void OnFragmentButtonClick()
        {
            Debug.Log("[TreasureCollectionUI] 点击碎片按钮，打开碎片收集弹窗");
            
            if (fragmentCollectionUI != null)
            {
                fragmentCollectionUI.OpenPopup();
            }
            else
            {
                Debug.LogError("[TreasureCollectionUI] fragmentCollectionUI 未设置！请在Inspector中拖入FragmentCollectionPopup");
            }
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
        
        /// <summary>
        /// 🎯 格式化收入显示（与院子界面/主界面一致）
        /// </summary>
        string FormatIncomeValue(float income)
        {
            if (income >= 1000000f)
            {
                return $"{income / 1000000f:F1}M";
            }
            else if (income >= 1000f)
            {
                return $"{income / 1000f:F1}K";
            }
            else
            {
                return $"{income:F0}";
            }
        }
    }
}
