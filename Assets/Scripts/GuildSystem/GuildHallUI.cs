using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

namespace GuildSystem
{
    /// <summary>
    /// 公会大厅UI - 显示公会详细信息和成员列表
    /// </summary>
    public class GuildHallUI : MonoBehaviour
    {
        [Header("公会信息")]
        public TMP_Text guildNameText;            // 公会名称
        public TMP_Text guildIDText;              // 公会编号
        public TMP_Text leaderWechatText;         // 盟主微信
        public TMP_Text guildNoticeText;          // 公告
        public TMP_Text guildLevelText;           // 等级
        public TMP_Text guildExpText;             // 经验
        public TMP_Text totalPowerText;           // 总战力
        public TMP_Text guildCoinText;            // 公会币
        public TMP_Text rankingText;              // 排名
        
        [Header("成员列表")]
        public Transform memberListContent;       // 成员列表容器
        public GameObject memberItemPrefab;       // 成员列表项预制体
        
        [Header("功能入口按钮")]
        public Button hallButton;                 // 大厅按钮（默认）
        public Button noticeButton;               // 公告按钮
        public Button constructionButton;         // 建设/任务按钮
        public Button shopButton;                 // 商店按钮
        
        [Header("操作按钮")]
        public Button editNoticeButton;           // 编辑公告（盟主/管理）
        public Button donateButton;               // 捐献按钮（跳转到建设Scene）
        public Button claimRewardButton;          // 领取福利按钮
        public Button leaveGuildButton;           // 退出公会按钮
        public Button dissolveGuildButton;        // 解散公会按钮（盟主）
        public Button backButton;                 // 返回按钮
        
        [Header("功能面板")]
        public GameObject hallPanel;              // 大厅面板（公会信息+成员列表）
        public GameObject noticePanel;            // 公告面板（只读公告，按钮编辑）
        public GameObject shopPopup;              // 商店弹窗
        
        [Header("编辑公告弹窗")]
        public GameObject editNoticePopup;        // 编辑公告弹窗
        public TMP_InputField noticeInput;        // 公告输入框
        public Button confirmEditButton;          // 确认编辑按钮
        public Button cancelEditButton;           // 取消编辑按钮
        
        [Header("捐献弹窗")]
        public GameObject donatePopup;            // 捐献弹窗
        public TMP_InputField donateAmountInput;  // 捐献数量输入
        public Slider donateSlider;               // 捐献滑块
        public Button confirmDonateButton;        // 确认捐献按钮
        public Button cancelDonateButton;         // 取消捐献按钮
        public TMP_Text donatePreviewText;        // 捐献预览（获得多少经验/贡献）
        
        [Header("成员详情弹窗")]
        public GameObject memberDetailPopup;      // 成员详情弹窗
        public TMP_Text detailNameText;           // 成员名称
        public TMP_Text detailLevelText;          // 成员等级
        public TMP_Text detailPowerText;          // 成员战力
        public TMP_Text detailRoleText;           // 职位
        public TMP_Text detailContributionText;   // 贡献
        public Button kickButton;                 // 踢出按钮（管理）
        public Button promoteButton;              // 晋升按钮（管理）
        public Button transferLeaderButton;       // 转让盟主按钮（盟主）
        public Button closeMemberDetailButton;    // 关闭按钮
        
        private List<GameObject> spawnedMembers = new List<GameObject>();
        private GuildMember selectedMember;       // 当前选中的成员
        
        private async void Start()
        {
            SetupButtons();
            
            // 检查是否已加入公会
            if (!GuildManager.Instance.HasJoinedGuild())
            {
                Debug.LogWarning("[GuildHallUI] 未加入公会，返回公会列表");
                SceneManager.LoadScene("GuildList");
                return;
            }
            
            await RefreshGuildInfo();
            await RefreshMemberList();
            
            UpdateButtonVisibility();
            
            // 隐藏所有弹窗
            if (editNoticePopup != null) editNoticePopup.SetActive(false);
            if (donatePopup != null) donatePopup.SetActive(false);
            if (memberDetailPopup != null) memberDetailPopup.SetActive(false);
        }
        
