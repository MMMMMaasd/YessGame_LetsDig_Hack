using UnityEngine;

namespace BattleSystem
{
    /// <summary>
    /// 战斗计算器：计算伤害、暴击、闪避等战斗逻辑
    /// </summary>
    public static class BattleCalculator
    {
        /// <summary>
        /// 计算攻击结果（融合《寻道大千》的增伤减伤系统）
        /// </summary>
        /// <param name="attacker">攻击者</param>
        /// <param name="defender">防御者</param>
        /// <returns>攻击结果</returns>
        public static AttackResult CalculateAttack(BattleTreasureData attacker, BattleTreasureData defender)
        {
            var result = new AttackResult
            {
                Attacker = attacker.DisplayName,
                Defender = defender.DisplayName
            };
            
            // 1️⃣ 闪避判定
            if (RollDodge(defender.DodgeRate))
            {
                result.IsDodged = true;
                result.Damage = 0;
                Debug.Log($"[BattleCalculator] ⚡ {defender.DisplayName} 闪避了攻击！");
                return result;
            }
            
            // 2️⃣ 暴击判定
            result.IsCritical = RollCritical(attacker.CriticalRate);
            
            // 3️⃣ 计算基础伤害（攻击力 - 防御力）
            float baseDamage = Mathf.Max(1f, attacker.Attack - defender.Defense);
            
            // 4️⃣ 🆕 应用破甲格挡系统（来自《寻道大千》）
            float armorBreakCoeff = CalculateArmorBreakCoeff(attacker.ArmorBreak, defender.ArmorBreakResist);
            float blockCoeff = CalculateBlockCoeff(defender.Block, attacker.BlockResist);
            
            // 🆕 计算实际增减伤
            float attackerRealDamageBonus = attacker.DamageBonus * (1 - blockCoeff);  // 被敌方格挡削弱
            float defenderRealDamageReduction = defender.DamageReduction * (1 - armorBreakCoeff); // 被我方破甲削弱
            
            // 🆕 应用增减伤系统
            float damageMultiplier = 1 + attackerRealDamageBonus - defenderRealDamageReduction;
            damageMultiplier = Mathf.Max(0.1f, damageMultiplier); // 最少造成10%伤害
            
            float finalDamage = baseDamage * damageMultiplier;
            
            // 5️⃣ 🆕 应用暴击强化系统（来自《寻道大千》）
            if (result.IsCritical)
            {
                // 基础暴击倍率1.5 + 强化暴伤 - 弱化暴伤
                float baseCritMultiplier = 1.5f;
                float finalCritMultiplier = baseCritMultiplier + attacker.CritDamageBonus - defender.CritDamageReduction;
                
                // 限制暴击倍率范围（1.2-3.0倍）
                finalCritMultiplier = Mathf.Clamp(finalCritMultiplier, 1.2f, 3.0f);
                
                finalDamage *= finalCritMultiplier;
                
                Debug.Log($"[BattleCalculator] 💥 暴击！倍率={finalCritMultiplier:F2}x " +
                         $"(基础1.5 + 强化{attacker.CritDamageBonus*100:F0}% - 弱化{defender.CritDamageReduction*100:F0}%)");
            }
            
            // 6️⃣ 伤害波动（±10%）
            float damageVariance = Random.Range(0.9f, 1.1f);
            finalDamage *= damageVariance;
            
            // 7️⃣ 最终伤害（至少1点）
            result.Damage = Mathf.Max(1, Mathf.RoundToInt(finalDamage));
            
            // 🆕🆕🆕 详细调试日志（排查数值爆炸问题）
            BattleDebugger.LogDamageBreakdown(
                attacker.DisplayName, defender.DisplayName,
                baseDamage, attackerRealDamageBonus, defenderRealDamageReduction,
                armorBreakCoeff, blockCoeff, result.IsCritical,
                result.IsCritical ? (1.5f + attacker.CritDamageBonus - defender.CritDamageReduction) : 1.0f,
                result.Damage
            );
            
            return result;
        }
        
        /// <summary>
        /// 🆕 计算破甲系数（来自《寻道大千》）
        /// </summary>
        private static float CalculateArmorBreakCoeff(float armorBreak, float armorBreakResist)
        {
            float coeff = armorBreak - armorBreakResist;
            return Mathf.Clamp(coeff, 0f, 0.5f); // 上限50%
        }
        
        /// <summary>
        /// 🆕 计算格挡系数（来自《寻道大千》）
        /// </summary>
        private static float CalculateBlockCoeff(float block, float blockResist)
        {
            float coeff = block - blockResist;
            return Mathf.Clamp(coeff, 0f, 0.5f); // 上限50%
        }
        
        /// <summary>
        /// 计算技能攻击结果
        /// </summary>
        public static AttackResult CalculateSkillAttack(BattleTreasureData attacker, BattleTreasureData defender, BattleSkillEffect skill)
        {
            var result = CalculateAttack(attacker, defender);
            
            // 技能可能修改伤害
            switch (skill.EffectType)
            {
                case "DoubleAttack":
                    // 攻击两次会在外部处理，这里不需要特殊逻辑
                    break;
                    
                case "HeavyStrike":
                    // 重击：伤害 × (1 + Value1)
                    result.Damage = Mathf.RoundToInt(result.Damage * (1 + skill.Value1));
                    result.SkillName = skill.SkillName;
                    Debug.Log($"[BattleCalculator] 技能【{skill.SkillName}】: 伤害增强 × {1 + skill.Value1}");
                    break;
            }
            
            return result;
        }
        
