using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Linq;

public class BoardSpawner : MonoBehaviour
{
    public GameObject boardPrefab;
    public GameObject gridCellPrefab; // 必须是UI Image+GridCell脚本
    public Canvas Canvas_Dig;   // 挖掘发生在的界面Canvas
    public float cellGap = 0f; // 格子间隙
    public List<Sprite> digSprites; // Inspector里配置好顺序
    public Sprite brokenSprite; // 破损插画
    public TreasureDatabase treasureDatabase; // 拖入ScriptableObject

    public float itemSpriteScale = 1.2f;     // 单个格子生成的物品的 Scale大小
    
    [Header("闪光效果")]
    public LandGlowEffect landGlowEffect; // 地块闪光效果管理器
    
    [Header("概率显示")]
    public TreasureProbabilityManager probabilityManager; // 宝物概率管理器
    
    [Header("弹窗预制体")]
    public GameObject findTreasurePopupPrefab; // 宝物发现弹窗预制体（可选，如果不设置则从Resources加载）

    void Start()
    {
        // 等待配置加载完成后再生成地块
        StartCoroutine(GenerateBoardAfterConfigLoaded());
    }
    
    private System.Collections.IEnumerator GenerateBoardAfterConfigLoaded()
    {
        // 等待配置管理器初始化
        while (GameConfigManager.Instance == null || LandConfigManager.Instance == null)
        {
            yield return null;
        }
        
        // 等待一帧确保配置完全加载
        yield return null;
        
        // 检查配置是否正确加载
        if (GameConfigManager.Instance.gameConfig.landGradeConfigs.Count == 0)
        {
            Debug.LogWarning("GameConfig中地块配置为空，尝试刷新配置...");
            LandConfigManager.Instance.UpdateGameConfigWithLandConfigs();
            yield return null;
        }
        
        // 现在生成地块
        GenerateBoard();
    }
    
