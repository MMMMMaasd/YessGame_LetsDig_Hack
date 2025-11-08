using System.Collections.Generic;
using UnityEngine;

namespace YardSystem
{
    /// <summary>
    /// 院子建筑保存/加载管理器（Tilemap版本）
    /// 完美联动PlayerData
    /// </summary>
    public class YardBuildingSaveManager_Tilemap : MonoBehaviour
    {
        public static YardBuildingSaveManager_Tilemap Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                Debug.Log("[SaveManager_Tilemap] ✅ 初始化完成");
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            // 延迟加载，确保所有系统初始化完成
            Invoke("LoadBuildings", 0.5f);
        }

        /// <summary>
        /// 保存所有建筑到PlayerData
        /// </summary>
        public void SaveBuildings()
        {
            if (YardGridBuildingSystem_Tilemap.Instance == null)
            {
                Debug.LogWarning("[SaveManager_Tilemap] YardGridBuildingSystem_Tilemap未找到");
                return;
            }

            if (DigManager.Instance == null || DigManager.Instance.Player == null)
            {
                Debug.LogWarning("[SaveManager_Tilemap] 玩家数据未加载");
                return;
            }

            // 🎯 获取所有已放置建筑
            List<YardPlacedObject_Tilemap> buildings = YardGridBuildingSystem_Tilemap.Instance.GetAllPlacedBuildings();
            List<YardBuildingData> saveDataList = new List<YardBuildingData>();

            foreach (var building in buildings)
            {
                var buildingConfig = building.GetBuildingConfig();
                var gridPos3D = building.GetGridPosition();
                var direction = building.GetDirection();
                var currentLevel = building.GetLevel();  // 🆕 获取建筑的真实等级

                // 🎯 Vector3Int转Vector2Int
                Vector2Int gridPos2D = new Vector2Int(gridPos3D.x, gridPos3D.y);

                // 🎯 使用YardBuildingData（包含level字段）
                YardBuildingData saveData = new YardBuildingData(
                    buildingConfig.ID,
                    gridPos2D,
                    (int)direction,
                    currentLevel  // 🆕 保存真实等级
                );

                saveDataList.Add(saveData);
                
                Debug.Log($"[SaveManager_Tilemap] 📦 保存建筑: {buildingConfig.DisplayName} at Grid({gridPos2D.x}, {gridPos2D.y}), Dir:{direction}, Level:{saveData.Level}");
            }

            // 🎯 保存到PlayerData
            DigManager.Instance.Player.YardBuildings = saveDataList;
            DigManager.Instance.SavePlayerData();

            Debug.Log($"[SaveManager_Tilemap] ✅ 保存了 {saveDataList.Count} 个建筑到PlayerData");
        }

        /// <summary>
        /// 从PlayerData加载所有建筑
        /// </summary>
        public void LoadBuildings()
        {
            if (YardGridBuildingSystem_Tilemap.Instance == null)
            {
                Debug.LogWarning("[SaveManager_Tilemap] YardGridBuildingSystem_Tilemap未找到");
                return;
            }

            if (DigManager.Instance == null || DigManager.Instance.Player == null)
            {
                Debug.LogWarning("[SaveManager_Tilemap] 玩家数据未加载");
                return;
            }

            if (YardBuildingManager.Instance == null || !YardBuildingManager.Instance.IsConfigLoaded())
            {
                Debug.LogError("[SaveManager_Tilemap] YardBuildingManager未初始化，等待重试...");
                Invoke("LoadBuildings", 0.5f);
                return;
            }

            // 🎯 先清空现有建筑
            YardGridBuildingSystem_Tilemap.Instance.ClearAllBuildings();

            List<YardBuildingData> saveDataList = DigManager.Instance.Player.YardBuildings;
            if (saveDataList == null || saveDataList.Count == 0)
            {
                Debug.Log("[SaveManager_Tilemap] 没有需要加载的建筑");
                return;
            }

            int successCount = 0;
            foreach (var saveData in saveDataList)
            {
                // 🎯 从CSV配置中获取建筑
                YardBuildingConfig building = YardBuildingManager.Instance.GetBuildingByID(saveData.BuildingID);
                if (building == null)
                {
                    Debug.LogWarning($"[SaveManager_Tilemap] 建筑ID {saveData.BuildingID} 未找到");
                    continue;
                }

                Vector3Int gridPos = new Vector3Int(saveData.GridPosition.x, saveData.GridPosition.y, 0);
                YardBuildingDir direction = (YardBuildingDir)saveData.Direction;

                // 🎯 检查是否可以放置
                if (YardGridBuildingSystem_Tilemap.Instance.CanBuildAt(gridPos, building, direction))
                {
                    // 🎯 加载时不扣除金币（deductCost=false）
                    YardGridBuildingSystem_Tilemap.Instance.PlaceBuilding(gridPos, building, direction, saveData.Level, deductCost: false);
                    successCount++;
                    Debug.Log($"[SaveManager_Tilemap] ✅ 加载建筑: {building.DisplayName} at Grid({gridPos.x}, {gridPos.y}), Level:{saveData.Level}");
                }
                else
                {
                    Debug.LogWarning($"[SaveManager_Tilemap] ❌ 无法加载建筑: {building.DisplayName} at ({saveData.GridPosition.x}, {saveData.GridPosition.y})");
                }
            }

            Debug.Log($"[SaveManager_Tilemap] ✅ 成功加载 {successCount}/{saveDataList.Count} 个建筑");
        }

        /// <summary>
        /// 自动保存（当建筑放置/拆除时调用）
        /// </summary>
        public void AutoSave()
        {
            if (enabled && gameObject.activeInHierarchy)
            {
                SaveBuildings();
            }
        }
    }
}

