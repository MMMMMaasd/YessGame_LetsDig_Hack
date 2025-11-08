using System.Collections.Generic;
using UnityEngine;

namespace YardSystem
{
    /// <summary>
    /// NPC生成器
    /// 在院子的spawn点生成访客NPC
    /// </summary>
    public class YardNPCSpawner : MonoBehaviour
    {
        public static YardNPCSpawner Instance { get; private set; }

        [Header("NPC设置")]
        [SerializeField] private GameObject npcPrefab;  // NPC预制体
        // ⭐ 移除硬编码的maxNPCCount，由YardVisitorManager基于吸引力动态控制数量

        [Header("Spawn点设置（Grid坐标）")]
        [SerializeField] private Vector2Int spawnGridPosition = new Vector2Int(1, 1);  // 左下角

        [Header("参观设置")]
        [SerializeField] private float minVisitDuration = 20f;  // 最短参观时间
        [SerializeField] private float maxVisitDuration = 60f;  // 最长参观时间

        [Header("网格边界")]
        [SerializeField] private Vector2Int minGridBounds = new Vector2Int(1, 1);
        [SerializeField] private Vector2Int maxGridBounds = new Vector2Int(24, 20);

        [Header("引用")]
        [SerializeField] private Grid grid;

        // 当前NPC列表
        private List<GameObject> activeNPCs = new List<GameObject>();

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            // 🎯 找到Grid
            if (grid == null)
            {
                grid = FindObjectOfType<Grid>();
            }
        }

        private void Start()
        {
            // 🎯 清理null引用
            CleanupNPCList();

            Debug.Log($"[NPCSpawner] ✅ 初始化完成，Spawn点Grid({spawnGridPosition.x}, {spawnGridPosition.y})");
        }

        private void Update()
        {
            // 🎯 定期清理null引用（NPC离开后）
            if (Time.frameCount % 60 == 0)
            {
                CleanupNPCList();
            }
        }

        /// <summary>
        /// 生成一个NPC
        /// ⭐ 数量控制由YardVisitorManager负责，基于吸引力动态计算
        /// </summary>
        public GameObject SpawnNPC()
        {
            // 🎯 清理null引用
            CleanupNPCList();

            // 🎯 检查Prefab
            if (npcPrefab == null)
            {
                Debug.LogError("[NPCSpawner] ❌ NPC Prefab未设置！");
                return null;
            }

            // 🎯 检查Grid
            if (grid == null)
            {
                Debug.LogError("[NPCSpawner] ❌ Grid未找到！");
                return null;
            }

            // 🎯 计算spawn点的世界坐标（优先使用通道系统的spawn点）
            Vector3 spawnWorldPos;
            if (YardNPCPathway.Instance != null)
            {
                spawnWorldPos = YardNPCPathway.Instance.GetSpawnWorldPosition(grid);
                Debug.Log($"[NPCSpawner] 🚪 使用通道系统spawn点");
            }
            else
            {
                Vector3Int spawnGridPos3D = new Vector3Int(spawnGridPosition.x, spawnGridPosition.y, 0);
                spawnWorldPos = grid.GetCellCenterWorld(spawnGridPos3D);
                Debug.Log($"[NPCSpawner] 📍 使用默认spawn点: ({spawnGridPosition.x}, {spawnGridPosition.y})");
            }
            spawnWorldPos.z = 0;

            // 🎯 生成NPC
            GameObject npcObj = Instantiate(npcPrefab, spawnWorldPos, Quaternion.identity);
            npcObj.name = $"NPC_{activeNPCs.Count + 1}";
            npcObj.transform.SetParent(transform);  // 设置为Spawner的子对象

            // 🎯 配置NPC Controller
            YardNPCController_Isometric controller = npcObj.GetComponent<YardNPCController_Isometric>();
            if (controller != null)
            {
                float visitDuration = Random.Range(minVisitDuration, maxVisitDuration);
                controller.SetVisitDuration(visitDuration);
                controller.SetGridBounds(minGridBounds, maxGridBounds);
            }
            else
            {
                Debug.LogWarning($"[NPCSpawner] ⚠️ NPC没有YardNPCController_Isometric组件");
            }

            // 🎯 添加到列表
            activeNPCs.Add(npcObj);
            
            // ⭐ 显示当前NPC数量（方便调试）
            Debug.Log($"[NPCSpawner] 🎊 生成NPC: {npcObj.name}, 位置={spawnWorldPos}, 当前场景NPC数: {activeNPCs.Count}");

            return npcObj;
        }

        /// <summary>
        /// 生成多个NPC
        /// ⭐ 调用者负责控制数量，此方法不做限制检查
        /// </summary>
        public void SpawnNPCs(int count)
        {
            for (int i = 0; i < count; i++)
            {
                SpawnNPC();
            }
        }

        /// <summary>
        /// 清理null引用（NPC离开后）
        /// </summary>
        private void CleanupNPCList()
        {
            activeNPCs.RemoveAll(npc => npc == null);
        }

        /// <summary>
        /// 获取当前NPC数量
        /// </summary>
        public int GetActiveNPCCount()
        {
            CleanupNPCList();
            return activeNPCs.Count;
        }

        /// <summary>
        /// 清除所有NPC
        /// </summary>
        public void ClearAllNPCs()
        {
            foreach (var npc in activeNPCs)
            {
                if (npc != null)
                {
                    Destroy(npc);
                }
            }
            activeNPCs.Clear();

            Debug.Log("[NPCSpawner] 🧹 清除所有NPC");
        }

        /// <summary>
        /// 设置Spawn点（Grid坐标）
        /// </summary>
        public void SetSpawnPoint(Vector2Int gridPos)
        {
            spawnGridPosition = gridPos;
            Debug.Log($"[NPCSpawner] 📍 设置Spawn点: Grid({gridPos.x}, {gridPos.y})");
        }

        /// <summary>
        /// 设置Grid边界
        /// </summary>
        public void SetGridBounds(Vector2Int min, Vector2Int max)
        {
            minGridBounds = min;
            maxGridBounds = max;
            Debug.Log($"[NPCSpawner] 📐 设置Grid边界: ({min.x},{min.y}) - ({max.x},{max.y})");
        }

        private void OnDrawGizmos()
        {
            // 🎯 Debug：绘制Spawn点
            if (grid != null)
            {
                Vector3Int spawnGridPos3D = new Vector3Int(spawnGridPosition.x, spawnGridPosition.y, 0);
                Vector3 spawnWorldPos = grid.GetCellCenterWorld(spawnGridPos3D);

                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(spawnWorldPos, 0.5f);
                
                // 🎯 绘制边界
                Gizmos.color = Color.yellow;
                Vector3 minWorld = grid.GetCellCenterWorld(new Vector3Int(minGridBounds.x, minGridBounds.y, 0));
                Vector3 maxWorld = grid.GetCellCenterWorld(new Vector3Int(maxGridBounds.x, maxGridBounds.y, 0));
                
                // 简化：只画4个角点
                Gizmos.DrawWireSphere(minWorld, 0.3f);
                Gizmos.DrawWireSphere(maxWorld, 0.3f);
            }
        }
    }
}

