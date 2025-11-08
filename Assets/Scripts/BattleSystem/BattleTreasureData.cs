using System.Collections.Generic;
using UnityEngine;

namespace BattleSystem
{
    /// <summary>
    /// 战斗中的宝物数据
    /// 从TreasureInstance转换而来，包含所有战斗相关属性
    /// </summary>
    [System.Serializable]
    public class BattleTreasureData
    {
        // ===== 基础信息 =====
        public string TreasureID;           // 宝物ID
        public string DisplayName;          // 显示名称
        public Sprite TreasureSprite;       // 宝物图片
        public TreasureRarity Rarity;       // 稀有度
        public int Level;                   // 等级
        public int Star;                    // 星级
        public int Quality;                 // 品质
        
        // ===== 战斗属性 =====
        public int MaxHP;                   // 最大血量（= 宝物价值）
        public int CurrentHP;               // 当前血量
        public float Attack;                // 攻击力
        public float Defense;               // 防御力
        public float CriticalRate;          // 暴击率（0-1）
        public float CriticalDamage;        // 暴击倍率（默认1.5倍）
        public float DodgeRate;             // 闪避率（0-1）
        public float Speed;                 // 速度（决定行动顺序）
        public int ActionDelay;             // 每回合停顿（行动延迟，单位：回合）
        
        // ===== 🆕 增伤减伤系统（来自《寻道大千》）=====
        public float DamageBonus;           // 增伤（0-2，即0%-200%）
        public float DamageReduction;       // 减伤（0-0.9，即0%-90%）
        
        // ===== 🆕 破甲格挡系统（来自《寻道大千》）=====
        public float ArmorBreak;            // 破甲（0-0.5，即0%-50%）
        public float ArmorBreakResist;      // 抗破甲（0-0.5）
        public float Block;                 // 格挡（0-0.5，即0%-50%）
        public float BlockResist;           // 抗格挡（0-0.5）
        
        // ===== 🆕 暴击强化系统（来自《寻道大千》）=====
        public float CritDamageBonus;       // 强化暴伤（0-1，即0%-100%）
        public float CritDamageReduction;   // 弱化暴伤（0-1，即0%-100%）
        
        // ===== 🆕 连击系统（来自《寻道大千》）=====
        public float ComboRate;             // 连击率（0-2，即0%-200%）
        public float ComboResist;           // 抗连率（0-1，即0%-100%）
        
        // ===== 🆕 治疗系统（预留，来自《寻道大千》）=====
        public float HealBonus;             // 强化治疗（0-1，即0%-100%）
        public float HealReduction;         // 弱化治疗（0-1，即0%-100%）
        
        // ===== 🆕 其他控制属性（来自《寻道大千》）=====
        public float CounterRate;           // 反击率（0-0.8，即0%-80%）
        public float CounterResist;         // 抗反击（0-0.8）
        public float StunRate;              // 击晕率（0-0.8，即0%-80%）
        public float StunResist;            // 抗击晕（0-0.8）
        
        // ===== 技能数据 =====
        public List<int> SkillIDs;          // 技能ID列表
        public List<BattleSkillEffect> PassiveEffects; // 被动技能效果
        public List<BattleSkillEffect> ActiveSkills;   // 主动技能
        
        // ===== 战斗状态 =====
        public bool IsDead;                 // 是否死亡
        public int CurrentDelayCounter;     // 当前延迟计数器
        public Dictionary<string, float> Buffs; // Buff效果（key=buff类型，value=数值）
        
        // ===== 原始TreasureInstance引用（用于战斗结束后同步数据）=====
        public TreasureInstance OriginalInstance;
        
        /// <summary>
        /// 从TreasureInstance创建BattleTreasureData
        /// </summary>
        public static BattleTreasureData FromTreasureInstance(TreasureInstance instance)
        {
            if (instance == null || instance.Template == null)
            {
                Debug.LogError("[BattleTreasureData] TreasureInstance或Template为null！");
                return null;
            }
            
            var battleData = new BattleTreasureData
            {
                TreasureID = instance.TreasureID,
                DisplayName = instance.Template.treasureName,
                TreasureSprite = instance.Template.FullSprite,
                Rarity = instance.GetCurrentRarity(),
                Level = instance.Level,
                Star = instance.Star,
                Quality = instance.Quality,
                OriginalInstance = instance
            };
            
            // 计算战斗属性
            battleData.CalculateBattleStats();
            
            // 加载技能
            battleData.LoadSkills();
            
            // 初始化战斗状态
            battleData.CurrentHP = battleData.MaxHP;
            battleData.IsDead = false;
            battleData.CurrentDelayCounter = 0;
            battleData.Buffs = new Dictionary<string, float>();
            
            Debug.Log($"[BattleTreasureData] 创建战斗数据: {battleData.DisplayName}, HP={battleData.MaxHP}, 攻击={battleData.Attack}, 防御={battleData.Defense}");
            
            return battleData;
        }
        
