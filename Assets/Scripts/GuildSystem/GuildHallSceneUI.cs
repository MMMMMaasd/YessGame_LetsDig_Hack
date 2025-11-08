using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

namespace GuildSystem
{
    /// <summary>
    /// 工会大厅Scene UI
    /// 显示公会详细信息和所有成员列表
    /// </summary>
    public class GuildHallSceneUI : MonoBehaviour
    {
        [Header("公会详细信息")]
        public Image guildIconImage;              // 公会图标
        public TMP_Text guildNameText;            // 公会名称
        public TMP_Text guildIDText;              // 公会编号
        public TMP_Text guildLevelText;           // 公会等级
        public TMP_Text leaderWechatText;         // 盟主微信
        public TMP_Text guildNoticeText;          // 公会公告
        public TMP_Text guildExpText;             // 公会经验 XX/XXXX
        public Slider guildExpSlider;             // 经验进度条
        public TMP_Text memberCountText;          // 成员数量 XX/XX
        public TMP_Text totalPowerText;           // 总战力
        public TMP_Text rankingText;              // 排名
        
        [Header("公告功能")]
        public Button noticeButton;               // 公告按钮（盟主点击可编辑，成员点击无效）
        
        [Header("管理按钮（仅盟主可见）")]
        public Button manageButton;               // 管理按钮（盟主专属）
        
        [Header("编辑公告弹窗（仅盟主可见）")]
        public GameObject editNoticePopup;
        public TMP_InputField editNoticeInput;
        public Button confirmEditButton;
        public Button cancelEditButton;
        
        [Header("成员列表")]
        public Transform memberListContent;       // 成员列表容器（Vertical ScrollView）
        public GameObject memberRowPrefab;        // 成员行预制体
        
        [Header("底部按钮")]
        public Button backButton;                 // 返回
        
        [Header("成员详情弹窗")]
        public GameObject memberDetailPopup;
        public Image detailAvatarImage;           // 成员头像
        public TMP_Text detailNameText;
        public TMP_Text detailLevelText;
        public TMP_Text detailPowerText;
        public TMP_Text detailRoleText;
        public TMP_Text detailContributionText;
        public TMP_Text detailLastLoginText;
        public Button closeMemberDetailButton;
        
        [Header("管理弹窗（盟主专属）")]
        public GameObject managePopup;
        public Button kickMemberButton;           // 踢出成员
        public Button promoteMemberButton;        // 晋升成员
        public Button demoteMemberButton;         // 降职成员
        public Button transferLeaderButton;       // 转让盟主
        public Button dissolveGuildButton;        // 解散公会
        public Button closeManageButton;
        
        private List<GameObject> spawnedMemberRows = new List<GameObject>();
        private List<GameObject> spawnedSelectItems = new List<GameObject>();
        private GuildMember selectedMember;
        
        // 🆕 新增UI参数
        public Button selectedMemberPanelButton;  // 选择成员Panel（可点击）
        public TMP_Text selectedMemberNameText;   // 显示选中的成员名称
        public TMP_Text selectedMemberRoleText;   // 显示选中的成员职位
        public GameObject selectMemberPopup;      // 选择成员小弹窗
        public Transform selectMemberListContent; // 成员列表容器
        public GameObject selectMemberItemPrefab; // 成员选项预制体
        public Button closeSelectMemberButton;    // 关闭选择弹窗
        
        private async void Start()
        {
            SetupButtons();
            
            // 检查是否已加入公会
            if (!GuildManager.Instance.HasJoinedGuild())
            {
                Debug.LogWarning("未加入公会，返回");
                SceneManager.LoadScene("公会界面_未加入");
                return;
            }
            
            await RefreshGuildInfo();
            await RefreshMemberList();
            
            UpdateButtonVisibility();
            
            // 隐藏弹窗
            if (memberDetailPopup != null) memberDetailPopup.SetActive(false);
            if (managePopup != null) managePopup.SetActive(false);
            if (editNoticePopup != null) editNoticePopup.SetActive(false);
            if (selectMemberPopup != null) selectMemberPopup.SetActive(false);
        }
        
