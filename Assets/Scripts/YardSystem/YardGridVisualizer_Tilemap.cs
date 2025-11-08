using UnityEngine;
using UnityEngine.Tilemaps;

namespace YardSystem
{
    /// <summary>
    /// Tilemap网格可视化器
    /// 在运行时显示Isometric网格线
    /// </summary>
    public class YardGridVisualizer_Tilemap : MonoBehaviour
    {
    [Header("设置")]
        [SerializeField] private Grid grid;
        [SerializeField] private int gridWidth = 25;
        [SerializeField] private int gridHeight = 21;
        [SerializeField] private Color gridLineColor = new Color(0f, 0f, 0f, 1f);  // ⬅️ 改为黑色，完全不透明
        [SerializeField] private float lineWidth = 0.05f;  // ⬅️ 线宽加粗2.5倍
        [SerializeField] private bool alwaysShow = false;  // 🎯 只在建造模式显示

        private GameObject gridLinesContainer;

        private void Start()
        {
            CreateIsometricGridLines();
            
            // 🎯 初始隐藏网格线（只在建造模式显示）
            HideGrid();
            
            // 订阅建造模式事件
            if (YardGridBuildingSystem_Tilemap.Instance != null)
            {
                YardGridBuildingSystem_Tilemap.Instance.OnSelectedChanged += OnBuildModeChanged;
            }
            
            Debug.Log("[GridVisualizer_Tilemap] ✅ 初始化完成（网格线已隐藏，只在建造模式显示）");
        }

        private void OnDestroy()
        {
            if (YardGridBuildingSystem_Tilemap.Instance != null)
            {
                YardGridBuildingSystem_Tilemap.Instance.OnSelectedChanged -= OnBuildModeChanged;
            }
        }

        private void OnBuildModeChanged(object sender, System.EventArgs e)
        {
            var selected = YardGridBuildingSystem_Tilemap.Instance?.GetSelectedBuildingType();
            
            if (selected != null)
            {
                ShowGrid();
            }
            else
            {
                HideGrid();
            }
        }

        /// <summary>
        /// 创建Isometric网格线（跳过中心展台九宫格）
        /// </summary>
        private void CreateIsometricGridLines()
        {
            if (grid == null)
            {
                Debug.LogError("[GridVisualizer_Tilemap] ❌ Grid引用为空！");
                return;
            }

            gridLinesContainer = new GameObject("GridLines");
            gridLinesContainer.transform.SetParent(transform, false);
            gridLinesContainer.transform.localPosition = Vector3.zero;

            Debug.Log($"[GridVisualizer_Tilemap] 🔧 开始创建网格线，Grid位置: {transform.position}");

            int skippedCount = 0;
            int drawnCount = 0;

            // 🎯 为每个格子绘制四条边（菱形）
            for (int x = 0; x < gridWidth; x++)
            {
                for (int y = 0; y < gridHeight; y++)
                {
                    // 🆕 检查是否在中心展台九宫格区域
                    if (YardShowcaseCenter.Instance != null && 
                        YardShowcaseCenter.Instance.IsInRestrictedArea(new Vector2Int(x, y)))
                    {
                        skippedCount++;
                        continue;  // 跳过九宫格内的格子
                    }

                    // 🆕 检查是否在NPC通道区域
                    if (YardNPCPathway.Instance != null && 
                        YardNPCPathway.Instance.IsInPathway(x, y))
                    {
                        skippedCount++;
                        continue;  // 跳过NPC通道的格子
                    }

                    // 画这个格子的四条边
                    // 左边
                    DrawIsometricLine(x, y, x, y + 1, gridLineColor);
                    // 下边
                    DrawIsometricLine(x, y, x + 1, y, gridLineColor);
                    // 右边（只在边界绘制，避免重复）
                    if (x == gridWidth - 1)
                    {
                        DrawIsometricLine(x + 1, y, x + 1, y + 1, gridLineColor);
                    }
                    // 上边（只在边界绘制，避免重复）
                    if (y == gridHeight - 1)
                    {
                        DrawIsometricLine(x, y + 1, x + 1, y + 1, gridLineColor);
                    }

                    drawnCount++;
                }
            }

            // 🎯 Debug：显示Grid边界
            Vector3 bottomLeft = grid.CellToWorld(new Vector3Int(0, 0, 0));
            Vector3 topRight = grid.CellToWorld(new Vector3Int(gridWidth, gridHeight, 0));
            Debug.Log($"[GridVisualizer_Tilemap] 📐 Grid范围: 左下{bottomLeft} → 右上{topRight}");
            Debug.Log($"[GridVisualizer_Tilemap] ✅ 创建了{drawnCount}个格子的网格线（跳过了{skippedCount}个中心展台格子）");
        }

