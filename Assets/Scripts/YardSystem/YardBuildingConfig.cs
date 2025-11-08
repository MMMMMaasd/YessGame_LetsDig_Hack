using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace YardSystem
{
    /// <summary>
    /// 院子建筑配置（从CSV/JSON加载）
    /// 业内标准：表驱动配置
    /// </summary>
    [Serializable]
    public class YardBuildingConfig
    {
        public int ID;
        public string Name;
        public string DisplayName;
        public string Description;
        public string Category;          // 🆕 分类：房屋类、植物类、水景类、家具类、雕像类、景观类、装饰类
        public int Width;
        public int Height;
        public string Rarity;            // 稀有度（中文）
        public int Value;
        public int VisitorBonus;
        public int BuildCost;
        public int RequiredItemID;
        public int RequiredItemCount;
        public string IconPath;
        
        // 🆕 模拟经营系统字段
        public string BuildingType;      // 建筑类型：Decoration, Garden, Structure, Functional, Special
        public float BaseAttraction;     // 基础吸引力
        public int MaxLevel;             // 最大等级
        public int UpgradeBaseCost;      // 升级基础成本
        public long UnlockNetWorth;      // 解锁所需身价
        public float RarityMultiplier;   // 稀有度倍率
        public long NetWorthValue;       // 🆕 建筑身价值（放置时增加玩家身价）

        // 运行时缓存
        [NonSerialized] public Sprite icon;

        /// <summary>
        /// 获取稀有度枚举
        /// </summary>
        public TreasureRarity GetRarity()
        {
            return Rarity switch
            {
                "凡品" => TreasureRarity.凡品,
                "下品" => TreasureRarity.下品,
                "中品" => TreasureRarity.中品,
                "上品" => TreasureRarity.上品,
                "极品" => TreasureRarity.极品,
                "仙品" => TreasureRarity.仙品,
                "完美" => TreasureRarity.完美,
                "先天" => TreasureRarity.先天,
                "至宝" => TreasureRarity.至宝,
                _ => TreasureRarity.凡品
            };
        }
        
        /// <summary>
        /// 🆕 获取建筑类型枚举
        /// </summary>
        public YardBuildingType GetBuildingType()
        {
            return BuildingType switch
            {
                "Viewing" => YardBuildingType.Viewing,
                "Decoration" => YardBuildingType.Decoration,
                "Functional" => YardBuildingType.Functional,
                "Cultural" => YardBuildingType.Cultural,
                "Natural" => YardBuildingType.Natural,
                _ => YardBuildingType.Decoration
            };
        }
        
        /// <summary>
        /// 🆕 计算指定等级的升级成本
        /// </summary>
        public int GetUpgradeCost(int currentLevel)
        {
            if (currentLevel >= MaxLevel) return 0;
            
            // 公式：UpgradeBaseCost × (Level^1.5) × RarityMultiplier
            float cost = UpgradeBaseCost * Mathf.Pow(currentLevel + 1, 1.5f) * RarityMultiplier;
            return Mathf.RoundToInt(cost);
        }
        
        /// <summary>
        /// 🆕 计算指定等级的吸引力
        /// </summary>
        public float GetAttractionAtLevel(int level)
        {
            // 公式：BaseAttraction × (1 + Level × 0.1) × RarityMultiplier
            return BaseAttraction * (1 + level * 0.1f) * RarityMultiplier;
        }
        
        /// <summary>
        /// 🆕 检查是否已解锁（基于玩家身价）
        /// </summary>
        public bool IsUnlocked(long playerNetWorth)
        {
            return playerNetWorth >= UnlockNetWorth;
        }

        /// <summary>
        /// 获取建筑占用的网格位置列表
        /// </summary>
        public List<Vector2Int> GetGridPositionList(Vector2Int offset, YardBuildingDir dir)
        {
            List<Vector2Int> gridPositionList = new List<Vector2Int>();
            
            int w = Width;
            int h = Height;
            
            // 旋转时宽高互换
            if (dir == YardBuildingDir.Left || dir == YardBuildingDir.Right)
            {
                w = Height;
                h = Width;
            }
            
            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++)
                {
                    gridPositionList.Add(offset + new Vector2Int(x, y));
                }
            }
            
            return gridPositionList;
        }

        /// <summary>
        /// 获取旋转角度（Isometric Z轴旋转）
        /// </summary>
        public int GetRotationAngle(YardBuildingDir dir)
        {
            // 🎯 Isometric旋转：每次90度，顺时针
            return dir switch
            {
                YardBuildingDir.Down => 0,      // 正面
                YardBuildingDir.Left => 90,     // 左侧
                YardBuildingDir.Up => 180,      // 背面
                YardBuildingDir.Right => 270,   // 右侧
                _ => 0
            };
        }

        /// <summary>
        /// 获取旋转偏移
        /// </summary>
        public Vector2Int GetRotationOffset(YardBuildingDir dir)
        {
            return dir switch
            {
                YardBuildingDir.Down => new Vector2Int(0, 0),
                YardBuildingDir.Left => new Vector2Int(0, Width),
                YardBuildingDir.Up => new Vector2Int(Width, Height),
                YardBuildingDir.Right => new Vector2Int(Height, 0),
                _ => Vector2Int.zero
            };
        }
    }

    /// <summary>
    /// 建筑类型枚举（模拟经营系统）
    /// </summary>
    public enum YardBuildingType
    {
        Viewing,      // 观赏类 - 高基础吸引力，稀有度加成低
        Decoration,   // 装饰类 - 中基础吸引力，稀有度加成高
        Functional,   // 功能类 - 低基础吸引力，升级成本低
        Cultural,     // 文化类 - 随等级增长吸引力高
        Natural       // 自然类 - 平衡型
    }
    
    /// <summary>
    /// 建筑方向枚举
    /// </summary>
    public enum YardBuildingDir
    {
        Down,
        Left,
        Up,
        Right,
    }

    /// <summary>
    /// 建筑方向辅助类
    /// </summary>
    public static class YardBuildingDirHelper
    {
        public static YardBuildingDir GetNextDir(YardBuildingDir dir)
        {
            return dir switch
            {
                YardBuildingDir.Down => YardBuildingDir.Left,
                YardBuildingDir.Left => YardBuildingDir.Up,
                YardBuildingDir.Up => YardBuildingDir.Right,
                YardBuildingDir.Right => YardBuildingDir.Down,
                _ => YardBuildingDir.Down
            };
        }
    }

    /// <summary>
    /// JSON包装类
    /// </summary>
    [Serializable]
    public class YardBuildingConfigWrapper
    {
        public List<YardBuildingConfig> Data;
    }
}

