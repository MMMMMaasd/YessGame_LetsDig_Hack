using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AddressableAssets;
using UnityEngine.SceneManagement;
using TMPro;

namespace GuildSystem
{
    /// <summary>
    /// 荣誉室场景UI - 独立Scene，荣誉图标随机交错分布
    /// </summary>
    public class GuildHonorSceneUI : MonoBehaviour
    {
        [Header("场景UI引用")]
        [SerializeField] private TMP_Text guildNameText;             // 公会名称
        [SerializeField] private TMP_Text guildHonorPointsText;      // 荣誉点数
        [SerializeField] private TMP_Text guildHonorRankText;        // 世界排名
        [SerializeField] private Button backButton;                  // 返回按钮
        [SerializeField] private Button rankingButton;               // 排行榜按钮
        
        [Header("荣誉展示区")]
        [SerializeField] private ScrollRect scrollView;              // 滚动视图
        [SerializeField] private RectTransform contentArea;          // 内容区域（荣誉图标的父物体）
        [SerializeField] private GameObject honorIconPrefab;         // 荣誉图标预制体
        
        [Header("详情弹窗")]
        [SerializeField] private GameObject detailPopout;            // 详情弹窗
        [SerializeField] private HonorDetailPopout detailPopoutScript; // 详情弹窗脚本
        
        [Header("排行榜Panel")]
        [SerializeField] private GameObject rankingPanel;            // 排行榜面板
        [SerializeField] private Transform rankingListContent;       // 排行榜列表容器
        [SerializeField] private GameObject rankingItemPrefab;       // 排行榜项预制体
        [SerializeField] private Button closeRankingButton;          // 关闭排行榜按钮
        
        [Header("布局配置")]
        [SerializeField] private Vector2 contentSize = new Vector2(6000f, 6000f); // 内容区域大小（超大区域，图标非常分散）
        [SerializeField] private float iconWidth = 300f;             // 荣誉图标宽度 (与HonorIconPrefab的Width一致)
        [SerializeField] private float iconHeight = 400f;            // 荣誉图标高度 (与HonorIconPrefab的Height一致)
        [SerializeField] private float minDistance = 2000f;          // 图标之间的最小距离 (非常大的间隔，图标很分散)
        
        // 固定随机种子，确保布局永远一致
        // 更改种子以重新生成布局（使用超大间距参数）
        private const int LAYOUT_SEED = 77777;
        
        private List<GameObject> spawnedIcons = new List<GameObject>();
        
        private void Start()
        {
            SetupButtons();
            SetupContentArea();
            
            // 触发GuildHonorManager创建并初始化（同步完成）
            var manager = GuildHonorManager.Instance;
            
            // 配置已在Awake中同步加载完成，直接使用
            var configs = manager.GetAllHonorConfigs();
            if (configs == null || configs.Count == 0)
            {
                Debug.LogError("[GuildHonorSceneUI] ❌ 荣誉配置为空！请检查 GuildHonor.json 是否存在于 StreamingAssets/Config/ 中");
                return;
            }
            
            Debug.Log($"[GuildHonorSceneUI] ✅ 荣誉配置已加载，数量: {configs.Count}");
            
            // 生成荣誉图标
            GenerateHonorIcons();
            RefreshUI();
        }
        
        private void SetupButtons()
        {
            backButton?.onClick.AddListener(OnBackToGuildMain);
            rankingButton?.onClick.AddListener(OpenRankingPanel);
            closeRankingButton?.onClick.AddListener(CloseRankingPanel);
        }
        
        private void SetupContentArea()
        {
            if (contentArea != null)
            {
                contentArea.sizeDelta = contentSize;
            }
        }
        
        /// <summary>
        /// 生成荣誉图标（固定随机布局）
        /// </summary>
        private void GenerateHonorIcons()
        {
            if (honorIconPrefab == null || contentArea == null)
            {
                Debug.LogError("[GuildHonorSceneUI] 荣誉图标预制体或内容区域未设置！");
                return;
            }
            
            // 清空之前的图标
            foreach (var icon in spawnedIcons)
            {
                Destroy(icon);
            }
            spawnedIcons.Clear();
            
            // 获取所有荣誉配置
            var allHonors = GuildHonorManager.Instance.GetAllHonorConfigs();
            if (allHonors == null || allHonors.Count == 0)
            {
                Debug.LogWarning("[GuildHonorSceneUI] 没有荣誉配置！");
                return;
            }
            
            // 使用固定随机种子生成位置
            var positions = GenerateRandomPositions(allHonors.Count);
            
            // 创建荣誉图标
            for (int i = 0; i < allHonors.Count; i++)
            {
                var honor = allHonors[i];
                var iconObj = Instantiate(honorIconPrefab, contentArea);
                
                // 设置位置和尺寸
                var rectTransform = iconObj.GetComponent<RectTransform>();
                if (rectTransform != null)
                {
                    rectTransform.anchoredPosition = positions[i];
                    rectTransform.sizeDelta = new Vector2(iconWidth, iconHeight);
                }
                
                // 设置荣誉图标组件
                var iconScript = iconObj.GetComponent<HonorIconButton>();
                if (iconScript != null)
                {
                    iconScript.Initialize(honor, this);
                }
                
                spawnedIcons.Add(iconObj);
            }
            
            Debug.Log($"[GuildHonorSceneUI] ✅ 生成了 {spawnedIcons.Count} 个荣誉图标");
        }
        
