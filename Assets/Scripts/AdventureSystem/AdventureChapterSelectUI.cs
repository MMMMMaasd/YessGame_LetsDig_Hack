using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

namespace AdventureSystem
{
    /// <summary>
    /// 冒险关卡选择UI - 可滚动的垂直关卡列表（交错布局）
    /// </summary>
    public class AdventureChapterSelectUI : MonoBehaviour
    {
        [Header("UI组件")]
        [SerializeField] private ScrollRect levelScrollRect;            // 关卡滚动视图
        [SerializeField] private Transform levelContainer;              // 关卡按钮容器（Content）
        [SerializeField] private GameObject levelButtonPrefab;          // 关卡按钮预制体（简单Button）
        [SerializeField] private Button backButton;                     // 返回按钮
        [SerializeField] private LevelDetailPanel levelDetailPanel;     // 关卡详情面板
        
        [Header("🎯 玩家信息显示")]
        [SerializeField] private TextMeshProUGUI playerGoldText;         // 玩家金币
        [SerializeField] private TextMeshProUGUI playerNetWorthText;     // 玩家身价
        
        [Header("未解锁提示横幅")]
        [SerializeField] private GameObject unlockedBannerPrefab;       // 未解锁横幅预制体
        [SerializeField] private Transform bannerParent;               // 横幅父容器（通常是Canvas）
        
        [Header("UI设置")]
        [SerializeField] private float verticalSpacing = 120f;         // 关卡按钮垂直间距
        [SerializeField] private float horizontalOffset = 250f;        // 左右偏移距离
        [SerializeField] private float randomOffset = 40f;             // 随机位置偏移范围
        [SerializeField] private float containerPadding = 80f;         // 容器内边距
        
        private AdventureManager adventureManager;
        private List<Level> allLevels = new List<Level>();
        
        /// <summary>
        /// 关卡UI信息数据结构
        /// </summary>
        [System.Serializable]
        public class LevelUIInfo
        {
            public Level level;
            public bool isUnlocked;
            public bool isCompleted;
            
            public string GetDisplayName()
            {
                return $"{level.ChapterName}{level.LevelNumber}";
            }
        }
        
        private void Start()
        {
            adventureManager = AdventureManager.Instance;
            
            // 绑定返回按钮
            if (backButton != null)
                backButton.onClick.AddListener(OnBackButtonClick);
            
            // 初始化关卡数据
            InitializeLevelData();
            
            // 创建关卡UI
            CreateLevelButtons();
            
            // 初始化玩家信息显示
            UpdatePlayerInfo();
        }
        
        private void Update()
        {
            // 🎯 实时更新玩家信息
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
                playerNetWorthText.text = $"{NetWorthFormatter.FormatNetWorthWithPrefix(player.NetWorth)}";
            }
        }
        
        /// <summary>
        /// 初始化关卡数据
        /// </summary>
        void InitializeLevelData()
        {
            if (adventureManager == null)
            {
                Debug.LogError("[AdventureChapterSelectUI] AdventureManager未初始化");
                return;
            }
            
            allLevels.Clear();
            
            // 获取所有章节
            var allChapters = adventureManager.GetAllChapters();
            
            foreach (int chapterNumber in allChapters.OrderBy(x => x))
            {
                var chapterLevels = adventureManager.GetChapterLevels(chapterNumber);
                foreach (var level in chapterLevels)
                {
                    allLevels.Add(level);
                }
            }
            
            // 按关卡顺序排列（第1章第1关在最下面）
            allLevels = allLevels.OrderBy(l => l.ChapterNumber)
                               .ThenBy(l => l.LevelNumber)
                               .ToList();
            
            Debug.Log($"[AdventureChapterSelectUI] 初始化了 {allLevels.Count} 个关卡");
            
            // 调试：输出前几个和后几个关卡的排序
            if (allLevels.Count > 0)
            {
                Debug.Log($"[AdventureChapterSelectUI] 第一个关卡: {allLevels[0].ChapterName}{allLevels[0].LevelNumber}");
                if (allLevels.Count > 1)
                {
                    Debug.Log($"[AdventureChapterSelectUI] 最后一个关卡: {allLevels[allLevels.Count-1].ChapterName}{allLevels[allLevels.Count-1].LevelNumber}");
                }
            }
        }
        
