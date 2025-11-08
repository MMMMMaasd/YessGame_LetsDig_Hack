using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using ConfigSystem;

namespace GuildSystem
{
    /// <summary>
    /// 公会荣誉管理器 - 负责荣誉系统的所有逻辑
    /// </summary>
    public class GuildHonorManager : MonoBehaviour
    {
        private static GuildHonorManager instance;
        public static GuildHonorManager Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("GuildHonorManager");
                    instance = go.AddComponent<GuildHonorManager>();
                    DontDestroyOnLoad(go);
                }
                return instance;
            }
        }

        private List<GuildHonorConfig> honorConfigs = new List<GuildHonorConfig>();
        private bool isInitialized = false;

        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
                DontDestroyOnLoad(gameObject);
                // 立即同步初始化
                Initialize();
            }
            else if (instance != this)
            {
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// 初始化荣誉系统（同步）
        /// </summary>
        public void Initialize()
        {
            if (isInitialized)
            {
                Debug.Log("[GuildHonorManager] 已初始化，跳过");
                return;
            }

            Debug.Log("[GuildHonorManager] 开始初始化荣誉系统...");

            // 直接加载荣誉配置（StreamingAssets中的JSON文件）
            LoadHonorConfigs();

            isInitialized = true;
            Debug.Log($"[GuildHonorManager] ✅ 初始化完成，加载了 {honorConfigs.Count} 个荣誉配置");
        }

        /// <summary>
        /// 从JSON加载荣誉配置
        /// </summary>
        private void LoadHonorConfigs()
        {
            try
            {
                Debug.Log("[GuildHonorManager] 开始加载荣誉配置...");
                
                string configPath = System.IO.Path.Combine(Application.streamingAssetsPath, "Config", "GuildHonor.json");
                Debug.Log($"[GuildHonorManager] 配置文件路径: {configPath}");
                
                if (!System.IO.File.Exists(configPath))
                {
                    Debug.LogError($"[GuildHonorManager] ❌ GuildHonor.json 配置文件不存在！路径: {configPath}");
                    return;
                }

                string json = System.IO.File.ReadAllText(configPath);
                Debug.Log($"[GuildHonorManager] JSON长度: {json.Length}，前100字符: {json.Substring(0, Math.Min(100, json.Length))}");
                
                var wrapper = JsonUtility.FromJson<GuildHonorConfigWrapper>("{\"configs\":" + json + "}");
                honorConfigs = wrapper?.configs ?? new List<GuildHonorConfig>();

                Debug.Log($"[GuildHonorManager] ✅ 成功加载 {honorConfigs.Count} 个荣誉配置");
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildHonorManager] ❌ 加载荣誉配置失败: {e.Message}\n{e.StackTrace}");
            }
        }

        /// <summary>
        /// 获取所有荣誉配置
        /// </summary>
        public List<GuildHonorConfig> GetAllHonorConfigs()
        {
            return honorConfigs;
        }

        /// <summary>
        /// 根据ID获取荣誉配置
        /// </summary>
        public GuildHonorConfig GetHonorConfig(int honorID)
        {
            return honorConfigs.FirstOrDefault(h => h.ID == honorID);
        }

        /// <summary>
        /// 检查公会是否满足荣誉解锁条件
        /// </summary>
        public bool CheckHonorCondition(GuildInfo guild, int honorID)
        {
            var config = GetHonorConfig(honorID);
            if (config == null)
            {
                Debug.LogError($"[GuildHonorManager] ❌ 找不到荣誉配置 ID: {honorID}");
                return false;
            }

            // 如果已经解锁，返回true
            if (guild.unlockedHonors != null && guild.unlockedHonors.Contains(honorID))
            {
                return true;
            }

            // 根据条件类型检查
            switch (config.ConditionType)
            {
                case "GuildLevel":
                    return guild.level >= config.ConditionValue;
                
                case "MemberCount":
                    return guild.memberCount >= config.ConditionValue;
                
                case "MineLevel":
                    return guild.mineLevel >= config.ConditionValue;
                
                case "GuildExp":
                    return guild.exp >= config.ConditionValue;
                
                case "MineExp":
                    return guild.mineExp >= config.ConditionValue;
                
                case "TotalPower":
                    return guild.totalPower >= config.ConditionValue;
                
                case "TotalActivity":
                    // 这里需要累计活跃度，暂时返回false（需要后续实现累计活跃度统计）
                    Debug.LogWarning($"[GuildHonorManager] 累计活跃度检查暂未实现");
                    return false;
                
                default:
                    Debug.LogError($"[GuildHonorManager] ❌ 未知的条件类型: {config.ConditionType}");
                    return false;
            }
        }

        /// <summary>
        /// 获取公会所有可解锁的荣誉（满足条件但尚未解锁）
        /// </summary>
        public List<GuildHonorConfig> GetUnlockableHonors(GuildInfo guild)
        {
            var unlockableHonors = new List<GuildHonorConfig>();

            foreach (var config in honorConfigs)
            {
                // 检查是否已经解锁
                if (guild.unlockedHonors != null && guild.unlockedHonors.Contains(config.ID))
                {
                    continue;
                }

                // 检查是否满足条件
                if (CheckHonorCondition(guild, config.ID))
                {
                    unlockableHonors.Add(config);
                }
            }

            return unlockableHonors;
        }

        /// <summary>
        /// 解锁荣誉（仅盟主可操作）
        /// </summary>
        public async Task<(bool success, string message)> UnlockHonor(string guildID, int honorID)
        {
            // 检查权限
            var myMember = GuildManager.Instance.GetMyMemberInfo();
            if (myMember == null || myMember.role != GuildRole.Leader)
            {
                return (false, "只有盟主可以解锁荣誉");
            }

            // 获取公会信息
            var guild = GuildManager.Instance.GetMyGuild();
            if (guild == null || guild.guildID != guildID)
            {
                return (false, "公会信息错误");
            }

            // 检查荣誉配置
            var config = GetHonorConfig(honorID);
            if (config == null)
            {
                return (false, "荣誉不存在");
            }

            // 检查是否已解锁
            if (guild.unlockedHonors != null && guild.unlockedHonors.Contains(honorID))
            {
                return (false, "该荣誉已解锁");
            }

            // 检查是否满足条件
            if (!CheckHonorCondition(guild, honorID))
            {
                return (false, "尚未达成解锁条件");
            }

            // 解锁荣誉
            if (guild.unlockedHonors == null)
            {
                guild.unlockedHonors = new List<int>();
            }
            guild.unlockedHonors.Add(honorID);
            guild.honorPoints += config.HonorPoints;

            // 保存到服务器
            await GuildManager.Instance.UpdateGuildInfo(guild);

            Debug.Log($"[GuildHonorManager] ✅ 成功解锁荣誉: {config.HonorName}，获得 {config.HonorPoints} 荣誉点");

            return (true, $"成功解锁荣誉【{config.HonorName}】，获得 {config.HonorPoints} 荣誉点！");
        }

        /// <summary>
        /// 获取世界荣誉排行榜（按荣誉点排序，相同则按公会等级）
        /// </summary>
        public async Task<List<GuildInfo>> GetWorldHonorRanking(int topCount = 100)
        {
            try
            {
                // 获取所有公会
                var allGuilds = await GuildManager.Instance.GetAllGuilds();

                // 排序：荣誉点降序，相同则公会等级降序
                var rankedGuilds = allGuilds
                    .OrderByDescending(g => g.honorPoints)
                    .ThenByDescending(g => g.level)
                    .Take(topCount)
                    .ToList();

                Debug.Log($"[GuildHonorManager] 获取世界荣誉排行榜，共 {rankedGuilds.Count} 个公会");

                return rankedGuilds;
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildHonorManager] ❌ 获取世界荣誉排行榜失败: {e.Message}");
                return new List<GuildInfo>();
            }
        }

        /// <summary>
        /// 获取公会在世界荣誉排行榜的排名
        /// </summary>
        public async Task<int> GetGuildHonorRank(string guildID)
        {
            var allGuilds = await GuildManager.Instance.GetAllGuilds();
            
            var rankedGuilds = allGuilds
                .OrderByDescending(g => g.honorPoints)
                .ThenByDescending(g => g.level)
                .ToList();

            for (int i = 0; i < rankedGuilds.Count; i++)
            {
                if (rankedGuilds[i].guildID == guildID)
                {
                    return i + 1; // 排名从1开始
                }
            }

            return -1; // 未找到
        }
    }

    // ==================== 数据结构 ====================

    [Serializable]
    public class GuildHonorConfig
    {
        public int ID;
        public string HonorName;
        public string Description;
        public string UnlockedIconPath;  // 已解锁图标路径
        public string LockedIconPath;    // 未解锁图标路径
        public string ConditionType;    // GuildLevel, MemberCount, MineLevel, GuildExp, MineExp, TotalPower, TotalActivity
        public int ConditionValue;
        public int HonorPoints;
        public string Category;
    }

    [Serializable]
    public class GuildHonorConfigWrapper
    {
        public List<GuildHonorConfig> configs;
    }
}
