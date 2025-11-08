using UnityEngine;
using System.Collections.Generic;

namespace YardSystem
{
    /// <summary>
    /// NPC专用通道系统
    /// 从NPC入口点连接到中心展台的2格宽道路
    /// </summary>
    public class YardNPCPathway : MonoBehaviour
    {
        public static YardNPCPathway Instance { get; private set; }

        [Header("通道配置")]
        [SerializeField] private Vector2Int npcSpawnPoint = new Vector2Int(1, 1);  // NPC入口点（右下角，与Spawner统一）
        [SerializeField] private Vector2Int showcaseEntryPoint = new Vector2Int(8, 8);  // 展台入口点（9x9左下边缘）
        [SerializeField] private int pathwayWidth = 2;  // 通道宽度
        
        [Header("通道地面Sprite")]
        [SerializeField] private Sprite pathGroundSprite;  // 通道地面sprite（手动拖拽）
        [SerializeField] private Color pathGroundColor = new Color(0.9f, 0.85f, 0.7f, 0.8f);  // 浅棕色，类似道路
        [SerializeField] private bool autoCreatePathSprite = true;  // 自动创建sprite
        
        [Header("可视化")]
        [SerializeField] private bool showGizmos = true;
        [SerializeField] private Color pathwayColor = new Color(0.2f, 0.8f, 1f, 0.5f);  // 蓝色通道
        
        private HashSet<Vector2Int> pathwayCells = new HashSet<Vector2Int>();
        private GameObject pathGroundParent;
        private List<GameObject> pathGroundTiles = new List<GameObject>();
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                GeneratePathway();
            }
            else
            {
                Debug.LogWarning("[YardNPCPathway] 检测到重复实例，销毁多余的");
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            RenderPathwayGround();
        }

        /// <summary>
        /// 生成NPC通道路径（优化的L形路径，完美连接showcase）
        /// </summary>
        private void GeneratePathway()
        {
            pathwayCells.Clear();
            
            int startX = npcSpawnPoint.x;
            int startY = npcSpawnPoint.y;
            int endX = showcaseEntryPoint.x;
            int endY = showcaseEntryPoint.y;
            
            // 🎯 优化的L形路径：确保转角处平滑连接
            
            // 1. 水平段：从spawn点到转角点（不包括转角）
            int minX = Mathf.Min(startX, endX);
            int maxX = Mathf.Max(startX, endX);
            for (int x = minX; x < maxX; x++)  // 不包括maxX，避免转角重复
            {
                pathwayCells.Add(new Vector2Int(x, startY));
                pathwayCells.Add(new Vector2Int(x, startY + 1));  // 2格宽
            }
            
            // 2. 垂直段（包括转角）：从起始Y到目标Y
            int minY = Mathf.Min(startY, endY);
            int maxY = Mathf.Max(startY, endY);
            for (int y = minY; y <= maxY; y++)
            {
                pathwayCells.Add(new Vector2Int(endX, y));
                pathwayCells.Add(new Vector2Int(endX + 1, y));  // 2格宽
            }
            
            // 3. 确保与showcase完美对接：添加showcase入口前的缓冲区
            // 在showcase入口(8,8)前添加一行，确保平滑过渡
            if (endY < 12)  // showcase中心是12,12，入口在8,8左下
            {
                // 添加showcase入口正前方的通道格子，确保NPC能顺利进入
                pathwayCells.Add(new Vector2Int(endX, endY + 2));
                pathwayCells.Add(new Vector2Int(endX + 1, endY + 2));
            }
            
            Debug.Log($"[YardNPCPathway] ✅ 优化L形通道生成完成！共 {pathwayCells.Count} 个格子");
            Debug.Log($"  - 入口点: ({npcSpawnPoint.x}, {npcSpawnPoint.y}) [右下角]");
            Debug.Log($"  - 展台入口: ({showcaseEntryPoint.x}, {showcaseEntryPoint.y}) [展台左下]");
            Debug.Log($"  - 转角点: ({endX}, {startY})");
            Debug.Log($"  - 通道宽度: {pathwayWidth}格");
            Debug.Log($"  - 路径类型: L形（水平→垂直），完美对接showcase");
        }

        /// <summary>
        /// 检查指定格子是否在通道内（不可建造）
        /// </summary>
        public bool IsInPathway(Vector2Int gridPos)
        {
            return pathwayCells.Contains(gridPos);
        }

        /// <summary>
        /// 检查指定格子是否在通道内（重载：接受x,y）
        /// </summary>
        public bool IsInPathway(int x, int y)
        {
            return IsInPathway(new Vector2Int(x, y));
        }

        /// <summary>
        /// 获取NPC spawn点的世界坐标
        /// </summary>
        public Vector3 GetSpawnWorldPosition(Grid grid)
        {
            if (grid == null) return Vector3.zero;
            return grid.GetCellCenterWorld(new Vector3Int(npcSpawnPoint.x, npcSpawnPoint.y, 0));
        }

        /// <summary>
        /// 获取所有通道格子（用于NPC导航）
        /// </summary>
        public HashSet<Vector2Int> GetAllPathwayCells()
        {
            return new HashSet<Vector2Int>(pathwayCells);
        }

