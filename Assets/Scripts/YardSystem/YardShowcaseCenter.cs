using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

namespace YardSystem
{
    /// <summary>
    /// 院子中心展台 - 固定的宝物展示区域
    /// 占据地图中心9x9格子，中间5x5是展台，外围一圈是NPC通道
    /// </summary>
    public class YardShowcaseCenter : MonoBehaviour, IPointerClickHandler
    {
        [Header("展台配置")]
        [Tooltip("院子Grid组件")]
        public Grid grid;
        
        [Tooltip("展台中心格子位置（例如：12, 10 表示地图中心）")]
        public Vector2Int centerGridPosition = new Vector2Int(12, 10);
        
        [Tooltip("展台大小（奇数，例如9表示9x9区域）")]
        public int showcaseSize = 9;
        
        [Tooltip("展台核心大小（奇数，例如5表示中间5x5是展台本体）")]
        public int showcaseCoreSize = 5;
        
        [Header("视觉设置")]
        [Tooltip("展台Sprite（显示在中心5x5区域，在地面上方）")]
        public Sprite showcaseSprite;
        
        [Tooltip("地面/路Sprite（显示在每个格子）")]
        public Sprite groundSprite;
        
        [Tooltip("展台Sprite缩放倍数（1.0=自动适配，保持宽高比；>1.0=放大，<1.0=缩小）")]
        [Range(0.1f, 3.0f)]
        public float showcaseScale = 1.0f;
        
        [Tooltip("展台Sprite位置偏移（用于微调位置，X正值=右移，Y正值=上移）")]
        public Vector2 showcaseOffset = Vector2.zero;
        
        [Header("场景配置")]
        [Tooltip("展览界面场景名字")]
        public string showcaseSceneName = "展览界面";
        
        [Tooltip("当前院子场景名字（用于返回）")]
        public string yardSceneName = "院子界面";
        
        private SpriteRenderer showcaseSpriteRenderer;
        private BoxCollider2D clickCollider;
        private GameObject groundTilesContainer;  // 地面格子容器
        
        public static YardShowcaseCenter Instance { get; private set; }
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private void Start()
        {
            SetupShowcase();
        }
        
