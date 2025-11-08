using System;
using System.Collections.Generic;
using UnityEngine;

namespace GuildSystem
{
    /// <summary>
    /// 公会信息
    /// </summary>
    [Serializable]
    public class GuildInfo
    {
        public string guildID;              // 公会ID（唯一）
        public string guildName;            // 公会名称
        public string guildNotice;          // 公会公告
        public string leaderPlayerID;       // 盟主玩家ID
        public string leaderPlayerName;     // 盟主名称
        public string leaderWechat;         // 盟主微信（可选）
        
        public int level;                   // 公会等级
        public int exp;                     // 公会经验
        public int mineLevel;               // 🆕 公会挖掘等级
        public int mineExp;                 // 🆕 公会挖掘经验
        public int honorPoints;             // 🆕 公会荣誉点
        public List<int> unlockedHonors;    // 🆕 已解锁的荣誉ID列表
        public long totalPower;             // 总战力（所有成员身价总和）
        public int guildCoin;               // 公会币
        
        public int memberCount;             // 当前成员数量
        public int memberLimit;             // 成员上限
        
        public long createTime;             // 创建时间戳
        public long lastActiveTime;         // 最后活跃时间
        
        public int ranking;                 // 排名（按总战力）
        
        // 🆕 加入设置
        public bool requireApproval;        // 是否需要审批（false=自动加入，true=需要盟主审批）
        public int minPowerRequired;        // 最低战力要求（0=无要求）
        public int minLevelRequired;        // 最低等级要求（0=无要求）
        
        // 扩展字段（便于后续服务端扩展）
        public string extraDataJson;       // JSON格式的扩展数据
        
        public GuildInfo()
        {
            guildID = Guid.NewGuid().ToString();
            createTime = DateTime.Now.ToBinary();
            lastActiveTime = DateTime.Now.ToBinary();
            level = 1;
            exp = 0;
            mineLevel = 1;      // 🆕 挖掘等级从1开始
            mineExp = 0;        // 🆕 挖掘经验从0开始
            honorPoints = 0;    // 🆕 荣誉点从0开始
            unlockedHonors = new List<int>();  // 🆕 初始化已解锁荣誉列表
            guildCoin = 0;
            memberCount = 1;
            memberLimit = 20;
            extraDataJson = "{}";
        }
    }
    
    /// <summary>
    /// 公会成员信息
    /// </summary>
    [Serializable]
    public class GuildMember
    {
        public string playerID;             // 玩家ID
        public string playerName;           // 玩家名称
        public int playerLevel;             // 玩家等级
        public long playerPower;            // 玩家战力（身价）
        
        public string guildID;              // 所属公会ID
        public GuildRole role;              // 公会职位
        public int contribution;            // 累计贡献值
        public int dailyContribution;       // 今日贡献
        
        public long joinTime;               // 加入时间戳
        public long lastActiveTime;         // 最后活跃时间
        public long lastContributionTime;   // 最后贡献时间
        
        // 统计数据
        public int totalDonation;           // 总捐献次数
        public int weeklyActivity;          // 本周活跃度
        
        public GuildMember()
        {
            joinTime = DateTime.Now.ToBinary();
            lastActiveTime = DateTime.Now.ToBinary();
            role = GuildRole.Member;
            contribution = 0;
            dailyContribution = 0;
        }
    }
    
    /// <summary>
    /// 公会职位
    /// </summary>
    public enum GuildRole
    {
        Member = 0,      // 普通成员
        Elite = 1,       // 精英
        Officer = 2,     // 官员
        ViceLeader = 3,  // 副盟主
        Leader = 4       // 盟主
    }
    
    /// <summary>
    /// 公会申请
    /// </summary>
    [Serializable]
    public class GuildApplication
    {
        public string applicationID;
        public string guildID;
        public string playerID;
        public string playerName;
        public int playerLevel;
        public long playerPower;
        public long applyTime;
        public ApplicationStatus status;
        
        public GuildApplication()
        {
            applicationID = Guid.NewGuid().ToString();
            applyTime = DateTime.Now.ToBinary();
            status = ApplicationStatus.Pending;
        }
    }
    
    public enum ApplicationStatus
    {
        Pending,    // 待审核
        Approved,   // 已通过
        Rejected    // 已拒绝
    }
    
    /// <summary>
    /// 公会操作日志
    /// </summary>
    [Serializable]
    public class GuildLog
    {
        public string logID;
        public string guildID;
        public GuildLogType type;
        public string playerID;
        public string playerName;
        public string targetID;          // 目标玩家ID（如果有）
        public string content;           // 日志内容
        public long timestamp;
        
        public GuildLog()
        {
            logID = Guid.NewGuid().ToString();
            timestamp = DateTime.Now.ToBinary();
        }
    }
    
    public enum GuildLogType
    {
        Create,         // 创建公会
        Join,           // 加入公会
        Leave,          // 离开公会
        Kick,           // 被踢出
        Promote,        // 晋升
        Demote,         // 降职
        Donate,         // 捐献
        LevelUp,        // 升级
        Notice,         // 公告
        Dissolve        // 解散
    }
}

