using System.Collections.Generic;
using System.Threading.Tasks;

namespace GuildSystem
{
    /// <summary>
    /// 公会数据提供者接口
    /// 定义所有公会数据操作的标准接口
    /// 本地Mock和服务端实现都遵循这个接口
    /// 
    /// 🎯 关键设计：后续切换服务端只需要换实现类，所有游戏逻辑代码不变！
    /// </summary>
    public interface IGuildDataProvider
    {
        // ==================== 公会列表与查询 ====================
        
        /// <summary>
        /// 获取公会列表（按排名）
        /// </summary>
        Task<List<GuildInfo>> GetGuildList(int page = 0, int pageSize = 20);
        
        /// <summary>
        /// 获取公会详细信息
        /// </summary>
        Task<GuildInfo> GetGuildInfo(string guildID);
        
        /// <summary>
        /// 搜索公会（按名称）
        /// </summary>
        Task<List<GuildInfo>> SearchGuilds(string keyword);
        
        /// <summary>
        /// 获取推荐公会列表
        /// </summary>
        Task<List<GuildInfo>> GetRecommendedGuilds();
        
        // ==================== 公会操作 ====================
        
        /// <summary>
        /// 创建公会
        /// </summary>
        Task<(bool success, string guildID, string message)> CreateGuild(string guildName, string notice);
        
        /// <summary>
        /// 申请加入公会
        /// </summary>
        Task<(bool success, string message)> ApplyToGuild(string guildID);
        
        /// <summary>
        /// 快速加入（随机匹配）
        /// </summary>
        Task<(bool success, string guildID, string message)> QuickJoinGuild();
        
        /// <summary>
        /// 退出公会
        /// </summary>
        Task<(bool success, string message)> LeaveGuild();
        
        /// <summary>
        /// 解散公会（仅盟主）
        /// </summary>
        Task<(bool success, string message)> DissolveGuild(string guildID);
        
        // ==================== 成员管理 ====================
        
        /// <summary>
        /// 获取公会成员列表
        /// </summary>
        Task<List<GuildMember>> GetGuildMembers(string guildID);
        
        /// <summary>
        /// 获取成员详细信息
        /// </summary>
        Task<GuildMember> GetMemberInfo(string guildID, string playerID);
        
        /// <summary>
        /// 踢出成员（盟主/管理员）
        /// </summary>
        Task<(bool success, string message)> KickMember(string guildID, string playerID);
        
        /// <summary>
        /// 晋升成员
        /// </summary>
        Task<(bool success, string message)> PromoteMember(string guildID, string playerID, GuildRole newRole);
        
        /// <summary>
        /// 转让盟主
        /// </summary>
        Task<(bool success, string message)> TransferLeadership(string guildID, string newLeaderID);
        
        // ==================== 公会功能 ====================
        
        /// <summary>
        /// 发布公告（盟主/管理员）
        /// </summary>
        Task<(bool success, string message)> UpdateNotice(string guildID, string notice);
        
        /// <summary>
        /// 捐献（增加公会经验和个人贡献）
        /// </summary>
        Task<(bool success, int addedExp, int addedContribution)> Donate(string guildID, int amount);
        
        /// <summary>
        /// 领取每日福利
        /// </summary>
        Task<(bool success, Dictionary<string, int> rewards)> ClaimDailyReward(string guildID);
        
        /// <summary>
        /// 获取公会日志
        /// </summary>
        Task<List<GuildLog>> GetGuildLogs(string guildID, int count = 50);
        
        // ==================== 申请管理 ====================
        
        /// <summary>
        /// 获取待审核申请列表（盟主/管理员）
        /// </summary>
        Task<List<GuildApplication>> GetPendingApplications(string guildID);
        
        /// <summary>
        /// 处理申请
        /// </summary>
        Task<(bool success, string message)> HandleApplication(string applicationID, bool approve);
        
        // ==================== 排行榜 ====================
        
        /// <summary>
        /// 获取公会排行榜
        /// </summary>
        Task<List<GuildInfo>> GetGuildRanking(int topN = 100);
        
        /// <summary>
        /// 获取我的公会排名
        /// </summary>
        Task<int> GetMyGuildRanking();
        
        // ==================== 数据更新 ====================
        
        /// <summary>
        /// 更新成员数据（贡献、活跃度等）
        /// </summary>
        Task UpdateMemberData(GuildMember member);
        
        /// <summary>
        /// 更新公会数据（经验、等级等）
        /// </summary>
        Task UpdateGuildData(GuildInfo guild);
        
        // ==================== 公会矿山 ====================
        
        /// <summary>
        /// 获取公会矿山信息
        /// </summary>
        Task<GuildMineInfo> GetGuildMineInfo(string guildID);
        
        /// <summary>
        /// 更新公会矿山信息
        /// </summary>
        Task UpdateGuildMineInfo(GuildMineInfo mineInfo);
        
        /// <summary>
        /// 刷新公会矿山（每日重置）
        /// </summary>
        Task<GuildMineInfo> RefreshGuildMine(string guildID);
    }
}

