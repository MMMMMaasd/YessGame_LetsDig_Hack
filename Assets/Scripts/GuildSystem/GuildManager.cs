using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using ConfigSystem;

namespace GuildSystem
{
    /// <summary>
    /// 公会管理器 - 单例模式
    /// 统一管理所有公会相关操作
    /// 通过接口与数据层解耦，便于后续切换服务端
    /// </summary>
    public class GuildManager : MonoBehaviour
    {
        public static GuildManager Instance { get; private set; }
        
        // 🎯 关键：使用接口，不依赖具体实现
        private IGuildDataProvider dataProvider;
        
        // 当前玩家的公会信息缓存
        private GuildInfo myGuild;
        private GuildMember myMemberInfo;
        private List<GuildMember> cachedMembers;
        
        // 🆕 公会砍价数据缓存（bargainID → GuildBargainData）
        private Dictionary<string, GuildBargainData> cachedBargainData = new Dictionary<string, GuildBargainData>();
        
        // 🆕 公会冷却时间配置（可在Inspector中调整，方便测试）
        [Header("公会冷却时间设置")]
        [Tooltip("是否启用退出公会冷却时间限制")]
        [SerializeField] private bool enableLeaveCooldown = true;
        
        [Tooltip("退出公会后需要等待多少小时才能加入新公会（默认：1小时）")]
        [SerializeField] private float cooldownHours = 1f;
        
        // 事件
        public event Action OnGuildJoined;
        public event Action OnGuildLeft;
        public event Action OnGuildInfoUpdated;
        public event Action OnMemberListUpdated;
        public event Action<GuildBargainData> OnBargainDataUpdated;  // 🆕 砍价数据更新事件
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                InitializeDataProvider();
                LoadAllBargainData();  // 🔴 加载持久化的砍价数据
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
        /// 初始化数据提供者
        /// </summary>
        private void InitializeDataProvider()
        {
            // 🆕 本地开发：使用Mock数据
            dataProvider = new MockGuildDataProvider();
            // Debug.Log("[GuildManager] 使用Mock数据提供者（本地开发模式）");
            
            // 🔮 上线后切换到服务端（只需要改这一行！）
            // dataProvider = new ServerGuildDataProvider();
            // Debug.Log("[GuildManager] 使用服务端数据提供者");
        }
        
        // ==================== 公会冷却时间相关 ====================
        
        /// <summary>
        /// 检查是否可以加入公会（冷却时间检查）
        /// </summary>
        public (bool canJoin, string message, int remainingSeconds) CheckCanJoinGuild()
        {
            // 如果未启用冷却时间限制，直接返回可以加入
            if (!enableLeaveCooldown)
            {
                return (true, "", 0);
            }
            
            var player = DigManager.Instance?.Player;
            if (player == null)
            {
                return (false, "玩家数据不存在", 0);
            }
            
            // 如果从未退出过公会（LastGuildLeaveTime为0），可以加入
            if (player.LastGuildLeaveTime == 0)
            {
                return (true, "", 0);
            }
            
            // 计算冷却时间（小时转秒）
            long cooldownSeconds = (long)(cooldownHours * 3600);
            
            // 获取当前时间戳
            long currentTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            
            // 计算已经过去的时间
            long elapsedTime = currentTime - player.LastGuildLeaveTime;
            
            // 如果已经过了冷却时间
            if (elapsedTime >= cooldownSeconds)
            {
                return (true, "", 0);
            }
            
            // 还在冷却中
            int remainingSeconds = (int)(cooldownSeconds - elapsedTime);
            string message = FormatCooldownMessage(remainingSeconds);
            
            return (false, message, remainingSeconds);
        }
        
        /// <summary>
        /// 格式化冷却时间消息
        /// </summary>
        private string FormatCooldownMessage(int remainingSeconds)
        {
            if (remainingSeconds >= 3600)
            {
                // 显示小时
                int hours = remainingSeconds / 3600;
                int minutes = (remainingSeconds % 3600) / 60;
                if (minutes > 0)
                {
                    return $"退出公会后需要等待{hours}小时{minutes}分钟才能加入新公会";
                }
                return $"退出公会后需要等待{hours}小时才能加入新公会";
            }
            else if (remainingSeconds >= 60)
            {
                // 显示分钟
                int minutes = remainingSeconds / 60;
                int seconds = remainingSeconds % 60;
                if (seconds > 0)
                {
                    return $"退出公会后需要等待{minutes}分钟{seconds}秒才能加入新公会";
                }
                return $"退出公会后需要等待{minutes}分钟才能加入新公会";
            }
            else
            {
                // 显示秒
                return $"退出公会后需要等待{remainingSeconds}秒才能加入新公会";
            }
        }
        
        // ==================== 公会列表相关 ====================
        
        /// <summary>
        /// 获取公会列表
        /// </summary>
        public async Task<List<GuildInfo>> GetGuildList(int page = 0)
        {
            try
            {
                return await dataProvider.GetGuildList(page, 20);
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 获取公会列表失败: {e.Message}");
                return new List<GuildInfo>();
            }
        }
        
        /// <summary>
        /// 获取所有公会（用于Editor工具）
        /// </summary>
        public async Task<List<GuildInfo>> GetAllGuilds()
        {
            try
            {
                // Mock模式下，一次性获取所有公会（设置很大的pageSize）
                return await dataProvider.GetGuildList(0, 1000);
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 获取所有公会失败: {e.Message}");
                return new List<GuildInfo>();
            }
        }
        
        /// <summary>
        /// 搜索公会
        /// </summary>
        public async Task<List<GuildInfo>> SearchGuilds(string keyword)
        {
            try
            {
                return await dataProvider.SearchGuilds(keyword);
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 搜索公会失败: {e.Message}");
                return new List<GuildInfo>();
            }
        }
        
        /// <summary>
        /// 根据公会ID搜索公会
        /// </summary>
        public async Task<GuildInfo> SearchGuildByID(string guildID)
        {
            try
            {
                var guild = await dataProvider.GetGuildInfo(guildID);
                return guild;
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 按ID搜索公会失败: {e.Message}");
                return null;
            }
        }
        