    private void GenerateBoard()
    {
        if (Canvas_Dig == null)
            Canvas_Dig = GameObject.Find("Canvas-Dig").GetComponent<Canvas>();
        GameObject board = Instantiate(boardPrefab, Canvas_Dig.transform);
        string landID = "";

        // 居中显示
        RectTransform boardRect = board.GetComponent<RectTransform>();
        if (boardRect != null)
        {
            boardRect.anchoredPosition = Vector2.zero;
            boardRect.localScale = Vector3.one;
        }

        // 调取当前地块ID
        if (DigManager.Instance != null)
        {
            if (DigManager.Instance.CurrentLandGradeID != "")
                landID = DigManager.Instance.CurrentLandGradeID;
            else
                Debug.LogError("BoardSpawner：DigManager 中 CurrentLandGradeID 未设置");
        }
        else
        {
            Debug.LogError("BoardSpawner：DigManager丢失");
        }

        if (landID == "")
        {
            Debug.LogError("BoardSpawner：调取当前地块ID失败，无法生成board");
            return;
        }

        
        //获取TreasureLand
        var treasureLand = board.GetComponent<TreasureLand>();
        if (treasureLand == null)
        {
            Debug.LogError("BoardSpawner：Board prefab缺少TreasureLand组件！");
            return;
        }
        
        // 先设置treasureLand的ID和Gridlayout
        
        treasureLand.LandID = landID;
        treasureLand.GridLayout = TreasureLand.GenerateGridLayout(landID);
        
        // 从配置获取 landconfig
        GameConfig.LandGradeConfig landConfig;
        
        if (GameConfigManager.Instance != null)
        {
            landConfig = GameConfigManager.Instance.gameConfig.GetLandGradeConfig(landID);
            
            if (landConfig == null)
            {
                Debug.LogError($"BoardSpawner：从GameConfig找不到地块{landID}的配置信息");
                return;
            }
        }
        else
        {
            Debug.LogError($"BoardSpawner：找不到 GameConfigManager！");
            return;
        }
        
        // 设置 TreasureLand 的其他属性
        {
            treasureLand.Name = landConfig.landName;
            treasureLand.Price = landConfig.price;

            // 设置地块唯一ID（保留用于调试，但不再用于幸运值系统）
            treasureLand.UniqueLandID = TreasureLand.nextLandID++;
        
            // 初始化宝物列表
            treasureLand.Treasures = new List<TreasureInstance>();
        
            // 设置地块插画（如果有的话）
            if (landConfig.landIcon != null)
            {
                treasureLand.Illustration = landConfig.landIcon;
            }
        
            // 生成地块
        }

        // 最后注册到DigManager（确保所有属性都已设置完成）
        if (DigManager.Instance != null)
        {
            DigManager.Instance.CurrentLand = treasureLand;
            
            // 重置挖掘状态，准备新的挖掘会话
            if (DigStatusManager.Instance != null)
            {
                DigStatusManager.Instance.ResetDigSession();
                // 重置挖掘状态，准备新的挖掘会话
            }
        }
        
        // 🚫 旧概率管理器已禁用，使用新的统一概率系统
        // if (probabilityManager != null)
        // {
        //     probabilityManager.OnBoardGenerated();
        // }

        // 🆕 生成对象（基于统一对象池）
        if (landConfig != null)
        {
            // 使用新的统一对象池生成逻辑
            GenerateObjectsFromUnifiedPool(treasureLand, landConfig);
            
            // 一次性打印所有宝物信息
            if (treasureLand.Treasures != null && treasureLand.Treasures.Count > 0)
            {
            for (int i = 0; i < treasureLand.Treasures.Count; i++)
            {
                var t = treasureLand.Treasures[i];
                string posStr = t.AbsoluteShape != null ? string.Join("|", t.AbsoluteShape) : "无位置";
                    // 宝物生成记录（调试输出已移除）
                }
            }
            else
            {
                // 该地块没有生成宝物
            }
        }
        else
        {
            Debug.LogWarning($"BoardSpawner：地块{landID}没有配置宝物抽取列表，将不生成宝物");
            // 初始化空的宝物列表
            treasureLand.Treasures = new List<TreasureInstance>();
        }

        // 🚫 旧物品生成系统已删除，使用统一对象池生成

        // 生成地块网格
        {
        // 自动查找Grid子物体
        Transform gridParent = board.transform.Find("Grid");
        if (gridParent == null)
        {
            Debug.LogError("BoardPrefab下没有名为Grid的子物体！");
            return;
        }

        RectTransform gridRect = gridParent.GetComponent<RectTransform>();

        int cols = treasureLand.GridLayout.GetLength(0);
        int rows = treasureLand.GridLayout.GetLength(1);

        float cellWidth = (gridRect.rect.width - (cols - 1) * cellGap) / cols;
        float cellHeight = (gridRect.rect.height - (rows - 1) * cellGap) / rows;

        gridParent.SetAsLastSibling();
        
        // 🆕 查找Prefab中已存在的ItemsLayer（与Grid设置完全相同）
        Transform itemsLayerParent = board.transform.Find("ItemsLayer");
        if (itemsLayerParent == null)
        {
            Debug.LogError("BoardPrefab下没有名为ItemsLayer的子物体！请在Prefab中添加（从Grid复制）");
            return;
        }
        RectTransform itemsLayerRect = itemsLayerParent.GetComponent<RectTransform>();
        
        // 确保ItemsLayer在最上层
        itemsLayerRect.SetAsLastSibling();
        
        Debug.Log("[BoardSpawner] ItemsLayer已找到并设置为最上层");

            // 地块网格生成具体逻辑
        for (int y = 0; y < rows; y++)
        {
            for (int x = 0; x < cols; x++)
            {
                int digRequired = treasureLand.GridLayout[x, y];
                    
                    // 获取地块单元信息
                    LandUnit landUnit = null;
                    if (landConfig != null)
                    {
                        var landUnitLayout = landConfig.GetLandUnitLayout();
                        // 生成地块格子
                        if (landUnitLayout == null) Debug.Log("BoardSpanwer：landUnitlayout为空，确实没读到");
                        if (landUnitLayout != null && x < landUnitLayout.GetLength(0) && y < landUnitLayout.GetLength(1))
                        {
                            landUnit = landUnitLayout[x, y];
                        }
                    }
                    
                    Sprite[] digSpritesArr = GetSpritesForDig(digRequired, landUnit);
                GameObject cellObj = Instantiate(gridCellPrefab, gridParent);
                RectTransform cellRect = cellObj.GetComponent<RectTransform>();
                cellRect.sizeDelta = new Vector2(cellWidth, cellHeight);
                cellRect.anchorMin = cellRect.anchorMax = cellRect.pivot = new Vector2(0, 1); // 左上角

                float posX = x * (cellWidth + cellGap);
                float posY = -y * (cellHeight + cellGap);
                cellRect.anchoredPosition = new Vector2(posX, posY);

                GridCell gridCell = cellObj.GetComponent<GridCell>();
                gridCell.Name = $"Cell_{x}_{y}";
                gridCell.DigRequired = digRequired;
                gridCell.CurrentDig = 0;
                gridCell.DigSprites = digSpritesArr;
                gridCell.IsDug = false;
                gridCell.TreasurePartSprite = null;
                gridCell.ItemSprite = null;
                
                // 🆕 设置ItemsLayer引用（ItemsLayer与Grid设置完全相同，无需额外计算）
                gridCell.SetItemsLayer(itemsLayerRect);
                    
                    // 设置地块单元引用
                    if (landUnit != null)
                    {
                        gridCell.LandUnitRef = landUnit;
                    }
                    
                // 为宝物分配部分图片
                foreach (var treasure in treasureLand.Treasures)
                {
                    for (int i = 0; i < treasure.AbsoluteShape.Count; i++)
                    {
                        if (treasure.AbsoluteShape[i].x == x && treasure.AbsoluteShape[i].y == y)
                        {
                            if (treasure.Template.PartSprites != null && i < treasure.Template.PartSprites.Count)
                                gridCell.TreasurePartSprite = treasure.Template.PartSprites[i];
                        }
                    }
                }
                
        // 🆕 为物品分配图标（使用full sprite，占用1x1格子）
        if (treasureLand.Items != null)
        {
            // 检查格子是否有物品（调试输出已移除）
            foreach (var item in treasureLand.Items)
            {
                if (item.AbsoluteShape != null)
                {
                    foreach (var pos in item.AbsoluteShape)
                    {
                        if (pos.x == x && pos.y == y)
                        {
                            // 找到物品，开始加载图标
                            // 异步加载物品图标并分配给GridCell
                            LoadItemIconForGridCell(item, gridCell);
                            break;
                        }
                    }
                }
            }
        }
        // 如果没有物品列表则跳过

                gridCell.X = x;
                gridCell.Y = y;
                gridCell.LandRef = treasureLand;
                    // 在设置完所有属性后再调用UpdateSprite，避免Awake时的空数组问题
                    gridCell.UpdateSprite();
                }
            }
        }

        // 启动时刷新上方宝物进度UI
        var digUI = FindObjectOfType<DigUIManager>();
        if (digUI != null)
            digUI.RefreshTreasureProgress();

        // 监听宝物收集，自动刷新UI
        DigManager.OnPlayerDataChanged += () => {
            var digUI2 = FindObjectOfType<DigUIManager>();
            if (digUI2 != null)
                digUI2.RefreshTreasureProgress();
        };
        
        // 地块生成完成后，检测并显示闪光效果
        if (landGlowEffect != null)
        {
            landGlowEffect.DetectAndShowGlow(treasureLand);
            // 地块生成完成，已触发闪光效果检测
        }
        else
        {
            Debug.LogWarning("[BoardSpawner] LandGlowEffect组件未设置，无法显示闪光效果");
        }
        
        // 🆕 设置概率显示管理器的地块配置（用于UI显示）
        if (probabilityManager != null && landConfig != null)
        {
            probabilityManager.SetLandConfig(landConfig);
            Debug.Log("[BoardSpawner] 地块生成完成，已设置概率显示管理器");
        }
        else
        {
            Debug.LogWarning("[BoardSpawner] ProbabilityManager组件或LandConfig未设置，无法显示概率信息");
        }
    }

