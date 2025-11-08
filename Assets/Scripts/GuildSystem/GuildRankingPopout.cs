using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace GuildSystem
{
    /// <summary>
    /// 公会世界排行榜Popout - 显示所有公会按总身价排序
    /// </summary>
    public class GuildRankingPopout : MonoBehaviour
    {
        [Header("Popout组件")]
        [SerializeField] private GameObject popoutPanel;          // 弹窗面板
        [SerializeField] private Button closeButton;              // 关闭按钮
        
        [Header("排行榜列表")]
        [SerializeField] private Transform rankingListContent;    // 排行榜列表容器（ScrollView的Content）
        [SerializeField] private GameObject rankingRowPrefab;     // 排行榜行预制体
        
        [Header("我的公会信息")]
        [SerializeField] private GameObject myGuildRow;           // 我的公会固定行
        [SerializeField] private TMP_Text myRankText;             // 我的排名
        [SerializeField] private TMP_Text myGuildNameText;        // 我的公会名称
        [SerializeField] private TMP_Text myTotalPowerText;       // 我的公会总身价
        
        [Header("搜索")]
        [SerializeField] private TMP_InputField searchInput;      // 搜索输入框
        [SerializeField] private Button searchButton;             // 搜索按钮
        
        private List<GameObject> spawnedRows = new List<GameObject>();
        private List<(GuildInfo guild, long totalPower)> cachedRanking;
        
        private void Start()
        {
            SetupButtons();
            
            if (popoutPanel != null)
                popoutPanel.SetActive(false);
        }
        
        private void SetupButtons()
        {
            if (closeButton != null)
                closeButton.onClick.AddListener(Hide);
            
            if (searchButton != null)
                searchButton.onClick.AddListener(OnSearchClicked);
        }
        
        /// <summary>
        /// 显示排行榜Popout
        /// </summary>
        public async void Show()
        {
            if (popoutPanel != null)
                popoutPanel.SetActive(true);
            
            await RefreshRanking();
        }
        
        /// <summary>
        /// 隐藏Popout
        /// </summary>
        public void Hide()
        {
            if (popoutPanel != null)
                popoutPanel.SetActive(false);
        }
        
        /// <summary>
        /// 刷新排行榜
        /// </summary>
        private async System.Threading.Tasks.Task RefreshRanking()
        {
            ClearList();
            
            // 获取按总身价排序的公会列表
            cachedRanking = await GuildManager.Instance.GetGuildRankingByPower();
            
            if (cachedRanking == null || cachedRanking.Count == 0)
            {
                Debug.LogWarning("[GuildRankingPopout] 没有公会数据");
                return;
            }
            
            // 显示排行榜
            for (int i = 0; i < cachedRanking.Count; i++)
            {
                CreateRankingRow(cachedRanking[i].guild, i + 1, cachedRanking[i].totalPower);
            }
            
            // 显示我的公会信息
            await RefreshMyGuildInfo();
            
            Debug.Log($"[GuildRankingPopout] 显示了{cachedRanking.Count}个公会排名");
        }
        
        /// <summary>
        /// 创建排行榜行
        /// </summary>
        private void CreateRankingRow(GuildInfo guild, int rank, long totalPower)
        {
            if (rankingRowPrefab == null || rankingListContent == null)
            {
                Debug.LogError("[GuildRankingPopout] Prefab或Content未设置");
                return;
            }
            
            GameObject row = Instantiate(rankingRowPrefab, rankingListContent);
            spawnedRows.Add(row);
            
            // 设置UI组件
            var rankText = row.transform.Find("RankText")?.GetComponent<TMP_Text>();
            var guildIconImage = row.transform.Find("GuildIcon")?.GetComponent<Image>();
            var guildNameText = row.transform.Find("GuildNameText")?.GetComponent<TMP_Text>();
            var totalPowerText = row.transform.Find("TotalPowerText")?.GetComponent<TMP_Text>();
            var leaderNameText = row.transform.Find("LeaderNameText")?.GetComponent<TMP_Text>(); // ⭐ WorldRankingRowPrefab必须有这个
            
            if (rankText != null)
                rankText.text = $"#{rank}";
            
            if (guildIconImage != null)
            {
                // TODO: 加载公会图标（如果有）
                // guildIconImage.sprite = 加载图标;
            }
            
            if (guildNameText != null)
                guildNameText.text = guild.guildName;
            
            if (totalPowerText != null)
                totalPowerText.text = FormatPower(totalPower);
            
            // ⭐ 设置首领名字（WorldRankingRowPrefab必须有LeaderNameText）
            if (leaderNameText != null)
            {
                leaderNameText.text = guild.leaderPlayerName;
                Debug.Log($"[GuildRankingPopout] 公会 {guild.guildName} (ID:{guild.guildID}) 首领: {guild.leaderPlayerName}");
            }
            else
            {
                Debug.LogWarning($"[GuildRankingPopout] WorldRankingRowPrefab缺少LeaderNameText组件！");
            }
        }
        
        /// <summary>
        /// 刷新我的公会信息
        /// </summary>
        private System.Threading.Tasks.Task RefreshMyGuildInfo()
        {
            if (myGuildRow == null)
                return System.Threading.Tasks.Task.CompletedTask;
            
            var myGuild = GuildManager.Instance.GetMyGuild();
            
            if (myGuild == null)
            {
                myGuildRow.SetActive(false);
                return System.Threading.Tasks.Task.CompletedTask;
            }
            
            myGuildRow.SetActive(true);
            
            // 查找我的公会在排行榜中的位置
            int myRank = 0;
            long myTotalPower = 0;
            
            for (int i = 0; i < cachedRanking.Count; i++)
            {
                if (cachedRanking[i].guild.guildID == myGuild.guildID)
                {
                    myRank = i + 1;
                    myTotalPower = cachedRanking[i].totalPower;
                    break;
                }
            }
            
            if (myRankText != null)
                myRankText.text = myRank > 0 ? $"#{myRank}" : "#-";
            
            if (myGuildNameText != null)
                myGuildNameText.text = myGuild.guildName;
            
            if (myTotalPowerText != null)
                myTotalPowerText.text = FormatPower(myTotalPower);
            
            return System.Threading.Tasks.Task.CompletedTask;
        }
        
        /// <summary>
        /// 搜索公会（按ID）- 直接在列表中显示搜索结果
        /// 公会编号 = guildID（唯一标识符）
        /// </summary>
        private async void OnSearchClicked()
        {
            if (searchInput == null || string.IsNullOrEmpty(searchInput.text))
            {
                // 搜索框为空，显示所有公会排名
                await RefreshRanking();
                return;
            }
            
            string guildID = searchInput.text.Trim();
            
            var guild = await GuildManager.Instance.SearchGuildByID(guildID);
            
            if (guild == null)
            {
                // 未找到，清空列表
                ClearList();
                Debug.Log($"[GuildRankingPopout] 未找到ID为 {guildID} 的公会");
                return;
            }
            
            // 清空当前列表
            ClearList();
            
            // 查找该公会的排名和总身价
            int rank = 0;
            long totalPower = 0;
            
            if (cachedRanking != null)
            {
                for (int i = 0; i < cachedRanking.Count; i++)
                {
                    if (cachedRanking[i].guild.guildID == guildID)
                    {
                        rank = i + 1;
                        totalPower = cachedRanking[i].totalPower;
                        break;
                    }
                }
            }
            
            if (rank == 0)
            {
                // 公会存在但不在缓存排名中，重新计算
                totalPower = await GuildManager.Instance.GetGuildTotalPower(guildID);
            }
            
            // 只显示搜索到的这一个公会
            CreateRankingRow(guild, rank, totalPower);
            
            Debug.Log($"[GuildRankingPopout] 搜索到公会: {guild.guildName}, 排名: #{rank}");
        }
        
        /// <summary>
        /// 清空列表
        /// </summary>
        private void ClearList()
        {
            foreach (var row in spawnedRows)
            {
                if (row != null)
                    Destroy(row);
            }
            spawnedRows.Clear();
        }
        
        /// <summary>
        /// 格式化身价显示
        /// </summary>
        private string FormatPower(long power)
        {
            if (power >= 100000000) // 1亿
                return $"{power / 100000000f:F1}亿";
            else if (power >= 10000) // 1万
                return $"{power / 10000f:F1}万";
            else
                return power.ToString();
        }
    }
}
