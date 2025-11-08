using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

namespace GuildSystem
{
    /// <summary>
    /// 公会建设/任务界面
    /// 捐献和任务都在这里完成
    /// </summary>
    public class GuildConstructionUI : MonoBehaviour
    {
        [Header("任务列表")]
        public Transform taskListContent;         // 任务列表容器（ScrollView的Content）
        public GameObject taskItemPrefab;         // 任务项预制体（TaskRowPrefab）
        
        [Header("奖励图标Prefab")]
        public GameObject salaryIconPrefab;       // 奖励图标Prefab（从官爵界面复用）
        
        [Header("活跃度显示")]
        public TMP_Text todayActivityText;        // 今日活跃度 XX/200
        public Slider activitySlider;             // 活跃度进度条
        public Button node150Button;              // 150活跃奖励节点
        public Button node250Button;              // 250活跃奖励节点
        public Button node500Button;              // 500活跃奖励节点
        public Button node750Button;              // 750活跃奖励节点
        public Button node1000Button;             // 1000活跃奖励节点
        public Image node150Image;                // 节点图标（用于变色）
        public Image node250Image;
        public Image node500Image;
        public Image node750Image;
        public Image node1000Image;
        
        
        
        [Header("按钮")]
        public Button backButton;                 // 返回按钮
        
        
        private List<GuildConstructionTask> donationTasks;
        private List<GuildConstructionTask> dailyTasks;
        private List<GuildActivityReward> activityRewards;
        private GuildConstructionTask selectedTask;
        private int todayActivity = 0;  // 今日活跃度
        private List<int> claimedNodeRewards = new List<int>();  // 已领取的节点ID
        
        private async void Start()
        {
            SetupButtons();
            LoadConstructionConfig();
            await RefreshUI();
        }
        
        private void SetupButtons()
        {
            if (backButton != null)
                backButton.onClick.AddListener(OnBackClicked);
            
            // 🆕 活跃度奖励节点按钮（5个节点）
            if (node150Button != null)
                node150Button.onClick.AddListener(() => OnClaimNodeReward(150, 1));
            
            if (node250Button != null)
                node250Button.onClick.AddListener(() => OnClaimNodeReward(250, 2));
            
            if (node500Button != null)
                node500Button.onClick.AddListener(() => OnClaimNodeReward(500, 3));
            
            if (node750Button != null)
                node750Button.onClick.AddListener(() => OnClaimNodeReward(750, 4));
            
            if (node1000Button != null)
                node1000Button.onClick.AddListener(() => OnClaimNodeReward(1000, 5));
        }
        
        /// <summary>
        /// 加载建设配置（从CSV）
        /// </summary>
        private void LoadConstructionConfig()
        {
            // 🆕 临时hardcode任务（应从CSV/ConfigManager加载）
            donationTasks = new List<GuildConstructionTask>();
            dailyTasks = new List<GuildConstructionTask>();
            
            // 🔴 手动创建前几个测试任务（包含"挖掘3个地块"）
            dailyTasks.Add(new GuildConstructionTask
            {
                ID = 1,
                TaskName = "挖掘3个地块",
                TaskType = "Task",
                CostType = "DigLandCount",
                CostAmount = 3,
                GuildExpGain = 200,
                ContributionGain = 100,
                ActivityGain = 10
            });
            
            dailyTasks.Add(new GuildConstructionTask
            {
                ID = 2,
                TaskName = "挖掘50个地块",
                TaskType = "Task",
                CostType = "DigLandCount",
                CostAmount = 50,
                GuildExpGain = 200,
                ContributionGain = 100,
                ActivityGain = 10
            });
            
            dailyTasks.Add(new GuildConstructionTask
            {
                ID = 3,
                TaskName = "挖出50个宝物",
                TaskType = "Task",
                CostType = "TreasureCount",
                CostAmount = 50,
                GuildExpGain = 200,
                ContributionGain = 100,
                ActivityGain = 10
            });
            
            dailyTasks.Add(new GuildConstructionTask
            {
                ID = 4,
                TaskName = "观看广告1次",
                TaskType = "Task",
                CostType = "WatchAd",
                CostAmount = 1,
                GuildExpGain = 0,
                ContributionGain = 100,
                ActivityGain = 10
            });
            
            // 🆕 再生成一些任务填充列表
            for (int i = 5; i <= 20; i++)
            {
                dailyTasks.Add(new GuildConstructionTask
                {
                    ID = i,
                    TaskName = $"挖掘{i * 100}个地块",
                    TaskType = "Task",
                    CostType = "DigLandCount",
                    CostAmount = i * 100,
                    GuildExpGain = 200,
                    ContributionGain = 100,
                    ActivityGain = 10
                });
            }
            
        }
        
