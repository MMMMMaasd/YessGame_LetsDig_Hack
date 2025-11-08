using UnityEngine;

namespace BattleSystem
{
    /// <summary>
    /// 专业级战斗属性计算系统
    /// 基于业界标准设计理念：
    /// 1. 类型倍率系统（攻击型/防御型/敏捷型/平衡型/辅助型）
    /// 2. 加法公式避免指数增长
    /// 3. 软上限控制后期数值
    /// 4. 平衡等级反推系数
    /// 5. 连加/连乘原则（增益连加，减益连乘）
    /// 
    /// 设计目标：
    /// - 同品质不同类型差距：1.5-2倍 ✅
    /// - 战斗回合数：20-60回合 ✅
    /// - 类型特色鲜明 ✅
    /// </summary>
    public static class BattleStatsSystem_Professional
    {
        // ========================================
        // 核心设计参数（基于平衡等级=50级）
        // ========================================
        
        /// <summary>平衡等级：游戏主循环完成时的等级</summary>
        private const int BALANCE_LEVEL = 50;
        
        /// <summary>目标战斗回合数（单挑）</summary>
        private const int TARGET_ROUND_COUNT = 30;
        
        /// <summary>软上限：攻击力</summary>
        private const float ATTACK_SOFT_CAP = 2500f;
        
        /// <summary>软上限：防御力</summary>
        private const float DEFENSE_SOFT_CAP = 400f;
        
        /// <summary>软上限：速度</summary>
        private const float SPEED_SOFT_CAP = 200f;
        
        // ========================================
        // 一、类型倍率系统 ⭐⭐⭐⭐⭐
        // ========================================
        
        /// <summary>
        /// 获取类型在指定属性上的倍率
        /// 核心设计：不同类型在不同属性上有不同的强度
        /// </summary>
        private static float GetTypeMultiplier(BattleType type, string attribute)
        {
            switch (attribute)
            {
                case "Attack":
                    switch (type)
                    {
                        case BattleType.Attack: return 1.30f;   // 攻击型：+30%攻击
                        case BattleType.Defense: return 0.85f;  // 防御型：-15%攻击
                        case BattleType.Agile: return 1.10f;    // 敏捷型：+10%攻击
                        case BattleType.Support: return 0.90f;  // 辅助型：-10%攻击
                        case BattleType.Balanced: return 1.00f; // 平衡型：基准
                    }
                    break;
                    
                case "Defense":
                    switch (type)
                    {
                        case BattleType.Attack: return 0.85f;   // 攻击型：-15%防御
                        case BattleType.Defense: return 1.30f;  // 防御型：+30%防御
                        case BattleType.Agile: return 0.85f;    // 敏捷型：-15%防御
                        case BattleType.Support: return 1.05f;  // 辅助型：+5%防御
                        case BattleType.Balanced: return 1.00f; // 平衡型：基准
                    }
                    break;
                    
                case "HP":
                    switch (type)
                    {
                        case BattleType.Attack: return 1.00f;   // 攻击型：基准血量
                        case BattleType.Defense: return 1.30f;  // 防御型：+30%血量
                        case BattleType.Agile: return 0.70f;    // 敏捷型：-30%血量
                        case BattleType.Support: return 1.10f;  // 辅助型：+10%血量
                        case BattleType.Balanced: return 1.00f; // 平衡型：基准
                    }
                    break;
                    
                case "Speed":
                    switch (type)
                    {
                        case BattleType.Attack: return 1.00f;   // 攻击型：基准速度
                        case BattleType.Defense: return 0.85f;  // 防御型：-15%速度
                        case BattleType.Agile: return 1.30f;    // 敏捷型：+30%速度
                        case BattleType.Support: return 0.95f;  // 辅助型：-5%速度
                        case BattleType.Balanced: return 1.00f; // 平衡型：基准
                    }
                    break;
            }
            
            return 1.00f;
        }
        
        // ========================================
        // 二、血量计算 ⭐⭐⭐⭐⭐
        // ========================================
        