        private void SetupButtons()
        {
            // 🆕 公告按钮（盟主点击可编辑，成员点击无效）
            if (noticeButton != null)
                noticeButton.onClick.AddListener(OnNoticeClicked);
            
            // 🆕 选择成员Panel按钮
            if (selectedMemberPanelButton != null)
                selectedMemberPanelButton.onClick.AddListener(ShowSelectMemberPopup);
            
            // 🆕 关闭选择成员弹窗
            if (closeSelectMemberButton != null)
                closeSelectMemberButton.onClick.AddListener(HideSelectMemberPopup);
            
            if (manageButton != null)
                manageButton.onClick.AddListener(ShowManagePopup);
            
            if (backButton != null)
                backButton.onClick.AddListener(OnBackClicked);
            
            // 🆕 编辑公告按钮
            if (confirmEditButton != null)
                confirmEditButton.onClick.AddListener(OnConfirmEditNotice);
            
            if (cancelEditButton != null)
                cancelEditButton.onClick.AddListener(HideEditNoticePopup);
            
            if (closeMemberDetailButton != null)
                closeMemberDetailButton.onClick.AddListener(HideMemberDetailPopup);
            
            if (closeManageButton != null)
                closeManageButton.onClick.AddListener(HideManagePopup);
            
            if (kickMemberButton != null)
                kickMemberButton.onClick.AddListener(OnKickMemberClicked);
            
            if (promoteMemberButton != null)
                promoteMemberButton.onClick.AddListener(OnPromoteMemberClicked);
            
            // 🆕 降职按钮
            if (demoteMemberButton != null)
                demoteMemberButton.onClick.AddListener(OnDemoteMemberClicked);
            
            if (transferLeaderButton != null)
                transferLeaderButton.onClick.AddListener(OnTransferLeaderClicked);
            
            if (dissolveGuildButton != null)
                dissolveGuildButton.onClick.AddListener(OnDissolveGuildClicked);
        }
        
        /// <summary>
        /// 刷新公会信息
        /// </summary>
        private async System.Threading.Tasks.Task RefreshGuildInfo()
        {
            await GuildManager.Instance.RefreshMyGuildInfo();
            
            var guild = GuildManager.Instance.GetMyGuild();
            if (guild == null) return;
            
            if (guildNameText != null)
                guildNameText.text = guild.guildName;
            
            if (guildIDText != null)
                guildIDText.text = $"编号：{guild.guildID}";
            
            if (guildLevelText != null)
                guildLevelText.text = $"Lv.{guild.level}";
            
            if (leaderWechatText != null)
                leaderWechatText.text = $"盟主微信：{guild.leaderWechat ?? guild.leaderPlayerName}";
            
            if (guildNoticeText != null)
            {
                guildNoticeText.text = guild.guildNotice;
                
                // 🔴 重要：如果NoticeButton未设置，检查GuildNoticeText是否有Button组件
                if (noticeButton == null)
                {
                    Debug.LogWarning("⚠️ NoticeButton未设置！请在GuildNoticeText上添加Button组件并拖给NoticeButton参数！");
                }
            }
            
            // 经验条
            int requiredExp = guild.level * 5000;  // TODO: 从GuildConfig读取
            
            if (guildExpText != null)
                guildExpText.text = $"{guild.exp}/{requiredExp}";
            
            if (guildExpSlider != null)
            {
                guildExpSlider.maxValue = requiredExp;
                guildExpSlider.value = guild.exp;
            }
            
            if (memberCountText != null)
                memberCountText.text = $"成员：{guild.memberCount}/{guild.memberLimit}";
            
            if (totalPowerText != null)
                totalPowerText.text = $"总战力：{FormatPower(guild.totalPower)}";
            
            if (rankingText != null)
                rankingText.text = $"排名：#{guild.ranking}";
        }
        
