using UnityEngine;
using System.Collections.Generic;

namespace YardSystem
{
    /// <summary>
    /// 等距网格地面渲染器
    /// 为整个院子网格创建地面瓦片（排除中心展台区域）
    /// </summary>
    public class YardGroundRenderer_Isometric : MonoBehaviour
    {
        [Header("依赖引用")]
        [SerializeField] private Grid grid;
        [SerializeField] private Sprite groundTileSprite;  // 🎨 地面瓦片Sprite（手动拖拽）
        
        [Header("网格配置")]
        [SerializeField] private int gridWidth = 25;
        [SerializeField] private int gridHeight = 21;
        
        [Header("视觉配置")]
        [SerializeField] private Color groundColor = new Color(0.85f, 0.85f, 0.85f, 0.3f);  // 半透明浅灰色
        [SerializeField] private int sortingOrder = -10000;  // 🔧 地面永远在最底层（建筑最低是-2100）
        [SerializeField] private string sortingLayerName = "Default";
        
        [Header("自动创建Sprite")]
        [SerializeField] private bool autoCreateSprite = true;  // 如果没有手动拖拽sprite，自动创建
        [SerializeField] private int spriteSize = 128;  // 自动创建的sprite尺寸（像素）
        [SerializeField] private float overlapFactor = 1.25f;  // 🔧 重叠系数（>1.0消除缝隙，1.25完全无缝）
        
        private GameObject groundParent;
        private List<GameObject> groundTiles = new List<GameObject>();

        void Start()
        {
            if (grid == null)
            {
                grid = FindObjectOfType<Grid>();
                if (grid == null)
                {
                    Debug.LogError("[YardGroundRenderer_Isometric] ❌ 未找到Grid组件！");
                    return;
                }
            }
            
            CreateGroundTiles();
        }

        /// <summary>
        /// 创建地面瓦片
        /// </summary>
        private void CreateGroundTiles()
        {
            Debug.Log("[YardGroundRenderer_Isometric] 开始创建地面瓦片...");
            
            // 创建父对象
            groundParent = new GameObject("GroundTiles");
            groundParent.transform.SetParent(transform);
            groundParent.transform.localPosition = Vector3.zero;
            
            // 获取或创建sprite
            Sprite tileSprite = GetGroundSprite();
            if (tileSprite == null)
            {
                Debug.LogError("[YardGroundRenderer_Isometric] ❌ 无法获取地面Sprite！");
                return;
            }
            
            int tilesCreated = 0;
            int tilesSkipped = 0;
            
            // 获取Grid和Sprite信息（用于日志）
            float cellSizeX = grid.cellSize.x;
            float cellSizeY = grid.cellSize.y;
            float spriteWidth = tileSprite.bounds.size.x;
            float spriteHeight = tileSprite.bounds.size.y;
            
            // 遍历整个网格
            for (int y = 0; y < gridHeight; y++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    // 检查是否在展台中心区域（排除）
                    if (YardShowcaseCenter.Instance != null && 
                        YardShowcaseCenter.Instance.IsInRestrictedArea(new Vector2Int(x, y)))
                    {
                        tilesSkipped++;
                        continue;
                    }

                    // 🆕 检查是否在NPC通道区域（排除）
                    if (YardNPCPathway.Instance != null && 
                        YardNPCPathway.Instance.IsInPathway(x, y))
                    {
                        tilesSkipped++;
                        continue;
                    }
                    
                    // 创建地面瓦片
                    CreateGroundTile(x, y, tileSprite);
                    tilesCreated++;
                }
            }
            
            Debug.Log($"[YardGroundRenderer_Isometric] ✅ 地面创建完成！");
            Debug.Log($"  - 创建瓦片: {tilesCreated}个");
            Debug.Log($"  - 跳过展台: {tilesSkipped}个");
            Debug.Log($"  - Grid Cell尺寸: {cellSizeX} × {cellSizeY}");
            Debug.Log($"  - Sprite Bounds: {spriteWidth:F3} × {spriteHeight:F3}");
            Debug.Log($"  - 缩放系数X: {cellSizeX / spriteWidth * overlapFactor:F3}");
            Debug.Log($"  - 缩放系数Y: {cellSizeY / spriteHeight * overlapFactor:F3}");
            Debug.Log($"  - 重叠因子: {overlapFactor} (消除缝隙)");
        }

        /// <summary>
        /// 创建单个地面瓦片（完全按照YardShowcaseCenter的方式）
        /// </summary>
        private void CreateGroundTile(int gridX, int gridY, Sprite sprite)
        {
            // 🎯 为每个格子创建一个SpriteRenderer
            GameObject tile = new GameObject($"GroundTile_{gridX}_{gridY}");
            tile.transform.SetParent(groundParent.transform);
            
            // 🎯 设置位置为格子中心
            Vector3 cellCenter = grid.GetCellCenterWorld(new Vector3Int(gridX, gridY, 0));
            tile.transform.position = cellCenter;
            
            // 🎯 添加SpriteRenderer
            SpriteRenderer sr = tile.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = groundColor;
            sr.sortingLayerName = sortingLayerName;
            sr.sortingOrder = sortingOrder;
            
            // 🎯 关键：设置Sprite大小以完全贴合格子（与YardShowcaseCenter完全一致）
            float cellSizeX = grid.cellSize.x;
            float cellSizeY = grid.cellSize.y;
            float spriteWidth = sprite.bounds.size.x;
            float spriteHeight = sprite.bounds.size.y;
            float scaleX = cellSizeX / spriteWidth * overlapFactor;  // 应用重叠系数消除缝隙
            float scaleY = cellSizeY / spriteHeight * overlapFactor;
            tile.transform.localScale = new Vector3(scaleX, scaleY, 1f);
            
            groundTiles.Add(tile);
        }