        /// <summary>
        /// 生成固定的随机位置（使用固定种子）
        /// </summary>
        private List<Vector2> GenerateRandomPositions(int count)
        {
            var positions = new List<Vector2>();
            var random = new System.Random(LAYOUT_SEED); // 固定种子
            
            float halfWidth = contentSize.x / 2f;
            float halfHeight = contentSize.y / 2f;
            float margin = Mathf.Max(iconWidth, iconHeight) / 2f + 20f; // 边距（使用图标的最大边）
            
            int maxAttempts = 100; // 每个图标的最大尝试次数
            
            for (int i = 0; i < count; i++)
            {
                Vector2 newPosition = Vector2.zero;
                bool validPosition = false;
                
                for (int attempt = 0; attempt < maxAttempts; attempt++)
                {
                    // 生成随机位置
                    float x = (float)random.NextDouble() * (contentSize.x - 2 * margin) - halfWidth + margin;
                    float y = (float)random.NextDouble() * (contentSize.y - 2 * margin) - halfHeight + margin;
                    newPosition = new Vector2(x, y);
                    
                    // 检查与已有位置的距离
                    validPosition = true;
                    foreach (var pos in positions)
                    {
                        if (Vector2.Distance(newPosition, pos) < minDistance)
                        {
                            validPosition = false;
                            break;
                        }
                    }
                    
                    if (validPosition)
                    {
                        break;
                    }
                }
                
                // 如果找不到合适位置，使用当前位置（避免死循环）
                positions.Add(newPosition);
            }
            
            return positions;
        }
        
        /// <summary>
        /// 显示荣誉详情弹窗
        /// </summary>
        public void ShowHonorDetail(GuildHonorConfig honor)
        {
            if (detailPopout != null && detailPopoutScript != null)
            {
                detailPopout.SetActive(true);
                detailPopoutScript.ShowHonorDetail(honor);
            }
        }
        
        /// <summary>
        /// 刷新UI
        /// </summary>
        private async void RefreshUI()
        {
            var guild = GuildManager.Instance.GetMyGuild();
            if (guild == null)
            {
                Debug.LogWarning("[GuildHonorSceneUI] 未加入公会");
                return;
            }
            
            // 更新公会名称
            if (guildNameText != null)
            {
                guildNameText.text = guild.guildName;
            }
            
            // 更新荣誉点数
            if (guildHonorPointsText != null)
            {
                guildHonorPointsText.text = $"荣誉点：{guild.honorPoints}";
            }
            
            // 更新排名
            if (guildHonorRankText != null)
            {
                int rank = await GuildHonorManager.Instance.GetGuildHonorRank(guild.guildID);
                guildHonorRankText.text = rank > 0 ? $"排名 #{rank}" : "未上榜";
            }
            
            // 刷新所有图标状态
            foreach (var iconObj in spawnedIcons)
            {
                var iconScript = iconObj.GetComponent<HonorIconButton>();
                if (iconScript != null)
                {
                    iconScript.RefreshState();
                }
            }
        }
        
        /// <summary>
        /// 荣誉解锁成功后的回调
        /// </summary>
        public void OnHonorUnlocked()
        {
            RefreshUI();
        }
        
        /// <summary>
        /// 返回公会主界面
        /// </summary>
        private void OnBackToGuildMain()
        {
            SceneManager.LoadScene("公会界面_已加入");
        }
        
        /// <summary>
        /// 打开排行榜
        /// </summary>
        private async void OpenRankingPanel()
        {
            if (rankingPanel == null) return;
            
            rankingPanel.SetActive(true);
            
            // 清空列表
            foreach (Transform child in rankingListContent)
            {
                Destroy(child.gameObject);
            }
            
            // 获取排行榜数据
            var topGuilds = await GuildHonorManager.Instance.GetWorldHonorRanking(100);
            
            // 创建排行榜项
            for (int i = 0; i < topGuilds.Count; i++)
            {
                CreateRankingItem(i + 1, topGuilds[i]);
            }
        }
        
        private void CreateRankingItem(int rank, GuildInfo guild)
        {
            var item = Instantiate(rankingItemPrefab, rankingListContent);
            
            // 设置排名
            var rankText = item.transform.Find("RankText")?.GetComponent<TMP_Text>();
            if (rankText != null)
            {
                rankText.text = $"#{rank}";
            }
            
            // 设置公会名称
            var nameText = item.transform.Find("GuildName")?.GetComponent<TMP_Text>();
            if (nameText != null)
            {
                nameText.text = guild.guildName;
            }
            
            // 设置公会等级
            var levelText = item.transform.Find("GuildLevel")?.GetComponent<TMP_Text>();
            if (levelText != null)
            {
                levelText.text = $"Lv.{guild.level}";
            }
            
            // 设置荣誉点数
            var pointsText = item.transform.Find("HonorPoints")?.GetComponent<TMP_Text>();
            if (pointsText != null)
            {
                pointsText.text = $"{guild.honorPoints}点";
            }
            
            // 设置盟主名称
            var leaderText = item.transform.Find("LeaderName")?.GetComponent<TMP_Text>();
            if (leaderText != null)
            {
                leaderText.text = guild.leaderPlayerName;
            }
        }
        
        private void CloseRankingPanel()
        {
            rankingPanel?.SetActive(false);
        }
    }
}
