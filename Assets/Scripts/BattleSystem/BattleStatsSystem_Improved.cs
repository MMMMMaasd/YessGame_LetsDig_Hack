using UnityEngine;

namespace BattleSystem
{
    /// <summary>
    /// 改进的战斗属性计算系统
    /// 解决五大核心问题：
    /// 1. 血量对星级的依赖（价值越高增长越慢）
    /// 2. 防御力受稀有度影响
    /// 3. 暴击率非线性增长（避免后期无感）
    /// 4. 暴击倍率和闪避率关联其他数值
    /// 5. 速度+行动延迟的平衡限制
    /// </summary>
    public static class BattleStatsSystem_Improved
    {
        // ========================================
        // 问题1: 血量计算优化（控制星级依赖）
        // ========================================
        
        /// <summary>
        /// 计算血量（应用价值递减系数）
        /// 设计理念：价值越高，星级的影响越小，避免后期血量爆炸
        /// </summary>
        public static int CalculateMaxHP(int baseValue, int level, int quality, int star, TreasureRarity rarity)
        {
            // 基础血量 = 宝物价值（使用改进的价值系统）
            int baseHP = TreasureMathSystem_Value.CalculateActualValue(baseValue, level, quality, star, rarity);
            
            // 🆕 星级价值递减系数（防止星级过度影响血量）
            // 公式：系数 = 1 / (1 + 价值 / 100000)
            // 效果：价值越高，星级影响越小
            float hpValueCoefficient = 1.0f / (1.0f + baseHP / 100000f);
            
            // 重新计算星级贡献（应用递减）
            float starContribution = star * 0.10f * hpValueCoefficient;
            
            // 🔧 修正后的血量 = 基础价值 × (1 + 等级增长 + 品质增长 + 星级增长×递减系数)
            float levelGrowth = TreasureMathSystem_Value.CalculateLevelGrowth(level, quality, rarity);
            float qualityGrowth = TreasureMathSystem_Value.CalculateQualityGrowth(quality, rarity);
            float starGrowthAdjusted = starContribution * TreasureMathSystem_Value.GetDiminishingFactor(star, 20);
            
            float synergyBonus = TreasureMathSystem_Value.CalculateSynergyBonus(level, quality, star, rarity);
            float totalGrowth = 1.0f + (levelGrowth + qualityGrowth + starGrowthAdjusted) * (1.0f + synergyBonus);
            
            int finalHP = Mathf.RoundToInt(baseValue * GetRarityMultiplier(rarity) * totalGrowth);
            
            return Mathf.Max(1, finalHP);
        }
        
        // ========================================
        // 问题2: 防御力受稀有度影响
        // ========================================
        
        /// <summary>
        /// 计算防御力（平衡各属性影响，与攻击力保持一致）
        /// ⭐⭐⭐ 改进：降低成长系数 + 改为加法公式
        /// </summary>
        public static float CalculateDefense(int level, int quality, int star, TreasureRarity rarity)
        {
            // 基础防御（根据稀有度）
            float baseDefense = GetBaseDefense(rarity);
            
            // ⭐ 降低各属性的影响系数（与攻击力一致）
            float levelBonus = TreasureMathSystem_Value.CalculateLevelGrowth(level, quality, rarity) * 0.5f;      // 减半
            float qualityBonus = TreasureMathSystem_Value.CalculateQualityGrowth(quality, rarity) * 0.5f; // 减半
            float starBonus = star * 0.015f * TreasureMathSystem_Value.GetDiminishingFactor(star, 20);    // 0.03→0.015（防御力成长更慢）
            
            // ⭐ 协同加成也减半
            float synergyBonus = TreasureMathSystem_Value.CalculateSynergyBonus(level, quality, star, rarity) * 0.5f;
            
            // ⭐ 改用加法公式
            float totalBonus = levelBonus + qualityBonus + starBonus + synergyBonus;
            float finalDefense = baseDefense * (1.0f + totalBonus);
            
            // ⭐ 添加软上限：防御力超过300后，增长减半
            if (finalDefense > 300f)
            {
                float excess = finalDefense - 300f;
                finalDefense = 300f + (excess * 0.5f);
            }
            
            return Mathf.Max(1f, finalDefense);
        }
        
