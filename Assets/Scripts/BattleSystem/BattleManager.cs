using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using System;

namespace BattleSystem
{
    /// <summary>
    /// 战斗管理器：管理整个战斗流程
    /// 回合制战斗核心逻辑
    /// </summary>
    public class BattleManager : MonoBehaviour
    {
        public static BattleManager Instance { get; private set; }
        
        [Header("==== 战斗设置 ====")]
        [SerializeField] private bool autoPlay = false;         // 是否自动战斗
        [SerializeField] private float actionDelay = 1.0f;      // 行动间隔（秒）
        
        [Header("==== UI引用 ====")]
        [SerializeField] private BattleUIManager battleUIManager;  // 战斗UI管理器
        
        // ===== 公开属性 =====
        public BattleUIManager UIManager => battleUIManager;    // 供外部访问
        
        // ===== 队伍数据 =====
        private List<BattleTreasureUnit> playerTeam = new List<BattleTreasureUnit>();      // 玩家队伍（左侧）
        private List<BattleTreasureUnit> enemyTeam = new List<BattleTreasureUnit>();       // 敌人队伍（右侧）
        private List<BattleTreasureUnit> allUnits = new List<BattleTreasureUnit>();        // 所有单位
        
        // ===== 战斗状态 =====
        private BattleState currentState = BattleState.NotStarted;
        private BattleTreasureUnit currentActor;                // 当前行动单位
        private int currentRound = 0;                           // 当前回合数
        private Queue<BattleTreasureUnit> actionQueue = new Queue<BattleTreasureUnit>(); // 行动队列
        
        // 🆕 战斗跳过相关
        public int CurrentRound => currentRound;                // 当前回合数（只读）
        private bool battleSkipped = false;                     // 是否已跳过战斗
        
        // ===== 事件 =====
        public event Action<BattleState> OnBattleStateChanged;  // 战斗状态改变
        public event Action<BattleTreasureUnit> OnUnitTurnStart; // 单位回合开始
        public event Action<AttackResult> OnAttackExecuted;     // 攻击执行
        public event Action<BattleResult> OnBattleEnd;          // 战斗结束
        public event Action<string> OnBattleLog;                // 战斗日志
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        /// <summary>
        /// 初始化战斗
        /// </summary>
        public void InitializeBattle(List<TreasureInstance> playerTreasures, List<TreasureInstance> enemyTreasures)
        {
            Debug.Log("[BattleManager] ========== 初始化战斗 ==========");
            
            // 清空旧数据
            playerTeam.Clear();
            enemyTeam.Clear();
            allUnits.Clear();
            actionQueue.Clear();
            
            // 转换为战斗数据
            foreach (var treasure in playerTreasures)
            {
                var battleData = BattleTreasureData.FromTreasureInstance(treasure);
                if (battleData != null)
                {
                    // 这里需要实例化UI（在实际使用时会从预制体生成）
                    // 暂时只添加数据，UI实例化由外部处理
                }
            }
            
            foreach (var treasure in enemyTreasures)
            {
                var battleData = BattleTreasureData.FromTreasureInstance(treasure);
                if (battleData != null)
                {
                    // 同上
                }
            }
            
            Debug.Log($"[BattleManager] 玩家队伍: {playerTeam.Count} 个宝物");
            Debug.Log($"[BattleManager] 敌人队伍: {enemyTeam.Count} 个宝物");
        }
        
        /// <summary>
        /// 注册战斗单位（由外部UI生成后调用）
        /// </summary>
        public void RegisterUnit(BattleTreasureUnit unit, bool isPlayerSide)
        {
            if (isPlayerSide)
            {
                playerTeam.Add(unit);
            }
            else
            {
                enemyTeam.Add(unit);
            }
            
            allUnits.Add(unit);
            
            // 监听单位死亡事件
            unit.OnDeath += OnUnitDied;
            
            Debug.Log($"[BattleManager] 注册单位: {unit.BattleData.DisplayName} ({(isPlayerSide ? "玩家左" : "玩家右")}侧)");
        }
        