        /// <summary>
        /// 闪避判定
        /// </summary>
        private static bool RollDodge(float dodgeRate)
        {
            return Random.value < dodgeRate;
        }
        
        /// <summary>
        /// 暴击判定
        /// </summary>
        private static bool RollCritical(float criticalRate)
        {
            return Random.value < criticalRate;
        }
        
        /// <summary>
        /// 计算防御减伤（业界标准公式）
        /// 公式：减伤 = 防御力 / (防御力 + K)
        /// 其中 K = 200 + 20 × (受击者等级 - 1)
        /// 
        /// 设计理念：
        /// - 防御力的收益随等级提升而递减
        /// - 防止高等级玩家的防御力过于强大
        /// 
        /// 示例：
        /// - 1级，100防御：100/(100+200) = 33%减伤
        /// - 50级，200防御：200/(200+200+20*49) = 200/1180 = 17%减伤
        /// 
        /// 注：当前暂时使用简化版本（不考虑等级），等级信息需要从BattleTreasureData中获取
        /// </summary>
        private static float CalculateDamageReduction(float defense, int defenderLevel = 1)
        {
            // ⭐⭐⭐ 业界标准公式：加入等级因素
            float K = 200f + 20f * (defenderLevel - 1);
            return defense / (defense + K);
        }
        
        /// <summary>
        /// 🆕 计算治疗量（融合《寻道大千》的强弱疗系统）
        /// </summary>
        public static int CalculateHeal(BattleTreasureData healer, BattleTreasureData target, float healPercent)
        {
            // 基础治疗量（基于治疗者的攻击力）
            int baseHeal = Mathf.RoundToInt(healer.Attack * healPercent);
            
            // 🆕 应用强弱疗效果（来自《寻道大千》）
            float healMultiplier = 1 + healer.HealBonus - target.HealReduction;
            healMultiplier = Mathf.Max(0.1f, healMultiplier); // 最少10%治疗
            
            int finalHeal = Mathf.RoundToInt(baseHeal * healMultiplier);
            
            // 不能超过最大HP
            int actualHeal = Mathf.Min(finalHeal, target.MaxHP - target.CurrentHP);
            
            Debug.Log($"[BattleCalculator] 💚 {healer.DisplayName} 治疗 {target.DisplayName}: {actualHeal}HP " +
                     $"(基础{baseHeal} × {healMultiplier:F2})");
            
            return actualHeal;
        }
        
        /// <summary>
        /// 🆕 计算连击次数（融合《寻道大千》的连击递减机制）
        /// </summary>
        public static int CalculateComboCount(BattleTreasureData attacker, BattleTreasureData defender)
        {
            float effectiveComboRate = attacker.ComboRate - defender.ComboResist;
            
            // 未超过100%，按概率触发单次连击
            if (effectiveComboRate < 1.0f)
            {
                bool hasCombo = Random.value < effectiveComboRate;
                Debug.Log($"[BattleCalculator] 🔄 连击判定: {effectiveComboRate*100:F0}% → {(hasCombo ? "触发" : "未触发")}");
                return hasCombo ? 2 : 1;
            }
            
            // 超过100%，必定触发第1次连击，后续递减
            int comboCount = 1; // 第1次攻击（正常）
            float currentProbability = 0.5f; // 第2次50%概率
            
            int maxCombo = 6; // 最多连击6次
            for (int i = 2; i <= maxCombo; i++)
            {
                if (Random.value < currentProbability)
                {
                    comboCount++;
                    currentProbability *= 0.5f; // 每次递减50%
                    Debug.Log($"[BattleCalculator] 🔄 触发第{i}次连击！概率={currentProbability*200:F1}%");
                }
                else
                {
                    break;
                }
            }
            
            Debug.Log($"[BattleCalculator] 🔄 最终连击次数: {comboCount}次");
            return comboCount;
        }
        
        /// <summary>
        /// 判断是否触发技能（基于概率）
        /// </summary>
        public static bool RollSkillTrigger(float triggerRate)
        {
            return Random.value < triggerRate;
        }
    }
    
    /// <summary>
    /// 攻击结果
    /// </summary>
    public class AttackResult
    {
        public string Attacker;         // 攻击者名称
        public string Defender;         // 防御者名称
        public int Damage;              // 伤害值
        public bool IsCritical;         // 是否暴击
        public bool IsDodged;           // 是否闪避
        public string SkillName;        // 使用的技能名称（如果有）
        
        /// <summary>
        /// 获取战斗日志文本
        /// </summary>
        public string GetLogText()
        {
            if (IsDodged)
            {
                return $"{Defender} 闪避了攻击！";
            }
            
            string logText = $"{Attacker} 攻击 {Defender}，造成 {Damage} 点伤害";
            
            if (!string.IsNullOrEmpty(SkillName))
            {
                logText = $"{Attacker} 使用【{SkillName}】攻击 {Defender}，造成 {Damage} 点伤害";
            }
            
            if (IsCritical)
            {
                logText += " <color=red>[暴击!]</color>";
            }
            
            return logText;
        }
    }
}

