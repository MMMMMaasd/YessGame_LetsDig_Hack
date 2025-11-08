using System;
using System.Collections.Generic;
using UnityEngine;

namespace PVPSystem
{
    /// <summary>
    /// PVP玩家数据快照
    /// 用于异步PVP挑战，存储玩家的状态快照
    /// </summary>
    [Serializable]
    public class PVPPlayerData
    {
        public string PlayerID;              // 玩家唯一ID
        public string PlayerName;            // 玩家名称
        public int PVPRating;                // 斗宝积分（ELO）
        public int Rank;                     // 当前排名
        public long TotalNetWorth;           // 总身价
        public int TotalTreasures;           // 宝物总数
        public int YardLevel;                // 院子等级
        public long CombatPower;             // 战力值
        
        // 战斗快照数据
        public BattleSnapshot BattleData;
        
        // 守擂阵容
        public List<string> DefenseFormation = new List<string>(); // 守擂的3个宝物ID
        
        // 统计数据
        public int TotalChallenges;          // 总挑战次数
        public int Wins;                     // 胜利次数
        public int Losses;                   // 失败次数
        public float WinRate => TotalChallenges > 0 ? (float)Wins / TotalChallenges * 100f : 0f;
        
        // 时间戳
        public long LastUpdateTime;          // 最后更新时间
        public long LastChallengeTime;       // 最后挑战时间
        
        public PVPPlayerData()
        {
            PlayerID = Guid.NewGuid().ToString();
            LastUpdateTime = DateTimeOffset.Now.ToUnixTimeSeconds();
        }
    }
    
    /// <summary>
    /// 战斗快照数据
    /// 存储玩家的战斗相关配置
    /// </summary>
    [Serializable]
    public class BattleSnapshot
    {
        public int MaxHP;                    // 最大生命值
        public int Attack;                   // 攻击力
        public int Defense;                  // 防御力
        public int Speed;                    // 速度
        public int CritRate;                 // 暴击率（百分比）
        public int CritDamage;               // 暴击伤害（百分比）
        
        // 宝物加成
        public List<TreasureBonus> TreasureBonuses = new List<TreasureBonus>();
        
        // 根据玩家数据自动计算
        public static BattleSnapshot CreateFromPlayerData(PlayerData playerData)
        {
            var snapshot = new BattleSnapshot();
            
            // 基础属性计算（基于身价和宝物数量）
            long netWorth = playerData.NetWorth; // 🎯 NetWorth包含宝物+建筑
            int treasureCount = playerData.Inventory.Count;
            
            snapshot.MaxHP = 1000 + (int)(netWorth / 1000);  // 每1000身价 +1 HP
            snapshot.Attack = 100 + treasureCount * 5;        // 每个宝物 +5 攻击
            snapshot.Defense = 50 + treasureCount * 3;        // 每个宝物 +3 防御
            snapshot.Speed = 100;
            snapshot.CritRate = 20;  // 基础20%暴击率
            snapshot.CritDamage = 150;  // 基础150%暴击伤害
            
            // 限制上限
            snapshot.MaxHP = Mathf.Min(snapshot.MaxHP, 10000);
            snapshot.Attack = Mathf.Min(snapshot.Attack, 1000);
            snapshot.Defense = Mathf.Min(snapshot.Defense, 500);
            
            return snapshot;
        }
    }
    
    [Serializable]
    public class TreasureBonus
    {
        public string TreasureName;
        public int BonusHP;
        public int BonusAttack;
        public int BonusDefense;
    }
    
    /// <summary>
    /// PVP挑战记录
    /// </summary>
    [Serializable]
    public class PVPChallengeRecord
    {
        public string ChallengeID;
        public string ChallengerID;          // 挑战者ID
        public string DefenderID;            // 被挑战者ID
        public bool IsVictory;               // 是否胜利
        public int RatingChange;             // 积分变化
        public int RankChange;               // 排名变化
        public long Timestamp;               // 挑战时间戳
        
        public PVPChallengeRecord()
        {
            ChallengeID = Guid.NewGuid().ToString();
            Timestamp = DateTimeOffset.Now.ToUnixTimeSeconds();
        }
    }
}