        /// <summary>
        /// 计算公会所有成员的总身价
        /// </summary>
        public async Task<long> GetGuildTotalPower(string guildID)
        {
            try
            {
                var members = await dataProvider.GetGuildMembers(guildID);
                if (members == null || members.Count == 0)
                {
                    return 0;
                }
                
                long totalPower = 0;
                foreach (var member in members)
                {
                    // 累加所有成员的身价
                    totalPower += member.playerPower;
                }
                
                return totalPower;
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 计算公会总身价失败: {e.Message}");
                return 0;
            }
        }
        
        /// <summary>
        /// 获取按总身价排序的公会列表
        /// </summary>
        public async Task<List<(GuildInfo guild, long totalPower)>> GetGuildRankingByPower()
        {
            try
            {
                var allGuilds = await GetAllGuilds();
                var rankingList = new List<(GuildInfo guild, long totalPower)>();
                
                foreach (var guild in allGuilds)
                {
                    long totalPower = await GetGuildTotalPower(guild.guildID);
                    rankingList.Add((guild, totalPower));
                }
                
                // 按总身价降序排序
                rankingList.Sort((a, b) => b.totalPower.CompareTo(a.totalPower));
                
                Debug.Log($"[GuildManager] 公会排行榜已生成，共{rankingList.Count}个公会");
                return rankingList;
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 获取公会排行榜失败: {e.Message}");
                return new List<(GuildInfo guild, long totalPower)>();
            }
        }
        
        /// <summary>
        /// 获取推荐公会
        /// </summary>
        public async Task<List<GuildInfo>> GetRecommendedGuilds()
        {
            try
            {
                return await dataProvider.GetRecommendedGuilds();
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 获取推荐公会失败: {e.Message}");
                return new List<GuildInfo>();
            }
        }
        
        // ==================== 公会操作 ====================
        
        /// <summary>
        /// 创建公会
        /// </summary>
        public async Task<(bool success, string guildID, string message)> CreateGuild(string guildName, string notice)
        {
            try
            {
                // 🆕 检查冷却时间
                var cooldownCheck = CheckCanJoinGuild();
                if (!cooldownCheck.canJoin)
                {
                    Debug.LogWarning($"[GuildManager] 无法创建公会：{cooldownCheck.message}");
                    return (false, "", cooldownCheck.message);
                }
                
                var result = await dataProvider.CreateGuild(guildName, notice);
                
                if (result.success)
                {
                    // 刷新我的公会信息
                    await RefreshMyGuildInfo();
                    
                    // 🆕 记录玩家加入公会时的快照（包括矿山待领取宝箱初始化）
                    if (DigManager.Instance?.Player != null)
                    {
                        await DigManager.Instance.Player.TakeGuildJoinSnapshot();
                        DigManager.Instance.SavePlayerData();
                    }
                    
                    OnGuildJoined?.Invoke();
                }
                
                return result;
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 创建公会失败: {e.Message}");
                return (false, "", "创建失败");
            }
        }
        
        /// <summary>
        /// 申请加入公会
        /// </summary>
        public async Task<(bool success, string message)> ApplyToGuild(string guildID)
        {
            try
            {
                // 🆕 检查冷却时间
                var cooldownCheck = CheckCanJoinGuild();
                if (!cooldownCheck.canJoin)
                {
                    Debug.LogWarning($"[GuildManager] 无法加入公会：{cooldownCheck.message}");
                    return (false, cooldownCheck.message);
                }
                
                var result = await dataProvider.ApplyToGuild(guildID);
                
                if (result.success)
                {
                    await RefreshMyGuildInfo();
                    
                    // 🆕 记录玩家加入公会时的快照（包括矿山待领取宝箱初始化）
                    if (DigManager.Instance?.Player != null)
                    {
                        await DigManager.Instance.Player.TakeGuildJoinSnapshot();
                        DigManager.Instance.SavePlayerData();
                    }
                    
                    OnGuildJoined?.Invoke();
                }
                
                return result;
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 申请加入公会失败: {e.Message}");
                return (false, "加入失败");
            }
        }
        
        /// <summary>
        /// 快速加入公会（随机匹配）
        /// </summary>
        public async Task<(bool success, string guildID, string message)> QuickJoinGuild()
        {
            try
            {
                // 🆕 检查冷却时间
                var cooldownCheck = CheckCanJoinGuild();
                if (!cooldownCheck.canJoin)
                {
                    Debug.LogWarning($"[GuildManager] 无法加入公会：{cooldownCheck.message}");
                    return (false, "", cooldownCheck.message);
                }
                
                var result = await dataProvider.QuickJoinGuild();
                
                if (result.success)
                {
                    await RefreshMyGuildInfo();
                    
                    // 🆕 记录玩家加入公会时的快照（包括矿山待领取宝箱初始化）
                    if (DigManager.Instance?.Player != null)
                    {
                        await DigManager.Instance.Player.TakeGuildJoinSnapshot();
                        DigManager.Instance.SavePlayerData();
                    }
                    
                    OnGuildJoined?.Invoke();
                }
                
                return result;
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 快速加入失败: {e.Message}");
                return (false, "", "加入失败");
            }
        }
        
