using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BattleSystem
{
    /// <summary>
    /// 战斗入口控制器
    /// 用于从主游戏进入战斗Scene，传递战斗数据
    /// </summary>
    public class BattleEntryController : MonoBehaviour
    {
        public static BattleEntryController Instance { get; private set; }
        
        // ===== 待传递的战斗数据 =====
        private List<TreasureInstance> playerTeamData;
        private List<TreasureInstance> enemyTeamData;
        private string returnSceneName = "主界面";
        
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
        /// 进入战斗（使用宝物ID列表）
        /// </summary>
        /// <param name="playerTreasureIDs">玩家宝物ID列表</param>
        /// <param name="enemyTreasureIDs">敌人宝物ID列表</param>
        public void EnterBattle(List<string> playerTreasureIDs, List<string> enemyTreasureIDs, string returnScene = "主界面")
        {
            if (playerTreasureIDs == null || playerTreasureIDs.Count == 0)
            {
                Debug.LogError("[BattleEntryController] 玩家宝物ID列表为空！");
                return;
            }
            
            if (enemyTreasureIDs == null || enemyTreasureIDs.Count == 0)
            {
                Debug.LogError("[BattleEntryController] 敌人宝物ID列表为空！");
                return;
            }
            
            Debug.Log($"[BattleEntryController] EnterBattle: 玩家队伍={playerTreasureIDs.Count}, 敌人队伍={enemyTreasureIDs.Count}");
            
            // 创建TreasureInstance列表
            List<TreasureInstance> playerTeam = CreateTreasureInstances(playerTreasureIDs);
            List<TreasureInstance> enemyTeam = CreateTreasureInstances(enemyTreasureIDs);
            
            // 调用原方法
            EnterBattle(playerTeam, enemyTeam, returnScene);
        }
        
        /// <summary>
        /// 进入战斗（加载战斗Scene）
        /// </summary>
        /// <param name="playerTeam">玩家队伍（3个宝物）</param>
        /// <param name="enemyTeam">敌人队伍（3个宝物）</param>
        public void EnterBattle(List<TreasureInstance> playerTeam, List<TreasureInstance> enemyTeam, string returnScene = "主界面")
        {
            if (playerTeam == null || playerTeam.Count == 0)
            {
                Debug.LogError("[BattleEntryController] 玩家队伍为空！");
                return;
            }
            
            if (enemyTeam == null || enemyTeam.Count == 0)
            {
                Debug.LogError("[BattleEntryController] 敌人队伍为空！");
                return;
            }
            
            Debug.Log($"[BattleEntryController] 准备进入战斗：玩家队伍={playerTeam.Count}, 敌人队伍={enemyTeam.Count}");
            
            // 保存战斗数据
            playerTeamData = playerTeam;
            enemyTeamData = enemyTeam;
            returnSceneName = returnScene;
            
            // 加载战斗Scene
            Debug.Log("[BattleEntryController] 加载战斗场景: 战斗界面");
            SceneManager.LoadScene("战斗界面");
        }
        
        /// <summary>
        /// 获取玩家队伍数据（在战斗Scene中调用）
        /// </summary>
        public List<TreasureInstance> GetPlayerTeamData()
        {
            return playerTeamData;
        }
        
        /// <summary>
        /// 获取敌人队伍数据（在战斗Scene中调用）
        /// </summary>
        public List<TreasureInstance> GetEnemyTeamData()
        {
            return enemyTeamData;
        }
        
        /// <summary>
        /// 返回上一个Scene
        /// </summary>
        public void ReturnToPreviousScene()
        {
            Debug.Log($"[BattleEntryController] 返回: {returnSceneName}");
            SceneManager.LoadScene(returnSceneName);
        }
        
        /// <summary>
        /// 清空战斗数据
        /// </summary>
        public void ClearBattleData()
        {
            playerTeamData = null;
            enemyTeamData = null;
        }
        
        /// <summary>
        /// 从宝物ID列表创建TreasureInstance列表（保持槽位顺序，null代表空槽位）
        /// </summary>
        private List<TreasureInstance> CreateTreasureInstances(List<string> treasureIDs)
        {
            List<TreasureInstance> instances = new List<TreasureInstance>();
            
            for (int i = 0; i < treasureIDs.Count; i++)
            {
                string treasureID = treasureIDs[i];
                
                // 如果槽位为空（null），添加null保持位置
                if (string.IsNullOrEmpty(treasureID))
                {
                    instances.Add(null);
                    Debug.Log($"[BattleEntryController] 槽位{i + 1}: 空");
                    continue;
                }
                
                // 尝试从玩家已有宝物中查找
                TreasureInstance playerTreasure = FindPlayerTreasure(treasureID);
                
                if (playerTreasure != null)
                {
                    // 使用玩家的宝物（带等级、星级等）
                    instances.Add(playerTreasure);
                    Debug.Log($"[BattleEntryController] 槽位{i + 1}: 使用玩家宝物 {playerTreasure.Template?.treasureName} (ID={treasureID})");
                }
                else
                {
                    // 创建新的测试宝物实例
                    TreasureInstance newInstance = CreateTestTreasureInstance(treasureID);
                    if (newInstance != null)
                    {
                        instances.Add(newInstance);
                        Debug.Log($"[BattleEntryController] 槽位{i + 1}: 创建测试宝物 {newInstance.Template?.treasureName} (ID={treasureID})");
                    }
                    else
                    {
                        instances.Add(null); // 创建失败也添加null
                        Debug.LogWarning($"[BattleEntryController] ⚠️ 槽位{i + 1}: 无法创建宝物: {treasureID}");
                    }
                }
            }
            
            return instances;
        }
        
        /// <summary>
        /// 从玩家数据中查找宝物
        /// </summary>
        private TreasureInstance FindPlayerTreasure(string treasureID)
        {
            if (DigManager.Instance?.Player?.Inventory == null)
            {
                return null;
            }
            
            // 查找玩家拥有的宝物
            foreach (var treasure in DigManager.Instance.Player.Inventory)
            {
                if (treasure.TreasureID == treasureID)
                {
                    return treasure;
                }
            }
            
            return null;
        }
        
        /// <summary>
        /// 创建测试用的宝物实例
        /// </summary>
        private TreasureInstance CreateTestTreasureInstance(string treasureID)
        {
            ConfigSystem.TreasureConfig treasureConfig = null;
            
            // 尝试按数字ID查找（用于PVP战斗）
            if (int.TryParse(treasureID, out int numericID))
            {
                treasureConfig = ConfigSystem.ConfigManager.Instance?.GetTreasureConfig(numericID);
                if (treasureConfig != null)
                {
                    Debug.Log($"[BattleEntryController] 找到宝物配置（按ID）: {numericID} -> {treasureConfig.Name}");
                }
            }
            
            // 如果按ID没找到，尝试按Name查找（用于普通战斗）
            if (treasureConfig == null)
            {
                treasureConfig = ConfigSystem.ConfigManager.Instance?.GetTreasureConfigByName(treasureID);
                if (treasureConfig != null)
                {
                    Debug.Log($"[BattleEntryController] 找到宝物配置（按Name）: {treasureID}");
                }
            }
            
            if (treasureConfig == null)
            {
                Debug.LogError($"[BattleEntryController] ❌ 找不到宝物配置: {treasureID}");
                return null;
            }
            
            // 解析稀有度
            TreasureRarity rarity = TreasureRarity.凡品;
            try
            {
                rarity = (TreasureRarity)System.Enum.Parse(typeof(TreasureRarity), treasureConfig.Rarity);
            }
            catch
            {
                Debug.LogWarning($"[BattleEntryController] ⚠️ 无法解析稀有度: {treasureConfig.Rarity}，使用默认值'凡品'");
            }
            
            // 创建新实例
            TreasureInstance instance = new TreasureInstance
            {
                TreasureID = treasureConfig.Name,  // 使用Name作为ID（如"T_SilverBracelet"）⭐
                Level = 5,  // 测试等级
                Star = 3,   // 测试星级
                Quality = 20, // 测试品质
                BaseQuality = treasureConfig.Quality,
                QualityFromEssence = 0,
                CurrentRarity = rarity
            };
            
            Debug.Log($"[BattleEntryController] 创建宝物实例: {treasureConfig.DisplayName} (Name={treasureConfig.Name}, ID={treasureConfig.ID})");
            
            return instance;
        }
    }
}