        /// <summary>
        /// 计算战斗属性（专业版：基于业界标准设计）
        /// </summary>
        private void CalculateBattleStats()
        {
            // 🆕🆕🆕 使用专业级战斗属性系统（基于类型倍率）
            
            // 获取宝物的战斗类型
            BattleType battleType = GetBattleType();
            
            // 1. 血量（应用类型倍率：防御型+30%，敏捷型-30%）
            MaxHP = BattleStatsSystem_Professional.CalculateMaxHP(
                OriginalInstance.Template.BaseValue, 
                Level, 
                Quality, 
                Star, 
                Rarity,
                battleType  // ⭐⭐⭐ 传入战斗类型
            );
            
            // 2. 攻击力（应用类型倍率：攻击型+30%，防御型-15%）
            Attack = BattleStatsSystem_Professional.CalculateAttack(Level, Quality, Star, Rarity, battleType);
            
            // 3. 防御力（应用类型倍率：防御型+30%，攻击型/敏捷型-15%）
            Defense = BattleStatsSystem_Professional.CalculateDefense(Level, Quality, Star, Rarity, battleType);
            
            // 4. 暴击率（非线性增长，添加上限）
            CriticalRate = BattleStatsSystem_Professional.CalculateCriticalRate(Star, Rarity);
            
            // 5. 暴击倍率（关联品质）
            CriticalDamage = BattleStatsSystem_Professional.CalculateCriticalDamage(Quality, Rarity);
            
            // 6. 速度（应用类型倍率：敏捷型+30%，防御型-15%）
            Speed = BattleStatsSystem_Professional.CalculateSpeed(Level, Star, Rarity, battleType);
            
            // 7. 闪避率（关联速度和等级）
            DodgeRate = BattleStatsSystem_Professional.CalculateDodgeRate(Level, Speed, Rarity);
            
            // 8. 行动延迟（平衡速度优势，防止压倒性）
            ActionDelay = BattleStatsSystem_Professional.CalculateActionDelay(Speed, Star, Rarity);
            
            // 🆕🆕🆕 初始化新增属性（基于类型和稀有度）
            InitializeAdvancedAttributes(battleType);
            
            // 🆕🆕🆕 详细调试输出（排查数值爆炸）
            BattleDebugger.LogDetailedStats(this);
        }
        
