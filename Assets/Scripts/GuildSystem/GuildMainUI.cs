using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

namespace GuildSystem
{
    /// <summary>
    /// 公会界面_已加入 - 主Scene
    /// 显示2个功能入口按钮
    /// </summary>
    public class GuildMainUI : MonoBehaviour
    {
        [Header("公会基本信息")]
        public TMP_Text guildNameText;            // 公会名称
        public TMP_Text guildLevelText;           // 公会等级
        public TMP_Text memberCountText;          // 成员数量
        public TMP_Text myRoleText;               // 我的职位
        
        [Header("公会经验")]
        public Slider guildExpSlider;             // 公会经验条
        public TMP_Text guildExpText;             // 经验文本（当前经验/目标经验）
        
        [Header("功能入口按钮")]
        public Button hallButton;                 // 大厅按钮 → 跳转到公会大厅Scene
        public Button constructionButton;         // 建设按钮 → 跳转到公会建设Scene
        public Button shopButton;                 // 商店按钮 → 打开商店弹窗
        public Button mineButton;                 // 藏山挖宝按钮 → 跳转到公会矿山Scene
        public Button honorHallButton;            // 荣誉室按钮 → 跳转到荣誉室Scene
        public Button rankingButton;              // 排名按钮 → 打开世界排行榜弹窗
        public Button bargainMerchantButton;      // 砍价商人按钮 → 打开砍价商人弹窗
        
        [Header("矿山体力显示")]
        public TMP_Text mineStaminaText;          // 🆕 矿山体力显示："体力: 25/30"
        public TMP_Text mineStaminaCountdownText; // 🆕 下次刷新倒计时："下次刷新: 45分钟"
        
        [Header("底部按钮")]
        public Button leaveGuildButton;           // 退出公会
        public Button backButton;                 // 返回主界面
        
        
        [Header("商店弹窗")]
        public GameObject shopPopup;              // 商店弹窗（挂GuildShopUI脚本）
        
        [Header("矿山信息弹窗")]
        public GameObject mineInfoPopup;          // 🆕 矿山信息弹窗（挂MineInfoPopout脚本）
        
        [Header("世界排行榜弹窗")]
        public GameObject rankingPopup;           // 🆕 世界排行榜弹窗（挂GuildRankingPopout脚本）
        
        [Header("砍价商人弹窗")]
        public GameObject bargainMerchantPopup;   // 🆕 砍价商人弹窗（可以是场景对象或Prefab）
        
        private void Start()
        {
            StartCoroutine(InitializeAsync());
        }
        
        /// <summary>
        /// 异步初始化
        /// </summary>
        private System.Collections.IEnumerator InitializeAsync()
        {
            SetupButtons();
            
            // 检查是否已加入公会
            if (!GuildManager.Instance.HasJoinedGuild())
            {
                Debug.LogWarning("未加入公会，返回公会列表");
                SceneManager.LoadScene("公会界面_未加入");
                yield break;
            }
            
            // 🆕 等待 GuildConfigManager 初始化
            float waitTime = 0f;
            while (GuildConfigManager.Instance == null || !GuildConfigManager.Instance.IsLoaded())
            {
                yield return null;
                waitTime += Time.deltaTime;
                
                if (waitTime > 5f)
                {
                    Debug.LogError("[GuildMainUI] ❌ 等待 GuildConfigManager 超时！");
                    Debug.LogError("[GuildMainUI] 请在场景中创建一个空GameObject，命名为 GuildConfigManager，并挂载 GuildConfigManager.cs 脚本！");
                    yield break;
                }
            }
            
            Debug.Log("[GuildMainUI] ✅ GuildConfigManager 已加载完成");
            
            // 刷新公会信息（使用 Task 转 Coroutine）
            var task = RefreshGuildInfo();
            while (!task.IsCompleted)
            {
                yield return null;
            }
            
            // 隐藏所有弹窗
            if (shopPopup != null) shopPopup.SetActive(false);
            if (mineInfoPopup != null) mineInfoPopup.SetActive(false);
            if (bargainMerchantPopup != null) bargainMerchantPopup.SetActive(false);
            
            UpdateButtonVisibility();
            
            // 🆕 监听公会数据变化事件，实时刷新经验条
            GuildManager.Instance.OnGuildInfoUpdated += OnGuildDataChanged;
            
            // 🆕 启动矿山体力刷新定时器（每1秒刷新一次UI，确保倒计时实时更新）
            InvokeRepeating(nameof(UpdateMineStaminaUI), 0f, 1f);
        }
        