        /// <summary>
        /// 刷新UI
        /// </summary>
        private System.Threading.Tasks.Task RefreshUI()
        {
            // 🆕 从PlayerData加载今日活跃度
            if (DigManager.Instance?.Player != null)
            {
                // 先检查并重置每日数据（如果日期变化）
                DigManager.Instance.Player.CheckAndResetDailyData();
                
                // 从PlayerData读取活跃度
                todayActivity = DigManager.Instance.Player.TodayGuildActivity;
            }
            
            // 更新活跃度显示
            if (todayActivityText != null)
                todayActivityText.text = $"今日活跃：{todayActivity}/1000";
            
            if (activitySlider != null)
            {
                activitySlider.maxValue = 1000;  // 最大1000活跃
                activitySlider.value = todayActivity;
            }
            
            // 刷新任务列表（包含所有任务：挖掘、广告、捐献等）
            RefreshTaskList();
            
            // 🆕 刷新活跃度奖励节点状态
            UpdateActivityNodes();
            
            return System.Threading.Tasks.Task.CompletedTask;
        }
        
        /// <summary>
        /// 更新活跃度节点状态
        /// </summary>
        private void UpdateActivityNodes()
        {
            UpdateNodeButton(node150Button, node150Image, 150, 1);
            UpdateNodeButton(node250Button, node250Image, 250, 2);
            UpdateNodeButton(node500Button, node500Image, 500, 3);
            UpdateNodeButton(node750Button, node750Image, 750, 4);
            UpdateNodeButton(node1000Button, node1000Image, 1000, 5);
        }
        
        /// <summary>
        /// 更新单个节点按钮状态
        /// </summary>
        private void UpdateNodeButton(Button button, Image image, int required, int rewardID)
        {
            if (button == null || image == null) return;
            
            bool canClaim = todayActivity >= required;
            bool hasClaimed = claimedNodeRewards.Contains(rewardID);
            
            // 设置按钮可用性
            button.interactable = canClaim && !hasClaimed;
            
            // 设置图标颜色
            if (hasClaimed)
            {
                image.color = Color.gray;  // ✅ 已领取
            }
            else if (canClaim)
            {
                image.color = new Color(1f, 0.84f, 0f);  // 🎁 可领取（金色）
            }
            else
            {
                image.color = new Color(0.5f, 0.5f, 0.5f);  // 🔒 未达成（灰色）
            }
        }
        
        /// <summary>
        /// 领取节点奖励
        /// </summary>
        private void OnClaimNodeReward(int requiredActivity, int rewardID)
        {
            if (todayActivity < requiredActivity)
            {
                Debug.LogWarning("活跃度不足！");
                return;
            }
            
            if (claimedNodeRewards.Contains(rewardID))
            {
                Debug.LogWarning("已经领取过了！");
                return;
            }
            
            // 🆕 根据rewardID发放奖励（5个节点）
            // TODO: 从GuildActivityReward.csv读取对应的奖励
            switch (rewardID)
            {
                case 1:  // 150活跃
                    DigManager.Instance.Player.Gold += 1000;
                    ItemSystem.ItemManager.Instance?.AddItem(13, 10);
                    Debug.Log("领取成功！获得1000金币+10个下品淬灵髓液");
                    break;
                case 2:  // 250活跃
                    ItemSystem.ItemManager.Instance?.AddItem(1, 15);
                    ItemSystem.ItemManager.Instance?.AddItem(15, 5);
                    Debug.Log("领取成功！获得15地契+5个中品淬灵髓液");
                    break;
                case 3:  // 500活跃
                    ItemSystem.ItemManager.Instance?.AddItem(20, 2);
                    ItemSystem.ItemManager.Instance?.AddItem(16, 5);
                    Debug.Log("领取成功！获得2个锄头图纸+5个上品淬灵髓液");
                    break;
                case 4:  // 750活跃
                    DigManager.Instance.Player.Gold += 20000;
                    ItemSystem.ItemManager.Instance?.AddItem(29, 10);
                    Debug.Log("领取成功！获得20000金币+10个碧海青鳞碎片");
                    break;
                case 5:  // 1000活跃
                    ItemSystem.ItemManager.Instance?.AddItem(20, 5);
                    ItemSystem.ItemManager.Instance?.AddItem(30, 3);
                    Debug.Log("领取成功！获得5个锄头图纸+3个极品碎片宝箱");
                    break;
            }
            
            DigManager.Instance?.SavePlayerData();
            
            // 标记为已领取
            claimedNodeRewards.Add(rewardID);
            
            // TODO: 保存到服务器
            
            // 刷新节点状态
            UpdateActivityNodes();
        }
        
