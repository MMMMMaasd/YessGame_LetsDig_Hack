using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

namespace PVPSystem
{
    /// <summary>
    /// PVP排行榜UI
    /// 显示排行榜、玩家信息、挑战按钮
    /// </summary>
    public class PVPRankingUI : MonoBehaviour
    {
        [Header("UI引用")]
        [SerializeField] private GameObject rankingPanel;
        [SerializeField] private Transform rankingListContent;
        [SerializeField] private GameObject rankingItemPrefab;
        
        [Header("本地玩家信息")]
        [SerializeField] private TextMeshProUGUI playerNameText;
        [SerializeField] private TextMeshProUGUI playerRatingText;
        [SerializeField] private TextMeshProUGUI playerRankText;
        [SerializeField] private TextMeshProUGUI playerCombatPowerText;
        [SerializeField] private TextMeshProUGUI playerWinRateText;
        
        [Header("挑战结果面板")]
        [SerializeField] private GameObject challengeResultPanel;
        [SerializeField] private TextMeshProUGUI resultTitleText;
        [SerializeField] private TextMeshProUGUI resultMessageText;
        [SerializeField] private Button resultCloseButton;
        
        [Header("按钮")]
        [SerializeField] private Button refreshButton;
        [SerializeField] private Button closeButton;
        
        private List<GameObject> rankingItemInstances = new List<GameObject>();
        private PVPPlayerData currentChallengeTarget;  // 当前选中的挑战目标
        
        private void Start()
        {
            InitializeUI();
        }
        
        private void InitializeUI()
        {
            // 绑定按钮事件
            if (refreshButton != null)
            {
                refreshButton.onClick.AddListener(OnRefreshClicked);
            }
            
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(OnCloseClicked);
            }
            
            if (resultCloseButton != null)
            {
                resultCloseButton.onClick.AddListener(OnChallengeResultClose);
            }
            
            // 隐藏结果面板
            if (challengeResultPanel != null)
            {
                challengeResultPanel.SetActive(false);
            }
            
            // 刷新显示
            RefreshUI();
        }
        
        /// <summary>
        /// 刷新UI显示
        /// </summary>
        public void RefreshUI()
        {
            if (PVPRankingManager.Instance == null)
            {
                Debug.LogWarning("[PVPRankingUI] ⚠️ PVPRankingManager未初始化");
                return;
            }
            
            // 刷新本地玩家数据
            PVPRankingManager.Instance.RefreshLocalPlayerData();
            
            // 显示本地玩家信息
            DisplayLocalPlayerInfo();
            
            // 显示排行榜
            DisplayRankingList();
        }
        
        /// <summary>
        /// 显示本地玩家信息
        /// </summary>
        private void DisplayLocalPlayerInfo()
        {
            var localPlayer = PVPRankingManager.Instance.GetLocalPlayerData();
            if (localPlayer == null)
            {
                Debug.LogWarning("[PVPRankingUI] ⚠️ 本地玩家数据未找到");
                return;
            }
            
            if (playerNameText != null)
            {
                playerNameText.text = localPlayer.PlayerName;
            }
            
            if (playerRatingText != null)
            {
                playerRatingText.text = $"斗宝积分: {localPlayer.PVPRating}";
            }
            
            if (playerRankText != null)
            {
                playerRankText.text = $"当前排名: {localPlayer.Rank}";
            }
            
            if (playerCombatPowerText != null)
            {
                playerCombatPowerText.text = $"战力: {localPlayer.CombatPower}";
            }
            
            if (playerWinRateText != null)
            {
                playerWinRateText.text = $"胜率: {localPlayer.WinRate:F1}% ({localPlayer.Wins}胜{localPlayer.Losses}负)";
            }
        }
        
        /// <summary>
        /// 显示排行榜列表
        /// </summary>
        private void DisplayRankingList()
        {
            // 清空旧的列表项
            foreach (var item in rankingItemInstances)
            {
                Destroy(item);
            }
            rankingItemInstances.Clear();
            
            // 获取排行榜数据
            var rankingList = PVPRankingManager.Instance.GetRankingList(50);  // 显示前50名
            
            foreach (var playerData in rankingList)
            {
                CreateRankingItem(playerData);
            }
        }
        
