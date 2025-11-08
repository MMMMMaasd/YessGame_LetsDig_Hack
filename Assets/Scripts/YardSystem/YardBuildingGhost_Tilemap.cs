using UnityEngine;
using UnityEngine.Tilemaps;

namespace YardSystem
{
    /// <summary>
    /// 院子建筑预览（Tilemap版本）
    /// 使用SpriteRenderer，跟随鼠标，Isometric坐标
    /// </summary>
    public class YardBuildingGhost_Tilemap : MonoBehaviour
    {
        [Header("预览颜色")]
        [SerializeField] private Color validColor = new Color(0.5f, 1f, 0.5f, 0.7f);
        [SerializeField] private Color invalidColor = new Color(1f, 0.3f, 0.3f, 0.7f);
        [SerializeField] private Color prePlacedColor = new Color(0.3f, 0.8f, 1f, 0.8f);

        [Header("引用")]
        [SerializeField] private Grid grid;
        [SerializeField] private Camera mainCamera;

        private SpriteRenderer spriteRenderer;
        private bool isActive = false;
        private bool isPrePlaced = false;
        private Vector3Int prePlacedGridPos;
        private float lastPrePlaceTime = 0f;

        private void Start()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null)
            {
                spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            }
            
            // 🎯 设置Ghost的Sorting Order（在所有建筑和高亮之上）
            spriteRenderer.sortingLayerName = "Default";
            spriteRenderer.sortingOrder = 100;  // 在地面、gridline、highlight、building之上
            Debug.Log("[YardBuildingGhost_Tilemap] ✅ 设置Ghost Sorting Order = 100");

            if (mainCamera == null)
            {
                mainCamera = Camera.main;
            }
            
            if (grid == null)
            {
                grid = FindObjectOfType<Grid>();
            }

            if (grid != null)
            {
                Debug.Log($"[GhostTilemap] ✅ Grid: cellSize={grid.cellSize}, layout={grid.cellLayout}");
            }
            else
            {
                Debug.LogError("[GhostTilemap] ❌ 未找到Grid！");
            }

            // 初始隐藏
            gameObject.SetActive(false);

            // 订阅事件
            if (YardGridBuildingSystem_Tilemap.Instance != null)
            {
                YardGridBuildingSystem_Tilemap.Instance.OnSelectedChanged += OnSelectedChanged;
                Debug.Log("[GhostTilemap] ✅ 初始化完成");
            }
            
