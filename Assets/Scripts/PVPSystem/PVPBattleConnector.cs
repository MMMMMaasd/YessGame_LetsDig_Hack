using UnityEngine;
using System.Collections.Generic;

namespace PVPSystem
{
    /// <summary>
    /// PVP战斗连接器
    /// 用于在PVP挑战和战斗场景之间传递对手数据
    /// </summary>
    public class PVPBattleConnector : MonoBehaviour
    {
        private static PVPBattleConnector instance;
        public static PVPBattleConnector Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("PVPBattleConnector");
                    instance = go.AddComponent<PVPBattleConnector>();
                    DontDestroyOnLoad(go);
                }
                return instance;
            }
        }
        
        // 当前PVP挑战的对手数据
        private PVPPlayerData currentOpponent;
        
        // 是否处于PVP战斗模式
        private bool isPVPBattle;
        
        // 是否应该在战斗结束后打开PVP UI
        private bool shouldOpenPVPUIAfterBattle;
        
        private void Awake()
        {
            if (instance == null)
            {
                instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (instance != this)
            {
                Destroy(gameObject);
            }
        }
        
        /// <summary>
        /// 开始PVP挑战
        /// </summary>
        public void StartPVPChallenge(PVPPlayerData opponent)
        {
            currentOpponent = opponent;
            isPVPBattle = true;
            shouldOpenPVPUIAfterBattle = true; // 标记战斗结束后应该打开PVP UI
            
            Debug.Log($"[PVPBattleConnector] 🎯 开始PVP挑战: {opponent.PlayerName}");
            Debug.Log($"[PVPBattleConnector] 对手守擂宝物: {string.Join(", ", opponent.DefenseFormation)}");
        }
        
        /// <summary>
        /// 结束PVP战斗
        /// </summary>
        public void EndPVPBattle()
        {
            isPVPBattle = false;
            Debug.Log("[PVPBattleConnector] 🏁 PVP战斗结束");
        }
        
        /// <summary>
        /// 获取当前对手数据
        /// </summary>
        public PVPPlayerData GetCurrentOpponent()
        {
            return currentOpponent;
        }
        
        /// <summary>
        /// 获取对手守擂宝物ID列表
        /// </summary>
        public List<string> GetOpponentDefenseFormation()
        {
            if (currentOpponent == null || currentOpponent.DefenseFormation == null)
            {
                Debug.LogWarning("[PVPBattleConnector] ⚠️ 对手数据为空");
                return new List<string>();
            }
            
            return new List<string>(currentOpponent.DefenseFormation);
        }
        
        /// <summary>
        /// 是否处于PVP战斗模式
        /// </summary>
        public bool IsPVPBattle()
        {
            return isPVPBattle;
        }
        
        /// <summary>
        /// 记录PVP战斗结果
        /// </summary>
        public void RecordBattleResult(bool playerWin, int ratingChange)
        {
            if (!isPVPBattle || currentOpponent == null)
            {
                Debug.LogWarning("[PVPBattleConnector] ⚠️ 不是PVP战斗或对手数据为空");
                return;
            }
            
            Debug.Log($"[PVPBattleConnector] 📊 战斗结果: {(playerWin ? "胜利" : "失败")}, 积分变化: {ratingChange:+#;-#;0}");
            
            // 通知排行榜管理器更新数据
            if (PVPRankingManager_V2.Instance != null)
            {
                PVPRankingManager_V2.Instance.RecordBattleResult(currentOpponent, playerWin, ratingChange);
            }
        }
        
        /// <summary>
        /// 检查是否应该打开PVP UI（并重置标记）
        /// </summary>
        public bool ShouldOpenPVPUI()
        {
            bool result = shouldOpenPVPUIAfterBattle;
            shouldOpenPVPUIAfterBattle = false; // 重置标记
            return result;
        }
    }
}
