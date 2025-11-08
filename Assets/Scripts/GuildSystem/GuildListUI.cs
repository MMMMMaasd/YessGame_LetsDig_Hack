using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

namespace GuildSystem
{
    /// <summary>
    /// 公会列表UI - 显示所有公会，支持搜索、创建、加入
    /// </summary>
    public class GuildListUI : MonoBehaviour
    {
        [Header("UI组件")]
        public Transform guildListContent;        // 公会列表容器（ScrollView的Content）
        public GameObject guildItemPrefab;        // 公会列表项预制体
        
        [Header("顶部按钮")]
        public Button createGuildButton;          // 创建公会按钮
        public Button quickJoinButton;            // 快速加入按钮
        public Button searchButton;               // 搜索按钮
        public Button refreshButton;              // 刷新按钮
        public Button backButton;                 // 返回按钮
        
        [Header("搜索")]
        public TMP_InputField searchInput;        // 搜索输入框
        
        [Header("创建公会弹窗")]
        public GameObject createGuildPopup;       // 创建公会弹窗
        public TMP_InputField guildNameInput;     // 公会名称输入
        public TMP_InputField guildNoticeInput;   // 公会公告输入
        public Button confirmCreateButton;        // 确认创建按钮
        public Button cancelCreateButton;         // 取消创建按钮
        public TMP_Text createCostText;           // 创建费用显示
        
        [Header("提示")]
        public TMP_Text messageText;              // 提示信息文本
        
        private List<GameObject> spawnedItems = new List<GameObject>();
        private int createCost = 5000;            // 创建公会费用（金币）
        
        private async void Start()
        {
            SetupButtons();
            
            // 🆕 检查是否在冷却时间内
            CheckAndShowCooldown();
            
            await RefreshGuildList();
            
            // 检查是否已加入公会
            if (GuildManager.Instance.HasJoinedGuild())
            {
                // 已加入公会，直接进入公会大厅
                EnterGuildHall();
            }
        }
        
        /// <summary>
        /// 🆕 检查并显示冷却时间提示（不禁用按钮，让玩家点击后才提示）
        /// </summary>
        private void CheckAndShowCooldown()
        {
            // 不再主动禁用按钮或显示消息
            // 让玩家点击按钮时才检查并提示
        }
        
        private void SetupButtons()
        {
            if (createGuildButton != null)
                createGuildButton.onClick.AddListener(ShowCreateGuildPopup);
            
            if (quickJoinButton != null)
                quickJoinButton.onClick.AddListener(OnQuickJoinClicked);
            
            if (searchButton != null)
                searchButton.onClick.AddListener(OnSearchClicked);
            
            if (refreshButton != null)
                refreshButton.onClick.AddListener(OnRefreshClicked);
            
            if (backButton != null)
                backButton.onClick.AddListener(OnBackClicked);
            
            if (confirmCreateButton != null)
                confirmCreateButton.onClick.AddListener(OnConfirmCreateGuild);
            
            if (cancelCreateButton != null)
                cancelCreateButton.onClick.AddListener(HideCreateGuildPopup);
            
            if (createGuildPopup != null)
                createGuildPopup.SetActive(false);
        }
        
        /// <summary>
        /// 刷新公会列表（按总身价排序）
        /// </summary>
        public async System.Threading.Tasks.Task RefreshGuildList()
        {
            ClearList();
            ShowMessage("加载中...");
            
            // 获取按总身价排序的公会列表
            var rankingList = await GuildManager.Instance.GetGuildRankingByPower();
            
            if (rankingList == null || rankingList.Count == 0)
            {
                ShowMessage("暂无公会，快来创建第一个公会吧！");
                return;
            }
            
            ShowMessage("");
            
            // 显示排名和总身价
            for (int i = 0; i < rankingList.Count; i++)
            {
                CreateGuildListItem(rankingList[i].guild, i + 1, rankingList[i].totalPower);
            }
            
            Debug.Log($"[GuildListUI] 显示了{rankingList.Count}个公会（按总身价排序）");
        }
        