        /// <summary>
        /// 退出公会
        /// </summary>
        public async Task<(bool success, string message)> LeaveGuild()
        {
            try
            {
                var result = await dataProvider.LeaveGuild();
                
                if (result.success)
                {
                    // 🆕 清零玩家的挖掘贡献点（个人贡献点存储在GuildMember，退出时自动删除）
                    if (DigManager.Instance?.Player != null)
                    {
                        var player = DigManager.Instance.Player;
                        
                        Debug.Log($"[GuildManager] 🔄 退出公会，清零挖掘贡献点数据：");
                        Debug.Log($"  - 挖掘贡献点（今日）: {player.TodayMineContribution} → 0");
                        Debug.Log($"  - 挖掘贡献点（历史）: {player.TotalMineContribution} → 0");
                        
                        // 清零挖掘贡献点
                        player.TodayMineContribution = 0;
                        player.TotalMineContribution = 0;
                        
                        // 清空矿山待领取记录
                        player.ClaimedMineTreasureIDs.Clear();
                        player.ClaimedMineItemIDs.Clear();
                        
                        // 🆕 记录退出公会的时间戳（用于冷却时间检查）
                        if (enableLeaveCooldown)
                        {
                            player.LastGuildLeaveTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                            Debug.Log($"[GuildManager] 🕐 记录退出公会时间：{DateTimeOffset.FromUnixTimeSeconds(player.LastGuildLeaveTime):yyyy-MM-dd HH:mm:ss}");
                            Debug.Log($"[GuildManager] ⏰ 需要等待 {cooldownHours} 小时后才能加入新公会");
                        }
                        else
                        {
                            Debug.Log($"[GuildManager] ℹ️ 冷却时间限制已禁用，可以立即加入新公会");
                        }
                        
                        // 保存玩家数据
                        DigManager.Instance.SavePlayerData();
                        
                        Debug.Log($"[GuildManager] ✅ 挖掘贡献点数据已清零并保存");
                        Debug.Log($"[GuildManager] ℹ️ 个人贡献点（GuildMember数据）在服务器删除成员记录时自动清除");
                    }
                    
                    myGuild = null;
                    myMemberInfo = null;
                    cachedMembers = null;
                    OnGuildLeft?.Invoke();
                }
                
                return result;
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 退出公会失败: {e.Message}");
                return (false, "退出失败");
            }
        }
        
        /// <summary>
        /// 解散公会
        /// </summary>
        public async Task<(bool success, string message)> DissolveGuild()
        {
            if (myGuild == null)
            {
                return (false, "你还未加入公会");
            }
            
            try
            {
                var result = await dataProvider.DissolveGuild(myGuild.guildID);
                
                if (result.success)
                {
                    myGuild = null;
                    myMemberInfo = null;
                    cachedMembers = null;
                    OnGuildLeft?.Invoke();
                }
                
                return result;
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 解散公会失败: {e.Message}");
                return (false, "解散失败");
            }
        }
        
        // ==================== 成员管理 ====================
        
        /// <summary>
        /// 获取公会成员列表
        /// </summary>
        public async Task<List<GuildMember>> GetGuildMembers(string guildID)
        {
            try
            {
                var members = await dataProvider.GetGuildMembers(guildID);
                
                // 如果是我的公会，缓存成员列表
                if (myGuild != null && myGuild.guildID == guildID)
                {
                    cachedMembers = members;
                }
                
                return members;
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 获取成员列表失败: {e.Message}");
                return new List<GuildMember>();
            }
        }
        
        /// <summary>
        /// 踢出成员
        /// </summary>
        public async Task<(bool success, string message)> KickMember(string playerID)
        {
            if (myGuild == null)
            {
                return (false, "你还未加入公会");
            }
            
            try
            {
                var result = await dataProvider.KickMember(myGuild.guildID, playerID);
                
                if (result.success)
                {
                    await RefreshMemberList();
                    OnMemberListUpdated?.Invoke();
                }
                
                return result;
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 踢出成员失败: {e.Message}");
                return (false, "踢出失败");
            }
        }
        
        /// <summary>
        /// 晋升成员
        /// </summary>
        public async Task<(bool success, string message)> PromoteMember(string playerID, GuildRole newRole)
        {
            if (myGuild == null)
            {
                return (false, "你还未加入公会");
            }
            
            try
            {
                var result = await dataProvider.PromoteMember(myGuild.guildID, playerID, newRole);
                
                if (result.success)
                {
                    await RefreshMemberList();
                    OnMemberListUpdated?.Invoke();
                }
                
                return result;
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 晋升成员失败: {e.Message}");
                return (false, "晋升失败");
            }
        }
        
        /// <summary>
        /// 转让盟主
        /// </summary>
        public async Task<(bool success, string message)> TransferLeadership(string newLeaderID)
        {
            if (myGuild == null)
            {
                return (false, "你还未加入公会");
            }
            
            try
            {
                var result = await dataProvider.TransferLeadership(myGuild.guildID, newLeaderID);
                
                if (result.success)
                {
                    await RefreshMyGuildInfo();
                    await RefreshMemberList();
                    OnGuildInfoUpdated?.Invoke();
                }
                
                return result;
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 转让盟主失败: {e.Message}");
                return (false, "转让失败");
            }
        }
        
        // ==================== 公会功能 ====================
        
        /// <summary>
        /// 更新公告
        /// </summary>
        public async Task<(bool success, string message)> UpdateNotice(string notice)
        {
            if (myGuild == null)
            {
                return (false, "你还未加入公会");
            }
            
            try
            {
                var result = await dataProvider.UpdateNotice(myGuild.guildID, notice);
                
                if (result.success)
                {
                    myGuild.guildNotice = notice;
                    OnGuildInfoUpdated?.Invoke();
                }
                
                return result;
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 更新公告失败: {e.Message}");
                return (false, "更新失败");
            }
        }
        
        /// <summary>
        /// 捐献
        /// </summary>
        public async Task<(bool success, int addedExp, int addedContribution)> Donate(int amount)
        {
            if (myGuild == null)
            {
                return (false, 0, 0);
            }
            
            try
            {
                var result = await dataProvider.Donate(myGuild.guildID, amount);
                
                if (result.success)
                {
                    await RefreshMyGuildInfo();
                    OnGuildInfoUpdated?.Invoke();
                }
                
                return result;
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 捐献失败: {e.Message}");
                return (false, 0, 0);
            }
        }
        
        /// <summary>
        /// 获取公会排行榜
        /// </summary>
        public async Task<List<GuildInfo>> GetGuildRanking(int topN = 100)
        {
            try
            {
                return await dataProvider.GetGuildRanking(topN);
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 获取排行榜失败: {e.Message}");
                return new List<GuildInfo>();
            }
        }
        
        // ==================== 缓存刷新 ====================
        
