using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.SceneManagement;

namespace BattleSystem
{
    /// <summary>
    /// 战斗UI管理器
    /// 管理战斗界面的UI显示：血条、技能按钮、战斗日志等
    /// </summary>
    public class BattleUIManager : MonoBehaviour
    {
        [Header("==== UI引用 ====")]
        [SerializeField] private Transform playerTeamContainer;     // 玩家队伍容器（左侧）
        [SerializeField] private Transform enemyTeamContainer;      // 敌人队伍容器（右侧）
        [SerializeField] private GameObject treasureUnitPrefab;     // 宝物单位预制体
        
        [Header("==== 战斗信息UI ====")]
        [SerializeField] private TextMeshProUGUI roundText;         // 回合数文本
        [SerializeField] private TextMeshProUGUI turnInfoText;      // 当前回合信息
        [SerializeField] private ScrollRect battleLogScrollRect;    // 战斗日志滚动区域
        [SerializeField] private TextMeshProUGUI battleLogText;     // 战斗日志文本
        
        [Header("==== 战斗结果UI ====")]
        [SerializeField] private GameObject battleResultPanel;      // 战斗结果面板
        [SerializeField] private TextMeshProUGUI resultTitleText;   // 结果标题（胜利/失败）
        [SerializeField] private TextMeshProUGUI resultInfoText;    // 结果详情
        [SerializeField] private Button returnButton;               // 返回按钮（战斗结束后）
        
        [Header("==== PVP战斗结果UI ====")]
        [SerializeField] private GameObject pvpResultSection;        // PVP结果区域（可选）
        [SerializeField] private TextMeshProUGUI opponentNameText;   // 对手名字
        [SerializeField] private TextMeshProUGUI opponentRatingText; // 对手积分
        [SerializeField] private TextMeshProUGUI opponentRecordText; // 对手战绩
        [SerializeField] private TextMeshProUGUI ratingChangeText;   // 积分变化
        [SerializeField] private TextMeshProUGUI currentRatingText;  // 当前积分
        [SerializeField] private TextMeshProUGUI myRecordText;       // 我的战绩
        [SerializeField] private TextMeshProUGUI myRankText;         // 我的排名
        
        [Header("==== 战斗中UI ====")]
        [SerializeField] private Button backButton;                 // 返回按钮（战斗进行中）
        [SerializeField] private Button skipBattleButton;           // 🆕 跳过战斗按钮（5回合后可用）
        [SerializeField] private int skipRoundThreshold = 5;        // 🆕 跳过战斗回合阈值（可调整）
        
        [Header("==== 灵魂显示 ====")]
        [SerializeField] private BattleSpiritUI battleSpiritUI;     // 灵魂显示UI
        
        // ===== 数据 =====
        private List<BattleTreasureUnit> spawnedUnits = new List<BattleTreasureUnit>();
        private int currentRound = 0;
        private List<string> battleLogs = new List<string>();
        
        // ===== PVP防重复标记和数据缓存 =====
        private bool pvpResultRecorded = false; // 防止PVP结果被重复记录
        private PVPSystem.PVPPlayerData cachedOpponent = null; // 缓存对手数据
        private int cachedRatingChange = 0; // 缓存积分变化
        private int cachedOldRating = 0; // 缓存旧积分
        private int cachedNewRating = 0; // 缓存新积分
        
        private void Start()
        {
            // 隐藏战斗结果面板
            if (battleResultPanel != null)
            {
                battleResultPanel.SetActive(false);
            }
            
            // 绑定返回按钮
            if (returnButton != null)
            {
                returnButton.onClick.AddListener(OnReturnButtonClick);
            }
            
            // 绑定战斗中的返回按钮
            if (backButton != null)
            {
                backButton.onClick.AddListener(OnBackButtonClick);
            }
            
            // 🆕 绑定跳过战斗按钮
            if (skipBattleButton != null)
            {
                skipBattleButton.onClick.AddListener(OnSkipBattleButtonClick);
                skipBattleButton.gameObject.SetActive(false); // 初始隐藏
                Debug.Log("[BattleUIManager] ✅ 跳过战斗按钮已绑定，初始隐藏");
            }
            
            // ⭐ 重置PVP防重复标记和缓存
            pvpResultRecorded = false;
            cachedOpponent = null;
            cachedRatingChange = 0;
            cachedOldRating = 0;
            cachedNewRating = 0;
            Debug.Log($"[BattleUIManager] 🔄 战斗开始，重置PVP结果记录标记和缓存");
            
            // 监听战斗事件
            if (BattleManager.Instance != null)
            {
                BattleManager.Instance.OnBattleStateChanged += OnBattleStateChanged;
                BattleManager.Instance.OnUnitTurnStart += OnUnitTurnStart;
                BattleManager.Instance.OnBattleLog += OnBattleLog;
                BattleManager.Instance.OnBattleEnd += OnBattleEnd;
            }
        }
        
