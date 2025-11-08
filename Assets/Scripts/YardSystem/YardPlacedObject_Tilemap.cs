using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace YardSystem
{
    /// <summary>
    /// 院子已放置建筑（Tilemap版本）
    /// 可点击交互
    /// </summary>
    public class YardPlacedObject_Tilemap : MonoBehaviour
    {
        private YardBuildingConfig buildingConfig;
        private Vector3Int gridPosition;
        private YardBuildingDir direction;
        private int level = 1;  // 🆕 建筑等级，默认1级
        private List<Vector2Int> occupiedCells;
        private BoxCollider2D boxCollider;

        /// <summary>
        /// 设置建筑信息
        /// </summary>
        public void Setup(YardBuildingConfig building, Vector3Int gridPos, YardBuildingDir dir, int buildingLevel = 1)
        {
            this.buildingConfig = building;
            this.gridPosition = gridPos;
            this.direction = dir;
            this.level = buildingLevel;  // 🆕 设置建筑等级

            // 计算占用的格子
            this.occupiedCells = building.GetGridPositionList(new Vector2Int(gridPos.x, gridPos.y), dir);

            // 设置Sprite
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                // 异步加载图标
                if (building.icon != null)
                {
                    sr.sprite = building.icon;
                    ScaleSpriteToBuilding(building, sr);
                }
                else if (YardBuildingManager.Instance != null)
                {
                    YardBuildingManager.Instance.LoadBuildingIcon(building, (sprite) =>
                    {
                        if (sr != null && sprite != null)
                        {
                            sr.sprite = sprite;
                            ScaleSpriteToBuilding(building, sr);
                        }
                    });
                }

                // 🎯 Y轴排序（Isometric关键）
                sr.sortingLayerName = "Default";
                sr.sortingOrder = -Mathf.RoundToInt(transform.position.y * 100);
            }

            // 🎯 添加BoxCollider2D用于点击检测
            boxCollider = gameObject.GetComponent<BoxCollider2D>();
            if (boxCollider == null)
            {
                boxCollider = gameObject.AddComponent<BoxCollider2D>();
            }
            
            // 🎯 根据建筑尺寸设置Collider大小
            // 建筑的transform.position已经是中心，所以offset=0
            if (YardGridBuildingSystem_Tilemap.Instance != null)
            {
                Grid grid = YardGridBuildingSystem_Tilemap.Instance.GetGrid();
                float cellSizeX = grid.cellSize.x;
                float cellSizeY = grid.cellSize.y;
                
                // 🎯 Collider覆盖整个建筑区域
                boxCollider.size = new Vector2(
                    building.Width * cellSizeX,
                    building.Height * cellSizeY
                );
                boxCollider.offset = Vector2.zero;  // 中心对齐，offset=0
            }

            Debug.Log($"[PlacedObject_Tilemap] ✅ 设置建筑: {building.DisplayName}, Collider Size={boxCollider.size}");
        }

        public YardBuildingConfig GetBuildingConfig()
        {
            return buildingConfig;
        }

        public Vector3Int GetGridPosition()
        {
            return gridPosition;
        }

        public YardBuildingDir GetDirection()
        {
            return direction;
        }

        /// <summary>
        /// 获取建筑等级
        /// </summary>
        public int GetLevel()
        {
            return level;
        }

        /// <summary>
        /// 设置建筑等级（升级时调用）
        /// </summary>
        public void SetLevel(int newLevel)
        {
            level = newLevel;
            Debug.Log($"[PlacedObject_Tilemap] 建筑等级更新: {buildingConfig.DisplayName} → Lv.{level}");
        }

        public List<Vector2Int> GetOccupiedCells()
        {
            return occupiedCells;
        }

        public void DestroySelf()
        {
            Destroy(gameObject);
        }

        /// <summary>
        /// 🎯 处理点击事件（使用OnMouseDown替代IPointerClickHandler）
        /// OnMouseDown在世界空间的GameObject上更可靠
        /// </summary>
        private void OnMouseDown()
        {
            Debug.Log($"═══════════════════════════════════════");
            Debug.Log($"[PlacedObject_Tilemap] OnMouseDown 被调用！");
            Debug.Log($"═══════════════════════════════════════");
            
            // 检查建造模式
            Debug.Log($"[PlacedObject_Tilemap] 检查建造模式...");
            if (YardGridBuildingSystem_Tilemap.Instance != null)
            {
                bool isBuildMode = YardGridBuildingSystem_Tilemap.Instance.IsBuildModeActive();
                Debug.Log($"[PlacedObject_Tilemap] 建造模式状态: {isBuildMode}");
                
                if (isBuildMode)
                {
                    Debug.Log($"[PlacedObject_Tilemap] ⚠️ 在建造模式中，忽略点击");
                    return;
                }
            }
            else
            {
                Debug.LogWarning($"[PlacedObject_Tilemap] YardGridBuildingSystem_Tilemap.Instance为null");
            }

            Debug.Log($"[PlacedObject_Tilemap] 🖱️ 点击建筑: {buildingConfig?.DisplayName ?? "未知"}");
            Debug.Log($"[PlacedObject_Tilemap] 准备调用ShowBuildingInfo...");
            
            ShowBuildingInfo();
        }

        private void ShowBuildingInfo()
        {
            Debug.Log($"[PlacedObject_Tilemap] 📋 显示建筑详情面板: {buildingConfig.DisplayName}");
            
            // 🎯 调用详情面板
            if (YardBuildingDetailPanel.Instance != null)
            {
                YardBuildingDetailPanel.Instance.ShowBuildingDetail(this);
            }
            else
            {
                Debug.LogWarning("[PlacedObject_Tilemap] YardBuildingDetailPanel未找到！");
            }
        }

        /// <summary>
        /// 根据建筑的Width×Height自动缩放Sprite
        /// </summary>
        private void ScaleSpriteToBuilding(YardBuildingConfig building, SpriteRenderer sr)
        {
            if (sr == null || sr.sprite == null) return;
            
            Grid grid = YardGridBuildingSystem_Tilemap.Instance?.GetGrid();
            if (grid == null) return;
            
            // 🎯 计算建筑在世界空间中应该占据的大小
            float cellSizeX = grid.cellSize.x;  // 1.0
            float cellSizeY = grid.cellSize.y;  // 0.5
            
            float buildingWorldWidth = building.Width * cellSizeX;
            float buildingWorldHeight = building.Height * cellSizeY;
            
            // 🎯 Sprite的原始大小（世界单位）
            Sprite sprite = sr.sprite;
            float spriteWorldWidth = sprite.rect.width / sprite.pixelsPerUnit;
            float spriteWorldHeight = sprite.rect.height / sprite.pixelsPerUnit;
            
            // 🎯 计算缩放比例（保持宽高比）
            float scaleX = buildingWorldWidth / spriteWorldWidth;
            float scaleY = buildingWorldHeight / spriteWorldHeight;
            // 乘1.5让建筑显示更大
            float scale = Mathf.Min(scaleX, scaleY) * 1.5f;
            
            transform.localScale = new Vector3(scale, scale, 1);
        }
    }
}