        /// <summary>
        /// 检查章节是否解锁
        /// </summary>
        bool IsChapterUnlocked(int chapterNumber)
        {
            if (chapterNumber == 1) return true; // 第1章默认解锁
            
            // 检查前一章节是否完成
            var previousChapterProgress = adventureManager.GetChapterProgress(chapterNumber - 1);
            return previousChapterProgress.completed >= previousChapterProgress.total;
        }
        
        /// <summary>
        /// 创建关卡按钮
        /// </summary>
        void CreateLevelButtons()
        {
            if (levelContainer == null || levelButtonPrefab == null)
            {
                Debug.LogError("[AdventureChapterSelectUI] 关卡容器或按钮预制体未设置");
                return;
            }
            
            // 清空现有按钮
            ClearLevelButtons();
            
            // 设置容器布局
            SetupContainerLayout();
            
            // 确保ScrollRect设置正确
            SetupScrollRect();
            
            // 为每个关卡创建按钮
            for (int i = 0; i < allLevels.Count; i++)
            {
                CreateLevelButton(allLevels[i], i);
            }
            
            // 刷新滚动视图布局
            StartCoroutine(RefreshScrollViewLayout());
        }
        
        /// <summary>
        /// 设置容器布局（交错布局不使用LayoutGroup）
        /// </summary>
        void SetupContainerLayout()
        {
            // 移除任何现有的布局组件（我们要手动控制位置）
            var layoutGroup = levelContainer.GetComponent<VerticalLayoutGroup>();
            if (layoutGroup != null)
            {
                DestroyImmediate(layoutGroup);
            }
            
            var horizontalLayoutGroup = levelContainer.GetComponent<HorizontalLayoutGroup>();
            if (horizontalLayoutGroup != null)
            {
                DestroyImmediate(horizontalLayoutGroup);
            }
            
            // 移除ContentSizeFitter（我们手动设置高度）
            var sizeFitter = levelContainer.GetComponent<ContentSizeFitter>();
            if (sizeFitter != null)
            {
                DestroyImmediate(sizeFitter);
            }
            
            // 手动计算并设置容器总高度
            float totalHeight = containerPadding * 2 + (allLevels.Count * verticalSpacing);
            var containerRect = levelContainer.GetComponent<RectTransform>();
            
            // 确保Content高度足够大，能够滚动
            containerRect.sizeDelta = new Vector2(containerRect.sizeDelta.x, totalHeight);
            
            Debug.Log($"[AdventureChapterSelectUI] 设置Content高度: {totalHeight} (关卡数:{allLevels.Count}, 间距:{verticalSpacing})");
        }
        
        /// <summary>
        /// 设置ScrollRect组件确保可以正常滚动
        /// </summary>
        void SetupScrollRect()
        {
            if (levelScrollRect == null)
            {
                Debug.LogError("[AdventureChapterSelectUI] levelScrollRect未设置");
                return;
            }
            
            var scrollRect = levelScrollRect;
            
            // 确保滚动设置正确
            scrollRect.horizontal = false;
            scrollRect.vertical = true;
            scrollRect.movementType = ScrollRect.MovementType.Elastic;
            scrollRect.inertia = true;
            scrollRect.decelerationRate = 0.135f;
            scrollRect.scrollSensitivity = 1f;
            
            // 确保引用正确
            if (scrollRect.content == null)
            {
                scrollRect.content = levelContainer.GetComponent<RectTransform>();
            }
            
            // 强制初始化滚动位置到顶部
            scrollRect.verticalNormalizedPosition = 1f;
            
            Debug.Log($"[AdventureChapterSelectUI] ScrollRect设置完成，Content引用: {scrollRect.content != null}");
        }
        
