using UnityEngine;

namespace Game2048System
{
    /// <summary>
    /// 2048方块状态（ScriptableObject）
    /// </summary>
    [CreateAssetMenu(fileName = "TileState2048", menuName = "Game2048/Tile State")]
    public class TileState2048 : ScriptableObject
    {
        [Header("数值")]
        public int number;              // 方块数字（2, 4, 8, 16...2048）
        
        [Header("显示模式")]
        public bool useImage = false;   // 是否使用图片模式（默认false使用数字）
        public Sprite tileSprite;       // 方块图片（当useImage=true时使用）
        
        [Header("颜色（数字模式）")]
        public Color backgroundColor;   // 背景颜色
        public Color textColor;         // 文字颜色
    }
}

