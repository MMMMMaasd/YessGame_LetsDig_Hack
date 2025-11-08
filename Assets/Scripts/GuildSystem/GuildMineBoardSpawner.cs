using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;

namespace GuildSystem
{
    /// <summary>
    /// 公会矿山Board生成器
    /// 完全表驱动：从GuildMineLayerConfig获取UnitID，加载LandUnit的layerSprites
    /// 完全复用BoardSpawner的逻辑，不需要手动拖Sprite
    /// </summary>
    public class GuildMineBoardSpawner : MonoBehaviour
    {
        [Header("Prefab引用（拖入现有的GridCell）")]
        public GameObject gridCellPrefab;           // 拖入GridCell.prefab
        
        [Header("容器引用")]
        public Transform boardParent;               // 拖入MineBoard对象（Content）
        
        [Header("锄头数据库（GridCell需要）")]
        public PickaxeDatabase pickaxeDatabase;     // GridCell点击时需要
        
        [Header("矿山配置")]
        public float cellGap = 2f;                  // 格子间隙
        public int currentLayer = 1;                // 当前层数
        
        [Header("测试")]
        public bool autoGenerateOnStart = false;
        
        public List<GridCell> spawnedCells = new List<GridCell>();  // 🆕 改为public，供GridCell访问
        private GuildMineInfo currentMine;
        
        void Start()
        {
            if (autoGenerateOnStart)
            {
                GenerateTestBoard();
            }
        }
        
        /// <summary>
        /// 生成矿山Board（主入口）
        /// </summary>
        public void GenerateBoard(GuildMineInfo mineInfo, int layer)
        {
            if (mineInfo == null)
            {
                Debug.LogError("[GuildMineBoardSpawner] mineInfo为null！");
                return;
            }
            
            currentMine = mineInfo;
            currentLayer = layer;
            
            ClearBoard();
            GenerateGrid();
            
            Debug.Log($"[GuildMineBoardSpawner] 生成完成：20x20，第{layer}层，共{spawnedCells.Count}格");
            
            // 🆕 Debug Log 宝物和物品位置
            if (currentMine != null)
            {
                Debug.Log($"[GuildMineBoardSpawner] ========== 第{layer}层 宝物和物品位置 ==========");
                
                // 宝物位置
                var treasuresOnLayer = currentMine.spawnedTreasures.FindAll(t => t.layer == layer && !t.isCollected);
                Debug.Log($"[GuildMineBoardSpawner] 🎁 宝物数量: {treasuresOnLayer.Count}");
                foreach (var t in treasuresOnLayer)
                {
                    Debug.Log($"   - 宝物ID:{t.treasureID} 位置:({t.position.x},{t.position.y})");
                }
                
                // 物品位置
                var itemsOnLayer = currentMine.spawnedItems.FindAll(i => i.layer == layer && !i.isCollected);
                Debug.Log($"[GuildMineBoardSpawner] 📦 物品数量: {itemsOnLayer.Count}");
                foreach (var item in itemsOnLayer)
                {
                    Debug.Log($"   - 物品ID:{item.itemID} x{item.count} 位置:({item.position.x},{item.position.y})");
                }
                Debug.Log($"[GuildMineBoardSpawner] ==========================================");
            }
        }
        
        /// <summary>
        /// 清除Board（只清除GridCell，保留Background）
        /// </summary>
        void ClearBoard()
        {
            foreach (var cell in spawnedCells)
            {
                if (cell != null)
                    Destroy(cell.gameObject);
            }
            spawnedCells.Clear();
            
            // ⚠️ 不要销毁boardParent下的所有子对象！
            // Background需要一直保留，GridCell已经在上面清除了
        }
        
