using System.Collections.Generic;
using UnityEngine;

namespace YardSystem
{
    /// <summary>
    /// 院子建筑类型定义（ScriptableObject）
    /// 用于配置每种建筑的属性、尺寸、预制体等
    /// </summary>
    [CreateAssetMenu(fileName = "YardBuilding_", menuName = "挖宝乐/院子建筑类型")]
    public class YardBuildingTypeSO : ScriptableObject
    {
        public enum Dir
        {
            Down,
            Left,
            Up,
            Right,
        }

        [Header("基础信息")]
        public int buildingID;
        public string buildingName;
        [TextArea(3, 5)]
        public string description;

        [Header("网格尺寸")]
        [Tooltip("建筑宽度（格子数）")]
        public int width = 1;
        [Tooltip("建筑高度（格子数）")]
        public int height = 1;

        [Header("预制体")]
        [Tooltip("建筑实体预制体")]
        public Transform prefab;
        [Tooltip("建筑预览预制体（用于拖拽时显示）")]
        public Transform visualPrefab;

        [Header("属性")]
        public TreasureRarity rarity = TreasureRarity.凡品;
        [Tooltip("建筑价值/收益")]
        public int value;
        [Tooltip("访客加成")]
        public int visitorBonus;
        [Tooltip("建造所需金币")]
        public int buildCost;
        [Tooltip("建造所需物品ID（0表示不需要）")]
        public int requiredItemID;
        [Tooltip("建造所需物品数量")]
        public int requiredItemCount;

        [Header("图标")]
        public Sprite icon;

        /// <summary>
        /// 获取下一个旋转方向
        /// </summary>
        public static Dir GetNextDir(Dir dir)
        {
            switch (dir)
            {
                default:
                case Dir.Down: return Dir.Left;
                case Dir.Left: return Dir.Up;
                case Dir.Up: return Dir.Right;
                case Dir.Right: return Dir.Down;
            }
        }

        /// <summary>
        /// 获取旋转角度
        /// </summary>
        public int GetRotationAngle(Dir dir)
        {
            switch (dir)
            {
                default:
                case Dir.Down: return 0;
                case Dir.Left: return 90;
                case Dir.Up: return 180;
                case Dir.Right: return 270;
            }
        }

        /// <summary>
        /// 获取旋转偏移
        /// </summary>
        public Vector2Int GetRotationOffset(Dir dir)
        {
            switch (dir)
            {
                default:
                case Dir.Down: return new Vector2Int(0, 0);
                case Dir.Left: return new Vector2Int(0, width);
                case Dir.Up: return new Vector2Int(width, height);
                case Dir.Right: return new Vector2Int(height, 0);
            }
        }

        /// <summary>
        /// 获取建筑占用的网格位置列表
        /// </summary>
        public List<Vector2Int> GetGridPositionList(Vector2Int offset, Dir dir)
        {
            List<Vector2Int> gridPositionList = new List<Vector2Int>();
            switch (dir)
            {
                default:
                case Dir.Down:
                case Dir.Up:
                    for (int x = 0; x < width; x++)
                    {
                        for (int y = 0; y < height; y++)
                        {
                            gridPositionList.Add(offset + new Vector2Int(x, y));
                        }
                    }
                    break;
                case Dir.Left:
                case Dir.Right:
                    for (int x = 0; x < height; x++)
                    {
                        for (int y = 0; y < width; y++)
                        {
                            gridPositionList.Add(offset + new Vector2Int(x, y));
                        }
                    }
                    break;
            }
            return gridPositionList;
        }
    }
}

