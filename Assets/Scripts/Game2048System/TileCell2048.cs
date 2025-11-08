using UnityEngine;

namespace Game2048System
{
    /// <summary>
    /// 2048游戏格子
    /// </summary>
    public class TileCell2048 : MonoBehaviour
    {
        public Vector2Int coordinates { get; set; }
        
        public Tile2048 tile { get; set; }
        
        public bool empty => tile == null;
        
        public bool occupied => tile != null;
    }
}