        /// <summary>
        /// 初始化高级属性（增伤减伤、破甲格挡等）
        /// 🆕 基于《寻道大千》的设计理念
        /// </summary>
        private void InitializeAdvancedAttributes(BattleType battleType)
        {
            // 基础增伤减伤（根据稀有度）
            float baseBonus = GetBaseAttributeByRarity(Rarity);
            
            // 根据类型调整
            switch (battleType)
            {
                case BattleType.Attack:
                    DamageBonus = baseBonus * 1.3f;        // 攻击型+30%增伤
                    DamageReduction = baseBonus * 0.7f;    // 攻击型-30%减伤
                    ArmorBreak = baseBonus * 1.2f;         // 攻击型+20%破甲
                    Block = baseBonus * 0.8f;              // 攻击型-20%格挡
                    break;
                    
                case BattleType.Defense:
                    DamageBonus = baseBonus * 0.7f;        // 防御型-30%增伤
                    DamageReduction = baseBonus * 1.4f;    // 防御型+40%减伤
                    ArmorBreak = baseBonus * 0.8f;         // 防御型-20%破甲
                    Block = baseBonus * 1.3f;              // 防御型+30%格挡
                    break;
                    
                case BattleType.Agile:
                    DamageBonus = baseBonus * 1.1f;        // 敏捷型+10%增伤
                    DamageReduction = baseBonus * 0.9f;    // 敏捷型-10%减伤
                    ArmorBreak = baseBonus * 1.1f;         // 敏捷型+10%破甲
                    Block = baseBonus * 1.1f;              // 敏捷型+10%格挡
                    ComboRate = baseBonus * 1.5f;          // 敏捷型+50%连击率
                    break;
                    
                case BattleType.Support:
                    DamageBonus = baseBonus * 0.8f;        // 辅助型-20%增伤
                    DamageReduction = baseBonus * 1.1f;    // 辅助型+10%减伤
                    HealBonus = baseBonus * 1.5f;          // 辅助型+50%治疗
                    break;
                    
                case BattleType.Balanced:
                default:
                    DamageBonus = baseBonus;               // 平衡型基准
                    DamageReduction = baseBonus;           // 平衡型基准
                    ArmorBreak = baseBonus;                // 平衡型基准
                    Block = baseBonus;                     // 平衡型基准
                    break;
            }
            
            // 应用上限
            DamageBonus = Mathf.Clamp(DamageBonus, 0f, 2.0f);              // 最高200%
            DamageReduction = Mathf.Clamp(DamageReduction, 0f, 0.9f);      // 最高90%
            ArmorBreak = Mathf.Clamp(ArmorBreak, 0f, 0.5f);                // 最高50%
            Block = Mathf.Clamp(Block, 0f, 0.5f);                          // 最高50%
            ComboRate = Mathf.Clamp(ComboRate, 0f, 2.0f);                  // 最高200%
            HealBonus = Mathf.Clamp(HealBonus, 0f, 1.0f);                  // 最高100%
            
            // 初始化抗性（默认为基础值的50%）
            ArmorBreakResist = ArmorBreak * 0.5f;
            BlockResist = Block * 0.5f;
            ComboResist = ComboRate * 0.5f;
            HealReduction = HealBonus * 0.5f;
            
            // 暴击强化（根据品质）🔧 降低数值
            int qualityCap = TreasureMathSystem_Value.GetQualityCap(Rarity);
            float qualityRatio = Mathf.Clamp01((float)Quality / qualityCap);
            CritDamageBonus = qualityRatio * 0.3f;  // 品质满时+30%暴伤（原50%）
            CritDamageReduction = qualityRatio * 0.15f; // 品质满时减少15%暴伤（原20%）
            
            // 反击和击晕（根据星级）
            float starRatio = Mathf.Clamp01((float)Star / 20f);
            CounterRate = starRatio * 0.3f;          // 星级满时30%反击
            StunRate = starRatio * 0.2f;             // 星级满时20%击晕
            CounterResist = starRatio * 0.15f;       // 星级满时15%抗反击
            StunResist = starRatio * 0.15f;          // 星级满时15%抗击晕
        }
        
        /// <summary>
        /// 获取稀有度基础属性值（🔧 已大幅降低，避免数值爆炸）
        /// </summary>
        private float GetBaseAttributeByRarity(TreasureRarity rarity)
        {
            // 🔧🔧🔧 关键修复：基础数值降低50%，避免乘法叠加导致的数值爆炸
            switch (rarity)
            {
                case TreasureRarity.凡品: return 0.05f;  // 5%基础（原10%）
                case TreasureRarity.下品: return 0.07f;  // 7%基础（原15%）
                case TreasureRarity.中品: return 0.09f;  // 9%基础（原20%）
                case TreasureRarity.上品: return 0.11f;  // 11%基础（原25%）
                case TreasureRarity.极品: return 0.13f;  // 13%基础（原30%）
                case TreasureRarity.仙品: return 0.15f;  // 15%基础（原35%）
                case TreasureRarity.完美: return 0.17f;  // 17%基础（原40%）
                case TreasureRarity.先天: return 0.19f;  // 19%基础（原45%）
                case TreasureRarity.至宝: return 0.21f;  // 21%基础（原50%）
                default: return 0.05f;
            }
        }
        
        /// <summary>
        /// 获取宝物的战斗类型
        /// </summary>
        private BattleType GetBattleType()
        {
            // 从配置中读取战斗类型
            var treasureConfig = ConfigSystem.ConfigManager.Instance?.GetTreasureConfigByName(TreasureID);
            if (treasureConfig != null && !string.IsNullOrEmpty(treasureConfig.BattleType))
            {
                return BattleTypeExtensions.ParseBattleType(treasureConfig.BattleType);
            }
            
            // 默认返回平衡型
            Debug.LogWarning($"[BattleTreasureData] {DisplayName} 没有配置BattleType，使用默认平衡型");
            return BattleType.Balanced;
        }
        
