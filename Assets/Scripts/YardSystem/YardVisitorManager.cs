using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace YardSystem
{
    /// <summary>
    /// 院子访客管理器（模拟经营核心系统）
    /// - 🆕 后台持续运行，跨场景产金
    /// - 基于建筑吸引力自动spawn访客
    /// - 每个访客触发宝物产金
    /// - 管理访客数量上限
    /// - 在院子场景显示真实NPC，其他场景虚拟产金
    /// </summary>
    public class YardVisitorManager : MonoBehaviour
    {
        public static YardVisitorManager Instance { get; private set; }
        
        [Header("配置")]
        [SerializeField] private float baseSpawnInterval = 5f;   // 基础spawn间隔（秒）
        [SerializeField] private float minSpawnInterval = 1f;    // 最小spawn间隔（秒）
        [SerializeField] private int baseMaxVisitors = 5;        // 🆕 基础访客上限（无建筑时）
        [SerializeField] private int attractionPerVisitor = 2;   // 🆕 每增加1访客需要的吸引力（改为2，提升更快）
        [SerializeField] private float attractionIntervalCoeff = 0.002f; // 🆕 吸引力对spawn间隔的影响系数
        
        [Header("后台运行配置")]
        #pragma warning disable 0414
        [SerializeField] private bool runInBackground = true;    // 🆕 是否后台运行
        #pragma warning restore 0414
        [SerializeField] private bool showBackgroundIncome = true; // 🆕 是否显示后台收益提示
        
        [Header("引用")]
        [SerializeField] private YardNPCSpawner npcSpawner;      // NPC生成器
        
        [Header("浮动金币特效")]
        [Tooltip("浮动金币文本预制体（放在Resources/UI/FloatingCoinText.prefab）")]
        [SerializeField] private GameObject floatingCoinTextPrefab;
        [Tooltip("院子场景的Canvas（用于显示浮动金币）")]
        [SerializeField] private Canvas yardCanvas;
        [Tooltip("NPC头顶偏移高度（世界单位）")]
        [SerializeField] private float npcHeadOffset = 1.2f;
        
        // 运行时数据
        private float spawnTimer = 0f;
        private float currentSpawnInterval = 30f;
        private int currentVisitorCount = 0;
        #pragma warning disable 0414
        private bool isActive = false;
        #pragma warning restore 0414
        
        // 🆕 场景状态
        private bool isInYardScene = false;                      // 是否在院子场景
        #pragma warning disable 0414
        private float lastIncomeTime = 0f;                       // 上次产金时间
        #pragma warning restore 0414
        private int backgroundVisitorCount = 0;                  // 后台访客数
        private long backgroundGoldEarned = 0;                   // 后台获得的金币
        
        // 统计数据
        private int totalVisitorsSpawned = 0;
        private long totalGoldEarned = 0;
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);  // 🆕 跨场景持久化
                Debug.Log("[VisitorManager] 🌍 设置为跨场景持久对象");
                
                // 🎯 参数初始化检查
                Debug.Log($"[VisitorManager] 初始化参数: baseMaxVisitors={baseMaxVisitors}, attractionPerVisitor={attractionPerVisitor}, attractionIntervalCoeff={attractionIntervalCoeff}");
                
                // 🆕 订阅场景加载事件
                SceneManager.sceneLoaded += OnSceneLoaded;
            }
            else
            {
                Destroy(gameObject);
                return;
            }
        }
        
        private void Start()
        {
            // 🎯 初始化spawn间隔
            UpdateSpawnInterval();
            
            // 🎯 检测当前场景
            CheckCurrentScene();
            
            Debug.Log($"[VisitorManager] ✅ 初始化完成，spawn间隔={currentSpawnInterval:F1}秒");
        }
        
        private void OnDestroy()
        {
            // 取消订阅场景事件
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }
        
        /// <summary>
        /// 🆕 场景加载事件
        /// </summary>
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Debug.Log($"[VisitorManager] 🔄 场景加载: {scene.name}");
            CheckCurrentScene();
        }
        
        /// <summary>
        /// 🆕 检测当前场景是否为院子场景
        /// </summary>
        private void CheckCurrentScene()
        {
            string sceneName = SceneManager.GetActiveScene().name;
            
            // 🎯 检测是否为院子场景（根据场景名称）
            bool wasInYardScene = isInYardScene;
            isInYardScene = IsYardScene(sceneName);
            
            if (isInYardScene != wasInYardScene)
            {
                if (isInYardScene)
                {
                    OnEnterYardScene();
                }
                else
                {
                    OnLeaveYardScene();
                }
            }
        }
        
        /// <summary>
        /// 🆕 判断是否为院子场景
        /// </summary>
        private bool IsYardScene(string sceneName)
        {
            // 🎯 根据场景名称判断（可以根据你的项目调整）
            return sceneName.Contains("院子界面") || 
                   sceneName.Contains("Yard") || 
                   sceneName.Contains("个人院子") ||
                   sceneName.Contains("PersonalYard");
        }
        
    private void Update()
    {
        // 🔥 增量游戏改革：访客系统已禁用
        // 新系统通过IdleIncomeManager每秒自动产金
        // 保留此脚本用于未来可能的NPC展示功能
        return;
        
        /* 
        // ===== 旧访客系统代码（已禁用） =====
        // 🎯 自动检测：展台是否有宝物？
        bool hasShowcaseTreasures = HasShowcaseTreasures();
        
        if (!hasShowcaseTreasures)
        {
            // 没有宝物，重置计时器
            spawnTimer = 0f;
            
            // 每5秒提示一次
            if (Time.frameCount % 300 == 0)
            {
                Debug.Log("[VisitorManager] ⏸️ 展台没有宝物，访客系统暂停");
            }
            return;
        }
        
        // 🎯 有宝物，正常运行
        spawnTimer += Time.deltaTime;
        
        // 🎯 每秒输出一次倒计时（可选，方便调试）
        if (isInYardScene && Time.frameCount % 60 == 0)
        {
            float countdown = currentSpawnInterval - spawnTimer;
            // Debug.Log($"[VisitorManager] ⏰ 下个访客倒计时: {countdown:F1}秒，当前访客: {currentVisitorCount}");
        }
        
        if (spawnTimer >= currentSpawnInterval)
        {
            // 🆕 统一使用 ProcessVisitorIncome（内部会根据isInYardScene决定是spawn NPC还是虚拟产金）
            ProcessVisitorIncome();
            spawnTimer = 0f;
        }
        */
    }
        
        /// <summary>
        /// 激活自动spawn系统
        /// </summary>
        public void ActivateAutoSpawn()
        {
            isActive = true;
            UpdateSpawnInterval();
            Debug.Log("[VisitorManager] 🚀 自动spawn已激活");
        }
        
        /// <summary>
        /// 停止自动spawn系统
        /// </summary>
        public void DeactivateAutoSpawn()
        {
            isActive = false;
            Debug.Log("[VisitorManager] ⏸️ 自动spawn已暂停");
        }
        
        /// <summary>
        /// 尝试spawn一个访客
        /// </summary>
        private void TrySpawnVisitor()
        {
            // 🎯 计算当前最大访客数（基于吸引力）
            int maxVisitors = GetMaxVisitorCount();
            
            // 🎯 检查是否达到上限
            if (currentVisitorCount >= maxVisitors)
            {
                Debug.Log($"[VisitorManager] ⚠️ 访客数量已达上限({currentVisitorCount}/{maxVisitors})，等待访客离开");
                return;
            }
            
            // 🎯 检查NPC Spawner
            if (npcSpawner == null)
            {
                Debug.LogWarning("[VisitorManager] ⚠️ NPC Spawner未设置");
                return;
            }
            
            // 🎯 Spawn访客
            GameObject npc = npcSpawner.SpawnNPC();
            if (npc != null)
            {
                currentVisitorCount++;
                totalVisitorsSpawned++;
                
                // 🎯 触发宝物产金
                long goldEarned = GrantTreasureIncome();
                totalGoldEarned += goldEarned;
                
                // 🎯 监听NPC离开事件
                var npcController = npc.GetComponent<YardNPCController_Isometric>();
                if (npcController != null)
                {
                    StartCoroutine(WaitForNPCDestroy(npc));
                }
                
                Debug.Log($"[VisitorManager] 🎉 访客spawn成功！ 当前访客数:{currentVisitorCount}, 获得金币:{goldEarned}");
                
                // 🎯 更新PlayerData统计
                UpdatePlayerData(goldEarned);
            }
        }
        
        /// <summary>
        /// 等待NPC销毁，然后减少计数
        /// </summary>
        private IEnumerator WaitForNPCDestroy(GameObject npc)
        {
            while (npc != null)
            {
                yield return new WaitForSeconds(1f);
            }
            
            // 🔥 安全检查：确保访客数不会变成负数
            if (currentVisitorCount > 0)
            {
                currentVisitorCount--;
                Debug.Log($"[VisitorManager] 👋 访客离开，当前访客数:{currentVisitorCount}/{GetMaxVisitorCount()}");
            }
            else
            {
                Debug.LogWarning($"[VisitorManager] ⚠️ 访客数已为0，无法再减少！");
            }
        }
        
        /// <summary>
        /// 🆕 模拟访客离开（后台模式）
        /// </summary>
        private IEnumerator SimulateVisitorLeave()
        {
            // 模拟访客停留时间（根据配置或随机）
            float stayDuration = UnityEngine.Random.Range(30f, 60f); // 30-60秒
            yield return new WaitForSeconds(stayDuration);
            
            // 🔥 安全检查：确保访客数不会变成负数
            if (currentVisitorCount > 0)
            {
                currentVisitorCount--;
                Debug.Log($"[VisitorManager] 👋 后台访客离开，当前访客数:{currentVisitorCount}/{GetMaxVisitorCount()}");
            }
            else
            {
                Debug.LogWarning($"[VisitorManager] ⚠️ 访客数已为0，无法再减少！");
            }
        }
        
        /// <summary>
        /// 🆕 处理访客收益（后台运行核心方法）
        /// - 在院子场景：产金 + spawn NPC
        /// - 其他场景：只产金，记录后台收益
        /// </summary>
        private void ProcessVisitorIncome()
        {
            // Debug.Log($"╔═══════════════════════════════════════════════════╗");
            // Debug.Log($"║  ProcessVisitorIncome 被调用                       ║");
            // Debug.Log($"╚═══════════════════════════════════════════════════╝");
            // Debug.Log($"[VisitorManager] 当前场景状态: {(isInYardScene ? "院子场景" : "后台场景")}");
            
            // 🎯 计算当前最大访客数（基于吸引力）
            int maxVisitors = GetMaxVisitorCount();
            
            // 🔥 关键修复：全局检查上限，无论前台还是后台都不能超限
            if (currentVisitorCount >= maxVisitors)
            {
                // Debug.Log($"[VisitorManager] ⚠️ 访客数量已达上限({currentVisitorCount}/{maxVisitors})，等待访客离开");
                return;
            }
            
            // 🎯 触发宝物产金
            // Debug.Log($"[VisitorManager] 准备调用GrantTreasureIncome...");
            long goldEarned = GrantTreasureIncome();
            // Debug.Log($"[VisitorManager] GrantTreasureIncome返回: {goldEarned}金");
            
            if (goldEarned > 0)
            {
                // 🔥 安全检查：确保访客数不超过上限（使用外层的maxVisitors变量）
                if (currentVisitorCount >= maxVisitors)
                {
                    Debug.LogWarning($"[VisitorManager] ⚠️ 访客数已达上限，跳过spawn (当前:{currentVisitorCount}/{maxVisitors})");
                    return;
                }
                
                // 🎯 增加访客计数（无论在哪个场景）
                currentVisitorCount++;
                totalVisitorsSpawned++;
                totalGoldEarned += goldEarned;
                
                // 🆕 根据场景决定行为
                if (isInYardScene)
                {
                    // 在院子场景：spawn真实NPC
                    if (npcSpawner != null)
                    {
                        GameObject npc = npcSpawner.SpawnNPC();
                        if (npc != null)
                        {
                            var npcController = npc.GetComponent<YardNPCController_Isometric>();
                            if (npcController != null)
                            {
                                StartCoroutine(WaitForNPCDestroy(npc));
                            }
                            
                            // 🎉 在NPC头顶显示浮动金币特效
                            ShowFloatingCoinText(npc.transform, goldEarned);
                        }
                        else
                        {
                            // spawn失败，减回计数
                            currentVisitorCount--;
                        }
                    }
                    
                    Debug.Log($"[VisitorManager] 🎉 访客到访！当前访客:{currentVisitorCount}/{maxVisitors}, 获得金币:{goldEarned}");
                }
                else
                {
                    // 不在院子场景：后台虚拟产金
                    backgroundVisitorCount++;
                    backgroundGoldEarned += goldEarned;
                    
                    // 🎯 启动协程模拟访客离开（后台模式）
                    StartCoroutine(SimulateVisitorLeave());
                    
                    Debug.Log($"[VisitorManager] 💰 后台访客产金: {goldEarned}金, 当前访客:{currentVisitorCount}/{maxVisitors} (累计后台:{backgroundGoldEarned}金)");
                }
                
                // 🎯 更新PlayerData统计
                UpdatePlayerData(goldEarned);
            }
        }
        
        /// <summary>
        /// 🆕 进入院子场景（内部调用）
        /// </summary>
        private void OnEnterYardScene()
        {
            Debug.Log($"╔═══════════════════════════════════════════╗");
            Debug.Log($"║  进入院子场景 - 场景切换检测               ║");
            Debug.Log($"╚═══════════════════════════════════════════╝");
            
            // 🎯 记录当前金币数量（切换前）
            long goldBefore = 0;
            if (DigManager.Instance != null && DigManager.Instance.Player != null)
            {
                goldBefore = DigManager.Instance.Player.Gold;
                Debug.Log($"[VisitorManager] 💰 切换前金币: {goldBefore}");
            }
            
            // 重新查找NPC Spawner（场景切换后需要重新查找）
            npcSpawner = FindObjectOfType<YardNPCSpawner>();
            
            // 🆕 自动查找Canvas（支持跨场景引用）
            if (yardCanvas == null)
            {
                // 优先查找名为"Canvas - content"的Canvas
                Canvas[] allCanvases = FindObjectsOfType<Canvas>();
                foreach (Canvas canvas in allCanvases)
                {
                    if (canvas.name == "Canvas - content")
                    {
                        yardCanvas = canvas;
                        Debug.Log($"[VisitorManager] ✅ 自动找到Canvas: {yardCanvas.name}");
                        break;
                    }
                }
                
                // 如果没找到特定名称的Canvas，使用第一个找到的Canvas
                if (yardCanvas == null && allCanvases.Length > 0)
                {
                    yardCanvas = allCanvases[0];
                    Debug.LogWarning($"[VisitorManager] ⚠️ 未找到'Canvas - content'，使用第一个Canvas: {yardCanvas.name}");
                }
                
                if (yardCanvas == null)
                {
                    Debug.LogError("[VisitorManager] ❌ 未找到任何Canvas！金币弹出特效无法显示！");
                }
            }
            
            Debug.Log($"[VisitorManager] 🏠 进入院子场景");
            Debug.Log($"[VisitorManager] 后台访客数: {backgroundVisitorCount}, 后台金币: {backgroundGoldEarned}");
            
            // 🎯 延迟刷新UI（等待建筑加载完成）
            StartCoroutine(RefreshUIAfterBuildingsLoaded());
            
            // 如果有后台收益，显示报告
            if (showBackgroundIncome && backgroundVisitorCount > 0)
            {
                ShowBackgroundIncomeReport();
            }
            
            // 🎯 记录切换后金币数量
            if (DigManager.Instance != null && DigManager.Instance.Player != null)
            {
                long goldAfter = DigManager.Instance.Player.Gold;
                long goldChange = goldAfter - goldBefore;
                Debug.Log($"[VisitorManager] 💰 切换后金币: {goldAfter}");
                Debug.Log($"[VisitorManager] 💰 金币变化: {(goldChange >= 0 ? "+" : "")}{goldChange}");
            }
            
            // 🎯 检查是否有保存的NPC状态（商业化体验优化）
            Debug.Log($"[VisitorManager] 🔍 开始检查YardNPCStateManager...");
            YardNPCStateManager stateManager = FindObjectOfType<YardNPCStateManager>();
            
            if (stateManager == null)
            {
                Debug.LogWarning($"[VisitorManager] ⚠️ 未找到YardNPCStateManager！");
            }
            else
            {
                Debug.Log($"[VisitorManager] ✅ 找到YardNPCStateManager");
                Debug.Log($"[VisitorManager] 📊 保存的NPC数量: {stateManager.GetSavedNPCCount()}");
            }
            
            bool hasRestoredStates = false;
            
            if (stateManager != null && stateManager.GetSavedNPCCount() > 0)
            {
                Debug.Log($"[VisitorManager] 🔄 检测到保存的NPC状态({stateManager.GetSavedNPCCount()}个)，跳过后台访客spawn");
                Debug.Log($"[VisitorManager] 💫 '生活还在继续'模式已激活！");
                hasRestoredStates = true;
                
                // 🔥 关键修复：手动触发NPC状态恢复
                Debug.Log($"[VisitorManager] 🎬 手动触发NPC状态恢复...");
                stateManager.TriggerRestoreNPCStates();
            }
            else
            {
                Debug.Log($"[VisitorManager] ⚠️ 没有保存的NPC状态，将spawn后台访客");
            }
            
            // 🎯 只在没有恢复状态的情况下，根据后台访客数spawn NPC
            if (!hasRestoredStates)
            {
                StartCoroutine(SpawnBackgroundVisitors());
            }
            else
            {
                Debug.Log($"[VisitorManager] ✅ 跳过后台访客spawn，等待StateManager恢复");
            }
            
            Debug.Log($"╔═══════════════════════════════════════════╗");
            Debug.Log($"║  进入院子场景完成                         ║");
            Debug.Log($"╚═══════════════════════════════════════════╝");
        }
        
        /// <summary>
        /// 🆕 离开院子场景（内部调用）
        /// </summary>
        private void OnLeaveYardScene()
        {
            Debug.Log($"╔═══════════════════════════════════════════╗");
            Debug.Log($"║  离开院子场景 - 场景切换检测               ║");
            Debug.Log($"╚═══════════════════════════════════════════╝");
            
            // 🎯 记录当前金币数量
            if (DigManager.Instance != null && DigManager.Instance.Player != null)
            {
                Debug.Log($"[VisitorManager] 💰 离开时金币: {DigManager.Instance.Player.Gold}");
            }
            
            // 重置后台统计
            backgroundVisitorCount = 0;
            backgroundGoldEarned = 0;
            
            Debug.Log($"[VisitorManager] 🚪 离开院子场景，切换到后台运行模式");
            Debug.Log($"[VisitorManager] 后台统计已重置");
            
            // 🎯 离开院子时刷新UI（确保主界面显示最新数据）
            if (UIRefreshManager.Instance != null)
            {
                UIRefreshManager.Instance.ForceRefreshAllUIs();
                
                float attraction = 0;
                int maxVisitors = GetMaxVisitorCount();
                if (DigManager.Instance != null && DigManager.Instance.Player != null)
                {
                    attraction = DigManager.Instance.Player.GetTotalAttraction();
                }
                
                Debug.Log($"[VisitorManager] ✅ 离开院子，已触发UI刷新 - 吸引力:{attraction:F0}, 访客上限:{maxVisitors}");
            }
            
            Debug.Log($"╔═══════════════════════════════════════════╗");
            Debug.Log($"║  离开院子场景完成                         ║");
            Debug.Log($"╚═══════════════════════════════════════════╝");
        }
        
        /// <summary>
        /// 🆕 等待建筑加载完成后刷新UI
        /// </summary>
        private IEnumerator RefreshUIAfterBuildingsLoaded()
        {
            // 等待1秒，确保建筑加载完成
            yield return new WaitForSeconds(1f);
            
            // 重新计算访客spawn间隔（基于最新吸引力）
            UpdateSpawnInterval();
            
            // 刷新UI
            if (UIRefreshManager.Instance != null)
            {
                UIRefreshManager.Instance.ForceRefreshAllUIs();
                
                float attraction = 0;
                int maxVisitors = GetMaxVisitorCount();
                if (DigManager.Instance != null && DigManager.Instance.Player != null)
                {
                    attraction = DigManager.Instance.Player.GetTotalAttraction();
                }
                
                Debug.Log($"[VisitorManager] ✅ 建筑加载完成，已刷新UI - 吸引力:{attraction:F0}, 访客上限:{maxVisitors}");
            }
        }
        
        /// <summary>
        /// 🆕 手动进入院子场景（兼容旧的YardSceneController）
        /// </summary>
        public void EnterYardScene()
        {
            isInYardScene = true;
            OnEnterYardScene();
        }
        
        /// <summary>
        /// 🆕 手动离开院子场景（兼容旧的YardSceneController）
        /// </summary>
        public void LeaveYardScene()
        {
            isInYardScene = false;
            OnLeaveYardScene();
        }
        
        /// <summary>
        /// 🆕 显示后台收益报告
        /// </summary>
        private void ShowBackgroundIncomeReport()
        {
            Debug.Log($"[VisitorManager] 📊 ===== 后台收益报告 =====");
            Debug.Log($"[VisitorManager] 💰 您不在时接待了 {backgroundVisitorCount} 位访客");
            Debug.Log($"[VisitorManager] 💰 共获得 {backgroundGoldEarned} 金币");
            Debug.Log($"[VisitorManager] 📊 =========================");
            
            // TODO: 触发UI显示（UniversalRewardPopup或自定义弹窗）
            // 可以在这里调用UI系统显示一个漂亮的收益弹窗
        }
        
        /// <summary>
        /// 🆕 根据后台访客数spawn NPC（渐进式）
        /// 关键：返回院子时，spawn NPC来"视觉化"当前的访客数
        /// </summary>
        private IEnumerator SpawnBackgroundVisitors()
        {
            if (!isInYardScene || npcSpawner == null)
                yield break;
            
            // 🔥 UX修复：spawn数量 = 当前访客数（因为后台模式下访客存在但没有对应的NPC）
            // 这样返回院子时会立即看到对应数量的NPC，避免"显示5/5但院子里空无一人"的问题
            int maxVisitors = GetMaxVisitorCount();
            int spawnCount = Mathf.Min(currentVisitorCount, maxVisitors); // spawn当前所有访客对应的NPC
            
            // 如果没有访客，跳过
            if (spawnCount <= 0)
            {
                Debug.Log($"[VisitorManager] ⚠️ 当前无访客，无需spawn NPC (当前访客:{currentVisitorCount}/{maxVisitors})");
                yield break;
            }
            
            Debug.Log($"[VisitorManager] 🎬 开始spawn {spawnCount} 个NPC来视觉化当前访客 (访客数:{currentVisitorCount}/{maxVisitors})...");
            
            // 🔥 关键：先将访客数重置为0，然后在spawn时重新计数
            // 这样可以确保NPC数量和访客数一致
            int originalCount = currentVisitorCount;
            currentVisitorCount = 0;
            
            // 渐进式spawn（每0.2秒spawn一个，避免卡顿）
            for (int i = 0; i < spawnCount && isInYardScene; i++)
            {
                GameObject npc = npcSpawner.SpawnNPC();
                if (npc != null)
                {
                    currentVisitorCount++;
                    var npcController = npc.GetComponent<YardNPCController_Isometric>();
                    if (npcController != null)
                    {
                        StartCoroutine(WaitForNPCDestroy(npc));
                    }
                }
                else
                {
                    Debug.LogWarning($"[VisitorManager] ⚠️ NPC spawn失败 (已spawn:{i}/{spawnCount})");
                }
                
                yield return new WaitForSeconds(0.2f);
            }
            
            Debug.Log($"[VisitorManager] ✅ 后台访客NPC spawn完成，当前访客数:{currentVisitorCount}/{maxVisitors} (原始:{originalCount})");
        }
        
        /// <summary>
        /// 计算并发放宝物收益（集成现有系统）
        /// 🆕 已统一到TreasureValueSystem_Improved
        /// </summary>
        private long GrantTreasureIncome()
        {
            if (DigManager.Instance == null || DigManager.Instance.Player == null)
            {
                return 0;
            }
            
            var player = DigManager.Instance.Player;
            
            // 新系统不再使用访客模式，这个方法已废弃
            // 返回0表示访客系统已禁用
            float finalIncome = 0f;
            
            if (finalIncome > 0f)
            {
                long roundedIncome = Mathf.RoundToInt(finalIncome);
                
                // 🎯 Debug：显示门票收益
                float attraction = player.GetTotalAttraction();
                Debug.Log($"[VisitorManager] 💰 访客入场: 门票={roundedIncome}金 (吸引力:{attraction:F0})");
                
                // 🎯 记录加金币前的金币数量
                long goldBefore = DigManager.Instance.Player.Gold;
                
                // 🎯 通过DigManager.AddGold()发放金币（会自动触发OnPlayerDataChanged事件，MainMenuUI会实时更新）
                DigManager.Instance.AddGold(roundedIncome);
                
                // 🎯 记录加金币后的金币数量
                long goldAfter = DigManager.Instance.Player.Gold;
                
                // 🎯 聚宝盆额外奖励
                GrantTreasureBowlBonus(finalIncome);
                
                // 🎯 详细日志（已禁用，避免频繁输出）
                // Debug.Log($"╔═══════════════════════════════════════════════════╗");
                // Debug.Log($"[VisitorManager] 💰 访客产金详情");
                // Debug.Log($"  - 总收益: {roundedIncome}金");
                // Debug.Log($"  - 金币前: {goldBefore}");
                // Debug.Log($"  - 金币后: {goldAfter}");
                // Debug.Log($"  - 宝物数: {treasureCount}");
                // Debug.Log($"  - {incomeDetails.ToString()}");
                // Debug.Log($"╚═══════════════════════════════════════════════════╝");
                
                return roundedIncome;
            }
            
            Debug.LogWarning("[VisitorManager] ⚠️ 展台没有宝物，访客产金为0");
            return 0;
        }
        
        /// <summary>
        /// 聚宝盆额外奖励（来自DigManager逻辑）
        /// </summary>
        private void GrantTreasureBowlBonus(float baseIncome)
        {
            float bonusRate = 0.2f; // 默认20%
            if (GameConfigManager.Instance != null && GameConfigManager.Instance.gameConfig != null)
            {
                bonusRate = GameConfigManager.Instance.gameConfig.treasureBowlBonusRate;
            }
            
            int bonusAmount = Mathf.RoundToInt(baseIncome * bonusRate);
            
            if (bonusAmount > 0 && DigManager.Instance != null && DigManager.Instance.Player != null)
            {
                DigManager.Instance.Player.AddToTreasureBowl(bonusAmount);
                // Debug.Log($"[VisitorManager] 🏺 聚宝盆额外奖励:{bonusAmount}");
            }
        }
        
        /// <summary>
        /// 更新玩家数据统计
        /// </summary>
        private void UpdatePlayerData(long goldEarned)
        {
            if (DigManager.Instance == null || DigManager.Instance.Player == null) return;
            
            var player = DigManager.Instance.Player;
            player.TotalVisitorsReceived++;
            player.TotalGoldFromVisitors += goldEarned;
            
            DigManager.Instance.SavePlayerData();
        }
        
        /// <summary>
        /// 更新spawn间隔（基于建筑吸引力）
        /// 公式：max(minInterval, baseInterval * (1 - attraction * coeff))
        /// 例子：
        /// - 吸引力0: 间隔=5秒
        /// - 吸引力100: 间隔=5*(1-100*0.002)=4秒
        /// - 吸引力400: 间隔=5*(1-400*0.002)=1秒（达到下限）
        /// </summary>
        public void UpdateSpawnInterval()
        {
            if (DigManager.Instance == null || DigManager.Instance.Player == null)
            {
                currentSpawnInterval = baseSpawnInterval;
                return;
            }
            
            // 🎯 获取总吸引力
            float totalAttraction = DigManager.Instance.Player.GetTotalAttraction();
            
            // 🎯 新公式：基础间隔 * (1 - 吸引力 * 系数)
            float intervalMultiplier = 1f - (totalAttraction * attractionIntervalCoeff);
            intervalMultiplier = Mathf.Max(0.2f, intervalMultiplier);  // 至少保留20%
            currentSpawnInterval = baseSpawnInterval * intervalMultiplier;
            currentSpawnInterval = Mathf.Max(minSpawnInterval, currentSpawnInterval);
            
            Debug.Log($"[VisitorManager] 📊 更新spawn间隔: 吸引力={totalAttraction:F0}, 间隔={currentSpawnInterval:F1}秒");
        }
        
        /// <summary>
        /// 获取当前访客数量
        /// </summary>
        public int GetCurrentVisitorCount()
        {
            return currentVisitorCount;
        }
        
        /// <summary>
        /// 获取累计访客数
        /// </summary>
        public int GetTotalVisitors()
        {
            return totalVisitorsSpawned;
        }
        
        /// <summary>
        /// 获取累计金币收益
        /// </summary>
        public long GetTotalGoldEarned()
        {
            return totalGoldEarned;
        }
        
        /// <summary>
        /// 获取下次spawn倒计时
        /// </summary>
        public float GetNextSpawnCountdown()
        {
            return Mathf.Max(0, currentSpawnInterval - spawnTimer);
        }
        
        /// <summary>
        /// 🆕 获取当前spawn间隔（秒）
        /// </summary>
        public float GetCurrentSpawnInterval()
        {
            return currentSpawnInterval;
        }
        
        /// <summary>
        /// 🆕 计算最大访客数（基于吸引力）
        /// 公式：baseMaxVisitors + floor(总吸引力 / attractionPerVisitor)
        /// 🎯 新模型（每2吸引力+1访客）：
        /// - 吸引力0: 上限=5
        /// - 吸引力40 (约10个凡品): 上限=5+20=25（新手一周可达）
        /// - 吸引力100: 上限=5+50=55
        /// - 吸引力400: 上限=5+200=205
        /// - 吸引力1000: 上限=5+500=505
        /// - 吸引力5000: 上限=5+2500=2505（终极配置）
        /// </summary>
        public int GetMaxVisitorCount()
        {
            if (DigManager.Instance == null || DigManager.Instance.Player == null)
            {
                return baseMaxVisitors;  // 返回基础上限
            }
            
            float totalAttraction = DigManager.Instance.Player.GetTotalAttraction();
            int bonusVisitors = Mathf.FloorToInt(totalAttraction / attractionPerVisitor);
            int maxVisitors = baseMaxVisitors + bonusVisitors;
            
            return maxVisitors;
        }
        
        /// <summary>
        /// 🆕 检查展台是否有宝物
        /// 只有展台有宝物时，访客系统才运行
        /// </summary>
        private bool HasShowcaseTreasures()
        {
            if (DigManager.Instance == null || DigManager.Instance.Player == null)
            {
                return false;
            }
            
            var showcases = DigManager.Instance.Player.Showcases;
            
            // 检查展台列表是否存在且不为空
            if (showcases == null || showcases.Count == 0)
            {
                return false;
            }
            
            // 检查是否有至少1个有效宝物
            foreach (var treasure in showcases)
            {
                if (treasure != null && treasure.Template != null)
                {
                    return true;  // 找到至少1个宝物
                }
            }
            
            return false;  // 展台上没有有效宝物
        }
        
        /// <summary>
        /// 🎉 在NPC头顶显示浮动金币特效
        /// </summary>
        private void ShowFloatingCoinText(Transform npcTransform, long goldAmount)
        {
            if (floatingCoinTextPrefab == null)
            {
                Debug.LogWarning("[VisitorManager] ⚠️ FloatingCoinText预制体未设置，无法显示金币弹出特效");
                return;
            }
            
            if (yardCanvas == null)
            {
                Debug.LogWarning("[VisitorManager] ⚠️ YardCanvas未设置，无法显示金币弹出特效");
                return;
            }
            
            if (npcTransform == null)
            {
                Debug.LogWarning("[VisitorManager] ⚠️ NPC Transform为空，无法显示金币弹出特效");
                return;
            }
            
            // 计算NPC头顶的世界坐标
            Vector3 npcHeadPosition = npcTransform.position + Vector3.up * npcHeadOffset;
            
            // 使用静态方法创建浮动金币文本
            FloatingCoinText floatingText = FloatingCoinText.Create(
                floatingCoinTextPrefab, 
                npcHeadPosition, 
                goldAmount, 
                yardCanvas
            );
            
            if (floatingText != null)
            {
                Debug.Log($"[VisitorManager] 🎉 显示浮动金币特效: +{goldAmount}金币，NPC位置:{npcTransform.position}");
            }
            else
            {
                Debug.LogError("[VisitorManager] ❌ 创建浮动金币特效失败！");
            }
        }
    }
}