        /// <summary>
        /// 计算血量（应用类型倍率和价值递减）
        /// 设计理念：
        /// - 价值越高，星级影响越小
        /// - 应用类型倍率（防御型+30%，敏捷型-30%）
        /// - 使用加法公式避免爆炸性增长
        /// </summary>
        public static int CalculateMaxHP(int baseValue, int level, int quality, int star, TreasureRarity rarity, BattleType battleType)
        {
            // 基础血量 = 宝物价值
            int baseHP = TreasureMathSystem_Value.CalculateActualValue(baseValue, level, quality, star, rarity);
            
            // 应用类型倍率 ⭐⭐⭐
            float typeMultiplier = GetTypeMultiplier(battleType, "HP");
            
            // 星级价值递减系数（防止星级过度影响血量）
            float hpValueCoefficient = 1.0f / (1.0f + baseHP / 100000f);
            float starContribution = star * 0.08f * hpValueCoefficient;  // 降低星级影响（0.10→0.08）
            
            // 成长系数（加法公式） ⭐⭐⭐
            float levelGrowth = TreasureMathSystem_Value.CalculateLevelGrowth(level, quality, rarity) * 0.2f;      // 降低等级影响
            float qualityGrowth = TreasureMathSystem_Value.CalculateQualityGrowth(quality, rarity) * 0.2f; // 降低品质影响
            float starGrowthAdjusted = starContribution * TreasureMathSystem_Value.GetDiminishingFactor(star, 20);
            
            float synergyBonus = TreasureMathSystem_Value.CalculateSynergyBonus(level, quality, star, rarity) * 0.2f;
            
            // ⭐⭐⭐ 关键：使用加法公式（连加原则）
            float totalGrowth = 1.0f + (levelGrowth + qualityGrowth + starGrowthAdjusted + synergyBonus);
            
            // 应用类型倍率
            int finalHP = Mathf.RoundToInt(baseValue * GetRarityMultiplier(rarity) * totalGrowth * typeMultiplier);
            
            return Mathf.Max(1, finalHP);
        }
        
        // ========================================
        // 三、攻击力计算 ⭐⭐⭐⭐⭐
        // ========================================
        
        /// <summary>
        /// 计算攻击力（应用类型倍率和软上限）
        /// 设计理念：
        /// - 攻击型+30%，防御型-15%
        /// - 降低成长系数避免后期爆炸
        /// - 软上限控制极端情况
        /// </summary>
        public static float CalculateAttack(int level, int quality, int star, TreasureRarity rarity, BattleType battleType)
        {
            // 基础攻击力
            float baseAttack = GetBaseAttack(rarity);
            
            // 应用类型倍率 ⭐⭐⭐
            float typeMultiplier = GetTypeMultiplier(battleType, "Attack");
            baseAttack *= typeMultiplier;
            
            // 成长系数（加法公式，系数降低） ⭐⭐⭐
            float levelBonus = TreasureMathSystem_Value.CalculateLevelGrowth(level, quality, rarity) * 0.3f;      // 0.5→0.3
            float qualityBonus = TreasureMathSystem_Value.CalculateQualityGrowth(quality, rarity) * 0.3f; // 0.5→0.3
            float starBonus = star * 0.015f * TreasureMathSystem_Value.GetDiminishingFactor(star, 20);    // 0.02→0.015
            
            float synergyBonus = TreasureMathSystem_Value.CalculateSynergyBonus(level, quality, star, rarity) * 0.3f;
            
            // ⭐⭐⭐ 关键：使用加法公式（连加原则）
            float totalBonus = levelBonus + qualityBonus + starBonus + synergyBonus;
            float finalAttack = baseAttack * (1.0f + totalBonus);
            
            // ⭐⭐⭐ 软上限：攻击力超过2500后，增长减半
            if (finalAttack > ATTACK_SOFT_CAP)
            {
                float excess = finalAttack - ATTACK_SOFT_CAP;
                finalAttack = ATTACK_SOFT_CAP + (excess * 0.5f);
            }
            
            return Mathf.Max(1f, finalAttack);
        }
        
        // ========================================
        // 四、防御力计算 ⭐⭐⭐⭐⭐
        // ========================================
        
