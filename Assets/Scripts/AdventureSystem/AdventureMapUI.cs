using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

namespace AdventureSystem
{
    /// <summary>
    /// 冒险地图UI - 显示章节地图和玩家位置
    /// </summary>
    public class AdventureMapUI : MonoBehaviour
    {
        [Header("章节Tag位置标记")]
        [SerializeField] private Transform[] chapterTagPositions; // 章节Tag位置（空物体标记1,2,3,4,5）
        
        [Header("章节Tag预制体")]
        [SerializeField] private GameObject chapterTagPrefab; // 章节Tag预制体
        
        [Header("玩家头像")]
        [SerializeField] private Image playerAvatarImage; // 玩家头像Image
        [SerializeField] private TextMeshProUGUI playerProgressText; // 玩家进度文本（显示"1-17"）
        
        [Header("UI按钮")]
        [SerializeField] private Button adventureButton; // 冒险按钮（右下角）

        [Header("关卡详情面板")]
        [SerializeField] private LevelDetailPanel levelDetailPanel; // 关卡详情面板
        
        private AdventureManager adventureManager;
        private List<GameObject> chapterTags = new List<GameObject>(); // 生成的章节Tag列表
        
        void Start()
        {
            adventureManager = AdventureManager.Instance;
            
            // 初始化UI
            InitializeChapterTags();
            UpdatePlayerAvatarPosition();
            
            // 绑定按钮事件
            adventureButton.onClick.AddListener(OnAdventureButtonClick);

            Debug.Log("[AdventureMapUI] 冒险地图UI初始化完成");
        }
        
        /// <summary>
        /// 初始化章节Tag
        /// </summary>
        void InitializeChapterTags()
        {
            if (chapterTagPrefab == null)
            {
                Debug.LogError("[AdventureMapUI] 章节Tag预制体未设置！");
                return;
            }
            
            if (chapterTagPositions == null || chapterTagPositions.Length == 0)
            {
                Debug.LogError("[AdventureMapUI] 章节Tag位置标记未设置！");
                return;
            }
            
            // 从配置加载所有章节
            var allChapters = adventureManager.GetAllChapters();
            
            Debug.Log($"[AdventureMapUI] 总共有 {allChapters.Count} 个章节");
            
            // 为每个章节生成Tag
            for (int i = 0; i < allChapters.Count && i < chapterTagPositions.Length; i++)
            {
                int chapterNumber = allChapters[i];
                
                // 获取章节的第一个关卡以获取章节名称
                var chapterLevels = adventureManager.GetChapterLevels(chapterNumber);
                if (chapterLevels.Count == 0) continue;
                
                string chapterName = chapterLevels[0].ChapterName;
                
                // 在指定位置生成Tag
                GameObject tag = Instantiate(chapterTagPrefab, chapterTagPositions[i]);
                tag.transform.localPosition = Vector3.zero; // 直接放在空物体位置
                
                // 设置Tag文本
                var tagText = tag.GetComponentInChildren<TextMeshProUGUI>();
                if (tagText != null)
                {
                    tagText.text = chapterName;
                }
                
                chapterTags.Add(tag);
                
                Debug.Log($"[AdventureMapUI] 生成章节Tag: {chapterName} (章节{chapterNumber})");
            }
        }
        
        /// <summary>
        /// 更新玩家头像位置
        /// </summary>
        void UpdatePlayerAvatarPosition()
        {
            if (playerAvatarImage == null)
            {
                Debug.LogError("[AdventureMapUI] 玩家头像Image未设置！");
                return;
            }
            
            // 获取当前关卡
            var currentLevel = adventureManager.GetCurrentLevel();
            if (currentLevel == null)
            {
                Debug.LogWarning("[AdventureMapUI] 无法获取当前关卡");
                return;
            }
            
            int currentChapter = currentLevel.ChapterNumber;
            int currentLevelNumber = currentLevel.LevelNumber;
            
            // 更新进度文本（格式：章节-关卡，如"1-17"）
            if (playerProgressText != null)
            {
                playerProgressText.text = $"{currentChapter}-{currentLevelNumber}";
            }
            
            // 检查章节索引是否有效
            int chapterIndex = currentChapter - 1; // 章节编号从1开始，数组索引从0开始
            if (chapterIndex >= 0 && chapterIndex < chapterTagPositions.Length)
            {
                // 将玩家头像移动到对应章节Tag的位置
                Transform targetPosition = chapterTagPositions[chapterIndex];
                
                // 设置玩家头像的父物体和位置
                playerAvatarImage.transform.SetParent(targetPosition, false);
                playerAvatarImage.transform.localPosition = Vector3.zero; // 直接放在空物体位置

                Debug.Log($"[AdventureMapUI] 玩家头像和进度文本移动到章节{currentChapter}的位置");
            }
            else
            {
                Debug.LogError($"[AdventureMapUI] 章节索引超出范围: {chapterIndex}");
            }
        }
        
        /// <summary>
        /// 点击冒险按钮
        /// </summary>
        void OnAdventureButtonClick()
        {
            Debug.Log("[AdventureMapUI] 点击冒险按钮");
            
            // 获取当前进度的关卡
            var currentLevel = adventureManager.GetCurrentLevel();
            
            if (currentLevel == null)
            {
                Debug.LogError("[AdventureMapUI] 无法获取当前关卡！");
                return;
            }
            
            Debug.Log($"[AdventureMapUI] 加载关卡: {currentLevel.ChapterName}{currentLevel.LevelNumber} - {currentLevel.EnemyName}");
            
            // 显示关卡详情面板
            if (levelDetailPanel != null)
            {
                levelDetailPanel.ShowLevelDetail(
                    currentLevel, 
                    OnStartBattle,
                    OnRefreshAdventureMap // 传入刷新回调
                );
            }
            else
            {
                Debug.LogError("[AdventureMapUI] 关卡详情面板未设置！");
            }
        }
        
        /// <summary>
        /// 开始战斗回调
        /// </summary>
        void OnStartBattle(Level level)
        {
            Debug.Log($"[AdventureMapUI] 开始战斗: {level.EnemyName}");
            // 战斗逻辑由LevelDetailPanel中的BattlePanel处理
        }
        
        /// <summary>
        /// 刷新冒险地图（战斗胜利后调用）
        /// </summary>
        public void OnRefreshAdventureMap()
        {
            Debug.Log("[AdventureMapUI] 刷新冒险地图");
            
            // 更新玩家头像位置（可能进入了新章节）
            UpdatePlayerAvatarPosition();
        }
        
    }
}
