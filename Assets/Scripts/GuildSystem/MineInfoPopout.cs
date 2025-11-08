using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;
using System.Linq;

namespace GuildSystem
{
    /// <summary>
    /// 🆕 矿山信息弹窗 - 显示矿山状态、最珍贵宝物、进入按钮
    /// </summary>
    public class MineInfoPopout : MonoBehaviour
    {
        [Header("基本信息")]
        public TMP_Text titleText;                // 标题："藏山挖宝"
        public TMP_Text layerProgressText;        // 每层进度："第1层: 15/400"
        public TMP_Text totalProgressText;        // 总体进度："已挖掘: 125/2000"
        
        [Header("🆕 公会挖掘等级信息")]
        public TMP_Text mineLevelText;            // 挖掘等级："等级: 3"
        public TMP_Text mineExpText;              // 挖掘经验："经验: 25000/30000"
        public Slider mineExpSlider;              // 挖掘经验条
        public TMP_Text rarityBonusText;          // 稀有度加成："稀有宝物概率: +10%"
        
        [Header("最珍贵宝物显示")]
        public GameObject treasure1Object;        // 最珍贵宝物1
        public GameObject treasure2Object;        // 最珍贵宝物2
        public GameObject treasure3Object;        // 最珍贵宝物3
        public TMP_Text treasureInfoText;         // "当前矿山最珍贵的三个宝物："
        
        [Header("按钮")]
        public Button treasureBoxButton;          // 大宝箱按钮
        public Button enterMineButton;            // 进入挖掘按钮
        public Button closeButton;                // 关闭按钮
        
        [Header("宝箱弹窗")]
        public GameObject treasureClaimPopout;    // 待领取宝箱弹窗
        
        private GuildMineInfo currentMineInfo;
        
        private void Start()
        {
            SetupButtons();
            
            // 隐藏宝箱弹窗
            if (treasureClaimPopout != null)
                treasureClaimPopout.SetActive(false);
        }
        
        private void SetupButtons()
        {
            if (treasureBoxButton != null)
                treasureBoxButton.onClick.AddListener(OnTreasureBoxClicked);
            
            if (enterMineButton != null)
                enterMineButton.onClick.AddListener(OnEnterMineClicked);
            
            if (closeButton != null)
                closeButton.onClick.AddListener(OnCloseClicked);
        }
        
        /// <summary>
        /// 🆕 刷新UI显示
        /// </summary>
        public async void RefreshUI()
        {
            var guild = GuildManager.Instance?.GetMyGuild();
            if (guild == null)
            {
                Debug.LogWarning("[MineInfoPopout] 玩家未加入公会");
                return;
            }
            
            Debug.Log($"[MineInfoPopout] 正在加载公会矿山数据... 公会ID:{guild.guildID}");
            
            // 获取矿山信息（强制从数据源重新加载）
            currentMineInfo = await GuildManager.Instance.GetGuildMineInfo(guild.guildID);
            if (currentMineInfo == null)
            {
                Debug.LogWarning("[MineInfoPopout] 无法获取矿山信息");
                return;
            }
            
            // 🆕 详细日志：显示矿山当前状态
            Debug.Log($"[MineInfoPopout] ✅ 矿山数据已加载:");
            Debug.Log($"  - 矿山ID: {currentMineInfo.mineID}");
            Debug.Log($"  - 总宝物数: {currentMineInfo.spawnedTreasures.Count}");
            Debug.Log($"  - 总物品数: {currentMineInfo.spawnedItems.Count}");
            Debug.Log($"  - 已收集宝物数: {currentMineInfo.spawnedTreasures.Count(t => t.isCollected)}");
            Debug.Log($"  - 已收集物品数: {currentMineInfo.spawnedItems.Count(i => i.isCollected)}");
            Debug.Log($"  - 待领取宝物数: {currentMineInfo.uncollectedTreasures.Count}");
            Debug.Log($"  - 待领取物品数: {currentMineInfo.uncollectedItems.Count}");
            
            // 更新标题
            if (titleText != null)
                titleText.text = "藏山挖宝";
            
            // 🆕 更新公会挖掘等级信息
            UpdateGuildMineLevel(guild);
            
            // 更新每层进度
            if (layerProgressText != null)
            {
                string layerInfo = "";
                for (int layer = 1; layer <= currentMineInfo.totalLayers; layer++)
                {
                    // 计算每层已挖格子数
                    int dugCount = 0;
                    if (currentMineInfo.dugCellsByLayer.ContainsKey(layer))
                    {
                        dugCount = currentMineInfo.dugCellsByLayer[layer].Count;
                    }
                    int totalCells = currentMineInfo.width * currentMineInfo.height;
                    layerInfo += $"第{layer}层: {dugCount}/{totalCells}\n";
                }
                layerProgressText.text = layerInfo.TrimEnd();
            }
            
            // 更新总体进度（显示已挖出的宝物和物品数量）
            if (totalProgressText != null)
            {
                // 计算已收集的宝物和物品数量
                int collectedCount = currentMineInfo.spawnedTreasures.Count(t => t.isCollected) + 
                                    currentMineInfo.spawnedItems.Count(i => i.isCollected);
                // 计算总的宝物和物品数量
                int totalCount = currentMineInfo.spawnedTreasures.Count + currentMineInfo.spawnedItems.Count;
                
                totalProgressText.text = $"已挖出: {collectedCount}/{totalCount}";
            }
            
            // 更新最珍贵宝物显示
            UpdateTopTreasures();
            
            // 更新宝箱按钮显示（显示待领取数量）
            if (treasureBoxButton != null)
            {
                var player = DigManager.Instance?.Player;
                if (player != null)
                {
                    int unclaimedCount = GetUnclaimedTreasureCount(player);
                    var buttonText = treasureBoxButton.GetComponentInChildren<TMP_Text>();
                    if (buttonText != null)
                    {
                        buttonText.text = unclaimedCount > 0 ? 
                            $"宝箱 ({unclaimedCount})" : "宝箱";
                    }
                }
            }
        }
        