        /// <summary>
        /// 渲染通道地面sprite（类似YardShowcaseCenter和YardGroundRenderer）
        /// </summary>
        private void RenderPathwayGround()
        {
            // 清理旧的
            if (pathGroundParent != null)
            {
                Destroy(pathGroundParent);
            }

            // 创建parent
            pathGroundParent = new GameObject("PathwayGround");
            pathGroundParent.transform.SetParent(transform);
            pathGroundParent.transform.localPosition = Vector3.zero;

            // 获取Grid
            Grid grid = FindObjectOfType<Grid>();
            if (grid == null)
            {
                Debug.LogError("[YardNPCPathway] ❌ 找不到Grid！");
                return;
            }

            // 获取或创建sprite
            Sprite sprite = GetPathGroundSprite();
            if (sprite == null)
            {
                Debug.LogError("[YardNPCPathway] ❌ 无法获取通道地面sprite！");
                return;
            }

            float cellSizeX = grid.cellSize.x;
            float cellSizeY = grid.cellSize.y;
            float spriteWidth = sprite.bounds.size.x;
            float spriteHeight = sprite.bounds.size.y;

            // 为每个通道格子创建地面sprite
            int tilesCreated = 0;
            foreach (var cell in pathwayCells)
            {
                GameObject tile = new GameObject($"PathTile_{cell.x}_{cell.y}");
                tile.transform.SetParent(pathGroundParent.transform);

                // 设置位置
                Vector3 cellCenter = grid.GetCellCenterWorld(new Vector3Int(cell.x, cell.y, 0));
                tile.transform.position = cellCenter;

                // 添加SpriteRenderer
                SpriteRenderer sr = tile.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.color = pathGroundColor;
                sr.sortingLayerName = "Default";
                sr.sortingOrder = -9000;  // 在普通地面(-10000)之上，在网格线(-500)之下

                // 精确缩放以匹配格子（与YardGroundRenderer一致）
                float scaleX = cellSizeX / spriteWidth * 1.25f;  // 使用相同的overlap factor
                float scaleY = cellSizeY / spriteHeight * 1.25f;
                tile.transform.localScale = new Vector3(scaleX, scaleY, 1f);

                pathGroundTiles.Add(tile);
                tilesCreated++;
            }

            Debug.Log($"[YardNPCPathway] ✅ 通道地面渲染完成！创建了 {tilesCreated} 个地面瓦片");
        }

        /// <summary>
        /// 获取通道地面sprite（手动拖拽 或 自动创建）
        /// </summary>
        private Sprite GetPathGroundSprite()
        {
            if (pathGroundSprite != null)
            {
                Debug.Log("[YardNPCPathway] 使用手动拖拽的通道地面sprite");
                return pathGroundSprite;
            }

            if (autoCreatePathSprite)
            {
                Debug.Log("[YardNPCPathway] 自动创建通道地面sprite");
                return CreateRectangleSprite(128);  // 与YardGroundRenderer一致
            }

            return null;
        }

        /// <summary>
        /// 创建简单的矩形sprite
        /// </summary>
        private Sprite CreateRectangleSprite(int size)
        {
            Texture2D texture = new Texture2D(size, size);
            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }
            texture.SetPixels(pixels);
            texture.Apply();

            float ppu = 64f;  // 与YardGroundRenderer一致
            Sprite sprite = Sprite.Create(
                texture,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                ppu
            );

            return sprite;
        }

        private void OnDrawGizmos()
        {
            if (!showGizmos) return;

            // 🎯 在Scene视图中可视化通道
            Grid grid = FindObjectOfType<Grid>();
            if (grid == null) return;

            // 如果还没生成，临时生成一次用于Gizmo显示
            if (pathwayCells.Count == 0)
            {
                GeneratePathway();
            }

            Gizmos.color = pathwayColor;
            foreach (var cell in pathwayCells)
            {
                Vector3 cellCenter = grid.GetCellCenterWorld(new Vector3Int(cell.x, cell.y, 0));
                float cellSizeX = grid.cellSize.x;
                float cellSizeY = grid.cellSize.y;
                
                // 绘制菱形轮廓
                Vector3 top = cellCenter + new Vector3(0, cellSizeY / 2f, 0);
                Vector3 right = cellCenter + new Vector3(cellSizeX / 2f, 0, 0);
                Vector3 bottom = cellCenter + new Vector3(0, -cellSizeY / 2f, 0);
                Vector3 left = cellCenter + new Vector3(-cellSizeX / 2f, 0, 0);
                
                Gizmos.DrawLine(top, right);
                Gizmos.DrawLine(right, bottom);
                Gizmos.DrawLine(bottom, left);
                Gizmos.DrawLine(left, top);
            }

            // 绘制spawn点（绿色圆圈）
            Gizmos.color = Color.green;
            Vector3 spawnPos = grid.GetCellCenterWorld(new Vector3Int(npcSpawnPoint.x, npcSpawnPoint.y, 0));
            Gizmos.DrawWireSphere(spawnPos, 0.3f);
            
            // 绘制展台入口点（黄色圆圈）
            Gizmos.color = Color.yellow;
            Vector3 entryPos = grid.GetCellCenterWorld(new Vector3Int(showcaseEntryPoint.x, showcaseEntryPoint.y, 0));
            Gizmos.DrawWireSphere(entryPos, 0.3f);
        }
    }
}

