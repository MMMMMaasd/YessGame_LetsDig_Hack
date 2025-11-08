using UnityEngine;

namespace Game2048System
{
    /// <summary>
    /// 2048游戏一行格子
    /// </summary>
    public class TileRow2048 : MonoBehaviour
    {
        public TileCell2048[] cells { get; private set; }
        
        private void Awake()
        {
            cells = GetComponentsInChildren<TileCell2048>();
        }
    }
}

