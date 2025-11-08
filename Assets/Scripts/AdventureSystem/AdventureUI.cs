using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

namespace AdventureSystem
{
    /// <summary>
    /// 冒险界面UI管理器
    /// </summary>
    public class AdventureUI : MonoBehaviour
    {
        [Header("UI组件")]
        [SerializeField] private GameObject chapterButtonPrefab;     // 章节按钮预制体
        [SerializeField] private GameObject levelButtonPrefab;      // 关卡按钮预制体
        [SerializeField] private Transform chapterContainer;        // 章节按钮容器
        [SerializeField] private Transform levelContainer;          // 关卡按钮容器
        [SerializeField] private TextMeshProUGUI chapterTitleText;  // 章节标题
        [SerializeField] private Button backButton;                 // 返回按钮
        
        [Header("🎯 玩家信息显示")]
        [SerializeField] private TextMeshProUGUI playerGoldText;     // 玩家金币
        [SerializeField] private TextMeshProUGUI playerNetWorthText; // 玩家身价
        
        [Header("关卡详情面板")]
        [SerializeField] private GameObject levelDetailPanel;       // 关卡详情面板
        [SerializeField] private TextMeshProUGUI enemyNameText;     // 敌人名称
        [SerializeField] private TextMeshProUGUI enemyDescText;     // 敌人描述
        [SerializeField] private TextMeshProUGUI enemyNetWorthText; // 敌人身价
        [SerializeField] private Image enemyImage;                  // 敌人插画
        [SerializeField] private Transform treasureIconContainer;   // 携带宝物图标容器
        [SerializeField] private GameObject treasureIconPrefab;     // 宝物图标预制体
        [SerializeField] private Button challengeButton;            // 挑战按钮
        [SerializeField] private Button closePanelButton;           // 关闭面板按钮
        
        private AdventureManager adventureManager;
        private int currentChapter = 1;
        private Level selectedLevel;
        
        private void Start()
        {
            adventureManager = AdventureManager.Instance;
            
            // 绑定按钮事件
            if (backButton != null)
                backButton.onClick.AddListener(OnBackButtonClick);
            if (challengeButton != null)
                challengeButton.onClick.AddListener(OnChallengeButtonClick);
            if (closePanelButton != null)
                closePanelButton.onClick.AddListener(OnClosePanelButtonClick);
            
            // 初始化界面
            RefreshUI();
            
            // 初始化玩家信息显示
            UpdatePlayerInfo();
        }
        
        private void Update()
        {
            // 实时更新玩家信息
            UpdatePlayerInfo();
        }
        
        /// <summary>
        /// 🎯 更新玩家信息显示
        /// </summary>
        private void UpdatePlayerInfo()
        {
            if (DigManager.Instance == null || DigManager.Instance.Player == null)
                return;
            
            var player = DigManager.Instance.Player;
            
            // 更新金币显示
            if (playerGoldText != null)
            {
                playerGoldText.text = $"金币：{NetWorthFormatter.FormatNetWorthWithPrefix(player.Gold)}";
            }
            
            // 更新身价显示
            if (playerNetWorthText != null)
            {
                playerNetWorthText.text = $"我的身价：{NetWorthFormatter.FormatNetWorthWithPrefix(player.NetWorth)}";
            }
        }
        
        /// <summary>
        /// 刷新UI显示
        /// </summary>
        void RefreshUI()
        {
            if (adventureManager == null)
            {
                Debug.LogError("[AdventureUI] AdventureManager未初始化");
                return;
            }
            
            // 显示章节选择
            ShowChapterSelection();
        }
        
        /// <summary>
        /// 显示章节选择界面
        /// </summary>
        void ShowChapterSelection()
        {
            ClearContainer(chapterContainer);
            ClearContainer(levelContainer);
            
            if (chapterTitleText != null)
                chapterTitleText.text = "选择章节";
            
            var chapters = adventureManager.GetAllChapters();
            foreach (int chapterNumber in chapters)
            {
                CreateChapterButton(chapterNumber);
            }
        }
        
        /// <summary>
        /// 创建章节按钮
        /// </summary>
        void CreateChapterButton(int chapterNumber)
        {
            if (chapterButtonPrefab == null || chapterContainer == null)
                return;
                
            GameObject buttonObj = Instantiate(chapterButtonPrefab, chapterContainer);
            Button button = buttonObj.GetComponent<Button>();
            TextMeshProUGUI buttonText = buttonObj.GetComponentInChildren<TextMeshProUGUI>();
            
            // 获取章节信息
            var chapterLevels = adventureManager.GetChapterLevels(chapterNumber);
            if (chapterLevels.Count > 0)
            {
                string chapterName = chapterLevels[0].ChapterName;
                var progress = adventureManager.GetChapterProgress(chapterNumber);
                
                if (buttonText != null)
                {
                    buttonText.text = $"第{chapterNumber}章\n{chapterName}\n({progress.completed}/{progress.total})";
                }
                
                if (button != null)
                {
                    button.onClick.AddListener(() => ShowChapterLevels(chapterNumber));
                }
            }
        }
        
        /// <summary>
        /// 显示章节关卡
        /// </summary>
        void ShowChapterLevels(int chapterNumber)
        {
            currentChapter = chapterNumber;
            ClearContainer(levelContainer);
            
            var chapterLevels = adventureManager.GetChapterLevels(chapterNumber);
            if (chapterLevels.Count > 0)
            {
                if (chapterTitleText != null)
                    chapterTitleText.text = $"第{chapterNumber}章 - {chapterLevels[0].ChapterName}";
                    
                foreach (var level in chapterLevels)
                {
                    CreateLevelButton(level);
                }
            }
        }
        
