using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace YardSystem
{
    /// <summary>
    /// 院子建筑预览V2 - 预放置流程
    /// 流程：拖动 → 点击预放置 → 旋转/确认/取消 → 点击Ghost重新拖动
    /// </summary>
    [RequireComponent(typeof(Image))]
    [RequireComponent(typeof(Button))]  // 🎯 可点击
    public class YardBuildingGhost_V2 : MonoBehaviour
    {
        [Header("预览颜色")]
        [SerializeField] private Color validColor = new Color(0.5f, 1f, 0.5f, 0.7f);
        [SerializeField] private Color invalidColor = new Color(1f, 0.3f, 0.3f, 0.7f);
        [SerializeField] private Color prePlacedColor = new Color(0.3f, 0.8f, 1f, 0.8f);  // 预放置：蓝色

        private Image ghostImage;
        private Button ghostButton;
        private RectTransform rectTransform;
        private Canvas canvas;
        private Camera uiCamera;
        
        private bool isActive = false;
        private bool isPrePlaced = false;  // 🎯 是否预放置状态

        // 🎯 预放置时的Grid位置
        private Vector2Int prePlacedGridPos;

        private void Start()
        {
            rectTransform = GetComponent<RectTransform>();
            ghostImage = GetComponent<Image>();
            ghostButton = GetComponent<Button>();
            canvas = GetComponentInParent<Canvas>();
            uiCamera = canvas != null ? (canvas.worldCamera ?? Camera.main) : Camera.main;

            // 🎯 设置点击事件
            ghostButton.onClick.AddListener(OnGhostClick);

            // 初始隐藏
            gameObject.SetActive(false);

            // 订阅事件
            if (YardGridBuildingSystem_UI.Instance != null)
            {
                YardGridBuildingSystem_UI.Instance.OnSelectedChanged += OnSelectedChanged;
                Debug.Log("[GhostV2] ✅ 初始化完成");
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
            Debug.Log("[GhostV2] 🔔 OnSelectedChanged触发");
            RefreshVisual();
        }

        private void LateUpdate()
        {
            if (!isActive) return;

            // 🎯 Debug：每30帧检查状态
            if (Time.frameCount % 30 == 0)
            {
                Debug.Log($"[GhostV2] 🔄 LateUpdate: isPrePlaced={isPrePlaced}, isActive={isActive}");
            }

            // 🎯 如果已预放置，不跟随鼠标
            if (isPrePlaced)
            {
                // 预放置状态：显示蓝色高亮
                if (ghostImage != null)
                {
                    ghostImage.color = prePlacedColor;
                }

                if (Time.frameCount % 60 == 0)
                {
                    Debug.Log($"[GhostV2] 🔒 预放置状态，Ghost固定在Grid({prePlacedGridPos.x},{prePlacedGridPos.y})");
                }
                return;
            }

            // 🎯 跟随鼠标/手指
            FollowInput();

            // 🎯 实时更新颜色（Ghost占用的所有格子）
            UpdateColor();
        }

        /// <summary>
        /// 跟随输入（对齐到Grid格子中心）
        /// </summary>
        private void FollowInput()
        {
            RectTransform parent = transform.parent as RectTransform;
            if (parent == null) return;

            Vector3 inputPosition = GetInputPosition();

            // 🎯 Step 1: 转换为Content本地坐标
            Vector2 contentLocalPoint;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                YardGridBuildingSystem_UI.Instance.gridContainer,
                inputPosition,
                uiCamera,
                out contentLocalPoint))
            {
                return;
            }

            // 🎯 Step 2: 计算对应的Grid格子
            Vector2Int gridPos = GetGridPositionFromContentLocal(contentLocalPoint);

            // 🎯 Step 3: 将Grid格子中心转换为Viewport本地坐标
            Vector2 viewportPos = GetViewportPosFromGridCenter(gridPos);

            // 🎯 Step 4: 设置Ghost位置
            rectTransform.anchoredPosition = viewportPos;
        }

        /// <summary>
        /// 从Content本地坐标计算Grid位置
        /// </summary>
        private Vector2Int GetGridPositionFromContentLocal(Vector2 contentLocalPoint)
        {
            float cellSize = YardGridBuildingSystem_UI.Instance.GetCellSize();
            Vector2 gridSize = YardGridBuildingSystem_UI.Instance.gridContainer.sizeDelta;
            Vector2 gridOrigin = -gridSize / 2f;
            Vector2 offsetFromOrigin = contentLocalPoint - gridOrigin;

            int gridX = Mathf.FloorToInt(offsetFromOrigin.x / cellSize);
            int gridY = Mathf.FloorToInt(offsetFromOrigin.y / cellSize);

            gridX = Mathf.Clamp(gridX, 0, YardGridBuildingSystem_UI.Instance.GetGridSize().x - 1);
            gridY = Mathf.Clamp(gridY, 0, YardGridBuildingSystem_UI.Instance.GetGridSize().y - 1);

            return new Vector2Int(gridX, gridY);
        }

        /// <summary>
        /// 从Grid格子中心计算Viewport坐标
        /// </summary>
        private Vector2 GetViewportPosFromGridCenter(Vector2Int gridPos)
        {
            // Grid格子左下角在Content中的UI坐标
            float cellSize = YardGridBuildingSystem_UI.Instance.GetCellSize();
            Vector2 gridSize = YardGridBuildingSystem_UI.Instance.gridContainer.sizeDelta;
            Vector2 gridOrigin = -gridSize / 2f;
            Vector2 gridPosInPixels = new Vector2(gridPos.x * cellSize, gridPos.y * cellSize);
            Vector2 gridCellBottomLeftInContent = gridOrigin + gridPosInPixels;

            // 🎯 格子中心（加上半个格子）
            Vector2 gridCellCenterInContent = gridCellBottomLeftInContent + new Vector2(cellSize / 2f, cellSize / 2f);

            // Content的当前位置偏移
            Vector2 contentOffset = YardGridBuildingSystem_UI.Instance.gridContainer.anchoredPosition;

            // 转换为Viewport坐标
            Vector2 viewportPos = gridCellCenterInContent + contentOffset;

            return viewportPos;
        }

        /// <summary>
        /// 更新颜色（Ghost占用的所有格子是否可建造）
        /// </summary>
        private void UpdateColor()
        {
            if (ghostImage == null) return;

            Vector2Int gridPos = GetCurrentGridPosition();
            var building = YardGridBuildingSystem_UI.Instance?.GetSelectedBuildingType();
            YardBuildingDir dir = YardGridBuildingSystem_UI.Instance.GetCurrentDirection();

            if (building != null)
            {
                bool canBuild = YardGridBuildingSystem_UI.Instance.CanBuildAt(gridPos, building, dir);
                ghostImage.color = canBuild ? validColor : invalidColor;
            }
        }

        private float lastPrePlaceTime = 0f;  // 上次预放置的时间

        /// <summary>
        /// 点击Ghost
        /// </summary>
        private void OnGhostClick()
        {
            if (!isActive) return;

            // 🎯 防止双重触发：刚预放置后0.2秒内忽略Ghost点击
            if (Time.time - lastPrePlaceTime < 0.2f)
            {
                Debug.Log($"[GhostV2] ⏭️ 刚预放置（{Time.time - lastPrePlaceTime:F3}秒前），忽略Ghost点击");
                return;
            }

            if (isPrePlaced)
            {
                // 🎯 已预放置 → 点击Ghost重新拖动
                isPrePlaced = false;
                Debug.Log("[GhostV2] 🔓 取消预放置，重新拖动");
            }
            // 不处理未预放置时的点击（由Content的点击处理）
        }

        /// <summary>
        /// 尝试预放置（点击Content空白处）
        /// </summary>
        public void TryPrePlace()
        {
            if (isPrePlaced) return;  // 已经预放置了

            var building = YardGridBuildingSystem_UI.Instance?.GetSelectedBuildingType();
            if (building == null) return;

            Vector2Int gridPos = GetCurrentGridPosition();
            YardBuildingDir dir = YardGridBuildingSystem_UI.Instance.GetCurrentDirection();

            // 🎯 只有全绿才能预放置
            if (YardGridBuildingSystem_UI.Instance.CanBuildAt(gridPos, building, dir))
            {
                isPrePlaced = true;
                prePlacedGridPos = gridPos;
                lastPrePlaceTime = Time.time;  // 🎯 记录预放置时间，防止双重触发
                
                Debug.Log($"[GhostV2] ✅✅✅ 预放置成功！isPrePlaced={isPrePlaced}, Grid({gridPos.x},{gridPos.y}), Time={Time.time}");
                Debug.Log($"[GhostV2] 🔒 Ghost现在固定，不再跟随鼠标");
                Debug.Log($"[GhostV2] 💡 可以：旋转/确认/取消，或点击Ghost重新拖动");
            }
            else
            {
                Debug.Log("[GhostV2] ❌ 不能预放置：有红色格子，必须全绿才能预放置");
            }
        }

        /// <summary>
        /// 确认放置
        /// </summary>
        public void ConfirmPlacement()
        {
            if (!isPrePlaced)
            {
                Debug.LogWarning("[GhostV2] ⚠️ 未预放置，无法确认");
                return;
            }

            var building = YardGridBuildingSystem_UI.Instance?.GetSelectedBuildingType();
            YardBuildingDir dir = YardGridBuildingSystem_UI.Instance.GetCurrentDirection();

            if (building != null && YardGridBuildingSystem_UI.Instance.CanBuildAt(prePlacedGridPos, building, dir))
            {
                YardGridBuildingSystem_UI.Instance.PlaceBuilding(prePlacedGridPos, building, dir);
                isPrePlaced = false;
                Debug.Log("[GhostV2] ✅ 确认放置成功！");
            }
            else
            {
                Debug.LogWarning("[GhostV2] ❌ 位置已被占用，无法确认");
            }
        }

        /// <summary>
        /// 取消预放置
        /// </summary>
        public void CancelPrePlacement()
        {
            if (isPrePlaced)
            {
                isPrePlaced = false;
                Debug.Log("[GhostV2] ❌ 取消预放置");
            }
        }

        /// <summary>
        /// 旋转建筑（预放置状态下，保持预放置）
        /// </summary>
        public void RotatePrePlaced()
        {
            if (!isPrePlaced) return;

            // 🎯 旋转方向
            YardGridBuildingSystem_UI.Instance?.RotateBuilding();

            // 🎯 检查旋转后是否仍可建造
            var building = YardGridBuildingSystem_UI.Instance?.GetSelectedBuildingType();
            YardBuildingDir newDir = YardGridBuildingSystem_UI.Instance.GetCurrentDirection();

            if (building != null && !YardGridBuildingSystem_UI.Instance.CanBuildAt(prePlacedGridPos, building, newDir))
            {
                // 🎯 旋转后不可建造，保持预放置但变红色提示
                Debug.Log("[GhostV2] ⚠️ 旋转后位置不可用（有冲突），保持预放置但显示红色");
                if (ghostImage != null)
                {
                    ghostImage.color = new Color(1f, 0.3f, 0.3f, 0.8f);  // 红色警告
                }
            }
            else
            {
                // 🎯 旋转成功，保持预放置，继续蓝色
                Debug.Log($"[GhostV2] ✅ 旋转成功！方向: {newDir}，保持预放置状态");
                if (ghostImage != null)
                {
                    ghostImage.color = prePlacedColor;  // 蓝色
                }
            }

            // 🎯 刷新Ghost的视觉旋转
            RefreshGhostRotation();
        }

        /// <summary>
        /// 刷新Ghost的旋转（预放置状态下）
        /// </summary>
        private void RefreshGhostRotation()
        {
            var building = YardGridBuildingSystem_UI.Instance?.GetSelectedBuildingType();
            YardBuildingDir dir = YardGridBuildingSystem_UI.Instance.GetCurrentDirection();

            if (building != null)
            {
                // 🎯 更新Ghost的旋转
                rectTransform.localRotation = Quaternion.Euler(0, 0, -building.GetRotationAngle(dir));

                // 🎯 更新Ghost的大小（旋转可能改变Width/Height）
                float cellSize = YardGridBuildingSystem_UI.Instance.GetCellSize();
                rectTransform.sizeDelta = new Vector2(
                    building.Width * cellSize,
                    building.Height * cellSize
                );

                Debug.Log($"[GhostV2] 🔄 Ghost视觉更新: 旋转={dir}, 大小={rectTransform.sizeDelta}");
            }
        }

        /// <summary>
        /// 获取当前Grid位置
        /// </summary>
        private Vector2Int GetCurrentGridPosition()
        {
            Vector3 inputPosition = GetInputPosition();
            Vector2 gridLocalPoint;

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                YardGridBuildingSystem_UI.Instance.gridContainer,
                inputPosition,
                uiCamera,
                out gridLocalPoint))
            {
                float cellSize = YardGridBuildingSystem_UI.Instance.GetCellSize();
                Vector2 gridSize = YardGridBuildingSystem_UI.Instance.gridContainer.sizeDelta;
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

        /// <summary>
        /// 获取输入位置
        /// </summary>
        private Vector3 GetInputPosition()
        {
            if (Input.touchCount > 0)
            {
                return Input.GetTouch(0).position;
            }
            return Input.mousePosition;
        }

        private void RefreshVisual()
        {
            var building = YardGridBuildingSystem_UI.Instance?.GetSelectedBuildingType();

            Debug.Log($"[GhostV2] 🔄 RefreshVisual: building={(building != null ? building.DisplayName : "null")}, 当前isPrePlaced={isPrePlaced}");

            if (building != null)
            {
                isActive = true;
                
                // 🎯 只有在选择新建筑时才重置预放置（旋转时不重置）
                bool wasPrePlaced = isPrePlaced;
                if (!wasPrePlaced)
                {
                    isPrePlaced = false;
                }
                
                gameObject.SetActive(true);

                Debug.Log($"[GhostV2] ℹ️ RefreshVisual: wasPrePlaced={wasPrePlaced}, 新isPrePlaced={isPrePlaced}");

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

                Debug.Log($"[GhostV2] ✅ 显示预览: {building.DisplayName}, 大小: {rectTransform.sizeDelta}");
            }
            else
            {
                isActive = false;
                isPrePlaced = false;
                gameObject.SetActive(false);
                Debug.Log("[GhostV2] ⬜ 隐藏预览");
            }
        }

        /// <summary>
        /// 是否处于预放置状态
        /// </summary>
        public bool IsPrePlaced()
        {
            return isPrePlaced;
        }

        /// <summary>
        /// 获取预放置的Grid位置（供GridHighlighter使用）
        /// </summary>
        public Vector2Int GetPrePlacedGridPos()
        {
            return prePlacedGridPos;
        }
    }
}

