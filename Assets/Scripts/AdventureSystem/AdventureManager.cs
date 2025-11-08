using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AdventureSystem
{
    /// <summary>
    /// 冒险系统管理器
    /// </summary>
    public class AdventureManager : MonoBehaviour
    {
        private static AdventureManager _instance;
        public static AdventureManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = FindObjectOfType<AdventureManager>();
                    if (_instance == null)
                    {
                        GameObject go = new GameObject("AdventureManager");
                        _instance = go.AddComponent<AdventureManager>();
                        DontDestroyOnLoad(go);
                    }
                }
                return _instance;
            }
        }
        
        [Header("关卡数据")]
        private Dictionary<int, Level> allLevels = new Dictionary<int, Level>();
        private Dictionary<int, List<Level>> chapterLevels = new Dictionary<int, List<Level>>();
        
        [Header("玩家进度")]
        private HashSet<string> completedLevels = new HashSet<string>();
        
        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            
            _instance = this;
            DontDestroyOnLoad(gameObject);
            
            LoadLevelData();
            LoadPlayerProgress();
        }
        
        /// <summary>
        /// 从ConfigManager加载关卡数据
        /// </summary>
        void LoadLevelData()
        {
            if (ConfigSystem.ConfigManager.Instance == null)
            {
                Debug.LogError("[AdventureManager] ConfigManager未初始化，无法加载关卡数据");
                return;
            }
            
            var levelConfigs = ConfigSystem.ConfigManager.Instance.GetAllLevelConfigs();
            if (levelConfigs == null || levelConfigs.Count == 0)
            {
                Debug.LogError("[AdventureManager] 未找到关卡配置数据");
                return;
            }
            
            allLevels.Clear();
            chapterLevels.Clear();
            
            foreach (var config in levelConfigs)
            {
                var level = config.ToLevel();
                allLevels[level.ID] = level;
                
                // 按章节分组
                if (!chapterLevels.ContainsKey(level.ChapterNumber))
                {
                    chapterLevels[level.ChapterNumber] = new List<Level>();
                }
                chapterLevels[level.ChapterNumber].Add(level);
            }
            
            // 对每个章节的关卡按序号排序
            foreach (var chapter in chapterLevels.Values)
            {
                chapter.Sort((a, b) => a.LevelNumber.CompareTo(b.LevelNumber));
            }
            
            Debug.Log($"[AdventureManager] 加载了 {allLevels.Count} 个关卡，共 {chapterLevels.Count} 个章节");
        }
        
        /// <summary>
        /// 加载玩家进度（已废弃，现在从PlayerData读取）
        /// </summary>
        void LoadPlayerProgress()
        {
            // 现在进度从PlayerData.AdventureProgress读取，不再使用PlayerPrefs
            Debug.Log($"[AdventureManager] 玩家进度从PlayerData读取，当前AdventureProgress: {GetPlayerAdventureProgress()}");
        }
        
        /// <summary>
        /// 保存玩家进度（已废弃，现在保存到PlayerData）
        /// </summary>
        void SavePlayerProgress()
        {
            // 现在进度保存到PlayerData.AdventureProgress，不再使用PlayerPrefs
            // 具体保存由BattlePanel和DigManager处理
        }
        
        /// <summary>
        /// 获取玩家冒险进度（从PlayerData读取）
        /// </summary>
        int GetPlayerAdventureProgress()
        {
            if (DigManager.Instance?.Player != null)
            {
                return DigManager.Instance.Player.AdventureProgress;
            }
            return 1; // 默认第1关
        }
        
        /// <summary>
        /// 获取所有章节
        /// </summary>
        public List<int> GetAllChapters()
        {
            return chapterLevels.Keys.OrderBy(x => x).ToList();
        }
        
        /// <summary>
        /// 获取指定章节的所有关卡
        /// </summary>
        public List<Level> GetChapterLevels(int chapterNumber)
        {
            return chapterLevels.ContainsKey(chapterNumber) ? chapterLevels[chapterNumber] : new List<Level>();
        }
        
        /// <summary>
        /// 获取指定关卡
        /// </summary>
        public Level GetLevel(int levelId)
        {
            return allLevels.ContainsKey(levelId) ? allLevels[levelId] : null;
        }
        
        /// <summary>
        /// 获取指定章节和关卡号的关卡
        /// </summary>
        public Level GetLevel(int chapterNumber, int levelNumber)
        {
            var levels = GetChapterLevels(chapterNumber);
            return levels.FirstOrDefault(l => l.LevelNumber == levelNumber);
        }
        
        /// <summary>
        /// 检查关卡是否已完成
        /// </summary>
        public bool IsLevelCompleted(string levelKey)
        {
            return completedLevels.Contains(levelKey);
        }
        
        /// <summary>
        /// 检查关卡是否已完成
        /// </summary>
        public bool IsLevelCompleted(int chapterNumber, int levelNumber)
        {
            string levelKey = $"{chapterNumber}-{levelNumber}";
            return IsLevelCompleted(levelKey);
        }
        
        /// <summary>
        /// 完成关卡（已废弃，现在由BattlePanel直接更新PlayerData.AdventureProgress）
        /// </summary>
        public void CompleteLevel(int chapterNumber, int levelNumber)
        {
            string levelKey = $"{chapterNumber}-{levelNumber}";
            if (!completedLevels.Contains(levelKey))
            {
                completedLevels.Add(levelKey);
                Debug.Log($"[AdventureManager] 标记关卡完成 {levelKey}（进度由PlayerData管理）");
            }
        }
        
        /// <summary>
        /// 获取当前可挑战的关卡（根据PlayerData.AdventureProgress）
        /// </summary>
        public Level GetCurrentLevel()
        {
            int adventureProgress = GetPlayerAdventureProgress();
            
            // AdventureProgress就是下一个可挑战的关卡ID
            Level currentLevel = GetLevel(adventureProgress);
            
            if (currentLevel != null)
            {
                Debug.Log($"[AdventureManager] 当前可挑战关卡: ID={adventureProgress}, {currentLevel.ChapterName}{currentLevel.LevelNumber} - {currentLevel.EnemyName}");
            }
            else
            {
                Debug.LogWarning($"[AdventureManager] 未找到关卡ID {adventureProgress}，可能已通关全部关卡");
            }
            
            return currentLevel;
        }
        
        /// <summary>
        /// 获取章节完成进度
        /// </summary>
        public (int completed, int total) GetChapterProgress(int chapterNumber)
        {
            var levels = GetChapterLevels(chapterNumber);
            int completed = levels.Count(l => IsLevelCompleted(l.ChapterNumber, l.LevelNumber));
            return (completed, levels.Count);
        }
        
        /// <summary>
        /// 重置进度（调试用）
        /// </summary>
        [ContextMenu("重置冒险进度")]
        public void ResetProgress()
        {
            completedLevels.Clear();
            
            // 重置PlayerData中的进度
            if (DigManager.Instance?.Player != null)
            {
                DigManager.Instance.Player.AdventureProgress = 1;
                DigManager.Instance.SavePlayerData();
                Debug.Log("[AdventureManager] 冒险进度已重置到关卡1");
            }
            else
            {
                Debug.LogWarning("[AdventureManager] 无法重置进度，PlayerData未找到");
            }
        }
    }
}