        // ========================================
        // 问题3: 暴击率非线性增长
        // ========================================
        
        /// <summary>
        /// 计算暴击率（非线性增长，后期仍有感觉）
        /// </summary>
        public static float CalculateCriticalRate(int star, TreasureRarity rarity)
        {
            // 基础暴击率（根据稀有度）
            float baseCrit = GetBaseCriticalRate(rarity);
            
            // 🆕 星级暴击加成（非线性：使用平方根曲线）
            // 公式：暴击加成 = sqrt(星级) × 0.03
            // 效果：前期增长快，后期增长慢但仍可感知
            float starBonus = Mathf.Sqrt(star) * 0.03f;
            
            // 🆕 品阶暴击上限（避免无限暴击）
            float critCap = GetCriticalRateCap(rarity);
            
            float finalCrit = Mathf.Min(baseCrit + starBonus, critCap);
            
            return Mathf.Clamp01(finalCrit);
        }
        
        /// <summary>
        /// 获取暴击率上限（根据稀有度）
        /// </summary>
        private static float GetCriticalRateCap(TreasureRarity rarity)
        {
            switch (rarity)
            {
                case TreasureRarity.凡品: return 0.30f;  // 最高30%
                case TreasureRarity.下品: return 0.35f;  // 最高35%
                case TreasureRarity.中品: return 0.40f;  // 最高40%
                case TreasureRarity.上品: return 0.45f;  // 最高45%
                case TreasureRarity.极品: return 0.50f;  // 最高50%
                case TreasureRarity.仙品: return 0.55f;  // 最高55%
                case TreasureRarity.完美: return 0.60f;  // 最高60%
                case TreasureRarity.先天: return 0.70f;  // 最高70%
                case TreasureRarity.至宝: return 0.80f;  // 最高80%
                default: return 0.30f;
            }
        }
        
        // ========================================
        // 问题4: 暴击倍率和闪避率关联其他数值
        // ========================================
        
        /// <summary>
        /// 计算暴击倍率（关联品质）
        /// 设计理念：品质越高，暴击伤害越高
        /// </summary>
        public static float CalculateCriticalDamage(int quality, TreasureRarity rarity)
        {
            // 基础暴击倍率 1.5倍
            float baseCritDamage = 1.5f;
            
            // 🆕 品质影响暴击倍率
            // 公式：暴击倍率 = 1.5 + (品质 / 品质上限) × 稀有度加成
            int qualityCap = TreasureMathSystem_Value.GetQualityCap(rarity);
            float qualityRatio = Mathf.Clamp01((float)quality / qualityCap);
            
            // 稀有度额外暴击倍率（至宝最高+1.0倍）
            float rarityBonus = GetRarityCriticalDamageBonus(rarity);
            
            // 最终暴击倍率 = 1.5 + (品质比例 × 稀有度加成)
            float finalCritDamage = baseCritDamage + (qualityRatio * rarityBonus);
            
            return Mathf.Max(1.5f, finalCritDamage);
        }
        
        /// <summary>
        /// 获取稀有度暴击倍率加成
        /// </summary>
        private static float GetRarityCriticalDamageBonus(TreasureRarity rarity)
        {
            switch (rarity)
            {
                case TreasureRarity.凡品: return 0.1f;   // 最高1.6倍
                case TreasureRarity.下品: return 0.15f;  // 最高1.65倍
                case TreasureRarity.中品: return 0.2f;   // 最高1.7倍
                case TreasureRarity.上品: return 0.3f;   // 最高1.8倍
                case TreasureRarity.极品: return 0.4f;   // 最高1.9倍
                case TreasureRarity.仙品: return 0.5f;   // 最高2.0倍
                case TreasureRarity.完美: return 0.7f;   // 最高2.2倍
                case TreasureRarity.先天: return 0.9f;   // 最高2.4倍
                case TreasureRarity.至宝: return 1.0f;   // 最高2.5倍
                default: return 0.1f;
            }
        }
        