        /// <summary>
        /// 开始战斗
        /// </summary>
        public void StartBattle()
        {
            if (currentState != BattleState.NotStarted)
            {
                Debug.LogWarning("[BattleManager] 战斗已经开始！");
                return;
            }
            
            Debug.Log("[BattleManager] ========== 战斗开始！ ==========");
            
            ChangeState(BattleState.BattleStart);
            
            // 开始第一回合
            StartCoroutine(BattleLoop());
        }
        
        /// <summary>
        /// 战斗主循环
        /// </summary>
        private IEnumerator BattleLoop()
        {
            while (currentState != BattleState.BattleEnd)
            {
                // 开始新回合
                currentRound++;
                ChangeState(BattleState.RoundStart);
                LogBattle($"========== 第 {currentRound} 回合 ==========");
                
                yield return new WaitForSeconds(0.5f);
                
                // 生成行动队列（按速度排序）
                GenerateActionQueue();
                
                // 执行所有单位的行动
                while (actionQueue.Count > 0)
                {
                    currentActor = actionQueue.Dequeue();
                    
                    if (currentActor.BattleData.IsDead)
                    {
                        continue; // 跳过死亡单位
                    }
                    
                    // 单位回合开始
                    ChangeState(BattleState.PlayerTurn);
                    OnUnitTurnStart?.Invoke(currentActor);
                    currentActor.SetHighlight(true);
                    
                    // 🔥 切换灵魂显示（不抖动）
                    if (battleUIManager != null)
                    {
                        battleUIManager.SwitchTreasureSpirit(currentActor.BattleData.TreasureID, currentActor.IsPlayerSide);
                    }
                    
                    LogBattle($"{currentActor.BattleData.DisplayName} 的回合");
                    
                    yield return new WaitForSeconds(actionDelay);
                    
                    // 执行行动（攻击）
                    yield return StartCoroutine(ExecuteUnitAction(currentActor));
                    
                    currentActor.SetHighlight(false);
                    
                    // 🔥 攻击结束后恢复默认灵魂显示
                    if (battleUIManager != null)
                    {
                        battleUIManager.RestoreDefaultSpirit(currentActor.IsPlayerSide);
                    }
                    
                    // 检查战斗是否结束
                    if (CheckBattleEnd())
                    {
                        break;
                    }
                    
                    yield return new WaitForSeconds(actionDelay);
                }
                
                // 回合结束
                ChangeState(BattleState.RoundEnd);
                yield return new WaitForSeconds(0.5f);
                
                // 检查战斗是否结束
                if (CheckBattleEnd())
                {
                    break;
                }
            }
        }
        
        /// <summary>
        /// 生成行动队列（按速度排序）
        /// </summary>
        private void GenerateActionQueue()
        {
            actionQueue.Clear();
            
            // 获取所有存活的单位
            var aliveUnits = allUnits.Where(u => !u.BattleData.IsDead).ToList();
            
            // 按速度排序（速度高的先行动）
            aliveUnits.Sort((a, b) => b.BattleData.Speed.CompareTo(a.BattleData.Speed));
            
            // 添加到行动队列
            foreach (var unit in aliveUnits)
            {
                actionQueue.Enqueue(unit);
            }
            
            Debug.Log($"[BattleManager] 行动队列生成完成，共 {actionQueue.Count} 个单位");
        }
        