        private void OnDestroy()
        {
            // 取消事件监听
            if (GuildManager.Instance != null)
            {
                GuildManager.Instance.OnGuildInfoUpdated -= OnGuildDataChanged;
            }
            
            // 取消定时器
            CancelInvoke(nameof(UpdateMineStaminaUI));
        }
        
        /// <summary>
        /// 公会数据变化回调
        /// </summary>
        private async void OnGuildDataChanged()
        {
            await RefreshGuildInfo();
        }
        
        private void SetupButtons()
        {
            // 功能入口
            if (hallButton != null)
                hallButton.onClick.AddListener(OnHallClicked);
            
            if (constructionButton != null)
                constructionButton.onClick.AddListener(OnConstructionClicked);
            
            if (shopButton != null)
                shopButton.onClick.AddListener(OnShopClicked);
            
            if (mineButton != null)
                mineButton.onClick.AddListener(OnMineClicked);
            
            if (honorHallButton != null)
                honorHallButton.onClick.AddListener(OnHonorHallClicked);
            
            if (rankingButton != null)
                rankingButton.onClick.AddListener(OnRankingClicked);
            
            if (bargainMerchantButton != null)
                bargainMerchantButton.onClick.AddListener(OnBargainMerchantClicked);
            
            // 底部按钮
            if (leaveGuildButton != null)
                leaveGuildButton.onClick.AddListener(OnLeaveGuildClicked);
            
            if (backButton != null)
                backButton.onClick.AddListener(OnBackClicked);
        }
        
        /// <summary>
        /// 刷新公会信息
        /// </summary>
        private async System.Threading.Tasks.Task RefreshGuildInfo()
        {
            await GuildManager.Instance.RefreshMyGuildInfo();
            
            var guild = GuildManager.Instance.GetMyGuild();
            var member = GuildManager.Instance.GetMyMemberInfo();
            
            if (guild == null || member == null) return;
            
            if (guildNameText != null)
                guildNameText.text = guild.guildName;
            
            if (guildLevelText != null)
                guildLevelText.text = $"Lv.{guild.level}";
            
            if (memberCountText != null)
                memberCountText.text = $"{guild.memberCount}/{guild.memberLimit}人";
            
            if (myRoleText != null)
                myRoleText.text = $"我的职位：{GetRoleName(member.role)}";
            
            // 🆕 刷新公会经验条
            RefreshGuildExpBar(guild);
        }
        
