using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace YardSystem
{
    /// <summary>
    /// NPC状态保存数据
    /// </summary>
    [System.Serializable]
    public class NPCStateData
    {
        public Vector3 position;
        public Vector2 moveDirection;
        public float remainingVisitTime;
        public string currentState;  // Walking, Blocked, Worshipping, Leaving
        public bool hasWorshipped;
        public float worshipTimer;
    }

    /// <summary>
    /// 院子NPC状态管理器
    /// 负责在场景切换时保存和恢复NPC状态
    /// 让玩家感觉"生活还在继续"
    /// </summary>
    public class YardNPCStateManager : MonoBehaviour
    {
        public static YardNPCStateManager Instance { get; private set; }

        [Header("设置")]
        [SerializeField] private YardNPCSpawner npcSpawner;
        [SerializeField] private Grid grid;

        // 保存的NPC状态列表
        private List<NPCStateData> savedNPCStates = new List<NPCStateData>();

        // 标记：是否正在恢复状态（防止重复触发）
        private bool isRestoringStates = false;

        private void Awake()
        {
            // 🔥🔥🔥 关键修复：检查是否已有Instance存在
            if (Instance != null && Instance != this)
            {
                Debug.Log($"[NPCStateManager] ⚠️ 检测到已存在的Instance，销毁当前对象（保留旧Instance的状态）");
                Debug.Log($"[NPCStateManager] 📊 旧Instance保存的NPC数量: {Instance.GetSavedNPCCount()}");
                Destroy(gameObject);  // 销毁新创建的
                return;
            }

            // 第一次创建
            Instance = this;
            DontDestroyOnLoad(gameObject);  // 🔥 关键：跨场景持久化，防止被销毁
            Debug.Log("[NPCStateManager] 🌍 设置为跨场景持久对象（DontDestroyOnLoad）");
            Debug.Log($"[NPCStateManager] 🎯 这是第一次创建，GameObject名称: {gameObject.name}");
            Debug.Log($"[NPCStateManager] ⚠️ 注意：npcSpawner和grid将在院子场景中动态查找，不需要手动拖拽！");
        }

        private void OnEnable()
        {
            // 🎯 监听场景切换事件（先取消再订阅，防止重复）
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneUnloaded -= OnSceneUnloaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneUnloaded += OnSceneUnloaded;
            
            Debug.Log($"[NPCStateManager] 📡 已订阅场景加载/卸载事件（保存的NPC数: {savedNPCStates.Count}）");
        }

        private void OnDisable()
        {
            // 🔥 不要在OnDisable中取消订阅！
            // 因为DontDestroyOnLoad对象在场景切换时会被OnDisable，但我们需要保持订阅状态
            // Debug.Log("[NPCStateManager] ⚠️ OnDisable被调用（但保持事件订阅）");
        }
        
        private void OnDestroy()
        {
            // 🎯 只在真正销毁时才取消订阅
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneUnloaded -= OnSceneUnloaded;
            
            Debug.Log("[NPCStateManager] 📡 取消订阅场景加载/卸载事件");
        }

        /// <summary>
        /// 场景加载完成
        /// </summary>
        private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            Debug.Log($"[NPCStateManager] 🔄 场景加载事件触发: {scene.name}, 保存的NPC数:{savedNPCStates.Count}");
            
            // 如果是院子场景，恢复NPC状态
            if (scene.name == "院子界面" && savedNPCStates.Count > 0)
            {
                Debug.Log($"[NPCStateManager] ✅ 检测到院子场景且有保存状态，准备恢复...");
                StartCoroutine(RestoreNPCStatesDelayed());
            }
            else if (scene.name == "院子界面")
            {
                Debug.Log($"[NPCStateManager] ⚠️ 院子场景但没有保存的NPC状态");
            }
        }

        /// <summary>
        /// 场景卸载
        /// </summary>
        private void OnSceneUnloaded(UnityEngine.SceneManagement.Scene scene)
        {
            Debug.Log($"[NPCStateManager] 🚪 场景卸载事件触发: {scene.name}");
            
            // 如果离开院子场景，保存NPC状态
            if (scene.name == "院子界面")
            {
                Debug.Log($"[NPCStateManager] 💾 检测到离开院子场景，准备保存NPC状态...");
                SaveAllNPCStates();
            }
        }

        /// <summary>
        /// 保存所有当前活动的NPC状态
        /// </summary>
        public void SaveAllNPCStates()
        {
            Debug.Log($"[NPCStateManager] 🔍 开始保存NPC状态，isRestoringStates={isRestoringStates}");
            
            if (isRestoringStates)
            {
                Debug.Log($"[NPCStateManager] ⚠️ 正在恢复状态中，跳过保存");
                return;  // 正在恢复状态时不保存
            }

            savedNPCStates.Clear();

            // 查找所有NPC
            var allNPCs = FindObjectsOfType<YardNPCController_Isometric>();
            Debug.Log($"[NPCStateManager] 🔍 找到 {allNPCs.Length} 个YardNPCController_Isometric对象");
            
            int savedCount = 0;
            foreach (var npc in allNPCs)
            {
                if (npc != null && npc.gameObject != null)
                {
                    NPCStateData state = new NPCStateData
                    {
                        position = npc.transform.position,
                        moveDirection = npc.GetMoveDirection(),
                        remainingVisitTime = npc.GetRemainingVisitTime(),
                        currentState = npc.GetCurrentState(),
                        hasWorshipped = npc.GetHasWorshipped(),
                        worshipTimer = npc.GetWorshipTimer()
                    };

                    savedNPCStates.Add(state);
                    savedCount++;
                    
                    Debug.Log($"[NPCStateManager] 💾 保存NPC#{savedCount}: 位置={state.position}, 状态={state.currentState}, 剩余时间={state.remainingVisitTime:F1}秒");
                }
            }

            Debug.Log($"[NPCStateManager] ✅✅✅ 成功保存了 {savedNPCStates.Count} 个NPC的状态！");
        }

        /// <summary>
        /// 🆕 外部调用：手动触发NPC状态恢复
        /// </summary>
        public void TriggerRestoreNPCStates()
        {
            if (savedNPCStates.Count > 0 && !isRestoringStates)
            {
                Debug.Log($"[NPCStateManager] 🎬 手动触发恢复{savedNPCStates.Count}个NPC状态");
                StartCoroutine(RestoreNPCStatesDelayed());
            }
            else if (isRestoringStates)
            {
                Debug.LogWarning($"[NPCStateManager] ⚠️ 已经在恢复状态中，跳过");
            }
            else
            {
                Debug.LogWarning($"[NPCStateManager] ⚠️ 没有保存的NPC状态可以恢复");
            }
        }

        /// <summary>
        /// 延迟恢复NPC状态（等待场景初始化完成）
        /// </summary>
        private IEnumerator RestoreNPCStatesDelayed()
        {
            Debug.Log($"[NPCStateManager] 🎬 RestoreNPCStatesDelayed 协程开始！");
            isRestoringStates = true;

            // 等待2帧，确保场景完全初始化
            yield return null;
            yield return null;
            
            Debug.Log($"[NPCStateManager] 🔍 等待场景初始化完成，开始查找引用...");

            // 重新查找引用（场景重新加载后可能失效）
            if (npcSpawner == null)
                npcSpawner = FindObjectOfType<YardNPCSpawner>();

            if (grid == null)
                grid = FindObjectOfType<Grid>();
                
            Debug.Log($"[NPCStateManager] 📊 查找结果: npcSpawner={(npcSpawner != null ? "找到" : "未找到")}, grid={(grid != null ? "找到" : "未找到")}");

            if (npcSpawner == null)
            {
                Debug.LogError("[NPCStateManager] ❌ 无法找到YardNPCSpawner，无法恢复NPC状态");
                isRestoringStates = false;
                yield break;
            }

            Debug.Log($"[NPCStateManager] 🔄🔄🔄 开始恢复 {savedNPCStates.Count} 个NPC的状态...");

            // 逐个恢复NPC
            int restoredCount = 0;
            foreach (var state in savedNPCStates)
            {
                Debug.Log($"[NPCStateManager] 🔄 正在恢复NPC#{restoredCount + 1}...");
                
                // 生成NPC
                GameObject npcObj = npcSpawner.SpawnNPC();
                if (npcObj != null)
                {
                    // 恢复位置
                    npcObj.transform.position = state.position;
                    Debug.Log($"[NPCStateManager]    └─ 位置已恢复: {state.position}");

                    // 恢复状态
                    var npcController = npcObj.GetComponent<YardNPCController_Isometric>();
                    if (npcController != null)
                    {
                        npcController.RestoreState(
                            state.moveDirection,
                            state.remainingVisitTime,
                            state.currentState,
                            state.hasWorshipped,
                            state.worshipTimer
                        );
                        restoredCount++;
                        Debug.Log($"[NPCStateManager]    └─ 状态已恢复: {state.currentState}, 剩余时间={state.remainingVisitTime:F1}秒");
                    }
                    else
                    {
                        Debug.LogWarning($"[NPCStateManager]    └─ ⚠️ NPC缺少YardNPCController_Isometric组件");
                    }
                }
                else
                {
                    Debug.LogWarning($"[NPCStateManager]    └─ ⚠️ NPC生成失败");
                }

                // 每0.1秒恢复一个，避免卡顿
                yield return new WaitForSeconds(0.1f);
            }

            Debug.Log($"[NPCStateManager] ✅✅✅ 成功恢复了 {restoredCount}/{savedNPCStates.Count} 个NPC！");

            // 清空保存的状态（避免重复恢复）
            Debug.Log($"[NPCStateManager] 🧹 清空保存的状态列表");
            savedNPCStates.Clear();

            isRestoringStates = false;
            Debug.Log($"[NPCStateManager] 🎉 恢复流程完成！");
        }

        /// <summary>
        /// 手动保存NPC状态（供外部调用）
        /// </summary>
        public void ManualSaveStates()
        {
            SaveAllNPCStates();
        }

        /// <summary>
        /// 获取保存的NPC数量
        /// </summary>
        public int GetSavedNPCCount()
        {
            return savedNPCStates.Count;
        }

        /// <summary>
        /// 清除保存的状态
        /// </summary>
        public void ClearSavedStates()
        {
            savedNPCStates.Clear();
            Debug.Log("[NPCStateManager] 🧹 清除了保存的NPC状态");
        }

        private void OnApplicationQuit()
        {
            // 游戏退出时清除状态
            ClearSavedStates();
        }
    }
}