        /// <summary>
        /// 生成20x20网格（完全复用BoardSpawner逻辑 + 表驱动）
        /// </summary>
        void GenerateGrid()
        {
            if (gridCellPrefab == null || boardParent == null)
            {
                Debug.LogError("[GuildMineBoardSpawner] 缺少必要引用！");
                return;
            }
            
            // 🆕 从CSV配置获取层信息
            var layerConfig = GetLayerConfig(currentLayer);
            if (layerConfig == null)
            {
                Debug.LogError($"[GuildMineBoardSpawner] 未找到第{currentLayer}层配置！");
                return;
            }
            
            int digRequired = layerConfig.unitHardness;
            string defaultUnitID = layerConfig.defaultUnitID;
            
            // 🆕 从LandUnit配置加载Sprite（表驱动）
            LandUnit landUnit = LoadLandUnitByID(defaultUnitID);
            if (landUnit == null)
            {
                Debug.LogWarning($"[GuildMineBoardSpawner] 未找到UnitID={defaultUnitID}的LandUnit，使用备用");
            }
            
            // 🔄 完全复用BoardSpawner的GetSpritesForDig逻辑
            Sprite[] digSpritesArr = GetSpritesForDig(digRequired, landUnit);
            
            // 🔄 完全复用BoardSpawner的计算逻辑（格子大小、Content大小）
            int cols = 20;
            int rows = 20;
            
            // 📐 手动设置Content的大小（像BoardSpawner一样）
            RectTransform contentRect = boardParent.GetComponent<RectTransform>();
            float cellWidth = 100f;
            float cellHeight = 100f;
            
            // 计算Content的总大小（20格 + 19间隙）
            float contentWidth = cols * cellWidth + (cols - 1) * cellGap;
            float contentHeight = rows * cellHeight + (rows - 1) * cellGap;
            contentRect.sizeDelta = new Vector2(contentWidth, contentHeight);
            
            // 设置Content的anchor和pivot（左上角）
            contentRect.anchorMin = new Vector2(0, 1);
            contentRect.anchorMax = new Vector2(0, 1);
            contentRect.pivot = new Vector2(0, 1);
            
            // 🆕 创建独立的ItemsLayer容器（用于显示所有物品，确保在最上层）
            GameObject itemsLayerObj = new GameObject("ItemsLayer");
            RectTransform itemsLayerRect = itemsLayerObj.AddComponent<RectTransform>();
            itemsLayerRect.SetParent(boardParent, false);
            
            // 设置ItemsLayer填充整个Content区域
            itemsLayerRect.anchorMin = new Vector2(0, 1);
            itemsLayerRect.anchorMax = new Vector2(0, 1);
            itemsLayerRect.pivot = new Vector2(0, 1);
            itemsLayerRect.sizeDelta = new Vector2(contentWidth, contentHeight);
            itemsLayerRect.anchoredPosition = Vector2.zero;
            
            // 设置ItemsLayer在所有格子之后（显示在上层）
            itemsLayerRect.SetAsLastSibling();
            
            Debug.Log("[GuildMineBoardSpawner] ItemsLayer已创建并设置为最上层");
            
            // 🔄 完全复用BoardSpawner的生成逻辑
            for (int y = 0; y < rows; y++)
            {
                for (int x = 0; x < cols; x++)
                {
                    // 实例化格子
                    GameObject cellObj = Instantiate(gridCellPrefab, boardParent);
                    cellObj.name = $"GridCell_{x}_{y}";
                    
                    // 🔄 完全复用BoardSpawner的位置计算方式
                    RectTransform cellRect = cellObj.GetComponent<RectTransform>();
                    cellRect.sizeDelta = new Vector2(cellWidth, cellHeight);
                    cellRect.anchorMin = new Vector2(0, 1);  // 左上角
                    cellRect.anchorMax = new Vector2(0, 1);
                    cellRect.pivot = new Vector2(0, 1);
                    
                    float posX = x * (cellWidth + cellGap);
                    float posY = -y * (cellHeight + cellGap);
                    cellRect.anchoredPosition = new Vector2(posX, posY);
                    
                    // 设置GridCell组件（完全复用）
                    GridCell gridCell = cellObj.GetComponent<GridCell>();
                    if (gridCell != null)
                    {
                        gridCell.Name = $"MineCell_{x}_{y}";
                        gridCell.DigRequired = digRequired;
                        gridCell.X = x;
                        gridCell.Y = y;
                        gridCell.pickaxeDatabase = pickaxeDatabase;
                        gridCell.LandUnitRef = landUnit; // 🆕 设置LandUnit引用
                        gridCell.DigSprites = digSpritesArr;
                        
                        // 🆕 设置ItemsLayer引用（ItemsLayer与Content设置完全相同）
                        gridCell.SetItemsLayer(itemsLayerRect);
                        
                        // 🆕 从矿山数据加载挖掘进度（恢复所有中间状态）
                        if (currentMine != null)
                        {
                            int savedProgress = currentMine.GetCellDigProgress(currentLayer, x, y);
                            gridCell.CurrentDig = savedProgress;
                            gridCell.IsDug = (savedProgress >= digRequired);
                            
                            if (savedProgress > 0)
                            {
                                Debug.Log($"[GuildMineBoardSpawner] 📍 格子({x},{y}) 挖掘进度: {savedProgress}/{digRequired} (IsDug={gridCell.IsDug})");
                            }
                        }
                        else
                        {
                            gridCell.CurrentDig = 0;
                            gridCell.IsDug = false;
                        }
                        
                        // 🆕 设置格子引用（用于保存挖掘状态）
                        gridCell.LandRef = null; // 矿山格子不属于TreasureLand
                        
                        // 🆕 从矿山数据加载宝物和物品Sprite（显示所有宝物/物品，包括已收集的）
                        if (currentMine != null)
                        {
                            // 🔄 检查是否有宝物（遍历所有宝物的shape，包括已收集的）
                            foreach (var treasureSpawn in currentMine.spawnedTreasures)
                            {
                                if (treasureSpawn.layer != currentLayer)
                                    continue;
                                
                                // 检查这个格子是否属于这个宝物的某个部分
                                var shapeCell = treasureSpawn.shape.Find(s => s.x == x && s.y == y);
                                if (shapeCell != null)
                                {
                                    // 🔄 完全复用BoardSpawner的逻辑：从TreasureAdapter获取宝物
                                    var treasureObj = TreasureAdapter.GetTreasureByID(treasureSpawn.treasureID);
                                    if (treasureObj != null && treasureObj.PartSprites != null && treasureObj.PartSprites.Count > shapeCell.partIndex)
                                    {
                                    // 🔄 分配对应的partSprite（和BoardSpawner完全一样）
                                    gridCell.TreasurePartSprite = treasureObj.PartSprites[shapeCell.partIndex];
                                    string collectedStatus = treasureSpawn.isCollected ? "已收集" : "未收集";
                                    Debug.Log($"[GuildMineBoardSpawner] 🎁 格子({x},{y}) 宝物: {treasureObj.treasureName} part[{shapeCell.partIndex}] ({collectedStatus})");
                                    }
                                    else
                                    {
                                        Debug.LogWarning($"[GuildMineBoardSpawner] ⚠️ 宝物ID={treasureSpawn.treasureID} partIndex={shapeCell.partIndex} 超出范围");
                                    }
                                    
                                    break; // 找到就停止
                                }
                            }
                            
                            // 检查是否有物品（显示所有物品，包括已收集的）
                            var itemSpawn = currentMine.spawnedItems.Find(i => 
                                i.layer == currentLayer && 
                                i.position.x == x && 
                                i.position.y == y);
                            
                            if (itemSpawn != null)
                            {
                                string collectedStatus = itemSpawn.isCollected ? "已收集" : "未收集";
                                Debug.Log($"[GuildMineBoardSpawner] 📦 格子({x},{y}) 有物品: ID={itemSpawn.itemID}, 数量={itemSpawn.count} ({collectedStatus})");
                                
                                // 🔄 完全复用BoardSpawner的逻辑：异步加载物品icon
                                LoadItemIconForGridCell(itemSpawn.itemID, gridCell);
                            }
                        }
                        
                        // 更新Sprite
                        gridCell.UpdateSprite();
                        
                        spawnedCells.Add(gridCell);
                    }
                }
            }
        }
        