            // 🎯 检查Sprite Pivot
            if (spriteRenderer.sprite != null)
            {
                Debug.Log($"[GhostTilemap] 📍 Sprite Pivot: {spriteRenderer.sprite.pivot}, Bounds: {spriteRenderer.sprite.bounds.size}");
            }
        }

        private void OnDestroy()
        {
            if (YardGridBuildingSystem_Tilemap.Instance != null)
            {
                YardGridBuildingSystem_Tilemap.Instance.OnSelectedChanged -= OnSelectedChanged;
            }
        }

        private void OnSelectedChanged(object sender, System.EventArgs e)
        {
            RefreshVisual();
        }

        private void LateUpdate()
        {
            if (!isActive) return;

            // 预放置状态：固定不动
            if (isPrePlaced)
            {
                spriteRenderer.color = prePlacedColor;
                return;
            }

            // 跟随鼠标/手指
            FollowInput();
            UpdateColor();
        }

        /// <summary>
        /// 跟随输入（对齐到格子中心，补偿Sprite Pivot）
        /// </summary>
        private void FollowInput()
        {
            Vector3Int gridPos = YardGridBuildingSystem_Tilemap.Instance.GetGridPositionFromInput();
            
            // 🎯 使用GetCellCenterWorld获取格子中心（Isometric自动处理）
            Vector3 cellCenter = grid.GetCellCenterWorld(gridPos);
            cellCenter.z = 0;

            // 🎯 对于多格建筑，计算真正的视觉中心
            var building = YardGridBuildingSystem_Tilemap.Instance.GetSelectedBuildingType();
            if (building != null && (building.Width > 1 || building.Height > 1))
            {
                // 🎯 获取4个角格子的中心点
                Vector3 pos1 = grid.GetCellCenterWorld(new Vector3Int(gridPos.x, gridPos.y, 0));
                Vector3 pos2 = grid.GetCellCenterWorld(new Vector3Int(gridPos.x + building.Width - 1, gridPos.y, 0));
                Vector3 pos3 = grid.GetCellCenterWorld(new Vector3Int(gridPos.x, gridPos.y + building.Height - 1, 0));
                Vector3 pos4 = grid.GetCellCenterWorld(new Vector3Int(gridPos.x + building.Width - 1, gridPos.y + building.Height - 1, 0));
                
                // 🎯 计算4个角的平均位置（真正的中心）
                Vector3 buildingCenterWorld = (pos1 + pos2 + pos3 + pos4) / 4f;
                buildingCenterWorld.z = 0;
                
                // 🎯 微调：向左上偏移，补偿isometric视觉
                buildingCenterWorld.x -= 0.125f;  // 向左微调
                buildingCenterWorld.y += 0.125f;  // 向上微调
                
                transform.position = buildingCenterWorld;
                
                if (Time.frameCount % 60 == 0)
                {
                    Debug.Log($"[GhostTilemap] 📍 Ghost位置: Grid{gridPos}, Size:{building.Width}×{building.Height}");
                    Debug.Log($"[GhostTilemap]    4个角: pos1={pos1}, pos2={pos2}");
                    Debug.Log($"[GhostTilemap]    4个角: pos3={pos3}, pos4={pos4}");
                    Debug.Log($"[GhostTilemap]    4角平均中心: {buildingCenterWorld}");
                    
                    // 🎯 对比：左下角格子的中心
                    Vector3 firstCellCenter = grid.GetCellCenterWorld(gridPos);
                    Debug.Log($"[GhostTilemap]    左下角格子中心: {firstCellCenter}");
                    Debug.Log($"[GhostTilemap]    偏移量: {buildingCenterWorld - firstCellCenter}");
                }
            }
            else
            {
                // 1×1建筑直接使用格子中心
                transform.position = cellCenter;
                
                if (Time.frameCount % 60 == 0)
                {
                    Debug.Log($"[GhostTilemap] 📍 Ghost位置: Grid{gridPos} → CellCenter{cellCenter}");
                }
            }
        }
        
        /// <summary>
        /// 补偿Sprite的Pivot偏移，让Ghost"踩"在格子上
        /// 直接使用格子中心，不做额外偏移
        /// </summary>
        private Vector3 CompensateSpritePivot(Vector3 targetPosition)
        {
            // 🎯 直接返回格子中心位置，不做Pivot补偿
            // Sprite应该设置为底部中心Pivot，或者我们接受默认位置
            return targetPosition;
        }

        /// <summary>
        /// 更新颜色
        /// </summary>
        private void UpdateColor()
        {
            Vector3Int gridPos = YardGridBuildingSystem_Tilemap.Instance.GetGridPositionFromInput();
            var building = YardGridBuildingSystem_Tilemap.Instance.GetSelectedBuildingType();
            var dir = YardGridBuildingSystem_Tilemap.Instance.GetCurrentDirection();

            if (building != null)
            {
                bool canBuild = YardGridBuildingSystem_Tilemap.Instance.CanBuildAt(gridPos, building, dir);
                spriteRenderer.color = canBuild ? validColor : invalidColor;
            }
        }

        /// <summary>
        /// 尝试预放置
        /// </summary>
        public void TryPrePlace()
        {
            if (isPrePlaced) return;

            Vector3Int gridPos = YardGridBuildingSystem_Tilemap.Instance.GetGridPositionFromInput();
            var building = YardGridBuildingSystem_Tilemap.Instance.GetSelectedBuildingType();
            var dir = YardGridBuildingSystem_Tilemap.Instance.GetCurrentDirection();

            if (building != null && YardGridBuildingSystem_Tilemap.Instance.CanBuildAt(gridPos, building, dir))
            {
                isPrePlaced = true;
                prePlacedGridPos = gridPos;
                lastPrePlaceTime = Time.time;

                Debug.Log($"[GhostTilemap] 📍 预放置成功！Grid({gridPos.x},{gridPos.y})");
            }
            else
            {
                Debug.Log("[GhostTilemap] ❌ 不能预放置：有红色格子");
            }
        }

        /// <summary>
        /// 确认放置
        /// </summary>
        public void ConfirmPlacement()
        {
            if (!isPrePlaced) return;

            var building = YardGridBuildingSystem_Tilemap.Instance.GetSelectedBuildingType();
            var dir = YardGridBuildingSystem_Tilemap.Instance.GetCurrentDirection();

            if (building != null && YardGridBuildingSystem_Tilemap.Instance.CanBuildAt(prePlacedGridPos, building, dir))
            {
                // 🎯 如果是移动模式，使用保存的等级；否则使用默认等级1
                int levelToUse = 1;
                if (YardGridBuildingSystem_Tilemap.Instance != null)
                {
                    // 通过反射获取movingBuildingLevel
                    var field = typeof(YardGridBuildingSystem_Tilemap).GetField("movingBuildingLevel", 
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    if (field != null)
                    {
                        levelToUse = (int)field.GetValue(YardGridBuildingSystem_Tilemap.Instance);
                    }
                }
                
                YardGridBuildingSystem_Tilemap.Instance.PlaceBuilding(prePlacedGridPos, building, dir, levelToUse);
                isPrePlaced = false;
                Debug.Log($"[GhostTilemap] ✅ 确认放置成功！等级: {levelToUse}");
            }
        }

        /// <summary>
        /// 取消预放置
        /// </summary>
        public void CancelPrePlacement()
        {
            isPrePlaced = false;
            Debug.Log("[GhostTilemap] ❌ 取消预放置");
        }

        /// <summary>
        /// 旋转（预放置状态）
        /// </summary>
        public void RotatePrePlaced()
        {
            if (!isPrePlaced) return;

            YardGridBuildingSystem_Tilemap.Instance?.RotateBuilding();

            var building = YardGridBuildingSystem_Tilemap.Instance.GetSelectedBuildingType();
            var newDir = YardGridBuildingSystem_Tilemap.Instance.GetCurrentDirection();

            if (building != null)
            {
                // 更新旋转
                transform.rotation = Quaternion.Euler(0, 0, -building.GetRotationAngle(newDir));

                // 检查是否可建造
                bool canBuild = YardGridBuildingSystem_Tilemap.Instance.CanBuildAt(prePlacedGridPos, building, newDir);
                spriteRenderer.color = canBuild ? prePlacedColor : new Color(1f, 0.3f, 0.3f, 0.8f);

                Debug.Log($"[GhostTilemap] 🔄 旋转: {newDir}");
            }
        }

        public bool IsPrePlaced()
        {
            return isPrePlaced;
        }

        public Vector3Int GetPrePlacedGridPos()
        {
            return prePlacedGridPos;
        }

        /// <summary>
        /// 根据建筑的Width×Height自动缩放Sprite
        /// Grid Cell Size = (1, 0.5, 1)
        /// </summary>
        private void ScaleSpriteToBuilding(YardBuildingConfig building)
        {
            if (grid == null || spriteRenderer.sprite == null) return;
            
            // 🎯 计算建筑在世界空间中应该占据的大小
            float cellSizeX = grid.cellSize.x;  // 1.0
            float cellSizeY = grid.cellSize.y;  // 0.5
            
            // 建筑在世界空间中的实际大小
            // 例如：2×2建筑 → 2×1单位宽，2×0.5=1单位高
            float buildingWorldWidth = building.Width * cellSizeX;
            float buildingWorldHeight = building.Height * cellSizeY;
            
            // 🎯 Sprite的原始大小（世界单位）
            Sprite sprite = spriteRenderer.sprite;
            float spriteWorldWidth = sprite.rect.width / sprite.pixelsPerUnit;
            float spriteWorldHeight = sprite.rect.height / sprite.pixelsPerUnit;
            
            // 🎯 计算缩放比例（保持宽高比）
            float scaleX = buildingWorldWidth / spriteWorldWidth;
            float scaleY = buildingWorldHeight / spriteWorldHeight;
            // 取较小值以确保不超出，乘1.5让建筑显示更大
            float scale = Mathf.Min(scaleX, scaleY) * 1.5f;
            
            transform.localScale = new Vector3(scale, scale, 1);
            
            Debug.Log($"[GhostTilemap] 📏 缩放Sprite: {building.DisplayName} ({building.Width}×{building.Height})");
            Debug.Log($"[GhostTilemap]    Grid cellSize=({cellSizeX}, {cellSizeY})");
            Debug.Log($"[GhostTilemap]    建筑世界大小=({buildingWorldWidth:F2}, {buildingWorldHeight:F2})");
            Debug.Log($"[GhostTilemap]    Sprite原始大小=({spriteWorldWidth:F2}, {spriteWorldHeight:F2})");
            Debug.Log($"[GhostTilemap]    最终缩放={scale:F3}");
        }
        
        private void RefreshVisual()
        {
            var building = YardGridBuildingSystem_Tilemap.Instance?.GetSelectedBuildingType();

            if (building != null)
            {
                isActive = true;
                isPrePlaced = false;
                gameObject.SetActive(true);

                // 加载图标
                if (building.icon != null)
                {
                    spriteRenderer.sprite = building.icon;
                    Debug.Log($"[GhostTilemap] 📍 加载Sprite: {building.icon.name}, Pivot: {building.icon.pivot}, PPU: {building.icon.pixelsPerUnit}");
                    
                    // 🎯 根据建筑尺寸自动缩放Sprite
                    ScaleSpriteToBuilding(building);
                }
                else if (YardBuildingManager.Instance != null)
                {
                    YardBuildingManager.Instance.LoadBuildingIcon(building, (sprite) =>
                    {
                        if (spriteRenderer != null && sprite != null)
                        {
                            spriteRenderer.sprite = sprite;
                            Debug.Log($"[GhostTilemap] 📍 加载Sprite: {sprite.name}, Pivot: {sprite.pivot}, PPU: {sprite.pixelsPerUnit}");
                            
                            // 🎯 根据建筑尺寸自动缩放Sprite
                            ScaleSpriteToBuilding(building);
                        }
                    });
                }

                Debug.Log($"[GhostTilemap] ✅ 显示预览: {building.DisplayName}");
            }
            else
            {
                isActive = false;
                isPrePlaced = false;
                gameObject.SetActive(false);
                Debug.Log("[GhostTilemap] ⬜ 隐藏预览");
            }
        }
    }
}