        /// <summary>
        /// 创建公会列表项（带排名和总身价）
        /// </summary>
        private void CreateGuildListItem(GuildInfo guild, int rank, long totalPower)
        {
            if (guildItemPrefab == null || guildListContent == null)
            {
                Debug.LogError("[GuildListUI] Prefab或Content未设置");
                return;
            }
            
            GameObject item = Instantiate(guildItemPrefab, guildListContent);
            spawnedItems.Add(item);
            
            // 设置UI组件
            var rankText = item.transform.Find("RankText")?.GetComponent<TMP_Text>();
            var nameText = item.transform.Find("NameText")?.GetComponent<TMP_Text>();
            var levelText = item.transform.Find("LevelText")?.GetComponent<TMP_Text>();
            var memberText = item.transform.Find("MemberText")?.GetComponent<TMP_Text>();
            var powerText = item.transform.Find("PowerText")?.GetComponent<TMP_Text>();
            var joinButton = item.transform.Find("JoinButton")?.GetComponent<Button>();
            
            if (rankText != null)
                rankText.text = $"#{rank}";
            
            if (nameText != null)
                nameText.text = guild.guildName;
            
            if (levelText != null)
            {
                levelText.text = $"Lv.{guild.level}";
                Debug.Log($"[GuildListUI] 设置公会等级: {guild.guildName} -> Lv.{guild.level}");
            }
            else
            {
                Debug.LogWarning($"[GuildListUI] LevelText 组件未找到！请检查 GuildItemPrefab 是否有名为 'LevelText' 的子对象");
            }
            
            if (memberText != null)
                memberText.text = $"{guild.memberCount}/{guild.memberLimit}";
            
            if (powerText != null)
                powerText.text = FormatPower(totalPower);
            
            // 🆕 添加LeaderText显示（如果Prefab中有）
            var leaderText = item.transform.Find("LeaderText")?.GetComponent<TMP_Text>();
            if (leaderText != null)
                leaderText.text = $"首领：{guild.leaderPlayerName}";
            
            if (joinButton != null)
            {
                // 检查是否已满员
                bool isFull = guild.memberCount >= guild.memberLimit;
                
                // 🆕 只检查公会是否满员，不禁用冷却按钮（让玩家点击后才提示）
                joinButton.interactable = !isFull;
                
                var buttonText = joinButton.GetComponentInChildren<TMP_Text>();
                if (buttonText != null)
                {
                    if (isFull)
                    {
                        buttonText.text = "已满";
                    }
                    else
                    {
                        buttonText.text = "申请加入";
                    }
                }
                
                joinButton.onClick.AddListener(() => OnJoinGuildClicked(guild));
            }
        }
        
        /// <summary>
        /// 点击申请加入公会
        /// </summary>
        private async void OnJoinGuildClicked(GuildInfo guild)
        {
            // 🆕 点击时检查冷却时间
            var cooldownCheck = GuildManager.Instance.CheckCanJoinGuild();
            if (!cooldownCheck.canJoin)
            {
                ShowMessage(cooldownCheck.message);
                return;
            }
            
            ShowMessage("申请中...");
            
            var result = await GuildManager.Instance.ApplyToGuild(guild.guildID);
            
            if (result.success)
            {
                ShowMessage($"成功加入{guild.guildName}！");
                await System.Threading.Tasks.Task.Delay(500);
                // 🆕 立即跳转到公会界面_已加入
                SceneManager.LoadScene("公会界面_已加入");
            }
            else
            {
                ShowMessage(result.message);
            }
        }
        
        /// <summary>
        /// 显示创建公会弹窗
        /// </summary>
        private void ShowCreateGuildPopup()
        {
            // 🆕 点击时检查冷却时间
            var cooldownCheck = GuildManager.Instance.CheckCanJoinGuild();
            if (!cooldownCheck.canJoin)
            {
                ShowMessage(cooldownCheck.message);
                return;
            }
            
            if (createGuildPopup != null)
            {
                createGuildPopup.SetActive(true);
                
                if (createCostText != null)
                    createCostText.text = $"创建费用：{createCost}金币";
            }
        }
        
        /// <summary>
        /// 隐藏创建公会弹窗
        /// </summary>
        private void HideCreateGuildPopup()
        {
            if (createGuildPopup != null)
            {
                createGuildPopup.SetActive(false);
            }
        }
        
        /// <summary>
        /// 确认创建公会
        /// </summary>
        private async void OnConfirmCreateGuild()
        {
            string guildName = guildNameInput?.text ?? "";
            string notice = guildNoticeInput?.text ?? "欢迎加入我们的公会！";
            
            if (string.IsNullOrEmpty(guildName))
            {
                ShowMessage("请输入公会名称");
                return;
            }
            
            if (guildName.Length < 2 || guildName.Length > 12)
            {
                ShowMessage("公会名称长度为2-12个字符");
                return;
            }
            
            // 🆕 检查冷却时间
            var cooldownCheck = GuildManager.Instance.CheckCanJoinGuild();
            if (!cooldownCheck.canJoin)
            {
                ShowMessage(cooldownCheck.message);
                return;
            }
            
            // 检查金币是否足够
            if (DigManager.Instance?.Player?.Gold < createCost)
            {
                ShowMessage("金币不足！");
                return;
            }
            
            HideCreateGuildPopup();
            ShowMessage("创建中...");
            
            var result = await GuildManager.Instance.CreateGuild(guildName, notice);
            
            if (result.success)
            {
                // 扣除金币
                DigManager.Instance.Player.Gold -= createCost;
                DigManager.Instance.SavePlayerData();
                
                ShowMessage($"公会'{guildName}'创建成功！");
                await System.Threading.Tasks.Task.Delay(500);
                // 🆕 立即跳转到公会界面_已加入
                SceneManager.LoadScene("公会界面_已加入");
            }
            else
            {
                ShowMessage(result.message);
            }
        }
        
