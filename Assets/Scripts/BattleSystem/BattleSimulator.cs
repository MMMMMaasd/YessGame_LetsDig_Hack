using UnityEngine;
using System.Collections.Generic;

namespace BattleSystem
{
    /// <summary>
    /// 战斗模拟器：快速计算战斗结果，用于跳过战斗功能
    /// </summary>
    public static class BattleSimulator
    {
        /// <summary>
        /// 模拟战斗，返回预测的胜利方
        /// </summary>
        /// <param name="playerTeam">玩家队伍</param>
        /// <param name="enemyTeam">敌人队伍</param>
        /// <param name="maxSimulationRounds">最大模拟回合数（防止无限循环）</param>
        /// <returns>true = 玩家胜利，false = 敌人胜利</returns>
        public static bool SimulateBattle(
            List<BattleTreasureData> playerTeam, 
            List<BattleTreasureData> enemyTeam,
            int maxSimulationRounds = 100)
        {
            Debug.Log("[BattleSimulator] 🎲 开始模拟战斗...");
            
            // 复制数据，避免修改原始战斗数据
            var playerTeamCopy = CopyTeam(playerTeam);
            var enemyTeamCopy = CopyTeam(enemyTeam);
            
            int roundCount = 0;
            
            // 模拟战斗循环
            while (roundCount < maxSimulationRounds)
            {
                roundCount++;
                
                // 检查胜负
                bool playerHasAlive = HasAliveUnit(playerTeamCopy);
                bool enemyHasAlive = HasAliveUnit(enemyTeamCopy);
                
                if (!playerHasAlive)
                {
                    Debug.Log($"[BattleSimulator] 模拟{roundCount}回合后，敌人胜利");
                    return false;
                }
                
                if (!enemyHasAlive)
                {
                    Debug.Log($"[BattleSimulator] 模拟{roundCount}回合后，玩家胜利");
                    return true;
                }
                
                // 获取行动顺序
                var actionOrder = GetActionOrder(playerTeamCopy, enemyTeamCopy);
                
                // 执行回合
                foreach (var unit in actionOrder)
                {
                    if (unit.IsDead) continue;
                    
                    // 选择目标并攻击
                    BattleTreasureData target = SelectTarget(unit, playerTeamCopy, enemyTeamCopy);
                    if (target != null && !target.IsDead)
                    {
                        SimulateAttack(unit, target);
                    }
                    
                    // 每次攻击后检查胜负
                    if (!HasAliveUnit(playerTeamCopy))
                    {
                        Debug.Log($"[BattleSimulator] 模拟{roundCount}回合后，敌人胜利");
                        return false;
                    }
                    if (!HasAliveUnit(enemyTeamCopy))
                    {
                        Debug.Log($"[BattleSimulator] 模拟{roundCount}回合后，玩家胜利");
                        return true;
                    }
                }
            }
            
            // 超过最大回合数，比较当前血量
            Debug.LogWarning($"[BattleSimulator] 模拟达到最大回合数({maxSimulationRounds})，根据剩余血量判定");
            return CompareRemainingHP(playerTeamCopy, enemyTeamCopy);
        }
        
        /// <summary>
        /// 复制队伍数据
        /// </summary>
        private static List<BattleTreasureData> CopyTeam(List<BattleTreasureData> original)
        {
            var copy = new List<BattleTreasureData>();
            foreach (var unit in original)
            {
                copy.Add(CopyUnit(unit));
            }
            return copy;
        }
        
        /// <summary>
        /// 复制单个单位数据
        /// </summary>
        private static BattleTreasureData CopyUnit(BattleTreasureData original)
        {
            // 创建一个浅拷贝用于模拟
            var copy = new BattleTreasureData();
            copy.DisplayName = original.DisplayName;
            copy.MaxHP = original.MaxHP;
            copy.CurrentHP = original.CurrentHP;
            copy.Attack = original.Attack;
            copy.Defense = original.Defense;
            copy.CriticalRate = original.CriticalRate;
            copy.CriticalDamage = original.CriticalDamage;
            copy.DodgeRate = original.DodgeRate;
            copy.Speed = original.Speed;
            copy.ActionDelay = original.ActionDelay;
            copy.IsDead = original.IsDead;
            // ⭐ 不需要复制IsPlayerSide，通过队伍列表判断
            
            return copy;
        }
        
