using System;
using System.Collections.Generic;
using UnityEngine;

namespace YardSystem
{
    /// <summary>
    /// 院子网格建造系统
    /// 管理建筑的放置、旋转、拆除等核心逻辑
    /// </summary>
    public class YardGridBuildingSystem : MonoBehaviour
    {
        public static YardGridBuildingSystem Instance { get; private set; }

        public event EventHandler OnSelectedChanged;
        public event EventHandler OnObjectPlaced;
        public event EventHandler OnObjectDemolished;

        [Header("网格设置")]
        [SerializeField] private int gridWidth = 20;
        [SerializeField] private int gridHeight = 15;
        [SerializeField] private float cellSize = 1f;
        [SerializeField] private Vector3 gridOrigin = Vector3.zero;

        [Header("建筑数据库")]
        [SerializeField] private List<YardBuildingTypeSO> availableBuildingTypes = new List<YardBuildingTypeSO>();

        [Header("调试")]
        [SerializeField] private bool showGridDebug = false;

        private YardGrid<GridObject> grid;
        private YardBuildingTypeSO selectedBuildingType;
        private YardBuildingTypeSO.Dir currentDirection = YardBuildingTypeSO.Dir.Down;

        // 🎯 用于移动端和UI按钮控制
        private bool isBuildModeActive = false;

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

            InitializeGrid();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void InitializeGrid()
        {
            grid = new YardGrid<GridObject>(
                gridWidth,
                gridHeight,
                cellSize,
                gridOrigin,
                (YardGrid<GridObject> g, int x, int y) => new GridObject(g, x, y)
            );

            Debug.Log($"[YardGridBuildingSystem] 网格初始化完成: {gridWidth}x{gridHeight}, 格子大小: {cellSize}");
        }

        private void Update()
        {
            if (!isBuildModeActive) return;

            // PC控制：左键放置，右键拆除，R键旋转
            if (Input.GetMouseButtonDown(0))
            {
                TryPlaceBuildingAtMouse();
            }

            if (Input.GetMouseButtonDown(1))
            {
                TryDemolishBuildingAtMouse();
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                RotateBuilding();
            }

            // 数字键快速选择建筑（调试用）
            if (Input.GetKeyDown(KeyCode.Alpha1) && availableBuildingTypes.Count > 0) SelectBuildingType(availableBuildingTypes[0]);
            if (Input.GetKeyDown(KeyCode.Alpha2) && availableBuildingTypes.Count > 1) SelectBuildingType(availableBuildingTypes[1]);
            if (Input.GetKeyDown(KeyCode.Alpha3) && availableBuildingTypes.Count > 2) SelectBuildingType(availableBuildingTypes[2]);
            if (Input.GetKeyDown(KeyCode.Alpha4) && availableBuildingTypes.Count > 3) SelectBuildingType(availableBuildingTypes[3]);
            if (Input.GetKeyDown(KeyCode.Alpha5) && availableBuildingTypes.Count > 4) SelectBuildingType(availableBuildingTypes[4]);
            if (Input.GetKeyDown(KeyCode.Alpha0)) DeselectBuildingType();
        }

        /// <summary>
        /// 网格对象类
        /// </summary>
        public class GridObject
        {
            private YardGrid<GridObject> grid;
            private int x;
            private int y;
            public YardPlacedObject placedObject;

            public GridObject(YardGrid<GridObject> grid, int x, int y)
            {
                this.grid = grid;
                this.x = x;
                this.y = y;
                placedObject = null;
            }

            public void SetPlacedObject(YardPlacedObject placedObject)
            {
                this.placedObject = placedObject;
                grid.TriggerGridObjectChanged(x, y);
            }

            public void ClearPlacedObject()
            {
                placedObject = null;
                grid.TriggerGridObjectChanged(x, y);
            }

