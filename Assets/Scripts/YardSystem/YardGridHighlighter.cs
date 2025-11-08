using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace YardSystem
{
    /// <summary>
    /// 网格高亮器 - 实时显示BuildingGhost占用的格子
    /// 绿色=可建造，红色=不可建造
    /// </summary>
    public class YardGridHighlighter : MonoBehaviour
    {
        [Header("高亮颜色")]
        [SerializeField] private Color validHighlightColor = new Color(0.5f, 1f, 0.5f, 0.4f);
        [SerializeField] private Color invalidHighlightColor = new Color(1f, 0.3f, 0.3f, 0.4f);

        [Header("引用")]
        [SerializeField] private RectTransform gridContainer;

        private List<GameObject> highlightCells = new List<GameObject>();
        private YardBuildingGhost_V2 ghost;

        private void Start()
        {
            // 🎯 延迟查找Ghost，等待Ghost初始化
            Invoke("FindGhost", 0.2f);

            if (gridContainer == null)
            {
                Debug.LogError("[GridHighlighter] ❌ gridContainer未设置！");
            }
        }

        private void FindGhost()
        {
            ghost = FindObjectOfType<YardBuildingGhost_V2>();
            
            if (ghost == null)
            {
                Debug.LogError("[GridHighlighter] ❌ 未找到YardBuildingGhost_V2！");
            }
            else
            {
                Debug.Log("[GridHighlighter] ✅ 找到YardBuildingGhost_V2，准备高亮格子");
            }
        }

        private void LateUpdate()
        {
            // 🎯 Debug：每60帧检查状态
            if (Time.frameCount % 60 == 0)
            {
                Debug.Log($"[GridHighlighter] 🔄 LateUpdate: ghost={(ghost != null ? "存在" : "null")}, active={(ghost != null ? ghost.gameObject.activeInHierarchy.ToString() : "N/A")}");
            }

            if (ghost == null)
            {
                if (Time.frameCount % 180 == 0)
                {
                    Debug.LogWarning("[GridHighlighter] ⚠️ Ghost为null，尝试重新查找");
                    ghost = FindObjectOfType<YardBuildingGhost_V2>();
                }
                ClearHighlights();
                return;
            }

            if (!ghost.gameObject.activeInHierarchy)
            {
                ClearHighlights();
                return;
            }

            // 🎯 预放置状态也显示高亮（用于旋转时显示）
            // 不清除高亮，继续显示

            // 🎯 更新高亮格子
            UpdateHighlights();
        }

        /// <summary>
        /// 更新高亮格子
        /// </summary>
        private void UpdateHighlights()
        {
            var building = YardGridBuildingSystem_UI.Instance?.GetSelectedBuildingType();
            if (building == null)
            {
                ClearHighlights();
                return;
            }

            // 🎯 获取Grid位置
            Vector2Int gridPos;
            if (ghost.IsPrePlaced())
            {
                // 🎯 预放置状态：使用固定的预放置位置
                gridPos = ghost.GetPrePlacedGridPos();
                Debug.Log($"[GridHighlighter] 🔒 预放置状态，使用固定Grid位置: ({gridPos.x},{gridPos.y})");
            }
            else
            {
                // 🎯 拖动状态：使用鼠标当前位置
                gridPos = GetCurrentGridPosition();
            }

            YardBuildingDir dir = YardGridBuildingSystem_UI.Instance.GetCurrentDirection();

            // 🎯 获取建筑占用的所有格子
            List<Vector2Int> occupiedCells = building.GetGridPositionList(gridPos, dir);

            // 🎯 检查是否可建造
            bool canBuild = YardGridBuildingSystem_UI.Instance.CanBuildAt(gridPos, building, dir);
            Color highlightColor = canBuild ? validHighlightColor : invalidHighlightColor;

            // 🎯 Debug
            if (Time.frameCount % 60 == 0)
            {
                Debug.Log($"[GridHighlighter] 🎨 高亮格子: Grid({gridPos.x},{gridPos.y}), 占用{occupiedCells.Count}格, 颜色:{(canBuild ? "绿色" : "红色")}");
            }

            // 🎯 创建或更新高亮格子
            while (highlightCells.Count < occupiedCells.Count)
            {
                GameObject cell = CreateHighlightCell();
                highlightCells.Add(cell);
                Debug.Log($"[GridHighlighter] ➕ 创建高亮格子，总数:{highlightCells.Count}");
            }

            // 🎯 更新每个高亮格子的位置和颜色
            for (int i = 0; i < occupiedCells.Count; i++)
            {
                Vector2Int cellGridPos = occupiedCells[i];
                UpdateHighlightCell(highlightCells[i], cellGridPos, highlightColor);
            }

            // 🎯 隐藏多余的格子
            for (int i = occupiedCells.Count; i < highlightCells.Count; i++)
            {
                highlightCells[i].SetActive(false);
            }
        }

        /// <summary>
        /// 创建单个高亮格子
        /// </summary>
        private GameObject CreateHighlightCell()
        {
            GameObject cellObj = new GameObject("HighlightCell");
            cellObj.transform.SetParent(gridContainer, false);

            // 添加Image组件
            Image img = cellObj.AddComponent<Image>();
            img.color = validHighlightColor;
            img.raycastTarget = false;  // 🎯 不拦截点击

            // 设置RectTransform
            RectTransform rect = cellObj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0, 0);  // 左下角锚点

            float cellSize = YardGridBuildingSystem_UI.Instance.GetCellSize();
            rect.sizeDelta = new Vector2(cellSize, cellSize);

            Debug.Log($"[GridHighlighter] ➕ 创建高亮格子: 大小{cellSize}×{cellSize}");

            return cellObj;
        }

        /// <summary>
        /// 更新单个高亮格子
        /// </summary>
        private void UpdateHighlightCell(GameObject cellObj, Vector2Int gridPos, Color color)
        {
            if (!cellObj.activeSelf)
            {
                cellObj.SetActive(true);
            }

            // 更新颜色
            Image img = cellObj.GetComponent<Image>();
            if (img != null)
            {
                img.color = color;
            }

            // 更新位置（Grid坐标转UI坐标）
            RectTransform rect = cellObj.GetComponent<RectTransform>();
            if (rect != null)
            {
                float cellSize = YardGridBuildingSystem_UI.Instance.GetCellSize();
                Vector2 gridSize = gridContainer.sizeDelta;
                Vector2 gridOrigin = -gridSize / 2f;  // (-1250, -1050)

                Vector2 gridPosInPixels = new Vector2(gridPos.x * cellSize, gridPos.y * cellSize);
                Vector2 finalUIPos = gridOrigin + gridPosInPixels;

                rect.anchoredPosition = finalUIPos;
                
                // 🎯 Debug
                if (Time.frameCount % 120 == 0 && cellObj.activeSelf)
                {
                    Debug.Log($"[GridHighlighter] 📍 高亮格子Grid({gridPos.x},{gridPos.y}) → UI位置{finalUIPos}, 颜色:{color}");
                }
            }
        }

        /// <summary>
        /// 清除所有高亮
        /// </summary>
        private void ClearHighlights()
        {
            foreach (var cell in highlightCells)
            {
                if (cell != null)
                {
                    cell.SetActive(false);
                }
            }
        }

        /// <summary>
        /// 获取Ghost当前对应的Grid位置
        /// </summary>
        private Vector2Int GetCurrentGridPosition()
        {
            Vector3 inputPosition = Input.touchCount > 0 ? (Vector3)Input.GetTouch(0).position : Input.mousePosition;
            Vector2 gridLocalPoint;

            Camera cam = GetComponentInParent<Canvas>()?.worldCamera ?? Camera.main;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                gridContainer,
                inputPosition,
                cam,
                out gridLocalPoint))
            {
                float cellSize = YardGridBuildingSystem_UI.Instance.GetCellSize();
                Vector2 gridSize = gridContainer.sizeDelta;
                Vector2 gridOrigin = -gridSize / 2f;
                Vector2 offsetFromOrigin = gridLocalPoint - gridOrigin;

                int gridX = Mathf.FloorToInt(offsetFromOrigin.x / cellSize);
                int gridY = Mathf.FloorToInt(offsetFromOrigin.y / cellSize);

                gridX = Mathf.Clamp(gridX, 0, YardGridBuildingSystem_UI.Instance.GetGridSize().x - 1);
                gridY = Mathf.Clamp(gridY, 0, YardGridBuildingSystem_UI.Instance.GetGridSize().y - 1);

                return new Vector2Int(gridX, gridY);
            }

            return Vector2Int.zero;
        }

        private void OnDestroy()
        {
            // 清理高亮格子
            foreach (var cell in highlightCells)
            {
                if (cell != null)
                {
                    Destroy(cell);
                }
            }
            highlightCells.Clear();
        }
    }
}