        /// <summary>
        /// 获取地面Sprite（手动拖拽 或 自动创建）
        /// </summary>
        private Sprite GetGroundSprite()
        {
            // 优先使用手动拖拽的sprite
            if (groundTileSprite != null)
            {
                Debug.Log("[YardGroundRenderer_Isometric] 使用手动拖拽的地面Sprite");
                return groundTileSprite;
            }
            
            // 如果没有手动拖拽且允许自动创建，则自动创建
            if (autoCreateSprite)
            {
                Debug.Log("[YardGroundRenderer_Isometric] 自动创建矩形地板Sprite...");
                return CreateRectangleGroundSprite(spriteSize);
            }
            
            return null;
        }

        /// <summary>
        /// 创建矩形地板Sprite（与YardShowcaseCenter的groundSprite一致）
        /// </summary>
        private Sprite CreateRectangleGroundSprite(int size)
        {
            // 创建一个纯白色矩形纹理
            Texture2D tex = new Texture2D(size, size);
            Color[] pixels = new Color[size * size];
            
            // 填充为纯白色
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = Color.white;
            }
            
            tex.SetPixels(pixels);
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            
            // 🎯 关键：PPU设置与sprite尺寸匹配，这样通过bounds计算的缩放才正确
            // 使用较低的PPU（如64），这样sprite.bounds会比较大，缩放计算会更精确
            float ppu = 64f;  // 降低PPU，让bounds更大，便于精确缩放
            
            Sprite sprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),  // 中心锚点
                ppu
            );
            
            float boundsX = sprite.bounds.size.x;
            float boundsY = sprite.bounds.size.y;
            Debug.Log($"[YardGroundRenderer_Isometric] ✅ 创建矩形地板Sprite");
            Debug.Log($"  - 尺寸: {size}x{size}px, PPU: {ppu}");
            Debug.Log($"  - Bounds: {boundsX:F3} x {boundsY:F3} 世界单位");
            return sprite;
        }

        /// <summary>
        /// 清除所有地面瓦片
        /// </summary>
        public void ClearGroundTiles()
        {
            foreach (var tile in groundTiles)
            {
                if (tile != null)
                {
                    Destroy(tile);
                }
            }
            groundTiles.Clear();
            
            if (groundParent != null)
            {
                Destroy(groundParent);
            }
            
            Debug.Log("[YardGroundRenderer_Isometric] 地面瓦片已清除");
        }

        /// <summary>
        /// 重新创建地面瓦片（调试用）
        /// </summary>
        [ContextMenu("重新创建地面")]
        public void RecreateGroundTiles()
        {
            ClearGroundTiles();
            CreateGroundTiles();
        }

        void OnDestroy()
        {
            ClearGroundTiles();
        }

#if UNITY_EDITOR
        /// <summary>
        /// Scene视图Gizmo：精确显示每个地面瓦片的真实尺寸（与YardShowcaseCenter一致）
        /// </summary>
        void OnDrawGizmos()
        {
            if (grid == null) return;
            
            // 获取Grid的cell size
            float cellSizeX = grid.cellSize.x;
            float cellSizeY = grid.cellSize.y;
            
            // 🎯 Gizmo尺寸应用重叠因子（与实际sprite缩放一致）
            Vector3 gizmoSize = new Vector3(
                cellSizeX * overlapFactor, 
                cellSizeY * overlapFactor, 
                0.1f
            );
            
            for (int y = 0; y < gridHeight; y++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    // 🎯 使用GetCellCenterWorld，与实际瓦片位置完全一致
                    Vector3 cellCenter = grid.GetCellCenterWorld(new Vector3Int(x, y, 0));
                    
                    // 检查是否在展台区域
                    bool isInShowcase = YardShowcaseCenter.Instance != null && 
                                       YardShowcaseCenter.Instance.IsInRestrictedArea(new Vector2Int(x, y));
                    
                    // 绿色=将创建地面，红色=跳过（展台）
                    Gizmos.color = isInShowcase ? new Color(1f, 0f, 0f, 0.08f) : new Color(0f, 1f, 0f, 0.03f);
                    
                    // 绘制矩形地板预览（精确模拟实际sprite）
                    Gizmos.DrawCube(cellCenter, gizmoSize);
                    
                    // 绘制边框（仅非展台区域）
                    if (!isInShowcase)
                    {
                        Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
                        Gizmos.DrawWireCube(cellCenter, gizmoSize);
                    }
                }
            }
        }
#endif
    }
}