        /// <summary>
        /// 刷新我的公会信息
        /// </summary>
        public async Task RefreshMyGuildInfo()
        {
            try
            {
                string playerID = GetCurrentPlayerID();
                
                // 查找我加入的公会
                var member = await FindMyMembership();
                
                if (member != null)
                {
                    myMemberInfo = member;
                    myGuild = await dataProvider.GetGuildInfo(member.guildID);
                    
                    // 🆕 检查公会矿山是否存在，如果不存在则创建
                    if (myGuild != null)
                    {
                        await EnsureGuildMineExists(myGuild.guildID);
                    }
                }
                else
                {
                    // 🆕 检测到玩家不在公会（可能被踢出或公会解散）
                    bool wasInGuild = (myGuild != null || myMemberInfo != null);
                    
                    myGuild = null;
                    myMemberInfo = null;
                    
                    // 🆕 如果之前在公会，现在不在了，清零挖掘贡献点
                    if (wasInGuild && DigManager.Instance?.Player != null)
                    {
                        var player = DigManager.Instance.Player;
                        
                        Debug.LogWarning($"[GuildManager] ⚠️ 检测到玩家已不在公会（被踢出或公会解散），清零挖掘贡献点数据");
                        Debug.Log($"  - 挖掘贡献点（今日）: {player.TodayMineContribution} → 0");
                        Debug.Log($"  - 挖掘贡献点（历史）: {player.TotalMineContribution} → 0");
                        
                        // 清零挖掘贡献点
                        player.TodayMineContribution = 0;
                        player.TotalMineContribution = 0;
                        
                        // 清空矿山待领取记录
                        player.ClaimedMineTreasureIDs.Clear();
                        player.ClaimedMineItemIDs.Clear();
                        
                        // 保存玩家数据
                        DigManager.Instance.SavePlayerData();
                        
                        Debug.Log($"[GuildManager] ✅ 挖掘贡献点数据已清零并保存");
                        Debug.Log($"[GuildManager] ℹ️ 个人贡献点（GuildMember数据）在服务器删除成员记录时自动清除");
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 刷新公会信息失败: {e.Message}");
            }
        }
        
        /// <summary>
        /// 🆕 确保公会矿山存在，如果不存在则自动创建
        /// </summary>
        private async Task EnsureGuildMineExists(string guildID)
        {
            try
            {
                // 检查矿山是否存在
                var mineInfo = await GetGuildMineInfo(guildID);
                
                if (mineInfo == null)
                {
                    Debug.LogWarning($"[GuildManager] ⚠️ 公会 {guildID} 没有矿山数据，正在创建...");
                    
                    // 等待GuildMineManager加载
                    int waitCount = 0;
                    while ((GuildMineManager.Instance == null || !GuildMineManager.Instance.IsLoaded()) && waitCount < 50)
                    {
                        await Task.Delay(100);
                        waitCount++;
                    }
                    
                    if (GuildMineManager.Instance != null && GuildMineManager.Instance.IsLoaded())
                    {
                        // 获取公会信息以获取等级和经验
                        var guild = await dataProvider.GetGuildInfo(guildID);
                        int mineLevel = guild?.mineLevel ?? 1;
                        int mineExp = guild?.mineExp ?? 0;
                        
                        // 生成新矿山
                        var newMine = GuildMineManager.Instance.GenerateNewMine(guildID, mineLevel, mineExp);
                        
                        if (newMine != null)
                        {
                            await UpdateGuildMineInfo(newMine);
                            Debug.Log($"[GuildManager] ✅ 公会矿山已自动创建！公会:{guildID}, 等级:{mineLevel}, 宝物:{newMine.spawnedTreasures.Count}个, 物品:{newMine.spawnedItems.Count}个");
                        }
                        else
                        {
                            Debug.LogError($"[GuildManager] ❌ 矿山生成失败！公会:{guildID}");
                        }
                    }
                    else
                    {
                        Debug.LogError($"[GuildManager] ❌ GuildMineManager未初始化，无法创建矿山");
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 检查/创建公会矿山失败: {e.Message}");
            }
        }
        
        /// <summary>
        /// 刷新成员列表
        /// </summary>
        public async Task RefreshMemberList()
        {
            if (myGuild != null)
            {
                cachedMembers = await GetGuildMembers(myGuild.guildID);
            }
        }
        
        /// <summary>
        /// 更新公会信息（用于荣誉解锁等操作）
        /// </summary>
        public System.Threading.Tasks.Task UpdateGuildInfo(GuildInfo guild)
        {
            try
            {
                // 更新本地缓存
                if (myGuild != null && myGuild.guildID == guild.guildID)
                {
                    myGuild = guild;
                }
                
                // 保存到服务器
                if (dataProvider is MockGuildDataProvider mockProvider)
                {
                    mockProvider.SaveGuildChanges();
                    Debug.Log($"[GuildManager] ✅ 公会信息已更新并保存");
                }
                
                // 触发更新事件
                OnGuildInfoUpdated?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] ❌ 更新公会信息失败: {e.Message}");
            }
            
            return System.Threading.Tasks.Task.CompletedTask;
        }
        
        /// <summary>
        /// 查找我的成员资格
        /// </summary>
        private async Task<GuildMember> FindMyMembership()
        {
            // Mock模式：直接查找
            if (dataProvider is MockGuildDataProvider mockProvider)
            {
                return await mockProvider.FindMyMembership();
            }
            
            // 服务端模式：通过API查询
            // TODO: 实现服务端查询
            
            return null;
        }
        
        // ==================== 便捷查询方法 ====================
        
        /// <summary>
        /// 获取我的公会信息
        /// </summary>
        public GuildInfo GetMyGuild()
        {
            return myGuild;
        }
        
        /// <summary>
        /// 获取我的成员信息
        /// </summary>
        public GuildMember GetMyMemberInfo()
        {
            return myMemberInfo;
        }
        
        /// <summary>
        /// 是否已加入公会
        /// </summary>
        public bool HasJoinedGuild()
        {
            return myGuild != null;
        }
        
        /// <summary>
        /// 是否是盟主
        /// </summary>
        public bool IsLeader()
        {
            return myMemberInfo != null && myMemberInfo.role == GuildRole.Leader;
        }
        
        /// <summary>
        /// 是否有管理权限（盟主或官员）
        /// </summary>
        public bool HasManagementPermission()
        {
            return myMemberInfo != null && 
                   (myMemberInfo.role == GuildRole.Leader || 
                    myMemberInfo.role == GuildRole.ViceLeader || 
                    myMemberInfo.role == GuildRole.Officer);
        }
        
        // ==================== 辅助方法 ====================
        
        private string GetCurrentPlayerID()
        {
            return DigManager.Instance?.Player?.PlayerID ?? "temp_player_1";
        }
        
        private string GetCurrentPlayerName()
        {
            return $"玩家{UnityEngine.Random.Range(1000, 9999)}";
        }
        
        private long GetCurrentPlayerPower()
        {
            return DigManager.Instance?.Player?.NetWorth ?? 1000;
        }
        
        // ==================== 数据保存和通知 ====================
        
        /// <summary>
        /// 保存公会成员数据
        /// </summary>
        public async Task SaveGuildMemberData(GuildMember member)
        {
            try
            {
                await dataProvider.UpdateMemberData(member);
                Debug.Log($"[GuildManager] 成员数据已保存: {member.playerName}, 贡献: {member.contribution}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 保存成员数据失败: {e.Message}");
            }
        }
        
        /// <summary>
        /// 保存公会数据
        /// </summary>
        public async Task SaveGuildData(GuildInfo guild)
        {
            try
            {
                await dataProvider.UpdateGuildData(guild);
                Debug.Log($"[GuildManager] 公会数据已保存: {guild.guildName}, 经验: {guild.exp}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 保存公会数据失败: {e.Message}");
            }
        }
        
        /// <summary>
        /// 通知所有界面刷新公会数据
        /// </summary>
        public void NotifyGuildDataChanged()
        {
            OnGuildInfoUpdated?.Invoke();
            OnMemberListUpdated?.Invoke();
            Debug.Log("[GuildManager] 已触发公会数据变化事件");
        }
        
        // ==================== 公会矿山相关 ====================
        
        /// <summary>
        /// 获取公会矿山信息
        /// </summary>
        public async Task<GuildMineInfo> GetGuildMineInfo(string guildID)
        {
            try
            {
                return await dataProvider.GetGuildMineInfo(guildID);
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 获取矿山信息失败: {e.Message}");
                return null;
            }
        }
        
        /// <summary>
        /// 更新公会矿山信息
        /// </summary>
        public async Task UpdateGuildMineInfo(GuildMineInfo mineInfo)
        {
            try
            {
                await dataProvider.UpdateGuildMineInfo(mineInfo);
                Debug.Log($"[GuildManager] 矿山数据已保存: 公会{mineInfo.guildID}, 等级{mineInfo.mineLevel}, 经验{mineInfo.mineExp}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 保存矿山数据失败: {e.Message}");
            }
        }
        
        /// <summary>
        /// 刷新公会矿山（每日重置）
        /// </summary>
        public async Task<GuildMineInfo> RefreshGuildMine(string guildID)
        {
            try
            {
                return await dataProvider.RefreshGuildMine(guildID);
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 刷新矿山失败: {e.Message}");
                return null;
            }
        }
        
        // ========================================
        // 🆕 公会挖掘经验系统
        // ========================================
        
        /// <summary>
        /// 为公会增加挖掘经验
        /// </summary>
        /// <param name="guildID">公会ID</param>
        /// <param name="actionType">行为类型（从CSV配置获取经验值）</param>
        public async Task AddGuildMineExp(string guildID, string actionType)
        {
            try
            {
                // 1. 从配置获取经验值
                int expAmount = GetMineExpRewardFromConfig(actionType);
                if (expAmount == 0)
                {
                    Debug.LogWarning($"[GuildManager] 行为类型 {actionType} 无经验奖励配置");
                    return;
                }
                
                // 2. 获取公会信息
                var guild = await dataProvider.GetGuildInfo(guildID);
                if (guild == null)
                {
                    Debug.LogError($"[GuildManager] 获取公会信息失败: {guildID}");
                    return;
                }
                
                // 3. 增加经验
                int oldExp = guild.mineExp;
                int oldLevel = guild.mineLevel;
                guild.mineExp += expAmount;
                
                Debug.Log($"[GuildManager] 💎 公会挖掘经验 +{expAmount} ({actionType}) | {oldExp} → {guild.mineExp}");
                
                // 4. 检查升级
                bool leveledUp = CheckAndUpgradeGuildMineLevel(guild);
                
                // 5. 保存公会信息（更新缓存并保存到持久化）
                if (myGuild != null && myGuild.guildID == guildID)
                {
                    myGuild.mineExp = guild.mineExp;
                    myGuild.mineLevel = guild.mineLevel;
                }
                
                // 6. 保存数据到持久化存储
                if (dataProvider is MockGuildDataProvider mockProvider)
                {
                    mockProvider.SaveGuildChanges();
                    Debug.Log($"[GuildManager] 📝 公会挖掘数据已保存到本地");
                }
                // TODO: 真实服务器环境下，调用 await dataProvider.UpdateGuildInfo(guild);
                
                // 7. 升级提示
                if (leveledUp)
                {
                    Debug.Log($"[GuildManager] 🎉 公会挖掘等级提升！Lv.{oldLevel} → Lv.{guild.mineLevel} | 稀有度加成: {GetMineLevelRarityBonus(guild.mineLevel) * 100f}%");
                }
                
                // 8. 触发UI刷新
                OnGuildInfoUpdated?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 增加公会挖掘经验失败: {e.Message}");
            }
        }
        
        /// <summary>
        /// 从配置获取挖掘经验奖励值
        /// </summary>
        private int GetMineExpRewardFromConfig(string actionType)
        {
            try
            {
                string configPath = System.IO.Path.Combine(Application.streamingAssetsPath, "Config/GuildMineExpReward.json");
                if (!System.IO.File.Exists(configPath))
                {
                    Debug.LogError($"[GuildManager] 配置文件不存在: {configPath}");
                    return 0;
                }
                
                string json = System.IO.File.ReadAllText(configPath);
                var wrapper = JsonUtility.FromJson<GuildMineExpRewardWrapper>($"{{\"configs\":{json}}}");
                
                if (wrapper?.configs == null)
                {
                    Debug.LogError("[GuildManager] 解析GuildMineExpReward.json失败");
                    return 0;
                }
                
                var config = wrapper.configs.Find(c => c.ActionType == actionType);
                if (config == null)
                {
                    Debug.LogWarning($"[GuildManager] 未找到行为类型配置: {actionType}");
                    return 0;
                }
                
                return config.GuildExp; // 🆕 改为 GuildExp
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 加载经验奖励配置失败: {e.Message}");
                return 0;
            }
        }
        
        /// <summary>
        /// 🆕 从配置获取个人挖掘贡献点奖励
        /// </summary>
        public static int GetPlayerContributionFromConfig(string actionType)
        {
            try
            {
                string configPath = System.IO.Path.Combine(Application.streamingAssetsPath, "Config/GuildMineExpReward.json");
                if (!System.IO.File.Exists(configPath))
                {
                    Debug.LogError($"[GuildManager] 配置文件不存在: {configPath}");
                    return 0;
                }
                
                string json = System.IO.File.ReadAllText(configPath);
                var wrapper = JsonUtility.FromJson<GuildMineExpRewardWrapper>($"{{\"configs\":{json}}}");
                
                if (wrapper?.configs == null)
                {
                    Debug.LogError("[GuildManager] 解析GuildMineExpReward.json失败");
                    return 0;
                }
                
                var config = wrapper.configs.Find(c => c.ActionType == actionType);
                if (config == null)
                {
                    Debug.LogWarning($"[GuildManager] 未找到行为类型配置: {actionType}");
                    return 0;
                }
                
                return config.PlayerContribution;
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 加载个人贡献点配置失败: {e.Message}");
                return 0;
            }
        }
        
        /// <summary>
        /// 检查并升级公会挖掘等级
        /// </summary>
        /// <returns>是否升级了</returns>
        private bool CheckAndUpgradeGuildMineLevel(GuildInfo guild)
        {
            try
            {
                // 加载等级配置
                string configPath = System.IO.Path.Combine(Application.streamingAssetsPath, "Config/GuildMineLevel.json");
                if (!System.IO.File.Exists(configPath))
                {
                    Debug.LogError($"[GuildManager] 配置文件不存在: {configPath}");
                    return false;
                }
                
                string json = System.IO.File.ReadAllText(configPath);
                var wrapper = JsonUtility.FromJson<GuildMineLevelConfigWrapper>($"{{\"configs\":{json}}}");
                
                if (wrapper?.configs == null)
                {
                    Debug.LogError("[GuildManager] 解析GuildMineLevel.json失败");
                    return false;
                }
                
                bool leveledUp = false;
                
                // 循环检查是否可以升级（可能一次性跨多级）
                while (true)
                {
                    var nextLevelConfig = wrapper.configs.Find(c => c.Level == guild.mineLevel + 1);
                    
                    // 已达最高等级
                    if (nextLevelConfig == null)
                    {
                        if (leveledUp)
                        {
                            Debug.Log($"[GuildManager] 已达最高挖掘等级: Lv.{guild.mineLevel}");
                        }
                        break;
                    }
                    
                    // 经验不足
                    if (guild.mineExp < nextLevelConfig.ExpRequired)
                    {
                        break;
                    }
                    
                    // 升级！
                    guild.mineLevel++;
                    leveledUp = true;
                    
                    Debug.Log($"[GuildManager] ⬆️ 挖掘等级提升: Lv.{guild.mineLevel} | 需求经验: {nextLevelConfig.ExpRequired} | 当前经验: {guild.mineExp}");
                }
                
                return leveledUp;
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] 检查等级升级失败: {e.Message}");
                return false;
            }
        }
        
        /// <summary>
        /// 获取挖掘等级的稀有度加成
        /// </summary>
        private float GetMineLevelRarityBonus(int mineLevel)
        {
            try
            {
                string configPath = System.IO.Path.Combine(Application.streamingAssetsPath, "Config/GuildMineLevel.json");
                if (!System.IO.File.Exists(configPath))
                {
                    return 0f;
                }
                
                string json = System.IO.File.ReadAllText(configPath);
                var wrapper = JsonUtility.FromJson<GuildMineLevelConfigWrapper>($"{{\"configs\":{json}}}");
                
                var config = wrapper?.configs?.Find(c => c.Level == mineLevel);
                return config?.RarityBonus ?? 0f;
            }
            catch
            {
                return 0f;
            }
        }
        
        // ========================================
        // 🆕 砍价商人系统
        // ========================================
        
        /// <summary>
        /// 保存砍价数据到后端
        /// </summary>
        public void SaveBargainData(GuildBargainData bargainData)
        {
            try
            {
                // 🔴 验证数据
                if (bargainData == null)
                {
                    Debug.LogError("[GuildManager] 砍价数据为空，无法保存！");
                    return;
                }
                
                // 🔴 更新本地缓存（确保公会成员看到最新数据）
                cachedBargainData[bargainData.bargainID] = bargainData;
                
                // 🔴 记录详细信息（为服务器调试准备）
                Debug.Log($"[GuildManager] ✅ 保存砍价数据：");
                Debug.Log($"  - 砍价ID: {bargainData.bargainID}");
                Debug.Log($"  - 公会ID: {bargainData.guildID}");
                Debug.Log($"  - 当前价格: {bargainData.currentPrice}元宝 (原价: {bargainData.originalPrice})");
                Debug.Log($"  - 砍价次数: {bargainData.bargainRecords.Count}/{bargainData.maxBargainCount}");
                Debug.Log($"  - 是否购买: {bargainData.isPurchased}");
                Debug.Log($"  - 最新砍价记录:");
                for (int i = Math.Max(0, bargainData.bargainRecords.Count - 3); i < bargainData.bargainRecords.Count; i++)
                {
                    var record = bargainData.bargainRecords[i];
                    Debug.Log($"    [{i+1}] {record.playerName} 砍了 {record.bargainAmount}元宝");
                }
                
                // 🔴 触发事件，通知所有监听者（包括UI）数据已更新
                OnBargainDataUpdated?.Invoke(bargainData);
                Debug.Log($"[GuildManager] 🔔 已触发OnBargainDataUpdated事件，通知{(OnBargainDataUpdated?.GetInvocationList().Length ?? 0)}个监听者");
                
                // TODO: 🔴 实现后端保存逻辑
                // 当接入服务器时，调用以下接口：
                // await dataProvider.SaveBargainData(bargainData);
                // 
                // 服务器端需要实现的功能：
                // 1. 保存砍价数据到数据库（bargainID为主键）
                // 2. 保存所有砍价记录（bargainRecords），包括playerID、playerName、bargainAmount、timestamp
                // 3. 更新公会砍价活动状态（currentPrice、bargainRecords count）
                // 4. 如果已购买，记录购买者信息（purchaserPlayerID、purchaseTime）
                // 5. 广播给公会所有在线成员（WebSocket/长轮询）
                // 6. 返回保存成功/失败状态
                
                Debug.Log($"[GuildManager] ⚠️ 砍价数据已缓存并通知，等待服务器接口实现后自动同步");
                
                // 🔴 Mock模式：持久化到本地文件
                SaveBargainDataToFile(bargainData);
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] ❌ 保存砍价数据失败: {e.Message}\n{e.StackTrace}");
            }
        }
        
        /// <summary>
        /// 从后端加载砍价数据
        /// </summary>
        public Task<GuildBargainData> LoadBargainData(string bargainID)
        {
            try
            {
                // 🔴 优先从缓存读取（确保实时性）
                if (cachedBargainData.TryGetValue(bargainID, out var cachedData))
                {
                    Debug.Log($"[GuildManager] ✅ 从缓存加载砍价数据: {bargainID}");
                    Debug.Log($"  - 当前价格: {cachedData.currentPrice}元宝");
                    Debug.Log($"  - 砍价人数: {cachedData.bargainRecords.Count}/{cachedData.maxBargainCount}");
                    return Task.FromResult(cachedData);
                }
                
                // TODO: 🔴 实现后端加载逻辑
                // 当接入服务器时，调用以下接口：
                // var data = await dataProvider.LoadBargainData(bargainID);
                // if (data != null)
                // {
                //     cachedBargainData[bargainID] = data;  // 更新缓存
                //     OnBargainDataUpdated?.Invoke(data);    // 触发事件
                // }
                // return data;
                
                Debug.LogWarning($"[GuildManager] LoadBargainData 缓存中无数据，且后端逻辑尚未实现，返回null");
                return Task.FromResult<GuildBargainData>(null);
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] ❌ 加载砍价数据失败: {e.Message}");
                return Task.FromResult<GuildBargainData>(null);
            }
        }
        