        /// <summary>
        /// 设置展台
        /// </summary>
        private void SetupShowcase()
        {
            if (grid == null)
            {
                grid = FindObjectOfType<Grid>();
                if (grid == null)
                {
                    Debug.LogError("[ShowcaseCenter] 未找到Grid组件！");
                    return;
                }
            }
            
            // 🎯 设置展台位置（世界坐标）
            Vector3 centerWorldPos = grid.GetCellCenterWorld(new Vector3Int(centerGridPosition.x, centerGridPosition.y, 0));
            transform.position = centerWorldPos;
            
            float cellSizeX = grid.cellSize.x;
            float cellSizeY = grid.cellSize.y;
            
            // 🎯 1. 创建地面格子容器
            if (groundTilesContainer == null)
            {
                groundTilesContainer = new GameObject("GroundTiles");
                groundTilesContainer.transform.SetParent(transform);
                groundTilesContainer.transform.localPosition = Vector3.zero;
            }
            
            // 🎯 2. 为九宫格的每个格子创建地面Sprite
            if (groundSprite != null)
            {
                int groundTileCount = 0;
                for (int x = GetMinX(); x <= GetMaxX(); x++)
                {
                    for (int y = GetMinY(); y <= GetMaxY(); y++)
                    {
                        // 为每个格子创建一个SpriteRenderer
                        GameObject groundTile = new GameObject($"GroundTile_{x}_{y}");
                        groundTile.transform.SetParent(groundTilesContainer.transform);
                        
                        // 设置位置为格子中心
                        Vector3 cellCenter = grid.GetCellCenterWorld(new Vector3Int(x, y, 0));
                        groundTile.transform.position = cellCenter;
                        
                        // 添加SpriteRenderer
                        SpriteRenderer sr = groundTile.AddComponent<SpriteRenderer>();
                        sr.sprite = groundSprite;
                        sr.sortingLayerName = "Default";
                        sr.sortingOrder = -1;  // 地面在最下方
                        
                        // 设置Sprite大小以完全贴合格子
                        float spriteWidth = groundSprite.bounds.size.x;
                        float spriteHeight = groundSprite.bounds.size.y;
                        float scaleX = cellSizeX / spriteWidth;
                        float scaleY = cellSizeY / spriteHeight;
                        groundTile.transform.localScale = new Vector3(scaleX, scaleY, 1f);
                        
                        groundTileCount++;
                    }
                }
                Debug.Log($"[ShowcaseCenter] ✅ 创建了{groundTileCount}个地面格子");
            }
            
            // 🎯 3. 创建中心5x5展台Sprite（在地面上方）
            if (showcaseSprite != null)
            {
                // 如果已有SpriteRenderer，移除它（因为我们要重新创建）
                if (showcaseSpriteRenderer != null)
                {
                    Destroy(showcaseSpriteRenderer);
                }
                
                // 创建一个子对象用于展台
                GameObject showcaseObj = new GameObject("ShowcaseDisplay");
                showcaseObj.transform.SetParent(transform);
                
                showcaseSpriteRenderer = showcaseObj.AddComponent<SpriteRenderer>();
                showcaseSpriteRenderer.sprite = showcaseSprite;
                showcaseSpriteRenderer.sortingLayerName = "Default";
                showcaseSpriteRenderer.sortingOrder = 1;  // 展台在地面上方
                
                // 🎯 保持宽高比的缩放（不拉伸）
                float targetWidth = cellSizeX * showcaseCoreSize;
                float targetHeight = cellSizeY * showcaseCoreSize;
                
                float spriteWidth = showcaseSprite.bounds.size.x;
                float spriteHeight = showcaseSprite.bounds.size.y;
                float scaleX = targetWidth / spriteWidth;
                float scaleY = targetHeight / spriteHeight;
                
                // ✅ 取最小值以保持宽高比（不拉伸变形）
                float uniformScale = Mathf.Min(scaleX, scaleY) * showcaseScale;
                showcaseObj.transform.localScale = new Vector3(uniformScale, uniformScale, 1f);
                
                // 🎯 应用位置偏移（让图片居中）
                // 计算 Sprite 的实际渲染大小
                float actualSpriteWidth = spriteWidth * uniformScale;
                float actualSpriteHeight = spriteHeight * uniformScale;
                
                // 计算 Sprite 的 pivot 偏移（如果 pivot 不在中心）
                Vector2 pivotOffset = new Vector2(
                    (0.5f - showcaseSprite.pivot.x / showcaseSprite.rect.width) * actualSpriteWidth,
                    (0.5f - showcaseSprite.pivot.y / showcaseSprite.rect.height) * actualSpriteHeight
                );
                
                // 应用用户自定义偏移 + pivot 自动纠正
                showcaseObj.transform.localPosition = new Vector3(
                    showcaseOffset.x + pivotOffset.x,
                    showcaseOffset.y + pivotOffset.y,
                    0f
                );
                
                Debug.Log($"[ShowcaseCenter] ✅ 创建展台Sprite，保持宽高比缩放 (scale={uniformScale:F2})");
                Debug.Log($"[ShowcaseCenter]    Sprite Pivot: ({showcaseSprite.pivot.x}/{showcaseSprite.rect.width}, {showcaseSprite.pivot.y}/{showcaseSprite.rect.height})");
                Debug.Log($"[ShowcaseCenter]    Pivot 偏移: ({pivotOffset.x:F2}, {pivotOffset.y:F2})");
                Debug.Log($"[ShowcaseCenter]    最终位置: ({showcaseObj.transform.localPosition.x:F2}, {showcaseObj.transform.localPosition.y:F2})");
            }
            
            // 🎯 4. 添加BoxCollider2D用于点击检测（只在5x5展台区域）
            clickCollider = GetComponent<BoxCollider2D>();
            if (clickCollider == null)
            {
                clickCollider = gameObject.AddComponent<BoxCollider2D>();
            }
            
            // ✅ Collider只覆盖中心5x5展台区域（不包括外围的路）
            float colliderWidth = cellSizeX * showcaseCoreSize;   // 5x5展台本体
            float colliderHeight = cellSizeY * showcaseCoreSize;  // 5x5展台本体
            clickCollider.size = new Vector2(colliderWidth, colliderHeight);
            clickCollider.offset = Vector2.zero;
            
            Debug.Log($"[ShowcaseCenter] ✅ 展台已设置");
            Debug.Log($"  - 中心位置: Grid({centerGridPosition.x}, {centerGridPosition.y})");
            Debug.Log($"  - 世界坐标: {centerWorldPos}");
            Debug.Log($"  - 9x9禁建区域: ({GetMinX()}, {GetMinY()}) 到 ({GetMaxX()}, {GetMaxY()})");
            Debug.Log($"  - 5x5展台区域: ({GetCoreMinX()}, {GetCoreMinY()}) 到 ({GetCoreMaxX()}, {GetCoreMaxY()})");
            Debug.Log($"  - 可点击区域: 仅5x5展台本体（外围路不可点击）");
        }
        