            public YardPlacedObject GetPlacedObject()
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
        /// 尝试在鼠标位置放置建筑
        /// </summary>
        public void TryPlaceBuildingAtMouse()
        {
            if (selectedBuildingType == null)
            {
                Debug.LogWarning("[YardGridBuildingSystem] 未选择建筑类型");
                return;
            }

            Vector3 mousePosition = GetMouseWorldPosition();
            grid.GetXY(mousePosition, out int x, out int y);

            Vector2Int placedObjectOrigin = new Vector2Int(x, y);

            // 检查是否可以建造
            if (CanBuildAt(placedObjectOrigin, selectedBuildingType, currentDirection))
            {
                PlaceBuilding(placedObjectOrigin, selectedBuildingType, currentDirection);
            }
            else
            {
                Debug.Log("[YardGridBuildingSystem] 此位置无法建造");
                // 可以添加UI提示
            }
        }

        /// <summary>
        /// 尝试在鼠标位置拆除建筑
        /// </summary>
        public void TryDemolishBuildingAtMouse()
        {
            Vector3 mousePosition = GetMouseWorldPosition();
            GridObject gridObject = grid.GetGridObject(mousePosition);
            
            if (gridObject != null)
            {
                YardPlacedObject placedObject = gridObject.GetPlacedObject();
                if (placedObject != null)
                {
                    DemolishBuilding(placedObject);
                }
            }
        }

        /// <summary>
        /// 检查指定位置是否可以建造
        /// </summary>
        public bool CanBuildAt(Vector2Int origin, YardBuildingTypeSO buildingType, YardBuildingTypeSO.Dir dir)
        {
            List<Vector2Int> gridPositionList = buildingType.GetGridPositionList(origin, dir);
            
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
        /// 放置建筑
        /// </summary>
        public YardPlacedObject PlaceBuilding(Vector2Int origin, YardBuildingTypeSO buildingType, YardBuildingTypeSO.Dir dir)
        {
            Vector2Int rotationOffset = buildingType.GetRotationOffset(dir);
            Vector3 placedObjectWorldPosition = grid.GetWorldPosition(origin.x, origin.y) + 
                new Vector3(rotationOffset.x, rotationOffset.y) * grid.GetCellSize();

            YardPlacedObject placedObject = YardPlacedObject.Create(placedObjectWorldPosition, origin, dir, buildingType);

            List<Vector2Int> gridPositionList = buildingType.GetGridPositionList(origin, dir);
            foreach (Vector2Int gridPosition in gridPositionList)
            {
                grid.GetGridObject(gridPosition.x, gridPosition.y).SetPlacedObject(placedObject);
            }

            OnObjectPlaced?.Invoke(this, EventArgs.Empty);

            Debug.Log($"[YardGridBuildingSystem] 建筑放置成功: {buildingType.buildingName} at {origin}");

            return placedObject;
        }

        /// <summary>
        /// 拆除建筑
        /// </summary>
        public void DemolishBuilding(YardPlacedObject placedObject)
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

            Debug.Log($"[YardGridBuildingSystem] 建筑拆除成功: {placedObject}");
        }

        /// <summary>
        /// 选择建筑类型
        /// </summary>
        public void SelectBuildingType(YardBuildingTypeSO buildingType)
        {
            selectedBuildingType = buildingType;
            currentDirection = YardBuildingTypeSO.Dir.Down;
            isBuildModeActive = true;
            RefreshSelectedObjectType();

            Debug.Log($"[YardGridBuildingSystem] 选择建筑: {buildingType?.buildingName}");
        }

        /// <summary>
        /// 取消选择建筑
        /// </summary>
        public void DeselectBuildingType()
        {
            selectedBuildingType = null;
            isBuildModeActive = false;
            RefreshSelectedObjectType();

            Debug.Log("[YardGridBuildingSystem] 取消选择建筑");
        }

        /// <summary>
        /// 旋转建筑
        /// </summary>
        public void RotateBuilding()
        {
            if (selectedBuildingType == null) return;

            currentDirection = YardBuildingTypeSO.GetNextDir(currentDirection);
            RefreshSelectedObjectType();

            Debug.Log($"[YardGridBuildingSystem] 建筑旋转: {currentDirection}");
        }