        /// <summary>
        /// 快速加入
        /// </summary>
        private async void OnQuickJoinClicked()
        {
            // 🆕 点击时检查冷却时间
            var cooldownCheck = GuildManager.Instance.CheckCanJoinGuild();
            if (!cooldownCheck.canJoin)
            {
                ShowMessage(cooldownCheck.message);
                return;
            }
            
            ShowMessage("匹配中...");
            
            var result = await GuildManager.Instance.QuickJoinGuild();
            
            if (result.success)
            {
                ShowMessage("成功加入公会！");
                await System.Threading.Tasks.Task.Delay(500);
                // 🆕 立即跳转到公会界面_已加入
                SceneManager.LoadScene("公会界面_已加入");
            }
            else
            {
                ShowMessage(result.message);
            }
        }
        
        /// <summary>
        /// 搜索公会
        /// </summary>
        private async void OnSearchClicked()
        {
            string keyword = searchInput?.text ?? "";
            
            if (string.IsNullOrEmpty(keyword))
            {
                await RefreshGuildList();
                return;
            }
            
            ClearList();
            ShowMessage("搜索中...");
            
            var guilds = await GuildManager.Instance.SearchGuilds(keyword);
            
            ShowMessage("");
            
            if (guilds.Count == 0)
            {
                ShowMessage("未找到匹配的公会");
                return;
            }
            
            // 对搜索结果也计算总身价和排名
            var rankingList = await GuildManager.Instance.GetGuildRankingByPower();
            
            foreach (var guild in guilds)
            {
                // 在排名列表中找到这个公会的排名和总身价
                int rank = 0;
                long totalPower = 0;
                
                for (int i = 0; i < rankingList.Count; i++)
                {
                    if (rankingList[i].guild.guildID == guild.guildID)
                    {
                        rank = i + 1;
                        totalPower = rankingList[i].totalPower;
                        break;
                    }
                }
                
                CreateGuildListItem(guild, rank, totalPower);
            }
        }
        
        /// <summary>
        /// 刷新列表
        /// </summary>
        private async void OnRefreshClicked()
        {
            await RefreshGuildList();
        }
        
        /// <summary>
        /// 返回主界面
        /// </summary>
        private void OnBackClicked()
        {
            SceneManager.LoadScene("主界面");
        }
        
        /// <summary>
        /// 进入公会大厅
        /// </summary>
        private void EnterGuildHall()
        {
            SceneManager.LoadScene("GuildHall");
        }
        
        /// <summary>
        /// 清空列表
        /// </summary>
        private void ClearList()
        {
            foreach (var item in spawnedItems)
            {
                if (item != null)
                    Destroy(item);
            }
            spawnedItems.Clear();
        }
        
        /// <summary>
        /// 显示提示信息（1秒后自动消失）
        /// </summary>
        private void ShowMessage(string message, float duration = 1f)
        {
            if (messageText != null)
            {
                messageText.text = message;
                messageText.gameObject.SetActive(!string.IsNullOrEmpty(message));
                
                // 🆕 自动消失
                if (!string.IsNullOrEmpty(message) && duration > 0)
                {
                    StartCoroutine(HideMessageAfterDelay(duration));
                }
            }
        }
        
        /// <summary>
        /// 延迟隐藏提示
        /// </summary>
        private System.Collections.IEnumerator HideMessageAfterDelay(float delay)
        {
            yield return new UnityEngine.WaitForSeconds(delay);
            
            if (messageText != null)
            {
                messageText.gameObject.SetActive(false);
            }
        }
        
        /// <summary>
        /// 格式化战力数字
        /// </summary>
        private string FormatPower(long power)
        {
            if (power >= 1000000)
                return $"{power / 1000000.0:F1}M";
            if (power >= 1000)
                return $"{power / 1000.0:F1}K";
            return power.ToString();
        }
    }
}