        /// <summary>
        /// 点击展台
        /// </summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            Debug.Log($"╔════════════════════════════════════════╗");
            Debug.Log($"║  点击宝物展台                           ║");
            Debug.Log($"╚════════════════════════════════════════╝");
            
            // 🎯 打开宝物展览界面
            OpenTreasureShowcase();
        }
        
        /// <summary>
        /// 打开宝物展览界面（LoadScene）
        /// </summary>
        private void OpenTreasureShowcase()
        {
            // 🎯 记录当前场景，用于返回
            string currentScene = string.IsNullOrEmpty(yardSceneName) ? SceneManager.GetActiveScene().name : yardSceneName;
            YardSceneTracker.RecordCurrentScene(currentScene);
            
            Debug.Log($"╔════════════════════════════════════════╗");
            Debug.Log($"║  从院子跳转到展览界面                   ║");
            Debug.Log($"║  当前场景: {currentScene.PadRight(26)}║");
            Debug.Log($"║  目标场景: {showcaseSceneName.PadRight(26)}║");
            Debug.Log($"╚════════════════════════════════════════╝");
            
            // 🔥🔥🔥 关键：在切换场景之前，手动保存NPC状态！
            // 这确保了"生活还在继续"的商业化体验
            if (YardNPCStateManager.Instance != null)
            {
                Debug.Log($"[ShowcaseCenter] 🔥 切换场景前手动保存NPC状态（确保商业化体验）");
                YardNPCStateManager.Instance.SaveAllNPCStates();
            }
            else
            {
                Debug.LogWarning($"[ShowcaseCenter] ⚠️ YardNPCStateManager.Instance为null，无法保存NPC状态！");
            }
            
            // 🎯 LoadScene到展览界面
            SceneManager.LoadScene(showcaseSceneName);
        }
        
        /// <summary>
        /// 检查某个格子是否在禁建区域（9x9）
        /// </summary>
        public bool IsInRestrictedArea(Vector2Int gridPos)
        {
            return gridPos.x >= GetMinX() && gridPos.x <= GetMaxX() &&
                   gridPos.y >= GetMinY() && gridPos.y <= GetMaxY();
        }
        
        /// <summary>
        /// 检查某个格子是否在展台核心区域（5x5）
        /// </summary>
        public bool IsInShowcaseCore(Vector2Int gridPos)
        {
            return gridPos.x >= GetCoreMinX() && gridPos.x <= GetCoreMaxX() &&
                   gridPos.y >= GetCoreMinY() && gridPos.y <= GetCoreMaxY();
        }
        
        /// <summary>
        /// 检查某个格子是否在NPC通道（外围一圈）
        /// </summary>
        public bool IsInNPCPath(Vector2Int gridPos)
        {
            return IsInRestrictedArea(gridPos) && !IsInShowcaseCore(gridPos);
        }
        