        private void RefreshSelectedObjectType()
        {
            OnSelectedChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// 获取鼠标世界位置并对齐到网格
        /// </summary>
        public Vector3 GetMouseWorldSnappedPosition()
        {
            Vector3 mousePosition = GetMouseWorldPosition();
            grid.GetXY(mousePosition, out int x, out int y);

            if (selectedBuildingType != null)
            {
                Vector2Int rotationOffset = selectedBuildingType.GetRotationOffset(currentDirection);
                Vector3 placedObjectWorldPosition = grid.GetWorldPosition(x, y) + 
                    new Vector3(rotationOffset.x, rotationOffset.y) * grid.GetCellSize();
                return placedObjectWorldPosition;
            }
            else
            {
                return mousePosition;
            }
        }

        /// <summary>
        /// 获取放置建筑的旋转
        /// </summary>
        public Quaternion GetPlacedObjectRotation()
        {
            if (selectedBuildingType != null)
            {
                return Quaternion.Euler(0, 0, -selectedBuildingType.GetRotationAngle(currentDirection));
            }
            else
            {
                return Quaternion.identity;
            }
        }

        /// <summary>
        /// 获取当前选中的建筑类型
        /// </summary>
        public YardBuildingTypeSO GetSelectedBuildingType()
        {
            return selectedBuildingType;
        }

        /// <summary>
        /// 检查鼠标位置是否可以建造
        /// </summary>
        public bool CanBuildAtMousePosition()
        {
            if (selectedBuildingType == null) return false;

            Vector3 mousePosition = GetMouseWorldPosition();
            grid.GetXY(mousePosition, out int x, out int y);
            Vector2Int origin = new Vector2Int(x, y);

            return CanBuildAt(origin, selectedBuildingType, currentDirection);
        }

        /// <summary>
        /// 获取鼠标世界坐标
        /// </summary>
        private Vector3 GetMouseWorldPosition()
        {
            Vector3 mousePos = Input.mousePosition;
            mousePos.z = -Camera.main.transform.position.z;
            return Camera.main.ScreenToWorldPoint(mousePos);
        }

        /// <summary>
        /// 获取网格位置的世界坐标
        /// </summary>
        public Vector2Int GetGridPosition(Vector3 worldPosition)
        {
            grid.GetXY(worldPosition, out int x, out int y);
            return new Vector2Int(x, y);
        }

        /// <summary>
        /// 获取所有已放置的建筑
        /// </summary>
        public List<YardPlacedObject> GetAllPlacedBuildings()
        {
            List<YardPlacedObject> buildings = new List<YardPlacedObject>();
            HashSet<YardPlacedObject> addedBuildings = new HashSet<YardPlacedObject>();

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
            List<YardPlacedObject> buildings = GetAllPlacedBuildings();
            foreach (var building in buildings)
            {
                DemolishBuilding(building);
            }

            Debug.Log("[YardGridBuildingSystem] 已清空所有建筑");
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

        /// <summary>
        /// 获取网格原点
        /// </summary>
        public Vector3 GetGridOrigin()
        {
            return gridOrigin;
        }

        /// <summary>
        /// 切换建造模式
        /// </summary>
        public void ToggleBuildMode(bool active)
        {
            isBuildModeActive = active;
            if (!active)
            {
                DeselectBuildingType();
            }
        }

        private void OnDrawGizmos()
        {
            if (!showGridDebug || grid == null) return;

            // 绘制网格线
            Gizmos.color = Color.green;
            for (int x = 0; x <= gridWidth; x++)
            {
                Vector3 start = grid.GetWorldPosition(x, 0);
                Vector3 end = grid.GetWorldPosition(x, gridHeight);
                Gizmos.DrawLine(start, end);
            }
            for (int y = 0; y <= gridHeight; y++)
            {
                Vector3 start = grid.GetWorldPosition(0, y);
                Vector3 end = grid.GetWorldPosition(gridWidth, y);
                Gizmos.DrawLine(start, end);
            }
        }
    }
}