        /// <summary>
        /// 创建任务项
        /// </summary>
        private void CreateTaskItem(GuildConstructionTask task)
        {
            GameObject item = Instantiate(taskItemPrefab, taskListContent);
            
            var taskNameText = item.transform.Find("TaskNameText")?.GetComponent<TMP_Text>();
            var rewardPanel = item.transform.Find("RewardPanel");
            var actionButton = item.transform.Find("ActionButton")?.GetComponent<Button>();
            
            // 设置任务名称
            if (taskNameText != null)
                taskNameText.text = task.TaskName;
            
            // 🆕 在RewardPanel中spawn SalaryIconPrefab（3个奖励图标）
            if (rewardPanel != null)
            {
                if (salaryIconPrefab == null)
                {
                    Debug.LogError("⚠️ SalaryIconPrefab未设置！请在GuildConstructionManager的Inspector中拖拽SalaryIconPrefab！");
                    return;
                }
                
                // 1. 公会经验
                if (task.GuildExpGain > 0)
                {
                    var icon = Instantiate(salaryIconPrefab, rewardPanel);
                    SetupRewardIcon(icon, "guild_exp", task.GuildExpGain);
                }
                
                // 2. 个人贡献
                if (task.ContributionGain > 0)
                {
                    var icon = Instantiate(salaryIconPrefab, rewardPanel);
                    SetupRewardIcon(icon, "guild_contribution", task.ContributionGain);
                }
                
                // 3. 活跃度
                if (task.ActivityGain > 0)
                {
                    var icon = Instantiate(salaryIconPrefab, rewardPanel);
                    SetupRewardIcon(icon, "guild_activity", task.ActivityGain);
                }
            }
            
            // 🆕 设置按钮状态
            if (actionButton != null)
            {
                // 🔴 从PlayerData获取任务进度
                bool isCompleted = CheckTaskCompleted(task);
                bool isClaimed = CheckTaskClaimed(task);
                
                var buttonText = actionButton.GetComponentInChildren<TMP_Text>();
                if (buttonText != null)
                {
                    if (isClaimed)
                    {
                        buttonText.text = "已完成";
                        actionButton.interactable = false;
                        actionButton.GetComponent<Image>().color = Color.gray;
                    }
                    else if (isCompleted)
                    {
                        buttonText.text = "领取";
                        actionButton.interactable = true;
                        actionButton.GetComponent<Image>().color = Color.green;
                    }
                    else
                    {
                        buttonText.text = "未完成";
                        actionButton.interactable = false;
                        actionButton.GetComponent<Image>().color = new Color(0.7f, 0.7f, 0.7f);
                    }
                }
                
                actionButton.onClick.AddListener(() => OnClaimTaskReward(task));
            }
        }
        
        /// <summary>
        /// 设置奖励Icon
        /// </summary>
        private void SetupRewardIcon(GameObject iconObj, string iconKey, int amount)
        {
            if (iconObj == null) return;
            
            // 🔴 强制设置宽度为100
            var rectTransform = iconObj.GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                rectTransform.sizeDelta = new Vector2(100, rectTransform.sizeDelta.y);
            }
            
