using System.Collections.Generic;
using UnityEngine;

namespace BattleSystem
{
    /// <summary>
    /// 战斗入口管理器
    /// 负责记录玩家选择的阵容并进入战斗
    /// </summary>
    public class BattleEntryManager : MonoBehaviour
    {
        public static BattleEntryManager Instance { get; private set; }
        
        // 玩家选择的宝物ID列表
        private List<string> playerSelectedTreasureIDs = new List<string>();
        
        // 固定的敌人宝物ID列表（测试用）
        private readonly List<string> fixedEnemyTreasureIDs = new List<string>
        {
            "T_tongqian",       // 开元通宝
            "T_SilverBracelet", // 木剑
            "T_CyanJadeRing"    // 木质宝盒
        };
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        /// <summary>
        /// 设置玩家阵容
        /// </summary>
        public void SetPlayerFormation(List<string> treasureIDs)
        {
            playerSelectedTreasureIDs = new List<string>(treasureIDs);
            Debug.Log($"[BattleEntryManager] 玩家阵容设置: {string.Join(", ", treasureIDs)}");
        }
        
        /// <summary>
        /// 进入战斗
        /// </summary>
        public void EnterBattle()
        {
            if (playerSelectedTreasureIDs == null || playerSelectedTreasureIDs.Count == 0)
            {
                Debug.LogWarning("[BattleEntryManager] ⚠️ 玩家未选择宝物！");
                return;
            }
            
            Debug.Log($"[BattleEntryManager] 进入战斗：玩家 {playerSelectedTreasureIDs.Count} 个宝物 vs 敌人 {fixedEnemyTreasureIDs.Count} 个宝物");
            
            // 使用 BattleEntryController 进入战斗
            if (BattleEntryController.Instance != null)
            {
                BattleEntryController.Instance.EnterBattle(playerSelectedTreasureIDs, fixedEnemyTreasureIDs);
            }
            else
            {
                Debug.LogError("[BattleEntryManager] ❌ BattleEntryController.Instance 为空！");
            }
        }
        
        /// <summary>
        /// 获取玩家选择的宝物ID列表
        /// </summary>
        public List<string> GetPlayerFormation()
        {
            return new List<string>(playerSelectedTreasureIDs);
        }
        
        /// <summary>
        /// 获取敌人宝物ID列表
        /// </summary>
        public List<string> GetEnemyFormation()
        {
            return new List<string>(fixedEnemyTreasureIDs);
        }
        
        /// <summary>
        /// 清空阵容
        /// </summary>
        public void ClearFormation()
        {
            playerSelectedTreasureIDs.Clear();
            Debug.Log("[BattleEntryManager] 阵容已清空");
        }
    }
}

