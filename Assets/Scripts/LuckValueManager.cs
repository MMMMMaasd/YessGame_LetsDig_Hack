using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 幸运值系统管理器 - 统一管理幸运值逻辑和概率加成
/// </summary>
public class LuckValueManager : MonoBehaviour
{
    [Header("幸运值配置")]
    [Tooltip("幸运值阈值和对应的概率加成")]
    public List<LuckBonusConfig> luckBonusConfigs = new List<LuckBonusConfig>
    {
        new LuckBonusConfig { 
            threshold = 5, bonusPercentage = 1f,
            enableFlameEffect = true, // 第一个阈值激活火焰
            flameColor = new Color(1f, 0.5f, 0f, 0.9f), // 橙色
            flameScale = 0.9f, flameSpeed = 0.8f, flameIntensity = 0.7f // 慢速旋转，小摆动
        },
        new LuckBonusConfig { 
            threshold = 10, bonusPercentage = 2f,
            enableFlameEffect = true, // 第二个阈值升级火焰
            flameColor = new Color(1f, 0.3f, 0f, 0.9f), // 橙红色
            flameScale = 1.0f, flameSpeed = 1.2f, flameIntensity = 1.0f // 中速旋转，中摆动
        },
        new LuckBonusConfig { 
            threshold = 15, bonusPercentage = 3f,
            enableFlameEffect = true, // 第三个阈值强化火焰
            flameColor = new Color(1f, 0f, 0f, 1f), // 红色
            flameScale = 1.1f, flameSpeed = 1.6f, flameIntensity = 1.3f // 快速旋转，大摆动
        },
        new LuckBonusConfig { 
            threshold = 20, bonusPercentage = 5f,
            enableFlameEffect = true, // 最高阈值终极火焰
            flameColor = new Color(0.8f, 0f, 0.2f, 1f), // 深红色
            flameScale = 1.3f, flameSpeed = 2.2f, flameIntensity = 1.6f // 极速旋转，极大摆动
        }
    };
    
    [Header("调试信息")]
    public bool enableDebugLogs = true;
    
    // 当前地块实例ID（用于跟踪每个地块实例是否已给过幸运值）
    private string currentLandInstanceID = "";
    