        /// <summary>
        /// 创建战斗单位UI
        /// </summary>
        public void SpawnBattleUnits(List<BattleTreasureData> playerTeam, List<BattleTreasureData> enemyTeam)
        {
            Debug.Log("[BattleUIManager] 开始生成战斗单位UI");
            
            // 清空旧的单位
            ClearAllUnits();
            
            // 生成玩家队伍
            for (int i = 0; i < playerTeam.Count; i++)
            {
                SpawnUnit(playerTeam[i], playerTeamContainer, true, i);
            }
            
            // 生成敌人队伍
            for (int i = 0; i < enemyTeam.Count; i++)
            {
                SpawnUnit(enemyTeam[i], enemyTeamContainer, false, i);
            }
            
            Debug.Log($"[BattleUIManager] 单位生成完成：玩家={playerTeam.Count}，敌人={enemyTeam.Count}");
            
            // 🔥 初始化灵魂显示为Slot2的宝物（索引1）
            // 注意：需要检查playerTeam[1]和enemyTeam[1]是否为null（可能槽位2是空的）
            if (playerTeam.Count > 1 && enemyTeam.Count > 1)
            {
                if (playerTeam[1] != null && enemyTeam[1] != null)
                {
                    string playerSlot2ID = playerTeam[1].TreasureID;
                    string enemySlot2ID = enemyTeam[1].TreasureID;
                    InitializeSpiritDisplay(playerSlot2ID, enemySlot2ID);
                    Debug.Log($"[BattleUIManager] 灵魂显示初始化: Player={playerSlot2ID}, Enemy={enemySlot2ID}");
                }
                else
                {
                    Debug.LogWarning($"[BattleUIManager] Slot2的宝物为空，跳过灵魂显示初始化");
                }
            }
            else
            {
                Debug.Log($"[BattleUIManager] 队伍宝物数量不足2个，跳过灵魂显示初始化");
            }
        }
        
    /// <summary>
    /// 生成单个单位
    /// </summary>
    private void SpawnUnit(BattleTreasureData battleData, Transform container, bool isPlayerSide, int index)
    {
        // 🎯 找到对应的Slot
        string slotName = $"{(isPlayerSide ? "Player" : "Enemy")}Slot{index + 1}";
        Transform slot = container.Find(slotName);
        
        if (slot == null)
        {
            Debug.LogError($"[BattleUIManager] ❌ 找不到Slot: {slotName}");
            return;
        }
        
        // 🆕 如果是空槽位（null），保持Slot显示为空，不生成单位
        if (battleData == null)
        {
            Debug.Log($"[BattleUIManager] 槽位{index + 1}为空，不生成单位");
            slot.gameObject.SetActive(true); // 保持slot可见但为空
            return;
        }
        
        if (treasureUnitPrefab == null)
        {
            Debug.LogError("[BattleUIManager] treasureUnitPrefab 未设置！");
            return;
        }
        
        // 🎯 生成单位到Container下（不是Slot下）
        GameObject unitObj = Instantiate(treasureUnitPrefab, container);
        unitObj.name = $"{(isPlayerSide ? "Player" : "Enemy")}_{battleData.DisplayName}_{index}";
        
        // 🎯 设置单位位置为Slot的位置
        RectTransform unitRect = unitObj.GetComponent<RectTransform>();
        RectTransform slotRect = slot.GetComponent<RectTransform>();
        
        if (unitRect != null && slotRect != null)
        {
            unitRect.anchoredPosition = slotRect.anchoredPosition;
            unitRect.sizeDelta = slotRect.sizeDelta; // 也复制大小
            Debug.Log($"[BattleUIManager] ✅ {unitObj.name} 位置设置为: {unitRect.anchoredPosition}");
        }
        
        // 🎯 隐藏Slot（因为被真实单位替换了）
        slot.gameObject.SetActive(false);
        
        BattleTreasureUnit unit = unitObj.GetComponent<BattleTreasureUnit>();
        if (unit != null)
        {
            unit.Initialize(battleData, isPlayerSide);
            spawnedUnits.Add(unit);
            
            // 注册到BattleManager
            if (BattleManager.Instance != null)
            {
                BattleManager.Instance.RegisterUnit(unit, isPlayerSide);
            }
        }
        else
        {
            Debug.LogError("[BattleUIManager] treasureUnitPrefab 上没有BattleTreasureUnit组件！");
        }
    }
        
