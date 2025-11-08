using System.Collections.Generic;
using UnityEngine;

namespace BattleSystem
{
    /// <summary>
    /// 战斗Scene初始化器
    /// 挂载在"战斗界面"Scene中，负责初始化战斗
    /// 支持测试模式：可以直接运行战斗界面测试，无需从主界面进入
    /// </summary>
    public class BattleSceneInitializer : MonoBehaviour
    {
        [Header("==== 引用 ====")]
        [SerializeField] private BattleManager battleManager;
        [SerializeField] private BattleUIManager battleUIManager;
        
        [Header("==== 测试模式 ====")]
        [Tooltip("⚠️ 正式游戏时必须设为FALSE！只在直接测试战斗界面时开启")]
        [SerializeField] private bool useTestData = false;         // 正式游戏：关闭测试模式
        [SerializeField] private List<string> testPlayerTreasureIDs = new List<string> 
        { 
            "T_tongqian",           // 1001 - 开元通宝（凡品）
            "T_SilverBracelet",     // 1002 - 木剑（凡品）
            "T_CyanJadeRing"        // 1003 - 木质宝盒（凡品）
        };
        [SerializeField] private List<string> testEnemyTreasureIDs = new List<string> 
        { 
            "T_tongqian",           // 1001 - 开元通宝（凡品）
            "T_SilverBracelet",     // 1002 - 木剑（凡品）
            "T_CyanJadeRing"        // 1003 - 木质宝盒（凡品）
        };
        
        [Header("==== 测试属性设置 ====")]
        [SerializeField] private int testLevel = 5;                // 测试宝物等级
        [SerializeField] private int testStar = 3;                 // 测试宝物星级
        [SerializeField] private int testQuality = 20;             // 测试宝物品质
        
        private void Start()
        {
            InitializeBattle();
        }
        
        /// <summary>
        /// 初始化战斗
        /// </summary>
        private void InitializeBattle()
        {
            // Debug.Log("[BattleSceneInitializer] ========== 开始初始化战斗界面 ==========");
            
            List<TreasureInstance> playerTeam;
            List<TreasureInstance> enemyTeam;
            
            if (useTestData)
            {
                // Debug.Log("[BattleSceneInitializer] 使用测试数据模式");
                // 使用测试数据
                playerTeam = CreateTestTeam(testPlayerTreasureIDs, "玩家");
                enemyTeam = CreateTestTeam(testEnemyTreasureIDs, "敌人");
            }
            else
            {
                // Debug.Log("[BattleSceneInitializer] 从BattleEntryController获取数据");
                // 从BattleEntryController获取数据
                if (BattleEntryController.Instance == null)
                {
                    Debug.LogError("[BattleSceneInitializer] BattleEntryController.Instance 为空！切换到测试数据。");
                    playerTeam = CreateTestTeam(testPlayerTreasureIDs, "玩家");
                    enemyTeam = CreateTestTeam(testEnemyTreasureIDs, "敌人");
                }
                else
                {
                    playerTeam = BattleEntryController.Instance.GetPlayerTeamData();
                    enemyTeam = BattleEntryController.Instance.GetEnemyTeamData();
                }
            }
            
            if (playerTeam == null || enemyTeam == null || playerTeam.Count == 0 || enemyTeam.Count == 0)
            {
                Debug.LogError("[BattleSceneInitializer] 队伍数据无效！");
                return;
            }
            
            // Debug.Log($"[BattleSceneInitializer] 玩家队伍: {playerTeam.Count} 个宝物");
            // Debug.Log($"[BattleSceneInitializer] 敌人队伍: {enemyTeam.Count} 个宝物");
            
            // 转换为战斗数据（保持槽位顺序，null表示空槽位）
            List<BattleTreasureData> playerBattleData = new List<BattleTreasureData>();
            for (int i = 0; i < playerTeam.Count; i++)
            {
                var treasure = playerTeam[i];
                if (treasure == null)
                {
                    playerBattleData.Add(null); // 空槽位
                    Debug.Log($"[BattleSceneInitializer] 玩家槽位{i + 1}: 空");
                }
                else
                {
                    var data = BattleTreasureData.FromTreasureInstance(treasure);
                    playerBattleData.Add(data);
                    if (data != null)
                    {
                        Debug.Log($"[BattleSceneInitializer] 玩家槽位{i + 1}: {data.DisplayName}, HP={data.MaxHP}, 攻击={data.Attack:F1}, 防御={data.Defense:F1}");
                    }
                }
            }
            
            List<BattleTreasureData> enemyBattleData = new List<BattleTreasureData>();
            for (int i = 0; i < enemyTeam.Count; i++)
            {
                var treasure = enemyTeam[i];
                if (treasure == null)
                {
                    enemyBattleData.Add(null); // 空槽位
                    Debug.Log($"[BattleSceneInitializer] 敌人槽位{i + 1}: 空");
                }
                else
                {
                    var data = BattleTreasureData.FromTreasureInstance(treasure);
                    enemyBattleData.Add(data);
                    if (data != null)
                    {
                        Debug.Log($"[BattleSceneInitializer] 敌人槽位{i + 1}: {data.DisplayName}, HP={data.MaxHP}, 攻击={data.Attack:F1}, 防御={data.Defense:F1}");
                    }
                }
            }
            
            // 生成UI
            if (battleUIManager != null)
            {
                battleUIManager.SpawnBattleUnits(playerBattleData, enemyBattleData);
            }
            else
            {
                Debug.LogError("[BattleSceneInitializer] battleUIManager 未设置！");
                return;
            }
            
            // 开始战斗
            if (battleManager != null)
            {
                battleManager.StartBattle();
            }
            else
            {
                Debug.LogError("[BattleSceneInitializer] battleManager 未设置！");
            }
            
            Debug.Log("[BattleSceneInitializer] ========== 战斗初始化完成 ==========");
        }
        
        /// <summary>
        /// 创建测试队伍
        /// </summary>
        private List<TreasureInstance> CreateTestTeam(List<string> treasureIDs, string teamName)
        {
            var team = new List<TreasureInstance>();
            
            if (treasureIDs == null || treasureIDs.Count == 0)
            {
                Debug.LogWarning($"[BattleSceneInitializer] {teamName}测试宝物ID列表为空！");
                return team;
            }
            
            Debug.Log($"[BattleSceneInitializer] 创建{teamName}测试队伍...");
            
            foreach (var treasureID in treasureIDs)
            {
                var instance = new TreasureInstance(treasureID);
                
                // 设置测试数据
                instance.Level = testLevel;
                instance.Star = testStar;
                instance.BaseQuality = testQuality;
                
                // 确保模板加载成功
                if (instance.Template == null)
                {
                    Debug.LogError($"[BattleSceneInitializer] 无法加载宝物模板: {treasureID}");
                    continue;
                }
                
                team.Add(instance);
                
                Debug.Log($"[BattleSceneInitializer] {teamName}宝物: {instance.Template.treasureName} (ID={treasureID}, 等级={instance.Level}, 星级={instance.Star}, 品质={instance.Quality})");
            }
            
            Debug.Log($"[BattleSceneInitializer] {teamName}队伍创建完成，共 {team.Count} 个宝物");
            
            return team;
        }
    }
}

