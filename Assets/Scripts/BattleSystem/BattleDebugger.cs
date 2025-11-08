using UnityEngine;

namespace BattleSystem
{
    /// <summary>
    /// 战斗数值调试器 - 帮助排查数值爆炸问题
    /// </summary>
    public static class BattleDebugger
    {
        public static void LogDetailedStats(BattleTreasureData data)
        {
            Debug.Log($"========== {data.DisplayName} 详细属性调试 ==========");
            Debug.Log($"等级={data.Level}, 品质={data.Quality}, 星级={data.Star}, 稀有度={data.Rarity}");
            Debug.Log($"---------- 基础战斗属性 ----------");
            Debug.Log($"攻击={data.Attack:F1}, 防御={data.Defense:F1}, 血量={data.MaxHP}");
            Debug.Log($"速度={data.Speed:F1}, 暴击率={data.CriticalRate*100:F1}%");
            Debug.Log($"---------- 增伤减伤系统 ----------");
            Debug.Log($"增伤={data.DamageBonus*100:F1}%, 减伤={data.DamageReduction*100:F1}%");
            Debug.Log($"---------- 破甲格挡系统 ----------");
            Debug.Log($"破甲={data.ArmorBreak*100:F1}%, 格挡={data.Block*100:F1}%");
            Debug.Log($"---------- 暴击强化系统 ----------");
            Debug.Log($"暴击倍率={data.CriticalDamage:F2}x");
            Debug.Log($"强化暴伤={data.CritDamageBonus*100:F1}%, 弱化暴伤={data.CritDamageReduction*100:F1}%");
            Debug.Log($"---------- 连击系统 ----------");
            Debug.Log($"连击率={data.ComboRate*100:F1}%, 抗连={data.ComboResist*100:F1}%");
            Debug.Log($"=======================================");
        }
        
        public static void LogDamageBreakdown(string attackerName, string defenderName, 
            float baseDamage, float attackerBonus, float defenderReduction, 
            float armorBreak, float block, bool isCrit, float critMult, int finalDamage)
        {
            Debug.Log($"========== 伤害计算详解 ==========");
            Debug.Log($"{attackerName} → {defenderName}");
            Debug.Log($"步骤1: 基础伤害（攻击-防御）= {baseDamage:F1}");
            Debug.Log($"步骤2: 实际增伤（格挡后）= {attackerBonus*100:F1}%");
            Debug.Log($"步骤3: 实际减伤（破甲后）= {defenderReduction*100:F1}%");
            Debug.Log($"步骤4: 增减伤后伤害 = {baseDamage:F1} × (1+{attackerBonus*100:F0}%-{defenderReduction*100:F0}%) = {baseDamage * (1+attackerBonus-defenderReduction):F1}");
            
            if (isCrit)
            {
                Debug.Log($"步骤5: 暴击！× {critMult:F2} = {baseDamage * (1+attackerBonus-defenderReduction) * critMult:F1}");
            }
            
            Debug.Log($"步骤最终: 最终伤害（波动后）= {finalDamage}");
            Debug.Log($"=======================================");
        }
    }
}

