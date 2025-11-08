using System;
using UnityEngine;

namespace YardSystem
{
    /// <summary>
    /// 院子建筑实例数据（玩家拥有的建筑）
    /// 保存到PlayerData
    /// </summary>
    [Serializable]
    public class YardBuildingData
    {
        public int BuildingID;          // 建筑配置ID
        public int Level;               // 当前等级（用于模拟经营）
        public Vector2Int GridPosition; // 网格位置
        public int Direction;           // 方向（0-3对应YardBuildingDir枚举）
        
        public YardBuildingData()
        {
            BuildingID = 0;
            Level = 1;  // 默认1级
            GridPosition = Vector2Int.zero;
            Direction = 0;
        }
        
        public YardBuildingData(int buildingID, Vector2Int gridPos, int direction, int level = 1)
        {
            BuildingID = buildingID;
            Level = level;
            GridPosition = gridPos;
            Direction = direction;
        }
        
        /// <summary>
        /// 获取方向枚举
        /// </summary>
        public YardBuildingDir GetDirection()
        {
            return (YardBuildingDir)Direction;
        }
        
        /// <summary>
        /// 设置方向
        /// </summary>
        public void SetDirection(YardBuildingDir dir)
        {
            Direction = (int)dir;
        }
    }
}