        /// <summary>
        /// 计算闪避率（关联速度和等级）
        /// 设计理念：速度越快，等级越高，闪避率越高
        /// </summary>
        public static float CalculateDodgeRate(int level, float speed, TreasureRarity rarity)
        {
            // 基础闪避率（根据稀有度）
            float baseDodge = GetBaseDodgeRate(rarity);
            
            // 🆕 速度影响闪避（速度越快，闪避越高）
            // 使用对数曲线，避免无限增长
            float speedBonus = Mathf.Log(1 + speed / 50f) * 0.05f; // 最高约+15%
            
            // 🆕 等级影响闪避（高等级更灵活）
            int levelCap = TreasureMathSystem_Value.GetLevelCap(rarity);
            float levelRatio = Mathf.Clamp01((float)level / levelCap);
            float levelBonus = levelRatio * 0.10f; // 最高+10%
            
            // 闪避率上限（避免无限闪避）
            float dodgeCap = GetDodgeRateCap(rarity);
            
            float finalDodge = Mathf.Min(baseDodge + speedBonus + levelBonus, dodgeCap);
            
            return Mathf.Clamp01(finalDodge);
        }
        
        /// <summary>
        /// 获取闪避率上限（根据稀有度）
        /// </summary>
        private static float GetDodgeRateCap(TreasureRarity rarity)
        {
            switch (rarity)
            {
                case TreasureRarity.凡品: return 0.20f;  // 最高20%
                case TreasureRarity.下品: return 0.25f;  // 最高25%
                case TreasureRarity.中品: return 0.30f;  // 最高30%
                case TreasureRarity.上品: return 0.35f;  // 最高35%
                case TreasureRarity.极品: return 0.40f;  // 最高40%
                case TreasureRarity.仙品: return 0.45f;  // 最高45%
                case TreasureRarity.完美: return 0.50f;  // 最高50%
                case TreasureRarity.先天: return 0.60f;  // 最高60%
                case TreasureRarity.至宝: return 0.70f;  // 最高70%
                default: return 0.20f;
            }
        }
        
        // ========================================
        // 问题5: 速度+行动延迟平衡
        // ========================================
        
        /// <summary>
        /// 计算行动延迟（平衡速度优势）
        /// 设计理念：速度快+无延迟会过强，需要trade-off
        /// </summary>
        public static int CalculateActionDelay(float speed, int star, TreasureRarity rarity)
        {
            // 🆕 基础延迟（根据稀有度，低品阶有更高延迟）
            int baseDelay = GetBaseActionDelay(rarity);
            
            // 🆕 速度减少延迟（但有下限）
            // 公式：延迟减少 = log(1 + 速度/50) 
            int speedReduction = Mathf.FloorToInt(Mathf.Log(1 + speed / 50f));
            
            // 🆕 星级减少延迟（但有限制）
            int starReduction = star / 5; // 每5星减少1延迟
            
            // 🆕 平衡机制：速度和延迟的trade-off
            // 如果速度太快且延迟太低，会受到惩罚
            int totalReduction = speedReduction + starReduction;
            int finalDelay = Mathf.Max(0, baseDelay - totalReduction);
            
            // 🔧 关键平衡：速度>100且延迟=0时，强制加1延迟（防止压倒性）
            if (speed > 100f && finalDelay == 0)
            {
                finalDelay = 1; // 极速宝物必须有1回合冷却
            }
            
            return finalDelay;
        }
        
        /// <summary>
        /// 获取基础行动延迟（根据稀有度）
        /// </summary>
        private static int GetBaseActionDelay(TreasureRarity rarity)
        {
            switch (rarity)
            {
                case TreasureRarity.凡品: return 3;  // 3回合延迟
                case TreasureRarity.下品: return 3;  // 3回合延迟
                case TreasureRarity.中品: return 2;  // 2回合延迟
                case TreasureRarity.上品: return 2;  // 2回合延迟
                case TreasureRarity.极品: return 1;  // 1回合延迟
                case TreasureRarity.仙品: return 1;  // 1回合延迟
                case TreasureRarity.完美: return 1;  // 1回合延迟
                case TreasureRarity.先天: return 0;  // 无延迟
                case TreasureRarity.至宝: return 0;  // 无延迟
                default: return 3;
            }
        }
        