        /// <summary>
        /// 计算防御力（应用类型倍率和软上限）
        /// 设计理念：
        /// - 防御型+30%，攻击型/敏捷型-15%
        /// - 防御成长比攻击慢（系数0.25 vs 0.3）
        /// - 软上限防止极端减伤
        /// </summary>
        public static float CalculateDefense(int level, int quality, int star, TreasureRarity rarity, BattleType battleType)
        {
            // 基础防御力
            float baseDefense = GetBaseDefense(rarity);
            
            // 应用类型倍率 ⭐⭐⭐
            float typeMultiplier = GetTypeMultiplier(battleType, "Defense");
            baseDefense *= typeMultiplier;
            
            // 成长系数（加法公式，比攻击更慢） ⭐⭐⭐
            float levelBonus = TreasureMathSystem_Value.CalculateLevelGrowth(level, quality, rarity) * 0.25f;      // 防御成长更慢
            float qualityBonus = TreasureMathSystem_Value.CalculateQualityGrowth(quality, rarity) * 0.25f;
            float starBonus = star * 0.01f * TreasureMathSystem_Value.GetDiminishingFactor(star, 20);     // 0.015→0.01
            
            float synergyBonus = TreasureMathSystem_Value.CalculateSynergyBonus(level, quality, star, rarity) * 0.25f;
            
            // ⭐⭐⭐ 关键：使用加法公式（连加原则）
            float totalBonus = levelBonus + qualityBonus + starBonus + synergyBonus;
            float finalDefense = baseDefense * (1.0f + totalBonus);
            
            // ⭐⭐⭐ 软上限：防御力超过400后，增长减半
            if (finalDefense > DEFENSE_SOFT_CAP)
            {
                float excess = finalDefense - DEFENSE_SOFT_CAP;
                finalDefense = DEFENSE_SOFT_CAP + (excess * 0.5f);
            }
            
            return Mathf.Max(1f, finalDefense);
        }
        
        // ========================================
        // 五、速度计算 ⭐⭐⭐⭐⭐
        // ========================================
        
        /// <summary>
        /// 计算速度（应用类型倍率和软上限）
        /// 设计理念：
        /// - 敏捷型+30%，防御型-15%
        /// - 软上限防止速度过快
        /// </summary>
        public static float CalculateSpeed(int level, int star, TreasureRarity rarity, BattleType battleType)
        {
            // 基础速度
            float baseSpeed = GetBaseSpeed(rarity);
            
            // 应用类型倍率 ⭐⭐⭐
            float typeMultiplier = GetTypeMultiplier(battleType, "Speed");
            baseSpeed *= typeMultiplier;
            
            // 等级和星级影响（应用递减）
            float levelBonus = level * 0.3f * TreasureMathSystem_Value.GetDiminishingFactor(level, TreasureMathSystem_Value.GetLevelCap(rarity));
            float starBonus = star * 1.0f * TreasureMathSystem_Value.GetDiminishingFactor(star, 20);
            
            float rawSpeed = baseSpeed + levelBonus + starBonus;
            
            // ⭐⭐⭐ 软上限：速度超过200后，增长减半
            float finalSpeed = rawSpeed;
            if (rawSpeed > SPEED_SOFT_CAP)
            {
                float excess = rawSpeed - SPEED_SOFT_CAP;
                finalSpeed = SPEED_SOFT_CAP + (excess * 0.5f);
            }
            
            return Mathf.Max(1f, finalSpeed);
        }
        
        // ========================================
        // 六、三级属性计算 ⭐⭐⭐⭐⭐
        // ========================================
        
        /// <summary>
        /// 计算暴击率（非线性增长，带上限）
        /// </summary>
        public static float CalculateCriticalRate(int star, TreasureRarity rarity)
        {
            float baseCrit = GetBaseCriticalRate(rarity);
            
            // 非线性增长（平方根曲线）
            float starBonus = Mathf.Sqrt(star) * 0.03f;
            
            // 上限（根据稀有度）
            float critCap = GetCriticalRateCap(rarity);
            
            float finalCrit = Mathf.Min(baseCrit + starBonus, critCap);
            
            return Mathf.Clamp01(finalCrit);
        }
        
        /// <summary>
        /// 计算暴击倍率（关联品质）
        /// </summary>
        public static float CalculateCriticalDamage(int quality, TreasureRarity rarity)
        {
            float baseCritDamage = 1.5f;
            
            int qualityCap = TreasureMathSystem_Value.GetQualityCap(rarity);
            float qualityRatio = Mathf.Clamp01((float)quality / qualityCap);
            
            float rarityBonus = GetRarityCriticalDamageBonus(rarity);
            
            float finalCritDamage = baseCritDamage + (qualityRatio * rarityBonus);
            
            // 下限1.2倍，上限2.5倍
            return Mathf.Clamp(finalCritDamage, 1.2f, 2.5f);
        }
        
