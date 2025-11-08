using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace YardSystem
{
    /// <summary>
    /// 院子网格建造系统（UI版本）
    /// 专为移动端小屏幕和ScrollView优化
    /// </summary>
    public class YardGridBuildingSystem_UI : MonoBehaviour
    {
        public static YardGridBuildingSystem_UI Instance { get; private set; }

        public event EventHandler OnSelectedChanged;
        public event EventHandler OnObjectPlaced;
        public event EventHandler OnObjectDemolished;

        [Header("网格设置")]
        [SerializeField] private int gridWidth = 30;      // 更大的网格（因为有ScrollView）
        [SerializeField] private int gridHeight = 25;
        [SerializeField] private float cellSize = 100f;   // UI单位（像素）
        [SerializeField] private Vector2 gridOrigin = Vector2.zero;

        [Header("UI容器")]
        [SerializeField] public RectTransform gridContainer;     // 网格容器（放在ScrollView的Content中）
        [SerializeField] private RectTransform buildingParent;    // 建筑父对象（放置的建筑都在这里）

        [Header("通用Prefab")]
        [SerializeField] private GameObject universalBuildingPrefab;  // 🎯 通用建筑Prefab（只需1个！）

        [Header("调试")]
        [SerializeField] private bool showGridDebug = false;
        [SerializeField] private GameObject gridCellPrefab;       // 网格格子Prefab（调试用）

        private YardGrid<GridObject> grid;
        private YardBuildingConfig selectedBuilding;
        private YardBuildingDir currentDirection = YardBuildingDir.Down;
        private bool isBuildModeActive = false;

        // UI相关
        private Canvas canvas;
        private Camera uiCamera;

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

            InitializeUI();
            InitializeGrid();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void InitializeUI()
        {
            // 获取Canvas和Camera
            canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                uiCamera = canvas.worldCamera ?? Camera.main;
            }

            // 🎯 用户手动设置GridContainer大小，代码不再自动设置
            // gridContainer.sizeDelta = new Vector2(gridWidth * cellSize, gridHeight * cellSize);
            
            Debug.Log($"[YardGridBuildingSystem_UI] UI初始化完成");
        }

        private void InitializeGrid()
        {
            grid = new YardGrid<GridObject>(
                gridWidth,
                gridHeight,
                cellSize,
                new Vector3(gridOrigin.x, gridOrigin.y, 0),
                (YardGrid<GridObject> g, int x, int y) => new GridObject(g, x, y)
            );

            Debug.Log($"[YardGridBuildingSystem_UI] UI网格初始化完成: {gridWidth}x{gridHeight}, 格子大小: {cellSize}px");

            // 可选：生成调试网格线
            if (showGridDebug && gridCellPrefab != null && gridContainer != null)
            {
                GenerateDebugGrid();
            }
        }

        private void Update()
        {
            if (!isBuildModeActive)
            {
                return;
            }

            // 🎯 检测点击（同时支持Touch和Mouse）
            bool isClick = false;
            string inputType = "";

            // Touch输入（移动端/Simulator）
            if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
            {
                isClick = true;
                inputType = "Touch";
                Debug.Log($"[YardGridBuildingSystem_UI] 👆 检测到Touch点击！Touch:{Input.touchCount}, Position:{Input.GetTouch(0).position}");
            }
            // Mouse输入（PC/Editor）
            else if (Input.GetMouseButtonDown(0))
            {
                isClick = true;
                inputType = "Mouse";
                Debug.Log($"[YardGridBuildingSystem_UI] 🖱️ 检测到Mouse点击！Position:{Input.mousePosition}");
            }

            if (isClick)
            {
                // 检查是否点击在UI按钮上
                bool isOverUI = IsPointerOverUIElement();
                Debug.Log($"[YardGridBuildingSystem_UI] 🔍 点击类型:{inputType}, 是否在UI上:{isOverUI}");

                if (!isOverUI)
                {
                    // 🎯 调用预放置（不是直接放置）
                    TryPrePlaceBuilding();
                }
                else
                {
                    Debug.Log("[YardGridBuildingSystem_UI] ⏭️ 点击在UI按钮上，跳过预放置");
                }
            }

            // PC快捷键（拆除和旋转）
            if (Input.GetMouseButtonDown(1))
            {
                TryDemolishBuildingAtPointer();
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                RotateBuilding();
            }
        }

        /// <summary>
        /// 尝试预放置建筑（新流程）
        /// </summary>
        private void TryPrePlaceBuilding()
        {
            Debug.Log("[YardGridBuildingSystem_UI] 🖱️ 检测到点击，尝试预放置");

            // 🎯 通知BuildingGhost进行预放置
            var ghost = FindObjectOfType<YardBuildingGhost_V2>();
            if (ghost != null)
            {
                ghost.TryPrePlace();
            }
            else
            {
                Debug.LogError("[YardGridBuildingSystem_UI] ❌ 未找到YardBuildingGhost_V2！");
            }
        }

        /// <summary>
        /// 获取输入位置（同时支持Touch和Mouse）
        /// </summary>
        private Vector3 GetInputPosition()
        {
            if (Input.touchCount > 0)
            {
                return Input.GetTouch(0).position;
            }
            return Input.mousePosition;
        }

        /// <summary>
        /// 网格对象类
        /// </summary>
        public class GridObject
        {
            private YardGrid<GridObject> grid;
            private int x;
            private int y;
            public YardPlacedObject_UI placedObject;

            public GridObject(YardGrid<GridObject> grid, int x, int y)
            {
                this.grid = grid;
                this.x = x;
                this.y = y;
                placedObject = null;
            }

            public void SetPlacedObject(YardPlacedObject_UI placedObject)
            {
                this.placedObject = placedObject;
                grid.TriggerGridObjectChanged(x, y);
            }

            public void ClearPlacedObject()
            {
                placedObject = null;
                grid.TriggerGridObjectChanged(x, y);
            }

            public YardPlacedObject_UI GetPlacedObject()
            {
                return placedObject;
            }

            public bool CanBuild()
            {
                return placedObject == null;
            }

            public override string ToString()
            {
                return x + ", " + y + "\n" + (placedObject != null ? placedObject.ToString() : "Empty");
            }
        }

        /// <summary>
        /// 尝试在指针位置放置建筑
        /// </summary>
        public void TryPlaceBuildingAtPointer()
        {
            if (selectedBuilding == null)
            {
                Debug.LogWarning("[YardGridBuildingSystem_UI] 未选择建筑类型");
                return;
            }

            Vector2 localPoint;
            if (GetPointerLocalPosition(out localPoint))
            {
                Vector2Int gridPos = GetGridPosition(localPoint);

                if (CanBuildAt(gridPos, selectedBuilding, currentDirection))
                {
                    PlaceBuilding(gridPos, selectedBuilding, currentDirection);
                }
                else
                {
                    Debug.Log("[YardGridBuildingSystem_UI] 此位置无法建造");
                }
            }
        }

        /// <summary>
        /// 尝试在指针位置拆除建筑
        /// </summary>
        public void TryDemolishBuildingAtPointer()
        {
            Vector2 localPoint;
            if (GetPointerLocalPosition(out localPoint))
            {
                Vector2Int gridPos = GetGridPosition(localPoint);
                GridObject gridObject = grid.GetGridObject(gridPos.x, gridPos.y);

                if (gridObject != null && gridObject.placedObject != null)
                {
                    DemolishBuilding(gridObject.placedObject);
                }
            }
        }

        /// <summary>
        /// 检查指定位置是否可以建造
        /// </summary>
        public bool CanBuildAt(Vector2Int origin, YardBuildingConfig building, YardBuildingDir dir)
        {
            List<Vector2Int> gridPositionList = building.GetGridPositionList(origin, dir);

            foreach (Vector2Int gridPosition in gridPositionList)
            {
                GridObject gridObject = grid.GetGridObject(gridPosition.x, gridPosition.y);
                if (gridObject == null || !gridObject.CanBuild())
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 放置建筑（UI版本，CSV驱动，使用通用Prefab）
        /// </summary>
        public YardPlacedObject_UI PlaceBuilding(Vector2Int origin, YardBuildingConfig building, YardBuildingDir dir)
        {
            // 🎯 使用通用Prefab（只需1个Prefab，动态设置）
            if (universalBuildingPrefab == null)
            {
                Debug.LogError($"[YardGridBuildingSystem_UI] 通用建筑Prefab未设置！");
                return null;
            }

            // 计算UI位置
            Vector2 anchoredPosition = GetAnchoredPosition(origin);

            // 🎯 实例化通用Prefab
            GameObject buildingObj = Instantiate(universalBuildingPrefab, buildingParent);
            buildingObj.name = $"{building.DisplayName}_{origin.x}_{origin.y}";  // 便于调试

            RectTransform rectTransform = buildingObj.GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                // 🎯 设置Pivot为(0, 0) - 左下角锚点，和Grid坐标系一致
                rectTransform.pivot = new Vector2(0, 0);
                
                // 🎯 设置位置（Grid格子左下角）
                rectTransform.anchoredPosition = anchoredPosition;
                
                // 🎯 设置旋转
                rectTransform.localRotation = Quaternion.Euler(0, 0, -building.GetRotationAngle(dir));
                
                // 🎯 动态设置大小（根据CSV的Width和Height）
                rectTransform.sizeDelta = new Vector2(building.Width * cellSize, building.Height * cellSize);
                
                Debug.Log($"[YardGridBuildingSystem_UI] 🏗️ 建筑设置: 位置={anchoredPosition}, 大小={rectTransform.sizeDelta}, Pivot={rectTransform.pivot}");
            }

            YardPlacedObject_UI placedObject = buildingObj.GetComponent<YardPlacedObject_UI>();
            if (placedObject == null)
            {
                placedObject = buildingObj.AddComponent<YardPlacedObject_UI>();
            }

            // 🎯 Setup会动态加载图标并设置到Image
            placedObject.Setup(building, origin, dir);

            // 更新网格数据
            List<Vector2Int> gridPositionList = building.GetGridPositionList(origin, dir);
            foreach (Vector2Int gridPosition in gridPositionList)
            {
                grid.GetGridObject(gridPosition.x, gridPosition.y).SetPlacedObject(placedObject);
            }

            OnObjectPlaced?.Invoke(this, EventArgs.Empty);

            Debug.Log($"[YardGridBuildingSystem_UI] ✅ 建筑放置成功: {building.DisplayName} ({building.Width}×{building.Height}) at {origin}");

            return placedObject;
        }

        /// <summary>
        /// 拆除建筑
        /// </summary>
        public void DemolishBuilding(YardPlacedObject_UI placedObject)
        {
            if (placedObject == null) return;

            List<Vector2Int> gridPositionList = placedObject.GetGridPositionList();
            foreach (Vector2Int gridPosition in gridPositionList)
            {
                GridObject gridObject = grid.GetGridObject(gridPosition.x, gridPosition.y);
                if (gridObject != null)
                {
                    gridObject.ClearPlacedObject();
                }
            }

            placedObject.DestroySelf();

            OnObjectDemolished?.Invoke(this, EventArgs.Empty);

            Debug.Log($"[YardGridBuildingSystem_UI] 建筑拆除成功");
        }

        /// <summary>
        /// 选择建筑类型
        /// </summary>
        public void SelectBuildingType(YardBuildingConfig building)
        {
            selectedBuilding = building;
            currentDirection = YardBuildingDir.Down;  // 🎯 重置为默认方向（正）
            isBuildModeActive = true;
            OnSelectedChanged?.Invoke(this, EventArgs.Empty);

            Debug.Log($"[YardGridBuildingSystem_UI] 选择建筑: {building?.DisplayName}，方向重置为Down");
        }

        /// <summary>
        /// 取消选择
        /// </summary>
        public void DeselectBuildingType()
        {
            selectedBuilding = null;
            currentDirection = YardBuildingDir.Down;  // 🎯 重置方向
            isBuildModeActive = false;
            OnSelectedChanged?.Invoke(this, EventArgs.Empty);
            
            Debug.Log("[YardGridBuildingSystem_UI] 取消选择，方向重置为Down");
        }

        /// <summary>
        /// 旋转建筑（只改变方向，不触发OnSelectedChanged）
        /// </summary>
        public void RotateBuilding()
        {
            if (selectedBuilding == null) return;

            currentDirection = YardBuildingDirHelper.GetNextDir(currentDirection);
            
            // 🎯 不触发OnSelectedChanged（避免重置Ghost的isPrePlaced状态）
            // OnSelectedChanged?.Invoke(this, EventArgs.Empty);

            Debug.Log($"[YardGridBuildingSystem_UI] 建筑旋转: {currentDirection}");
        }

        /// <summary>
        /// 获取指针的本地坐标（相对于gridContainer）
        /// </summary>
        private bool GetPointerLocalPosition(out Vector2 localPoint)
        {
            localPoint = Vector2.zero;

            if (gridContainer == null) return false;

            // 🎯 同时支持Touch和Mouse
            Vector2 screenPoint = GetInputPosition();

            // 将屏幕坐标转换为gridContainer的本地坐标
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(
                gridContainer,
                screenPoint,
                uiCamera,
                out localPoint
            );
        }

        /// <summary>
        /// 本地坐标转网格坐标
        /// </summary>
        private Vector2Int GetGridPosition(Vector2 localPoint)
        {
            // 🎯 UI坐标系：Content中心为(0,0)
            // Content左下角 = (-1250, -1050)
            
            Vector2 gridSize = gridContainer.sizeDelta;
            Vector2 gridOrigin = -gridSize / 2f;  // (-1250, -1050)
            
            // UI坐标转Grid坐标（左下角为原点）
            Vector2 offsetFromOrigin = localPoint - gridOrigin;

            int x = Mathf.FloorToInt(offsetFromOrigin.x / cellSize);
            int y = Mathf.FloorToInt(offsetFromOrigin.y / cellSize);

            Debug.Log($"[YardGridBuildingSystem_UI] 🔢 GetGridPosition: localPoint={localPoint}, gridOrigin={gridOrigin}, offset={offsetFromOrigin}, grid=({x},{y})");

            return new Vector2Int(x, y);
        }

        /// <summary>
        /// 网格坐标转UI锚点坐标
        /// </summary>
        private Vector2 GetAnchoredPosition(Vector2Int gridPos)
        {
            // Grid坐标(x, y)转为UI坐标
            Vector2 gridSize = gridContainer.sizeDelta;
            Vector2 gridOrigin = -gridSize / 2f;  // (-1250, -1050)
            
            // Grid格子的左下角在UI坐标系中的位置
            Vector2 gridPosInPixels = new Vector2(gridPos.x * cellSize, gridPos.y * cellSize);
            Vector2 finalUIPos = gridOrigin + gridPosInPixels;

            Debug.Log($"[YardGridBuildingSystem_UI] 📍 GetAnchoredPosition: grid=({gridPos.x},{gridPos.y}), gridOrigin={gridOrigin}, gridPosInPixels={gridPosInPixels}, finalUI={finalUIPos}");

            return finalUIPos;
        }

        /// <summary>
        /// 检查指针是否在UI按钮上（避免误触按钮）
        /// </summary>
        private bool IsPointerOverUIElement()
        {
            PointerEventData eventData = new PointerEventData(EventSystem.current);
            
            // 🎯 使用Touch或Mouse位置
            if (Input.touchCount > 0)
            {
                eventData.position = Input.GetTouch(0).position;
            }
            else
            {
                eventData.position = Input.mousePosition;
            }
            
            List<RaycastResult> results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(eventData, results);
            
            // 🎯 只检查是否点击在Button上（不包括Image、Content等）
            foreach (var result in results)
            {
                // 检查是否是按钮（旋转、取消、确认等）
                UnityEngine.UI.Button btn = result.gameObject.GetComponent<UnityEngine.UI.Button>();
                if (btn != null)
                {
                    // 🎯 但BuildingGhost的Button不算（可以点击Ghost）
                    if (result.gameObject.name != "BuildingGhost")
                    {
                        Debug.Log($"[YardGridBuildingSystem_UI] ⚠️ 点击在Button上: {result.gameObject.name}");
                        return true;
                    }
                }
            }
            
            Debug.Log($"[YardGridBuildingSystem_UI] ✅ 点击不在Button上，可以预放置");
            return false;
        }

        /// <summary>
        /// 生成调试网格线
        /// </summary>
        private void GenerateDebugGrid()
        {
            for (int x = 0; x < gridWidth; x++)
            {
                for (int y = 0; y < gridHeight; y++)
                {
                    GameObject cellObj = Instantiate(gridCellPrefab, gridContainer);
                    RectTransform cellRect = cellObj.GetComponent<RectTransform>();
                    if (cellRect != null)
                    {
                        cellRect.sizeDelta = new Vector2(cellSize, cellSize);
                        cellRect.anchoredPosition = GetAnchoredPosition(new Vector2Int(x, y));
                    }
                }
            }
        }

        /// <summary>
        /// 获取当前选中的建筑配置
        /// </summary>
        public YardBuildingConfig GetSelectedBuildingType()
        {
            return selectedBuilding;
        }

        /// <summary>
        /// 获取当前方向
        /// </summary>
        public YardBuildingDir GetCurrentDirection()
        {
            return currentDirection;
        }

        /// <summary>
        /// 获取所有已放置的建筑
        /// </summary>
        public List<YardPlacedObject_UI> GetAllPlacedBuildings()
        {
            List<YardPlacedObject_UI> buildings = new List<YardPlacedObject_UI>();
            HashSet<YardPlacedObject_UI> addedBuildings = new HashSet<YardPlacedObject_UI>();

            for (int x = 0; x < gridWidth; x++)
            {
                for (int y = 0; y < gridHeight; y++)
                {
                    GridObject gridObject = grid.GetGridObject(x, y);
                    if (gridObject != null && gridObject.placedObject != null)
                    {
                        if (!addedBuildings.Contains(gridObject.placedObject))
                        {
                            buildings.Add(gridObject.placedObject);
                            addedBuildings.Add(gridObject.placedObject);
                        }
                    }
                }
            }

            return buildings;
        }

        /// <summary>
        /// 清空所有建筑
        /// </summary>
        public void ClearAllBuildings()
        {
            List<YardPlacedObject_UI> buildings = GetAllPlacedBuildings();
            foreach (var building in buildings)
            {
                DemolishBuilding(building);
            }

            Debug.Log("[YardGridBuildingSystem_UI] 已清空所有建筑");
        }

        /// <summary>
        /// 切换建造模式
        /// </summary>
        public void ToggleBuildMode(bool active)
        {
            isBuildModeActive = active;
            
            // 🎯 控制ScrollView的拖拽功能
            ScrollRect scrollRect = GetComponentInParent<ScrollRect>();
            if (scrollRect != null)
            {
                scrollRect.enabled = !active;  // 建造模式=禁用，正常模式=启用
                Debug.Log($"[YardGridBuildingSystem_UI] ScrollRect拖拽: {(scrollRect.enabled ? "启用" : "禁用")}");
            }

            if (!active)
            {
                DeselectBuildingType();
            }
        }

        /// <summary>
        /// 获取网格尺寸
        /// </summary>
        public Vector2Int GetGridSize()
        {
            return new Vector2Int(gridWidth, gridHeight);
        }

        /// <summary>
        /// 获取格子大小
        /// </summary>
        public float GetCellSize()
        {
            return cellSize;
        }
    }
}