        /// <summary>
        /// 创建排行榜列表项
        /// </summary>
        private void CreateRankingItem(PVPPlayerData playerData)
        {
            if (rankingItemPrefab == null || rankingListContent == null)
            {
                Debug.LogWarning("[PVPRankingUI] ⚠️ Prefab或Content未设置");
                return;
            }
            
            GameObject itemObj = Instantiate(rankingItemPrefab, rankingListContent);
            rankingItemInstances.Add(itemObj);
            
            // 获取UI组件
            var rankText = itemObj.transform.Find("RankText")?.GetComponent<TextMeshProUGUI>();
            var nameText = itemObj.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
            var ratingText = itemObj.transform.Find("RatingText")?.GetComponent<TextMeshProUGUI>();
            var powerText = itemObj.transform.Find("PowerText")?.GetComponent<TextMeshProUGUI>();
            var challengeButton = itemObj.transform.Find("ChallengeButton")?.GetComponent<Button>();
            
            // 设置数据
            if (rankText != null)
            {
                rankText.text = $"#{playerData.Rank}";
                
                // 前三名特殊颜色
                if (playerData.Rank == 1)
                {
                    rankText.color = new Color(1f, 0.84f, 0f);  // 金色
                }
                else if (playerData.Rank == 2)
                {
                    rankText.color = new Color(0.75f, 0.75f, 0.75f);  // 银色
                }
                else if (playerData.Rank == 3)
                {
                    rankText.color = new Color(0.8f, 0.5f, 0.2f);  // 铜色
                }
            }
            
            if (nameText != null)
            {
                nameText.text = playerData.PlayerName;
            }
            
            if (ratingText != null)
            {
                ratingText.text = $"积分: {playerData.PVPRating}";
            }
            
            if (powerText != null)
            {
                powerText.text = $"战力: {playerData.CombatPower}";
            }
            
            // 绑定挑战按钮
            if (challengeButton != null)
            {
                // 本地玩家不能挑战自己
                bool isLocalPlayer = playerData.PlayerID == "LOCAL_PLAYER";
                challengeButton.interactable = !isLocalPlayer;
                
                var buttonText = challengeButton.GetComponentInChildren<TextMeshProUGUI>();
                if (buttonText != null)
                {
                    buttonText.text = isLocalPlayer ? "自己" : "挑战";
                }
                
                if (!isLocalPlayer)
                {
                    challengeButton.onClick.AddListener(() => OnChallengeClicked(playerData));
                }
            }
        }
        
        /// <summary>
        /// 挑战按钮点击
        /// </summary>
        private void OnChallengeClicked(PVPPlayerData target)
        {
            currentChallengeTarget = target;
            
            Debug.Log($"[PVPRankingUI] ⚔️ 准备挑战: {target.PlayerName}");
            
            // 发起挑战
            var record = PVPRankingManager.Instance.Challenge(target.PlayerID);
            
            if (record != null)
            {
                // 显示挑战结果
                ShowChallengeResult(record);
            }
        }
        
        /// <summary>
        /// 显示挑战结果
        /// </summary>
        private void ShowChallengeResult(PVPChallengeRecord record)
        {
            if (challengeResultPanel == null)
            {
                Debug.LogWarning("[PVPRankingUI] ⚠️ 挑战结果面板未设置");
                return;
            }
            
            challengeResultPanel.SetActive(true);
            
            string title = record.IsVictory ? "挑战成功！" : "挑战失败";
            string message = $"积分变化: {(record.IsVictory ? "+" : "")}{record.RatingChange}\n";
            
            if (record.RankChange > 0)
            {
                message += $"排名上升 {record.RankChange} 位！";
            }
            else if (record.RankChange < 0)
            {
                message += $"排名下降 {Mathf.Abs(record.RankChange)} 位";
            }
            else
            {
                message += "排名未变化";
            }
            
            if (resultTitleText != null)
            {
                resultTitleText.text = title;
                resultTitleText.color = record.IsVictory ? Color.green : Color.red;
            }
            
            if (resultMessageText != null)
            {
                resultMessageText.text = message;
            }
        }
        
        /// <summary>
        /// 关闭挑战结果面板
        /// </summary>
        private void OnChallengeResultClose()
        {
            if (challengeResultPanel != null)
            {
                challengeResultPanel.SetActive(false);
            }
            
            // 刷新UI
            RefreshUI();
        }
        
        /// <summary>
        /// 刷新按钮点击
        /// </summary>
        private void OnRefreshClicked()
        {
            Debug.Log("[PVPRankingUI] 🔄 刷新排行榜");
            RefreshUI();
        }
        
        /// <summary>
        /// 关闭按钮点击
        /// </summary>
        private void OnCloseClicked()
        {
            if (rankingPanel != null)
            {
                rankingPanel.SetActive(false);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
        
        /// <summary>
        /// 打开排行榜面板
        /// </summary>
        public void OpenRankingPanel()
        {
            if (rankingPanel != null)
            {
                rankingPanel.SetActive(true);
            }
            else
            {
                gameObject.SetActive(true);
            }
            
            RefreshUI();
        }
    }
}