        /// <summary>
        /// 刷新公会经验条（与GuildHallSceneUI完全一致）
        /// </summary>
        private void RefreshGuildExpBar(GuildInfo guild)
        {
            Debug.Log($"[GuildMainUI] 开始刷新经验条...");
            Debug.Log($"[GuildMainUI] guild = {(guild != null ? "存在" : "null")}");
            Debug.Log($"[GuildMainUI] guildExpSlider = {(guildExpSlider != null ? "已拖入" : "未拖入！")}");
            Debug.Log($"[GuildMainUI] guildExpText = {(guildExpText != null ? "已拖入" : "未拖入！")}");
            Debug.Log($"[GuildMainUI] GuildConfigManager.Instance = {(GuildConfigManager.Instance != null ? "已初始化" : "未初始化！")}");
            
            if (guild == null)
            {
                Debug.LogError("[GuildMainUI] guild 为 null，无法刷新经验条！");
                return;
            }
            
            if (GuildConfigManager.Instance == null)
            {
                Debug.LogError("[GuildMainUI] GuildConfigManager.Instance 为 null！请确保场景中有 GuildConfigManager 对象！");
                return;
            }
            
            if (guildExpSlider == null)
            {
                Debug.LogError("[GuildMainUI] guildExpSlider 未拖入！请在 Inspector 中拖入 Slider 组件！");
            }
            
            if (guildExpText == null)
            {
                Debug.LogError("[GuildMainUI] guildExpText 未拖入！请在 Inspector 中拖入 TMP_Text 组件！");
            }
            
            // 🔴 获取下一级所需的总经验（与GuildHallSceneUI逻辑一致）
            int requiredExp = GuildConfigManager.Instance.GetNextLevelRequiredExp(guild.level);
            
            Debug.Log($"[GuildMainUI] 公会等级: {guild.level}");
            Debug.Log($"[GuildMainUI] 当前经验: {guild.exp}");
            Debug.Log($"[GuildMainUI] 下级经验: {requiredExp}");
            
            // 🔴 直接显示当前总经验/下一级总经验（与GuildHallSceneUI逻辑一致）
            if (guildExpText != null)
            {
                string newText = $"{guild.exp}/{requiredExp}";
                guildExpText.text = newText;
                Debug.Log($"[GuildMainUI] ✅ 设置经验文本: {newText}");
            }
            
            if (guildExpSlider != null)
            {
                guildExpSlider.maxValue = requiredExp;
                guildExpSlider.value = guild.exp;
                Debug.Log($"[GuildMainUI] ✅ 设置经验条: value={guild.exp}, max={requiredExp}");
            }
            
            Debug.Log($"[GuildMainUI] ========== 经验条刷新完成 ==========");
        }
        
        /// <summary>
        /// 点击大厅 → 跳转到公会大厅Scene
        /// </summary>
        private void OnHallClicked()
        {
            SceneManager.LoadScene("公会大厅界面");
        }
        
        /// <summary>
        /// 点击建设 → 跳转到公会建设Scene
        /// </summary>
        private void OnConstructionClicked()
        {
            SceneManager.LoadScene("公会建设界面");
        }
        
        /// <summary>
        /// 点击商店 → 显示商店弹窗
        /// </summary>
        private void OnShopClicked()
        {
            if (shopPopup != null)
            {
                shopPopup.SetActive(true);
            }
        }
        
        /// <summary>
        /// 点击荣誉室 → 跳转到荣誉室Scene
        /// </summary>
        private void OnHonorHallClicked()
        {
            SceneManager.LoadScene("荣誉室界面");
        }
        
        /// <summary>
        /// 打开世界排行榜
        /// </summary>
        private void OnRankingClicked()
        {
            if (rankingPopup != null)
            {
                var popoutScript = rankingPopup.GetComponent<GuildRankingPopout>();
                if (popoutScript != null)
                {
                    popoutScript.Show();
                }
                else
                {
                    Debug.LogError("[GuildMainUI] RankingPopup上没有GuildRankingPopout组件！");
                }
            }
            else
            {
                Debug.LogError("[GuildMainUI] RankingPopup未设置！");
            }
        }
        
        /// <summary>
        /// 🆕 打开砍价商人弹窗
        /// </summary>
        private void OnBargainMerchantClicked()
        {
            if (bargainMerchantPopup == null)
            {
                Debug.LogError("[GuildMainUI] BargainMerchantPopup未设置！");
                return;
            }
            
            // 获取当前公会ID
            var guild = GuildManager.Instance.GetMyGuild();
            if (guild == null)
            {
                Debug.LogError("[GuildMainUI] 未加入公会，无法打开砍价商人");
                return;
            }
            
            // 🔴 获取或创建今日砍价活动（一天只创建一次）
            var bargainData = GuildManager.Instance.GetOrCreateDailyBargain(guild.guildID);
            
            if (bargainData == null)
            {
                Debug.LogError("[GuildMainUI] ❌ 无法获取砍价数据");
                return;
            }
            
            // 获取弹窗脚本
            var popupScript = bargainMerchantPopup.GetComponent<GuildBargainPopup>();
            if (popupScript == null)
            {
                Debug.LogError("[GuildMainUI] BargainMerchantPopup上没有GuildBargainPopup组件！");
                return;
            }
            
            // 显示弹窗
            popupScript.Show(bargainData);
            Debug.Log("[GuildMainUI] ✅ 砍价商人弹窗已显示");
        }
        