        /// <summary>
        /// 计算闪避率（关联速度和等级，带上限）
        /// </summary>
        public static float CalculateDodgeRate(int level, float speed, TreasureRarity rarity)
        {
            float baseDodge = GetBaseDodgeRate(rarity);
            
            // 速度影响（对数曲线）
            float speedBonus = Mathf.Log(1 + speed / 50f) * 0.05f;
            
            // 等级影响
            int levelCap = TreasureMathSystem_Value.GetLevelCap(rarity);
            float levelRatio = Mathf.Clamp01((float)level / levelCap);
            float levelBonus = levelRatio * 0.10f;
            
            // 上限（根据稀有度，最高80%）
            float dodgeCap = GetDodgeRateCap(rarity);
            
            float finalDodge = Mathf.Min(baseDodge + speedBonus + levelBonus, dodgeCap);
            
            return Mathf.Clamp01(finalDodge);
        }
        
        // ========================================
        // 七、基础属性表（根据稀有度）
        // ========================================
        
        private static float GetRarityMultiplier(TreasureRarity rarity)
        {
            switch (rarity)
            {
                case TreasureRarity.凡品: return 1.0f;
                case TreasureRarity.下品: return 1.5f;
                case TreasureRarity.中品: return 2.5f;
                case TreasureRarity.上品: return 4.0f;
                case TreasureRarity.极品: return 7.0f;
                case TreasureRarity.仙品: return 12.0f;
                case TreasureRarity.完美: return 20.0f;
                case TreasureRarity.先天: return 35.0f;
                case TreasureRarity.至宝: return 60.0f;
                default: return 1.0f;
            }
        }
        
        private static float GetBaseAttack(TreasureRarity rarity)
        {
            switch (rarity)
            {
                case TreasureRarity.凡品: return 100f;
                case TreasureRarity.下品: return 150f;
                case TreasureRarity.中品: return 220f;
                case TreasureRarity.上品: return 300f;
                case TreasureRarity.极品: return 400f;
                case TreasureRarity.仙品: return 550f;
                case TreasureRarity.完美: return 750f;
                case TreasureRarity.先天: return 1000f;
                case TreasureRarity.至宝: return 1500f;
                default: return 100f;
            }
        }
        
        private static float GetBaseDefense(TreasureRarity rarity)
        {
            switch (rarity)
            {
                case TreasureRarity.凡品: return 5f;
                case TreasureRarity.下品: return 8f;
                case TreasureRarity.中品: return 12f;
                case TreasureRarity.上品: return 18f;
                case TreasureRarity.极品: return 25f;
                case TreasureRarity.仙品: return 35f;
                case TreasureRarity.完美: return 50f;
                case TreasureRarity.先天: return 70f;
                case TreasureRarity.至宝: return 100f;
                default: return 5f;
            }
        }
        
        private static float GetBaseSpeed(TreasureRarity rarity)
        {
            switch (rarity)
            {
                case TreasureRarity.凡品: return 10f;
                case TreasureRarity.下品: return 12f;
                case TreasureRarity.中品: return 15f;
                case TreasureRarity.上品: return 18f;
                case TreasureRarity.极品: return 22f;
                case TreasureRarity.仙品: return 27f;
                case TreasureRarity.完美: return 33f;
                case TreasureRarity.先天: return 40f;
                case TreasureRarity.至宝: return 50f;
                default: return 10f;
            }
        }
        
        private static float GetBaseCriticalRate(TreasureRarity rarity)
        {
            switch (rarity)
            {
                case TreasureRarity.凡品: return 0.05f;
                case TreasureRarity.下品: return 0.08f;
                case TreasureRarity.中品: return 0.10f;
                case TreasureRarity.上品: return 0.12f;
                case TreasureRarity.极品: return 0.15f;
                case TreasureRarity.仙品: return 0.18f;
                case TreasureRarity.完美: return 0.22f;
                case TreasureRarity.先天: return 0.28f;
                case TreasureRarity.至宝: return 0.35f;
                default: return 0.05f;
            }
        }
        