        /// <summary>
        /// 刷新成员列表
        /// </summary>
        private async System.Threading.Tasks.Task RefreshMemberList()
        {
            ClearMemberList();
            
            var guild = GuildManager.Instance.GetMyGuild();
            if (guild == null) return;
            
            var members = await GuildManager.Instance.GetGuildMembers(guild.guildID);
            
            foreach (var member in members)
            {
                CreateMemberRow(member);
            }
        }
        
        /// <summary>
        /// 创建成员行
        /// </summary>
        private void CreateMemberRow(GuildMember member)
        {
            if (memberRowPrefab == null || memberListContent == null) return;
            
            GameObject row = Instantiate(memberRowPrefab, memberListContent);
            spawnedMemberRows.Add(row);
            
            // 获取UI组件
            var avatarImage = row.transform.Find("AvatarImage")?.GetComponent<Image>();
            var roleIcon = row.transform.Find("RoleIcon")?.GetComponent<Image>();
            var nameText = row.transform.Find("NameText")?.GetComponent<TMP_Text>();
            var powerText = row.transform.Find("PowerText")?.GetComponent<TMP_Text>();
            var lastLoginText = row.transform.Find("LastLoginText")?.GetComponent<TMP_Text>();
            var contributionText = row.transform.Find("ContributionText")?.GetComponent<TMP_Text>();
            var detailButton = row.GetComponent<Button>();
            
            if (roleIcon != null)
            {
                roleIcon.color = GetRoleColor(member.role);
            }
            
            if (nameText != null)
            {
                string roleName = GetRoleName(member.role);
                nameText.text = $"{GetRoleIcon(member.role)} {member.playerName}";
            }
            
            // 🆕 实时加载玩家身价（如果是真实玩家）
            long actualPower = member.playerPower;
            if (member.playerID == (DigManager.Instance?.Player?.PlayerID ?? ""))
            {
                // 这是真实玩家，使用实时身价
                actualPower = DigManager.Instance?.Player?.NetWorth ?? member.playerPower;
            }
            
            if (powerText != null)
                powerText.text = $"身价：{FormatPower(actualPower)}";
            
            if (lastLoginText != null)
            {
                // 简化：真实玩家显示"在线"，模拟玩家显示时间
                if (member.playerID == (DigManager.Instance?.Player?.PlayerID ?? ""))
                {
                    lastLoginText.text = "● 在线";
                    lastLoginText.color = Color.green;
                }
                else
                {
                    lastLoginText.text = "刚刚在线";  
                    lastLoginText.color = Color.gray;
                }
            }
            
            if (contributionText != null)
                contributionText.text = $"贡献：{member.dailyContribution}/{member.contribution}";
            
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
            
            // 🆕 实时加载身价
            long actualPower = member.playerPower;
            if (member.playerID == (DigManager.Instance?.Player?.PlayerID ?? ""))
            {
                actualPower = DigManager.Instance?.Player?.NetWorth ?? member.playerPower;
            }
            
            if (detailNameText != null)
                detailNameText.text = member.playerName;
            
            if (detailPowerText != null)
                detailPowerText.text = $"身价：{FormatPower(actualPower)}";
            
            if (detailRoleText != null)
                detailRoleText.text = $"职位：{GetRoleName(member.role)}";
            
            if (detailContributionText != null)
                detailContributionText.text = $"总贡献：{member.contribution}\n今日贡献：{member.dailyContribution}";
            
            if (detailLastLoginText != null)
            {
                if (member.playerID == (DigManager.Instance?.Player?.PlayerID ?? ""))
                {
                    detailLastLoginText.text = "● 在线";
                    detailLastLoginText.color = Color.green;
                }
                else
                {
                    detailLastLoginText.text = "最后登录：刚刚";
                }
            }
            
            // 🆕 在成员详情弹窗中也可以显示管理按钮（如果是盟主查看成员）
            // 这样盟主可以直接在成员详情中管理，也可以点击"管理"按钮统一管理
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
        /// 显示管理弹窗（盟主专属）
        /// </summary>
        private void ShowManagePopup()
        {
            if (managePopup == null) return;
            
            managePopup.SetActive(true);
            
            // 🆕 初始化SelectedMemberPanel显示
            if (selectedMember != null)
            {
                if (selectedMemberNameText != null)
                    selectedMemberNameText.text = selectedMember.playerName;
                
                if (selectedMemberRoleText != null)
                    selectedMemberRoleText.text = $"职位：{GetRoleIcon(selectedMember.role)} {GetRoleName(selectedMember.role)}";
            }
            else
            {
                if (selectedMemberNameText != null)
                    selectedMemberNameText.text = "未选择成员";
                
                if (selectedMemberRoleText != null)
                    selectedMemberRoleText.text = "点击上方面板选择";
            }
            
            // 🆕 更新按钮状态
            UpdateManageButtonStates();
        }
        
        /// <summary>
        /// 隐藏管理弹窗
        /// </summary>
        private void HideManagePopup()
        {
            if (managePopup != null)
                managePopup.SetActive(false);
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
        }
        
        /// <summary>
        /// 晋升成员
        /// </summary>
        private async void OnPromoteMemberClicked()
        {
            if (selectedMember == null) return;
            
            // 晋升一级职位
            GuildRole newRole = (GuildRole)((int)selectedMember.role + 1);
            if ((int)newRole > 3) newRole = GuildRole.ViceLeader;  // 最高副盟主
            
            // 🆕 检查职位数量限制
            var guild = GuildManager.Instance.GetMyGuild();
            if (guild != null && !await CheckRoleLimitAsync(guild.guildID, newRole))
            {
                Debug.LogWarning($"晋升失败：{GetRoleName(newRole)}职位已达上限");
                return;
            }
            
            var result = await GuildManager.Instance.PromoteMember(selectedMember.playerID, newRole);
            
            if (result.success)
            {
                // 更新本地缓存
                selectedMember.role = newRole;
                
                await RefreshMemberList();
                await RefreshGuildInfo();
                
                // 更新管理弹窗显示
                if (selectedMemberRoleText != null)
                    selectedMemberRoleText.text = $"职位：{GetRoleIcon(newRole)} {GetRoleName(newRole)}";
                
                // 更新按钮状态
                UpdateManageButtonStates();
                
                Debug.Log($"晋升成功：{selectedMember.playerName} → {GetRoleName(newRole)}");
            }
        }
        
        /// <summary>
        /// 检查职位数量限制
        /// </summary>
        private async System.Threading.Tasks.Task<bool> CheckRoleLimitAsync(string guildID, GuildRole targetRole)
        {
            if (targetRole == GuildRole.Member || targetRole == GuildRole.Elite)
                return true;  // 成员和精英无限制
            
            var members = await GuildManager.Instance.GetGuildMembers(guildID);
            int currentCount = members.Where(m => m.role == targetRole).Count();
            
            // 🆕 职位数量限制
            switch (targetRole)
            {
                case GuildRole.ViceLeader:
                    return currentCount < 1;  // 副盟主永远只能1个
                case GuildRole.Officer:
                    // TODO: 根据公会等级，从GuildRoleConfig读取
                    return currentCount < 5;  // 临时：最多5个官员
                default:
                    return true;
            }
        }
        
        /// <summary>
        /// 降低职位
        /// </summary>
        private async void OnDemoteMemberClicked()
        {
            if (selectedMember == null) return;
            
            // 降一级职位
            GuildRole newRole = (GuildRole)((int)selectedMember.role - 1);
            if ((int)newRole < 0) newRole = GuildRole.Member;  // 最低成员
            
            var result = await GuildManager.Instance.PromoteMember(selectedMember.playerID, newRole);
            
            if (result.success)
            {
                // 更新本地缓存
                selectedMember.role = newRole;
                
                await RefreshMemberList();
                await RefreshGuildInfo();
                
                // 更新管理弹窗显示
                if (selectedMemberRoleText != null)
                    selectedMemberRoleText.text = $"职位：{GetRoleIcon(newRole)} {GetRoleName(newRole)}";
                
                // 更新按钮状态
                UpdateManageButtonStates();
                
                Debug.Log($"降职成功：{selectedMember.playerName} → {GetRoleName(newRole)}");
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
        }
        
        /// <summary>
        /// 解散公会
        /// </summary>
        private async void OnDissolveGuildClicked()
        {
            var result = await GuildManager.Instance.DissolveGuild();
            
            if (result.success)
            {
                SceneManager.LoadScene("公会界面_未加入");
            }
        }
        
        /// <summary>
        /// 点击公告（盟主可编辑）
        /// </summary>
        private void OnNoticeClicked()
        {
            // 检查是否是盟主
            if (GuildManager.Instance.IsLeader())
            {
                // 盟主：打开编辑弹窗
                ShowEditNoticePopup();
            }
            else
            {
                // 普通成员：只能查看
                Debug.Log("查看公告（普通成员无法编辑）");
            }
        }
        
        /// <summary>
        /// 显示编辑公告弹窗
        /// </summary>
        private void ShowEditNoticePopup()
        {
            var guild = GuildManager.Instance.GetMyGuild();
            if (guild == null) return;
            
            if (editNoticePopup != null)
            {
                editNoticePopup.SetActive(true);
                
                if (editNoticeInput != null)
                    editNoticeInput.text = guild.guildNotice;
            }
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
            string newNotice = editNoticeInput?.text ?? "";
            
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
                Debug.Log("公告更新成功！");
            }
            else
            {
                Debug.LogWarning($"更新失败: {result.message}");
            }
        }
        
        /// <summary>
        /// 返回
        /// </summary>
        private void OnBackClicked()
        {
            SceneManager.LoadScene("公会界面_已加入");
        }
        
        /// <summary>
        /// 清空成员列表
        /// </summary>
        private void ClearMemberList()
        {
            foreach (var row in spawnedMemberRows)
            {
                if (row != null)
                    Destroy(row);
            }
            spawnedMemberRows.Clear();
        }
        
        /// <summary>
        /// 更新按钮可见性
        /// </summary>
        private void UpdateButtonVisibility()
        {
            bool isLeader = GuildManager.Instance.IsLeader();
            
            if (manageButton != null)
                manageButton.gameObject.SetActive(isLeader);
        }
        
        private string GetRoleIcon(GuildRole role)
        {
            switch (role)
            {
                case GuildRole.Leader: return "👑";
                case GuildRole.ViceLeader: return "🔱";
                case GuildRole.Officer: return "⚔️";
                case GuildRole.Elite: return "⭐";
                default: return "👤";
            }
        }
        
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
        
        private Color GetRoleColor(GuildRole role)
        {
            switch (role)
            {
                case GuildRole.Leader: return new Color(1f, 0.84f, 0f);      // 金色
                case GuildRole.ViceLeader: return new Color(0.75f, 0f, 1f);  // 紫色
                case GuildRole.Officer: return new Color(0f, 0.5f, 1f);      // 蓝色
                case GuildRole.Elite: return new Color(0f, 1f, 0f);          // 绿色
                default: return Color.white;
            }
        }
        
        private string FormatPower(long power)
        {
            if (power >= 1000000)
                return $"{power / 1000000.0:F1}M";
            if (power >= 1000)
                return $"{power / 1000.0:F1}K";
            return power.ToString();
        }
        
        // ==================== 🆕 选择成员弹窗逻辑 ====================
        
        /// <summary>
        /// 显示选择成员弹窗
        /// </summary>
        private async void ShowSelectMemberPopup()
        {
            if (selectMemberPopup == null) return;
            
            selectMemberPopup.SetActive(true);
            
            // 清空之前的列表
            foreach (var item in spawnedSelectItems)
            {
                if (item != null) Destroy(item);
            }
            spawnedSelectItems.Clear();
            
            // 获取所有成员
            var guild = GuildManager.Instance.GetMyGuild();
            if (guild == null) return;
            
            var members = await GuildManager.Instance.GetGuildMembers(guild.guildID);
            
            // 创建选项
            foreach (var member in members)
            {
                CreateSelectMemberItem(member);
            }
        }
        
        /// <summary>
        /// 隐藏选择成员弹窗
        /// </summary>
        private void HideSelectMemberPopup()
        {
            if (selectMemberPopup != null)
                selectMemberPopup.SetActive(false);
        }
        
        /// <summary>
        /// 创建选择成员选项
        /// </summary>
        private void CreateSelectMemberItem(GuildMember member)
        {
            if (selectMemberItemPrefab == null || selectMemberListContent == null) return;
            
            GameObject item = Instantiate(selectMemberItemPrefab, selectMemberListContent);
            spawnedSelectItems.Add(item);
            
            var nameText = item.transform.Find("NameText")?.GetComponent<TMP_Text>();
            var roleText = item.transform.Find("RoleText")?.GetComponent<TMP_Text>();
            var button = item.GetComponent<Button>();
            
            if (nameText != null)
                nameText.text = $"{GetRoleIcon(member.role)} {member.playerName}";
            
            if (roleText != null)
                roleText.text = GetRoleName(member.role);
            
            if (button != null)
            {
                button.onClick.AddListener(() => OnMemberSelected(member));
            }
        }
        
        /// <summary>
        /// 选中某个成员
        /// </summary>
        private void OnMemberSelected(GuildMember member)
        {
            selectedMember = member;
            
            // 更新SelectedMemberPanel显示
            if (selectedMemberNameText != null)
                selectedMemberNameText.text = member.playerName;
            
            if (selectedMemberRoleText != null)
                selectedMemberRoleText.text = $"职位：{GetRoleIcon(member.role)} {GetRoleName(member.role)}";
            
            // 关闭选择弹窗
            HideSelectMemberPopup();
            
            // 更新管理弹窗的按钮状态
            UpdateManageButtonStates();
        }
        
        /// <summary>
        /// 更新管理按钮状态
        /// </summary>
        private void UpdateManageButtonStates()
        {
            if (selectedMember == null)
            {
                // 未选中成员，所有按钮禁用
                if (kickMemberButton != null) kickMemberButton.interactable = false;
                if (promoteMemberButton != null) promoteMemberButton.interactable = false;
                if (demoteMemberButton != null) demoteMemberButton.interactable = false;
                if (transferLeaderButton != null) transferLeaderButton.interactable = false;
                return;
            }
            
            bool isSelf = selectedMember.playerID == (DigManager.Instance?.Player?.PlayerID ?? "");
            bool isMemberLeader = selectedMember.role == GuildRole.Leader;
            
            // 踢人：不能踢自己和盟主
            if (kickMemberButton != null)
                kickMemberButton.interactable = !isSelf && !isMemberLeader;
            
            // 晋升：不能晋升自己和盟主，且职位<副盟主
            if (promoteMemberButton != null)
                promoteMemberButton.interactable = !isSelf && !isMemberLeader && selectedMember.role < GuildRole.ViceLeader;
            
            // 🆕 降职：不能降自己和盟主，且职位>成员
            if (demoteMemberButton != null)
                demoteMemberButton.interactable = !isSelf && !isMemberLeader && selectedMember.role > GuildRole.Member;
            
            // 转让盟主：不能转给自己
            if (transferLeaderButton != null)
                transferLeaderButton.interactable = !isSelf;
        }
    }
}

