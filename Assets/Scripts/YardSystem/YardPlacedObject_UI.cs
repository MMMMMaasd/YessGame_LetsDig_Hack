using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace YardSystem
{
    /// <summary>
    /// 院子中已放置的建筑对象（UI版本，CSV驱动）
    /// 使用UI Image而非Sprite，适合ScrollView
    /// </summary>
    public class YardPlacedObject_UI : MonoBehaviour
    {
        private YardBuildingConfig buildingConfig;
        private Vector2Int origin;
        private YardBuildingDir direction;

        [Header("UI组件")]
        public Image buildingImage;  // 建筑图片

        /// <summary>
        /// 设置建筑信息
        /// </summary>
        public void Setup(YardBuildingConfig buildingConfig, Vector2Int origin, YardBuildingDir dir)
        {
            this.buildingConfig = buildingConfig;
            this.origin = origin;
            this.direction = dir;

            // 设置图片
            if (buildingImage == null)
            {
                buildingImage = GetComponent<Image>();
            }

            if (buildingImage != null)
            {
                // 异步加载图标
                if (buildingConfig.icon != null)
                {
                    buildingImage.sprite = buildingConfig.icon;
                }
                else if (YardBuildingManager.Instance != null)
                {
                    YardBuildingManager.Instance.LoadBuildingIcon(buildingConfig, (sprite) =>
                    {
                        if (buildingImage != null && sprite != null)
                        {
                            buildingImage.sprite = sprite;
                        }
                    });
                }
            }
        }

        /// <summary>
        /// 获取建筑占用的网格位置列表
        /// </summary>
        public List<Vector2Int> GetGridPositionList()
        {
            return buildingConfig.GetGridPositionList(origin, direction);
        }

        /// <summary>
        /// 摧毁建筑
        /// </summary>
        public void DestroySelf()
        {
            Destroy(gameObject);
        }

        /// <summary>
        /// 获取建筑配置
        /// </summary>
        public YardBuildingConfig GetBuildingConfig()
        {
            return buildingConfig;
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
        public YardBuildingDir GetDirection()
        {
            return direction;
        }

        public override string ToString()
        {
            return buildingConfig != null ? buildingConfig.DisplayName : "Empty";
        }
    }
}