        /// <summary>
        /// 获取公会当前的砍价活动
        /// </summary>
        public Task<GuildBargainData> GetCurrentBargain(string guildID)
        {
            try
            {
                // 🔴 先尝试从缓存中找到属于该公会且未过期的砍价活动
                foreach (var kvp in cachedBargainData)
                {
                    var data = kvp.Value;
                    if (data.guildID == guildID && !data.IsExpired() && data.IsActive())
                    {
                        Debug.Log($"[GuildManager] ✅ 从缓存获取公会当前砍价活动");
                        Debug.Log($"  - 砍价ID: {data.bargainID}");
                        Debug.Log($"  - 当前价格: {data.currentPrice}元宝");
                        Debug.Log($"  - 砍价人数: {data.bargainRecords.Count}");
                        return Task.FromResult(data);
                    }
                }
                
                // TODO: 🔴 实现后端逻辑
                // 当接入服务器时，调用以下接口：
                // var data = await dataProvider.GetCurrentBargain(guildID);
                // if (data != null)
                // {
                //     cachedBargainData[data.bargainID] = data;  // 更新缓存
                //     OnBargainDataUpdated?.Invoke(data);         // 触发事件
                // }
                // return data;
                
                Debug.LogWarning($"[GuildManager] GetCurrentBargain 缓存中无数据，且后端逻辑尚未实现，返回null");
                return Task.FromResult<GuildBargainData>(null);
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] ❌ 获取当前砍价活动失败: {e.Message}");
                return Task.FromResult<GuildBargainData>(null);
            }
        }
        