        /// <summary>
        /// 🆕 更新最珍贵宝物显示（根据稀有度排序，取前3个）
        /// </summary>
        private void UpdateTopTreasures()
        {
            // 隐藏所有宝物显示
            if (treasure1Object != null) treasure1Object.SetActive(false);
            if (treasure2Object != null) treasure2Object.SetActive(false);
            if (treasure3Object != null) treasure3Object.SetActive(false);
            
            if (currentMineInfo == null || currentMineInfo.spawnedTreasures.Count == 0)
                return;
            
            // 获取所有未收集的宝物，按稀有度排序
            var uncolletedTreasures = currentMineInfo.spawnedTreasures
                .Where(t => !t.isCollected)
                .Select(t => new { Spawn = t, Treasure = TreasureAdapter.GetTreasureByID(t.treasureID) })
                .Where(pair => pair.Treasure != null)
                .OrderByDescending(pair => pair.Treasure.Rarity)
                .ThenByDescending(pair => pair.Treasure.BaseValue)
                .Take(3)
                .ToList();
            
            // 显示前3个最珍贵的宝物
            if (uncolletedTreasures.Count > 0 && treasure1Object != null)
            {
                treasure1Object.SetActive(true);
                SetTreasureDisplay(treasure1Object, uncolletedTreasures[0].Treasure);
            }
            
            if (uncolletedTreasures.Count > 1 && treasure2Object != null)
            {
                treasure2Object.SetActive(true);
                SetTreasureDisplay(treasure2Object, uncolletedTreasures[1].Treasure);
            }
            
            if (uncolletedTreasures.Count > 2 && treasure3Object != null)
            {
                treasure3Object.SetActive(true);
                SetTreasureDisplay(treasure3Object, uncolletedTreasures[2].Treasure);
            }
        }
        
        /// <summary>
        /// 🆕 设置宝物显示（图标+名称）
        /// </summary>
        private void SetTreasureDisplay(GameObject treasureObj, Treasure treasure)
        {
            var nameText = treasureObj.GetComponentInChildren<TMP_Text>();
            if (nameText != null)
            {
                nameText.text = treasure.treasureName;
            }
            
            // TODO: 设置宝物图标（如果需要）
        }
        
        /// <summary>
        /// 🆕 获取玩家未领取的宝物和物品总数量
        /// </summary>
        private int GetUnclaimedTreasureCount(PlayerData player)
        {
            if (currentMineInfo == null)
                return 0;
            
            // 计算未领取的宝物数量（排除玩家已领取的）
            int treasureCount = 0;
            foreach (var treasure in currentMineInfo.uncollectedTreasures)
            {
                if (!player.ClaimedMineTreasureIDs.Contains(treasure.treasureUniqueID))
                {
                    treasureCount++;
                }
            }
            
            // 🆕 计算未领取的物品数量
            int itemCount = 0;
            foreach (var item in currentMineInfo.uncollectedItems)
            {
                if (!player.ClaimedMineItemIDs.Contains(item.itemUniqueID))
                {
                    itemCount++;
                }
            }
            
            return treasureCount + itemCount;
        }
        
