using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace YardSystem
{
    /// <summary>
    /// 院子建筑预览（UI版本）
    /// 跟随指针并显示建筑半透明预览
    /// </summary>
    public class YardBuildingGhost_UI : MonoBehaviour
    {
        [Header("UI设置")]
        [SerializeField] private RectTransform gridContainer;  // 网格容器引用
        [SerializeField] private Image ghostImage;             // 预览图片

        [Header("预览颜色")]
        [SerializeField] private Color validColor = new Color(1f, 1f, 1f, 0.6f);
        [SerializeField] private Color invalidColor = new Color(1f, 0.3f, 0.3f, 0.6f);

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
            if (!isActive)
            {
                return;
            }
            
            if (YardGridBuildingSystem_UI.Instance == null)
            {
                Debug.LogWarning("[YardBuildingGhost_UI] YardGridBuildingSystem_UI.Instance为null");
                return;
            }

            if (gridContainer == null)
            {
                Debug.LogError("[YardBuildingGhost_UI] gridContainer为null！");
                return;
            }

            // 获取指针位置
            Vector2 localPoint;
            bool success = RectTransformUtility.ScreenPointToLocalPointInRectangle(
                gridContainer,
                Input.mousePosition,
                uiCamera,
                out localPoint);

            if (success)
            {
                // 🎯 Debug：显示原始鼠标坐标
                if (Time.frameCount % 30 == 0)  // 每30帧打印一次
                {
                    Debug.Log($"[YardBuildingGhost_UI] 🖱️ 鼠标Screen: {Input.mousePosition}, Local: {localPoint}");
                }

                // 对齐到网格
                Vector2 snappedPosition = SnapToGrid(localPoint);
                
                // 🎯 Debug：显示对齐后坐标
                if (Time.frameCount % 30 == 0)
                {
                    Debug.Log($"[YardBuildingGhost_UI] 📍 对齐后位置: {snappedPosition}, 当前位置: {rectTransform.anchoredPosition}");
                }
                
                // 🎯 直接跟随，不用Lerp（像原Grid System一样丝滑）
                rectTransform.anchoredPosition = snappedPosition;

                // 更新颜色（可否建造）
                UpdateColor();
            }
            else
            {
                Debug.LogWarning("[YardBuildingGhost_UI] ❌ RectTransformUtility转换失败");
            }
        }

        private void RefreshVisual()
        {
            var building = YardGridBuildingSystem_UI.Instance?.GetSelectedBuildingType();

            Debug.Log($"[YardBuildingGhost_UI] 🔄 RefreshVisual: building={(building != null ? building.DisplayName : "null")}");

            if (building != null)
            {
                // 显示预览
                isActive = true;
                gameObject.SetActive(true);

                // 🎯 确保BuildingGhost在Content下正确层级
                if (transform.parent != gridContainer)
                {
                    Debug.LogWarning($"[YardBuildingGhost_UI] ⚠️ BuildingGhost不在GridContainer下！当前父对象: {transform.parent?.name}");
                }

                // 设置图标
                if (ghostImage != null)
                {
                    if (building.icon != null)
                    {
                        ghostImage.sprite = building.icon;
                        Debug.Log($"[YardBuildingGhost_UI] ✅ 使用缓存图标");
                    }
                    else if (YardBuildingManager.Instance != null)
                    {
                        YardBuildingManager.Instance.LoadBuildingIcon(building, (sprite) =>
                        {
                            if (ghostImage != null && sprite != null)
                            {
                                ghostImage.sprite = sprite;
                                Debug.Log($"[YardBuildingGhost_UI] ✅ 异步加载图标成功");
                            }
                        });
                    }
                }
                else
                {
                    Debug.LogError("[YardBuildingGhost_UI] ❌ ghostImage为null！");
                }

                // 设置大小
                float cellSize = YardGridBuildingSystem_UI.Instance.GetCellSize();
                Vector2 newSize = new Vector2(
                    building.Width * cellSize,
                    building.Height * cellSize
                );
                rectTransform.sizeDelta = newSize;

                Debug.Log($"[YardBuildingGhost_UI] 📐 显示预览: {building.DisplayName}, 大小: {newSize}, CellSize: {cellSize}");
                Debug.Log($"[YardBuildingGhost_UI] 📍 RectTransform Info: Pivot={rectTransform.pivot}, Anchor={rectTransform.anchorMin}-{rectTransform.anchorMax}");
            }
            else
            {
                // 隐藏预览
                isActive = false;
                gameObject.SetActive(false);
                Debug.Log("[YardBuildingGhost_UI] ⬜ 隐藏预览");
            }
        }

        private Vector2 SnapToGrid(Vector2 localPoint)
        {
            if (YardGridBuildingSystem_UI.Instance == null) return Vector2.zero;

            float cellSize = YardGridBuildingSystem_UI.Instance.GetCellSize();
            Vector2 gridSize = gridContainer.sizeDelta;

            // 🎯 UI坐标系：Content中心为(0,0)
            // Content左下角 = (-gridSize.x/2, -gridSize.y/2) = (-1250, -1050)
            // Content右上角 = (gridSize.x/2, gridSize.y/2) = (1250, 1050)

            // 🎯 Grid坐标系：左下角为(0,0)，右上角为(25,21)
            // 需要转换：UI坐标 → Grid坐标 → 对齐 → UI坐标

            // Step 1: UI坐标转Grid坐标（左下角为原点）
            Vector2 gridOrigin = -gridSize / 2f;  // (-1250, -1050)
            Vector2 offsetFromOrigin = localPoint - gridOrigin;

            // Step 2: 计算Grid格子坐标
            int gridX = Mathf.FloorToInt(offsetFromOrigin.x / cellSize);
            int gridY = Mathf.FloorToInt(offsetFromOrigin.y / cellSize);

            // Step 3: 限制在Grid范围内
            gridX = Mathf.Clamp(gridX, 0, YardGridBuildingSystem_UI.Instance.GetGridSize().x - 1);
            gridY = Mathf.Clamp(gridY, 0, YardGridBuildingSystem_UI.Instance.GetGridSize().y - 1);

            // Step 4: Grid坐标转回UI坐标
            Vector2 snappedGridPos = new Vector2(gridX * cellSize, gridY * cellSize);
            Vector2 finalUIPos = gridOrigin + snappedGridPos;

            // 🎯 Debug：每60帧打印一次
            if (Time.frameCount % 60 == 0)
            {
                Debug.Log($"[YardBuildingGhost_UI] 📏 GridSize: {gridSize}, CellSize: {cellSize}");
                Debug.Log($"[YardBuildingGhost_UI] 🖱️ MouseLocal: {localPoint}");
                Debug.Log($"[YardBuildingGhost_UI] 📍 GridOrigin: {gridOrigin}, OffsetFromOrigin: {offsetFromOrigin}");
                Debug.Log($"[YardBuildingGhost_UI] 🔢 Grid格子: ({gridX}, {gridY})");
                Debug.Log($"[YardBuildingGhost_UI] 🎯 SnappedGrid: {snappedGridPos}, FinalUI: {finalUIPos}");
            }

            return finalUIPos;
        }

        private void UpdateColor()
        {
            if (ghostImage == null || YardGridBuildingSystem_UI.Instance == null) return;

            // 检查当前位置是否可以建造
            Vector2 localPoint;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                gridContainer,
                Input.mousePosition,
                uiCamera,
                out localPoint))
            {
                // 🎯 使用修正后的坐标转换
                Vector2 gridSize = gridContainer.sizeDelta;
                Vector2 gridOrigin = -gridSize / 2f;
                Vector2 offsetFromOrigin = localPoint - gridOrigin;
                
                int x = Mathf.FloorToInt(offsetFromOrigin.x / YardGridBuildingSystem_UI.Instance.GetCellSize());
                int y = Mathf.FloorToInt(offsetFromOrigin.y / YardGridBuildingSystem_UI.Instance.GetCellSize());
                
                Vector2Int origin = new Vector2Int(x, y);

                var building = YardGridBuildingSystem_UI.Instance.GetSelectedBuildingType();
                var dir = YardGridBuildingSystem_UI.Instance.GetCurrentDirection();

                bool canBuild = building != null && YardGridBuildingSystem_UI.Instance.CanBuildAt(origin, building, dir);
                
                ghostImage.color = canBuild ? validColor : invalidColor;
                
                // 🎯 Debug：每120帧打印一次
                if (Time.frameCount % 120 == 0)
                {
                    Debug.Log($"[YardBuildingGhost_UI] 🎨 Color Update: canBuild={canBuild}, color={ghostImage.color}");
                }
            }
        }
    }
}