        /// <summary>
        /// 执行单位行动（融合《寻道大千》的连击系统）
        /// </summary>
        private IEnumerator ExecuteUnitAction(BattleTreasureUnit actor)
        {
            // 选择目标
            BattleTreasureUnit target = SelectTarget(actor);
            
            if (target == null)
            {
                Debug.LogWarning($"[BattleManager] {actor.BattleData.DisplayName} 没有可攻击的目标！");
                yield break;
            }
            
            // 🆕 计算连击次数（来自《寻道大千》）
            int comboCount = BattleCalculator.CalculateComboCount(actor.BattleData, target.BattleData);
            
            // 执行连击
            for (int i = 0; i < comboCount; i++)
            {
                // 检查目标是否还活着
                if (target.BattleData.IsDead)
                {
                    Debug.Log($"[BattleManager] {target.BattleData.DisplayName} 已死亡，连击中断");
                    break;
                }
                
                // 计算攻击结果
                AttackResult attackResult = BattleCalculator.CalculateAttack(actor.BattleData, target.BattleData);
                
                // 记录日志
                string comboSuffix = comboCount > 1 ? $" [连击{i+1}/{comboCount}]" : "";
                LogBattle(attackResult.GetLogText() + comboSuffix);
                OnAttackExecuted?.Invoke(attackResult);
                
                // 执行攻击动画
                bool actionComplete = false;
                actor.PerformAttack(target, attackResult, () => actionComplete = true);
                
                // 等待攻击完成
                while (!actionComplete)
                {
                    yield return null;
                }
                
                // 连击之间的短暂延迟
                if (i < comboCount - 1)
                {
                    yield return new WaitForSeconds(0.2f);
                }
            }
            
            // 🆕🆕🆕 检查是否触发治疗技能（辅助型宝物专属）
            yield return ExecuteHealSkills(actor);
            
            // 检查是否有技能效果（如攻击两次）- 技能攻击不触发连击
            if (actor.BattleData.ActiveSkills != null && actor.BattleData.ActiveSkills.Count > 0)
            {
                foreach (var skill in actor.BattleData.ActiveSkills)
                {
                    if (skill.EffectType == "DoubleAttack" && BattleCalculator.RollSkillTrigger(skill.Value1))
                    {
                        LogBattle($"{actor.BattleData.DisplayName} 触发技能【{skill.SkillName}】，再次攻击！");
                        
                        yield return new WaitForSeconds(0.3f);
                        
                        // 第二次攻击（技能攻击，不触发连击）
                        if (!target.BattleData.IsDead)
                        {
                            AttackResult secondAttack = BattleCalculator.CalculateAttack(actor.BattleData, target.BattleData);
                            LogBattle(secondAttack.GetLogText());
                            OnAttackExecuted?.Invoke(secondAttack);
                            
                            // 执行第二次攻击
                            bool actionComplete = false;
                            actor.PerformAttack(target, secondAttack, () => actionComplete = true);
                            
                            while (!actionComplete)
                            {
                                yield return null;
                            }
                        }
                        
                        break; // 只触发一次
                    }
                }
            }
        }
        
        /// <summary>
        /// 🆕 执行治疗技能（融合《寻道大千》的强弱疗系统）
        /// </summary>
        private IEnumerator ExecuteHealSkills(BattleTreasureUnit healer)
        {
            if (healer.BattleData.ActiveSkills == null || healer.BattleData.ActiveSkills.Count == 0)
                yield break;
            
            foreach (var skill in healer.BattleData.ActiveSkills)
            {
                // 判断是否为治疗技能
                if (skill.EffectType == "TeamHeal" || skill.EffectType == "AoEHeal")
                {
                    // 判定是否触发（Value2 = 触发概率）
                    if (!BattleCalculator.RollSkillTrigger(skill.Value2))
                        continue;
                    
                    // 治疗量系数（Value1 = 治疗系数）
                    float healPercent = skill.Value1;
                    
                    if (skill.EffectType == "TeamHeal")
                    {
                        // 单体治疗：治疗血量最低的队友
                        BattleTreasureUnit healTarget = SelectHealTarget(healer);
                        if (healTarget != null)
                        {
                            int healAmount = BattleCalculator.CalculateHeal(healer.BattleData, healTarget.BattleData, healPercent);
                            healTarget.BattleData.CurrentHP = Mathf.Min(healTarget.BattleData.MaxHP, healTarget.BattleData.CurrentHP + healAmount);
                            
                            LogBattle($"💚 {healer.BattleData.DisplayName} 触发【{skill.SkillName}】，治疗 {healTarget.BattleData.DisplayName} {healAmount}点生命！({healTarget.BattleData.CurrentHP}/{healTarget.BattleData.MaxHP})");
                            
                            // 播放治疗特效（简单的绿色闪光）
                            healTarget.PlayHealEffect();
                            yield return new WaitForSeconds(0.5f);
                        }
                    }
                    else if (skill.EffectType == "AoEHeal")
                    {
                        // 群体治疗：治疗所有队友
                        List<BattleTreasureUnit> allies = healer.IsPlayerSide ? playerTeam : enemyTeam;
                        int healCount = 0;
                        
                        foreach (var ally in allies)
                        {
                            if (!ally.BattleData.IsDead && ally.BattleData.CurrentHP < ally.BattleData.MaxHP)
                            {
                                int healAmount = BattleCalculator.CalculateHeal(healer.BattleData, ally.BattleData, healPercent);
                                ally.BattleData.CurrentHP = Mathf.Min(ally.BattleData.MaxHP, ally.BattleData.CurrentHP + healAmount);
                                
                                // 播放治疗特效
                                ally.PlayHealEffect();
                                healCount++;
                            }
                        }
                        
                        if (healCount > 0)
                        {
                            LogBattle($"💚💚💚 {healer.BattleData.DisplayName} 触发【{skill.SkillName}】，为全队{healCount}名成员恢复生命！");
                            yield return new WaitForSeconds(0.5f);
                        }
                    }
                    
                    break; // 每回合只触发一次治疗技能
                }
            }
        }
        