        /// <summary>
        /// 清空所有单位
        /// </summary>
        private void ClearAllUnits()
        {
            foreach (var unit in spawnedUnits)
            {
                if (unit != null)
                {
                    Destroy(unit.gameObject);
                }
            }
            
            spawnedUnits.Clear();
        }
        
        /// <summary>
        /// 战斗状态改变
        /// </summary>
        private void OnBattleStateChanged(BattleState newState)
        {
            switch (newState)
            {
                case BattleState.RoundStart:
                    currentRound++;
                    UpdateRoundText();
                    break;
            }
        }
        
        /// <summary>
        /// 单位回合开始
        /// </summary>
        private void OnUnitTurnStart(BattleTreasureUnit unit)
        {
            if (turnInfoText != null)
            {
                turnInfoText.text = $"{unit.BattleData.DisplayName} 的回合";
            }
        }
        
        /// <summary>
        /// 更新回合数文本
        /// </summary>
        private void UpdateRoundText()
        {
            if (roundText != null)
            {
                roundText.text = $"第 {currentRound} 回合";
            }
            
            // 🆕 达到阈值后显示跳过战斗按钮
            if (skipBattleButton != null && currentRound >= skipRoundThreshold && !skipBattleButton.gameObject.activeSelf)
            {
                skipBattleButton.gameObject.SetActive(true);
                Debug.Log($"[BattleUIManager] ⏭️ 第{skipRoundThreshold}回合，跳过战斗按钮已显示");
            }
        }
        
        /// <summary>
        /// 战斗日志
        /// </summary>
        private void OnBattleLog(string message)
        {
            battleLogs.Add(message);
            
            if (battleLogText != null)
            {
                battleLogText.text = string.Join("\n", battleLogs);
                
                // 滚动到底部
                if (battleLogScrollRect != null)
                {
                    Canvas.ForceUpdateCanvases();
                    battleLogScrollRect.verticalNormalizedPosition = 0f;
                }
            }
        }
        