        private void SetupButtons()
        {
            // 🆕 功能入口按钮
            if (hallButton != null)
                hallButton.onClick.AddListener(() => SwitchPanel("hall"));
            
            if (noticeButton != null)
                noticeButton.onClick.AddListener(() => SwitchPanel("notice"));
            
            if (constructionButton != null)
                constructionButton.onClick.AddListener(OnConstructionClicked);
            
            if (shopButton != null)
                shopButton.onClick.AddListener(OnShopClicked);
            
            // 操作按钮
            if (editNoticeButton != null)
                editNoticeButton.onClick.AddListener(ShowEditNoticePopup);
            
            if (donateButton != null)
                donateButton.onClick.AddListener(OnConstructionClicked);
            
            if (claimRewardButton != null)
                claimRewardButton.onClick.AddListener(OnClaimRewardClicked);
            
            if (leaveGuildButton != null)
                leaveGuildButton.onClick.AddListener(OnLeaveGuildClicked);
            
            if (dissolveGuildButton != null)
                dissolveGuildButton.onClick.AddListener(OnDissolveGuildClicked);
            
            if (backButton != null)
                backButton.onClick.AddListener(OnBackClicked);
            
            if (confirmEditButton != null)
                confirmEditButton.onClick.AddListener(OnConfirmEditNotice);
            
            if (cancelEditButton != null)
                cancelEditButton.onClick.AddListener(HideEditNoticePopup);
            
            if (confirmDonateButton != null)
                confirmDonateButton.onClick.AddListener(OnConfirmDonate);
            
            if (cancelDonateButton != null)
                cancelDonateButton.onClick.AddListener(HideDonatePopup);
            
            if (closeMemberDetailButton != null)
                closeMemberDetailButton.onClick.AddListener(HideMemberDetailPopup);
            
            if (kickButton != null)
                kickButton.onClick.AddListener(OnKickMemberClicked);
            
            if (promoteButton != null)
                promoteButton.onClick.AddListener(OnPromoteMemberClicked);
            
            if (transferLeaderButton != null)
                transferLeaderButton.onClick.AddListener(OnTransferLeaderClicked);
        }
        
        /// <summary>
        /// 刷新公会信息显示
        /// </summary>
        public async System.Threading.Tasks.Task RefreshGuildInfo()
        {
            await GuildManager.Instance.RefreshMyGuildInfo();
            
            var guild = GuildManager.Instance.GetMyGuild();
            if (guild == null)
            {
                Debug.LogError("[GuildHallUI] 公会信息为空");
                return;
            }
            
            if (guildNameText != null)
                guildNameText.text = guild.guildName;
            
            if (guildIDText != null)
                guildIDText.text = $"编号：{guild.guildID}";
            
            if (leaderWechatText != null)
                leaderWechatText.text = $"盟主：{guild.leaderPlayerName}";
            
            if (guildNoticeText != null)
                guildNoticeText.text = guild.guildNotice;
            
            if (guildLevelText != null)
                guildLevelText.text = $"Lv.{guild.level}";
            
            // 获取升级所需经验（从GuildConfig）
            int requiredExp = guild.level * 5000;  // 简化计算，应从配置读取
            
            if (guildExpText != null)
                guildExpText.text = $"{guild.exp}/{requiredExp}";
            
            if (totalPowerText != null)
                totalPowerText.text = FormatPower(guild.totalPower);
            
            if (guildCoinText != null)
                guildCoinText.text = guild.guildCoin.ToString();
            
            if (rankingText != null)
                rankingText.text = $"排名：#{guild.ranking}";
        }
        
        /// <summary>
        /// 刷新成员列表
        /// </summary>
        public async System.Threading.Tasks.Task RefreshMemberList()
        {
            ClearMemberList();
            
            var guild = GuildManager.Instance.GetMyGuild();
            if (guild == null) return;
            
            var members = await GuildManager.Instance.GetGuildMembers(guild.guildID);
            
            foreach (var member in members)
            {
                CreateMemberListItem(member);
            }
        }
        
