using System.Collections.Generic;
using UnityEngine;

namespace YardSystem
{
    /// <summary>
    /// 院子建筑数据库
    /// 管理所有可用的建筑类型
    /// </summary>
    [CreateAssetMenu(fileName = "YardBuildingDatabase", menuName = "挖宝乐/院子建筑数据库")]
    public class YardBuildingDatabase : ScriptableObject
    {
        [Header("所有建筑类型")]
        public List<YardBuildingTypeSO> allBuildings = new List<YardBuildingTypeSO>();

        /// <summary>
        /// 根据ID获取建筑
        /// </summary>
        public YardBuildingTypeSO GetBuildingByID(int buildingID)
        {
            return allBuildings.Find(b => b.buildingID == buildingID);
        }

        /// <summary>
        /// 根据名称获取建筑
        /// </summary>
        public YardBuildingTypeSO GetBuildingByName(string buildingName)
        {
            return allBuildings.Find(b => b.buildingName == buildingName);
        }

        /// <summary>
        /// 获取所有建筑
        /// </summary>
        public List<YardBuildingTypeSO> GetAllBuildings()
        {
            return allBuildings;
        }

        /// <summary>
        /// 获取指定稀有度的建筑
        /// </summary>
        public List<YardBuildingTypeSO> GetBuildingsByRarity(TreasureRarity rarity)
        {
            return allBuildings.FindAll(b => b.rarity == rarity);
        }

        /// <summary>
        /// 验证数据库
        /// </summary>
        public bool ValidateDatabase()
        {
            if (allBuildings == null || allBuildings.Count == 0)
            {
                Debug.LogWarning("[YardBuildingDatabase] 建筑列表为空");
                return false;
            }

            HashSet<int> ids = new HashSet<int>();
            bool hasErrors = false;

            foreach (var building in allBuildings)
            {
                if (building == null)
                {
                    Debug.LogError("[YardBuildingDatabase] 发现空建筑引用");
                    hasErrors = true;
                    continue;
                }

                if (ids.Contains(building.buildingID))
                {
                    Debug.LogError($"[YardBuildingDatabase] 重复的建筑ID: {building.buildingID} ({building.buildingName})");
                    hasErrors = true;
                }
                ids.Add(building.buildingID);

                if (building.prefab == null)
                {
                    Debug.LogWarning($"[YardBuildingDatabase] 建筑 {building.buildingName} 缺少预制体");
                }

                if (building.width <= 0 || building.height <= 0)
                {
                    Debug.LogError($"[YardBuildingDatabase] 建筑 {building.buildingName} 尺寸无效: {building.width}x{building.height}");
                    hasErrors = true;
                }
            }

            return !hasErrors;
        }

        private void OnValidate()
        {
            ValidateDatabase();
        }
    }
}