        /// <summary>
        /// 创建单个关卡按钮（交错布局，简化结构）
        /// </summary>
        void CreateLevelButton(Level level, int index)
        {
            GameObject buttonObj = Instantiate(levelButtonPrefab, levelContainer);
            RectTransform buttonRect = buttonObj.GetComponent<RectTransform>();
            
            // 设置按钮组件
            Button button = buttonObj.GetComponent<Button>();
            if (button == null)
            {
                button = buttonObj.AddComponent<Button>();
            }
            
            // 计算交错位置
            SetStaggeredPosition(buttonRect, level, index);
            
            // 获取按钮文本组件（简单结构：Button下直接有Text）
            var buttonText = buttonObj.GetComponentInChildren<TextMeshProUGUI>();
            if (buttonText == null)
            {
                // 如果没有找到TextMeshPro，查找普通Text
                var text = buttonObj.GetComponentInChildren<UnityEngine.UI.Text>();
                if (text != null)
                {
                    // 转换为TextMeshPro（推荐）
                    DestroyImmediate(text);
                    var textObj = buttonObj.transform.Find("Text")?.gameObject;
                    if (textObj != null)
                    {
                        buttonText = textObj.AddComponent<TextMeshProUGUI>();
                    }
                }
            }
            
            // 设置关卡显示名称
            string displayName = $"{level.ChapterName}{level.LevelNumber}";
            if (buttonText != null)
            {
                buttonText.text = displayName;
                // 🔧 修复：不强制设置fontSize，使用Prefab的原始大小
                // buttonText.fontSize = 18f;  // 移除强制大小设置
                buttonText.fontStyle = TMPro.FontStyles.Bold; // 加粗，更清晰
                
                // 🔧 修复：根据解锁状态设置文本颜色（稍后在解锁状态判断后设置）
            }
            
            // 🔧 修复：设置解锁状态（使用PlayerData进度）
            bool isUnlocked = IsLevelUnlocked(level.ID);
            bool isCompleted = adventureManager.IsLevelCompleted(level.ChapterNumber, level.LevelNumber);
            
            // 🔧 修复：所有按钮都可点击，但未解锁的会显示提示
            button.interactable = true;
            
            // 🔧 新增：根据解锁状态设置文本颜色
            if (buttonText != null)
            {
                if (isUnlocked)
                {
                    buttonText.color = Color.black; // 已解锁：纯黑色
                }
                else
                {
                    buttonText.color = Color.gray; // 未解锁：灰色
                }
            }
            
            // 设置按钮颜色状态
            var buttonImage = button.GetComponent<Image>();
            if (buttonImage != null)
            {
                if (!isUnlocked)
                {
                    // 未解锁：灰色
                    buttonImage.color = new Color(0.5f, 0.5f, 0.5f, 1f);
                }
                else if (isCompleted)
                {
                    // 已完成：绿色
                    buttonImage.color = new Color(0.4f, 0.8f, 0.4f, 1f);
                }
                else
                {
                    // 可挑战：白色
                    buttonImage.color = Color.white;
                }
            }
            
            // 设置文本颜色和状态
            if (buttonText != null)
            {
                if (!isUnlocked)
                {
                    buttonText.text = displayName; // 🔧 修复：未解锁关卡只显示名字，不加锁图标
                    buttonText.color = Color.gray;
                }
                else if (isCompleted)
                {
                    buttonText.text = $"✅ {displayName}";
                    buttonText.color = Color.black; // 已完成也用黑色，确保可见
                }
                else
                {
                    buttonText.text = displayName;
                    buttonText.color = Color.black; // 可挑战用黑色，确保可见
                }
            }
            
            // 🔧 修复：所有按钮都绑定点击事件（未解锁的显示提示）
            button.onClick.AddListener(() => OnLevelButtonClick(level, buttonObj.transform));
            
            Debug.Log($"[AdventureChapterSelectUI] 创建关卡按钮: {displayName} (索引:{index}) " +
                     $"位置: {buttonRect.anchoredPosition} 解锁: {isUnlocked} 完成: {isCompleted}");
        }
        