        /// <summary>
        /// 创建成员列表项
        /// </summary>
        private void CreateMemberListItem(GuildMember member)
        {
            if (memberItemPrefab == null || memberListContent == null) return;
            
            GameObject item = Instantiate(memberItemPrefab, memberListContent);
            spawnedMembers.Add(item);
            
            // 设置UI组件
            var roleIcon = item.transform.Find("RoleIcon")?.GetComponent<Image>();
            var nameText = item.transform.Find("NameText")?.GetComponent<TMP_Text>();
            var levelText = item.transform.Find("LevelText")?.GetComponent<TMP_Text>();
            var powerText = item.transform.Find("PowerText")?.GetComponent<TMP_Text>();
            var contributionText = item.transform.Find("ContributionText")?.GetComponent<TMP_Text>();
            var detailButton = item.GetComponent<Button>();
            
            if (nameText != null)
                nameText.text = member.playerName;
            
            if (levelText != null)
                levelText.text = $"Lv.{member.playerLevel}";
            
            if (powerText != null)
                powerText.text = FormatPower(member.playerPower);
            
            if (contributionText != null)
                contributionText.text = $"贡献：{member.contribution}";
            
            // 设置职位图标颜色
            if (roleIcon != null)
            {
                roleIcon.color = GetRoleColor(member.role);
            }
            
            // 点击显示详情
            if (detailButton != null)
            {
                detailButton.onClick.AddListener(() => ShowMemberDetail(member));
            }
        }
        
        /// <summary>
        /// 显示成员详情
        /// </summary>
        private void ShowMemberDetail(GuildMember member)
        {
            if (memberDetailPopup == null) return;
            
            selectedMember = member;
            memberDetailPopup.SetActive(true);
            
            if (detailNameText != null)
                detailNameText.text = member.playerName;
            
            if (detailLevelText != null)
                detailLevelText.text = $"等级：{member.playerLevel}";
            
            if (detailPowerText != null)
                detailPowerText.text = $"战力：{FormatPower(member.playerPower)}";
            
            if (detailRoleText != null)
                detailRoleText.text = $"职位：{GetRoleName(member.role)}";
            
            if (detailContributionText != null)
                detailContributionText.text = $"贡献：{member.contribution}";
            
            // 更新按钮可见性
            bool canManage = GuildManager.Instance.HasManagementPermission();
            bool isLeader = GuildManager.Instance.IsLeader();
            bool isSelf = member.playerID == (DigManager.Instance?.Player?.PlayerID ?? "");
            
            if (kickButton != null)
                kickButton.gameObject.SetActive(canManage && !isSelf && member.role != GuildRole.Leader);
            
            if (promoteButton != null)
                promoteButton.gameObject.SetActive(canManage && !isSelf && member.role != GuildRole.Leader);
            
            if (transferLeaderButton != null)
                transferLeaderButton.gameObject.SetActive(isLeader && !isSelf);
        }
        
        /// <summary>
        /// 隐藏成员详情
        /// </summary>
        private void HideMemberDetailPopup()
        {
            if (memberDetailPopup != null)
                memberDetailPopup.SetActive(false);
        }
        
        /// <summary>
        /// 踢出成员
        /// </summary>
        private async void OnKickMemberClicked()
        {
            if (selectedMember == null) return;
            
            var result = await GuildManager.Instance.KickMember(selectedMember.playerID);
            
            if (result.success)
            {
                HideMemberDetailPopup();
                await RefreshMemberList();
                await RefreshGuildInfo();
            }
            else
            {
                Debug.LogWarning($"踢出失败: {result.message}");
            }
        }
        
        /// <summary>
        /// 晋升成员
        /// </summary>
        private async void OnPromoteMemberClicked()
        {
            if (selectedMember == null) return;
            
            // 简化：直接晋升为官员
            GuildRole newRole = GuildRole.Officer;
            
            var result = await GuildManager.Instance.PromoteMember(selectedMember.playerID, newRole);
            
            if (result.success)
            {
                HideMemberDetailPopup();
                await RefreshMemberList();
            }
            else
            {
                Debug.LogWarning($"晋升失败: {result.message}");
            }
        }
        