        /// <summary>
        /// 获取或创建今日的砍价活动（Mock模式专用，一天只创建一次）
        /// </summary>
        public GuildBargainData GetOrCreateDailyBargain(string guildID)
        {
            try
            {
                var today = DateTime.Now.Date;
                var todayUnix = new DateTimeOffset(today).ToUnixTimeSeconds();
                var tomorrowUnix = new DateTimeOffset(today.AddDays(1)).ToUnixTimeSeconds();
                
                // 🔴 检查是否已有今天的砍价数据
                foreach (var kvp in cachedBargainData)
                {
                    var data = kvp.Value;
                    if (data.guildID == guildID && data.IsActive())
                    {
                        var dataDate = DateTimeOffset.FromUnixTimeSeconds(data.startTime).LocalDateTime.Date;
                        if (dataDate == today)
                        {
                            Debug.Log($"[GuildManager] ✅ 找到今日砍价活动（{data.bargainID}）");
                            Debug.Log($"  - 当前价格: {data.currentPrice}元宝");
                            Debug.Log($"  - 砍价人数: {data.bargainRecords.Count}/{data.maxBargainCount}");
                            return data;
                        }
                    }
                }
                
                // 🔴 没有今天的数据，创建新的砍价活动
                Debug.Log($"[GuildManager] 🔄 今日砍价活动不存在，创建新活动");
                
                // 从配置中随机选择商品
                var config = ConfigManager.Instance.GetRandomGuildBargainMerchantConfig();
                if (config == null)
                {
                    Debug.LogError("[GuildManager] ❌ 无法获取砍价商人配置");
                    return null;
                }
                
                var bargainID = $"bargain_{guildID}_{today:yyyyMMdd}";
                var newBargain = new GuildBargainData
                {
                    bargainID = bargainID,
                    guildID = guildID,
                    startTime = todayUnix,
                    endTime = tomorrowUnix,
                    items = config.GetItems(),
                    originalPrice = config.OriginalPrice,
                    currentPrice = config.OriginalPrice,
                    minPrice = config.MinPrice,
                    maxBargainCount = config.MaxBargainers,
                    bargainRecords = new List<BargainRecord>(),
                    isPurchased = false
                };
                
                // 保存到缓存和持久化
                cachedBargainData[bargainID] = newBargain;
                SaveBargainData(newBargain);
                
                Debug.Log($"[GuildManager] ✅ 创建今日砍价活动成功");
                Debug.Log($"  - 砍价ID: {bargainID}");
                Debug.Log($"  - 商品数量: {newBargain.items.Count}");
                Debug.Log($"  - 原价: {newBargain.originalPrice}元宝");
                Debug.Log($"  - 最低价: {newBargain.minPrice}元宝");
                
                return newBargain;
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] ❌ 创建今日砍价活动失败: {e.Message}");
                return null;
            }
        }
        
        /// <summary>
        /// 刷新公会砍价数据（从服务器同步最新数据）
        /// </summary>
        public Task<GuildBargainData> RefreshBargainData(string bargainID)
        {
            try
            {
                // TODO: 🔴 实现后端刷新逻辑
                // var data = await dataProvider.LoadBargainData(bargainID);
                // if (data != null)
                // {
                //     cachedBargainData[bargainID] = data;
                //     OnBargainDataUpdated?.Invoke(data);
                //     Debug.Log($"[GuildManager] ✅ 刷新砍价数据成功，共{data.bargainRecords.Count}条记录");
                // }
                // return data;
                
                // 🔴 暂时返回缓存数据
                if (cachedBargainData.TryGetValue(bargainID, out var cachedData))
                {
                    Debug.Log($"[GuildManager] ⚠️ 刷新功能尚未实现，返回缓存数据");
                    return Task.FromResult(cachedData);
                }
                
                return Task.FromResult<GuildBargainData>(null);
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] ❌ 刷新砍价数据失败: {e.Message}");
                return Task.FromResult<GuildBargainData>(null);
            }
        }
        
        // ========================================
        // 🔴 砍价数据持久化（Mock模式专用）
        // ========================================
        
        /// <summary>
        /// 获取砍价数据保存目录
        /// </summary>
        private string GetBargainDataPath()
        {
            string dir = System.IO.Path.Combine(UnityEngine.Application.persistentDataPath, "GuildBargainData");
            if (!System.IO.Directory.Exists(dir))
            {
                System.IO.Directory.CreateDirectory(dir);
            }
            return dir;
        }
        
        /// <summary>
        /// 保存砍价数据到本地文件
        /// </summary>
        private void SaveBargainDataToFile(GuildBargainData bargainData)
        {
            try
            {
                string dir = GetBargainDataPath();
                string filePath = System.IO.Path.Combine(dir, $"{bargainData.bargainID}.json");
                
                // 包装为可序列化的结构
                var wrapper = new GuildBargainDataWrapper
                {
                    data = bargainData
                };
                
                string json = JsonUtility.ToJson(wrapper, true);
                System.IO.File.WriteAllText(filePath, json);
                
                Debug.Log($"[GuildManager] 💾 砍价数据已保存到文件: {filePath}");
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] ❌ 保存砍价数据到文件失败: {e.Message}");
            }
        }
        
        /// <summary>
        /// 加载所有砍价数据（从本地文件）
        /// </summary>
        private void LoadAllBargainData()
        {
            try
            {
                string dir = GetBargainDataPath();
                if (!System.IO.Directory.Exists(dir))
                {
                    Debug.Log("[GuildManager] 砍价数据目录不存在，跳过加载");
                    return;
                }
                
                var files = System.IO.Directory.GetFiles(dir, "*.json");
                int loadedCount = 0;
                int expiredCount = 0;
                
                foreach (var filePath in files)
                {
                    try
                    {
                        string json = System.IO.File.ReadAllText(filePath);
                        var wrapper = JsonUtility.FromJson<GuildBargainDataWrapper>(json);
                        
                        if (wrapper?.data != null)
                        {
                            var data = wrapper.data;
                            
                            // 🔴 只加载未过期的数据
                            if (!data.IsExpired())
                            {
                                cachedBargainData[data.bargainID] = data;
                                loadedCount++;
                                Debug.Log($"[GuildManager] ✅ 加载砍价数据: {data.bargainID} (价格: {data.currentPrice}元宝, 砍价人数: {data.bargainRecords.Count})");
                            }
                            else
                            {
                                // 删除过期的文件
                                System.IO.File.Delete(filePath);
                                expiredCount++;
                                Debug.Log($"[GuildManager] 🗑️ 删除过期砍价数据: {data.bargainID}");
                            }
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning($"[GuildManager] 加载文件失败 {filePath}: {e.Message}");
                    }
                }
                
                Debug.Log($"[GuildManager] 📂 砍价数据加载完成: {loadedCount}个有效, {expiredCount}个已过期");
            }
            catch (Exception e)
            {
                Debug.LogError($"[GuildManager] ❌ 加载砍价数据失败: {e.Message}");
            }
        }
    }
    
    // ========================================
    // 🆕 配置数据结构
    // ========================================
    
    [System.Serializable]
    public class GuildMineExpRewardConfig
    {
        public string ActionType;
        public int GuildExp;              // 🆕 公会挖掘经验
        public int PlayerContribution;    // 🆕 个人挖掘贡献点
        public string Description;
    }
    
    [System.Serializable]
    public class GuildMineExpRewardWrapper
    {
        public List<GuildMineExpRewardConfig> configs;
    }
    
    [System.Serializable]
    public class GuildMineLevelConfig
    {
        public int Level;
        public int ExpRequired;
        public float RarityBonus;
        public string Description;
    }
    
    [System.Serializable]
    public class GuildMineLevelConfigWrapper
    {
        public List<GuildMineLevelConfig> configs;
    }
    
    /// <summary>
    /// 砍价数据包装器（用于JSON序列化）
    /// </summary>
    [System.Serializable]
    public class GuildBargainDataWrapper
    {
        public GuildBargainData data;
    }
}

