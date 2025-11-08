using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace GuildSystem
{
    /// <summary>
    /// Mock公会数据提供者 - 本地开发用
    /// 模拟多个玩家和公会，存储在本地JSON
    /// 
    /// 🎯 关键：接口完全符合服务端标准，后续无缝切换！
    /// </summary>
    public class MockGuildDataProvider : IGuildDataProvider
    {
        private const string MOCK_GUILDS_KEY = "MockGuilds";
        private const string MOCK_MEMBERS_KEY = "MockGuildMembers";
        private const string MOCK_APPLICATIONS_KEY = "MockGuildApplications";
        private const string MOCK_LOGS_KEY = "MockGuildLogs";
        
        private List<GuildInfo> mockGuilds = new List<GuildInfo>();
        private List<GuildMember> mockMembers = new List<GuildMember>();
        private List<GuildApplication> mockApplications = new List<GuildApplication>();
        private List<GuildLog> mockLogs = new List<GuildLog>();
        
        public MockGuildDataProvider()
        {
            LoadMockData();
            
            // 如果没有mock数据，生成一些
            if (mockGuilds.Count == 0)
            {
                GenerateMockGuilds();
            }
        }
        
        // ==================== 加载/保存Mock数据 ====================
        
        private void LoadMockData()
        {
            // 从PlayerPrefs加载mock数据
            if (PlayerPrefs.HasKey(MOCK_GUILDS_KEY))
            {
                string json = PlayerPrefs.GetString(MOCK_GUILDS_KEY);
                var wrapper = JsonUtility.FromJson<GuildListWrapper>("{\"items\":" + json + "}");
                mockGuilds = new List<GuildInfo>(wrapper.items);
            }
            
            if (PlayerPrefs.HasKey(MOCK_MEMBERS_KEY))
            {
                string json = PlayerPrefs.GetString(MOCK_MEMBERS_KEY);
                var wrapper = JsonUtility.FromJson<MemberListWrapper>("{\"items\":" + json + "}");
                mockMembers = new List<GuildMember>(wrapper.items);
            }
            
            Debug.Log($"[MockGuild] 加载Mock数据: {mockGuilds.Count}个公会, {mockMembers.Count}个成员");
        }
        
        private void SaveMockData()
        {
            // 保存到PlayerPrefs
            string guildsJson = JsonUtility.ToJson(new GuildListWrapper { items = mockGuilds.ToArray() });
            PlayerPrefs.SetString(MOCK_GUILDS_KEY, guildsJson.Substring(9, guildsJson.Length - 10)); // 移除wrapper
            
            string membersJson = JsonUtility.ToJson(new MemberListWrapper { items = mockMembers.ToArray() });
            PlayerPrefs.SetString(MOCK_MEMBERS_KEY, membersJson.Substring(9, membersJson.Length - 10));
            
            PlayerPrefs.Save();
        }
        
        /// <summary>
        /// 🆕 公开方法：保存公会数据变更（用于外部直接修改mockGuilds中的对象后保存）
        /// </summary>
        public void SaveGuildChanges()
        {
            SaveMockData();
        }
        
        /// <summary>
        /// 生成测试用的mock公会数据
        /// </summary>
        private void GenerateMockGuilds()
        {
            string[] guildNames = {
                "挖宝联盟", "盗墓天团", "寻宝工会", "财富帮", "掘金者",
                "宝藏猎人", "古墓探索队", "财神殿", "聚宝阁", "藏宝阁"
            };
            
            for (int i = 0; i < guildNames.Length; i++)
            {
                // 生成随机等级（1-5级）
                int guildLevel = UnityEngine.Random.Range(1, 6);
                
                // 🆕 根据GuildConfig.csv的配置生成经验值
                // GuildConfig: 1级=0, 2级=5000, 3级=15000, 4级=35000, 5级=70000
                int[] levelExpRanges = { 0, 5000, 15000, 35000, 70000, 120000 };
                int minExp = levelExpRanges[guildLevel - 1];
                int maxExp = guildLevel < 5 ? levelExpRanges[guildLevel] : levelExpRanges[guildLevel - 1] + 50000;
                int guildExp = UnityEngine.Random.Range(minExp, maxExp);
                
                // 🆕 根据GuildConfig.csv设置成员上限
                // GuildConfig: 1级=20, 2级=30, 3级=40, 4级=50, 5级=60
                int[] memberLimits = { 20, 30, 40, 50, 60, 70, 80, 90, 100, 120 };
                int memberLimit = memberLimits[guildLevel - 1];
                
                var guild = new GuildInfo
                {
                    guildID = $"mock_guild_{i+1}",
                    guildName = guildNames[i],
                    guildNotice = $"欢迎加入{guildNames[i]}！一起挖宝致富！",
                    leaderPlayerID = $"mock_player_{i*10 + 1}",
                    leaderPlayerName = $"玩家{i*10 + 1}",
                    level = guildLevel,
                    exp = guildExp,
                    totalPower = UnityEngine.Random.Range(10000, 1000000),
                    guildCoin = UnityEngine.Random.Range(1000, 50000),
                    memberCount = UnityEngine.Random.Range(5, memberLimit),
                    memberLimit = memberLimit,
                    ranking = i + 1,
                    createTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - UnityEngine.Random.Range(0, 2592000), // 最近30天内创建
                    lastActiveTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                    // 🆕 加入设置（一半需要审批，一半自动加入）
                    requireApproval = (i % 2 == 0),  // 偶数公会需要审批
                    minPowerRequired = i < 5 ? 0 : UnityEngine.Random.Range(1000, 50000),
                    minLevelRequired = i < 5 ? 0 : UnityEngine.Random.Range(1, 20)
                };
                
                mockGuilds.Add(guild);
                
                // 为每个公会生成一些成员
                GenerateMockMembersForGuild(guild, guild.memberCount);
            }
            
            SaveMockData();
            Debug.Log($"[MockGuild] 生成了{mockGuilds.Count}个测试公会");
        }
        
        private void GenerateMockMembersForGuild(GuildInfo guild, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var member = new GuildMember
                {
                    playerID = $"mock_player_{guild.guildID}_{i}",
                    playerName = $"玩家{UnityEngine.Random.Range(1, 9999)}",
                    playerLevel = UnityEngine.Random.Range(1, 50),
                    playerPower = UnityEngine.Random.Range(1000, 100000),
                    guildID = guild.guildID,
                    role = i == 0 ? GuildRole.Leader : (i < 3 ? GuildRole.Officer : GuildRole.Member),
                    contribution = UnityEngine.Random.Range(100, 10000),
                    dailyContribution = UnityEngine.Random.Range(0, 500)
                };
                
                mockMembers.Add(member);
            }
        }
        
        // ==================== 接口实现 ====================
        
        public async Task<List<GuildInfo>> GetGuildList(int page = 0, int pageSize = 20)
        {
            // 模拟网络延迟
            await Task.Delay(100);
            
            // 🆕 按总战力排序（从高到低），并更新排名
            var sorted = mockGuilds.OrderByDescending(g => g.totalPower).ToList();
            
            // 🆕 更新排名
            for (int i = 0; i < sorted.Count; i++)
            {
                sorted[i].ranking = i + 1;
            }
            
            // 保存更新后的排名
            SaveMockData();
            
            return sorted.Skip(page * pageSize).Take(pageSize).ToList();
        }
        
        public async Task<GuildInfo> GetGuildInfo(string guildID)
        {
            await Task.Delay(50);
            return mockGuilds.FirstOrDefault(g => g.guildID == guildID);
        }
        
        public async Task<List<GuildInfo>> SearchGuilds(string keyword)
        {
            await Task.Delay(100);
            return mockGuilds.Where(g => g.guildName.Contains(keyword)).ToList();
        }
        
        public async Task<List<GuildInfo>> GetRecommendedGuilds()
        {
            await Task.Delay(100);
            // 推荐成员未满的公会
            return mockGuilds.Where(g => g.memberCount < g.memberLimit)
                            .OrderByDescending(g => g.level)
                            .Take(10)
                            .ToList();
        }
        
        public async Task<(bool success, string guildID, string message)> CreateGuild(string guildName, string notice)
        {
            await Task.Delay(100);
            
            // 检查名称是否重复
            if (mockGuilds.Any(g => g.guildName == guildName))
            {
                return (false, "", "公会名称已存在");
            }
            
            // 创建新公会（等级1，经验0开始）
            var newGuild = new GuildInfo
            {
                guildID = $"guild_{Guid.NewGuid().ToString().Substring(0, 8)}",
                guildName = guildName,
                guildNotice = notice,
                leaderPlayerID = GetCurrentPlayerID(),
                leaderPlayerName = GetCurrentPlayerName(),
                level = 1,              // 🆕 初始等级1
                exp = 0,                // 🆕 初始经验0
                guildCoin = 0,          // 🆕 初始公会币0
                memberCount = 1,
                memberLimit = 20,
                totalPower = GetCurrentPlayerPower(),
                ranking = mockGuilds.Count + 1,
                createTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                lastActiveTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };
            
            mockGuilds.Add(newGuild);
            
            // 添加盟主为成员
            var leaderMember = new GuildMember
            {
                playerID = newGuild.leaderPlayerID,
                playerName = newGuild.leaderPlayerName,
                guildID = newGuild.guildID,
                role = GuildRole.Leader,
                playerPower = GetCurrentPlayerPower(),
                contribution = 0,  // 正式环境：从0开始
                dailyContribution = 0
            };
            mockMembers.Add(leaderMember);
            
            // 🆕 自动添加一个NPC成员（用于测试盟主操作）
            var npcMember = new GuildMember
            {
                playerID = $"npc_member_{newGuild.guildID}",
                playerName = "测试NPC",
                playerLevel = UnityEngine.Random.Range(10, 30),
                playerPower = UnityEngine.Random.Range(5000, 50000),
                guildID = newGuild.guildID,
                role = GuildRole.Member,
                contribution = UnityEngine.Random.Range(100, 1000),
                dailyContribution = UnityEngine.Random.Range(10, 100)
            };
            mockMembers.Add(npcMember);
            
            // 🆕 更新成员数量
            newGuild.memberCount = 2;
            newGuild.totalPower += npcMember.playerPower;
            
            SaveMockData();
            
            // 🆕 初始化公会矿山（等待GuildMineManager加载完成）
            InitializeGuildMineAsync(newGuild.guildID);
            
            return (true, newGuild.guildID, "公会创建成功！");
        }
        
        public async Task<(bool success, string message)> ApplyToGuild(string guildID)
        {
            await Task.Delay(100);
            
            var guild = mockGuilds.FirstOrDefault(g => g.guildID == guildID);
            if (guild == null)
            {
                return (false, "公会不存在");
            }
            
            if (guild.memberCount >= guild.memberLimit)
            {
                return (false, "公会已满员");
            }
            
            // Mock: 直接加入（真实服务器会创建申请记录）
            var newMember = new GuildMember
            {
                playerID = GetCurrentPlayerID(),
                playerName = GetCurrentPlayerName(),
                guildID = guildID,
                role = GuildRole.Member,
                playerPower = GetCurrentPlayerPower(),
                contribution = 0,  // 正式环境：从0开始
                dailyContribution = 0
            };
            
            mockMembers.Add(newMember);
            guild.memberCount++;
            guild.totalPower += newMember.playerPower;
            
            SaveMockData();
            
            return (true, "加入公会成功！");
        }
        
        public async Task<(bool success, string guildID, string message)> QuickJoinGuild()
        {
            await Task.Delay(100);
            
            // 🆕 获取当前玩家信息
            int playerLevel = 1;  // TODO: 从PlayerData获取
            long playerPower = GetCurrentPlayerPower();
            
            // 🆕 找一个符合条件的公会：
            // 1. 未满员
            // 2. 不需要审批（requireApproval = false）
            // 3. 满足战力/等级要求
            var availableGuild = mockGuilds
                .Where(g => g.memberCount < g.memberLimit)
                .Where(g => !g.requireApproval)  // 🎯 只找自动加入的公会
                .Where(g => playerPower >= g.minPowerRequired)
                .Where(g => playerLevel >= g.minLevelRequired)
                .OrderByDescending(g => g.level)
                .FirstOrDefault();
            
            if (availableGuild == null)
            {
                return (false, "", "暂无可快速加入的公会，请尝试申请加入或创建公会");
            }
            
            var result = await ApplyToGuild(availableGuild.guildID);
            return (result.success, availableGuild.guildID, result.message);
        }
        
        public async Task<(bool success, string message)> LeaveGuild()
        {
            await Task.Delay(100);
            
            string playerID = GetCurrentPlayerID();
            var memberInfo = mockMembers.FirstOrDefault(m => m.playerID == playerID);
            
            if (memberInfo == null)
            {
                return (false, "你还未加入公会");
            }
            
            if (memberInfo.role == GuildRole.Leader)
            {
                return (false, "盟主不能直接退出，请先转让盟主或解散公会");
            }
            
            var guild = mockGuilds.FirstOrDefault(g => g.guildID == memberInfo.guildID);
            if (guild != null)
            {
                guild.memberCount--;
                guild.totalPower -= memberInfo.playerPower;
            }
            
            mockMembers.Remove(memberInfo);
            SaveMockData();
            
            return (true, "已退出公会");
        }
        
        public async Task<(bool success, string message)> DissolveGuild(string guildID)
        {
            await Task.Delay(100);
            
            var guild = mockGuilds.FirstOrDefault(g => g.guildID == guildID);
            if (guild == null)
            {
                return (false, "公会不存在");
            }
            
            if (guild.leaderPlayerID != GetCurrentPlayerID())
            {
                return (false, "只有盟主可以解散公会");
            }
            
            // 移除所有成员
            mockMembers.RemoveAll(m => m.guildID == guildID);
            mockGuilds.Remove(guild);
            
            SaveMockData();
            
            return (true, "公会已解散");
        }
        
        public async Task<List<GuildMember>> GetGuildMembers(string guildID)
        {
            await Task.Delay(50);
            return mockMembers.Where(m => m.guildID == guildID)
                             .OrderByDescending(m => m.role)
                             .ThenByDescending(m => m.contribution)
                             .ToList();
        }
        
        public async Task<GuildMember> GetMemberInfo(string guildID, string playerID)
        {
            await Task.Delay(50);
            return mockMembers.FirstOrDefault(m => m.guildID == guildID && m.playerID == playerID);
        }
        
        public async Task<(bool success, string message)> KickMember(string guildID, string playerID)
        {
            await Task.Delay(100);
            
            var member = mockMembers.FirstOrDefault(m => m.guildID == guildID && m.playerID == playerID);
            if (member == null)
            {
                return (false, "成员不存在");
            }
            
            if (member.role == GuildRole.Leader)
            {
                return (false, "不能踢出盟主");
            }
            
            var guild = mockGuilds.FirstOrDefault(g => g.guildID == guildID);
            if (guild != null)
            {
                guild.memberCount--;
                guild.totalPower -= member.playerPower;
            }
            
            mockMembers.Remove(member);
            SaveMockData();
            
            return (true, "成员已被踢出");
        }
        
        public async Task<(bool success, string message)> PromoteMember(string guildID, string playerID, GuildRole newRole)
        {
            await Task.Delay(100);
            
            var member = mockMembers.FirstOrDefault(m => m.guildID == guildID && m.playerID == playerID);
            if (member == null)
            {
                return (false, "成员不存在");
            }
            
            member.role = newRole;
            SaveMockData();
            
            return (true, $"成员已晋升为{newRole}");
        }
        
        public async Task<(bool success, string message)> TransferLeadership(string guildID, string newLeaderID)
        {
            await Task.Delay(100);
            
            var guild = mockGuilds.FirstOrDefault(g => g.guildID == guildID);
            var newLeader = mockMembers.FirstOrDefault(m => m.guildID == guildID && m.playerID == newLeaderID);
            var oldLeader = mockMembers.FirstOrDefault(m => m.guildID == guildID && m.role == GuildRole.Leader);
            
            if (guild == null || newLeader == null)
            {
                return (false, "操作失败");
            }
            
            // 交换职位
            if (oldLeader != null)
            {
                oldLeader.role = GuildRole.Officer;
            }
            
            newLeader.role = GuildRole.Leader;
            guild.leaderPlayerID = newLeaderID;
            guild.leaderPlayerName = newLeader.playerName;
            
            SaveMockData();
            
            return (true, "盟主转让成功");
        }
        
        public async Task<(bool success, string message)> UpdateNotice(string guildID, string notice)
        {
            await Task.Delay(100);
            
            var guild = mockGuilds.FirstOrDefault(g => g.guildID == guildID);
            if (guild == null)
            {
                return (false, "公会不存在");
            }
            
            guild.guildNotice = notice;
            SaveMockData();
            
            return (true, "公告更新成功");
        }
        
        public async Task<(bool success, int addedExp, int addedContribution)> Donate(string guildID, int amount)
        {
            await Task.Delay(100);
            
            var guild = mockGuilds.FirstOrDefault(g => g.guildID == guildID);
            var member = mockMembers.FirstOrDefault(m => m.guildID == guildID && m.playerID == GetCurrentPlayerID());
            
            if (guild == null || member == null)
            {
                return (false, 0, 0);
            }
            
            int expGain = amount * 10;  // 1金币=10经验
            int contributionGain = amount;
            
            guild.exp += expGain;
            guild.guildCoin += amount;
            member.contribution += contributionGain;
            member.dailyContribution += contributionGain;
            
            // 检查升级
            CheckGuildLevelUp(guild);
            
            SaveMockData();
            
            return (true, expGain, contributionGain);
        }
        
        private void CheckGuildLevelUp(GuildInfo guild)
        {
            // 简化的升级逻辑
            int requiredExp = guild.level * 5000;
            
            while (guild.exp >= requiredExp && guild.level < 10)
            {
                guild.level++;
                guild.exp -= requiredExp;
                guild.memberLimit += 10;
                requiredExp = guild.level * 5000;
            }
        }
        
        public async Task<(bool success, Dictionary<string, int> rewards)> ClaimDailyReward(string guildID)
        {
            await Task.Delay(100);
            
            var rewards = new Dictionary<string, int>
            {
                { "gold", 1000 },
                { "landDeed", 5 }
            };
            
            return (true, rewards);
        }
        
        public async Task<List<GuildLog>> GetGuildLogs(string guildID, int count = 50)
        {
            await Task.Delay(50);
            return mockLogs.Where(l => l.guildID == guildID)
                          .OrderByDescending(l => l.timestamp)
                          .Take(count)
                          .ToList();
        }
        
        public async Task<List<GuildApplication>> GetPendingApplications(string guildID)
        {
            await Task.Delay(50);
            return new List<GuildApplication>();  // Mock: 直接加入，无申请
        }
        
        public async Task<(bool success, string message)> HandleApplication(string applicationID, bool approve)
        {
            await Task.Delay(100);
            return (true, approve ? "已通过" : "已拒绝");
        }
        
        public async Task<List<GuildInfo>> GetGuildRanking(int topN = 100)
        {
            await Task.Delay(100);
            return mockGuilds.OrderByDescending(g => g.totalPower)
                            .Take(topN)
                            .ToList();
        }
        
        public async Task<int> GetMyGuildRanking()
        {
            await Task.Delay(50);
            
            string playerID = GetCurrentPlayerID();
            var member = mockMembers.FirstOrDefault(m => m.playerID == playerID);
            
            if (member == null)
                return -1;
            
            var guild = mockGuilds.FirstOrDefault(g => g.guildID == member.guildID);
            return guild?.ranking ?? -1;
        }
        
        // ==================== 辅助方法 ====================
        
        /// <summary>
        /// 查找当前玩家的成员资格（给GuildManager用）
        /// </summary>
        public async Task<GuildMember> FindMyMembership()
        {
            await Task.Delay(10);
            
            string playerID = GetCurrentPlayerID();
            return mockMembers.FirstOrDefault(m => m.playerID == playerID);
        }
        
        private string GetCurrentPlayerID()
        {
            return DigManager.Instance?.Player?.PlayerID ?? "temp_player_1";
        }
        
        private string GetCurrentPlayerName()
        {
            // 可以从PlayerData获取
            return $"玩家{UnityEngine.Random.Range(1000, 9999)}";
        }
        
        private long GetCurrentPlayerPower()
        {
            return DigManager.Instance?.Player?.NetWorth ?? 1000;
        }
        
        // ==================== 数据更新 ====================
        
        public async Task UpdateMemberData(GuildMember member)
        {
            await Task.Delay(10); // 模拟网络延迟
            
            // 更新Mock数据中的成员数据
            var existingMember = mockMembers.FirstOrDefault(m => m.playerID == member.playerID && m.guildID == member.guildID);
            if (existingMember != null)
            {
                existingMember.contribution = member.contribution;
                existingMember.dailyContribution = member.dailyContribution;
                existingMember.playerPower = member.playerPower;
                existingMember.role = member.role;
                
                SaveMockData();
                Debug.Log($"[MockGuildDataProvider] 成员数据已更新: {member.playerName}, 贡献:{member.contribution}");
            }
        }
        
        public async Task UpdateGuildData(GuildInfo guild)
        {
            await Task.Delay(10); // 模拟网络延迟
            
            // 更新Mock数据中的公会数据
            var existingGuild = mockGuilds.FirstOrDefault(g => g.guildID == guild.guildID);
            if (existingGuild != null)
            {
                int oldLevel = existingGuild.level;
                int oldExp = existingGuild.exp;
                
                existingGuild.exp = guild.exp;
                existingGuild.guildNotice = guild.guildNotice;
                
                // 🆕 根据经验自动计算等级
                if (GuildConfigManager.Instance != null)
                {
                    int newLevel = GuildConfigManager.Instance.CalculateLevel(guild.exp);
                    existingGuild.level = newLevel;
                    
                    // 如果升级了，更新成员上限
                    if (newLevel > oldLevel)
                    {
                        existingGuild.memberLimit = GuildConfigManager.Instance.GetMemberLimit(newLevel);
                        Debug.Log($"[MockGuildDataProvider] 🎉 公会升级！{guild.guildName} {oldLevel}级 → {newLevel}级，成员上限: {existingGuild.memberLimit}");
                    }
                }
                
                SaveMockData();
                Debug.Log($"[MockGuildDataProvider] 公会数据已更新: {guild.guildName}, 经验:{oldExp} → {existingGuild.exp}, 等级:{existingGuild.level}");
            }
        }
        
        // ==================== 公会矿山 ====================
        
        public async Task<GuildMineInfo> GetGuildMineInfo(string guildID)
        {
            await Task.Delay(10);
            
            string key = $"GuildMine_{guildID}";
            Debug.Log($"[MockGuildDataProvider] 正在从 PlayerPrefs 加载矿山数据... Key:{key}");
            
            if (PlayerPrefs.HasKey(key))
            {
                string json = PlayerPrefs.GetString(key);
                var mineInfo = JsonUtility.FromJson<GuildMineInfo>(json);
                
                // 🆕 反序列化后处理（List → Dictionary）
                mineInfo.OnAfterDeserialize();
                
                Debug.Log($"[MockGuildDataProvider] ✅ 矿山数据加载成功:");
                Debug.Log($"  - 矿山ID: {mineInfo.mineID}");
                Debug.Log($"  - 已挖格子: {mineInfo.totalCellsDug}/{mineInfo.totalCells}");
                Debug.Log($"  - 已收集宝物: {mineInfo.spawnedTreasures.Count(t => t.isCollected)}/{mineInfo.spawnedTreasures.Count}");
                Debug.Log($"  - 已收集物品: {mineInfo.spawnedItems.Count(i => i.isCollected)}/{mineInfo.spawnedItems.Count}");
                Debug.Log($"  - 待领取宝物: {mineInfo.uncollectedTreasures.Count}");
                Debug.Log($"  - 待领取物品: {mineInfo.uncollectedItems.Count}");
                Debug.Log($"  - 挖掘进度记录数: {mineInfo.cellDigProgress.Count}");
                
                // 🆕 详细显示待领取宝物/物品
                if (mineInfo.uncollectedTreasures.Count > 0)
                {
                    Debug.Log($"  📦 待领取宝物详情:");
                    foreach (var t in mineInfo.uncollectedTreasures)
                    {
                        Debug.Log($"    - TreasureID:{t.treasureID}, UniqueID:{t.treasureUniqueID.Substring(0, 8)}..., Digger:{t.diggerPlayerName}");
                    }
                }
                if (mineInfo.uncollectedItems.Count > 0)
                {
                    Debug.Log($"  📦 待领取物品详情:");
                    foreach (var item in mineInfo.uncollectedItems)
                    {
                        Debug.Log($"    - ItemID:{item.itemID} x{item.count}, UniqueID:{item.itemUniqueID.Substring(0, 8)}..., Digger:{item.diggerPlayerName}");
                    }
                }
                
                // 检查是否需要刷新
                if (mineInfo.NeedsRefresh())
                {
                    Debug.Log($"[MockGuildDataProvider] 矿山需要每日刷新，正在刷新...");
                    return await RefreshGuildMine(guildID);
                }
                
                return mineInfo;
            }
            
            // 首次创建矿山
            Debug.Log($"[MockGuildDataProvider] 矿山数据不存在，首次创建矿山...");
            return await RefreshGuildMine(guildID);
        }
        
        public async Task UpdateGuildMineInfo(GuildMineInfo mineInfo)
        {
            await Task.Delay(10);
            
            // 🆕 序列化前准备（Dictionary → List）
            mineInfo.OnBeforeSerialize();
            
            string key = $"GuildMine_{mineInfo.guildID}";
            string json = JsonUtility.ToJson(mineInfo);
            PlayerPrefs.SetString(key, json);
            PlayerPrefs.Save();
            
            Debug.Log($"[MockGuildDataProvider] ✅ 矿山信息已保存到 PlayerPrefs:");
            Debug.Log($"  - Key: {key}");
            Debug.Log($"  - 矿山ID: {mineInfo.mineID}");
            Debug.Log($"  - 已挖格子: {mineInfo.totalCellsDug}/{mineInfo.totalCells}");
            Debug.Log($"  - 已收集宝物: {mineInfo.spawnedTreasures.Count(t => t.isCollected)}/{mineInfo.spawnedTreasures.Count}");
            Debug.Log($"  - 已收集物品: {mineInfo.spawnedItems.Count(i => i.isCollected)}/{mineInfo.spawnedItems.Count}");
            Debug.Log($"  - 待领取宝物: {mineInfo.uncollectedTreasures.Count}");
            Debug.Log($"  - 待领取物品: {mineInfo.uncollectedItems.Count}");
            Debug.Log($"  - 挖掘进度记录数: {mineInfo.serializedDugCells.Count}");
            Debug.Log($"  - 矿山等级: {mineInfo.mineLevel}, 经验: {mineInfo.mineExp}");
            
            // 🆕 详细显示待领取宝物/物品
            if (mineInfo.uncollectedTreasures.Count > 0)
            {
                Debug.Log($"  📦 待领取宝物详情:");
                foreach (var t in mineInfo.uncollectedTreasures)
                {
                    Debug.Log($"    - TreasureID:{t.treasureID}, UniqueID:{t.treasureUniqueID.Substring(0, 8)}..., Digger:{t.diggerPlayerName}");
                }
            }
            if (mineInfo.uncollectedItems.Count > 0)
            {
                Debug.Log($"  📦 待领取物品详情:");
                foreach (var item in mineInfo.uncollectedItems)
                {
                    Debug.Log($"    - ItemID:{item.itemID} x{item.count}, UniqueID:{item.itemUniqueID.Substring(0, 8)}..., Digger:{item.diggerPlayerName}");
                }
            }
        }
        
        public async Task<GuildMineInfo> RefreshGuildMine(string guildID)
        {
            await Task.Delay(10);
            
            // 获取旧矿山信息（保留等级和经验）
            int currentMineLevel = 1;
            int currentMineExp = 0;
            
            string key = $"GuildMine_{guildID}";
            if (PlayerPrefs.HasKey(key))
            {
                string oldJson = PlayerPrefs.GetString(key);
                var oldMineInfo = JsonUtility.FromJson<GuildMineInfo>(oldJson);
                currentMineLevel = oldMineInfo.mineLevel;
                currentMineExp = oldMineInfo.mineExp;
            }
            
            // 生成新矿山
            if (GuildMineManager.Instance != null)
            {
                var newMine = GuildMineManager.Instance.GenerateNewMine(guildID, currentMineLevel, currentMineExp);
                await UpdateGuildMineInfo(newMine);
                
                Debug.Log($"[MockGuildDataProvider] ✨ 矿山已刷新！公会:{guildID}, 等级:{currentMineLevel}, 经验:{currentMineExp}");
                return newMine;
            }
            
            return null;
        }
        
        /// <summary>
        /// 异步初始化公会矿山（创建公会时调用）
        /// </summary>
        private async void InitializeGuildMineAsync(string guildID)
        {
            await Task.Delay(500); // 等待GuildMineManager初始化
            
            // 等待GuildMineManager加载
            int waitCount = 0;
            while ((GuildMineManager.Instance == null || !GuildMineManager.Instance.IsLoaded()) && waitCount < 100)
            {
                await Task.Delay(100);
                waitCount++;
            }
            
            if (GuildMineManager.Instance != null && GuildMineManager.Instance.IsLoaded())
            {
                try
                {
                    var newMine = GuildMineManager.Instance.GenerateNewMine(guildID, 1, 0);
                    if (newMine != null)
                    {
                        await UpdateGuildMineInfo(newMine);
                        Debug.Log($"[MockGuildDataProvider] ✨ 新公会矿山已初始化！公会:{guildID}, 宝物:{newMine.spawnedTreasures.Count}个, 物品:{newMine.spawnedItems.Count}个");
                        
                        // 🆕 详细显示每个宝物的位置和shape
                        Debug.Log($"[MockGuildDataProvider] ========== 宝物位置详情 ==========");
                        foreach (var treasure in newMine.spawnedTreasures)
                        {
                            string shapeStr = string.Join(", ", treasure.shape.ConvertAll(s => $"({s.x},{s.y}:part{s.partIndex})"));
                            Debug.Log($"   🎁 第{treasure.layer}层 - 宝物ID:{treasure.treasureID} 起始:({treasure.position.x},{treasure.position.y}) 形状:[{shapeStr}]");
                        }
                        Debug.Log($"[MockGuildDataProvider] ========== 物品位置详情 ==========");
                        foreach (var item in newMine.spawnedItems)
                        {
                            Debug.Log($"   📦 第{item.layer}层 - 物品ID:{item.itemID} x{item.count} 位置:({item.position.x},{item.position.y})");
                        }
                        Debug.Log($"[MockGuildDataProvider] ==========================================");
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[MockGuildDataProvider] 初始化矿山失败: {e.Message}");
                }
            }
            else
            {
                Debug.LogWarning($"[MockGuildDataProvider] GuildMineManager未加载，无法初始化矿山");
            }
        }
        
        // JSON包装类
        [Serializable]
        private class GuildListWrapper
        {
            public GuildInfo[] items;
        }
        
        [Serializable]
        private class MemberListWrapper
        {
            public GuildMember[] items;
        }
    }
}