        /// <summary>
        /// 设置交错位置（关卡级别）
        /// </summary>
        void SetStaggeredPosition(RectTransform buttonRect, Level level, int index)
        {
            // 计算基础垂直位置（从上到下，第1章第1关在最下面）
            // index=0是第1章第1关，应该在最下面（最大的负Y值）
            // index越大的关卡（后面的章节）应该在越上面（较小的负Y值）
            float yPosition = -containerPadding - ((allLevels.Count - index - 1) * verticalSpacing);
            
            // 计算水平位置（交错排列）
            // 基于关卡的全局索引进行交错（而不是章节内索引）
            bool isLeft = index % 2 == 0; // 偶数索引在左边，奇数索引在右边
            float xPosition;
            
            if (isLeft)
            {
                // 左侧位置
                xPosition = -horizontalOffset;
            }
            else
            {
                // 右侧位置  
                xPosition = horizontalOffset;
            }
            
            // 添加随机偏移
            float randomX = Random.Range(-randomOffset, randomOffset);
            float randomY = Random.Range(-randomOffset * 0.5f, randomOffset * 0.5f);
            
            xPosition += randomX;
            yPosition += randomY;
            
            // 设置锚点和位置
            buttonRect.anchorMin = new Vector2(0.5f, 1f); // 顶部中心锚点
            buttonRect.anchorMax = new Vector2(0.5f, 1f);
            buttonRect.pivot = new Vector2(0.5f, 0.5f);
            buttonRect.anchoredPosition = new Vector2(xPosition, yPosition);
            
            // 设置按钮大小（增加宽度，适合更长的文本）
            buttonRect.sizeDelta = new Vector2(280f, 80f);
        }
        
        /// <summary>
        /// 清空关卡按钮
        /// </summary>
        void ClearLevelButtons()
        {
            if (levelContainer == null) return;
            
            for (int i = levelContainer.childCount - 1; i >= 0; i--)
            {
                DestroyImmediate(levelContainer.GetChild(i).gameObject);
            }
        }
        