            // 🆕 根据iconKey设置背景颜色
            var bgImage = iconObj.GetComponent<Image>();
            if (bgImage != null)
            {
                // 公会专属奖励（经验、贡献、活跃度）使用史诗紫色
                if (iconKey == "guild_exp" || iconKey == "guild_contribution" || iconKey == "guild_activity")
                {
                    // 史诗紫色：与RarityConfig中的史诗色一致
                    bgImage.color = new Color(0.83137256f, 0.5019608f, 0.84313726f, 1f);
                }
                // 金币使用金色
                else if (iconKey.Contains("gold") || iconKey.Contains("Gold"))
                {
                    bgImage.color = new Color(1f, 0.84f, 0f, 1f); // 金色
                }
                // 其他物品从RarityConfig获取颜色（TODO: 需要知道物品ID和稀有度）
                else
                {
                    // 默认使用白色，后续可以根据物品ID从ItemManager获取稀有度
                    bgImage.color = Color.white;
                }
            }
            
            // 🔴 找到Amount并设置数量
            var amountText = iconObj.transform.Find("Amount")?.GetComponent<TMP_Text>();
            if (amountText != null)
            {
                amountText.text = amount.ToString();
            }
            
            // 🔴 找到Icon并加载图标
            var iconImage = iconObj.transform.Find("Icon")?.GetComponent<Image>();
            if (iconImage != null)
            {
                UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(iconKey).Completed += (handle) =>
                {
                    if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                    {
                        iconImage.sprite = handle.Result;
                    }
                };
            }
        }
        
        /// <summary>
        /// 领取任务奖励
        /// </summary>
        private async void OnClaimTaskReward(GuildConstructionTask task)
        {
            // 🆕 发放奖励
            var myMember = GuildManager.Instance.GetMyMemberInfo();
            if (myMember != null)
            {
                // 增加个人贡献
                myMember.contribution += task.ContributionGain;
                myMember.dailyContribution += task.ContributionGain;
                
                // 增加活跃度（保存到PlayerData）
                todayActivity += task.ActivityGain;
                DigManager.Instance.Player.AddTodayGuildActivity(task.ActivityGain);
                
                // 增加公会经验（通过GuildManager增加到公会数据）
                var myGuild = GuildManager.Instance.GetMyGuild();
                if (myGuild != null && task.GuildExpGain > 0)
                {
                    myGuild.exp += task.GuildExpGain;
                    Debug.Log($"[GuildConstructionUI] 公会获得 {task.GuildExpGain} 经验，当前经验: {myGuild.exp}");
                }
                
                Debug.Log($"[GuildConstructionUI] ✅ 领取成功！贡献+{task.ContributionGain} (总:{myMember.contribution}), 活跃+{task.ActivityGain} (今日:{todayActivity}), 公会经验+{task.GuildExpGain}");
                
                // 🆕 标记任务为已领取
                MarkTaskClaimed(task);
                
                // 🆕 立即保存所有数据
                // 1. 保存PlayerData（包含今日活跃度）
                if (DigManager.Instance != null)
                {
                    DigManager.Instance.SavePlayerData();
                    Debug.Log("[GuildConstructionUI] PlayerData已保存");
                }
                
                // 2. 保存公会数据（包含成员贡献和公会经验）
                await GuildManager.Instance.SaveGuildMemberData(myMember);
                if (myGuild != null)
                {
                    await GuildManager.Instance.SaveGuildData(myGuild);
                }
                Debug.Log("[GuildConstructionUI] 公会数据已保存");
                
                // 3. 刷新本界面UI
                await RefreshUI();
                
                // 4. 通知所有公会界面刷新
                GuildManager.Instance.NotifyGuildDataChanged();
                Debug.Log("[GuildConstructionUI] 已通知所有界面刷新");
            }
        }
        
