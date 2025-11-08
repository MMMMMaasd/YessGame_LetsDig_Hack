using System.Collections.Generic;
using UnityEngine;

namespace YardSystem
{
    /// <summary>
    /// 院子建筑保存/加载管理器（UI版本）
    /// </summary>
    public class YardBuildingSaveManager_UI : MonoBehaviour
    {
        public static YardBuildingSaveManager_UI Instance { get; private set; }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// 保存所有建筑到PlayerData
        /// </summary>
        public void SaveBuildings()
        {
            if (YardGridBuildingSystem_UI.Instance == null)
            {
                Debug.LogWarning("[YardBuildingSaveManager_UI] YardGridBuildingSystem_UI未找到");
                return;
            }

            if (DigManager.Instance == null || DigManager.Instance.Player == null)
            {
                Debug.LogWarning("[YardBuildingSaveManager_UI] 玩家数据未加载");
                return;
            }

            List<YardPlacedObject_UI> buildings = YardGridBuildingSystem_UI.Instance.GetAllPlacedBuildings();
            List<YardBuildingData> saveDataList = new List<YardBuildingData>();

            foreach (var building in buildings)
            {
                var buildingConfig = building.GetBuildingConfig();
                var origin = building.GetOrigin();
                var direction = building.GetDirection();

                YardBuildingData saveData = new YardBuildingData(
                    buildingConfig.ID,
                    origin,
                    (int)direction,
                    1  // 默认等级1
                );

                saveDataList.Add(saveData);
            }

            DigManager.Instance.Player.YardBuildings = saveDataList;
            DigManager.Instance.SavePlayerData();

            Debug.Log($"[YardBuildingSaveManager_UI] ✅ 保存了 {saveDataList.Count} 个建筑");
        }

        /// <summary>
        /// 从PlayerData加载所有建筑（CSV驱动）
        /// </summary>
        public void LoadBuildings()
        {
            if (YardGridBuildingSystem_UI.Instance == null)
            {
                Debug.LogWarning("[YardBuildingSaveManager_UI] YardGridBuildingSystem_UI未找到");
                return;
            }

            if (DigManager.Instance == null || DigManager.Instance.Player == null)
            {
                Debug.LogWarning("[YardBuildingSaveManager_UI] 玩家数据未加载");
                return;
            }

            if (YardBuildingManager.Instance == null || !YardBuildingManager.Instance.IsConfigLoaded())
            {
                Debug.LogError("[YardBuildingSaveManager_UI] YardBuildingManager未初始化");
                return;
            }

            // 先清空现有建筑
            YardGridBuildingSystem_UI.Instance.ClearAllBuildings();

            List<YardBuildingData> saveDataList = DigManager.Instance.Player.YardBuildings;
            if (saveDataList == null || saveDataList.Count == 0)
            {
                Debug.Log("[YardBuildingSaveManager_UI] 没有需要加载的建筑");
                return;
            }

            int successCount = 0;
            foreach (var saveData in saveDataList)
            {
                // 🎯 从CSV配置中获取建筑
                YardBuildingConfig building = YardBuildingManager.Instance.GetBuildingByID(saveData.BuildingID);
                if (building == null)
                {
                    Debug.LogWarning($"[YardBuildingSaveManager_UI] 建筑ID {saveData.BuildingID} 未找到");
                    continue;
                }

                Vector2Int origin = saveData.GridPosition;
                YardBuildingDir direction = saveData.GetDirection();

                // 检查是否可以放置
                if (YardGridBuildingSystem_UI.Instance.CanBuildAt(origin, building, direction))
                {
                    YardGridBuildingSystem_UI.Instance.PlaceBuilding(origin, building, direction);
                    successCount++;
                }
                else
                {
                    Debug.LogWarning($"[YardBuildingSaveManager_UI] 无法加载建筑: {building.DisplayName} at {origin}");
                }
            }

            Debug.Log($"[YardBuildingSaveManager_UI] ✅ 成功加载 {successCount}/{saveDataList.Count} 个建筑");
        }
    }
}