    Sprite[] GetSpritesForDig(int digRequired, LandUnit landUnit = null)
    {
        // 如果digRequired为0，返回空数组（表示该格子不需要挖掘）
        if (digRequired <= 0)
        {
            Debug.Log($"为0层格子创建空sprite数组");
            return new Sprite[0];
        }
        
        // 🆕 使用LandUnit的addressables加载的sprites
        if (landUnit != null && landUnit.layerSprites != null && landUnit.layerSprites.Count >= digRequired)
        {
            // 检查是否所有sprite都已加载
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
                // ✅ 使用addressables加载的sprites
                Sprite[] landUnitSprites = new Sprite[digRequired];
            for (int i = 0; i < digRequired; i++)
            {
                landUnitSprites[i] = landUnit.layerSprites[i];
                }
                Debug.Log($"使用LandUnit sprites: {landUnit.unitID}, 层数={digRequired}");
                return landUnitSprites;
            }
            else
            {
                Debug.LogWarning($"LandUnit sprites未完全加载: {landUnit.unitID}, 使用默认sprites");
            }
        }
        
        // 🆕 回退到默认DigSprites（如果addressables还未加载完成）
        if (digSprites == null || digSprites.Count < digRequired)
        {
            Debug.LogError($"DigSprites数组长度不足！需要{digRequired}个sprite，但只有{digSprites?.Count ?? 0}个");
            return null;
        }
        
