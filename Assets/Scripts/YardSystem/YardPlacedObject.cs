using System.Collections.Generic;
using UnityEngine;

namespace YardSystem
{
    /// <summary>
    /// 院子中已放置的建筑对象
    /// 管理建筑的位置、旋转、类型等信息
    /// </summary>
    public class YardPlacedObject : MonoBehaviour
    {
        private YardBuildingTypeSO buildingType;
        private Vector2Int origin;
        private YardBuildingTypeSO.Dir direction;

        /// <summary>
        /// 创建已放置的建筑
        /// </summary>
        public static YardPlacedObject Create(Vector3 worldPosition, Vector2Int origin, YardBuildingTypeSO.Dir dir, YardBuildingTypeSO buildingType)
        {
            Transform buildingTransform = Instantiate(buildingType.prefab, worldPosition, Quaternion.identity);
            buildingTransform.rotation = Quaternion.Euler(0, 0, -buildingType.GetRotationAngle(dir));

            YardPlacedObject placedObject = buildingTransform.GetComponent<YardPlacedObject>();
            if (placedObject == null)
            {
                placedObject = buildingTransform.gameObject.AddComponent<YardPlacedObject>();
            }
            
            placedObject.Setup(buildingType, origin, dir);

            return placedObject;
        }

        /// <summary>
        /// 设置建筑信息
        /// </summary>
        private void Setup(YardBuildingTypeSO buildingType, Vector2Int origin, YardBuildingTypeSO.Dir dir)
        {
            this.buildingType = buildingType;
            this.origin = origin;
            this.direction = dir;
        }

        /// <summary>
        /// 获取建筑占用的网格位置列表
        /// </summary>
        public List<Vector2Int> GetGridPositionList()
        {
            return buildingType.GetGridPositionList(origin, direction);
        }

        /// <summary>
        /// 摧毁建筑
        /// </summary>
        public void DestroySelf()
        {
            Destroy(gameObject);
        }

        /// <summary>
        /// 获取建筑类型
        /// </summary>
        public YardBuildingTypeSO GetBuildingType()
        {
            return buildingType;
        }

        /// <summary>
        /// 获取建筑起始位置
        /// </summary>
        public Vector2Int GetOrigin()
        {
            return origin;
        }

        /// <summary>
        /// 获取建筑方向
        /// </summary>
        public YardBuildingTypeSO.Dir GetDirection()
        {
            return direction;
        }

        public override string ToString()
        {
            return buildingType != null ? buildingType.buildingName : "Empty";
        }
    }
}

