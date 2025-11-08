using UnityEngine;

namespace Game2048System
{
    /// <summary>
    /// 2048游戏网格
    /// </summary>
    public class TileGrid2048 : MonoBehaviour
    {
        public TileRow2048[] rows { get; private set; }
        public TileCell2048[] cells { get; private set; }
        
        public int size => cells.Length;
        public int height => rows.Length;
        public int width => size / height;
        
        private void Awake()
        {
            rows = GetComponentsInChildren<TileRow2048>();
            cells = GetComponentsInChildren<TileCell2048>();
        }
        
        private void Start()
        {
            // 在Start中初始化坐标（确保Row的Awake已经完成）
            InitializeCoordinates();
        }
        
        /// <summary>
        /// 初始化每个cell的坐标
        /// </summary>
        public void InitializeCoordinates()
        {
            Debug.Log($"[TileGrid2048] 初始化坐标 - rows.Length:{rows?.Length}, cells.Length:{cells?.Length}");
            
            if (rows == null || rows.Length == 0)
            {
                Debug.LogError("[TileGrid2048] rows为空或长度为0！");
                return;
            }
            
            for (int y = 0; y < rows.Length; y++)
            {
                if (rows[y] == null)
                {
                    Debug.LogError($"[TileGrid2048] rows[{y}]为null！");
                    continue;
                }
                
                if (rows[y].cells == null)
                {
                    Debug.LogError($"[TileGrid2048] rows[{y}].cells为null！");
                    continue;
                }
                
                for (int x = 0; x < rows[y].cells.Length; x++)
                {
                    if (rows[y].cells[x] != null)
                    {
                        rows[y].cells[x].coordinates = new Vector2Int(x, y);
                        Debug.Log($"[TileGrid2048] Cell({x},{y}) 初始化完成");
                    }
                    else
                    {
                        Debug.LogError($"[TileGrid2048] rows[{y}].cells[{x}]为null！");
                    }
                }
            }
        }
        
        /// <summary>
        /// 获取随机空格子
        /// </summary>
        public TileCell2048 GetRandomEmptyCell()
        {
            if (cells == null || cells.Length == 0)
            {
                Debug.LogError("[TileGrid2048] cells为空！");
                return null;
            }
            
            int index = Random.Range(0, cells.Length);
            int startingIndex = index;
            
            Debug.Log($"[TileGrid2048] GetRandomEmptyCell - 开始索引:{index}, 总共{cells.Length}个格子");
            
            int loopCount = 0;
            while (cells[index].occupied)
            {
                loopCount++;
                if (loopCount > cells.Length)
                {
                    Debug.LogError("[TileGrid2048] GetRandomEmptyCell死循环！");
                    return null;
                }
                
                index++;
                
                if (index >= cells.Length)
                {
                    index = 0;
                }
                
                if (index == startingIndex)
                {
                    Debug.LogWarning("[TileGrid2048] 没有空格子了！");
                    return null; // 没有空格子了
                }
            }
            
            TileCell2048 emptyCell = cells[index];
            Debug.Log($"[TileGrid2048] 找到空格子 - 索引:{index}, 坐标:{emptyCell.coordinates}");
            
            return emptyCell;
        }
        
        /// <summary>
        /// 获取指定坐标的格子
        /// </summary>
        public TileCell2048 GetCell(int x, int y)
        {
            if (x >= 0 && x < width && y >= 0 && y < height)
            {
                return rows[y].cells[x];
            }
            return null;
        }
        
        /// <summary>
        /// 获取指定坐标的格子
        /// </summary>
        public TileCell2048 GetCell(Vector2Int coordinates)
        {
            return GetCell(coordinates.x, coordinates.y);
        }
        
        /// <summary>
        /// 获取相邻格子
        /// </summary>
        public TileCell2048 GetAdjacentCell(TileCell2048 cell, Vector2Int direction)
        {
            Vector2Int coordinates = cell.coordinates;
            coordinates.x += direction.x;
            coordinates.y += direction.y;
            return GetCell(coordinates);
        }
    }
}