        // ===== 辅助方法：计算区域边界 =====
        
        public int GetMinX() => centerGridPosition.x - showcaseSize / 2;
        public int GetMaxX() => centerGridPosition.x + showcaseSize / 2;
        public int GetMinY() => centerGridPosition.y - showcaseSize / 2;
        public int GetMaxY() => centerGridPosition.y + showcaseSize / 2;
        
        public int GetCoreMinX() => centerGridPosition.x - showcaseCoreSize / 2;
        public int GetCoreMaxX() => centerGridPosition.x + showcaseCoreSize / 2;
        public int GetCoreMinY() => centerGridPosition.y - showcaseCoreSize / 2;
        public int GetCoreMaxY() => centerGridPosition.y + showcaseCoreSize / 2;
        
        /// <summary>
        /// 获取所有禁建区域的格子列表
        /// </summary>
        public Vector2Int[] GetAllRestrictedCells()
        {
            int count = showcaseSize * showcaseSize;
            Vector2Int[] cells = new Vector2Int[count];
            int index = 0;
            
            for (int x = GetMinX(); x <= GetMaxX(); x++)
            {
                for (int y = GetMinY(); y <= GetMaxY(); y++)
                {
                    cells[index++] = new Vector2Int(x, y);
                }
            }
            
            return cells;
        }
        
        // ===== Editor调试：在Scene视图中显示区域 =====
        
        private void OnDrawGizmos()
        {
            if (grid == null) return;
            
            // 🎯 绘制9x9禁建区域（红色）
            Gizmos.color = new Color(1f, 0f, 0f, 0.3f);
            Vector3 minPos = grid.GetCellCenterWorld(new Vector3Int(GetMinX(), GetMinY(), 0));
            Vector3 maxPos = grid.GetCellCenterWorld(new Vector3Int(GetMaxX(), GetMaxY(), 0));
            Vector3 restrictedCenter = (minPos + maxPos) / 2f;
            Vector3 restrictedSize = new Vector3(
                (GetMaxX() - GetMinX() + 1) * grid.cellSize.x,
                (GetMaxY() - GetMinY() + 1) * grid.cellSize.y,
                0.1f
            );
            Gizmos.DrawCube(restrictedCenter, restrictedSize);
            
            // 🎯 绘制5x5展台区域（蓝色半透明填充）
            Gizmos.color = new Color(0f, 0f, 1f, 0.5f);
            Vector3 coreMinPos = grid.GetCellCenterWorld(new Vector3Int(GetCoreMinX(), GetCoreMinY(), 0));
            Vector3 coreMaxPos = grid.GetCellCenterWorld(new Vector3Int(GetCoreMaxX(), GetCoreMaxY(), 0));
            Vector3 coreCenter = (coreMinPos + coreMaxPos) / 2f;
            Vector3 coreSize = new Vector3(
                (GetCoreMaxX() - GetCoreMinX() + 1) * grid.cellSize.x,
                (GetCoreMaxY() - GetCoreMinY() + 1) * grid.cellSize.y,
                0.1f
            );
            Gizmos.DrawCube(coreCenter, coreSize);
            
            // 🎯 绘制可点击区域边框（黄色，强调这是可点击的）
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(coreCenter, coreSize);
            
            // 🎯 绘制NPC通道（绿色线框）
            Gizmos.color = Color.green;
            for (int x = GetMinX(); x <= GetMaxX(); x++)
            {
                for (int y = GetMinY(); y <= GetMaxY(); y++)
                {
                    Vector2Int gridPos = new Vector2Int(x, y);
                    if (IsInNPCPath(gridPos))
                    {
                        Vector3 cellCenter = grid.GetCellCenterWorld(new Vector3Int(x, y, 0));
                        Gizmos.DrawWireCube(cellCenter, new Vector3(grid.cellSize.x * 0.8f, grid.cellSize.y * 0.8f, 0.1f));
                    }
                }
            }
        }
    }
}