        /// <summary>
        /// 🆕 点击藏山挖宝 → 先打开矿山信息弹窗
        /// </summary>
        private async void OnMineClicked()
        {
            Debug.Log("[GuildMainUI] 打开藏山挖宝信息...");
            
            // 🆕 确保获取最新的公会矿山数据（每天刷新）
            var guild = GuildManager.Instance.GetMyGuild();
            if (guild != null)
            {
                try
                {
                    // 获取或刷新公会矿山数据
                    var mineInfo = await GuildManager.Instance.GetGuildMineInfo(guild.guildID);
                    
                    if (mineInfo != null)
                    {
                        var refreshDate = DateTimeOffset.FromUnixTimeSeconds(mineInfo.refreshTime).LocalDateTime;
                        Debug.Log($"[GuildMainUI] ✅ 矿山数据已加载: 层数={mineInfo.totalLayers}, 下次刷新时间={refreshDate}");
                        
                        // 检查是否需要每日刷新
                        if (mineInfo.NeedsRefresh())
                        {
                            Debug.Log($"[GuildMainUI] 🔄 矿山需要每日刷新，正在刷新...");
                            mineInfo = await GuildManager.Instance.RefreshGuildMine(guild.guildID);
                            Debug.Log($"[GuildMainUI] ✅ 矿山刷新完成！");
                        }
                    }
                    
                    // 🆕 打开矿山信息弹窗（而不是直接进入挖掘界面）
                    if (mineInfoPopup != null)
                    {
                        mineInfoPopup.SetActive(true);
                        
                        // 刷新弹窗UI
                        var popoutUI = mineInfoPopup.GetComponent<MineInfoPopout>();
                        if (popoutUI != null)
                        {
                            popoutUI.RefreshUI();
                        }
                    }
                    else
                    {
                        Debug.LogWarning("[GuildMainUI] ⚠️ 矿山信息弹窗未设置，直接进入挖掘界面");
                        SceneManager.LoadScene("藏山挖宝界面");
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[GuildMainUI] ❌ 加载矿山数据失败: {e.Message}");
                }
            }
            else
            {
                Debug.LogError("[GuildMainUI] 未加入公会，无法进入藏山挖宝");
            }
        }
        
        /// <summary>
        /// 退出公会
        /// </summary>
        private async void OnLeaveGuildClicked()
        {
            var result = await GuildManager.Instance.LeaveGuild();
            
            if (result.success)
            {
                // 🆕 立即跳转回公会列表
                SceneManager.LoadScene("公会界面_未加入");
            }
            else
            {
                Debug.LogWarning($"退出失败: {result.message}");
            }
        }
        
        /// <summary>
        /// 返回主界面
        /// </summary>
        private void OnBackClicked()
        {
            SceneManager.LoadScene("主界面");
        }
        
        /// <summary>
        /// 更新按钮可见性
        /// </summary>
        private void UpdateButtonVisibility()
        {
            // 根据权限显示/隐藏按钮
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
        
        /// <summary>
        /// 🆕 更新矿山体力UI（每10秒调用一次）
        /// </summary>
        private void UpdateMineStaminaUI()
        {
            var player = DigManager.Instance?.Player;
            if (player == null) return;
            
            // 刷新矿山体力（每小时+5）
            player.RefreshMineStamina();
            
            // 更新体力显示
            if (mineStaminaText != null)
            {
                mineStaminaText.text = $"体力: {player.MineStamina}/{player.MaxMineStamina}";
            }
            
            // 更新倒计时显示
            if (mineStaminaCountdownText != null)
            {
                int countdown = player.GetMineStaminaRefreshCountdown();
                
                if (player.MineStamina >= player.MaxMineStamina)
                {
                    mineStaminaCountdownText.text = "体力已满";
                }
                else
                {
                    int minutes = countdown / 60;
                    mineStaminaCountdownText.text = $"下次刷新: {minutes}分钟";
                }
            }
        }
    }
}

