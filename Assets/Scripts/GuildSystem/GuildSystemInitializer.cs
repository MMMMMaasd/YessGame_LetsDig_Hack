using UnityEngine;
using GuildSystem;

namespace GuildSystem
{
    /// <summary>
    /// 公会系统初始化器 - 确保公会相关管理器在游戏启动时就被创建
    /// </summary>
    public class GuildSystemInitializer : MonoBehaviour
    {
        [Header("自动创建设置")]
        [SerializeField] private bool createGuildManagerOnAwake = true;
        [SerializeField] private bool createGuildMineManagerOnAwake = true;
        [SerializeField] private bool createGuildQuestTrackerOnAwake = true;
        [SerializeField] private bool createGuildHonorManagerOnAwake = true;
        
        private void Awake()
        {
            Debug.Log("[GuildSystemInitializer] 开始初始化公会系统...");
            
            // 创建GuildManager
            if (createGuildManagerOnAwake && GuildManager.Instance == null)
            {
                GameObject guildManagerObj = new GameObject("GuildManager");
                guildManagerObj.AddComponent<GuildManager>();
                Debug.Log("[GuildSystemInitializer] ✅ GuildManager已创建");
            }
            
            // 创建GuildMineManager
            if (createGuildMineManagerOnAwake && GuildMineManager.Instance == null)
            {
                GameObject guildMineManagerObj = new GameObject("GuildMineManager");
                guildMineManagerObj.AddComponent<GuildMineManager>();
                Debug.Log("[GuildSystemInitializer] ✅ GuildMineManager已创建");
            }
            
            // 创建GuildQuestTracker
            if (createGuildQuestTrackerOnAwake && GuildQuestTracker.Instance == null)
            {
                GameObject guildQuestTrackerObj = new GameObject("GuildQuestTracker");
                guildQuestTrackerObj.AddComponent<GuildQuestTracker>();
                Debug.Log("[GuildSystemInitializer] ✅ GuildQuestTracker已创建");
            }
            
            // 创建GuildHonorManager（触发Instance getter自动创建和初始化）
            if (createGuildHonorManagerOnAwake)
            {
                var _ = GuildHonorManager.Instance; // 触发自动创建
                Debug.Log("[GuildSystemInitializer] ✅ GuildHonorManager已创建");
            }
            
            Debug.Log("[GuildSystemInitializer] 公会系统初始化完成！");
        }
    }
}