        /// <summary>
        /// 🆕 选择治疗目标（血量最低的队友）
        /// </summary>
        private BattleTreasureUnit SelectHealTarget(BattleTreasureUnit healer)
        {
            // 确定友方队伍
            List<BattleTreasureUnit> allies = healer.IsPlayerSide ? playerTeam : enemyTeam;
            
            // 筛选存活且受伤的队友
            var injuredAllies = allies.Where(a => !a.BattleData.IsDead && a.BattleData.CurrentHP < a.BattleData.MaxHP).ToList();
            
            if (injuredAllies.Count == 0)
                return null;
            
            // 选择血量最低的队友
            injuredAllies.Sort((a, b) => a.BattleData.CurrentHP.CompareTo(b.BattleData.CurrentHP));
            
            return injuredAllies[0];
        }
        
        /// <summary>
        /// 选择攻击目标（AI逻辑）
        /// </summary>
        private BattleTreasureUnit SelectTarget(BattleTreasureUnit actor)
        {
            // 确定敌方队伍
            List<BattleTreasureUnit> enemies = actor.IsPlayerSide ? enemyTeam : playerTeam;
            
            // 筛选存活的敌人
            var aliveEnemies = enemies.Where(e => !e.BattleData.IsDead).ToList();
            
            if (aliveEnemies.Count == 0)
            {
                return null;
            }
            
            // 简单AI：攻击血量最少的敌人
            aliveEnemies.Sort((a, b) => a.BattleData.CurrentHP.CompareTo(b.BattleData.CurrentHP));
            
            return aliveEnemies[0];
        }
        
        /// <summary>
        /// 单位死亡处理
        /// </summary>
        private void OnUnitDied(BattleTreasureUnit unit)
        {
            LogBattle($"{unit.BattleData.DisplayName} 已阵亡！");
            
            // 检查战斗是否结束
            CheckBattleEnd();
        }
        
        /// <summary>
        /// 检查战斗是否结束
        /// </summary>
        private bool CheckBattleEnd()
        {
            bool playerAllDead = playerTeam.All(u => u.BattleData.IsDead);
            bool enemyAllDead = enemyTeam.All(u => u.BattleData.IsDead);
            
            if (playerAllDead || enemyAllDead)
            {
                EndBattle(playerAllDead ? BattleResultType.Lose : BattleResultType.Win);
                return true;
            }
            
            return false;
        }
        
        /// <summary>
        /// 结束战斗
        /// </summary>
        private void EndBattle(BattleResultType resultType)
        {
            Debug.Log($"[BattleManager] ========== 战斗结束：{resultType} ==========");
            
            ChangeState(BattleState.BattleEnd);
            
            var result = new BattleResult
            {
                ResultType = resultType,
                TotalRounds = currentRound,
                PlayerTeamSurvivors = playerTeam.Count(u => !u.BattleData.IsDead),
                EnemyTeamSurvivors = enemyTeam.Count(u => !u.BattleData.IsDead)
            };
            
            LogBattle(resultType == BattleResultType.Win ? "【胜利】" : "【失败】");
            
            OnBattleEnd?.Invoke(result);
        }
        
