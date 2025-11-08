using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace YardSystem
{
    /// <summary>
    /// Tilemap网格高亮器
    /// 实时显示BuildingGhost占用的格子（绿色/红色）
    /// </summary>
    public class YardGridHighlighter_Tilemap : MonoBehaviour
    {
        [Header("高亮颜色")]
        [SerializeField] private Color validHighlightColor = new Color(0.5f, 1f, 0.5f, 0.4f);
        [SerializeField] private Color invalidHighlightColor = new Color(1f, 0.3f, 0.3f, 0.4f);

        [Header("引用")]
        [SerializeField] private Grid grid;
        [SerializeField] private Tilemap highlightTilemap;  // 🎯 专门用于高亮的Tilemap
        [SerializeField] private TileBase highlightTile;    // 🎯 高亮Tile

        private Dictionary<Vector2Int, Color> currentHighlights = new Dictionary<Vector2Int, Color>();
        private YardBuildingGhost_Tilemap ghost;

        private void Start()
        {
            Invoke("FindGhost", 0.2f);

            if (grid == null)
            {
                Debug.LogError("[GridHighlighter_Tilemap] ❌ Grid引用为空！");
            }

            if (highlightTilemap == null)
            {
                Debug.LogError("[GridHighlighter_Tilemap] ❌ highlightTilemap引用为空！需要创建专门的HighlightTilemap");
            }
            else
            {
                // 🎯 设置Tilemap的Sorting Order（在地面上方，建筑下方）
                TilemapRenderer tilemapRenderer = highlightTilemap.GetComponent<TilemapRenderer>();
                if (tilemapRenderer != null)
                {
                    tilemapRenderer.sortingOrder = -400;  // 在地面(-10000)和gridline(-500)上方，建筑下方
                    Debug.Log("[GridHighlighter_Tilemap] ✅ 设置Highlight Sorting Order = -400");
                }
            }

            // 🎯 创建默认Tile（如果没有）
            if (highlightTile == null)
            {
                highlightTile = ScriptableObject.CreateInstance<Tile>();
                ((Tile)highlightTile).sprite = CreateIsometricDiamondSprite();
                ((Tile)highlightTile).color = Color.white;
                Debug.Log("[GridHighlighter_Tilemap] ✅ 创建默认菱形Tile");
            }
        }

        private void FindGhost()
        {
            ghost = FindObjectOfType<YardBuildingGhost_Tilemap>();
            
            if (ghost == null)
            {
                Debug.LogError("[GridHighlighter_Tilemap] ❌ 未找到YardBuildingGhost_Tilemap！");
            }
            else
            {
                Debug.Log("[GridHighlighter_Tilemap] ✅ 找到YardBuildingGhost_Tilemap");
            }
        }

        private void LateUpdate()
        {

            if (ghost == null)
            {
                if (Time.frameCount % 120 == 0)
                {
                    ghost = FindObjectOfType<YardBuildingGhost_Tilemap>();
                    if (ghost != null)
                    {
                        Debug.Log("[GridHighlighter_Tilemap] ✅ 重新找到Ghost");
                    }
                }
                ClearHighlights();
                return;
            }

            if (!ghost.gameObject.activeInHierarchy)
            {
                ClearHighlights();
                return;
            }

           
            UpdateHighlights();
        }

        /// <summary>
        /// 更新高亮格子（使用Tilemap绘制，完美匹配Isometric）
        /// </summary>
        private void UpdateHighlights()
        {
            if (highlightTilemap == null) return;

            var building = YardGridBuildingSystem_Tilemap.Instance?.GetSelectedBuildingType();
            if (building == null)
            {
                ClearHighlights();
                return;
            }

            // 🎯 获取Grid位置
            Vector3Int gridPos;
            if (ghost.IsPrePlaced())
            {
                gridPos = ghost.GetPrePlacedGridPos();
            }
            else
            {
                gridPos = YardGridBuildingSystem_Tilemap.Instance.GetGridPositionFromInput();
            }

            var dir = YardGridBuildingSystem_Tilemap.Instance.GetCurrentDirection();

            // 🎯 获取建筑占用的所有格子
            List<Vector2Int> occupiedCells = building.GetGridPositionList(new Vector2Int(gridPos.x, gridPos.y), dir);

            // 🎯 Debug：输出所有格子
            if (Time.frameCount % 60 == 0)
            {
                string cellsStr = string.Join(", ", occupiedCells);
                Debug.Log($"[GridHighlighter_Tilemap] 📋 建筑:{building.DisplayName}, Size:{building.Width}×{building.Height}, Dir:{dir}, 格子列表({occupiedCells.Count}个): [{cellsStr}]");
            }

            // 🎯 检查是否可建造
            bool canBuild = YardGridBuildingSystem_Tilemap.Instance.CanBuildAt(gridPos, building, dir);
            
            // 🆕 检查是否包含禁建区域的格子
            bool touchesRestrictedArea = false;
            if (YardShowcaseCenter.Instance != null)
            {
                foreach (var cell in occupiedCells)
                {
                    if (YardShowcaseCenter.Instance.IsInRestrictedArea(cell))
                    {
                        touchesRestrictedArea = true;
                        break;
                    }
                }
            }
            
            Color highlightColor = canBuild ? validHighlightColor : invalidHighlightColor;
            
            // 🆕 如果碰到禁建区域，使用特殊颜色（深红色）
            if (touchesRestrictedArea)
            {
                highlightColor = new Color(0.5f, 0f, 0f, 0.8f); // 深红色，更明显的禁建标识
            }

            // 🎯 清除旧的高亮
            ClearHighlights();

            // 🎯 在Tilemap上绘制新的高亮（自动Isometric！）
            int drawnCount = 0;
            foreach (var cellPos2D in occupiedCells)
            {
                Vector3Int cellPos3D = new Vector3Int(cellPos2D.x, cellPos2D.y, 0);
                
                // 🎯 设置Tile
                highlightTilemap.SetTile(cellPos3D, highlightTile);
                
                // 🎯 设置颜色
                highlightTilemap.SetTileFlags(cellPos3D, TileFlags.None);  // 允许修改颜色
                highlightTilemap.SetColor(cellPos3D, highlightColor);
                
                currentHighlights[cellPos2D] = highlightColor;
                drawnCount++;
                
                if (Time.frameCount % 60 == 0)
                {
                    Debug.Log($"[GridHighlighter_Tilemap] 🖌️ 绘制Tile #{drawnCount}: Grid{cellPos3D}, Tile={highlightTile != null}, Color={highlightColor}");
                }
            }
            
            if (Time.frameCount % 60 == 0)
            {
                Debug.Log($"[GridHighlighter_Tilemap] ✅ 总共绘制了 {drawnCount} 个Tile");
            }

            // 🎯 Debug：输出第一个格子的世界坐标
            if (Time.frameCount % 60 == 0 && occupiedCells.Count > 0)
            {
                Vector3Int firstCell = new Vector3Int(occupiedCells[0].x, occupiedCells[0].y, 0);
                Vector3 cellWorld = grid.CellToWorld(firstCell);
                Vector3 cellCenter = grid.GetCellCenterWorld(firstCell);
                Vector3 highlightWorld = highlightTilemap.GetCellCenterWorld(firstCell);
                
                Debug.Log($"[GridHighlighter_Tilemap] 🎨 高亮: Grid{firstCell}, {occupiedCells.Count}格");
                Debug.Log($"[GridHighlighter_Tilemap] 📍 Grid.CellToWorld: {cellWorld}");
                Debug.Log($"[GridHighlighter_Tilemap] 📍 Grid.CellCenter: {cellCenter}");
                Debug.Log($"[GridHighlighter_Tilemap] 📍 HighlightTilemap.CellCenter: {highlightWorld}");
                Debug.Log($"[GridHighlighter_Tilemap] ⚠️ HighlightTilemap.Grid == Grid? {highlightTilemap.layoutGrid == grid}");
            }
        }


        /// <summary>
        /// 清除所有高亮（Tilemap版本）
        /// </summary>
        private void ClearHighlights()
        {
            if (highlightTilemap == null) return;

            int clearedCount = currentHighlights.Count;
            
            // 🎯 清除Tilemap上的所有Tile
            foreach (var kvp in currentHighlights)
            {
                Vector3Int pos = new Vector3Int(kvp.Key.x, kvp.Key.y, 0);
                highlightTilemap.SetTile(pos, null);
            }

            currentHighlights.Clear();
            
            if (Time.frameCount % 60 == 0 && clearedCount > 0)
            {
                Debug.Log($"[GridHighlighter_Tilemap] 🧹 清除了 {clearedCount} 个高亮Tile");
            }
        }

        /// <summary>
        /// 创建Isometric菱形Sprite（平滑）
        /// </summary>
        private Sprite CreateIsometricDiamondSprite()
        {
            // 🎯 创建菱形Texture（2:1比例，Isometric标准）
            // Grid Cell Size = (1, 0.5, 1)
            // 所以Sprite需要匹配：1单位宽 × 0.5单位高
            // PPU=128 → 1单位=128像素
            // 所以Sprite应该是：128×64像素
            int width = 128;
            int height = 64;
            Texture2D tex = new Texture2D(width, height);
            tex.filterMode = FilterMode.Bilinear;  // 平滑
            Color[] pixels = new Color[width * height];

            // 🎯 填充菱形（优化算法，平滑边缘）
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    // 标准化坐标（-1到1）
                    float dx = (x - width / 2f) / (width / 2f);
                    float dy = (y - height / 2f) / (height / 2f);
                    
                    // 菱形距离（曼哈顿距离）
                    float distance = Mathf.Abs(dx) + Mathf.Abs(dy);
                    
                    if (distance < 0.95f)
                    {
                        pixels[y * width + x] = Color.white;
                    }
                    else if (distance < 1.0f)
                    {
                        // 边缘抗锯齿
                        float alpha = 1.0f - (distance - 0.95f) / 0.05f;
                        pixels[y * width + x] = new Color(1, 1, 1, alpha);
                    }
                    else
                    {
                        pixels[y * width + x] = Color.clear;
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();

            // 🎯 转为Sprite（PPU必须匹配Grid的cellSize！）
            // Grid cellSize=(1, 0.5, 1) → 每个格子是1单位宽，0.5单位高
            // Sprite是128×64像素
            // PPU=128 → 1单位=128像素
            // 所以Sprite会占：128/128=1单位宽，64/128=0.5单位高 → 正好匹配一个格子！✅
            float pixelsPerUnit = 128f;
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
            
            Debug.Log($"[GridHighlighter_Tilemap] ✅ 创建Isometric菱形Sprite: size=({width},{height}), pivot=(0.5, 0.5), PPU={pixelsPerUnit}");
            Debug.Log($"[GridHighlighter_Tilemap]    Sprite世界大小=({width/pixelsPerUnit:F2}, {height/pixelsPerUnit:F2}), Grid cellSize=(1, 0.5)");
            
            return sprite;
        }

        private void OnDestroy()
        {
            ClearHighlights();
        }
    }
}