        /// <summary>
        /// 战斗结束
        /// </summary>
        private void OnBattleEnd(BattleResult result)
        {
            Debug.Log($"[BattleUIManager] ========== OnBattleEnd 被调用 ========== 结果: {result.ResultType}");
            
            if (battleResultPanel != null)
            {
                battleResultPanel.SetActive(true);
            }
            
            // 检查是否是PVP战斗
            bool isPVPBattle = PVPSystem.PVPBattleConnector.Instance != null && 
                              PVPSystem.PVPBattleConnector.Instance.IsPVPBattle();
            
            Debug.Log($"[BattleUIManager] 是否PVP战斗: {isPVPBattle}");
            
            int ratingChange = 0;
            PVPSystem.PVPPlayerData opponent = null;
            
            int oldRating = 0;
            int newRating = 0;
            
            // ⭐⭐⭐ 防止PVP结果被重复记录
            if (isPVPBattle && pvpResultRecorded)
            {
                Debug.Log($"[BattleUIManager] 🔄 PVP结果已记录，使用缓存数据显示UI");
                // ⭐ 使用缓存的数据显示UI（确保UI始终正确显示）
                DisplayBattleResult(result, cachedOpponent, cachedRatingChange, cachedOldRating, cachedNewRating, isPVPBattle);
                return;
            }
            
            if (isPVPBattle)
            {
                // PVP战斗：记录结果并获取积分变化
                opponent = PVPSystem.PVPBattleConnector.Instance.GetCurrentOpponent();
                bool playerWin = result.ResultType == BattleResultType.Win;
                
                if (opponent != null && PVPSystem.PVPRankingManager_V2.Instance != null)
                {
                    // 记录战斗前的积分
                    var playerData = DigManager.Instance?.Player;
                    if (playerData != null)
                    {
                        oldRating = playerData.PVPRating;
                        Debug.Log($"[BattleUIManager] 🔍 战斗前积分: {oldRating}");
                    }
                    
                    // 计算积分变化
                    ratingChange = CalculatePVPRatingChange(opponent, playerWin);
                    Debug.Log($"[BattleUIManager] 📊 计算积分变化: {ratingChange:+0;-0;0}");
                    
                    // 记录战斗结果（会自动更新玩家积分、排名、保存数据）
                    PVPSystem.PVPRankingManager_V2.Instance.RecordBattleResult(opponent, playerWin, ratingChange);
                    
                    // 记录战斗后的积分
                    if (playerData != null)
                    {
                        newRating = playerData.PVPRating;
                        Debug.Log($"[BattleUIManager] 🔍 战斗后积分: {newRating}");
                        Debug.Log($"[BattleUIManager] ✅ 积分变化确认: {oldRating} → {newRating} ({ratingChange:+0;-0;0})");
                        
                        // 立即保存玩家数据
                        if (DigManager.Instance != null)
                        {
                            DigManager.Instance.SavePlayerData();
                            Debug.Log($"[BattleUIManager] 💾 玩家数据已保存到磁盘");
                        }
                    }
                    
                    Debug.Log($"[BattleUIManager] 🎯 PVP战斗结果已记录：{(playerWin ? "胜利" : "失败")}");
                    
                    // ⭐⭐⭐ 缓存PVP数据，供后续重复调用使用
                    cachedOpponent = opponent;
                    cachedRatingChange = ratingChange;
                    cachedOldRating = oldRating;
                    cachedNewRating = newRating;
                    Debug.Log($"[BattleUIManager] 💾 PVP数据已缓存: 对手={opponent?.PlayerName}, 积分变化={ratingChange:+0;-0;0}, {oldRating}→{newRating}");
                    
                    // ⭐⭐⭐ 标记PVP结果已记录，防止重复
                    pvpResultRecorded = true;
                    Debug.Log($"[BattleUIManager] ✅ PVP结果已标记为已记录，防止重复调用");
                }
            }
            
            // 显示战斗结果UI
            DisplayBattleResult(result, opponent, ratingChange, oldRating, newRating, isPVPBattle);
        }
        