        /// <summary>
        /// 刷新滚动视图布局并自动滚动到当前关卡位置
        /// </summary>
        System.Collections.IEnumerator RefreshScrollViewLayout()
        {
            yield return new WaitForEndOfFrame();
            
            // 强制重建布局
            if (levelContainer != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(levelContainer.GetComponent<RectTransform>());
            }
            
            if (levelScrollRect != null)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(levelScrollRect.GetComponent<RectTransform>());
                
                // 🎯 等待一帧后自动滚动到当前关卡位置
                yield return null;
                ScrollToCurrentLevel();
            }
        }
        
        /// <summary>
        /// 🎯 自动滚动到玩家当前可挑战的关卡位置
        /// </summary>
        private void ScrollToCurrentLevel()
        {
            if (levelScrollRect == null || adventureManager == null || allLevels.Count == 0)
                return;
            
            // 获取当前关卡
            Level currentLevel = adventureManager.GetCurrentLevel();
            if (currentLevel == null)
            {
                Debug.LogWarning("[AdventureChapterSelectUI] 未找到当前关卡，滚动到顶部");
                levelScrollRect.verticalNormalizedPosition = 1f;
                return;
            }
            
            // 在allLevels列表中查找当前关卡的索引
            int currentIndex = allLevels.FindIndex(l => 
                l.ChapterNumber == currentLevel.ChapterNumber && 
                l.LevelNumber == currentLevel.LevelNumber);
            
            if (currentIndex < 0)
            {
                Debug.LogWarning($"[AdventureChapterSelectUI] 未找到当前关卡索引: {currentLevel.ChapterName}{currentLevel.LevelNumber}");
                levelScrollRect.verticalNormalizedPosition = 1f;
                return;
            }
            
            // 🎯 计算滚动位置
            // 由于列表是从上到下排列（最高章节在顶部），需要反向计算
            // verticalNormalizedPosition: 0 = 底部, 1 = 顶部
            // 我们希望当前关卡显示在屏幕底部，所以需要将它往上滚动
            float containerHeight = levelContainer.GetComponent<RectTransform>().rect.height;
            float viewportHeight = levelScrollRect.viewport.rect.height;
            
            if (containerHeight <= viewportHeight)
            {
                // 内容不够高，无需滚动
                levelScrollRect.verticalNormalizedPosition = 1f;
                Debug.Log($"[AdventureChapterSelectUI] 内容高度小于视口，无需滚动");
                return;
            }
            
            // 🎯 计算当前关卡在列表中的位置（从顶部开始）
            // allLevels[0]是第1章第1关（在Content的顶部，Y坐标最大）
            // 由于Unity UI的坐标系统，Content从上往下布局
            // 我们希望当前关卡显示在Viewport的底部
            
            float scrollableHeight = containerHeight - viewportHeight;
            
            // 计算当前关卡从Content顶部的距离
            float levelYPositionFromTop = containerPadding + (currentIndex * verticalSpacing);
            
            // 🎯 要让关卡显示在屏幕底部，需要滚动到：
            // 关卡的Y位置 - (viewportHeight - 一些padding)
            // 这样关卡就会显示在屏幕底部附近
            float desiredScrollPosition = levelYPositionFromTop - (viewportHeight * 0.2f); // 留20%的空间在关卡上方
            
            // 转换为normalized position (0-1)
            // verticalNormalizedPosition: 1 = 顶部, 0 = 底部
            // 所以我们需要反向计算
            float targetNormalizedPosition = 1f - Mathf.Clamp01(desiredScrollPosition / scrollableHeight);
            
            levelScrollRect.verticalNormalizedPosition = targetNormalizedPosition;
            
            Debug.Log($"[AdventureChapterSelectUI] ✅ 已滚动到当前关卡: {currentLevel.ChapterName}{currentLevel.LevelNumber}");
            Debug.Log($"  - 关卡索引: {currentIndex}/{allLevels.Count}");
            Debug.Log($"  - 关卡Y位置: {levelYPositionFromTop:F0}");
            Debug.Log($"  - 容器高度: {containerHeight:F0}, 视口高度: {viewportHeight:F0}");
            Debug.Log($"  - 滚动位置: {targetNormalizedPosition:F2}");
        }
        
        #region 事件处理
        
        /// <summary>
        /// 关卡按钮点击事件
        /// </summary>
        void OnLevelButtonClick(Level level, Transform buttonTransform = null)
        {
            Debug.Log($"[AdventureChapterSelectUI] 点击关卡: {level.ChapterName}{level.LevelNumber} - {level.EnemyName}");
            
            // 🔧 新增：检查关卡是否解锁
            if (!IsLevelUnlocked(level.ID))
            {
                ShowUnlockedBanner(buttonTransform);
                Debug.Log($"[AdventureChapterSelectUI] 关卡 {level.ID} 未解锁，当前进度: {GetPlayerAdventureProgress()}");
                return;
            }
            
            // 显示关卡详情面板
            if (levelDetailPanel != null)
            {
                // 🔧 修复：传入刷新回调，战斗胜利后立即刷新界面
                levelDetailPanel.ShowLevelDetail(level, OnStartBattle, RefreshLevelButtons);
            }
            else
            {
                Debug.LogError("[AdventureChapterSelectUI] 关卡详情面板未设置");
            }
        }
        
        /// <summary>
        /// 开始战斗回调
        /// </summary>
        void OnStartBattle(Level level)
        {
            Debug.Log($"[AdventureChapterSelectUI] 开始挑战关卡: {level.ChapterName}{level.LevelNumber}");
            
            // 保存选中的关卡信息
            PlayerPrefs.SetInt("SelectedChapter", level.ChapterNumber);
            PlayerPrefs.SetInt("SelectedLevel", level.LevelNumber);
            PlayerPrefs.SetString("SelectedLevelID", $"{level.ChapterNumber}-{level.LevelNumber}");
            
            // 输出关卡详细信息
            Debug.Log($"敌人: {level.EnemyName}");
            Debug.Log($"身价: {level.EnemyNetWorth}");
            Debug.Log($"携带宝物: {string.Join(", ", level.CarriedTreasures)}");
            Debug.Log($"宝物等级: {string.Join(", ", level.CarriedTreasureLevels)}");
            Debug.Log($"奖励列表: {string.Join(", ", level.RewardList)}");
            
            // 战斗现在由LevelDetailPanel中的BattlePanel处理
            Debug.Log("[AdventureChapterSelectUI] 战斗由LevelDetailPanel处理");
        }
        
        /// <summary>
        /// 返回按钮点击事件
        /// </summary>
        void OnBackButtonClick()
        {
            Debug.Log("[AdventureChapterSelectUI] 返回主界面");
            SceneManager.LoadScene("主界面");
        }
        
        #endregion
        
        #region 调试和工具方法
        
        /// <summary>
        /// 刷新关卡数据（用于调试）
        /// </summary>
        [ContextMenu("刷新关卡数据")]
        public void RefreshLevelData()
        {
            InitializeLevelData();
            CreateLevelButtons();
        }
        
        /// <summary>
        /// 输出关卡信息（用于调试）
        /// </summary>
        [ContextMenu("输出关卡信息")]
        public void LogLevelInfo()
        {
            foreach (var level in allLevels)
            {
                bool isUnlocked = level.IsUnlocked(adventureManager);
                bool isCompleted = adventureManager.IsLevelCompleted(level.ChapterNumber, level.LevelNumber);
                Debug.Log($"{level.ChapterName}{level.LevelNumber}: {level.EnemyName} " +
                         $"解锁: {isUnlocked} 完成: {isCompleted}");
            }
        }
        
        #endregion
        
        #region 界面刷新
        
        /// <summary>
        /// 刷新关卡按钮状态（胜利后调用）
        /// </summary>
        void RefreshLevelButtons()
        {
            Debug.Log("[AdventureChapterSelectUI] 刷新关卡按钮状态");
            
            if (levelContainer == null)
            {
                Debug.LogError("[AdventureChapterSelectUI] levelContainer未设置，无法刷新");
                return;
            }
            
            // 获取所有关卡按钮
            for (int i = 0; i < levelContainer.childCount; i++)
            {
                Transform buttonTransform = levelContainer.GetChild(i);
                Button button = buttonTransform.GetComponent<Button>();
                
                if (button != null && i < allLevels.Count)
                {
                    Level level = allLevels[i];
                    
                    // 🔧 重新检查解锁状态
                    bool isUnlocked = IsLevelUnlocked(level.ID);
                    
                    // 🔧 修复：更新文本颜色（支持两种文本组件类型）
                    var buttonTextTMP = button.GetComponentInChildren<TextMeshProUGUI>();
                    var buttonTextUI = button.GetComponentInChildren<UnityEngine.UI.Text>();
                    
                    Color targetColor = isUnlocked ? Color.black : Color.gray;
                    
                    if (buttonTextTMP != null)
                    {
                        buttonTextTMP.color = targetColor;
                    }
                    else if (buttonTextUI != null)
                    {
                        buttonTextUI.color = targetColor;
                    }
                    
                    // 更新按钮颜色状态
                    var buttonImage = button.GetComponent<Image>();
                    if (buttonImage != null)
                    {
                        if (!isUnlocked)
                        {
                            buttonImage.color = new Color(0.7f, 0.7f, 0.7f); // 未解锁：灰色背景
                        }
                        else
                        {
                            buttonImage.color = Color.white; // 已解锁：白色背景
                        }
                    }
                    
                    // 🔧 修复：确保按钮有点击事件（防止刷新后点击失效）
                    button.onClick.RemoveAllListeners(); // 清除旧的监听器
                    button.onClick.AddListener(() => OnLevelButtonClick(level, buttonTransform)); // 重新绑定
                    
                    Debug.Log($"[AdventureChapterSelectUI] 刷新关卡 {level.ID}: 解锁状态 {isUnlocked}, 重新绑定点击事件");
                }
            }
        }
        
        #endregion
        
        #region 关卡解锁逻辑
        
        /// <summary>
        /// 检查关卡是否解锁
        /// </summary>
        bool IsLevelUnlocked(int levelID)
        {
            int playerProgress = GetPlayerAdventureProgress();
            return levelID <= playerProgress;
        }
        
        /// <summary>
        /// 获取玩家冒险进度
        /// </summary>
        int GetPlayerAdventureProgress()
        {
            if (DigManager.Instance?.Player != null)
            {
                return DigManager.Instance.Player.AdventureProgress;
            }
            return 1; // 默认可以挑战第1关
        }
        
        /// <summary>
        /// 显示未解锁横幅
        /// </summary>
        void ShowUnlockedBanner(Transform buttonTransform)
        {
            if (unlockedBannerPrefab == null)
            {
                Debug.LogWarning("[AdventureChapterSelectUI] 未解锁横幅预制体未设置，使用Debug提示");
                Debug.LogWarning("未解锁");
                return;
            }
            
            if (bannerParent == null)
            {
                Debug.LogError("[AdventureChapterSelectUI] 横幅父容器未设置");
                return;
            }
            
            // 🔧 新增：创建真正的UI横幅
            GameObject banner = Instantiate(unlockedBannerPrefab, bannerParent);
            RectTransform bannerRect = banner.GetComponent<RectTransform>();
            
            if (bannerRect != null && buttonTransform != null)
            {
                // 🔧 动态获取按钮位置，在按钮旁边显示横幅
                RectTransform buttonRect = buttonTransform.GetComponent<RectTransform>();
                if (buttonRect != null)
                {
                    // 将按钮的世界坐标转换为横幅父容器的本地坐标
                    Vector3 buttonWorldPos = buttonRect.position;
                    Vector3 bannerLocalPos = bannerParent.InverseTransformPoint(buttonWorldPos);
                    
                    // 在按钮右侧偏移显示横幅
                    bannerLocalPos.x += 100f; // 向右偏移100像素
                    bannerLocalPos.y += 20f;  // 向上偏移20像素
                    
                    bannerRect.localPosition = bannerLocalPos;
                    
                    Debug.Log($"[AdventureChapterSelectUI] 显示未解锁横幅，位置: {bannerLocalPos}");
                }
            }
            
            // 🔧 修复：设置横幅文本（支持两种文本组件类型）
            var bannerTextTMP = banner.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            var bannerTextUI = banner.GetComponentInChildren<UnityEngine.UI.Text>();
            
            if (bannerTextTMP != null)
            {
                bannerTextTMP.text = "未解锁";
            }
            else if (bannerTextUI != null)
            {
                bannerTextUI.text = "未解锁";
            }
            
            // 🔧 2秒后自动销毁横幅
            StartCoroutine(DestroyBannerAfterDelay(banner, 2f));
        }
        
        /// <summary>
        /// 延时销毁横幅协程
        /// </summary>
        System.Collections.IEnumerator DestroyBannerAfterDelay(GameObject banner, float delay)
        {
            yield return new WaitForSeconds(delay);
            
            if (banner != null)
            {
                Destroy(banner);
                Debug.Log("[AdventureChapterSelectUI] 未解锁横幅已消失");
            }
        }
        
        #endregion
    }
}