        /// <summary>
        /// 检查队伍是否有存活单位
        /// </summary>
        private static bool HasAliveUnit(List<BattleTreasureData> team)
        {
            foreach (var unit in team)
            {
                if (!unit.IsDead)
                    return true;
            }
            return false;
        }
        
        /// <summary>
        /// 获取行动顺序（按速度排序）
        /// </summary>
        private static List<BattleTreasureData> GetActionOrder(
            List<BattleTreasureData> playerTeam, 
            List<BattleTreasureData> enemyTeam)
        {
            var allUnits = new List<BattleTreasureData>();
            allUnits.AddRange(playerTeam);
            allUnits.AddRange(enemyTeam);
            
            // 按速度降序排序
            allUnits.Sort((a, b) => b.Speed.CompareTo(a.Speed));
            
            return allUnits;
        }
        
        /// <summary>
        /// 选择目标
        /// </summary>
        private static BattleTreasureData SelectTarget(
            BattleTreasureData attacker, 
            List<BattleTreasureData> playerTeam, 
            List<BattleTreasureData> enemyTeam)
        {
            // ⭐ 判断攻击者属于哪个队伍，选择对方队伍作为目标
            bool attackerIsPlayer = playerTeam.Contains(attacker);
            List<BattleTreasureData> targetTeam = attackerIsPlayer ? enemyTeam : playerTeam;
            
            foreach (var unit in targetTeam)
            {
                if (!unit.IsDead)
                    return unit;
            }
            
            return null;
        }
        
        /// <summary>
        /// 模拟攻击（简化版，不考虑技能）
        /// </summary>
        private static void SimulateAttack(BattleTreasureData attacker, BattleTreasureData defender)
        {
            // 闪避判定
            if (Random.value < defender.DodgeRate)
            {
                return; // 闪避成功，不造成伤害
            }
            
            // 计算基础伤害
            float baseDamage = attacker.Attack;
            
            // 暴击判定
            bool isCritical = Random.value < attacker.CriticalRate;
            if (isCritical)
            {
                baseDamage *= attacker.CriticalDamage;
            }
            
            // 应用防御减伤
            float damageReduction = defender.Defense / (defender.Defense + 100f);
            float finalDamage = baseDamage * (1 - damageReduction);
            
            // 伤害波动（±10%）
            float damageVariance = Random.Range(0.9f, 1.1f);
            finalDamage *= damageVariance;
            
            // 应用伤害
            int damage = Mathf.Max(1, Mathf.RoundToInt(finalDamage));
            defender.TakeDamage(damage);
        }
        
        /// <summary>
        /// 比较剩余血量（用于超时判定）
        /// </summary>
        private static bool CompareRemainingHP(
            List<BattleTreasureData> playerTeam, 
            List<BattleTreasureData> enemyTeam)
        {
            int playerTotalHP = 0;
            int enemyTotalHP = 0;
            
            foreach (var unit in playerTeam)
            {
                playerTotalHP += unit.CurrentHP;
            }
            
            foreach (var unit in enemyTeam)
            {
                enemyTotalHP += unit.CurrentHP;
            }
            
            Debug.Log($"[BattleSimulator] 血量对比: 玩家={playerTotalHP}, 敌人={enemyTotalHP}");
            
            return playerTotalHP > enemyTotalHP;
        }
        
        /// <summary>
        /// 🆕 预测胜率（运行多次模拟）
        /// </summary>
        /// <param name="playerTeam">玩家队伍</param>
        /// <param name="enemyTeam">敌人队伍</param>
        /// <param name="simulationCount">模拟次数</param>
        /// <returns>玩家胜率（0.0-1.0）</returns>
        public static float PredictWinRate(
            List<BattleTreasureData> playerTeam, 
            List<BattleTreasureData> enemyTeam,
            int simulationCount = 10)
        {
            int playerWins = 0;
            
            for (int i = 0; i < simulationCount; i++)
            {
                bool playerWon = SimulateBattle(playerTeam, enemyTeam, maxSimulationRounds: 50);
                if (playerWon)
                {
                    playerWins++;
                }
            }
            
            float winRate = (float)playerWins / simulationCount;
            Debug.Log($"[BattleSimulator] 模拟{simulationCount}次，玩家胜率: {winRate * 100:F1}%");
            
            return winRate;
        }
    }
}