        /// <summary>
        /// 显示战斗结果UI
        /// </summary>
        private void DisplayBattleResult(BattleResult result, PVPSystem.PVPPlayerData opponent, int ratingChange, int oldRating, int newRating, bool isPVPBattle)
        {
            // 显示结果标题
            if (resultTitleText != null)
            {
                if (result.ResultType == BattleResultType.Win)
                {
                    resultTitleText.text = "<color=yellow>【 胜 利 】</color>";
                }
                else
                {
                    resultTitleText.text = "<color=red>【 失 败 】</color>";
                }
            }
            
            // 显示基础战斗信息
            if (resultInfoText != null)
            {
                resultInfoText.text = $"战斗回合数：{result.TotalRounds}\n" +
                                     $"我方幸存：{result.PlayerTeamSurvivors}\n" +
                                     $"敌方幸存：{result.EnemyTeamSurvivors}";
            }
            
            // ⭐⭐⭐ 强硬确保PVP结果区域始终激活
            if (isPVPBattle)
            {
                // ⭐ 无论opponent是否为null，只要是PVP战斗就强制激活
                if (pvpResultSection != null)
                {
                    pvpResultSection.SetActive(true);
                    Debug.Log($"[BattleUIManager] ✅ PVP结果区域已强制激活（opponent={(opponent != null ? opponent.PlayerName : "null")}）");
                }
                else
                {
                    Debug.LogError($"[BattleUIManager] ❌ pvpResultSection为null，请在Inspector中拖拽！");
                }
                
                // ⭐ 如果opponent为null，显示警告但不影响UI显示
                if (opponent == null)
                {
                    Debug.LogWarning($"[BattleUIManager] ⚠️ PVP战斗但opponent为null，可能是数据未正确缓存");
                }
                
                var playerData = DigManager.Instance?.Player;
                
                // ⭐ 对手信息（添加null检查）
                if (opponent != null)
                {
                    if (opponentNameText != null)
                    {
                        opponentNameText.text = opponent.PlayerName;
                    }
                    
                    if (opponentRatingText != null)
                    {
                        opponentRatingText.text = $"{opponent.PVPRating}";
                    }
                    
                    if (opponentRecordText != null)
                    {
                        opponentRecordText.text = $"{opponent.Wins}胜/{opponent.Losses}负";
                    }
                }
                else
                {
                    // opponent为null时显示占位符
                    if (opponentNameText != null) opponentNameText.text = "未知对手";
                    if (opponentRatingText != null) opponentRatingText.text = "---";
                    if (opponentRecordText != null) opponentRecordText.text = "---";
                }
                
                // 积分变化（显示"旧值 → 新值 (变化)"）
                if (ratingChangeText != null)
                {
                    if (result.ResultType == BattleResultType.Win)
                    {
                        ratingChangeText.text = $"{oldRating} → {newRating} <color=green>(+{ratingChange})</color>";
                        ratingChangeText.color = Color.white; // 主体文字白色
                    }
                    else
                    {
                        ratingChangeText.text = $"{oldRating} → {newRating} <color=red>({ratingChange})</color>";
                        ratingChangeText.color = Color.white; // 主体文字白色
                    }
                }
                
                // 当前玩家状态
                if (playerData != null)
                {
                    if (currentRatingText != null)
                    {
                        currentRatingText.text = $"{playerData.PVPRating}";
                    }
                    
                    if (myRecordText != null)
                    {
                        myRecordText.text = $"{playerData.PVPWins}胜/{playerData.PVPLosses}负";
                    }
                    
                    // 显示排名
                    if (myRankText != null && PVPSystem.PVPRankingManager_V2.Instance != null)
                    {
                        var localPlayerData = PVPSystem.PVPRankingManager_V2.Instance.GetLocalPlayerData();
                        if (localPlayerData != null)
                        {
                            string rankDisplay = localPlayerData.Rank > 0 ? $"#{localPlayerData.Rank}" : "未上榜";
                            myRankText.text = rankDisplay;
                        }
                    }
                }
                
                Debug.Log($"[BattleUIManager] 📊 PVP战斗详情：");
                if (opponent != null)
                {
                    Debug.Log($"   对手: {opponent.PlayerName} ({opponent.PVPRating}分)");
                }
                else
                {
                    Debug.Log($"   对手: null（可能是重复调用使用了错误的数据）");
                }
                Debug.Log($"   结果: {(result.ResultType == BattleResultType.Win ? "胜利" : "失败")}");
                Debug.Log($"   积分变化: {ratingChange:+0;-0;0}");
                if (playerData != null)
                {
                    Debug.Log($"   当前积分: {playerData.PVPRating}");
                    Debug.Log($"   战绩: {playerData.PVPWins}胜/{playerData.PVPLosses}负");
                }
            }
            else
            {
                // 非PVP战斗，隐藏PVP结果区域
                if (pvpResultSection != null)
                {
                    pvpResultSection.SetActive(false);
                }
            }
        }
        
        /// <summary>
        /// 计算PVP战斗积分变化
        /// </summary>
        private int CalculatePVPRatingChange(PVPSystem.PVPPlayerData opponent, bool playerWin)
        {
            var playerData = DigManager.Instance?.Player;
            if (playerData == null || opponent == null)
            {
                return 0;
            }
            
            int playerRating = playerData.PVPRating;
            int opponentRating = opponent.PVPRating;
            
            // 基础分数变化
            int baseChange = 30;
            
            // 根据双方积分差距调整
            int ratingDiff = opponentRating - playerRating;
            
            if (playerWin)
            {
                // 胜利：战胜高分对手获得更多积分
                if (ratingDiff > 0)
                {
                    // 对手分数更高
                    baseChange += Mathf.Min(ratingDiff / 10, 20); // 最多额外+20
                }
                else
                {
                    // 对手分数更低
                    baseChange = Mathf.Max(baseChange + ratingDiff / 10, 10); // 最少+10
                }
                return baseChange;
            }
            else
            {
                // 失败：输给低分对手扣更多积分
                baseChange = -15; // 基础扣分
                
                if (ratingDiff < 0)
                {
                    // 对手分数更低
                    baseChange += Mathf.Max(ratingDiff / 10, -15); // 最多额外扣15
                }
                else
                {
                    // 对手分数更高
                    baseChange = Mathf.Min(baseChange - ratingDiff / 20, -5); // 最少扣5
                }
                
                return baseChange;
            }
        }
        
