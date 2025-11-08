using UnityEngine;
using System.Collections.Generic;

namespace GuildSystem
{
    /// <summary>
    /// 公会矿山格子生成器
    /// 复用GridCell系统，生成20x20超大地块
    /// </summary>
    public class GuildMineSpawner : MonoBehaviour
    {
        [Header("引用")]
        public GameObject gridCellPrefab;       // 拖入GridCell Prefab或专用的MineGridCell Prefab
        public Transform contentParent;         // 拖入Content对象
        
        [Header("矿山配置")]
        public int gridWidth = 20;              // 宽度（固定20）
        public int gridHeight = 20;             // 高度（固定20）
        public int currentLayer = 1;            // 当前层数
        
        [Header("调试")]
        public bool autoGenerateOnStart = false; // 是否自动生成（测试用）
        
        private List<MineGridCell> spawnedCells = new List<MineGridCell>();
        private GuildMineInfo currentMine;
        
        void Start()
        {
            if (autoGenerateOnStart)
            {
                // 测试：生成一个假矿山
                GenerateTestMine();
            }
        }
        
        /// <summary>
        /// 生成矿山格子（主入口）
        /// </summary>
        public void GenerateMine(GuildMineInfo mineInfo, int layer)
        {
            if (mineInfo == null)
            {
                Debug.LogError("[GuildMineSpawner] mineInfo为null！");
                return;
            }
            
            currentMine = mineInfo;
            currentLayer = layer;
            
            // 清除旧格子
            ClearCells();
            
            // 生成新格子
            GenerateCells();
            
            Debug.Log($"[GuildMineSpawner] 矿山生成完成：{gridWidth}x{gridHeight}，第{layer}层，共{spawnedCells.Count}个格子");
        }
        
        /// <summary>
        /// 清除所有格子
        /// </summary>
        void ClearCells()
        {
            foreach (var cell in spawnedCells)
            {
                if (cell != null)
                    Destroy(cell.gameObject);
            }
            spawnedCells.Clear();
            
            // 也清除Content下的所有子对象（防止有遗漏）
            if (contentParent != null)
            {
                foreach (Transform child in contentParent)
                {
                    Destroy(child.gameObject);
                }
            }
        }
        
        /// <summary>
        /// 生成所有格子（Grid Layout Group会自动排列）
        /// </summary>
        void GenerateCells()
        {
            if (gridCellPrefab == null || contentParent == null)
            {
                Debug.LogError("[GuildMineSpawner] gridCellPrefab或contentParent未拖入！");
                return;
            }
            
            // 获取当前层配置
            var layerConfig = GetLayerConfig(currentLayer);
            if (layerConfig == null)
            {
                Debug.LogWarning($"[GuildMineSpawner] 未找到第{currentLayer}层配置，使用默认");
                layerConfig = new MineLayerConfig { layer = currentLayer, unitHardness = currentLayer, defaultUnitID = "unit_dirt" };
            }
            
            // 遍历20x20生成格子
            for (int y = 0; y < gridHeight; y++)
            {
                for (int x = 0; x < gridWidth; x++)
                {
                    // 实例化格子（Grid Layout Group会自动排列位置）
                    GameObject cellObj = Instantiate(gridCellPrefab, contentParent);
                    cellObj.name = $"MineCell_{x}_{y}";
                    
                    // 获取或添加MineGridCell组件
                    MineGridCell mineCell = cellObj.GetComponent<MineGridCell>();
                    if (mineCell == null)
                    {
                        mineCell = cellObj.AddComponent<MineGridCell>();
                    }
                    
                    // 设置格子数据
                    mineCell.Initialize(currentMine, currentLayer, x, y, layerConfig.unitHardness);
                    
                    // 检查是否已被挖掘
                    bool isDug = currentMine != null && currentMine.IsCellDug(currentLayer, new Vector2Int(x, y));
                    mineCell.SetDugState(isDug);
                    
                    // 检查是否有宝物/物品
                    CheckAndSetCellContent(mineCell, x, y);
                    
                    spawnedCells.Add(mineCell);
                }
            }
        }
        
        /// <summary>
        /// 检查并设置格子内容（宝物/物品）
        /// </summary>
        void CheckAndSetCellContent(MineGridCell cell, int x, int y)
        {
            if (currentMine == null) return;
            
            Vector2Int pos = new Vector2Int(x, y);
            
            // 检查是否有宝物
            var treasure = currentMine.spawnedTreasures.Find(t => 
                t.layer == currentLayer && t.position == pos && !t.isCollected
            );
            
            if (treasure != null)
            {
                cell.SetTreasure(treasure.treasureID);
                return;
            }
            
            // 检查是否有物品
            var item = currentMine.spawnedItems.Find(i => 
                i.layer == currentLayer && i.position == pos && !i.isCollected
            );
            
            if (item != null)
            {
                cell.SetItem(item.itemID, item.count);
            }
        }
        
        /// <summary>
        /// 获取层配置
        /// </summary>
        MineLayerConfig GetLayerConfig(int layer)
        {
            if (currentMine == null || currentMine.layerConfigs == null)
                return null;
                
            return currentMine.layerConfigs.Find(c => c.layer == layer);
        }
        
        /// <summary>
        /// 刷新单个格子状态（其他玩家挖掘后调用）
        /// </summary>
        public void RefreshCell(int x, int y, bool isDug)
        {
            var cell = spawnedCells.Find(c => c.X == x && c.Y == y);
            if (cell != null)
            {
                cell.SetDugState(isDug);
            }
        }
        
        /// <summary>
        /// 测试生成（开发用）
        /// </summary>
        void GenerateTestMine()
        {
            Debug.Log("[GuildMineSpawner] 🧪 生成测试矿山...");
            
            // 创建假的矿山数据
            var testMine = new GuildMineInfo
            {
                guildID = "test_guild",
                mineID = "test_mine",
                width = 20,
                height = 20,
                totalLayers = 5,
                mineLevel = 1,
                layerConfigs = new List<MineLayerConfig>
                {
                    new MineLayerConfig { layer = 1, unitHardness = 1, defaultUnitID = "unit_dirt" }
                }
            };
            
            GenerateMine(testMine, 1);
        }
        
        /// <summary>
        /// 切换层数
        /// </summary>
        public void SwitchLayer(int newLayer)
        {
            if (newLayer < 1 || newLayer > 5)
            {
                Debug.LogWarning($"[GuildMineSpawner] 层数越界：{newLayer}");
                return;
            }
            
            if (currentMine == null)
            {
                Debug.LogWarning("[GuildMineSpawner] 当前没有矿山数据");
                return;
            }
            
            GenerateMine(currentMine, newLayer);
        }
    }
}