    // 单例
    private static LuckValueManager _instance;
    public static LuckValueManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<LuckValueManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("LuckValueManager");
                    _instance = go.AddComponent<LuckValueManager>();
                    DontDestroyOnLoad(go);
                }
            }
            return _instance;
        }
    }
    
    [System.Serializable]
    public class LuckBonusConfig
    {
        [Tooltip("幸运值阈值")]
        public int threshold;
        [Tooltip("概率加成百分比")]
        public float bonusPercentage;
        
        [Header("火焰特效配置")]
        [Tooltip("是否激活火焰特效")]
        public bool enableFlameEffect = true;
        [Tooltip("火焰颜色")]
        public Color flameColor = Color.red;
        [Tooltip("火焰大小缩放 (0.8-1.5)")]
        [Range(0.8f, 1.5f)]
        public float flameScale = 1.0f;
        [Tooltip("火焰旋转速度倍数 (0.5-3.0)")]
        [Range(0.5f, 3.0f)]
        public float flameSpeed = 1.0f;
        [Tooltip("火焰摆动强度 (0.5-2.0)")]
        [Range(0.5f, 2.0f)]
        public float flameIntensity = 1.0f;
    }
    
    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        // 调试：显示当前配置状态
        if (enableDebugLogs)
        {
            // Debug.Log($"[LuckValueManager] Awake - 配置数量: {luckBonusConfigs.Count}");
            for (int i = 0; i < luckBonusConfigs.Count; i++)
            {
                var config = luckBonusConfigs[i];
                // Debug.Log($"[LuckValueManager] Awake配置{i}: 阈值={config.threshold}, 启用火焰={config.enableFlameEffect}");
            }
        }
    }

    private void OnDestroy()
    {
        // 🆕 清理单例引用，避免场景切换时的清理警告
        if (_instance == this)
        {
            _instance = null;
            // Debug.Log("[LuckValueManager] 单例已清理");
        }
    }
    
    /// <summary>
    /// 退出挖掘回到购买界面时重置幸运值
    /// </summary>
    public void ResetLuckValueForNewLand()
    {
        var player = DigManager.Instance?.Player;
        if (player != null)
        {
            int oldLuck = player.CurrentLuckValue;
            player.CurrentLuckValue = 0;
            // 清空当前地块实例ID
            currentLandInstanceID = "";
        if (enableDebugLogs)
        {
            // Debug.Log($"[LuckValueManager] 退出挖掘界面，幸运值从 {oldLuck} 重置为0");
        }
        }
    }
    
    /// <summary>
    /// 开始新地块实例（"再来一块"时调用）
    /// </summary>
    public void StartNewLandInstance()
    {
        // 生成新的地块实例ID
        currentLandInstanceID = System.Guid.NewGuid().ToString();
        if (enableDebugLogs)
        {
            // Debug.Log($"[LuckValueManager] 开始新地块实例: {currentLandInstanceID}");
        }
    }
    
    /// <summary>
    /// 尝试增加幸运值（挖到任何对象时调用）
    /// </summary>
    /// <param name="landID">当前地块ID</param>
    /// <returns>是否成功增加幸运值</returns>
    public bool TryIncreaseLuckValue(string landID)
    {
        var player = DigManager.Instance?.Player;
        if (player == null || string.IsNullOrEmpty(landID))
        {
            if (enableDebugLogs)
                Debug.LogWarning($"[LuckValueManager] 无法增加幸运值: Player={player != null}, LandID={landID}");
            return false;
        }
        
        // 如果没有当前地块实例ID，生成一个
        if (string.IsNullOrEmpty(currentLandInstanceID))
        {
            StartNewLandInstance();
        }
        
        if (enableDebugLogs)
        {
            // Debug.Log($"[LuckValueManager] 尝试为地块 {landID} 增加幸运值");
            // Debug.Log($"[LuckValueManager] 当前幸运值: {player.CurrentLuckValue}");
            // Debug.Log($"[LuckValueManager] 当前地块实例ID: {currentLandInstanceID}");
        }
        
        // 构建地块实例的唯一标识
        string landInstanceKey = $"{landID}_{currentLandInstanceID}";
        
        // 检查当前地块实例是否已经给过幸运值
        if (player.LandsThatGaveLuck.Contains(landInstanceKey))
        {
            if (enableDebugLogs)
            {
                // Debug.Log($"[LuckValueManager] ❌ 当前地块实例 {landInstanceKey} 已经给过幸运值，不再增加");
            }
            return false;
        }
        
        // 增加幸运值
        int oldLuck = player.CurrentLuckValue;
        player.CurrentLuckValue++;
        player.LandsThatGaveLuck.Add(landInstanceKey); // 记录这个地块实例已给过幸运值
        
        // 获取当前加成
        float currentBonus = GetCurrentLuckBonus();
        
        if (enableDebugLogs)
        {
            // Debug.Log($"[LuckValueManager] ✅ 幸运值增加! {oldLuck} -> {player.CurrentLuckValue}");
            // Debug.Log($"[LuckValueManager] 地块实例 {landInstanceKey} 已标记为已给过幸运值");
            if (currentBonus > 0f)
            {
                // Debug.Log($"[LuckValueManager] 当前概率加成: +{currentBonus:F1}%");
            }
        }
        
        // 通知UI更新
        NotifyLuckValueChanged();
        
        return true;
    }
    
    /// <summary>
    /// 获取当前幸运值对应的概率加成
    /// </summary>
    /// <returns>概率加成百分比 (例如: 1.5 表示 1.5%)</returns>
    public float GetCurrentLuckBonus()
    {
        var player = DigManager.Instance?.Player;
        if (player == null) return 0f;
        
        int currentLuck = player.CurrentLuckValue;
        float bonus = 0f;
        
        // 找到最高符合条件的阈值
        foreach (var config in luckBonusConfigs.OrderByDescending(c => c.threshold))
        {
            if (currentLuck >= config.threshold)
            {
                bonus = config.bonusPercentage;
                break;
            }
        }
        
        return bonus;
    }
    
    /// <summary>
    /// 获取当前幸运值对应的火焰特效配置
    /// </summary>
    /// <returns>火焰配置，如果没有达到阈值或未启用火焰特效返回null</returns>
    public LuckBonusConfig GetCurrentFlameConfig()
    {
        var player = DigManager.Instance?.Player;
        if (player == null) return null;
        
        int currentLuck = player.CurrentLuckValue;
        
        if (enableDebugLogs)
        {
            
            for (int i = 0; i < luckBonusConfigs.Count; i++)
            {
                var config = luckBonusConfigs[i];
            }
        }
        
        // 找到最高符合条件且启用了火焰特效的阈值
        foreach (var config in luckBonusConfigs.OrderByDescending(c => c.threshold))
        {
            if (currentLuck >= config.threshold)
            {
                
                if (config.enableFlameEffect)
                {
                    return config;
                }
                else
                {
                    return null;
                }
            }
        }
        
        if (enableDebugLogs)
        {
            // Debug.Log($"[LuckValueManager] 幸运值{currentLuck}没有达到任何阈值");
        }
        
        return null; // 没有达到任何启用火焰特效的阈值
    }
    
    /// <summary>
    /// 应用幸运值加成到地块宝物概率（与黄道吉日相同的逻辑）
    /// </summary>
    /// <param name="landConfig">地块配置</param>
    /// <returns>修改后的宝物配置列表</returns>
    public List<GameConfig.TreasureDropConfig> ApplyLuckBonusToTreasures(GameConfig.LandGradeConfig landConfig)
    {
        if (landConfig?.treasureDrops == null || landConfig.treasureDrops.Count == 0)
        {
            return new List<GameConfig.TreasureDropConfig>();
        }
        
        float luckBonus = GetCurrentLuckBonus();
        if (luckBonus <= 0f)
        {
            // 没有幸运值加成，返回原始概率
            return landConfig.treasureDrops.ToList();
        }
        
        // 转换为百分比（例如：1.5% -> 0.015）
        float bonusMultiplier = luckBonus / 100f;
        
        // 找到最高的两个稀有度
        var rarityGroups = landConfig.treasureDrops
            .Where(t => t.treasure != null)
            .GroupBy(t => t.treasure.Rarity)
            .OrderByDescending(g => (int)g.Key)
            .Take(2)
            .ToList();
        
        if (rarityGroups.Count == 0)
        {
            return landConfig.treasureDrops.ToList();
        }
        
        // 计算需要加成的宝物
        var treasuresToBoost = new List<GameConfig.TreasureDropConfig>();
        foreach (var group in rarityGroups)
        {
            treasuresToBoost.AddRange(group);
        }
        
        if (treasuresToBoost.Count == 0)
        {
            return landConfig.treasureDrops.ToList();
        }
        
        // 计算每个宝物应该获得的加成
        float bonusPerTreasure = bonusMultiplier / treasuresToBoost.Count;
        
        // 应用加成
        var modifiedTreasures = new List<GameConfig.TreasureDropConfig>();
        float totalOriginalProb = landConfig.treasureDrops.Sum(t => t.probability);
        float totalBonusAdded = 0f;
        
        foreach (var treasure in landConfig.treasureDrops)
        {
            var modifiedTreasure = new GameConfig.TreasureDropConfig(treasure.treasure, treasure.probability);
            
            // 如果这个宝物需要加成
            if (treasuresToBoost.Any(t => t.treasure != null && treasure.treasure != null && t.treasure.Treasure_ID == treasure.treasure.Treasure_ID))
            {
                modifiedTreasure.probability += bonusPerTreasure;
                totalBonusAdded += bonusPerTreasure;
            }
            
            modifiedTreasures.Add(modifiedTreasure);
        }
        
        // 按比例减少其他宝物的概率，确保总概率为1
        if (totalBonusAdded > 0f)
        {
            float reductionFactor = totalBonusAdded / totalOriginalProb;
            
            foreach (var treasure in modifiedTreasures)
            {
                if (!treasuresToBoost.Any(t => t.treasure != null && treasure.treasure != null && t.treasure.Treasure_ID == treasure.treasure.Treasure_ID))
                {
                    treasure.probability *= (1f - reductionFactor);
                }
            }
        }
        
        // 重新归一化确保总概率为1
        float newTotalProb = modifiedTreasures.Sum(t => t.probability);
        if (newTotalProb > 0f && Mathf.Abs(newTotalProb - 1f) > 0.001f)
        {
            foreach (var treasure in modifiedTreasures)
            {
                treasure.probability /= newTotalProb;
            }
        }
        
        if (enableDebugLogs)
        {
            // Debug.Log($"[LuckValueManager] 应用幸运值加成 +{luckBonus:F1}%");
            // Debug.Log($"[LuckValueManager] 加成宝物数量: {treasuresToBoost.Count}, 每个加成: +{bonusPerTreasure * 100f:F2}%");
        }
        
        return modifiedTreasures;
    }
    
    /// <summary>
    /// 获取下一个阈值信息
    /// </summary>
    /// <returns>下一个阈值配置，如果已达到最高阈值则返回null</returns>
    public LuckBonusConfig GetNextThreshold()
    {
        var player = DigManager.Instance?.Player;
        if (player == null) return null;
        
        int currentLuck = player.CurrentLuckValue;
        
        return luckBonusConfigs
            .Where(c => c.threshold > currentLuck)
            .OrderBy(c => c.threshold)
            .FirstOrDefault();
    }
    
    /// <summary>
    /// 获取当前阈值信息
    /// </summary>
    /// <returns>当前阈值配置，如果没有达到任何阈值则返回null</returns>
    public LuckBonusConfig GetCurrentThreshold()
    {
        var player = DigManager.Instance?.Player;
        if (player == null) return null;
        
        int currentLuck = player.CurrentLuckValue;
        
        return luckBonusConfigs
            .Where(c => c.threshold <= currentLuck)
            .OrderByDescending(c => c.threshold)
            .FirstOrDefault();
    }
    
    /// <summary>
    /// 获取幸运值进度信息
    /// </summary>
    /// <returns>进度信息</returns>
    public LuckProgressInfo GetLuckProgress()
    {
        var player = DigManager.Instance?.Player;
        if (player == null) return new LuckProgressInfo();
        
        int currentLuck = player.CurrentLuckValue;
        var currentThreshold = GetCurrentThreshold();
        var nextThreshold = GetNextThreshold();
        
        return new LuckProgressInfo
        {
            currentLuck = currentLuck,
            currentBonus = GetCurrentLuckBonus(),
            currentThreshold = currentThreshold?.threshold ?? 0,
            nextThreshold = nextThreshold?.threshold ?? 0,
            nextBonus = nextThreshold?.bonusPercentage ?? 0f,
            hasNextThreshold = nextThreshold != null
        };
    }
    
    /// <summary>
    /// 清零幸运值（空地块时调用）
    /// </summary>
    public void ClearLuckValueForEmptyLand()
    {
        var player = DigManager.Instance?.Player;
        if (player != null)
        {
            int oldLuck = player.CurrentLuckValue;
            player.CurrentLuckValue = 0;
            currentLandInstanceID = "";
            
            // 重置火焰全局时间
            LuckValueFlameEffect.ResetGlobalRotationTime();
            
            if (enableDebugLogs)
            {
                // Debug.Log($"[LuckValueManager] 空地块挖掘，幸运值从 {oldLuck} 清零为0，火焰时间已重置");
            }
            
            // 通知UI更新
            NotifyLuckValueChanged();
        }
    }
    
    /// <summary>
    /// 退出地块界面时清零幸运值
    /// </summary>
    public void ClearLuckValueOnExitDigScene()
    {
        var player = DigManager.Instance?.Player;
        if (player != null)
        {
            int oldLuck = player.CurrentLuckValue;
            player.CurrentLuckValue = 0;
            currentLandInstanceID = "";
            
            // 重置火焰全局时间
            LuckValueFlameEffect.ResetGlobalRotationTime();
            
            if (enableDebugLogs)
            {
                // Debug.Log($"[LuckValueManager] 退出地块界面，幸运值从 {oldLuck} 清零为0，火焰时间已重置");
            }
            
            // 通知UI更新
            NotifyLuckValueChanged();
        }
    }
    
    /// <summary>
    /// 通知幸运值变化
    /// </summary>
    private void NotifyLuckValueChanged()
    {
        // 通知概率弹窗更新
        var probabilityManager = FindObjectOfType<TreasureProbabilityManager>();
        if (probabilityManager != null)
        {
            probabilityManager.RefreshProbabilities();
        }
        
        // 通知其他需要更新的UI
        DigManager.Instance?.NotifyPlayerDataChanged();
    }
    
    /// <summary>
    /// 一键配置默认幸运值阈值
    /// </summary>
    [ContextMenu("配置默认幸运值阈值")]
    public void SetupDefaultLuckThresholds()
    {
        luckBonusConfigs = new List<LuckBonusConfig>
        {
            new LuckBonusConfig { 
                threshold = 5, bonusPercentage = 1f,
                enableFlameEffect = true, // 第一个阈值激活火焰
                flameColor = new Color(1f, 0.5f, 0f, 0.9f), // 橙色
                flameScale = 0.9f, flameSpeed = 0.8f, flameIntensity = 0.7f // 慢速旋转，小摆动
            },
            new LuckBonusConfig { 
                threshold = 10, bonusPercentage = 2f,
                enableFlameEffect = true, // 第二个阈值升级火焰
                flameColor = new Color(1f, 0.3f, 0f, 0.9f), // 橙红色
                flameScale = 1.0f, flameSpeed = 1.2f, flameIntensity = 1.0f // 中速旋转，中摆动
            },
            new LuckBonusConfig { 
                threshold = 15, bonusPercentage = 3f,
                enableFlameEffect = true, // 第三个阈值强化火焰
                flameColor = new Color(1f, 0f, 0f, 1f), // 红色
                flameScale = 1.1f, flameSpeed = 1.6f, flameIntensity = 1.3f // 快速旋转，大摆动
            },
            new LuckBonusConfig { 
                threshold = 20, bonusPercentage = 5f,
                enableFlameEffect = true, // 第四个阈值终极火焰
                flameColor = new Color(0.8f, 0f, 0.2f, 1f), // 深红色
                flameScale = 1.3f, flameSpeed = 2.0f, flameIntensity = 1.6f // 极速旋转，极大摆动
            },
            new LuckBonusConfig { 
                threshold = 30, bonusPercentage = 8f,
                enableFlameEffect = false, // 高级阈值可选择禁用火焰
                flameColor = new Color(0.5f, 0f, 0.5f, 1f), // 紫色
                flameScale = 1.4f, flameSpeed = 2.5f, flameIntensity = 1.8f // 超速旋转，超大摆动
            },
            new LuckBonusConfig { 
                threshold = 50, bonusPercentage = 12f,
                enableFlameEffect = true, // 最高阈值传说火焰
                flameColor = new Color(0f, 0.8f, 1f, 1f), // 冰蓝色
                flameScale = 1.5f, flameSpeed = 3.0f, flameIntensity = 2.0f // 传说级旋转速度和摆动
            }
        };
        
        Debug.Log("[LuckValueManager] 已配置默认幸运值阈值（包含火焰特效配置）");
    }
    
    /// <summary>
    /// 调试：显示当前所有配置（Inspector按钮）
    /// </summary>
    [ContextMenu("显示当前配置")]
    public void ShowCurrentConfigs()
    {
        // Debug.Log($"[LuckValueManager] 当前配置数量: {luckBonusConfigs.Count}");
        for (int i = 0; i < luckBonusConfigs.Count; i++)
        {
            var config = luckBonusConfigs[i];
            // Debug.Log($"[LuckValueManager] 配置{i}: 阈值={config.threshold}, 概率加成={config.bonusPercentage}%, 启用火焰={config.enableFlameEffect}, 颜色={config.flameColor}, 速度={config.flameSpeed}, 强度={config.flameIntensity}");
        }
    }
    
    [System.Serializable]
    public class LuckProgressInfo
    {
        public int currentLuck;
        public float currentBonus;
        public int currentThreshold;
        public int nextThreshold;
        public float nextBonus;
        public bool hasNextThreshold;
    }
}
