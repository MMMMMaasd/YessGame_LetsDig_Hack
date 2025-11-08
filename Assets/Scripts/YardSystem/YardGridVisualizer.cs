using UnityEngine;
using UnityEngine.UI;

namespace YardSystem
{
    /// <summary>
    /// 院子网格可视化器
    /// 在建造模式时显示网格线
    /// </summary>
    public class YardGridVisualizer : MonoBehaviour
    {
        [Header("网格线设置")]
        [SerializeField] private RectTransform gridContainer;
        [SerializeField] private Color gridLineColor = new Color(1f, 1f, 1f, 0.3f);
        [SerializeField] private float gridLineWidth = 2f;

        private GameObject gridLinesContainer;
        private bool isGridVisible = false;

        private void Start()
        {
            // 🎯 延迟创建网格线，等待Grid系统初始化
            Invoke("DelayedInitialize", 0.1f);
        }

        private void DelayedInitialize()
        {
            CreateGridLines();
            HideGrid();  // 🎯 初始必须隐藏！

            // 订阅建造模式事件
            if (YardGridBuildingSystem_UI.Instance != null)
            {
                YardGridBuildingSystem_UI.Instance.OnSelectedChanged += OnBuildModeChanged;
                Debug.Log("[YardGridVisualizer] ✅ 已订阅建造模式事件");
            }
            else
            {
                Debug.LogError("[YardGridVisualizer] ❌ YardGridBuildingSystem_UI未找到！");
            }
        }

        private void OnDestroy()
        {
            if (YardGridBuildingSystem_UI.Instance != null)
            {
                YardGridBuildingSystem_UI.Instance.OnSelectedChanged -= OnBuildModeChanged;
            }
        }

        private void OnBuildModeChanged(object sender, System.EventArgs e)
        {
            var selectedBuilding = YardGridBuildingSystem_UI.Instance?.GetSelectedBuildingType();
            
            Debug.Log($"[YardGridVisualizer] 🔄 建造模式变化: selectedBuilding={(selectedBuilding != null ? selectedBuilding.DisplayName : "null")}");
            
            if (selectedBuilding != null)
            {
                ShowGrid();
            }
            else
            {
                HideGrid();
            }
        }

        /// <summary>
        /// 创建网格线
        /// </summary>
        private void CreateGridLines()
        {
            if (gridContainer == null || YardGridBuildingSystem_UI.Instance == null) return;

            // 创建网格线容器
            gridLinesContainer = new GameObject("GridLines");
            RectTransform linesRect = gridLinesContainer.AddComponent<RectTransform>();
            linesRect.SetParent(gridContainer, false);
            linesRect.anchorMin = new Vector2(0, 0);
            linesRect.anchorMax = new Vector2(1, 1);
            linesRect.sizeDelta = Vector2.zero;
            linesRect.anchoredPosition = Vector2.zero;
            linesRect.SetAsFirstSibling(); // 放在最底层

            int gridWidth = YardGridBuildingSystem_UI.Instance.GetGridSize().x;
            int gridHeight = YardGridBuildingSystem_UI.Instance.GetGridSize().y;
            float cellSize = YardGridBuildingSystem_UI.Instance.GetCellSize();

            // 计算Grid总尺寸
            float totalWidth = gridWidth * cellSize;
            float totalHeight = gridHeight * cellSize;

            // 🎯 创建垂直线
            for (int x = 0; x <= gridWidth; x++)
            {
                CreateLine($"VLine_{x}", new Vector2(x * cellSize, 0), new Vector2(x * cellSize, totalHeight), linesRect);
            }

            // 🎯 创建水平线
            for (int y = 0; y <= gridHeight; y++)
            {
                CreateLine($"HLine_{y}", new Vector2(0, y * cellSize), new Vector2(totalWidth, y * cellSize), linesRect);
            }

            Debug.Log($"[YardGridVisualizer] ✅ 创建了 {gridWidth + gridHeight + 2} 条网格线");
        }

        /// <summary>
        /// 创建单条线
        /// </summary>
        private void CreateLine(string name, Vector2 start, Vector2 end, RectTransform parent)
        {
            GameObject lineObj = new GameObject(name);
            RectTransform lineRect = lineObj.AddComponent<RectTransform>();
            lineRect.SetParent(parent, false);

            Image lineImage = lineObj.AddComponent<Image>();
            lineImage.color = gridLineColor;

            // 转换为UI坐标（中心为原点）
            Vector2 containerSize = gridContainer.sizeDelta;
            Vector2 uiStart = start - containerSize / 2f;
            Vector2 uiEnd = end - containerSize / 2f;

            // 计算线的中心点和长度
            Vector2 center = (uiStart + uiEnd) / 2f;
            float length = Vector2.Distance(uiStart, uiEnd);
            float angle = Mathf.Atan2(uiEnd.y - uiStart.y, uiEnd.x - uiStart.x) * Mathf.Rad2Deg;

            lineRect.anchoredPosition = center;
            lineRect.sizeDelta = new Vector2(length, gridLineWidth);
            lineRect.localRotation = Quaternion.Euler(0, 0, angle);
            lineRect.pivot = new Vector2(0.5f, 0.5f);
        }

        /// <summary>
        /// 显示网格
        /// </summary>
        public void ShowGrid()
        {
            if (gridLinesContainer != null && !isGridVisible)
            {
                gridLinesContainer.SetActive(true);
                isGridVisible = true;
                Debug.Log("[YardGridVisualizer] 🔲 显示网格线");
            }
        }

        /// <summary>
        /// 隐藏网格
        /// </summary>
        public void HideGrid()
        {
            if (gridLinesContainer != null)
            {
                if (isGridVisible)
                {
                    gridLinesContainer.SetActive(false);
                    isGridVisible = false;
                    Debug.Log("[YardGridVisualizer] ⬜ 隐藏网格线");
                }
                else
                {
                    // 即使已经隐藏，也确保SetActive(false)
                    gridLinesContainer.SetActive(false);
                    Debug.Log("[YardGridVisualizer] ⬜ 确保网格线隐藏（已隐藏）");
                }
            }
            else
            {
                Debug.LogWarning("[YardGridVisualizer] ⚠️ gridLinesContainer为null，无法隐藏");
            }
        }
    }
}