        // 创建对应层数的sprite数组
        Sprite[] defaultSprites = new Sprite[digRequired];
        
        // 从DigSprites数组中取前digRequired个sprite
        // DigSprites数组应该是按照层数从低到高排列的：DigSprites[0]=1层, DigSprites[1]=2层, ...
        for (int i = 0; i < digRequired; i++)
        {
            if (i < digSprites.Count)
            {
                defaultSprites[i] = digSprites[i];
            }
            else
            {
                Debug.LogWarning($"DigSprites数组索引{i}超出范围，使用默认sprite");
                defaultSprites[i] = digSprites[0]; // 使用第一个sprite作为默认
            }
        }
        
        Debug.Log($"使用默认DigSprites，为{digRequired}层格子创建sprite数组，长度: {defaultSprites.Length}");
        return defaultSprites;
    }

    // 🆕 根据地块配置生成对象（宝物+物品统一池）
    private void GenerateObjectsFromUnifiedPool(TreasureLand treasureLand, GameConfig.LandGradeConfig landConfig)
    {
        treasureLand.Treasures = new List<TreasureInstance>();
        
        // 🆕 使用新的对象数量配置
        int minObjectCount = landConfig.minObjectCount;
        int maxObjectCount = landConfig.maxObjectCount;
        
        if (maxObjectCount <= 0)
        {
            Debug.LogWarning($"地块{landConfig.landID}的最大对象数量为0，不生成对象");
            return;
        }
        
        // 确保最小值合理
        minObjectCount = Mathf.Max(1, minObjectCount);
        minObjectCount = Mathf.Min(minObjectCount, maxObjectCount);
        
        // 开始统一对象池生成
        
        // 🆕 获取统一对象池
        var unifiedPool = landConfig.GetUnifiedObjectPool();
        if (unifiedPool.Count == 0)
        {
            Debug.LogWarning($"地块{landConfig.landID}没有配置任何对象");
            return;
        }
        
        // 🆕 应用概率加成（指数模型）
        string landID = treasureLand?.LandID;
        var adjustedPool = ApplyProbabilityBonus(unifiedPool, landID);
        
        // 🆕 第一步：决定生成对象数量
        int targetObjectCount = Random.Range(minObjectCount, maxObjectCount + 1);
        Debug.Log($"地块{landConfig.landID}计划生成{targetObjectCount}个对象（范围:{minObjectCount}-{maxObjectCount}）");
        
        // 🆕 第二步：对每个对象位置独立抽取
        var occupied = new HashSet<Vector2Int>();
        int actualObjectCount = 0;
        
        for (int i = 0; i < targetObjectCount; i++)
        {
            // 在统一池中按概率抽取对象
            var selectedObject = SelectFromUnifiedPool(adjustedPool);
            if (selectedObject == null)
            {
                Debug.LogWarning($"地块{landConfig.landID}第{i+1}个对象抽取失败");
                continue;
            }
            
            // 根据对象类型生成相应实例
            if (selectedObject.objectType == "treasure")
            {
                if (CreateTreasureInstance(selectedObject, treasureLand, occupied))
                {
                    actualObjectCount++;
                    Debug.Log($"生成宝物: {selectedObject.objectID} (概率: {selectedObject.probability:F4})");
                }
            }
            else if (selectedObject.objectType == "item")
            {
                // 🆕 物品也要占用地块格子，让玩家能看到挖出的物品
                if (CreateItemInstanceOnLand(selectedObject, treasureLand, occupied))
                {
                    actualObjectCount++;
                    Debug.Log($"生成物品: {selectedObject.objectID} (概率: {selectedObject.probability:F4})");
                }
            }
        }
        
        int itemCount = treasureLand.Items?.Count ?? 0;
        Debug.Log($"地块{landConfig.landID}成功生成{actualObjectCount}个对象（宝物: {treasureLand.Treasures.Count}个，物品: {itemCount}个）");
    }
    
    /// <summary>
    /// 应用概率加成（指数模型）到统一对象池
    /// </summary>
    private List<UnifiedObjectDropConfig> ApplyProbabilityBonus(List<UnifiedObjectDropConfig> unifiedPool, string landID)
    {
        // 获取各种加成
        float auspiciousDayBonus = UnifiedProbabilitySystem.GetAuspiciousDayBonus();
        float landLevelBonus = UnifiedProbabilitySystem.GetLandLevelBonus(landID);
        float luckBonus = UnifiedProbabilitySystem.GetLuckBonus();
        float totalBonus = ExponentialProbabilitySystem.CalculateTotalBonus(auspiciousDayBonus, landLevelBonus, luckBonus);
        
        // 应用指数模型
        var adjustedPool = ExponentialProbabilitySystem.ApplyToUnifiedPool(unifiedPool, totalBonus);
        
        // 重新归一化确保总概率100%
        NormalizeUnifiedPool(adjustedPool);
        
        // 显示最终概率
        Debug.Log($"地块{landID}数学模型加成后的最终概率分布:");
        foreach (var obj in adjustedPool)
        {
            string objName = obj.objectType == "treasure" ? 
                (obj.treasureRef?.treasureName ?? obj.objectID) : 
                (ConfigSystem.ConfigManager.Instance?.GetItemConfig(obj.itemID)?.DisplayName ?? $"物品{obj.objectID}");
            Debug.Log($"- {objName} ({obj.objectType}): {obj.probability:F4} ({obj.probability * 100:F2}%)");
        }
        
        return adjustedPool;
    }
    
    /// <summary>
    /// 从统一池中按概率选择对象
    /// </summary>
    private UnifiedObjectDropConfig SelectFromUnifiedPool(List<UnifiedObjectDropConfig> pool)
    {
        if (pool == null || pool.Count == 0)
            return null;
            
        float rand = Random.value;
        float cumulativeProb = 0f;
        
        foreach (var obj in pool)
        {
            cumulativeProb += obj.probability;
            if (rand <= cumulativeProb)
            {
                return obj;
            }
        }
        
        // 如果随机选择失败，返回最后一个
        return pool[pool.Count - 1];
    }
    
    /// <summary>
    /// 创建宝物实例
    /// </summary>
    private bool CreateTreasureInstance(UnifiedObjectDropConfig selectedObject, TreasureLand treasureLand, HashSet<Vector2Int> occupied)
    {
        // 解析宝物引用
        Treasure treasure = selectedObject.treasureRef;
        if (treasure == null && !string.IsNullOrEmpty(selectedObject.objectID))
        {
            // 尝试从数据库获取宝物
            var treasureDatabase = FindObjectOfType<TreasureDatabase>();
            if (treasureDatabase != null)
            {
                treasure = treasureDatabase.GetTreasureByID(selectedObject.objectID);
            }
        }
        
        if (treasure == null)
        {
            Debug.LogWarning($"无法找到宝物: {selectedObject.objectID}");
            return false;
        }
        
        // 创建宝物实例
        var treasureInstance = new TreasureInstance
        {
            TreasureID = treasure.Treasure_ID,
            IsInLand = true,
            IsInInventory = false,
            Level = 1,
            Exp = 0
        };
        
        // 为宝物分配位置
        if (AssignTreasurePosition(treasureInstance, treasureLand.GridLayout, occupied))
        {
            treasureLand.Treasures.Add(treasureInstance);
            return true;
        }
        else
        {
            Debug.LogWarning($"无法为宝物{selectedObject.objectID}分配位置");
            return false;
        }
    }
    
    /// <summary>
    /// 🆕 创建物品实例到地块上（占用1x1格子）
    /// </summary>
    private bool CreateItemInstanceOnLand(UnifiedObjectDropConfig selectedObject, TreasureLand treasureLand, HashSet<Vector2Int> occupied)
    {
        if (!int.TryParse(selectedObject.objectID, out int itemID))
        {
            Debug.LogWarning($"无效的物品ID: {selectedObject.objectID}");
            return false;
        }
        
        // 获取物品配置
        var itemConfig = ItemSystem.ItemManager.Instance?.GetItemConfig(itemID);
        if (itemConfig == null)
        {
            Debug.LogWarning($"无法找到物品配置: {itemID}");
            return false;
        }
        
        // 创建物品实例
        var itemInstance = new ItemInstance(itemID, 1)
        {
            IsInLand = true,
            IsInInventory = false,
            IsDug = false
        };
        
        // 为物品分配1x1位置
        if (AssignItemPosition(itemInstance, treasureLand.GridLayout, occupied))
        {
            // 确保Items列表存在
            if (treasureLand.Items == null)
                treasureLand.Items = new List<ItemInstance>();
                
            treasureLand.Items.Add(itemInstance);
            // 物品分配到位置
            return true;
        }
        else
        {
            Debug.LogWarning($"无法为物品{itemConfig.DisplayName}分配位置");
            return false;
        }
    }
    
    /// <summary>
    /// 归一化统一对象池，确保总概率为100%
    /// </summary>
    private void NormalizeUnifiedPool(List<UnifiedObjectDropConfig> pool)
    {
        if (pool == null || pool.Count == 0)
            return;
            
        float totalProb = 0f;
        foreach (var obj in pool)
        {
            totalProb += obj.probability;
        }
        
        if (totalProb > 0f)
        {
            foreach (var obj in pool)
            {
                obj.probability /= totalProb;
            }
        }
        
        // 统一池归一化完成
    }
    
    /// <summary>
    /// 判断是否为高品质宝物（上品及以上）
    /// </summary>
    private bool IsHighQualityTreasure(Treasure treasure)
    {
        if (treasure == null) return false;
        
        return treasure.Rarity == TreasureRarity.上品 ||
               treasure.Rarity == TreasureRarity.极品 ||
               treasure.Rarity == TreasureRarity.仙品 ||
               treasure.Rarity == TreasureRarity.完美 ||
               treasure.Rarity == TreasureRarity.先天 ||
               treasure.Rarity == TreasureRarity.至宝;
    }
    
    // 为宝物分配位置，确保无重叠
    private bool AssignTreasurePosition(TreasureInstance treasureInstance, int[,] gridLayout, HashSet<Vector2Int> occupied)
    {
        if (treasureInstance.Template.Shape == null || treasureInstance.Template.Shape.Count == 0)
        {
            Debug.LogWarning($"宝物{treasureInstance.Template.treasureName}没有定义形状");
            return false;
        }
        
        int cols = gridLayout.GetLength(0);
        int rows = gridLayout.GetLength(1);
        int maxAttempts = 100; // 最大尝试次数
        
        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            // 随机选择起始位置
            int startX = Random.Range(0, cols);
            int startY = Random.Range(0, rows);
            
            // 检查是否可以放置
            bool canPlace = true;
            var absoluteShape = new List<Vector2Int>();
            
            foreach (var relativePos in treasureInstance.Template.Shape)
            {
                int absX = startX + relativePos.x;
                int absY = startY + relativePos.y;
                
                // 检查边界
                if (absX < 0 || absX >= cols || absY < 0 || absY >= rows)
                {
                    canPlace = false;
                    break;
                }
                
                // 检查是否被占用
                var pos = new Vector2Int(absX, absY);
                if (occupied.Contains(pos))
                {
                    canPlace = false;
                    break;
                }
                
                absoluteShape.Add(pos);
            }
            
            if (canPlace)
            {
                // 标记位置为已占用
                foreach (var pos in absoluteShape)
                {
                    occupied.Add(pos);
                }
                
                treasureInstance.AbsoluteShape = absoluteShape;
                return true;
            }
        }
        
        Debug.LogWarning($"无法为宝物{treasureInstance.Template.treasureName}找到合适位置");
        return false;
    }
    
    // 根据宝物品级获取幸运值加成倍数
    private float GetRarityLuckMultiplier(TreasureRarity rarity)
    {
        switch (rarity)
        {
            case TreasureRarity.凡品: return 0.5f;
            case TreasureRarity.下品: return 0.7f;
            case TreasureRarity.中品: return 1.0f;
            case TreasureRarity.上品: return 1.3f;
            case TreasureRarity.极品: return 1.6f;
            case TreasureRarity.仙品: return 2.0f;
            case TreasureRarity.完美: return 2.5f;
            case TreasureRarity.先天: return 3.0f;
            case TreasureRarity.至宝: return 4.0f;
            default: return 1.0f;
        }
    }
    
    // 🚫 旧的GenerateItemsFromConfig方法已删除，使用统一对象池生成
    
    // 为GridCell加载物品图标
    /// <summary>
    /// 🆕 为GridCell加载物品图标（使用物品的full sprite）
    /// </summary>
    private void LoadItemIconForGridCell(ItemInstance item, GridCell gridCell)
    {
        if (item?.Config == null || string.IsNullOrEmpty(item.Config.IconPath))
        {
            Debug.LogWarning($"[BoardSpawner] 物品配置缺失: ItemID={item?.ItemID}");
            return;
        }

        // 使用Addressable异步加载图标（物品使用full sprite，不是part sprite）
        UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(item.Config.IconPath).Completed += (handle) =>
        {
            if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
            {
                if (gridCell != null)
                {
                    gridCell.ItemSprite = handle.Result;
                    // 🆕 设置物品显示缩放
                    gridCell.SetItemSpriteScale(itemSpriteScale);
                    Debug.Log($"[BoardSpawner] ✅ 物品图标加载成功: GridCell({gridCell.X},{gridCell.Y}) - {item.Config.DisplayName} (缩放: 1.4x)");
                    
                    // 如果格子已经被挖掘，立即更新显示
                    if (gridCell.IsDug)
                    {
                        gridCell.UpdateSprite();
                    }
                }
            }
            else
            {
                Debug.LogError($"[BoardSpawner] ❌ 加载物品图标失败: {item.Config.IconPath}");
            }
        };
    }

    // 为物品分配位置（1x1大小）
    private bool AssignItemPosition(ItemInstance itemInstance, int[,] gridLayout, HashSet<Vector2Int> occupied)
    {
        int cols = gridLayout.GetLength(0);
        int rows = gridLayout.GetLength(1);
        int maxAttempts = 100; // 最大尝试次数
        
        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            // 随机选择位置（物品是1x1）
            int x = Random.Range(0, cols);
            int y = Random.Range(0, rows);
            Vector2Int position = new Vector2Int(x, y);
            
            // 检查位置是否被占用
            if (!occupied.Contains(position))
            {
                // 设置物品位置
                itemInstance.SetLandPosition(position);
                occupied.Add(position);
                return true;
            }
        }
        
        Debug.LogWarning($"无法为物品{itemInstance.DisplayName}找到合适位置");
        return false;
    }
}