        /// <summary>
        /// 绘制Isometric线条
        /// </summary>
        private void DrawIsometricLine(int x1, int y1, int x2, int y2, Color color)
        {
            GameObject lineObj = new GameObject($"Line_{x1}_{y1}_to_{x2}_{y2}");
            lineObj.transform.SetParent(gridLinesContainer.transform, false);
            lineObj.layer = gameObject.layer;  // 继承父对象的Layer

            LineRenderer line = lineObj.AddComponent<LineRenderer>();
            
            // 🎯 LineRenderer设置（确保可见）
            line.startWidth = lineWidth;
            line.endWidth = lineWidth;
            
            // 🎯 使用Unlit shader确保线条始终可见
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");  // 备用shader
            }
            
            if (shader != null)
            {
                line.material = new Material(shader);
                line.material.color = color;
            }
            else
            {
                Debug.LogWarning("[GridVisualizer_Tilemap] ⚠️ 未找到合适的Shader，使用默认Material");
            }
            
            line.startColor = color;
            line.endColor = color;
            line.sortingLayerName = "Default";
            line.sortingOrder = -500;  // 在地面上方，建筑下方
            line.useWorldSpace = true;
            line.alignment = LineAlignment.View;  // 确保线条朝向相机

            // 🎯 使用Grid的CellToWorld转换为Isometric坐标
            Vector3 start = grid.CellToWorld(new Vector3Int(x1, y1, 0));
            Vector3 end = grid.CellToWorld(new Vector3Int(x2, y2, 0));
            
            // 🎯 确保Z坐标一致，避免z-fighting
            start.z = -0.5f;  // 稍微向后，确保在背景前
            end.z = -0.5f;

            line.positionCount = 2;
            line.SetPosition(0, start);
            line.SetPosition(1, end);
            
            // 🎯 Debug：验证线条创建
            if ((x1 == 0 && y1 == 0 && x2 == 0 && y2 == gridHeight) || 
                (x1 == 0 && y1 == 0 && x2 == gridWidth && y2 == 0))
            {
                Debug.Log($"[GridVisualizer_Tilemap] 🔍 边界线: ({x1},{y1})-({x2},{y2}), Start={start}, End={end}");
            }
        }

        public void ShowGrid()
        {
            if (gridLinesContainer != null)
            {
                gridLinesContainer.SetActive(true);
                
                // 🎯 Debug：显示Grid在Scene中的位置
                Vector3 gridWorldPos = transform.position;
                Vector3 cameraPos = Camera.main != null ? Camera.main.transform.position : Vector3.zero;
                float distance = Vector3.Distance(new Vector3(gridWorldPos.x, gridWorldPos.y, 0), new Vector3(cameraPos.x, cameraPos.y, 0));
                
                Debug.Log("[GridVisualizer_Tilemap] 🔲 显示Isometric网格线");
                Debug.Log($"[GridVisualizer_Tilemap] 📍 Grid位置: {gridWorldPos}");
                Debug.Log($"[GridVisualizer_Tilemap] 📷 相机位置: {cameraPos}");
                Debug.Log($"[GridVisualizer_Tilemap] 📏 相机到Grid距离(XY): {distance}");
                Debug.Log($"[GridVisualizer_Tilemap] 💡 如果看不到Grid，请在Scene视图查看Grid位置，然后调整相机");
            }
        }

        public void HideGrid()
        {
            if (gridLinesContainer != null)
            {
                gridLinesContainer.SetActive(false);
                Debug.Log("[GridVisualizer_Tilemap] ⬜ 隐藏网格线");
            }
        }

        private void OnDrawGizmos()
        {
            // 🎯 在Scene视图绘制Grid边界（红色框）
            if (grid != null)
            {
                Gizmos.color = Color.red;
                
                Vector3 bottomLeft = grid.CellToWorld(new Vector3Int(0, 0, 0));
                Vector3 bottomRight = grid.CellToWorld(new Vector3Int(gridWidth, 0, 0));
                Vector3 topLeft = grid.CellToWorld(new Vector3Int(0, gridHeight, 0));
                Vector3 topRight = grid.CellToWorld(new Vector3Int(gridWidth, gridHeight, 0));
                
                Gizmos.DrawLine(bottomLeft, bottomRight);
                Gizmos.DrawLine(bottomRight, topRight);
                Gizmos.DrawLine(topRight, topLeft);
                Gizmos.DrawLine(topLeft, bottomLeft);
                
                // 绘制X标记Grid中心
                Vector3 center = grid.CellToWorld(new Vector3Int(gridWidth / 2, gridHeight / 2, 0));
                Gizmos.DrawLine(center + Vector3.left * 0.5f, center + Vector3.right * 0.5f);
                Gizmos.DrawLine(center + Vector3.down * 0.5f, center + Vector3.up * 0.5f);
            }
        }
    }
}