        /// <summary>
        /// 🔄 完全复用BoardSpawner的LoadItemIconForGridCell逻辑
        /// </summary>
        private void LoadItemIconForGridCell(int itemID, GridCell gridCell)
        {
            // 从ItemManager获取物品配置
            var itemConfig = ItemSystem.ItemManager.Instance?.GetItemConfig(itemID);
            if (itemConfig == null || string.IsNullOrEmpty(itemConfig.IconPath))
            {
                Debug.LogWarning($"[GuildMineBoardSpawner] 物品配置缺失: ItemID={itemID}");
                return;
            }

            // 使用Addressable异步加载图标（物品使用full sprite，不是part sprite）
            UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(itemConfig.IconPath).Completed += (handle) =>
            {
                if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                {
                if (gridCell != null)
                {
                    gridCell.ItemSprite = handle.Result;
                    // 🆕 设置物品显示缩放为原始大小
                    gridCell.SetItemSpriteScale(1.0f);
                    Debug.Log($"[GuildMineBoardSpawner] ✅ 物品图标加载成功: GridCell({gridCell.X},{gridCell.Y}) - {itemConfig.DisplayName} (缩放: 1.0x)");
                    
                    // 如果格子已经被挖掘，立即更新显示
                    if (gridCell.IsDug)
                    {
                        gridCell.UpdateSprite();
                    }
                }
                }
                else
                {
                    Debug.LogError($"[GuildMineBoardSpawner] ❌ 加载物品图标失败: {itemConfig.IconPath}");
                }
            };
        }
        
