using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace GuildSystem
{
    /// <summary>
    /// 公会配置数据（对应GuildConfig.csv）
    /// </summary>
    [Serializable]
    public class GuildConfigData
    {
        public int ID;                      // 配置ID
        public int Level;                   // 公会等级
        public int RequiredExp;             // 达到该等级所需总经验
        public int MemberLimit;             // 该等级的成员上限
        public int DailyGoldBonus;          // 每日金币奖励
        public int DailyLandDeedBonus;      // 每日地契奖励
        public string UnlockFeatures;       // 解锁功能
        public int CreateCost;              // 创建公会花费（仅1级）
        public string Description;          // 等级描述
    }
    
    /// <summary>
    /// 公会职位配置数据（对应GuildRoleConfig.csv）
    /// </summary>
    [Serializable]
    public class GuildRoleConfigData
    {
        public int GuildLevel;          // 公会等级
        public int MaxMembers;          // 最大成员数
        public int MaxViceLeaders;      // 最大副盟主数
        public int MaxOfficers;         // 最大官员数
        public int MaxElites;           // 最大精英数
        public string Description;      // 描述
    }
    
    /// <summary>
    /// 公会配置管理器
    /// 统一管理所有公会相关配置（等级、职位等）
    /// </summary>
    public class GuildConfigManager : MonoBehaviour
    {
        public static GuildConfigManager Instance { get; private set; }
        
        private List<GuildConfigData> guildConfigs = new List<GuildConfigData>();
        private List<GuildRoleConfigData> roleConfigs = new List<GuildRoleConfigData>();
        private bool isLoaded = false;
        
        void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                LoadConfigs();
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
        
        /// <summary>
        /// 从JSON加载所有公会配置
        /// </summary>
        private void LoadConfigs()
        {
            try
            {
                // 加载GuildConfig.json
                string guildConfigPath = Path.Combine(Application.streamingAssetsPath, "Config", "GuildConfig.json");
                if (File.Exists(guildConfigPath))
                {
                    string json = File.ReadAllText(guildConfigPath);
                    guildConfigs = JsonHelper.FromJson<GuildConfigData>(json);
                    guildConfigs = guildConfigs.OrderBy(c => c.Level).ToList();
                    Debug.Log($"[GuildConfigManager] 加载公会配置成功: {guildConfigs.Count}个等级");
                }
                
                // 加载GuildRoleConfig.json
                string roleConfigPath = Path.Combine(Application.streamingAssetsPath, "Config", "GuildRoleConfig.json");
                if (File.Exists(roleConfigPath))
                {
                    string json = File.ReadAllText(roleConfigPath);
                    roleConfigs = JsonHelper.FromJson<GuildRoleConfigData>(json);
                    roleConfigs = roleConfigs.OrderBy(c => c.GuildLevel).ToList();
                    Debug.Log($"[GuildConfigManager] 加载职位配置成功: {roleConfigs.Count}个等级");
                }
                
                isLoaded = true;
                
                // 输出配置信息
                foreach (var config in guildConfigs)
                {
                    Debug.Log($"[GuildConfigManager] 等级{config.Level}: 需要{config.RequiredExp:N0}经验, 成员上限{config.MemberLimit}人, 解锁:{config.UnlockFeatures}");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildConfigManager] 加载配置失败: {e.Message}");
            }
        }
        
        // ==================== 等级相关 ====================
        
        /// <summary>
        /// 根据当前经验计算公会等级
        /// </summary>
        public int CalculateLevel(int currentExp)
        {
            if (!isLoaded || guildConfigs.Count == 0)
            {
                Debug.LogWarning("[GuildConfigManager] 配置未加载，返回默认等级1");
                return 1;
            }
            
            // 从高到低查找满足条件的等级
            for (int i = guildConfigs.Count - 1; i >= 0; i--)
            {
                if (currentExp >= guildConfigs[i].RequiredExp)
                {
                    return guildConfigs[i].Level;
                }
            }
            
            return 1; // 默认等级1
        }
        
        /// <summary>
        /// 获取指定等级的成员上限
        /// </summary>
        public int GetMemberLimit(int level)
        {
            var config = guildConfigs.FirstOrDefault(c => c.Level == level);
            return config != null ? config.MemberLimit : 20;
        }
        
        /// <summary>
        /// 获取指定等级所需的经验
        /// </summary>
        public int GetRequiredExp(int level)
        {
            var config = guildConfigs.FirstOrDefault(c => c.Level == level);
            return config != null ? config.RequiredExp : 0;
        }
        
        /// <summary>
        /// 获取下一等级所需的经验（如果已是最高等级，返回当前等级经验）
        /// </summary>
        public int GetNextLevelRequiredExp(int currentLevel)
        {
            if (currentLevel >= guildConfigs.Count)
            {
                // 已是最高等级
                return GetRequiredExp(currentLevel);
            }
            
            return GetRequiredExp(currentLevel + 1);
        }
        
        /// <summary>
        /// 获取最高等级
        /// </summary>
        public int GetMaxLevel()
        {
            return guildConfigs.Count > 0 ? guildConfigs.Max(c => c.Level) : 10;
        }
        
        /// <summary>
        /// 获取等级描述
        /// </summary>
        public string GetLevelDescription(int level)
        {
            var config = guildConfigs.FirstOrDefault(c => c.Level == level);
            return config != null ? config.Description : "未知等级";
        }
        
        /// <summary>
        /// 获取每日金币奖励
        /// </summary>
        public int GetDailyGoldBonus(int level)
        {
            var config = guildConfigs.FirstOrDefault(c => c.Level == level);
            return config != null ? config.DailyGoldBonus : 0;
        }
        
        /// <summary>
        /// 获取每日地契奖励
        /// </summary>
        public int GetDailyLandDeedBonus(int level)
        {
            var config = guildConfigs.FirstOrDefault(c => c.Level == level);
            return config != null ? config.DailyLandDeedBonus : 0;
        }
        
        /// <summary>
        /// 获取解锁功能列表
        /// </summary>
        public string GetUnlockFeatures(int level)
        {
            var config = guildConfigs.FirstOrDefault(c => c.Level == level);
            return config != null ? config.UnlockFeatures : "";
        }
        
        // ==================== 职位相关 ====================
        
        /// <summary>
        /// 获取指定等级的副盟主数量上限
        /// </summary>
        public int GetMaxViceLeaders(int level)
        {
            var config = roleConfigs.FirstOrDefault(c => c.GuildLevel == level);
            return config != null ? config.MaxViceLeaders : 1;
        }
        
        /// <summary>
        /// 获取指定等级的官员数量上限
        /// </summary>
        public int GetMaxOfficers(int level)
        {
            var config = roleConfigs.FirstOrDefault(c => c.GuildLevel == level);
            return config != null ? config.MaxOfficers : 2;
        }
        
        /// <summary>
        /// 获取指定等级的精英数量上限
        /// </summary>
        public int GetMaxElites(int level)
        {
            var config = roleConfigs.FirstOrDefault(c => c.GuildLevel == level);
            return config != null ? config.MaxElites : 5;
        }
        
        /// <summary>
        /// 检查是否可以任命更多该职位
        /// </summary>
        public bool CanPromoteToRole(int guildLevel, GuildRole targetRole, int currentCount)
        {
            switch (targetRole)
            {
                case GuildRole.ViceLeader:
                    return currentCount < GetMaxViceLeaders(guildLevel);
                case GuildRole.Officer:
                    return currentCount < GetMaxOfficers(guildLevel);
                case GuildRole.Elite:
                    return currentCount < GetMaxElites(guildLevel);
                default:
                    return true;
            }
        }
        
        // ==================== 辅助方法 ====================
        
        /// <summary>
        /// 检查配置是否已加载
        /// </summary>
        public bool IsLoaded()
        {
            return isLoaded;
        }
        
        /// <summary>
        /// 获取完整的等级配置
        /// </summary>
        public GuildConfigData GetLevelConfig(int level)
        {
            return guildConfigs.FirstOrDefault(c => c.Level == level);
        }
        
        /// <summary>
        /// 获取完整的职位配置
        /// </summary>
        public GuildRoleConfigData GetRoleConfig(int level)
        {
            return roleConfigs.FirstOrDefault(c => c.GuildLevel == level);
        }
    }
    
    /// <summary>
    /// JSON数组解析辅助类
    /// </summary>
    public static class JsonHelper
    {
        public static List<T> FromJson<T>(string json)
        {
            Wrapper<T> wrapper = JsonUtility.FromJson<Wrapper<T>>("{\"items\":" + json + "}");
            return new List<T>(wrapper.items);
        }
        
        [Serializable]
        private class Wrapper<T>
        {
            public T[] items;
        }
    }
}