        /// <summary>
        /// 获取基础攻击力（根据稀有度）
        /// </summary>
        private float GetBaseAttack()
        {
            switch (Rarity)
            {
                case TreasureRarity.凡品: return 10f;
                case TreasureRarity.下品: return 15f;
                case TreasureRarity.中品: return 22f;
                case TreasureRarity.上品: return 30f;
                case TreasureRarity.极品: return 40f;
                case TreasureRarity.仙品: return 55f;
                case TreasureRarity.完美: return 75f;
                case TreasureRarity.先天: return 100f;
                case TreasureRarity.至宝: return 150f;
                default: return 10f;
            }
        }
        
        /// <summary>
        /// 获取基础防御力（根据稀有度）
        /// </summary>
        private float GetBaseDefense()
        {
            switch (Rarity)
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
        
        /// <summary>
        /// 获取基础暴击率（根据稀有度）
        /// </summary>
        private float GetBaseCriticalRate()
        {
            switch (Rarity)
            {
                case TreasureRarity.凡品: return 0.05f;  // 5%
                case TreasureRarity.下品: return 0.08f;  // 8%
                case TreasureRarity.中品: return 0.10f;  // 10%
                case TreasureRarity.上品: return 0.12f;  // 12%
                case TreasureRarity.极品: return 0.15f;  // 15%
                case TreasureRarity.仙品: return 0.18f;  // 18%
                case TreasureRarity.完美: return 0.22f;  // 22%
                case TreasureRarity.先天: return 0.28f;  // 28%
                case TreasureRarity.至宝: return 0.35f;  // 35%
                default: return 0.05f;
            }
        }
        
        /// <summary>
        /// 获取基础闪避率（根据稀有度）
        /// </summary>
        private float GetBaseDodgeRate()
        {
            switch (Rarity)
            {
                case TreasureRarity.凡品: return 0.02f;  // 2%
                case TreasureRarity.下品: return 0.03f;  // 3%
                case TreasureRarity.中品: return 0.05f;  // 5%
                case TreasureRarity.上品: return 0.07f;  // 7%
                case TreasureRarity.极品: return 0.10f;  // 10%
                case TreasureRarity.仙品: return 0.12f;  // 12%
                case TreasureRarity.完美: return 0.15f;  // 15%
                case TreasureRarity.先天: return 0.18f;  // 18%
                case TreasureRarity.至宝: return 0.22f;  // 22%
                default: return 0.02f;
            }
        }
        
        /// <summary>
        /// 获取基础速度（根据稀有度）
        /// </summary>
        private float GetBaseSpeed()
        {
            switch (Rarity)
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
        
        /// <summary>
        /// 加载技能数据
        /// </summary>
        private void LoadSkills()
        {
            SkillIDs = new List<int>();
            PassiveEffects = new List<BattleSkillEffect>();
            ActiveSkills = new List<BattleSkillEffect>();
            
            // 从ConfigManager获取技能配置
            var treasureConfig = ConfigSystem.ConfigManager.Instance?.GetTreasureConfigByName(TreasureID);
            if (treasureConfig == null)
            {
                Debug.LogWarning($"[BattleTreasureData] 无法找到宝物配置: {TreasureID}");
                return;
            }
            
            var skillIDs = treasureConfig.GetSkillIDs();
            foreach (var skillID in skillIDs)
            {
                var skillConfig = ConfigSystem.ConfigManager.Instance?.GetTreasureSkillConfig(skillID);
                if (skillConfig != null)
                {
                    SkillIDs.Add(skillID);
                    
                    // 解析技能效果
                    var skillEffect = BattleSkillEffect.FromConfig(skillConfig);
                    if (skillEffect != null)
                    {
                        // 根据技能类型分类
                        if (skillEffect.IsPassive)
                        {
                            PassiveEffects.Add(skillEffect);
                            ApplyPassiveEffect(skillEffect); // 立即应用被动效果
                        }
                        else
                        {
                            ActiveSkills.Add(skillEffect);
                        }
                    }
                }
            }
            
            Debug.Log($"[BattleTreasureData] {DisplayName} 加载技能: 被动={PassiveEffects.Count}, 主动={ActiveSkills.Count}");
        }
        
        /// <summary>
        /// 应用被动技能效果
        /// </summary>
        private void ApplyPassiveEffect(BattleSkillEffect effect)
        {
            switch (effect.EffectType)
            {
                case "AttackBoost":
                    Attack *= (1 + effect.Value1);
                    Debug.Log($"[BattleTreasureData] {DisplayName} 被动: 攻击力+{effect.Value1*100}% -> {Attack:F1}");
                    break;
                    
                case "DefenseBoost":
                    Defense *= (1 + effect.Value1);
                    Debug.Log($"[BattleTreasureData] {DisplayName} 被动: 防御力+{effect.Value1*100}% -> {Defense:F1}");
                    break;
                    
                case "CriticalRateBoost":
                    CriticalRate = Mathf.Clamp01(CriticalRate + effect.Value1);
                    Debug.Log($"[BattleTreasureData] {DisplayName} 被动: 暴击率+{effect.Value1*100}% -> {CriticalRate*100:F1}%");
                    break;
                    
                case "SpeedBoost":
                    Speed *= (1 + effect.Value1);
                    Debug.Log($"[BattleTreasureData] {DisplayName} 被动: 速度+{effect.Value1*100}% -> {Speed:F1}");
                    break;
                    
                case "AllBoost":
                    Attack *= (1 + effect.Value1);
                    Defense *= (1 + effect.Value1);
                    Debug.Log($"[BattleTreasureData] {DisplayName} 被动: 全属性+{effect.Value1*100}%");
                    break;
            }
        }
        
        /// <summary>
        /// 受到伤害
        /// </summary>
        public void TakeDamage(int damage)
        {
            if (IsDead) return;
            
            CurrentHP = Mathf.Max(0, CurrentHP - damage);
            Debug.Log($"[BattleTreasureData] {DisplayName} 受到{damage}点伤害，剩余HP: {CurrentHP}/{MaxHP}");
            
            if (CurrentHP <= 0)
            {
                Die();
            }
        }
        
        /// <summary>
        /// 死亡
        /// </summary>
        private void Die()
        {
            IsDead = true;
            Debug.Log($"[BattleTreasureData] {DisplayName} 已死亡！");
        }
        
        /// <summary>
        /// 获取HP百分比
        /// </summary>
        public float GetHPPercent()
        {
            return MaxHP > 0 ? (float)CurrentHP / MaxHP : 0f;
        }
    }
    
    /// <summary>
    /// 战斗技能效果
    /// </summary>
    [System.Serializable]
    public class BattleSkillEffect
    {
        public int SkillID;
        public string SkillName;
        public string Description;
        public string EffectType;       // 效果类型
        public float Value1;            // 效果数值1
        public float Value2;            // 效果数值2
        public bool IsPassive;          // 是否被动技能
        
        /// <summary>
        /// 从TreasureSkillConfig创建BattleSkillEffect
        /// </summary>
        public static BattleSkillEffect FromConfig(ConfigSystem.TreasureSkillConfig config)
        {
            if (config == null) return null;
            
            return new BattleSkillEffect
            {
                SkillID = config.SkillID,
                SkillName = config.SkillName,
                Description = config.Description,
                EffectType = config.EffectType,
                Value1 = config.EffectValue1,
                Value2 = config.EffectValue2,
                IsPassive = IsPassiveSkill(config.EffectType)
            };
        }
        
        /// <summary>
        /// 判断是否为被动技能
        /// </summary>
        private static bool IsPassiveSkill(string effectType)
        {
            // 被动技能类型：永久增加属性
            switch (effectType)
            {
                case "AttackBoost":
                case "DefenseBoost":
                case "CriticalRateBoost":
                case "SpeedBoost":
                case "AllBoost":
                case "IncomeBoost":      // 这个是挖宝用的，战斗中不生效
                case "ValueBoost":       // 这个是挖宝用的，战斗中不生效
                    return true;
                    
                case "DoubleAttack":     // 攻击两次（主动）
                case "Heal":             // 治疗（主动）
                case "Stun":             // 眩晕（主动）
                case "GoldMultiplier":   // 这个是挖宝用的
                case "AllOutputMultiplier": // 这个是挖宝用的
                    return false;
                    
                default:
                    return false;
            }
        }
    }
}