        /// <summary>
        /// 点击大宝箱按钮 → 打开待领取宝箱弹窗
        /// </summary>
        private void OnTreasureBoxClicked()
        {
            if (treasureClaimPopout != null)
            {
                treasureClaimPopout.SetActive(true);
                
                // 刷新宝箱弹窗UI
                var claimUI = treasureClaimPopout.GetComponent<MineTreasureClaimPopout>();
                if (claimUI != null)
                {
                    claimUI.RefreshUI(currentMineInfo);
                }
            }
        }
        
        /// <summary>
        /// 🆕 更新公会挖掘等级信息
        /// </summary>
        private void UpdateGuildMineLevel(GuildInfo guild)
        {
            if (guild == null)
                return;
            
            // 更新挖掘等级
            if (mineLevelText != null)
            {
                mineLevelText.text = $"挖掘等级: {guild.mineLevel}";
            }
            
            // 获取当前等级配置和下一等级配置
            var levelConfigs = LoadMineLevelConfigs();
            var currentLevelConfig = levelConfigs.FirstOrDefault(c => c.Level == guild.mineLevel);
            var nextLevelConfig = levelConfigs.FirstOrDefault(c => c.Level == guild.mineLevel + 1);
            
            // 更新挖掘经验
            if (mineExpText != null)
            {
                if (nextLevelConfig != null)
                {
                    mineExpText.text = $"经验: {guild.mineExp}/{nextLevelConfig.ExpRequired}";
                }
                else
                {
                    mineExpText.text = $"经验: {guild.mineExp} (已满级)";
                }
            }
            
            // 更新经验条
            if (mineExpSlider != null)
            {
                if (nextLevelConfig != null && nextLevelConfig.ExpRequired > 0)
                {
                    float progress = (float)guild.mineExp / nextLevelConfig.ExpRequired;
                    mineExpSlider.value = progress;
                }
                else
                {
                    mineExpSlider.value = 1f; // 满级
                }
            }
            
            // 更新稀有度加成
            if (rarityBonusText != null)
            {
                if (currentLevelConfig != null)
                {
                    float bonusPercent = currentLevelConfig.RarityBonus * 100f;
                    rarityBonusText.text = $"稀有宝物概率: +{bonusPercent:F1}%";
                }
                else
                {
                    rarityBonusText.text = "稀有宝物概率: +0%";
                }
            }
            
            Debug.Log($"[MineInfoPopout] 公会挖掘等级: {guild.mineLevel}, 经验: {guild.mineExp}, 加成: {currentLevelConfig?.RarityBonus ?? 0f}");
        }
        
        /// <summary>
        /// 🆕 加载挖掘等级配置
        /// </summary>
        private System.Collections.Generic.List<GuildMineLevelConfig> LoadMineLevelConfigs()
        {
            try
            {
                string configPath = System.IO.Path.Combine(UnityEngine.Application.streamingAssetsPath, "Config", "GuildMineLevel.json");
                if (System.IO.File.Exists(configPath))
                {
                    string json = System.IO.File.ReadAllText(configPath);
                    var wrapper = JsonUtility.FromJson<GuildMineLevelConfigWrapper>("{\"configs\":" + json + "}");
                    return wrapper?.configs ?? new System.Collections.Generic.List<GuildMineLevelConfig>();
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[MineInfoPopout] 加载GuildMineLevel配置失败: {e.Message}");
            }
            
            return new System.Collections.Generic.List<GuildMineLevelConfig>();
        }
        
        /// <summary>
        /// 点击进入挖掘按钮 → 跳转到藏山挖宝Scene
        /// </summary>
        private void OnEnterMineClicked()
        {
            Debug.Log("[MineInfoPopout] 进入藏山挖宝...");
            SceneManager.LoadScene("藏山挖宝界面");
        }
        
        /// <summary>
        /// 点击关闭按钮
        /// </summary>
        private void OnCloseClicked()
        {
            gameObject.SetActive(false);
        }
    }
}
