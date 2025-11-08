using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace PVPSystem
{
    /// <summary>
    /// PVP主排行榜面板
    /// 显示前3名、排行榜列表、我的排名、挑战按钮
    /// </summary>
    public class PVPRankingMainPanel : MonoBehaviour
    {
        [Header("前三名槽位")]
        [SerializeField] private PVPTopRankSlot rank1Slot;  // 第1名（中间）
        [SerializeField] private PVPTopRankSlot rank2Slot;  // 第2名（左边）
        [SerializeField] private PVPTopRankSlot rank3Slot;  // 第3名（右边）
        
        [Header("排行榜列表")]
        [SerializeField] private Transform rankingListContent;
        [SerializeField] private GameObject rankingItemPrefab;
        
        [Header("我的排名")]
        [SerializeField] private TextMeshProUGUI myRankText;
        [SerializeField] private TextMeshProUGUI myRatingText;
        [SerializeField] private TextMeshProUGUI myRecordText;      // ⭐ 战绩显示（X胜/Y负）
        [SerializeField] private TextMeshProUGUI myWinRateText;     // ⭐ 胜率显示（百分比）
        
        [Header("按钮")]
        [SerializeField] private Button challengeButton;
        [SerializeField] private Button closeButton;
        
        [Header("挑战选择面板")]
        [SerializeField] private PVPChallengeListPanel challengeListPanel;
        
        private List<GameObject> rankingItems = new List<GameObject>();
        
        private void Start()
        {
            // 绑定按钮事件
            if (challengeButton != null)
            {
                challengeButton.onClick.AddListener(OnChallengeButtonClicked);
            }
            
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(OnCloseButtonClicked);
            }
            
            // 刷新显示
            RefreshUI();
        }
        
        private void OnEnable()
        {
            // 刷新UI
            RefreshUI();
            
            // ⭐⭐⭐ 确保从战斗返回时，PVPChallengeListPopup是关闭的
            if (PVPBattleConnector.Instance != null && PVPBattleConnector.Instance.ShouldOpenPVPUI())
            {
                Debug.Log("[PVPRankingMain] 🔄 从PVP战斗返回，PVPRankingMainPopup已打开，确保PVPChallengeListPopup关闭");
                
                // 确保挑战列表是关闭的（先尝试直接引用）
                if (challengeListPanel != null)
                {
                    challengeListPanel.gameObject.SetActive(false);
                    Debug.Log("[PVPRankingMain] ✅ 通过引用关闭PVPChallengeListPopup");
                }
                else
                {
                    // 如果引用为空，尝试通过FindObjectOfType查找（包括非激活对象）
                    var panel = FindObjectOfType<PVPChallengeListPanel>(true);
                    if (panel != null)
                    {
                        panel.gameObject.SetActive(false);
                        Debug.Log("[PVPRankingMain] ✅ 通过查找关闭PVPChallengeListPopup");
                    }
                }
            }
        }
        
        /// <summary>
        /// 刷新UI显示
        /// </summary>
        public void RefreshUI()
        {
            if (PVPRankingManager_V2.Instance == null)
            {
                Debug.LogWarning("[PVPRankingMain] ⚠️ PVPRankingManager未初始化");
                return;
            }
            
            Debug.Log($"[PVPRankingMain] 🔄 开始刷新UI");
            
            // ⭐⭐⭐ 强制同步本地玩家最新数据（关键修复）
            PVPRankingManager_V2.Instance.SyncLocalPlayerData();
            
            var ranking = PVPRankingManager_V2.Instance.GetGlobalRanking(100);
            
            // 显示前三名
            DisplayTopThree(ranking);
            
            // 显示排行榜列表（从第4名开始）
            DisplayRankingList(ranking);
            
            // 显示我的排名
            DisplayMyRank();
            
            Debug.Log($"[PVPRankingMain] ✅ UI刷新完成，排行榜共{ranking.Count}人");
        }
        
        /// <summary>
        /// 显示前三名
        /// </summary>
        private void DisplayTopThree(List<PVPPlayerData> ranking)
        {
            if (ranking.Count >= 1 && rank1Slot != null)
            {
                rank1Slot.SetData(ranking[0]);
            }
            
            if (ranking.Count >= 2 && rank2Slot != null)
            {
                rank2Slot.SetData(ranking[1]);
            }
            
            if (ranking.Count >= 3 && rank3Slot != null)
            {
                rank3Slot.SetData(ranking[2]);
            }
        }
        
        /// <summary>
        /// 显示排行榜列表（从第4名开始）
        /// </summary>
        private void DisplayRankingList(List<PVPPlayerData> ranking)
        {
            // 清空旧的列表项
            foreach (var item in rankingItems)
            {
                Destroy(item);
            }
            rankingItems.Clear();
            
            // 从第4名开始显示
            for (int i = 3; i < ranking.Count && i < 50; i++)  // 最多显示到第50名
            {
                CreateRankingItem(ranking[i]);
            }
        }
        
        /// <summary>
        /// 创建排行榜列表项
        /// </summary>
        private void CreateRankingItem(PVPPlayerData playerData)
        {
            if (rankingItemPrefab == null || rankingListContent == null)
            {
                return;
            }
            
            GameObject itemObj = Instantiate(rankingItemPrefab, rankingListContent);
            rankingItems.Add(itemObj);
            
            // 获取UI组件
            var rankText = itemObj.transform.Find("RankText")?.GetComponent<TextMeshProUGUI>();
            var nameText = itemObj.transform.Find("NameText")?.GetComponent<TextMeshProUGUI>();
            var ratingText = itemObj.transform.Find("RatingText")?.GetComponent<TextMeshProUGUI>();
            var icon = itemObj.transform.Find("Icon")?.GetComponent<Image>();
            
            // 设置数据
            if (rankText != null)
            {
                rankText.text = $"#{playerData.Rank}";
            }
            
            if (nameText != null)
            {
                nameText.text = playerData.PlayerName;
                
                // 本地玩家高亮显示
                if (playerData.PlayerID == "LOCAL_PLAYER")
                {
                    nameText.color = new Color(0.25f, 0.5f, 1f); // 蓝色
                }
            }
            
            if (ratingText != null)
            {
                ratingText.text = $"{playerData.PVPRating}";
            }
            
            // Debug：输出排名项数据
            if (playerData.PlayerID == "LOCAL_PLAYER")
            {
                Debug.Log($"[PVPRankingMain] 📋 排行榜显示本地玩家: 排名#{playerData.Rank}, 积分={playerData.PVPRating}, 战绩={playerData.Wins}胜/{playerData.Losses}负");
            }
            
            // TODO: 设置玩家头像
            // if (icon != null)
            // {
            //     icon.sprite = GetPlayerIcon(playerData.PlayerIconPath);
            // }
        }
        
        /// <summary>
        /// 显示我的排名
        /// </summary>
        private void DisplayMyRank()
        {
            // ⭐ 直接从PlayerData读取最新数据
            var player = DigManager.Instance?.Player;
            if (player == null)
            {
                Debug.LogWarning("[PVPRankingMain] ⚠️ PlayerData为空");
                return;
            }
            
            // 获取排名信息
            var localPlayer = PVPRankingManager_V2.Instance?.GetLocalPlayerData();
            
            if (myRankText != null)
            {
                if (localPlayer != null && localPlayer.Rank > 0 && localPlayer.Rank <= 100)
                {
                    myRankText.text = $"我的排名：第{localPlayer.Rank}名";
                }
                else
                {
                    myRankText.text = "我的排名：未上榜";
                }
            }
            
            // ⭐⭐⭐ 积分和战绩直接从PlayerData读取（确保实时准确）
            if (myRatingText != null)
            {
                myRatingText.text = $"我的斗宝积分：{player.PVPRating}";
                Debug.Log($"[PVPRankingMain] 📊 显示积分: {player.PVPRating}（从PlayerData读取）");
            }
            
            // ⭐⭐⭐ 战绩显示（实时从PlayerData读取）
            if (myRecordText != null)
            {
                myRecordText.text = $"{player.PVPWins}胜/{player.PVPLosses}负";
                Debug.Log($"[PVPRankingMain] 📊 显示战绩: {player.PVPWins}胜/{player.PVPLosses}负（从PlayerData读取）");
            }
            
            // ⭐⭐⭐ 胜率显示（实时计算）
            if (myWinRateText != null)
            {
                float winRate = player.PVPWinRate; // 使用PlayerData的计算属性
                myWinRateText.text = $"胜率：{winRate:F1}%";
                Debug.Log($"[PVPRankingMain] 📊 显示胜率: {winRate:F1}%（实时计算）");
            }
        }
        
        /// <summary>
        /// 挑战按钮点击
        /// </summary>
        private void OnChallengeButtonClicked()
        {
            Debug.Log("[PVPRankingMain] 🎯 打开挑战选择面板");
            
            if (challengeListPanel != null)
            {
                challengeListPanel.gameObject.SetActive(true);
                challengeListPanel.RefreshUI();
            }
            
            // 隐藏当前面板
            gameObject.SetActive(false);
        }
        
        /// <summary>
        /// 关闭按钮点击
        /// </summary>
        private void OnCloseButtonClicked()
        {
            gameObject.SetActive(false);
        }
        
        /// <summary>
        /// 打开面板
        /// </summary>
        public void OpenPanel()
        {
            gameObject.SetActive(true);
            RefreshUI();
        }
    }
    
    /// <summary>
    /// 前三名槽位组件
    /// </summary>
    [System.Serializable]
    public class PVPTopRankSlot
    {
        public GameObject slotObject;
        public Image iconImage;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI ratingText;
        
        public void SetData(PVPPlayerData data)
        {
            if (slotObject != null)
            {
                slotObject.SetActive(true);
            }
            
            if (nameText != null)
            {
                nameText.text = data.PlayerName;
            }
            
            if (ratingText != null)
            {
                ratingText.text = $"{data.PVPRating}";
            }
            
            // TODO: 设置玩家头像
            // if (iconImage != null)
            // {
            //     iconImage.sprite = GetPlayerIcon(data.PlayerIconPath);
            // }
        }
    }
}

