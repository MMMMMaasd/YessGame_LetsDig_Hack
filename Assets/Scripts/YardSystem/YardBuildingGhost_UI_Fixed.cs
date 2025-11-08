using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace YardSystem
{
    /// <summary>
    /// 院子建筑预览（UI版本，彻底修复）
    /// BuildingGhost在Viewport下，跟随鼠标在可见区域内移动
    /// </summary>
    public class YardBuildingGhost_UI_Fixed : MonoBehaviour
    {
        [Header("UI设置")]
        [SerializeField] private RectTransform viewport;           // Viewport引用
        [SerializeField] private RectTransform gridContainer;      // Content（GridContainer）引用
        [SerializeField] private Image ghostImage;                 // 预览图片

        [Header("预览颜色")]
        [SerializeField] private Color validColor = new Color(0.5f, 1f, 0.5f, 0.7f);
        [SerializeField] private Color invalidColor = new Color(1f, 0.3f, 0.3f, 0.7f);

        private RectTransform rectTransform;
        private Canvas canvas;
        private Camera uiCamera;
        private bool isActive = false;

        private void Start()
        {
            rectTransform = GetComponent<RectTransform>();
            canvas = GetComponentInParent<Canvas>();
            uiCamera = canvas != null ? (canvas.worldCamera ?? Camera.main) : Camera.main;

            if (ghostImage == null)
            {
                ghostImage = GetComponent<Image>();
            }

            // 初始隐藏
            gameObject.SetActive(false);

            // 订阅事件
            if (YardGridBuildingSystem_UI.Instance != null)
            {
                YardGridBuildingSystem_UI.Instance.OnSelectedChanged += OnSelectedChanged;
                Debug.Log("[YardBuildingGhost_UI_Fixed] ✅ 已订阅事件");
            }
        }

        private void OnDestroy()
        {
            if (YardGridBuildingSystem_UI.Instance != null)
            {
                YardGridBuildingSystem_UI.Instance.OnSelectedChanged -= OnSelectedChanged;
            }
        }

        private void OnSelectedChanged(object sender, System.EventArgs e)
        {
            RefreshVisual();
        }

        private void LateUpdate()
        {
            if (!isActive || YardGridBuildingSystem_UI.Instance == null) return;

            UpdateGhostPosition();
        }

        /// <summary>
        /// 更新BuildingGhost位置（跟随鼠标）
        /// </summary>
        private void UpdateGhostPosition()
        {
            // 🎯 Step 1: 获取鼠标在Viewport中的本地坐标
            Vector2 viewportLocalPoint;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                viewport,
                Input.mousePosition,
                uiCamera,
                out viewportLocalPoint))
            {
                return;
            }

            // 🎯 Step 2: 将Viewport坐标转换为Content坐标
            Vector2 contentLocalPoint = viewportLocalPoint - gridContainer.anchoredPosition;

            // 🎯 Step 3: 计算Grid格子坐标
            Vector2Int gridPos = GetGridPosition(contentLocalPoint);

            // 🎯 Step 4: BuildingGhost直接显示在Viewport鼠标位置
            // 对齐到Grid，但显示在Viewport坐标系
            Vector2 snappedViewportPos = SnapToViewportGrid(viewportLocalPoint, gridPos);
            rectTransform.anchoredPosition = snappedViewportPos;

            // 🎯 Step 5: 更新颜色
            UpdateColor(gridPos);

            // Debug
            if (Time.frameCount % 60 == 0)
            {
                Debug.Log($"[Ghost_Fixed] 🖱️ 鼠标在Viewport: {viewportLocalPoint}");
                Debug.Log($"[Ghost_Fixed] 📍 鼠标在Content: {contentLocalPoint}");
                Debug.Log($"[Ghost_Fixed] 🔢 Grid格子: {gridPos}");
                Debug.Log($"[Ghost_Fixed] 🎯 Ghost在Viewport: {snappedViewportPos}");
            }
        }

        /// <summary>
        /// Content本地坐标转Grid格子坐标
        /// </summary>
        private Vector2Int GetGridPosition(Vector2 contentLocalPoint)
        {
            float cellSize = YardGridBuildingSystem_UI.Instance.GetCellSize();
            Vector2 gridSize = gridContainer.sizeDelta;

            // Content坐标系：中心为(0,0)，左下角为(-1250, -1050)
            Vector2 gridOrigin = -gridSize / 2f;
            Vector2 offsetFromOrigin = contentLocalPoint - gridOrigin;

            int gridX = Mathf.FloorToInt(offsetFromOrigin.x / cellSize);
            int gridY = Mathf.FloorToInt(offsetFromOrigin.y / cellSize);

            // 限制在Grid范围内
            gridX = Mathf.Clamp(gridX, 0, YardGridBuildingSystem_UI.Instance.GetGridSize().x - 1);
            gridY = Mathf.Clamp(gridY, 0, YardGridBuildingSystem_UI.Instance.GetGridSize().y - 1);

            return new Vector2Int(gridX, gridY);
        }

        /// <summary>
        /// 将鼠标位置对齐到网格（在Viewport坐标系中）
        /// </summary>
        private Vector2 SnapToViewportGrid(Vector2 viewportLocalPoint, Vector2Int gridPos)
        {
            float cellSize = YardGridBuildingSystem_UI.Instance.GetCellSize();
            
            // 🎯 关键：保持BuildingGhost在鼠标附近（Viewport坐标系）
            // 但对齐到Grid格子
            
            // 简化：直接返回鼠标位置，只做格子对齐
            // 计算鼠标相对于格子左下角的偏移
            Vector2 contentLocalPoint = viewportLocalPoint - gridContainer.anchoredPosition;
            Vector2 gridSize = gridContainer.sizeDelta;
            Vector2 gridOrigin = -gridSize / 2f;
            Vector2 offsetFromOrigin = contentLocalPoint - gridOrigin;
            
            // 当前格子内的偏移
            float inCellOffsetX = offsetFromOrigin.x % cellSize;
            float inCellOffsetY = offsetFromOrigin.y % cellSize;
            
            // 对齐后的Viewport坐标
            return viewportLocalPoint - new Vector2(inCellOffsetX, inCellOffsetY);
        }

        /// <summary>
        /// 更新颜色
        /// </summary>
        private void UpdateColor(Vector2Int gridPos)
        {
            if (ghostImage == null) return;

            var building = YardGridBuildingSystem_UI.Instance?.GetSelectedBuildingType();
            YardBuildingDir dir = YardGridBuildingSystem_UI.Instance.GetCurrentDirection();

            if (building != null)
            {
                bool canBuild = YardGridBuildingSystem_UI.Instance.CanBuildAt(gridPos, building, dir);
                ghostImage.color = canBuild ? validColor : invalidColor;
            }
        }

        private void RefreshVisual()
        {
            var building = YardGridBuildingSystem_UI.Instance?.GetSelectedBuildingType();

            Debug.Log($"[Ghost_Fixed] 🔄 RefreshVisual: {(building != null ? building.DisplayName : "null")}");

            if (building != null)
            {
                isActive = true;
                gameObject.SetActive(true);

                // 加载图标
                if (ghostImage != null)
                {
                    if (building.icon != null)
                    {
                        ghostImage.sprite = building.icon;
                    }
                    else if (YardBuildingManager.Instance != null)
                    {
                        YardBuildingManager.Instance.LoadBuildingIcon(building, (sprite) =>
                        {
                            if (ghostImage != null && sprite != null)
                            {
                                ghostImage.sprite = sprite;
                            }
                        });
                    }
                }

                // 设置大小
                float cellSize = YardGridBuildingSystem_UI.Instance.GetCellSize();
                rectTransform.sizeDelta = new Vector2(
                    building.Width * cellSize,
                    building.Height * cellSize
                );

                Debug.Log($"[Ghost_Fixed] ✅ 显示预览: {building.DisplayName}, 大小: {rectTransform.sizeDelta}");
            }
            else
            {
                isActive = false;
                gameObject.SetActive(false);
                Debug.Log("[Ghost_Fixed] ⬜ 隐藏预览");
            }
        }
    }
}