        /// <summary>
        /// 创建关卡按钮
        /// </summary>
        void CreateLevelButton(Level level)
        {
            if (levelButtonPrefab == null || levelContainer == null)
                return;
                
            GameObject buttonObj = Instantiate(levelButtonPrefab, levelContainer);
            Button button = buttonObj.GetComponent<Button>();
            TextMeshProUGUI buttonText = buttonObj.GetComponentInChildren<TextMeshProUGUI>();
            
            if (buttonText != null)
            {
                string statusText = "";
                bool isCompleted = adventureManager.IsLevelCompleted(level.ChapterNumber, level.LevelNumber);
                bool isUnlocked = level.IsUnlocked(adventureManager);
                
                if (isCompleted)
                    statusText = "✓";
                else if (!isUnlocked)
                    statusText = "🔒";
                    
                buttonText.text = $"{level.GetDisplayName()}\n{level.EnemyName}\n{statusText}";
            }
            
            if (button != null)
            {
                bool isUnlocked = level.IsUnlocked(adventureManager);
                button.interactable = isUnlocked;
                button.onClick.AddListener(() => ShowLevelDetail(level));
            }
        }
        
        /// <summary>
        /// 显示关卡详情
        /// </summary>
        void ShowLevelDetail(Level level)
        {
            selectedLevel = level;
            
            if (levelDetailPanel != null)
                levelDetailPanel.SetActive(true);
                
            if (enemyNameText != null)
                enemyNameText.text = level.EnemyName;
            if (enemyDescText != null)
                enemyDescText.text = level.EnemyDescription;
            if (enemyNetWorthText != null)
                enemyNetWorthText.text = $"身价: {ItemSystem.NumberFormatter.FormatNumber(level.EnemyNetWorth)}";
                
            // 加载敌人插画
            if (enemyImage != null)
            {
                level.LoadEnemyIllustration((sprite) =>
                {
                    if (sprite != null && enemyImage != null)
                        enemyImage.sprite = sprite;
                });
            }
            
            // 显示携带宝物
            ShowCarriedTreasures(level);
            
            // 设置挑战按钮状态
            if (challengeButton != null)
            {
                bool canChallenge = level.IsUnlocked(adventureManager);
                challengeButton.interactable = canChallenge;
                
                var challengeText = challengeButton.GetComponentInChildren<TextMeshProUGUI>();
                if (challengeText != null)
                {
                    if (adventureManager.IsLevelCompleted(level.ChapterNumber, level.LevelNumber))
                        challengeText.text = "重新挑战";
                    else
                        challengeText.text = "开始挑战";
                }
            }
        }
        
        /// <summary>
        /// 显示敌人携带的宝物
        /// </summary>
        void ShowCarriedTreasures(Level level)
        {
            if (treasureIconContainer == null || treasureIconPrefab == null)
                return;
                
            ClearContainer(treasureIconContainer);
            
            var treasureConfigs = level.GetCarriedTreasureConfigs();
            foreach (var treasureConfig in treasureConfigs)
            {
                GameObject iconObj = Instantiate(treasureIconPrefab, treasureIconContainer);
                Image iconImage = iconObj.GetComponent<Image>();
                
                if (iconImage != null)
                {
                    // 直接使用宝物显示名称作为Addressable Key（在Treasures组中）
                    string addressableKey = treasureConfig.DisplayName;
                    UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(addressableKey).Completed += (handle) =>
                    {
                        if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                        {
                            if (iconImage != null)
                                iconImage.sprite = handle.Result;
                        }
                        else
                        {
                            Debug.LogWarning($"[AdventureUI] 无法加载宝物图标: {addressableKey}");
                        }
                    };
                }
            }
        }
        
        /// <summary>
        /// 清空容器
        /// </summary>
        void ClearContainer(Transform container)
        {
            if (container == null) return;
            
            for (int i = container.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(container.GetChild(i).gameObject);
            }
        }
        
        #region 按钮事件
        
        void OnBackButtonClick()
        {
            if (levelContainer.childCount > 0)
            {
                // 从关卡列表返回章节选择
                ShowChapterSelection();
            }
            else
            {
                // 返回主界面
                SceneManager.LoadScene("主界面");
            }
        }
        
        void OnChallengeButtonClick()
        {
            if (selectedLevel == null)
            {
                Debug.LogError("[AdventureUI] 没有选中的关卡");
                return;
            }
            
            Debug.Log($"[AdventureUI] 开始挑战关卡: {selectedLevel.GetDisplayName()} - {selectedLevel.EnemyName}");
            
            // TODO: 进入战斗场景
            // SceneManager.LoadScene("斗宝界面");
            
            // 临时：直接标记为完成（用于测试）
            adventureManager.CompleteLevel(selectedLevel.ChapterNumber, selectedLevel.LevelNumber);
            
            // 刷新UI
            ShowChapterLevels(currentChapter);
            OnClosePanelButtonClick();
        }
        
        void OnClosePanelButtonClick()
        {
            if (levelDetailPanel != null)
                levelDetailPanel.SetActive(false);
        }
        
        #endregion
    }
}