        private static float GetBaseDodgeRate(TreasureRarity rarity)
        {
            switch (rarity)
            {
                case TreasureRarity.凡品: return 0.02f;
                case TreasureRarity.下品: return 0.03f;
                case TreasureRarity.中品: return 0.05f;
                case TreasureRarity.上品: return 0.07f;
                case TreasureRarity.极品: return 0.10f;
                case TreasureRarity.仙品: return 0.12f;
                case TreasureRarity.完美: return 0.15f;
                case TreasureRarity.先天: return 0.18f;
                case TreasureRarity.至宝: return 0.22f;
                default: return 0.02f;
            }
        }
        
        /// <summary>
        /// 暴击率上限（根据稀有度）
        /// </summary>
        private static float GetCriticalRateCap(TreasureRarity rarity)
        {
            switch (rarity)
            {
                case TreasureRarity.凡品: return 0.30f;
                case TreasureRarity.下品: return 0.35f;
                case TreasureRarity.中品: return 0.40f;
                case TreasureRarity.上品: return 0.45f;
                case TreasureRarity.极品: return 0.50f;
                case TreasureRarity.仙品: return 0.55f;
                case TreasureRarity.完美: return 0.60f;
                case TreasureRarity.先天: return 0.70f;
                case TreasureRarity.至宝: return 0.80f;
                default: return 0.30f;
            }
        }
        
        /// <summary>
        /// 闪避率上限（根据稀有度，最高80%）
        /// </summary>
        private static float GetDodgeRateCap(TreasureRarity rarity)
        {
            switch (rarity)
            {
                case TreasureRarity.凡品: return 0.20f;
                case TreasureRarity.下品: return 0.25f;
                case TreasureRarity.中品: return 0.30f;
                case TreasureRarity.上品: return 0.35f;
                case TreasureRarity.极品: return 0.40f;
                case TreasureRarity.仙品: return 0.45f;
                case TreasureRarity.完美: return 0.50f;
                case TreasureRarity.先天: return 0.60f;
                case TreasureRarity.至宝: return 0.80f;
                default: return 0.20f;
            }
        }
        
        /// <summary>
        /// 稀有度暴击倍率加成
        /// </summary>
        private static float GetRarityCriticalDamageBonus(TreasureRarity rarity)
        {
            switch (rarity)
            {
                case TreasureRarity.凡品: return 0.1f;
                case TreasureRarity.下品: return 0.15f;
                case TreasureRarity.中品: return 0.2f;
                case TreasureRarity.上品: return 0.3f;
                case TreasureRarity.极品: return 0.4f;
                case TreasureRarity.仙品: return 0.5f;
                case TreasureRarity.完美: return 0.7f;
                case TreasureRarity.先天: return 0.9f;
                case TreasureRarity.至宝: return 1.0f;
                default: return 0.1f;
            }
        }
        
        // ========================================
        // 八、行动延迟计算（保留原有逻辑）
        // ========================================
        
        /// <summary>
        /// 计算行动延迟（平衡速度优势）
        /// </summary>
        public static int CalculateActionDelay(float speed, int star, TreasureRarity rarity)
        {
            int baseDelay = GetBaseActionDelay(rarity);
            
            int speedReduction = Mathf.FloorToInt(Mathf.Log(1 + speed / 50f));
            int starReduction = star / 5;
            
            int totalReduction = speedReduction + starReduction;
            int finalDelay = Mathf.Max(0, baseDelay - totalReduction);
            
            // 极速宝物必须有1回合冷却
            if (speed > 100f && finalDelay == 0)
            {
                finalDelay = 1;
            }
            
            return finalDelay;
        }
        
        private static int GetBaseActionDelay(TreasureRarity rarity)
        {
            switch (rarity)
            {
                case TreasureRarity.凡品: return 3;
                case TreasureRarity.下品: return 3;
                case TreasureRarity.中品: return 2;
                case TreasureRarity.上品: return 2;
                case TreasureRarity.极品: return 1;
                case TreasureRarity.仙品: return 1;
                case TreasureRarity.完美: return 1;
                case TreasureRarity.先天: return 0;
                case TreasureRarity.至宝: return 0;
                default: return 3;
            }
        }
        
        /// <summary>
        /// 计算有效速度（考虑行动延迟）
        /// </summary>
        public static float CalculateEffectiveSpeed(float rawSpeed, int actionDelay)
        {
            return rawSpeed / (1.0f + actionDelay);
        }
    }
}
