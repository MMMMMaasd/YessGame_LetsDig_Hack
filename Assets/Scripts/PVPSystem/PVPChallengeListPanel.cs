using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PVPSystem
{
    /// <summary>
    /// PVP挑战选择面板
    /// 显示5个可挑战的玩家、刷新按钮、玩家身价
    /// </summary>
    public class PVPChallengeListPanel : MonoBehaviour
    {
        [Header("玩家信息")]
        [SerializeField] private TextMeshProUGUI playerNetWorthText;
        [SerializeField] private TextMeshProUGUI challengeContractText;
        
        [Header("挑战列表")]
        [SerializeField] private Transform challengeListContent;
        [SerializeField] private GameObject challengeItemPrefab;
        
        [Header("按钮")]
        [SerializeField] private Button refreshButton;
        [SerializeField] private TextMeshProUGUI refreshCostText;
        [SerializeField] private Button backButton;
        
        [Header("战斗准备面板")]
        [SerializeField] private GameObject battleFormationPopup;  // 使用已有的BattleFormationPopup
        private BattleSystem.BattleFormationManager battleFormationManager;  // BattleFormationManager引用
        
        [Header("主面板")]
        [SerializeField] private PVPRankingMainPanel mainPanel;
        
        private List<GameObject> challengeItems = new List<GameObject>();
        private int refreshCost = 100;  // 刷新费用（地契）
        private PVPPlayerData currentSelectedOpponent;  // 当前选中的对手
        
        private void Start()
        {
            // 绑定按钮事件
            if (refreshButton != null)
            {
                refreshButton.onClick.AddListener(OnRefreshButtonClicked);
            }
            
            if (backButton != null)
            {
                backButton.onClick.AddListener(OnBackButtonClicked);
            }
            
            // 初始化BattleFormationManager引用
            if (battleFormationPopup != null)
            {
                battleFormationManager = battleFormationPopup.GetComponent<BattleSystem.BattleFormationManager>();
                if (battleFormationManager == null)
                {
                    Debug.LogError("[PVPChallengeList] ❌ BattleFormationPopup上没有BattleFormationManager组件！");
                }
                
                // 确保Popup初始状态是隐藏的
                battleFormationPopup.SetActive(false);
            }
            
            RefreshUI();
        }
        
        private void OnEnable()
        {
            // 每次打开面板时，确保BattleFormationPopup是隐藏的
            if (battleFormationPopup != null)
            {
                battleFormationPopup.SetActive(false);
            }
            
            // 🔥 每次打开面板时刷新UI，确保实时显示玩家身价
            RefreshUI();
        }
        
        /// <summary>
        /// 刷新UI显示
        /// </summary>
        public void RefreshUI()
        {
            if (PVPRankingManager_V2.Instance == null)
            {
                Debug.LogWarning("[PVPChallengeList] ⚠️ PVPRankingManager未初始化");
                return;
            }
            
            // 显示玩家信息
            DisplayPlayerInfo();
            
            // 显示挑战列表
            DisplayChallengeList();
            
        }
        
        /// <summary>
        /// 显示玩家信息
        /// </summary>
        private void DisplayPlayerInfo()
        {
            if (DigManager.Instance == null || DigManager.Instance.Player == null)
            {
                Debug.LogWarning("[PVPChallengeList] ⚠️ DigManager或Player为空");
                return;
            }
            
            PlayerData player = DigManager.Instance.Player;
            
            // 🔍 调试日志：检查PlayerData中的NetWorth值
            Debug.Log($"[PVPChallengeList] 📊 玩家身价数据检查:");
            Debug.Log($"  - PlayerName: {player.PlayerName}");
            Debug.Log($"  - NetWorth (宝物+建筑): {player.NetWorth}");
            Debug.Log($"  - BuildingNetWorth (仅建筑): {player.BuildingNetWorth}");
            Debug.Log($"  - Gold: {player.Gold}");
            Debug.Log($"  - Ingots: {player.Ingots}");
            
            // 显示身价
            if (playerNetWorthText != null)
            {
                string formattedNetWorth = FormatNumber(player.NetWorth); // 🎯 NetWorth包含宝物+建筑
                playerNetWorthText.text = $"我的身价：{formattedNetWorth}";
                Debug.Log($"[PVPChallengeList] ✅ 身价文本已设置: 我的身价：{formattedNetWorth}");
            }
            else
            {
                Debug.LogWarning("[PVPChallengeList] ⚠️ playerNetWorthText为空！");
            }
            
            // 显示挑战契数量
            int contractCount = ItemSystem.ItemManager.Instance.GetItemAmount(100); // 挑战契ID = 100
            if (challengeContractText != null)
            {
                challengeContractText.text = $"挑战契：{contractCount}";
            }
            
            // 更新刷新按钮文本（智能显示地契数量）
            UpdateRefreshButtonText();
        }
        
        /// <summary>
        /// 更新刷新按钮文本
        /// </summary>
        private void UpdateRefreshButtonText()
        {
            if (refreshCostText == null)
            {
                return;
            }
            
            int landDeedCount = ItemSystem.ItemManager.Instance.GetItemAmount(23);
            refreshCostText.text = $"刷新 ({landDeedCount}/{refreshCost})";
            
            // 根据地契数量设置按钮可用性
            if (refreshButton != null)
            {
                refreshButton.interactable = landDeedCount >= refreshCost;
            }
        }
        
        /// <summary>
        /// 显示挑战列表
        /// </summary>
        private void DisplayChallengeList()
        {
            // 清空旧的列表项
            foreach (var item in challengeItems)
            {
                Destroy(item);
            }
            challengeItems.Clear();
            
            // 获取挑战列表
            var challengeList = PVPRankingManager_V2.Instance.GetChallengeList();
            
            foreach (var playerData in challengeList)
            {
                CreateChallengeItem(playerData);
            }
        }
        
        /// <summary>
        /// 创建挑战列表项
        /// </summary>
        private void CreateChallengeItem(PVPPlayerData playerData)
        {
            if (challengeItemPrefab == null || challengeListContent == null)
            {
                return;
            }
            
            GameObject itemObj = Instantiate(challengeItemPrefab, challengeListContent);
            challengeItems.Add(itemObj);
            
            // 获取UI组件
            var icon = itemObj.transform.Find("Icon")?.GetComponent<Image>();
            var nameText = itemObj.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
            var ratingText = itemObj.transform.Find("RatingText")?.GetComponent<TextMeshProUGUI>();
            var netWorthText = itemObj.transform.Find("NetWorthText")?.GetComponent<TextMeshProUGUI>();
            var challengeButton = itemObj.transform.Find("ChallengeButton")?.GetComponent<Button>();
            
            // 设置数据
            if (nameText != null)
            {
                nameText.text = playerData.PlayerName;
            }
            
            if (ratingText != null)
            {
                ratingText.text = $"积分：{playerData.PVPRating}";
            }
            
            if (netWorthText != null)
            {
                netWorthText.text = $"身价：{FormatNumber(playerData.TotalNetWorth)}"; // PVPPlayerData的TotalNetWorth字段
            }
            
            // 绑定挑战按钮
            if (challengeButton != null)
            {
                challengeButton.onClick.AddListener(() => OnChallengePlayer(playerData));
            }
            
            // TODO: 设置玩家头像
            // if (icon != null)
            // {
            //     icon.sprite = GetPlayerIcon(playerData.PlayerIconPath);
            // }
        }
        
        /// <summary>
        /// 挑战玩家
        /// </summary>
        private void OnChallengePlayer(PVPPlayerData defender)
        {
            Debug.Log($"[PVPChallengeList] ⚔️ 选择挑战: {defender.PlayerName}");
            
            // 检查挑战契
            int contractCount = ItemSystem.ItemManager.Instance.GetItemAmount(100); // 挑战契ID = 100
            if (contractCount < 1)
            {
                Debug.LogWarning("[PVPChallengeList] ⚠️ 挑战契不足");
                // TODO: 显示提示UI
                return;
            }
            
            // 保存选中的对手数据
            currentSelectedOpponent = defender;
            
            // 保存到PVPBattleConnector供战斗场景使用
            if (PVPBattleConnector.Instance != null)
            {
                PVPBattleConnector.Instance.StartPVPChallenge(defender);
            }
            
            // 打开战斗准备面板（BattleFormationPopup）
            if (battleFormationManager != null)
            {
                // 调用OpenFormation方法，会自动加载玩家宝物数据
                battleFormationManager.OpenFormation();
                Debug.Log($"[PVPChallengeList] ✅ 打开战斗准备面板: {battleFormationPopup.name}");
            }
            else if (battleFormationPopup != null)
            {
                // 备用方案：直接激活（但可能不会加载数据）
                battleFormationPopup.SetActive(true);
                Debug.LogWarning("[PVPChallengeList] ⚠️ BattleFormationManager未找到，使用备用方式打开");
            }
            else
            {
                Debug.LogError("[PVPChallengeList] ❌ battleFormationPopup 未连接！无法打开战斗准备面板");
            }
            
            // 隐藏当前面板
            gameObject.SetActive(false);
        }
        
        /// <summary>
        /// 刷新按钮点击
        /// </summary>
        private void OnRefreshButtonClicked()
        {
            // 检查地契数量
            int landDeedCount = ItemSystem.ItemManager.Instance.GetItemAmount(23);
            if (landDeedCount < refreshCost)
            {
                Debug.LogWarning("[PVPChallengeList] ⚠️ 地契不足");
                // TODO: 显示提示UI
                return;
            }
            
            // 刷新挑战列表
            bool success = PVPRankingManager_V2.Instance.RefreshChallengeList(true);
            
            if (success)
            {
                Debug.Log("[PVPChallengeList] 🔄 挑战列表已刷新");
                RefreshUI();
            }
        }
        
        /// <summary>
        /// 返回按钮点击
        /// </summary>
        private void OnBackButtonClicked()
        {
            gameObject.SetActive(false);
            
            // 打开主面板
            if (mainPanel != null)
            {
                mainPanel.gameObject.SetActive(true);
                mainPanel.RefreshUI();
            }
        }
        
        /// <summary>
        /// 格式化数字显示
        /// </summary>
        private string FormatNumber(long number)
        {
            if (number >= 10000)
            {
                return $"{number / 10000f:F1}万";
            }
            return number.ToString();
        }
    }
}