        /// <summary>
        /// 转让盟主
        /// </summary>
        private async void OnTransferLeaderClicked()
        {
            if (selectedMember == null) return;
            
            var result = await GuildManager.Instance.TransferLeadership(selectedMember.playerID);
            
            if (result.success)
            {
                HideMemberDetailPopup();
                await RefreshMemberList();
                await RefreshGuildInfo();
                UpdateButtonVisibility();
            }
            else
            {
                Debug.LogWarning($"转让失败: {result.message}");
            }
        }
        
        /// <summary>
        /// 显示编辑公告弹窗
        /// </summary>
        private void ShowEditNoticePopup()
        {
            if (editNoticePopup == null) return;
            
            var guild = GuildManager.Instance.GetMyGuild();
            if (guild == null) return;
            
            editNoticePopup.SetActive(true);
            
            if (noticeInput != null)
                noticeInput.text = guild.guildNotice;
        }
        
        /// <summary>
        /// 隐藏编辑公告弹窗
        /// </summary>
        private void HideEditNoticePopup()
        {
            if (editNoticePopup != null)
                editNoticePopup.SetActive(false);
        }
        
        /// <summary>
        /// 确认编辑公告
        /// </summary>
        private async void OnConfirmEditNotice()
        {
            string newNotice = noticeInput?.text ?? "";
            
            if (string.IsNullOrEmpty(newNotice))
            {
                Debug.LogWarning("公告不能为空");
                return;
            }
            
            var result = await GuildManager.Instance.UpdateNotice(newNotice);
            
            if (result.success)
            {
                HideEditNoticePopup();
                await RefreshGuildInfo();
            }
            else
            {
                Debug.LogWarning($"更新公告失败: {result.message}");
            }
        }
        
        /// <summary>
        /// 显示捐献弹窗
        /// </summary>
        private void ShowDonatePopup()
        {
            if (donatePopup == null) return;
            
            donatePopup.SetActive(true);
            
            if (donateSlider != null)
            {
                long maxGold = DigManager.Instance?.Player?.Gold ?? 0;
                donateSlider.maxValue = Mathf.Min((int)maxGold, 100000);
                donateSlider.value = 0;
                donateSlider.onValueChanged.AddListener(UpdateDonatePreview);
            }
            
            UpdateDonatePreview(0);
        }
        
        /// <summary>
        /// 隐藏捐献弹窗
        /// </summary>
        private void HideDonatePopup()
        {
            if (donatePopup != null)
                donatePopup.SetActive(false);
        }
        
        /// <summary>
        /// 更新捐献预览
        /// </summary>
        private void UpdateDonatePreview(float amount)
        {
            int donateAmount = (int)amount;
            int expGain = donateAmount * 10;
            int contributionGain = donateAmount;
            
            if (donatePreviewText != null)
            {
                donatePreviewText.text = $"捐献{donateAmount}金币\n获得{expGain}公会经验\n获得{contributionGain}个人贡献";
            }
        }
        
        /// <summary>
        /// 确认捐献
        /// </summary>
        private async void OnConfirmDonate()
        {
            int amount = (int)(donateSlider?.value ?? 0);
            
            if (amount <= 0)
            {
                Debug.LogWarning("捐献数量必须大于0");
                return;
            }
            
            // 检查金币
            if (DigManager.Instance?.Player?.Gold < amount)
            {
                Debug.LogWarning("金币不足");
                return;
            }
            
            var result = await GuildManager.Instance.Donate(amount);
            
            if (result.success)
            {
                // 扣除金币
                DigManager.Instance.Player.Gold -= amount;
                DigManager.Instance.SavePlayerData();
                
                HideDonatePopup();
                await RefreshGuildInfo();
                
                Debug.Log($"捐献成功！获得{result.addedExp}经验，{result.addedContribution}贡献");
            }
            else
            {
                Debug.LogWarning("捐献失败");
            }
        }
        
