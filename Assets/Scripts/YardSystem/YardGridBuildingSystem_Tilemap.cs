using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace YardSystem
{
    /// <summary>
    /// 院子网格建造系统（Tilemap Isometric版本）
    /// 使用Unity官方Tilemap系统，实现专业2.5D等距视角
    /// </summary>
    public class YardGridBuildingSystem_Tilemap : MonoBehaviour
    {
        public static YardGridBuildingSystem_Tilemap Instance { get; private set; }

        public event EventHandler OnSelectedChanged;
        public event EventHandler OnObjectPlaced;
        public event EventHandler OnObjectDemolished;

        [Header("Tilemap引用")]
        [SerializeField] private Grid grid;                    // Unity的Grid组件
        [SerializeField] private Tilemap baseTilemap;          // 基础Tilemap（地面）
        [SerializeField] private Transform buildingParent;     // 建筑父对象

        [Header("网格设置")]
        [SerializeField] private int gridWidth = 25;
        [SerializeField] private int gridHeight = 21;

        [Header("通用Prefab")]
        [SerializeField] private GameObject universalBuildingPrefab;  // 通用建筑Prefab

        [Header("相机")]
        [SerializeField] private Camera mainCamera;

        private Dictionary<Vector2Int, YardPlacedObject_Tilemap> placedBuildings = new Dictionary<Vector2Int, YardPlacedObject_Tilemap>();
        private YardBuildingConfig selectedBuilding;
        private YardBuildingDir currentDirection = YardBuildingDir.Down;
        private bool isBuildModeActive = false;
        private bool isMovingMode = false;  // 🆕 是否为移动模式
        private int movingBuildingLevel = 1;  // 🆕 移动模式下的建筑等级
        private Vector2Int movingBuildingOriginalPosition;  // 🆕 移动模式下建筑的原始位置
        private YardBuildingDir movingBuildingOriginalDirection;  // 🆕 移动模式下建筑的原始朝向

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

            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }

            Debug.Log($"[YardBuildingSystem_Tilemap] ✅ Isometric Grid系统初始化完成");
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Update()
        {
            if (!isBuildModeActive) return;

            // 检测点击
            bool isClick = false;

            if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
            {
                isClick = true;
            }
            else if (Input.GetMouseButtonDown(0))
            {
                isClick = true;
            }

            if (isClick)
            {
                TryPrePlaceBuilding();
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                RotateBuilding();
            }
        }

        /// <summary>
        /// 尝试预放置建筑
        /// </summary>
        private void TryPrePlaceBuilding()
        {
            var ghost = FindObjectOfType<YardBuildingGhost_Tilemap>();
            if (ghost != null)
            {
                ghost.TryPrePlace();
            }
        }

        /// <summary>
        /// 选择建筑类型
        /// </summary>
        public void SelectBuildingType(YardBuildingConfig building)
        {
            selectedBuilding = building;
            currentDirection = YardBuildingDir.Down;
            isBuildModeActive = true;
            isMovingMode = false;  // 🆕 普通建造模式
            OnSelectedChanged?.Invoke(this, EventArgs.Empty);

            Debug.Log($"[YardBuildingSystem_Tilemap] 选择建筑: {building?.DisplayName}");
        }

        /// <summary>
        /// 选择建筑类型（移动模式）
        /// </summary>
        public void SelectBuildingTypeForMove(YardBuildingConfig building, int buildingLevel, Vector2Int originalPosition, YardBuildingDir originalDirection)
        {
            selectedBuilding = building;
            currentDirection = originalDirection;  // 🆕 保持原朝向
            isBuildModeActive = true;
            isMovingMode = true;  // 🆕 标记为移动模式
            movingBuildingLevel = buildingLevel;  // 🆕 保存原等级
            movingBuildingOriginalPosition = originalPosition;  // 🆕 保存原位置
            movingBuildingOriginalDirection = originalDirection;  // 🆕 保存原朝向
            OnSelectedChanged?.Invoke(this, EventArgs.Empty);

            Debug.Log($"[YardBuildingSystem_Tilemap] 📦 进入移动模式: {building?.DisplayName}, 等级: {buildingLevel}, 原位置: ({originalPosition.x}, {originalPosition.y}), 原朝向: {originalDirection}");
        }

        /// <summary>
        /// 取消选择
        /// </summary>
        public void DeselectBuildingType()
        {
            // 🆕 如果是移动模式，恢复原建筑
            if (isMovingMode && selectedBuilding != null)
            {
                Debug.Log($"[YardBuildingSystem_Tilemap] 🔄 取消移动，恢复建筑到原位置: ({movingBuildingOriginalPosition.x}, {movingBuildingOriginalPosition.y})");
                RestoreBuildingToOriginalPosition();
            }
            
            selectedBuilding = null;
            currentDirection = YardBuildingDir.Down;
            isBuildModeActive = false;
            isMovingMode = false;
            movingBuildingLevel = 1;
            OnSelectedChanged?.Invoke(this, EventArgs.Empty);
        }
        
        /// <summary>
        /// 恢复建筑到原位置（移动模式取消时）
        /// </summary>
        private void RestoreBuildingToOriginalPosition()
        {
            if (selectedBuilding == null)
            {
                Debug.LogWarning("[YardBuildingSystem_Tilemap] ⚠️ 无法恢复建筑，selectedBuilding为null");
                return;
            }
            
            Debug.Log($"[YardBuildingSystem_Tilemap] 🔄 恢复建筑: {selectedBuilding.DisplayName}");
            Debug.Log($"  - 位置: ({movingBuildingOriginalPosition.x}, {movingBuildingOriginalPosition.y})");
            Debug.Log($"  - 朝向: {movingBuildingOriginalDirection}");
            Debug.Log($"  - 等级: {movingBuildingLevel}");
            
            // 🎯 检查原位置是否可用
            Vector3Int gridPos3D = new Vector3Int(movingBuildingOriginalPosition.x, movingBuildingOriginalPosition.y, 0);
            if (!CanBuildAt(gridPos3D, selectedBuilding, movingBuildingOriginalDirection))
            {
                Debug.LogWarning($"[YardBuildingSystem_Tilemap] ⚠️ 原位置已被占用，无法恢复！");
                // TODO: 可以尝试寻找附近的空位，或者提示玩家
                return;
            }
            
            // 🎯 恢复建筑到原位置
            PlaceBuilding(
                gridPos3D,
                selectedBuilding,
                movingBuildingOriginalDirection,
                level: movingBuildingLevel,  // 使用原等级
                deductCost: false  // 不扣金币
            );
            
            Debug.Log($"[YardBuildingSystem_Tilemap] ✅ 建筑已恢复到原位置");
        }

        /// <summary>
        /// 旋转建筑
        /// </summary>
        public void RotateBuilding()
        {
            if (selectedBuilding == null) return;

            currentDirection = YardBuildingDirHelper.GetNextDir(currentDirection);
            Debug.Log($"[YardBuildingSystem_Tilemap] 建筑旋转: {currentDirection}");
        }

        /// <summary>
        /// 放置建筑（Tilemap版本）
        /// </summary>
        /// <param name="deductCost">是否扣除建造费用（加载时为false，新建时为true）</param>
        public YardPlacedObject_Tilemap PlaceBuilding(Vector3Int gridPos, YardBuildingConfig building, YardBuildingDir dir, int level = 1, bool deductCost = true)
        {
            // 检查是否可以建造
            if (!CanBuildAt(gridPos, building, dir))
            {
                Debug.LogWarning($"[YardBuildingSystem_Tilemap] 无法在({gridPos.x},{gridPos.y})建造");
                return null;
            }

            // 🎯 如果不是移动模式并且需要扣费，需要扣除金币
            if (!isMovingMode && deductCost)
            {
                if (DigManager.Instance == null || DigManager.Instance.Player == null)
                {
                    Debug.LogError("[YardBuildingSystem_Tilemap] ❌ DigManager未初始化");
                    return null;
                }

                long buildCost = building.BuildCost;
                if (DigManager.Instance.Player.Gold < buildCost)
                {
                    Debug.LogWarning($"[YardBuildingSystem_Tilemap] ❌ 金币不足！需要: {buildCost}, 当前: {DigManager.Instance.Player.Gold}");
                    // TODO: 显示提示UI
                    return null;
                }

                // 扣除金币
                DigManager.Instance.AddGold(-buildCost);
                Debug.Log($"[YardBuildingSystem_Tilemap] 💰 扣除建造费用: {buildCost}金币，剩余: {DigManager.Instance.Player.Gold}");
            }
            else
            {
                if (isMovingMode)
                {
                    Debug.Log($"[YardBuildingSystem_Tilemap] 📦 移动模式，不扣除金币");
                }
                else if (!deductCost)
                {
                    Debug.Log($"[YardBuildingSystem_Tilemap] 📂 加载建筑，不扣除金币");
                }
            }

            // 实例化建筑
            Vector3 worldPos = grid.CellToWorld(gridPos);
            GameObject buildingObj = Instantiate(universalBuildingPrefab, worldPos, Quaternion.identity, buildingParent);
            buildingObj.name = $"{building.DisplayName}_{gridPos.x}_{gridPos.y}";

            // 设置建筑组件
            YardPlacedObject_Tilemap placedBuilding = buildingObj.GetComponent<YardPlacedObject_Tilemap>();
            if (placedBuilding == null)
            {
                placedBuilding = buildingObj.AddComponent<YardPlacedObject_Tilemap>();
            }

            placedBuilding.Setup(building, gridPos, dir, level);  // 🆕 传递等级

            // 设置Sprite Renderer排序（Y轴排序）
            SpriteRenderer sr = buildingObj.GetComponent<SpriteRenderer>();
            if (sr == null)
            {
                sr = buildingObj.AddComponent<SpriteRenderer>();
            }

            // 🎯 加载建筑图标
            if (building.icon != null)
            {
                sr.sprite = building.icon;
            }
            else if (YardBuildingManager.Instance != null)
            {
                YardBuildingManager.Instance.LoadBuildingIcon(building, (sprite) =>
                {
                    if (sr != null && sprite != null)
                    {
                        sr.sprite = sprite;
                    }
                });
            }

            // 🎯 使用和Ghost相同的位置计算方式
            Vector3 cellCenter;
            
            // 🎯 对于多格建筑，计算真正的视觉中心
            if (building.Width > 1 || building.Height > 1)
            {
                // 🎯 获取4个角格子的中心点
                Vector3 pos1 = grid.GetCellCenterWorld(new Vector3Int(gridPos.x, gridPos.y, 0));
                Vector3 pos2 = grid.GetCellCenterWorld(new Vector3Int(gridPos.x + building.Width - 1, gridPos.y, 0));
                Vector3 pos3 = grid.GetCellCenterWorld(new Vector3Int(gridPos.x, gridPos.y + building.Height - 1, 0));
                Vector3 pos4 = grid.GetCellCenterWorld(new Vector3Int(gridPos.x + building.Width - 1, gridPos.y + building.Height - 1, 0));
                
                // 🎯 计算4个角的平均位置（真正的中心）
                cellCenter = (pos1 + pos2 + pos3 + pos4) / 4f;
                cellCenter.z = 0;
                
                // 🎯 微调：向左上偏移，补偿isometric视觉
                cellCenter.x -= 0.125f;  // 向左微调
                cellCenter.y += 0.125f;  // 向上微调
            }
            else
            {
                // 1×1建筑直接使用格子中心
                cellCenter = grid.GetCellCenterWorld(gridPos);
                cellCenter.z = 0;
            }

            buildingObj.transform.position = cellCenter;

            // 🎯 Y轴排序（Isometric的关键）
            sr.sortingLayerName = "Default";
            sr.sortingOrder = -Mathf.RoundToInt(cellCenter.y * 100);  // Y越小，越在前面

            // 设置旋转
            buildingObj.transform.rotation = Quaternion.Euler(0, 0, -building.GetRotationAngle(dir));
            
            Debug.Log($"[YardBuildingSystem_Tilemap] 📍 建筑位置: Grid({gridPos.x},{gridPos.y}) → CellCenter{cellCenter}");

            // 记录到字典
            Vector2Int key = new Vector2Int(gridPos.x, gridPos.y);
            placedBuildings[key] = placedBuilding;

            // 占用Grid格子
            List<Vector2Int> occupiedCells = building.GetGridPositionList(new Vector2Int(gridPos.x, gridPos.y), dir);
            foreach (var cell in occupiedCells)
            {
                placedBuildings[cell] = placedBuilding;
            }

            OnObjectPlaced?.Invoke(this, EventArgs.Empty);

            Debug.Log($"[YardBuildingSystem_Tilemap] ✅ 建筑放置成功: {building.DisplayName} at ({gridPos.x},{gridPos.y})");

            // 🎯 自动保存到PlayerData
            if (YardBuildingSaveManager_Tilemap.Instance != null)
            {
                YardBuildingSaveManager_Tilemap.Instance.AutoSave();
            }

            // 🆕 增加玩家身价（仅在新建时，不在加载时，不在移动时）
            if (deductCost && !isMovingMode && DigManager.Instance != null && DigManager.Instance.Player != null)
            {
                long netWorthIncrease = building.NetWorthValue;
                DigManager.Instance.Player.BuildingNetWorth += netWorthIncrease;
                DigManager.Instance.SavePlayerData();
                
                // 🎯 触发全局事件，通知所有界面更新
                DigManager.Instance.NotifyPlayerDataChanged();
                
                Debug.Log($"[YardBuildingSystem_Tilemap] 💎 身价增加: +{netWorthIncrease}，建筑身价: {DigManager.Instance.Player.BuildingNetWorth}，总身价(NetWorth): {DigManager.Instance.Player.NetWorth}");
                Debug.Log($"[YardBuildingSystem_Tilemap] 📡 已触发OnPlayerDataChanged事件，所有界面将更新");
            }
            else if (isMovingMode)
            {
                Debug.Log($"[YardBuildingSystem_Tilemap] 📦 移动建筑，不增加身价（已拆除时减去了）");
            }
            else if (!deductCost)
            {
                Debug.Log($"[YardBuildingSystem_Tilemap] 📂 加载建筑，不增加身价");
            }

            // 🎯 如果是移动模式，放置完成后自动退出建造模式
            if (isMovingMode)
            {
                Debug.Log($"[YardBuildingSystem_Tilemap] 📦 移动模式完成，建筑等级: {level}，退出建造模式");
                DeselectBuildingType();
                ToggleBuildMode(false);
                isMovingMode = false;
                movingBuildingLevel = 1;  // 重置等级
            }

            return placedBuilding;
        }

        /// <summary>
        /// 检查是否可以建造
        /// </summary>
        public bool CanBuildAt(Vector3Int gridPos, YardBuildingConfig building, YardBuildingDir dir)
        {
            List<Vector2Int> occupiedCells = building.GetGridPositionList(new Vector2Int(gridPos.x, gridPos.y), dir);

            foreach (var cell in occupiedCells)
            {
                // 检查是否超出边界
                if (cell.x < 0 || cell.x >= gridWidth || cell.y < 0 || cell.y >= gridHeight)
                {
                    return false;
                }

                // 🆕 检查是否在中心展台禁建区域（9x9）
                if (YardShowcaseCenter.Instance != null && YardShowcaseCenter.Instance.IsInRestrictedArea(cell))
                {
                    Debug.Log($"[YardBuildingSystem_Tilemap] ❌ 格子({cell.x}, {cell.y})在中心展台禁建区域");
                    return false;
                }

                // 🆕 检查是否在NPC通道（不可建造）
                if (YardNPCPathway.Instance != null && YardNPCPathway.Instance.IsInPathway(cell))
                {
                    Debug.Log($"[YardBuildingSystem_Tilemap] ❌ 格子({cell.x}, {cell.y})在NPC通道区域");
                    return false;
                }

                // 检查是否已被占用
                if (placedBuildings.ContainsKey(cell))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 鼠标/Touch位置转Grid坐标
        /// </summary>
        public Vector3Int GetGridPositionFromInput()
        {
            Vector3 inputPos = Input.touchCount > 0 ? (Vector3)Input.GetTouch(0).position : Input.mousePosition;
            
            // 屏幕坐标转世界坐标
            Vector3 worldPos = mainCamera.ScreenToWorldPoint(inputPos);
            worldPos.z = 0;

            // 世界坐标转Grid坐标（Tilemap自动处理Isometric转换）
            Vector3Int cellPos = grid.WorldToCell(worldPos);

            return cellPos;
        }

        /// <summary>
        /// Grid坐标转世界坐标
        /// </summary>
        public Vector3 GetWorldPositionFromGrid(Vector3Int gridPos)
        {
            return grid.CellToWorld(gridPos);
        }

        public YardBuildingConfig GetSelectedBuildingType()
        {
            return selectedBuilding;
        }

        public YardBuildingDir GetCurrentDirection()
        {
            return currentDirection;
        }

        public Grid GetGrid()
        {
            return grid;
        }

        public void ToggleBuildMode(bool active)
        {
            isBuildModeActive = active;
            if (!active)
            {
                DeselectBuildingType();
            }
        }

        public bool IsBuildModeActive()
        {
            return isBuildModeActive;
        }

        /// <summary>
        /// 获取所有已放置的建筑
        /// </summary>
        public List<YardPlacedObject_Tilemap> GetAllPlacedBuildings()
        {
            List<YardPlacedObject_Tilemap> buildings = new List<YardPlacedObject_Tilemap>();
            HashSet<YardPlacedObject_Tilemap> added = new HashSet<YardPlacedObject_Tilemap>();

            foreach (var kvp in placedBuildings)
            {
                if (kvp.Value != null && !added.Contains(kvp.Value))
                {
                    buildings.Add(kvp.Value);
                    added.Add(kvp.Value);
                }
            }

            return buildings;
        }

        /// <summary>
        /// 清空所有建筑
        /// </summary>
        public void ClearAllBuildings()
        {
            foreach (var kvp in placedBuildings)
            {
                if (kvp.Value != null)
                {
                    Destroy(kvp.Value.gameObject);
                }
            }

            placedBuildings.Clear();
            Debug.Log("[YardBuildingSystem_Tilemap] 已清空所有建筑");
        }

        /// <summary>
        /// 拆除建筑
        /// </summary>
        public void DemolishBuilding(YardPlacedObject_Tilemap building)
        {
            Debug.Log($"╔════════════════════════════════════════╗");
            Debug.Log($"║  DemolishBuilding 被调用                ║");
            Debug.Log($"╚════════════════════════════════════════╝");
            
            if (building == null)
            {
                Debug.LogError("[YardBuildingSystem_Tilemap] ❌ building参数为null，无法拆除");
                return;
            }

            Debug.Log($"[YardBuildingSystem_Tilemap] 建筑对象: {building.name}");
            Debug.Log($"[YardBuildingSystem_Tilemap] 建筑配置: {building.GetBuildingConfig()?.DisplayName ?? "未知"}");
            Debug.Log($"[YardBuildingSystem_Tilemap] 占用格子数: {building.GetOccupiedCells()?.Count ?? 0}");

            List<Vector2Int> occupiedCells = building.GetOccupiedCells();
            if (occupiedCells != null)
            {
                foreach (var cell in occupiedCells)
                {
                    bool removed = placedBuildings.Remove(cell);
                    Debug.Log($"[YardBuildingSystem_Tilemap] 从字典移除格子({cell.x}, {cell.y}): {(removed ? "成功" : "失败")}");
                }
            }

            // 🆕 减少玩家身价（在Destroy之前获取配置）
            YardBuildingConfig config = building.GetBuildingConfig();
            if (config != null && DigManager.Instance != null && DigManager.Instance.Player != null)
            {
                long netWorthDecrease = config.NetWorthValue;
                DigManager.Instance.Player.BuildingNetWorth -= netWorthDecrease;
                // 确保建筑身价不会为负
                if (DigManager.Instance.Player.BuildingNetWorth < 0)
                {
                    DigManager.Instance.Player.BuildingNetWorth = 0;
                }
                DigManager.Instance.SavePlayerData();
                
                // 🎯 触发全局事件，通知所有界面更新
                DigManager.Instance.NotifyPlayerDataChanged();
                
                Debug.Log($"[YardBuildingSystem_Tilemap] 💎 身价减少: -{netWorthDecrease}，建筑身价: {DigManager.Instance.Player.BuildingNetWorth}，总身价(NetWorth): {DigManager.Instance.Player.NetWorth}");
                Debug.Log($"[YardBuildingSystem_Tilemap] 📡 已触发OnPlayerDataChanged事件，所有界面将更新");
            }
            
            Debug.Log($"[YardBuildingSystem_Tilemap] 准备Destroy GameObject...");
            Destroy(building.gameObject);
            Debug.Log($"[YardBuildingSystem_Tilemap] GameObject已Destroy");

            OnObjectDemolished?.Invoke(this, EventArgs.Empty);
            Debug.Log("[YardBuildingSystem_Tilemap] ✅ 建筑拆除成功");
            
            // 🎯 自动保存到PlayerData
            Debug.Log("[YardBuildingSystem_Tilemap] 准备调用AutoSave...");
            if (YardBuildingSaveManager_Tilemap.Instance != null)
            {
                YardBuildingSaveManager_Tilemap.Instance.AutoSave();
                Debug.Log("[YardBuildingSystem_Tilemap] AutoSave完成");
            }
            else
            {
                Debug.LogError("[YardBuildingSystem_Tilemap] ❌ YardBuildingSaveManager_Tilemap.Instance为null");
            }
            
            Debug.Log($"╔════════════════════════════════════════╗");
            Debug.Log($"║  DemolishBuilding 完成                  ║");
            Debug.Log($"╚════════════════════════════════════════╝");
        }
    }
}