        /// <summary>
        /// 🆕 计算有效速度（考虑行动延迟的影响）
        /// 用于判断实际战斗优势
        /// </summary>
        public static float CalculateEffectiveSpeed(float rawSpeed, int actionDelay)
        {
            // 有效速度 = 原始速度 / (1 + 延迟)
            // 例如：速度100，延迟1 → 有效速度 = 100/2 = 50
            return rawSpeed / (1.0f + actionDelay);
        }
        
        // ========================================
        // 攻击力计算（保持原有逻辑，添加协同）
        // ========================================
        
        /// <summary>
        /// 计算攻击力（平衡各属性影响，避免差距过大）
        /// ⭐⭐⭐ 改进：降低成长系数 + 添加软上限 + 改为加法公式
        /// </summary>
        public static float CalculateAttack(int level, int quality, int star, TreasureRarity rarity)
        {
            float baseAttack = GetBaseAttack(rarity);
            
            // ⭐ 降低各属性的影响系数（避免乘法导致爆炸性增长）
            float levelBonus = TreasureMathSystem_Value.CalculateLevelGrowth(level, quality, rarity) * 0.5f;      // 减半
            float qualityBonus = TreasureMathSystem_Value.CalculateQualityGrowth(quality, rarity) * 0.5f; // 减半
            float starBonus = star * 0.02f * TreasureMathSystem_Value.GetDiminishingFactor(star, 20);     // 0.05→0.02
            
            // ⭐ 协同加成也减半
            float synergyBonus = TreasureMathSystem_Value.CalculateSynergyBonus(level, quality, star, rarity) * 0.5f;
            
            // ⭐ 改用加法公式（而非乘法），避免爆炸性增长
            float totalBonus = levelBonus + qualityBonus + starBonus + synergyBonus;
            float finalAttack = baseAttack * (1.0f + totalBonus);
            
            // ⭐ 添加软上限：攻击力超过2000后，增长减半
            if (finalAttack > 2000f)
            {
                float excess = finalAttack - 2000f;
                finalAttack = 2000f + (excess * 0.5f);
            }
            
            return Mathf.Max(1f, finalAttack);
        }
        
        // ========================================
        // 速度计算（添加上限）
        // ========================================
        
        /// <summary>
        /// 计算速度（添加软上限，避免过快）
        /// </summary>
        public static float CalculateSpeed(int level, int star, TreasureRarity rarity)
        {
            float baseSpeed = GetBaseSpeed(rarity);
            
            // 等级和星级影响（应用递减）
            float levelBonus = level * 0.3f * TreasureMathSystem_Value.GetDiminishingFactor(level, TreasureMathSystem_Value.GetLevelCap(rarity));
            float starBonus = star * 1.0f * TreasureMathSystem_Value.GetDiminishingFactor(star, 20);
            
            float rawSpeed = baseSpeed + levelBonus + starBonus;
            
            // 🆕 软上限：速度超过150后增长变慢
            float finalSpeed = rawSpeed;
            if (rawSpeed > 150f)
            {
                // 超过150的部分按50%计算
                finalSpeed = 150f + (rawSpeed - 150f) * 0.5f;
            }
            
            return Mathf.Max(1f, finalSpeed);
        }
        
        // ========================================
        // 辅助方法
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
            // ⭐⭐⭐ 提升10倍，解决攻击力过低导致战斗冗长的问题
            // 目标：确保战斗在10-30回合内结束
            switch (rarity)
            {
                case TreasureRarity.凡品: return 100f;   // 原10f → 100f
                case TreasureRarity.下品: return 150f;   // 原15f → 150f
                case TreasureRarity.中品: return 220f;   // 原22f → 220f
                case TreasureRarity.上品: return 300f;   // 原30f → 300f
                case TreasureRarity.极品: return 400f;   // 原40f → 400f
                case TreasureRarity.仙品: return 550f;   // 原55f → 550f
                case TreasureRarity.完美: return 750f;   // 原75f → 750f
                case TreasureRarity.先天: return 1000f;  // 原100f → 1000f
                case TreasureRarity.至宝: return 1500f;  // 原150f → 1500f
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
    }
}
