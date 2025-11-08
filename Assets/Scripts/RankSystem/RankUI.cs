using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace RankSystem
{
    /// <summary>
    /// 官爵界面UI管理器
    /// </summary>
    public class RankUI : MonoBehaviour
    {
        [Header("主要UI组件")]
        [SerializeField] private ScrollRect rankScrollRect;           // 官爵滚动视图
        [SerializeField] private Transform rankListContent;          // 官爵列表内容容器
        [SerializeField] private GameObject rankRowPrefab;           // 官爵行预制体
        
        [Header("底部按钮")]
        [SerializeField] private Button salaryButton;               // 俸禄按钮
        [SerializeField] private Button promoteButton;              // 升官按钮
        [SerializeField] private Button exchangeMeritButton;        // 兑换功德按钮
        [SerializeField] private GameObject salaryRedDot;           // 俸禄红点提示
        [SerializeField] private GameObject promoteRedDot;          // 升官红点提示
        
        [Header("功德值显示")]
        [SerializeField] private TMPro.TextMeshProUGUI meritText;    // 功德值文本显示
        
        [Header("玩家资产显示")]
        [SerializeField] private TMPro.TextMeshProUGUI playerGoldText;      // 玩家金币显示
        [SerializeField] private TMPro.TextMeshProUGUI playerNetWorthText;  // 玩家身价显示
        
        [Header("UI资源")]
        [SerializeField] private Sprite currentRankTag;             // 当前官爵标签图片
        
        [Header("弹窗预制体")]
        [SerializeField] private GameObject rewardPopupPrefab;        // 奖励弹窗预制体
        [SerializeField] private GameObject itemDetailPopupPrefab;    // 物品详情弹窗预制体
        [SerializeField] private GameObject landDetailPanelPrefab;    // 地块详情面板预制体
        [SerializeField] private GameObject treasureProbSingleItemPrefab; // 宝物概率单项预制体
        [SerializeField] private GameObject rankUpgradePopupPrefab;   // 升官确认弹窗预制体
        
        [Header("场景中的弹窗UI")]
        [SerializeField] private GameObject meritBookExchangePopup;   // 功德簿兑换弹窗（场景中隐藏的UI）
        
        // 私有变量
        private List<RankRowUI> _rankRows = new List<RankRowUI>();
        private RankManager _rankManager;
        
        void Start()
        {
            InitializeUI();
            
            // 🔧 确保Start时也刷新功德显示和红点状态
            RefreshMeritDisplay();
            RefreshButtonStates();
        }
        
        void OnEnable()
        {
            RefreshUI();
            
            // 🔧 确保功德显示和红点状态立即刷新
            RefreshMeritDisplay();
            RefreshButtonStates();
            
            // 🔧 延迟刷新，确保数据完全加载
            StartCoroutine(DelayedRefreshMerit());
        }
        
        /// <summary>
        /// 延迟刷新功德显示和红点状态，确保数据完全加载
        /// </summary>
        System.Collections.IEnumerator DelayedRefreshMerit()
        {
            yield return new WaitForEndOfFrame();
            yield return new WaitForSeconds(0.1f);
            RefreshMeritDisplay();
            RefreshButtonStates();
        }
        
        /// <summary>
        /// 初始化UI
        /// </summary>
        void InitializeUI()
        {
            _rankManager = RankManager.Instance;
            
            if (_rankManager == null)
            {
                Debug.LogError("[RankUI] RankManager未找到");
                return;
            }
            
            // 绑定按钮事件
            if (salaryButton != null)
                salaryButton.onClick.AddListener(OnSalaryButtonClick);
                
            if (promoteButton != null)
                promoteButton.onClick.AddListener(OnPromoteButtonClick);
                
            if (exchangeMeritButton != null)
                exchangeMeritButton.onClick.AddListener(OnExchangeMeritButtonClick);
            
            // 创建官爵行UI
            CreateRankRows();
            
            // 订阅事件
            _rankManager.OnRankChanged += OnRankChanged;
            _rankManager.OnRankUpgraded += OnRankUpgraded;
            _rankManager.OnMeritPointsChanged += OnMeritPointsChanged;
        }
        
        void OnDestroy()
        {
            // 取消订阅事件
            if (_rankManager != null)
            {
                _rankManager.OnRankChanged -= OnRankChanged;
                _rankManager.OnRankUpgraded -= OnRankUpgraded;
                _rankManager.OnMeritPointsChanged -= OnMeritPointsChanged;
            }
        }
        
        /// <summary>
        /// 创建官爵行UI
        /// </summary>
        void CreateRankRows()
        {
            if (rankRowPrefab == null || rankListContent == null)
            {
                Debug.LogError("[RankUI] 预制体或容器未设置");
                return;
            }
            
            var allRanks = _rankManager.GetAllRanks();
            
            // 反转顺序，最高级官爵在最上面
            for (int i = allRanks.Count - 1; i >= 0; i--)
            {
                var rank = allRanks[i];
                var rowObj = Instantiate(rankRowPrefab, rankListContent);
                var rowUI = rowObj.GetComponent<RankRowUI>();
                
                if (rowUI != null)
                {
                    rowUI.SetupRankRow(rank, currentRankTag, itemDetailPopupPrefab);
                    _rankRows.Add(rowUI);
                }
                else
                {
                    Debug.LogError("[RankUI] RankRowUI组件未找到");
                }
            }
        }
        
        /// <summary>
        /// 刷新UI显示
        /// </summary>
        public void RefreshUI()
        {
            if (_rankManager == null) return;
            
            // 刷新所有官爵行
            foreach (var row in _rankRows)
            {
                row.RefreshDisplay();
            }
            
            // 刷新按钮状态
            RefreshButtonStates();
            
            // 刷新功德值显示
            RefreshMeritDisplay();
        }
        
        /// <summary>
        /// 刷新按钮状态
        /// </summary>
        void RefreshButtonStates()
        {
            if (_rankManager == null)
            {
                Debug.LogWarning("[RankUI] RankManager为空，无法刷新按钮状态");
                return;
            }
            
            // 🔧 修复：俸禄红点逻辑 - 检查是否可以领取俸禄
            bool canClaimSalary = _rankManager.CanClaimDailySalary();
            if (salaryRedDot != null)
                salaryRedDot.SetActive(canClaimSalary);
                
            // 🔧 修复：升官红点逻辑 - 检查是否满足升官条件
            var upgradeCheck = _rankManager.CheckUpgradeRequirements();
            bool canPromote = upgradeCheck.CanUpgrade;
            if (promoteRedDot != null)
                promoteRedDot.SetActive(canPromote);
                
            Debug.Log($"[RankUI] 红点状态: 俸禄={canClaimSalary}, 升官={canPromote}");
        }
        
        /// <summary>
        /// 俸禄按钮点击
        /// </summary>
        void OnSalaryButtonClick()
        {
            if (_rankManager.ClaimDailySalary())
            {
                Debug.Log("[RankUI] 俸禄领取成功");
                
                // 获取当前官爵的俸禄信息
                var currentRank = _rankManager.GetCurrentRank();
                if (currentRank != null)
                {
                    var salaryDict = currentRank.GetDailySalaryDict();
                    ShowSalaryClaimedFeedback(salaryDict);
                }
                
                RefreshUI();
            }
            else
            {
                Debug.Log("[RankUI] 俸禄领取失败或今日已领取");
                // 可以显示提示信息
            }
        }
        
        /// <summary>
        /// 升官按钮点击
        /// </summary>
        void OnPromoteButtonClick()
        {
            // 🔧 修改：不再直接升官，而是显示升官确认弹窗
            ShowUpgradeConfirmationPopup();
        }
        
        /// <summary>
        /// 兑换功德按钮点击
        /// </summary>
        void OnExchangeMeritButtonClick()
        {
            ShowMeritBookExchangePopup();
        }
        
        /// <summary>
        /// 显示功德簿兑换弹窗
        /// </summary>
        void ShowMeritBookExchangePopup()
        {
            if (meritBookExchangePopup == null)
            {
                Debug.LogError("[RankUI] 功德簿兑换弹窗未设置！请在Inspector中拖拽场景中的MeritBookExchangePopup");
                return;
            }
            
            // 直接显示场景中的弹窗
            meritBookExchangePopup.SetActive(true);
            Debug.Log("[RankUI] 功德簿兑换弹窗已打开");
        }
        
        /// <summary>
        /// 官爵变化事件处理
        /// </summary>
        void OnRankChanged(int oldRank, int newRank)
        {
            RefreshUI();
        }
        
        /// <summary>
        /// 官爵升级事件处理
        /// </summary>
        void OnRankUpgraded(RankUpgradeResult result)
        {
            RefreshUI();
        }
        
        /// <summary>
        /// 功德点数变化事件处理
        /// </summary>
        void OnMeritPointsChanged(long newMeritPoints)
        {
            RefreshMeritDisplay();
            
            // 🔧 功德变化时，刷新所有官爵行的要求显示
            foreach (var row in _rankRows)
            {
                row.RefreshDisplay();
            }
            
            // 也刷新红点状态
            RefreshButtonStates();
        }
        
        /// <summary>
        /// 刷新功德值显示（包括金币和身价）
        /// </summary>
        void RefreshMeritDisplay()
        {
            // 直接从DigManager获取Player数据
            if (DigManager.Instance == null)
            {
                Debug.LogWarning("[RankUI] DigManager.Instance为空");
                if (meritText != null) meritText.text = "0";
                if (playerGoldText != null) playerGoldText.text = "0";
                if (playerNetWorthText != null) playerNetWorthText.text = "0";
                return;
            }
            
            var player = DigManager.Instance.Player;
            if (player != null)
            {
                // 功德显示
                if (meritText != null)
                {
                    meritText.text = player.Merit.ToString();
                }
                
                // 金币显示
                if (playerGoldText != null)
                {
                    playerGoldText.text = $"{FormatNumber(player.Gold)}";
                }
                
                // 身价显示
                if (playerNetWorthText != null)
                {
                    long netWorth = player.NetWorth;
                    playerNetWorthText.text = $"{FormatNumber(netWorth)}";
                }
                
                Debug.Log($"[RankUI] 刷新显示 - 功德:{player.Merit}, 金币:{player.Gold}, 身价:{player.NetWorth}");
            }
            else
            {
                if (meritText != null) meritText.text = "0";
                if (playerGoldText != null) playerGoldText.text = "0";
                if (playerNetWorthText != null) playerNetWorthText.text = "0";
                Debug.LogWarning("[RankUI] Player数据为空");
            }
        }
        
        /// <summary>
        /// 格式化数字显示（K/M/B）
        /// </summary>
        private string FormatNumber(long number)
        {
            if (number >= 1000000000)
                return $"{number / 1000000000.0:F1}B";
            else if (number >= 1000000)
                return $"{number / 1000000.0:F1}M";
            else if (number >= 1000)
                return $"{number / 1000.0:F1}K";
            else
                return number.ToString();
        }
        
        /// <summary>
        /// 显示俸禄领取成功反馈
        /// </summary>
        void ShowSalaryClaimedFeedback(Dictionary<string, int> salaryDict)
        {
            // 动态实例化奖励弹窗
            if (rewardPopupPrefab != null)
            {
                // 找到当前界面的Canvas
                Canvas currentCanvas = GetComponentInParent<Canvas>();
                if (currentCanvas == null)
                {
                    Debug.LogError("[RankUI] 无法找到父Canvas");
                    return;
                }
                
                // 在Canvas下创建弹窗
                GameObject popupObj = Instantiate(rewardPopupPrefab, currentCanvas.transform);
                var rewardPopup = popupObj.GetComponent<UI.UniversalRewardPopup>();
                
                if (rewardPopup != null)
                {
                    Debug.Log("[RankUI] 显示俸禄奖励弹窗");
                    rewardPopup.ShowSalaryRewards(salaryDict, () =>
                    {
                        Debug.Log("[RankUI] 俸禄奖励弹窗已关闭");
                        // 弹窗关闭后销毁对象
                        if (popupObj != null)
                            Destroy(popupObj);
                    });
                }
                else
                {
                    Debug.LogError("[RankUI] 弹窗预制体上没有UniversalRewardPopup组件");
                    Destroy(popupObj);
                }
            }
            else
            {
                Debug.LogWarning("[RankUI] RewardPopupPrefab未设置，请在Inspector中拖拽UniversalRewardPopup预制体");
            }
        }
        
        /// <summary>
        /// 显示升官成功反馈
        /// </summary>
        void ShowPromotionSuccessFeedback(RankUpgradeResult result)
        {
            // TODO: 实现升官成功的UI反馈
            // 比如显示升级动画、新解锁内容等
        }
        
        /// <summary>
        /// 显示升官失败反馈
        /// </summary>
        void ShowPromotionFailedFeedback(string message)
        {
            // TODO: 实现升官失败的UI反馈
            // 比如显示缺少条件的提示
        }
        
        /// <summary>
        /// 获取地块详情面板预制体
        /// </summary>
        public GameObject GetLandDetailPanelPrefab()
        {
            return landDetailPanelPrefab;
        }
        
        /// <summary>
        /// 获取宝物概率单项预制体
        /// </summary>
        public GameObject GetTreasureProbSingleItemPrefab()
        {
            return treasureProbSingleItemPrefab;
        }
        
        /// <summary>
        /// 显示升官确认弹窗
        /// </summary>
        void ShowUpgradeConfirmationPopup()
        {
            if (rankUpgradePopupPrefab == null)
            {
                Debug.LogError("[RankUI] rankUpgradePopupPrefab未设置，请在Inspector中设置");
                return;
            }
            
            // 检查是否可以升官
            var upgradeCheck = _rankManager.CheckUpgradeRequirements();
            if (!upgradeCheck.CanUpgrade)
            {
                Debug.Log($"[RankUI] 升官条件不满足: {upgradeCheck.FailReason}");
                // 仍然显示弹窗，让玩家看到具体要求
            }
            
            // 获取Canvas
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("[RankUI] 找不到Canvas组件");
                return;
            }
            
            // 清除之前的升官弹窗
            var existingPopup = canvas.transform.Find("RankUpgradePopup(Clone)");
            if (existingPopup != null)
            {
                Destroy(existingPopup.gameObject);
            }
            
            // 创建升官确认弹窗
            var upgradePopupObj = Instantiate(rankUpgradePopupPrefab, canvas.transform);
            upgradePopupObj.name = "RankUpgradePopup(Clone)";

            var upgradePopup = upgradePopupObj.GetComponent<RankUpgradePopup>();
            if (upgradePopup != null)
            {
                upgradePopup.ShowUpgradePopup(_rankManager);
            }
            else
            {
                Debug.LogError("[RankUI] 升官弹窗预制体上没有RankUpgradePopup组件");
                Destroy(upgradePopupObj);
            }
        }
    }
}