        /// <summary>
        /// 刷新任务列表（显示所有任务）
        /// </summary>
        private void RefreshTaskList()
        {
            if (taskListContent == null || taskItemPrefab == null) return;
            
            // 清空列表
            foreach (Transform child in taskListContent)
            {
                Destroy(child.gameObject);
            }
            
            // 🆕 显示所有100个任务
            foreach (var task in dailyTasks)
            {
                CreateTaskItem(task);
            }
            
        }
        
        
        /// <summary>
        /// 获取消耗类型名称
        /// </summary>
        private string GetCostTypeName(string costType)
        {
            switch (costType)
            {
                case "Gold": return "金币";
                case "LandDeed": return "地契";
                case "Ingot": return "元宝";
                case "DigCount": return "次挖掘";
                case "LevelClear": return"个副本";
                default: return "";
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
        /// 检查任务是否完成
        /// </summary>
        private bool CheckTaskCompleted(GuildConstructionTask task)
        {
            // 🔴 根据CostType检查玩家当前进度
            switch (task.CostType)
            {
                case "DigLandCount":
                    // 挖掘地块次数（使用自加入公会后的增量值）
                    if (DigManager.Instance?.Player != null)
                    {
                        DigManager.Instance.Player.CheckAndResetDailyData();
                        int progressCount = DigManager.Instance.Player.GetGuildTaskProgress("DigLandCount");
                        Debug.Log($"[GuildConstructionUI] 挖掘地块任务进度: {progressCount}/{task.CostAmount}");
                        return progressCount >= task.CostAmount;
                    }
                    return false;
                
                case "TreasureCount":
                    // 挖出宝物次数（使用自加入公会后的增量值）
                    if (DigManager.Instance?.Player != null)
                    {
                        DigManager.Instance.Player.CheckAndResetDailyData();
                        int progressCount = DigManager.Instance.Player.GetGuildTaskProgress("TreasureCount");
                        Debug.Log($"[GuildConstructionUI] 挖出宝物任务进度: {progressCount}/{task.CostAmount}");
                        return progressCount >= task.CostAmount;
                    }
                    return false;
                
                case "WatchAd":
                    // 观看广告（TODO: 实现广告次数统计）
                    return false;
                
                case "LevelClear":
                    // 完成副本（使用冒险进度作为副本完成次数）
                    int levelProgress = DigManager.Instance?.Player?.AdventureProgress ?? 0;
                    return levelProgress >= task.CostAmount;
                
                case "ShowcaseTreasure":
                    // 上架宝物（计算Showcases中非null的宝物数量）
                    var showcases = DigManager.Instance?.Player?.Showcases;
                    int showcasedCount = showcases?.Count(t => t != null) ?? 0;
                    return showcasedCount >= task.CostAmount;
                
                case "RankUpCount":
                    // 升级官爵
                    int currentRank = DigManager.Instance?.Player?.CurrentRankID ?? 0;
                    return currentRank >= task.CostAmount;
                
                case "BuyLandCount":
                    // 购买地块（TODO: 需要统计购买次数）
                    return false;
                
                case "SynthesisCount":
                    // 合成碎片（TODO: 需要统计合成次数）
                    return false;
                
                case "EnhanceCount":
                    // 淬炼宝物（TODO: 需要统计淬炼次数）
                    return false;
                
                case "Donate":
                    // 捐献（TODO: 需要统计捐献次数）
                    return false;
                
                case "DailyLogin":
                    // 每日签到（TODO: 需要实现签到系统）
                    return false;
                
                default:
                    return false;
            }
        }
        
        /// <summary>
        /// 检查任务是否已领取
        /// </summary>
        private bool CheckTaskClaimed(GuildConstructionTask task)
        {
            // 🔴 从PlayerPrefs读取今日已领取的任务列表（包含公会ID）
            string today = System.DateTime.Now.ToString("yyyy-MM-dd");
            string playerID = DigManager.Instance?.Player?.PlayerID ?? "unknown";
            string guildID = GuildManager.Instance.GetMyGuild()?.guildID ?? "none";
            string key = $"GuildTaskClaimed_{playerID}_{guildID}_{today}";
            string claimedJson = PlayerPrefs.GetString(key, "[]");
            
            // 简单解析
            return claimedJson.Contains($"{task.ID}");
        }
        
        /// <summary>
        /// 标记任务已领取
        /// </summary>
        private void MarkTaskClaimed(GuildConstructionTask task)
        {
            string today = System.DateTime.Now.ToString("yyyy-MM-dd");
            string playerID = DigManager.Instance?.Player?.PlayerID ?? "unknown";
            string guildID = GuildManager.Instance.GetMyGuild()?.guildID ?? "none";
            string key = $"GuildTaskClaimed_{playerID}_{guildID}_{today}";
            string claimedJson = PlayerPrefs.GetString(key, "[]");
            
            // 添加任务ID
            if (!claimedJson.Contains($"{task.ID}"))
            {
                claimedJson = claimedJson.Replace("]", $",{task.ID}]").Replace("[,", "[");
                PlayerPrefs.SetString(key, claimedJson);
                PlayerPrefs.Save();
            }
        }
        
    }
}