        /// <summary>
        /// 改变战斗状态
        /// </summary>
        private void ChangeState(BattleState newState)
        {
            currentState = newState;
            OnBattleStateChanged?.Invoke(newState);
            Debug.Log($"[BattleManager] 战斗状态: {newState}");
        }
        
        /// <summary>
        /// 记录战斗日志
        /// </summary>
        private void LogBattle(string message)
        {
            Debug.Log($"[战斗日志] {message}");
            OnBattleLog?.Invoke(message);
        }
        
        /// <summary>
        /// 获取玩家队伍
        /// </summary>
        public List<BattleTreasureUnit> GetPlayerTeam() => playerTeam;
        
        /// <summary>
        /// 获取敌人队伍
        /// </summary>
        public List<BattleTreasureUnit> GetEnemyTeam() => enemyTeam;
        
        /// <summary>
        /// 🆕 跳过战斗（模拟计算结果）
        /// </summary>
        public void SkipBattle()
        {
            if (battleSkipped || currentState == BattleState.BattleEnd)
            {
                Debug.LogWarning("[BattleManager] 战斗已结束或已跳过，无法重复跳过");
                return;
            }
            
            Debug.Log("[BattleManager] ⏭️ 玩家选择跳过战斗，开始模拟计算...");
            
            battleSkipped = true;
            
            // 停止当前战斗协程
            StopAllCoroutines();
            
            // 获取当前战斗数据
            List<BattleTreasureData> playerTeamData = new List<BattleTreasureData>();
            List<BattleTreasureData> enemyTeamData = new List<BattleTreasureData>();
            
            foreach (var unit in playerTeam)
            {
                playerTeamData.Add(unit.BattleData);
            }
            
            foreach (var unit in enemyTeam)
            {
                enemyTeamData.Add(unit.BattleData);
            }
            
            // 模拟战斗
            bool playerWon = BattleSimulator.SimulateBattle(playerTeamData, enemyTeamData);
            
            // ⭐⭐⭐ 同步死亡状态到原始战斗单位（修复幸存者数量显示）
            if (playerWon)
            {
                // 玩家胜利 → 所有敌人死亡
                foreach (var unit in enemyTeam)
                {
                    unit.BattleData.CurrentHP = 0;
                    unit.BattleData.IsDead = true;
                }
                Debug.Log("[BattleManager] 💀 敌人全灭");
            }
            else
            {
                // 玩家失败 → 所有玩家死亡
                foreach (var unit in playerTeam)
                {
                    unit.BattleData.CurrentHP = 0;
                    unit.BattleData.IsDead = true;
                }
                Debug.Log("[BattleManager] 💀 玩家全灭");
            }
            
            // 结束战斗
            BattleResultType resultType = playerWon ? BattleResultType.Win : BattleResultType.Lose;
            EndBattle(resultType);
            
            Debug.Log($"[BattleManager] ✅ 战斗跳过完成，结果: {(playerWon ? "玩家胜利" : "敌人胜利")}");
        }
    }
    
    /// <summary>
    /// 战斗状态
    /// </summary>
    public enum BattleState
    {
        NotStarted,     // 未开始
        BattleStart,    // 战斗开始
        RoundStart,     // 回合开始
        PlayerTurn,     // 玩家回合
        EnemyTurn,      // 敌人回合
        RoundEnd,       // 回合结束
        BattleEnd       // 战斗结束
    }
    
    /// <summary>
    /// 战斗结果类型
    /// </summary>
    public enum BattleResultType
    {
        Win,        // 胜利
        Lose,       // 失败
        Draw        // 平局（暂不使用）
    }
    
    /// <summary>
    /// 战斗结果
    /// </summary>
    public class BattleResult
    {
        public BattleResultType ResultType;
        public int TotalRounds;             // 总回合数
        public int PlayerTeamSurvivors;     // 玩家队伍幸存者
        public int EnemyTeamSurvivors;      // 敌人队伍幸存者
    }
}

