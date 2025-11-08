using UnityEngine;
using UnityEngine.UI;

namespace YardSystem
{
    /// <summary>
    /// 院子建筑预览（超简单版本）
    /// BuildingGhost直接跟随鼠标，显示在Viewport中
    /// </summary>
    public class YardBuildingGhost_Simple : MonoBehaviour
    {
        [Header("UI设置")]
        [SerializeField] private Image ghostImage;

        [Header("预览颜色")]
        [SerializeField] private Color validColor = new Color(0.5f, 1f, 0.5f, 0.7f);
        [SerializeField] private Color invalidColor = new Color(1f, 0.3f, 0.3f, 0.7f);

        private RectTransform rectTransform;
        private Canvas canvas;
        private Camera uiCamera;
        private bool isActive = false;
        private bool isPrePlaced = false;  // 🎯 是否处于预放置状态

        private void Start()
        {
            rectTransform = GetComponent<RectTransform>();
            canvas = GetComponentInParent<Canvas>();
            uiCamera = canvas != null ? (canvas.worldCamera ?? Camera.main) : Camera.main;

            if (ghostImage == null)
            {
                ghostImage = GetComponent<Image>();
            }

            // 🎯 Debug：检查Viewport和自己的设置
            RectTransform parent = transform.parent as RectTransform;
            if (parent != null)
            {
                Debug.Log($"[GhostSimple] 🔍 父对象: {parent.name}");
                Debug.Log($"[GhostSimple] 🔍 父对象大小: {parent.rect.size}");
                Debug.Log($"[GhostSimple] 🔍 父对象Pivot: {parent.pivot}");
                Debug.Log($"[GhostSimple] 🔍 BuildingGhost Anchor: {rectTransform.anchorMin}-{rectTransform.anchorMax}");
                Debug.Log($"[GhostSimple] 🔍 BuildingGhost Pivot: {rectTransform.pivot}");
            }

            // 初始隐藏
            gameObject.SetActive(false);

            // 订阅事件
            if (YardGridBuildingSystem_UI.Instance != null)
            {
                YardGridBuildingSystem_UI.Instance.OnSelectedChanged += OnSelectedChanged;
                Debug.Log("[GhostSimple] ✅ 初始化完成");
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
            if (!isActive) return;

            RectTransform parent = transform.parent as RectTransform;
            if (parent == null) return;

            // 🎯 获取输入位置（同时支持Touch和Mouse）
            Vector3 inputPosition = GetInputPosition();

            // 🎯 每30帧打印一次
            if (Time.frameCount % 30 == 0)
            {
                Debug.Log($"[GhostSimple] 📱 输入位置: {inputPosition} (Touch:{Input.touchCount}, Frame={Time.frameCount})");
            }

            // 🎯 坐标转换
            Vector2 localPoint;
            bool success = RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parent,
                inputPosition,
                uiCamera,
                out localPoint);

            if (!success) return;

            // 🎯 限制在Viewport范围内
            Vector2 parentSize = parent.rect.size;
            Vector2 clampedPoint = new Vector2(
                Mathf.Clamp(localPoint.x, -parentSize.x / 2f, parentSize.x / 2f),
                Mathf.Clamp(localPoint.y, -parentSize.y / 2f, parentSize.y / 2f)
            );

            // 🎯 直接设置
            rectTransform.anchoredPosition = clampedPoint;

            // 🎯 每30帧打印位置
            if (Time.frameCount % 30 == 0)
            {
                Debug.Log($"[GhostSimple] 🎯 Ghost位置: {clampedPoint}");
            }

            // 更新颜色
            UpdateColor();
        }

        /// <summary>
        /// 获取输入位置（同时支持Touch和Mouse）
        /// </summary>
        private Vector3 GetInputPosition()
        {
            // 🎯 移动端：优先使用Touch
            if (Input.touchCount > 0)
            {
                return Input.GetTouch(0).position;
            }

            // 🎯 PC/Editor：使用Mouse
            return Input.mousePosition;
        }

        private void UpdateColor()
        {
            if (ghostImage == null) return;

            // 🎯 使用Touch/Mouse输入
            Vector3 inputPosition = GetInputPosition();

            // 🎯 计算输入对应的Grid格子（用于检查是否可建造）
            Vector2 gridLocalPoint;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                YardGridBuildingSystem_UI.Instance.gridContainer,
                inputPosition,
                uiCamera,
                out gridLocalPoint))
            {
                // 转换为Grid坐标
                float cellSize = YardGridBuildingSystem_UI.Instance.GetCellSize();
                Vector2 gridSize = YardGridBuildingSystem_UI.Instance.gridContainer.sizeDelta;
                Vector2 gridOrigin = -gridSize / 2f;
                Vector2 offsetFromOrigin = gridLocalPoint - gridOrigin;

                int gridX = Mathf.FloorToInt(offsetFromOrigin.x / cellSize);
                int gridY = Mathf.FloorToInt(offsetFromOrigin.y / cellSize);

                gridX = Mathf.Clamp(gridX, 0, YardGridBuildingSystem_UI.Instance.GetGridSize().x - 1);
                gridY = Mathf.Clamp(gridY, 0, YardGridBuildingSystem_UI.Instance.GetGridSize().y - 1);

                Vector2Int gridPos = new Vector2Int(gridX, gridY);
                var building = YardGridBuildingSystem_UI.Instance.GetSelectedBuildingType();
                YardBuildingDir dir = YardGridBuildingSystem_UI.Instance.GetCurrentDirection();

                bool canBuild = building != null && YardGridBuildingSystem_UI.Instance.CanBuildAt(gridPos, building, dir);
                ghostImage.color = canBuild ? validColor : invalidColor;

                if (Time.frameCount % 120 == 0)
                {
                    Debug.Log($"[GhostSimple] 🎨 Grid格子: ({gridX},{gridY}), 可建造: {canBuild}");
                }
            }
        }

        private void RefreshVisual()
        {
            var building = YardGridBuildingSystem_UI.Instance?.GetSelectedBuildingType();

            Debug.Log($"[GhostSimple] 🔄 RefreshVisual: {(building != null ? building.DisplayName : "null")}");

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

                Debug.Log($"[GhostSimple] ✅ 显示预览: {building.DisplayName}, 大小: {rectTransform.sizeDelta}");
            }
            else
            {
                isActive = false;
                gameObject.SetActive(false);
                Debug.Log("[GhostSimple] ⬜ 隐藏预览");
            }
        }
    }
}

