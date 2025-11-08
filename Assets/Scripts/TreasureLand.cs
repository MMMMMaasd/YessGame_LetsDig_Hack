using System.Collections.Generic;
using UnityEngine;



public class TreasureLand : MonoBehaviour
{
    public string Name; // 地块名称
    public Sprite Illustration; // 地块插画
    public int Price; // 价格
    public int[,] GridLayout; // 地块格子分布，每个int代表格子类型（如挖掘次数）
    public List<TreasureInstance> Treasures; // 该地块包含的宝物实例列表
    public List<ItemInstance> Items; // 该地块包含的物品实例列表
    public string LandID; // 地块类型ID
    public int UniqueLandID; // 地块唯一ID，使用递增计数器
    public static int nextLandID = 0; // 静态计数器，确保每个地块都有唯一ID

    // 生成不同等级地块的格子分布（支持非正方形）
    public static int[,] GenerateGridLayout(string landID)
    {
        // 首先检查是否有自定义布局
        if (GameConfigManager.Instance != null)
        {
            var config = GameConfigManager.Instance.gameConfig.GetLandGradeConfig(landID);
            
            if (config != null && config.useCustomLayout)
            {
                var customLayoutArray = config.GetCustomLayout();
                if (customLayoutArray != null)
                {
                    // 使用自定义布局
                    return customLayoutArray;
                }
            }
        }
        
        int rows = 3, cols = 3;
        
        // 从GameConfigManager获取地块尺寸
        if (GameConfigManager.Instance != null)
        {
            var (configRows, configCols) = GameConfigManager.Instance.GetLandSize(landID);
            rows = configRows;
            cols = configCols;
        }

        // 注意：layout[x, y]，x为列，y为行
        int[,] layout = new int[cols, rows];
        
        // 获取默认挖掘层数
        int defaultLayers = GetDefaultLayers(landID);
        
        // 所有格子都使用相同的挖掘层数
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < cols; x++)
            {
                layout[x, y] = defaultLayers;
            }
        }
        
        return layout;
    }
    
    // 获取默认挖掘层数
    private static int GetDefaultLayers(string landID)
    {
        switch (landID)
        {
            case "land_D": return 1; // D级别：每格子都是1层
            case "land_C": return 2; // C级别：每格子都是2层
            case "land_B": return 3; // B级别：每格子都是3层
            case "land_A": return 4; // A级别：每格子都是4层
            case "land_S": return 5; // S级别：每格子都是5层
            case "land_SSS": return 6; // SSS级别：每格子都是6层
            default: return 1;
        }
    }

    // 宝物数量上限配置
    public static int GetMaxTreasureCount(string landID)
    {
        // 从GameConfigManager获取宝物数量
        if (GameConfigManager.Instance != null)
        {
            var config = GameConfigManager.Instance.gameConfig.GetLandGradeConfig(landID);
            if (config != null)
            {
                return config.maxObjectCount;
            }
        }
        
        // 使用默认配置
        switch (landID)
        {
            case "land_D": return 2;
            case "land_C": return 2;
            case "land_B": return 3;
            case "land_A": return 4;
            case "land_S": return 5;
            case "land_SSS": return 5;
            default: return 2;
        }
    }

    // 生成宝物（带概率，确保无重叠）
    // 2025-8-17：暂时弃用，现在采用BoardSpawner中的GenerateTreasuresFromConfig()方法，这是最新的从地块宝物配置List中抽取（含幸运值）的方法
    public void GenerateTreasures(TreasureDatabase db)
    {
        Treasures = new List<TreasureInstance>();
        int maxCount = GetMaxTreasureCount(LandID);
        int count = 1;
        // 概率决定实际宝物数量
        float[] prob = null;
        switch (LandID)
        {
            case "land_D": prob = new float[] {0.8f, 0.2f}; break;
            case "land_C": prob = new float[] {0.7f, 0.3f}; break;
            case "land_B": prob = new float[] {0.6f, 0.3f, 0.1f}; break;
            case "land_A": prob = new float[] {0.5f, 0.3f, 0.15f, 0.05f}; break;
            case "land_S": prob = new float[] {0.4f, 0.3f, 0.2f, 0.07f, 0.03f}; break;
            case "land_SSS": prob = new float[] {0.3f, 0.25f, 0.2f, 0.15f, 0.1f}; break;
            default: prob = new float[] {0.8f, 0.2f}; break;
        }
        float r = Random.value;
        float acc = 0f;
        for (int i = 0; i < prob.Length; i++)
        {
            acc += prob[i];
            if (r <= acc)
            {
                count = i + 1;
                break;
            }
        }
        count = Mathf.Min(count, maxCount);
        // 生成宝物，确保无重叠
        var occupied = new HashSet<Vector2Int>();
        for (int i = 0; i < count; i++)
        {
            var t = db.GetRandomTreasureInstance(LandID, this.GridLayout, occupied);
            if (t != null)
            {
                Treasures.Add(t);
                if (t.AbsoluteShape != null)
                {
                    foreach (var pos in t.AbsoluteShape)
                        occupied.Add(pos);
                }
            }
        }
    }

    public bool IsCellDug(int x, int y)
    {
        // 遍历所有格子，找到对应坐标的GridCell
        foreach (var cell in GameObject.FindObjectsOfType<GridCell>())
        {
            if (cell.LandRef == this && cell.X == x && cell.Y == y)
                return cell.IsDug;
        }
        return false;
    }
    
    // 检查地块是否被完全挖空
    public bool IsFullyDug()
    {
        int cols = GridLayout.GetLength(0);
        int rows = GridLayout.GetLength(1);
        
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < cols; x++)
            {
                if (!IsCellDug(x, y))
                {
                    return false;
                }
            }
        }
        return true;
    }
    
    // 检查是否还有未挖出的宝物
    public bool HasUndugTreasures()
    {
        if (Treasures == null) return false;
        
        foreach (var treasure in Treasures)
        {
            if (!treasure.IsDug)
            {
                return true;
            }
        }
        return false;
    }
    
    // 检查是否还有未挖出的物品
    public bool HasUndugItems()
    {
        if (Items == null) return false;
        
        foreach (var item in Items)
        {
            if (!item.IsDug)
            {
                return true;
            }
        }
        return false;
    }
    
    // 检查是否还有未挖出的宝物或物品
    public bool HasUndugTreasuresOrItems()
    {
        return HasUndugTreasures() || HasUndugItems();
    }
    
    // 获取指定位置的物品实例
    public ItemInstance GetItemAtPosition(int x, int y)
    {
        if (Items == null) return null;
        
        foreach (var item in Items)
        {
            if (!item.IsDug && item.AbsoluteShape != null)
            {
                foreach (var pos in item.AbsoluteShape)
                {
                    if (pos.x == x && pos.y == y)
                    {
                        return item;
                    }
                }
            }
        }
        return null;
    }

    /*
    public void GenerateCells(Sprite normalSprite, Sprite brokenSprite, Transform gridParent, float cellSize = 1.0f)
    {
        int cols = GridLayout.GetLength(0);
        int rows = GridLayout.GetLength(1);
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < cols; x++)
            {
                int digRequired = GridLayout[x, y];
                Vector3 pos = new Vector3(x * cellSize, -y * cellSize, 0);
                GridCell.CreateGridCell(digRequired, pos, gridParent, normalSprite, brokenSprite);
            }
        }
    }
    */
} 