        /// <summary>
        /// 返回按钮点击（战斗结束后）
        /// </summary>
        private void OnReturnButtonClick()
        {
            Debug.Log("[BattleUIManager] 返回主界面");
            
            // 如果是PVP战斗，标记已结束
            if (PVPSystem.PVPBattleConnector.Instance != null && 
                PVPSystem.PVPBattleConnector.Instance.IsPVPBattle())
            {
                PVPSystem.PVPBattleConnector.Instance.EndPVPBattle();
                Debug.Log("[BattleUIManager] PVP战斗已结束，返回后将打开PVP界面");
            }
            
            // 加载主界面场景
            SceneManager.LoadScene("主界面");
        }
        
        /// <summary>
        /// Back按钮点击（战斗进行中）
        /// </summary>
        private void OnBackButtonClick()
        {
            Debug.Log("[BattleUIManager] 战斗中返回主界面");
            
            // 加载主界面场景
            SceneManager.LoadScene("主界面");
        }
        
        /// <summary>
        /// 🆕 跳过战斗按钮点击
        /// </summary>
        private void OnSkipBattleButtonClick()
        {
            Debug.Log("[BattleUIManager] ⏭️ 玩家点击跳过战斗按钮");
            
            if (BattleManager.Instance != null)
            {
                // 隐藏跳过按钮（防止重复点击）
                if (skipBattleButton != null)
                {
                    skipBattleButton.gameObject.SetActive(false);
                }
                
                // 调用BattleManager的跳过战斗方法
                BattleManager.Instance.SkipBattle();
            }
            else
            {
                Debug.LogError("[BattleUIManager] ❌ BattleManager.Instance为空，无法跳过战斗");
            }
        }
        
        /// <summary>
        /// 初始化灵魂显示（设置默认灵魂为Slot2的宝物）
        /// </summary>
        public void InitializeSpiritDisplay(string playerSlot2TreasureID, string enemySlot2TreasureID)
        {
            if (battleSpiritUI != null)
            {
                battleSpiritUI.InitializeDefaultSpirits(playerSlot2TreasureID, enemySlot2TreasureID);
            }
            else
            {
                Debug.LogWarning("[BattleUIManager] ⚠️ battleSpiritUI 未设置！");
            }
        }
        
        /// <summary>
        /// 切换灵魂显示（在宝物行动开始时调用，不抖动）
        /// </summary>
        public void SwitchTreasureSpirit(string treasureID, bool isPlayerSide)
        {
            if (battleSpiritUI != null)
            {
                battleSpiritUI.SwitchSpirit(treasureID, isPlayerSide, false); // 不抖动
            }
            else
            {
                Debug.LogWarning("[BattleUIManager] ⚠️ battleSpiritUI 未设置！");
            }
        }
        
        /// <summary>
        /// 播放灵魂抖动特效（在宝物攻击时调用）
        /// </summary>
        public void PlaySpiritShakeEffect(bool isPlayerSide)
        {
            if (battleSpiritUI != null)
            {
                battleSpiritUI.PlayShakeEffect(isPlayerSide);
            }
        }
        
        /// <summary>
        /// 恢复默认灵魂显示
        /// </summary>
        public void RestoreDefaultSpirit(bool isPlayerSide)
        {
            if (battleSpiritUI != null)
            {
                battleSpiritUI.RestoreDefaultSpirit(isPlayerSide);
            }
        }
        
        private void OnDestroy()
        {
            // 取消事件监听
            if (BattleManager.Instance != null)
            {
                BattleManager.Instance.OnBattleStateChanged -= OnBattleStateChanged;
                BattleManager.Instance.OnUnitTurnStart -= OnUnitTurnStart;
                BattleManager.Instance.OnBattleLog -= OnBattleLog;
                BattleManager.Instance.OnBattleEnd -= OnBattleEnd;
            }
        }
    }
}