        /// <summary>
        /// 领取福利
        /// </summary>
        private void OnClaimRewardClicked()
        {
            // TODO: 实现每日福利领取
            Debug.Log("领取每日福利功能待实现");
        }
        
        /// <summary>
        /// 退出公会
        /// </summary>
        private async void OnLeaveGuildClicked()
        {
            var result = await GuildManager.Instance.LeaveGuild();
            
            if (result.success)
            {
                Debug.Log("已退出公会");
                SceneManager.LoadScene("GuildList");
            }
            else
            {
                Debug.LogWarning($"退出失败: {result.message}");
            }
        }
        
        /// <summary>
        /// 解散公会
        /// </summary>
        private async void OnDissolveGuildClicked()
        {
            var result = await GuildManager.Instance.DissolveGuild();
            
            if (result.success)
            {
                Debug.Log("公会已解散");
                SceneManager.LoadScene("GuildList");
            }
            else
            {
                Debug.LogWarning($"解散失败: {result.message}");
            }
        }
        
        /// <summary>
        /// 切换功能面板
        /// </summary>
        private void SwitchPanel(string panelName)
        {
            // 隐藏所有面板
            if (hallPanel != null) hallPanel.SetActive(false);
            if (noticePanel != null) noticePanel.SetActive(false);
            
            // 显示选中的面板
            switch (panelName)
            {
                case "hall":
                    if (hallPanel != null) hallPanel.SetActive(true);
                    break;
                case "notice":
                    if (noticePanel != null) noticePanel.SetActive(true);
                    break;
            }
        }
        
        /// <summary>
        /// 跳转到建设Scene
        /// </summary>
        private void OnConstructionClicked()
        {
            SceneManager.LoadScene("工会建设");
        }
        
        /// <summary>
        /// 打开商店弹窗
        /// </summary>
        private void OnShopClicked()
        {
            if (shopPopup != null)
            {
                shopPopup.SetActive(true);
                
                // 刷新商店（如果有GuildShopUI组件）
                var shopUI = shopPopup.GetComponent<GuildShopUI>();
                if (shopUI != null)
                {
                    // shopUI会自动刷新
                }
            }
        }
        
        /// <summary>
        /// 返回
        /// </summary>
        private void OnBackClicked()
        {
            SceneManager.LoadScene("MainMenu");
        }
        
        /// <summary>
        /// 清空成员列表
        /// </summary>
        private void ClearMemberList()
        {
            foreach (var item in spawnedMembers)
            {
                if (item != null)
                    Destroy(item);
            }
            spawnedMembers.Clear();
        }
        
        /// <summary>
        /// 更新按钮可见性（根据权限）
        /// </summary>
        private void UpdateButtonVisibility()
        {
            bool hasManagement = GuildManager.Instance.HasManagementPermission();
            bool isLeader = GuildManager.Instance.IsLeader();
            
            if (editNoticeButton != null)
                editNoticeButton.gameObject.SetActive(hasManagement);
            
            if (dissolveGuildButton != null)
                dissolveGuildButton.gameObject.SetActive(isLeader);
        }
        
        /// <summary>
        /// 获取职位颜色
        /// </summary>
        private Color GetRoleColor(GuildRole role)
        {
            switch (role)
            {
                case GuildRole.Leader: return new Color(1f, 0.84f, 0f);      // 金色
                case GuildRole.ViceLeader: return new Color(0.75f, 0f, 1f);  // 紫色
                case GuildRole.Officer: return new Color(0f, 0.5f, 1f);      // 蓝色
                case GuildRole.Elite: return new Color(0f, 1f, 0f);          // 绿色
                default: return Color.white;                                  // 白色
            }
        }
        
        /// <summary>
        /// 获取职位名称
        /// </summary>
        private string GetRoleName(GuildRole role)
        {
            switch (role)
            {
                case GuildRole.Leader: return "盟主";
                case GuildRole.ViceLeader: return "副盟主";
                case GuildRole.Officer: return "官员";
                case GuildRole.Elite: return "精英";
                default: return "成员";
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