        /// <summary>
        /// 🔄 完全复用BoardSpawner的GetSpritesForDig逻辑（表驱动）
        /// </summary>
        Sprite[] GetSpritesForDig(int digRequired, LandUnit landUnit = null)
        {
            if (digRequired <= 0)
            {
                return new Sprite[0];
            }
            
            // ✅ 使用LandUnit的addressables加载的sprites（和BoardSpawner一样）
            if (landUnit != null && landUnit.layerSprites != null && landUnit.layerSprites.Count >= digRequired)
            {
                bool allSpritesLoaded = true;
                for (int i = 0; i < digRequired; i++)
                {
                    if (landUnit.layerSprites[i] == null)
                    {
                        allSpritesLoaded = false;
                        break;
                    }
                }
                
                if (allSpritesLoaded)
                {
                    Sprite[] landUnitSprites = new Sprite[digRequired];
                    for (int i = 0; i < digRequired; i++)
                    {
                        landUnitSprites[i] = landUnit.layerSprites[i];
                    }
                    return landUnitSprites;
                }
            }
            
            // 🚨 备用：如果LandUnit的sprite没加载好，返回空数组
            Debug.LogWarning($"[GuildMineBoardSpawner] LandUnit的sprite未完全加载，digRequired={digRequired}");
            return new Sprite[digRequired]; // 返回空sprite数组
        }
        
        /// <summary>
        /// 🆕 从CSV配置加载LandUnit（表驱动，完全对齐LandUnit.csv格式）
        /// </summary>
        LandUnit LoadLandUnitByID(string unitID)
        {
            // 方案1：从LandUnitDatabase加载
            if (LandUnitDatabase.Instance != null)
            {
                var unit = LandUnitDatabase.Instance.landUnits.FirstOrDefault(u => u.unitID == unitID);
                if (unit != null)
                {
                    Debug.Log($"[GuildMineBoardSpawner] ✅ 从Database加载LandUnit: {unitID}, LayerCount={unit.layerCount}");
                    return unit;
                }
            }
            
            // 方案2：从Resources加载（按unitID查找）
            string path = $"Data/LandUnits/{unitID}";
            var loadedUnit = Resources.Load<LandUnit>(path);
            if (loadedUnit != null)
            {
                Debug.Log($"[GuildMineBoardSpawner] ✅ 从Resources加载LandUnit: {unitID}");
                return loadedUnit;
            }
            
            Debug.LogWarning($"[GuildMineBoardSpawner] ⚠️ 未找到UnitID={unitID}的LandUnit");
            return null;
        }
        
        /// <summary>
        /// 获取层配置（优先从GuildMineManager的CSV配置加载）
        /// </summary>
        MineLayerConfig GetLayerConfig(int layer)
        {
            // 🆕 优先从GuildMineManager的CSV配置加载
            if (GuildMineManager.Instance != null && GuildMineManager.Instance.IsLoaded())
            {
                var layerConfigData = GuildMineManager.Instance.GetMineLayerConfig(layer);
                if (layerConfigData != null)
                {
                    return new MineLayerConfig
                    {
                        layer = layerConfigData.Layer,
                        unitHardness = layerConfigData.UnitHardness,
                        defaultUnitID = layerConfigData.DefaultUnitID
                    };
                }
            }
            
            // 备用：从currentMine加载
            if (currentMine == null || currentMine.layerConfigs == null)
                return null;
            return currentMine.layerConfigs.Find(c => c.layer == layer);
        }
        
        /// <summary>
        /// 切换层数
        /// </summary>
        public void SwitchLayer(int newLayer)
        {
            if (newLayer < 1 || newLayer > 5)
            {
                Debug.LogWarning($"[GuildMineBoardSpawner] 层数越界：{newLayer}");
                return;
            }
            
            if (currentMine != null)
            {
                GenerateBoard(currentMine, newLayer);
            }
        }
        
        /// <summary>
        /// 刷新单个格子（其他玩家挖掘后）
        /// </summary>
        public void RefreshCell(int x, int y)
        {
            var cell = spawnedCells.Find(c => c.X == x && c.Y == y);
            if (cell != null && currentMine != null)
            {
                bool isDug = currentMine.IsCellDug(currentLayer, new Vector2Int(x, y));
                if (isDug)
                {
                    cell.IsDug = true;
                    cell.CurrentDig = cell.DigRequired;
                    cell.UpdateSprite();
                }
            }
        }
        
        /// <summary>
        /// 测试生成
        /// </summary>
        void GenerateTestBoard()
        {
            Debug.Log("[GuildMineBoardSpawner] 🧪 测试生成20x20矿山...");
            
            var testMine = new GuildMineInfo
            {
                guildID = "test",
                width = 20,
                height = 20,
                layerConfigs = new List<MineLayerConfig>
                {
                    new MineLayerConfig { layer = 1, unitHardness = 1, defaultUnitID = "unit_dirt" },
                    new MineLayerConfig { layer = 2, unitHardness = 2, defaultUnitID = "unit_rock" },
                    new MineLayerConfig { layer = 3, unitHardness = 3, defaultUnitID = "unit_fire" },
                    new MineLayerConfig { layer = 4, unitHardness = 4, defaultUnitID = "unit_rockpink" },
                    new MineLayerConfig { layer = 5, unitHardness = 5, defaultUnitID = "unit_hardrock" }
                }
            };
            
            GenerateBoard(testMine, 1);
        }
    }
}

