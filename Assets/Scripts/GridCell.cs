using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections.Generic;
using System.Linq; // 🆕 用于 Count() 方法

public class GridCell : MonoBehaviour, IPointerClickHandler
{
    public string Name; // 格子名称
    public int DigRequired; // 需要挖掘次数
    public int CurrentDig; // 当前已挖次数
    public Sprite[] DigSprites; // 多层Sprite，依次为DigRequired~1层
    public bool IsDug; // 是否已被挖掘
    public Sprite TreasurePartSprite; // 挖掘后显示的宝物partial sprite（如有）
    public Sprite ItemSprite; // 挖掘后显示的物品sprite（如有）
    public int X, Y; // 该格子在地块上的坐标
    public TreasureLand LandRef; // 所属地块引用
    public LandUnit LandUnitRef; // 地块单元引用
    public PickaxeDatabase pickaxeDatabase; // Inspector拖引用
    
    [Header("UI弹窗引用")]
    [Tooltip("宝物发现弹窗预制体（可选，如果为空则从BoardSpawner获取）")]
    public GameObject findTreasurePopupPrefab; // 宝物发现弹窗prefab

    private Image image;
    private Image itemBackgroundImage; // 物品背景显示组件
    private float itemSpriteScale = 1.0f; // 物品显示缩放比例
    public float itemScaleUpStartScale = 0.5f;   // 物品发现时放大效果，起始大小
    public float itemScaleUpMiddleScale = 1.5f;  // 物品发现时放大效果，中间夸张效果大小
    private bool itemScaleAnimationPlayed = false; // 物品缩放动画是否已播放
    
    // 🆕 独立图层引用
    private RectTransform itemsLayerParent; // 物品显示的独立图层（与Grid的RectTransform完全相同）

    private void Awake()
    {
        image = GetComponent<Image>();
        // 不在Awake时调用UpdateSprite，避免DigSprites还未设置的问题
        // UpdateSprite() 会在BoardSpawner中手动调用
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        OnClick();
    }

    /// <summary>
    /// 设置物品显示的缩放比例
    /// </summary>
    public void SetItemSpriteScale(float scale)
    {
        itemSpriteScale = scale;
    }
    
    /// <summary>
    /// 🆕 设置物品显示的独立图层引用
    /// </summary>
    /// <param name="itemsLayer">ItemsLayer的RectTransform（与Grid设置完全相同）</param>
    public void SetItemsLayer(RectTransform itemsLayer)
    {
        itemsLayerParent = itemsLayer;
    }

    /// <summary>
    /// 🆕 创建物品背景Image组件（在独立的ItemsLayer上显示）
    /// </summary>
    private void CreateItemBackgroundImage()
    {
        if (itemBackgroundImage == null)
        {
            // 检查ItemsLayer是否已设置
            if (itemsLayerParent == null)
            {
                Debug.LogWarning($"[GridCell] ItemsLayer未设置，物品将显示在GridCell内部（可能被遮挡）");
                // 降级方案：显示在GridCell内部
                CreateItemBackgroundImageLegacy();
                return;
            }
            
            // 创建一个新的GameObject作为物品背景
            GameObject itemBgGO = new GameObject($"Item_{X}_{Y}");
            
            // 🆕 设置父对象为ItemsLayer（独立图层）
            itemBgGO.transform.SetParent(itemsLayerParent, false);
            
            // 添加Image组件
            itemBackgroundImage = itemBgGO.AddComponent<Image>();
            
            // 设置RectTransform
            RectTransform itemRect = itemBackgroundImage.rectTransform;
            RectTransform cellRect = GetComponent<RectTransform>();
            
            // ✨ 设置锚点和大小与格子相同
            itemRect.anchorMin = cellRect.anchorMin;
            itemRect.anchorMax = cellRect.anchorMax;
            itemRect.sizeDelta = cellRect.sizeDelta;
            
            // 🎯 关键：将pivot设置为中心点(0.5, 0.5)，这样缩放动画会以物品自身中心为基准
            itemRect.pivot = new Vector2(0.5f, 0.5f);
            
            // 📍 计算位置：格子的位置 + 偏移量（因为pivot不同，需要补偿）
            // 格子的pivot可能是(0,1)左上角，而item的pivot是(0.5,0.5)中心
            // 需要根据pivot差异调整位置
            Vector2 cellSize = cellRect.sizeDelta;
            Vector2 cellPivot = cellRect.pivot;
            Vector2 itemPivot = itemRect.pivot;
            
            // 计算pivot差异导致的偏移
            Vector2 pivotOffset = new Vector2(
                (itemPivot.x - cellPivot.x) * cellSize.x,
                (itemPivot.y - cellPivot.y) * cellSize.y
            );
            
            itemRect.anchoredPosition = cellRect.anchoredPosition + pivotOffset;
            
            // 初始时隐藏
            itemBackgroundImage.enabled = false;
            
            Debug.Log($"[GridCell] 物品图层已创建在ItemsLayer: Cell({X},{Y})\n" +
                      $"  - Cell Pivot: {cellPivot}, Item Pivot: {itemPivot}\n" +
                      $"  - Cell Position: {cellRect.anchoredPosition}\n" +
                      $"  - Pivot Offset: {pivotOffset}\n" +
                      $"  - Final Position: {itemRect.anchoredPosition}");
        }
    }
    
    /// <summary>
    /// 降级方案：在GridCell内部创建物品背景（用于兼容性）
    /// </summary>
    private void CreateItemBackgroundImageLegacy()
    {
        // 创建一个新的GameObject作为物品背景
        GameObject itemBgGO = new GameObject("ItemBackground");
        itemBgGO.transform.SetParent(transform, false);
        
        // 设置为最底层（第一个子对象）
        itemBgGO.transform.SetSiblingIndex(0);
        
        // 添加Image组件
        itemBackgroundImage = itemBgGO.AddComponent<Image>();
        
        // 设置RectTransform填充整个格子
        RectTransform itemRect = itemBackgroundImage.rectTransform;
        itemRect.anchorMin = Vector2.zero;
        itemRect.anchorMax = Vector2.one;
        itemRect.offsetMin = Vector2.zero;
        itemRect.offsetMax = Vector2.zero;
        itemRect.pivot = Vector2.one * 0.5f;
        
        // 初始时隐藏
        itemBackgroundImage.enabled = false;
    }

    public void OnClick()
    {
        // 检查当前格子是否已经被挖掘完成
        if (IsDug)
        {
            Debug.Log("该格子已经被挖掘完成，无需再次挖掘");
            return;
        }
        
        // 🆕 点击时触发Board抖动
        TriggerBoardShake();
        
        // 获取玩家九宫格锄头配置
        var pickaxeSlots = DigManager.Instance.Player.PickaxeSlots;
        // var pickaxeDB = Resources.Load<PickaxeDatabase>("PickaxeDatabase"); // 不再用Resources
        var pickaxeDB = pickaxeDatabase;
        if (pickaxeDB == null) { Debug.LogError("找不到PickaxeDatabase（请在Inspector拖引用）"); return; }
        // 九宫格相对坐标
        Vector2Int[] offsets = new Vector2Int[] {
            new Vector2Int(-1, 1), new Vector2Int(0, 1), new Vector2Int(1, 1),
            new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0),
            new Vector2Int(-1, -1), new Vector2Int(0, -1), new Vector2Int(1, -1)
        };
        
        // 检查是否有可挖掘的格子
        bool hasDiggableCell = false;
        for (int i = 0; i < 9; i++)
        {
            int px = X + offsets[i].x;
            int py = Y + offsets[i].y;
            // 找到该格子
            GridCell cell = null;
            foreach (var c in GameObject.FindObjectsOfType<GridCell>())
            {
                if (c.LandRef == LandRef && c.X == px && c.Y == py)
                {
                    cell = c;
                    break;
                }
            }
            if (cell != null && !cell.IsDug)
            {
                hasDiggableCell = true;
                break;
            }
        }
        
        // 如果没有可挖掘的格子，直接返回
        if (!hasDiggableCell)
        {
            Debug.Log("九宫格范围内没有可挖掘的格子");
            return;
        }
        
        // 体力消耗逻辑（只消耗一次）
        // 🆕 区分矿山挖掘和普通地块挖掘
        if (LandRef == null)
        {
            // 🆕 矿山挖掘：使用PlayerData的矿山体力
            var player = DigManager.Instance?.Player;
            if (player != null)
            {
                if (!player.ConsumeMineStamina(1))
                {
                    Debug.Log("矿山体力耗尽，无法继续挖掘");
                    return;
                }
                Debug.Log($"[GridCell] 消耗矿山体力，剩余: {player.MineStamina}/{player.MaxMineStamina}");
                
                // 🆕 刷新矿山UI的体力显示
                var mineUI = FindObjectOfType<GuildSystem.GuildMineUI>();
                if (mineUI != null)
                {
                    // 通过反射或公共方法调用UpdateStaminaUI
                    mineUI.SendMessage("UpdateStaminaUI", SendMessageOptions.DontRequireReceiver);
                }
            }
        }
        else
        {
            // 普通地块挖掘：使用DigStatusManager
            if (DigStatusManager.Instance != null)
            {
                if (!DigStatusManager.Instance.UseStamina())
                {
                    Debug.Log("体力耗尽，无法继续挖掘");
                    return;
                }
            }
            DigStatusManager.Refresh();
        }
        
        DigManager.Instance.SavePlayerData();
        
        // 记录本次挖掘中已经收集的宝物，避免重复收集
        HashSet<string> collectedTreasureNames = new HashSet<string>();
        
        // 记录点击的格子坐标（用于音效播放判断）
        int clickedX = this.X;
        int clickedY = this.Y;
        
        // 九宫格批量挖掘
        for (int i = 0; i < 9; i++)
        {
            int px = X + offsets[i].x;
            int py = Y + offsets[i].y;
            // 找到该格子
            GridCell cell = null;
            foreach (var c in GameObject.FindObjectsOfType<GridCell>())
            {
                if (c.LandRef == LandRef && c.X == px && c.Y == py)
                {
                    cell = c;
                    break;
                }
            }
            if (cell == null || cell.IsDug) continue;
            
            // 判断是否为点击的格子
            bool isClickedCell = (cell.X == clickedX && cell.Y == clickedY);
            
            int pickaxeID = pickaxeSlots[i];
            int power = 0;
            if (pickaxeID > 0)
            {
                var pickaxe = pickaxeDB.AllPickaxes.Find(p => p.PickaxeID == pickaxeID);
                if (pickaxe != null) power = pickaxe.Power;
            }
            if (power <= 0) continue;
            // 记录挖掘前的层数，用于判断是否揭开了新的一层
            int previousLayer = cell.DigRequired - cell.CurrentDig;
            
            cell.CurrentDig += power;
            
            // 计算挖掘后的层数
            int currentLayer = cell.DigRequired - cell.CurrentDig;
            
        // 🆕 矿山挖掘贡献点：从CSV配置读取
        if (cell.LandRef == null) // LandRef为null表示是矿山格子
        {
            var player = DigManager.Instance?.Player;
            if (player != null)
            {
                int contributionAmount = GuildSystem.GuildManager.GetPlayerContributionFromConfig("DigCell");
                if (contributionAmount > 0)
                {
                    player.AddMineContribution(contributionAmount);
                    Debug.Log($"[GridCell] ⛏️ 挖掘矿山一层，挖掘贡献点 +{contributionAmount} → 累计: {player.TotalMineContribution}");
                }
            }
        }
            
            // 如果层数减少了（揭开了新的一层），播放特效
            if (currentLayer < previousLayer && currentLayer > 0)
            {
                if (isClickedCell)
                {
                    // 点击格子：播放视觉特效和音效
                    VFXManager.PlayVFXOnly("BlockBreak", cell.GetComponent<RectTransform>());
                    SFXManager.PlaySFX("BlockBreak");
                    Debug.Log($"揭开新层，播放特效和音效: 格子({cell.X},{cell.Y}) 从{previousLayer}层到{currentLayer}层");
                }
                else
                {
                    // 非点击格子：只播放视觉特效
                    VFXManager.PlayVFXOnly("BlockBreak", cell.GetComponent<RectTransform>());
                    Debug.Log($"揭开新层，播放视觉特效（无音效）: 格子({cell.X},{cell.Y}) 从{previousLayer}层到{currentLayer}层");
                }
            }
            
            if (cell.CurrentDig >= cell.DigRequired)
            {
                cell.IsDug = true;
                
                if (isClickedCell)
                {
                    // 点击格子：播放视觉特效和音效
                    VFXManager.PlayVFXOnly("BlockBreak", cell.GetComponent<RectTransform>());
                    SFXManager.PlaySFX("BlockBreak");
                    Debug.Log($"完全挖掘完成，播放特效和音效: 格子({cell.X},{cell.Y})");
                }
                else
                {
                    // 非点击格子：只播放视觉特效
                    VFXManager.PlayVFXOnly("BlockBreak", cell.GetComponent<RectTransform>());
                    Debug.Log($"完全挖掘完成，播放视觉特效（无音效）: 格子({cell.X},{cell.Y})");
                }
                
                // 🆕 统一使用UpdateSprite()来处理所有显示逻辑（包括broken sprite）
                cell.UpdateSprite();
                
                // 触发特效
                if (cell.TreasurePartSprite != null)
                {
                    // 🆕 只在宝物首次被发现时播放特效
                    TriggerTreasureDiscoveryEffectsIfFirst(cell);
                }
                else if (cell.ItemSprite != null)
                {
                    // 物品发现特效也根据是否为点击格子来决定是否播放音效
                    TriggerItemDiscoveryEffects(cell, isClickedCell);
                }
                
                // 🆕 矿山宝物/物品处理（LandRef为null表示是矿山格子）
                if (cell.LandRef == null)
                {
                    // 不在这里调用，改为在外层统一调用
                    // HandleMineRewards(cell);
                }
                
                // 检查宝物是否被完全挖出
                if (cell.LandRef != null && cell.LandRef.Treasures != null)
                {
                    foreach (var treasure in cell.LandRef.Treasures)
                    {
                        // 如果宝物已经被标记为已挖出，跳过
                        if (treasure.IsDug) continue;
                        
                        bool allDug = true;
                        foreach (var pos in treasure.AbsoluteShape)
                        {
                            if (!cell.LandRef.IsCellDug(pos.x, pos.y))
                            {
                                allDug = false;
                                break;
                            }
                        }
                        
                        if (allDug)
                        {
                            // 标记宝物为已挖出
                            treasure.IsDug = true;
                            
                            // 播放宝物完全挖出音效
                            SFXManager.PlaySFX("GP_FindTreasureFull");
                            
                            // 🆕 立即收集宝物到玩家背包（不等待弹窗）
                            if (DigManager.Instance != null)
                            {
                                DigManager.Instance.CollectTreasures(new List<TreasureInstance> { treasure });
                                Debug.Log($"✅ 立即收集宝物到背包：{treasure.Template.treasureName}");
                            }
                            
                            // 记录到DigStatusManager中（用于弹窗显示）
                            if (DigStatusManager.Instance != null)
                            {
                                DigStatusManager.Instance.AddDugTreasure(treasure);
                                Debug.Log($"记录宝物到挖掘列表（用于弹窗显示）：{treasure.Template.treasureName}");
                            }
                            
                            // 🎉 显示宝物发现弹窗
                            // 优先使用GridCell的引用，如果为空则从BoardSpawner获取
                            GameObject popupPrefab = findTreasurePopupPrefab;
                            Canvas canvasDig = null;
                            
                            if (popupPrefab == null)
                            {
                                var boardSpawnerForPopup = FindObjectOfType<BoardSpawner>();
                                popupPrefab = boardSpawnerForPopup?.findTreasurePopupPrefab;
                                canvasDig = boardSpawnerForPopup?.Canvas_Dig;
                            }
                            else
                            {
                                // 如果使用GridCell的prefab引用，仍需要查找Canvas
                                var boardSpawnerForCanvas = FindObjectOfType<BoardSpawner>();
                                canvasDig = boardSpawnerForCanvas?.Canvas_Dig;
                            }
                            
                            FindTreasurePopup.Show(treasure, popupPrefab, canvasDig);
                            
                            // 刷新上方UI
                            var digUI = FindObjectOfType<DigUIManager>();
                            if (digUI != null)
                            {
                                int idx = cell.LandRef.Treasures.IndexOf(treasure);
                                if (idx >= 0)
                                    digUI.OnTreasureDug(idx);
                            }
                            
                            // 刷新地块闪光效果（宝物被挖掘后可能需要更新闪光颜色）
                            var boardSpawner = FindObjectOfType<BoardSpawner>();
                            if (boardSpawner != null && boardSpawner.landGlowEffect != null)
                            {
                                boardSpawner.landGlowEffect.RefreshGlowEffect();
                                Debug.Log("[GridCell] 宝物被挖掘，已刷新地块闪光效果");
                            }
                        }
                    }
                }
                
                // 检查物品是否被完全挖出
                if (cell.LandRef != null && cell.LandRef.Items != null)
                {
                    foreach (var item in cell.LandRef.Items)
                    {
                        // 如果物品已经被标记为已挖出，跳过
                        if (item.IsDug) continue;
                        
                        // 物品默认为1x1，检查当前位置是否被挖掘
                        if (item.AbsoluteShape != null)
                        {
                            bool itemDug = false;
                            foreach (var pos in item.AbsoluteShape)
                            {
                                if (pos.x == cell.X && pos.y == cell.Y && cell.IsDug)
                                {
                                    itemDug = true;
                                    break;
                                }
                            }
                            
                            if (itemDug)
                            {
                                // 标记物品为已挖出
                                item.MarkAsDug();
                                
                                // 🆕 立即添加物品到玩家背包（不等待弹窗）
                                if (ItemSystem.ItemManager.Instance != null)
                                {
                                    ItemSystem.ItemManager.Instance.AddItem(item.ItemID, item.Amount);
                                    Debug.Log($"✅ 立即添加物品到背包：{item.DisplayName} x{item.Amount}");
                                }
                                
                                // 记录到DigStatusManager中（用于弹窗显示）
                                if (DigStatusManager.Instance != null)
                                {
                                    DigStatusManager.Instance.AddDugItem(item);
                                    Debug.Log($"记录物品到挖掘列表（用于弹窗显示）：{item.DisplayName} x{item.Amount}");
                                }
                                
                                // 🆕 挖到物品也增加幸运值
                                if (DigManager.Instance != null)
                                {
                                    DigManager.Instance.IncreaseLuckValue();
                                    Debug.Log($"挖到物品，幸运值增加：{item.DisplayName}");
                                }
                                
                                // 刷新地块闪光效果（物品被挖掘后可能需要更新闪光颜色）
                                var boardSpawner = FindObjectOfType<BoardSpawner>();
                                if (boardSpawner != null && boardSpawner.landGlowEffect != null)
                                {
                                    boardSpawner.landGlowEffect.RefreshGlowEffect();
                                    Debug.Log("[GridCell] 物品被挖掘，已刷新地块闪光效果");
                                }
                            }
                        }
                    }
                }
            }
            else
            {
                cell.UpdateSprite();
            }
        }
        
        // 🆕 地块经验系统：每次挖掘都获得经验
        if (LandLevelManager.Instance != null && LandRef != null)
        {
            bool leveledUp = LandLevelManager.Instance.AddLandExperience(LandRef.LandID);
            
            if (leveledUp)
            {
                Debug.Log($"[GridCell] 🎉 地块 {LandRef.LandID} 升级了！");
                // 这里可以添加升级特效或UI提示
            }
            
            // 刷新地块经验显示
            if (DigStatusManager.Instance != null)
            {
                DigStatusManager.Instance.RefreshLandExpDisplay();
            }
        }
        
        // 🆕 矿山格子：批量处理宝物/物品奖励和保存进度
        if (LandRef == null)
        {
            // 异步处理，但不阻塞UI
            HandleMineRewardsAndSave();
        }
        
        // 检查挖掘是否结束（只有当前格子被挖掘时才检查）
        if (DigStatusManager.Instance != null && DigStatusManager.Instance.CheckDigFinished())
        {
            Debug.Log($"[GridCell] 挖掘完成检查通过，准备显示弹窗");
            // 延迟一帧显示弹窗，确保UI更新完成
            StartCoroutine(ShowDigFinishPopupDelayed());
        }
        
        // 移除挖空地块时清零幸运值的逻辑，因为只有在退出界面时才清零
    }
    
    private System.Collections.IEnumerator ShowDigFinishPopupDelayed()
    {
        // 等待一帧确保UI更新完成，然后启动挖掘结束流程
        yield return new WaitForEndOfFrame();
        if (DigStatusManager.Instance != null)
        {
            DigStatusManager.Instance.ShowDigFinishPopup();
        }
    }

    // 触发物品发现特效
    private void TriggerItemDiscoveryEffects(GridCell cell, bool playSound = true)
    {
        // 🎯 在物品图像上播放特效（优先使用itemBackgroundImage，确保特效不被遮挡）
        RectTransform targetTransform = null;
        
        if (cell.itemBackgroundImage != null)
        {
            // 物品在ItemsLayer上，特效应该播放在物品对象上
            targetTransform = cell.itemBackgroundImage.GetComponent<RectTransform>();
            Debug.Log($"[GridCell] 在ItemsLayer物品对象上播放特效: 格子({cell.X},{cell.Y})");
        }
        else
        {
            // 降级方案：如果没有itemBackgroundImage，在cell上播放
            targetTransform = cell.GetComponent<RectTransform>();
            Debug.Log($"[GridCell] 在GridCell上播放特效（降级）: 格子({cell.X},{cell.Y})");
        }
        
        // 播放视觉特效 - 使用新的VFX_Find_Item特效（使用VFXManager中配置的preferredScale）
        VFXManager.PlayVFXOnly("VFX_Find_Item", targetTransform);
        
        if (playSound)
        {
            // 播放音效
            SFXManager.PlaySFX("ItemDiscovery");
            Debug.Log($"[GridCell] 触发物品发现特效（含音效）: 格子({cell.X},{cell.Y})");
        }
        else
        {
            Debug.Log($"[GridCell] 触发物品发现特效（无音效）: 格子({cell.X},{cell.Y})");
        }
        
        // 可以添加其他物品特有的特效，如不同的音效或视觉效果
    }

    public void UpdateSprite()
    {
        if (IsDug)
        {
            // ✅ 优先级：宝物 > 物品 > 透明（显示背景）
            if (image != null && TreasurePartSprite != null)
            {
                // 显示宝物图片
                image.sprite = TreasurePartSprite;
                image.enabled = true;
                // 隐藏物品背景
                if (itemBackgroundImage != null)
                    itemBackgroundImage.enabled = false;
            }
            else if (ItemSprite != null)
            {
                // 显示物品图片
                CreateItemBackgroundImage();
                itemBackgroundImage.sprite = ItemSprite;
                itemBackgroundImage.enabled = true;
                
                // 🆕 首次显示物品时播放缩放动画
                if (!itemScaleAnimationPlayed)
                {
                    itemScaleAnimationPlayed = true;
                    StartCoroutine(ItemScaleUpAnimation(itemSpriteScale, 0.7f));
                    Debug.Log($"[GridCell] 启动物品缩放动画: 格子({X},{Y})");
                }
                else
                {
                    // 非首次显示，直接设置缩放
                    itemBackgroundImage.transform.localScale = Vector3.one * itemSpriteScale;
                }
                
                // 清除主Image（物品显示在itemBackgroundImage上）
                if (image != null)
                {
                    image.sprite = null;
                    image.enabled = false;
                }
            }
            else if (image != null)
            {
                // ✅ 没有宝物也没有物品 → 隐藏格子，露出Board的Background
                image.sprite = null;
                image.enabled = false;
                // 也隐藏物品背景
                if (itemBackgroundImage != null)
                    itemBackgroundImage.enabled = false;
            }
            return;
        }
        
        // 如果DigRequired为0，表示该格子不需要挖掘，直接隐藏
        if (DigRequired <= 0)
        {
            if (image != null)
                image.enabled = false;
            return;
        }
        
        // 检查DigSprites数组是否有效
        if (DigSprites == null || DigSprites.Length == 0)
        {
            Debug.LogError($"格子({X},{Y})的DigSprites数组为空！DigRequired:{DigRequired}");
            return;
        }
        
        // 计算当前应该显示的层数
        int currentLayer = DigRequired - CurrentDig;
        
        // 确保层数在有效范围内
        currentLayer = Mathf.Clamp(currentLayer, 1, DigRequired);
        
        // 计算sprite索引：DigSprites[0]对应1层，DigSprites[DigRequired-1]对应DigRequired层
        // 当前层数越高，sprite索引应该越大
        int spriteIndex = currentLayer - 1;
        
        // 确保索引在数组范围内
        spriteIndex = Mathf.Clamp(spriteIndex, 0, DigSprites.Length - 1);
        
        // Debug.Log($"格子({X},{Y}) - 总层数:{DigRequired}, 已挖:{CurrentDig}, 当前层数:{currentLayer}, Sprite索引:{spriteIndex}, DigSprites长度:{DigSprites.Length}");
        
        if (image != null)
        {
            image.enabled = true;
            
            // 检查sprite是否有效
            if (spriteIndex >= 0 && spriteIndex < DigSprites.Length && DigSprites[spriteIndex] != null)
            {
                image.sprite = DigSprites[spriteIndex];
                // Debug.Log($"格子({X},{Y})设置sprite: {DigSprites[spriteIndex].name}");
            }
            else
            {
                Debug.LogError($"格子({X},{Y})的sprite无效！索引:{spriteIndex}, 数组长度:{DigSprites.Length}");
                // 使用第一个有效的sprite作为备用
                for (int i = 0; i < DigSprites.Length; i++)
                {
                    if (DigSprites[i] != null)
                    {
                        image.sprite = DigSprites[i];
                        Debug.Log($"格子({X},{Y})使用备用sprite: {DigSprites[i].name}");
                        break;
                    }
                }
            }
        }
    }
    
    /// <summary>
    /// 🆕 统一处理矿山宝物/物品奖励和保存进度
    /// </summary>
    private async void HandleMineRewardsAndSave()
    {
        // 🆕 处理宝物/物品奖励（检查所有宝物/物品，不依赖特定格子）
        await HandleMineRewards(this);
        
        // 批量保存挖掘进度
        await SaveMineProgressBatchAsync();
    }
    
    /// <summary>
    /// 🆕 处理矿山宝物/物品奖励（公会成员共享）
    /// </summary>
    private static async System.Threading.Tasks.Task HandleMineRewards(GridCell cell)
    {
        // 获取当前公会
        var guild = GuildSystem.GuildManager.Instance?.GetMyGuild();
        if (guild == null)
        {
            Debug.LogWarning("[GridCell] 玩家未加入公会，无法处理矿山奖励");
            return;
        }
        
        // 获取当前矿山信息
        var mineInfo = await GuildSystem.GuildManager.Instance.GetGuildMineInfo(guild.guildID);
        if (mineInfo == null)
        {
            Debug.LogWarning("[GridCell] 无法获取矿山信息");
            return;
        }
        
        // 获取当前层级（从GuildMineUI）
        var mineUI = FindObjectOfType<GuildSystem.GuildMineUI>();
        if (mineUI == null)
        {
            Debug.LogWarning("[GridCell] 无法找到GuildMineUI");
            return;
        }
        int currentLayer = mineUI.GetCurrentLayer();
        
        // 🔄 检查是否有宝物（和BoardSpawner一样，检查整个宝物是否被挖出）
        var spawner = FindObjectOfType<GuildSystem.GuildMineBoardSpawner>();
        if (spawner == null || spawner.spawnedCells == null)
        {
            Debug.LogWarning("[GridCell] 无法找到GuildMineBoardSpawner");
            return;
        }
        
        foreach (var treasureSpawn in mineInfo.spawnedTreasures)
        {
            if (treasureSpawn.layer != currentLayer || treasureSpawn.isCollected)
                continue;
            
            // 🆕 检查这个宝物的所有格子是否都被挖掘（不限制必须是当前格子）
            bool allDug = true;
            foreach (var shapeCell in treasureSpawn.shape)
            {
                var gridCell = spawner.spawnedCells.Find(gc => gc.X == shapeCell.x && gc.Y == shapeCell.y);
                if (gridCell == null || !gridCell.IsDug)
                {
                    allDug = false;
                    break;
                }
            }
            
            if (allDug)
            {
                Debug.Log($"[GridCell] 🎁 完整挖出宝物！ID={treasureSpawn.treasureID} 位置:({treasureSpawn.position.x},{treasureSpawn.position.y}) 共{treasureSpawn.shape.Count}格");
                
                // 标记为已收集
                treasureSpawn.isCollected = true;
                
                // 🆕 添加到公会待领取宝箱（所有成员统一领取，包括挖掘者）
                var player = DigManager.Instance?.Player;
                if (player != null)
                {
                    var treasureObj = TreasureAdapter.GetTreasureByID(treasureSpawn.treasureID);
                    if (treasureObj != null)
                    {
                        // 创建待领取宝物记录
                        var uncollectedTreasure = new GuildSystem.UncollectedMineTreasure
                        {
                            treasureUniqueID = System.Guid.NewGuid().ToString(),  // 生成唯一ID
                            treasureID = treasureSpawn.treasureID,
                            diggerPlayerID = player.PlayerID,
                            diggerPlayerName = "玩家" + player.PlayerID.Substring(0, 6),  // 简化显示
                            collectTime = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                            layer = currentLayer
                        };
                        
                        mineInfo.uncollectedTreasures.Add(uncollectedTreasure);
                        Debug.Log($"[GridCell] 📦 宝物已添加到公会待领取宝箱（挖掘者: {uncollectedTreasure.diggerPlayerName}）");
                        Debug.Log($"[GridCell] 🔍 当前待领取宝物总数: {mineInfo.uncollectedTreasures.Count}");
                        Debug.Log($"[GridCell] ℹ️ 所有成员（包括挖掘者）需要从待领取宝箱领取");
                        
                        // 🆕 挖到宝物：个人挖掘贡献点（从CSV配置）
                        int treasureContribution = GuildSystem.GuildManager.GetPlayerContributionFromConfig("FindTreasure");
                        if (treasureContribution > 0)
                        {
                            player.AddMineContribution(treasureContribution);
                            Debug.Log($"[GridCell] 💎 挖到宝物，挖掘贡献点 +{treasureContribution} → 累计: {player.TotalMineContribution}");
                        }
                        
                        // 🆕 公会挖掘经验（从CSV配置）
                        await GuildSystem.GuildManager.Instance.AddGuildMineExp(guild.guildID, "FindTreasure");
                    }
                }
                
                // 保存矿山数据到公会数据库
                Debug.Log($"[GridCell] 💾 保存矿山数据到公会数据库... 公会ID:{mineInfo.guildID}");
                Debug.Log($"[GridCell] 📊 保存前状态: 已收集宝物数:{mineInfo.spawnedTreasures.Count(t => t.isCollected)}, 待领取宝物数:{mineInfo.uncollectedTreasures.Count}");
                await GuildSystem.GuildManager.Instance.UpdateGuildMineInfo(mineInfo);
                Debug.Log($"[GridCell] ✅ 矿山数据已保存！");
            }
        }
        
        // 检查是否有物品
        var itemSpawn = mineInfo.spawnedItems.Find(i => 
            i.layer == currentLayer && 
            i.position.x == cell.X && 
            i.position.y == cell.Y &&
            !i.isCollected);
        
        if (itemSpawn != null)
        {
            Debug.Log($"[GridCell] 📦 挖出物品！ID={itemSpawn.itemID} 数量={itemSpawn.count} 位置:({cell.X},{cell.Y})");
            
            // 标记为已收集
            itemSpawn.isCollected = true;
            
            // 🆕 添加到公会待领取宝箱（所有成员统一领取，包括挖掘者）
            var player = DigManager.Instance?.Player;
            if (player != null)
            {
                var itemConfig = ItemSystem.ItemManager.Instance?.GetItemConfig(itemSpawn.itemID);
                if (itemConfig != null)
                {
                    // 创建待领取物品记录
                    var uncollectedItem = new GuildSystem.UncollectedMineItem
                    {
                        itemUniqueID = System.Guid.NewGuid().ToString(),
                        itemID = itemSpawn.itemID,
                        count = itemSpawn.count,
                        diggerPlayerID = player.PlayerID,
                        diggerPlayerName = "玩家" + player.PlayerID.Substring(0, 6),
                        collectTime = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                        layer = currentLayer
                    };
                    
                    mineInfo.uncollectedItems.Add(uncollectedItem);
                    Debug.Log($"[GridCell] 📦 物品已添加到公会待领取宝箱（挖掘者: {uncollectedItem.diggerPlayerName}）");
                    Debug.Log($"[GridCell] 🔍 当前待领取物品总数: {mineInfo.uncollectedItems.Count}");
                    Debug.Log($"[GridCell] ℹ️ 所有成员（包括挖掘者）需要从待领取宝箱领取");
                    
                    // 🆕 挖到物品：个人挖掘贡献点（从CSV配置）
                    int itemContribution = GuildSystem.GuildManager.GetPlayerContributionFromConfig("FindItem");
                    if (itemContribution > 0)
                    {
                        player.AddMineContribution(itemContribution);
                        Debug.Log($"[GridCell] 📦 挖到物品，挖掘贡献点 +{itemContribution} → 累计: {player.TotalMineContribution}");
                    }
                    
                    // 🆕 公会挖掘经验（从CSV配置）
                    await GuildSystem.GuildManager.Instance.AddGuildMineExp(guild.guildID, "FindItem");
                }
            }
            
            // 保存矿山数据到公会数据库
            Debug.Log($"[GridCell] 💾 保存矿山数据到公会数据库... 公会ID:{mineInfo.guildID}");
            Debug.Log($"[GridCell] 📊 保存前状态: 已收集物品数:{mineInfo.spawnedItems.Count(i => i.isCollected)}, 待领取物品数:{mineInfo.uncollectedItems.Count}");
            await GuildSystem.GuildManager.Instance.UpdateGuildMineInfo(mineInfo);
            Debug.Log($"[GridCell] ✅ 矿山数据已保存！");
        }
    }
    
    /// <summary>
    /// 🆕 批量保存矿山挖掘进度到公会数据（异步版本）
    /// </summary>
    private async System.Threading.Tasks.Task SaveMineProgressBatchAsync()
    {
        // 获取矿山UI
        var mineUI = GameObject.FindObjectOfType<GuildSystem.GuildMineUI>();
        if (mineUI == null)
        {
            Debug.LogWarning("[GridCell] 未找到 GuildMineUI，无法保存挖掘进度");
            return;
        }
        
        // 获取当前层和公会信息
        int currentLayer = mineUI.CurrentLayer;
        var guild = GuildSystem.GuildManager.Instance?.GetMyGuild();
        if (guild == null) return;
        
        // 从服务器加载最新矿山数据
        var mineInfo = await GuildSystem.GuildManager.Instance.GetGuildMineInfo(guild.guildID);
        if (mineInfo == null) return;
        
        // 查找所有矿山格子
        var allCells = GameObject.FindObjectsOfType<GridCell>();
        bool hasChanges = false;
        int updatedCount = 0;
        
        foreach (var cell in allCells)
        {
            // 只处理矿山格子（LandRef == null）
            if (cell.LandRef != null) continue;
            
            // 更新格子挖掘进度
            int savedProgress = mineInfo.GetCellDigProgress(currentLayer, cell.X, cell.Y);
            if (savedProgress != cell.CurrentDig)
            {
                mineInfo.SetCellDigProgress(currentLayer, cell.X, cell.Y, cell.CurrentDig);
                hasChanges = true;
                updatedCount++;
            }
            
            // 标记格子为已挖（如果完全挖掉）
            if (cell.IsDug)
            {
                if (!mineInfo.dugCellsByLayer.ContainsKey(currentLayer))
                {
                    mineInfo.dugCellsByLayer[currentLayer] = new System.Collections.Generic.List<UnityEngine.Vector2Int>();
                }
                
                var cellPos = new UnityEngine.Vector2Int(cell.X, cell.Y);
                if (!mineInfo.dugCellsByLayer[currentLayer].Contains(cellPos))
                {
                    mineInfo.dugCellsByLayer[currentLayer].Add(cellPos);
                    hasChanges = true;
                }
            }
        }
        
        // 如果有变化，保存到公会数据库
        if (hasChanges)
        {
            Debug.Log($"[GridCell] 💾 准备保存 {updatedCount} 个格子的挖掘进度（第{currentLayer}层）");
            
            // 显示部分格子的挖掘进度
            int displayCount = 0;
            foreach (var cell in allCells)
            {
                if (cell.LandRef == null && cell.CurrentDig > 0 && displayCount < 5)
                {
                    Debug.Log($"  - 格子({cell.X},{cell.Y}): CurrentDig={cell.CurrentDig}, IsDug={cell.IsDug}");
                    displayCount++;
                }
            }
            
            await GuildSystem.GuildManager.Instance.UpdateGuildMineInfo(mineInfo);
            Debug.Log($"[GridCell] ✅ 批量保存矿山挖掘进度完成：更新了 {updatedCount} 个格子");
        }
        else
        {
            Debug.Log($"[GridCell] ℹ️ 没有挖掘进度变化，跳过保存");
        }
    }
    
    /// <summary>
    /// 🆕 触发宝物发现特效（仅在首次发现时）
    /// 检查宝物的IsFirstPartRevealed标记，只在首次时播放特效
    /// </summary>
    /// <param name="cell">触发特效的格子</param>
    private static async void TriggerTreasureDiscoveryEffectsIfFirst(GridCell cell)
    {
        // 区分普通地块和矿山系统
        if (cell.LandRef != null)
        {
            // 普通地块系统
            if (cell.LandRef.Treasures == null)
            {
                Debug.LogWarning($"[GridCell] 格子({cell.X},{cell.Y})没有宝物列表，无法检查首次发现状态");
                return;
            }
            
            TreasureInstance treasureInstance = null;
            
            // 遍历所有宝物，找到包含当前格子的宝物
            foreach (var treasure in cell.LandRef.Treasures)
            {
                if (treasure.AbsoluteShape != null)
                {
                    foreach (var pos in treasure.AbsoluteShape)
                    {
                        if (pos.x == cell.X && pos.y == cell.Y)
                        {
                            treasureInstance = treasure;
                            break;
                        }
                    }
                }
                if (treasureInstance != null) break;
            }
            
            if (treasureInstance == null)
            {
                Debug.LogWarning($"[GridCell] 无法找到格子({cell.X},{cell.Y})所属的宝物实例");
                return;
            }
            
            // 检查是否已经播放过首次发现特效
            if (treasureInstance.IsFirstPartRevealed)
            {
                Debug.Log($"[GridCell] 宝物'{treasureInstance.Template?.treasureName}'已播放过首次发现特效，跳过");
                return;
            }
            
            // 标记为已播放
            treasureInstance.IsFirstPartRevealed = true;
            
            // 播放特效
            TriggerTreasureDiscoveryEffects(cell);
            
            Debug.Log($"[GridCell] ✨ 宝物'{treasureInstance.Template?.treasureName}'首次发现！已播放特效");
        }
        else
        {
            // 矿山系统
            var guild = GuildSystem.GuildManager.Instance?.GetMyGuild();
            if (guild == null)
            {
                Debug.LogWarning($"[GridCell] 玩家未加入公会，无法检查矿山宝物首次发现状态");
                return;
            }
            
            var mineInfo = await GuildSystem.GuildManager.Instance.GetGuildMineInfo(guild.guildID);
            if (mineInfo == null)
            {
                Debug.LogWarning($"[GridCell] 无法获取矿山信息");
                return;
            }
            
            // 获取当前层级
            var mineUI = FindObjectOfType<GuildSystem.GuildMineUI>();
            if (mineUI == null)
            {
                Debug.LogWarning($"[GridCell] 无法找到GuildMineUI");
                return;
            }
            int currentLayer = mineUI.GetCurrentLayer();
            
            // 查找当前格子属于哪个宝物
            GuildSystem.MineTreasureSpawn treasureSpawn = null;
            foreach (var spawn in mineInfo.spawnedTreasures)
            {
                if (spawn.layer != currentLayer) continue;
                
                foreach (var shapeCell in spawn.shape)
                {
                    if (shapeCell.x == cell.X && shapeCell.y == cell.Y)
                    {
                        treasureSpawn = spawn;
                        break;
                    }
                }
                if (treasureSpawn != null) break;
            }
            
            if (treasureSpawn == null)
            {
                Debug.LogWarning($"[GridCell] 无法找到矿山格子({cell.X},{cell.Y})所属的宝物");
                return;
            }
            
            // 检查是否已经播放过首次发现特效
            if (treasureSpawn.isFirstPartRevealed)
            {
                var treasureObj = TreasureAdapter.GetTreasureByID(treasureSpawn.treasureID);
                Debug.Log($"[GridCell] 矿山宝物'{treasureObj?.treasureName}'已播放过首次发现特效，跳过");
                return;
            }
            
            // 标记为已播放
            treasureSpawn.isFirstPartRevealed = true;
            
            // 播放特效
            TriggerTreasureDiscoveryEffects(cell);
            
            // 保存矿山数据
            await GuildSystem.GuildManager.Instance.UpdateGuildMineInfo(mineInfo);
            
            var treasureName = TreasureAdapter.GetTreasureByID(treasureSpawn.treasureID)?.treasureName;
            Debug.Log($"[GridCell] ✨ 矿山宝物'{treasureName}'首次发现！已播放特效并保存状态");
        }
    }
    
    /// <summary>
    /// 触发宝物发现特效（视觉特效 + 屏幕抖动 + 手机震动 + 音效）
    /// 只在宝物第一个格子显示插画时触发
    /// </summary>
    /// <param name="cell">触发特效的格子</param>
    private static void TriggerTreasureDiscoveryEffects(GridCell cell)
    {
        Debug.Log($"宝物部分发现！触发特效 - 格子({cell.X},{cell.Y})");
        
        // 🎯 播放视觉特效 - VFX_Find_Part_Treasure（在格子上播放）
        RectTransform targetTransform = cell.GetComponent<RectTransform>();
        if (targetTransform != null)
        {
            VFXManager.PlayVFXOnly("VFX_Find_Part_Treasure", targetTransform);
            Debug.Log($"[GridCell] 播放宝物部分发现特效: 格子({cell.X},{cell.Y})");
        }
        else
        {
            Debug.LogWarning($"[GridCell] 无法播放宝物特效，RectTransform为空: 格子({cell.X},{cell.Y})");
        }
        
        // 播放宝物部分发现音效
        SFXManager.PlaySFX("GP_FindTreasurePart");
        
        // 触发手机震动
        if (VibrationManager.Instance != null)
        {
            VibrationManager.Instance.VibrateTreasureFound();
        }
        else
        {
            Debug.LogWarning("VibrationManager实例未找到，无法触发手机震动");
        }
    }
    
    /// <summary>
    /// 触发Board抖动效果
    /// </summary>
    private void TriggerBoardShake()
    {
        if (ScreenShakeManager.Instance == null)
        {
            Debug.LogWarning("ScreenShakeManager实例未找到，无法触发Board抖动");
            return;
        }
        
        // 查找Board对象（向上查找TreasureLand组件）
        GameObject boardObject = null;
        
        // 方案1：通过TreasureLand组件查找（最可靠）
        TreasureLand treasureLand = GetComponentInParent<TreasureLand>();
        if (treasureLand != null)
        {
            boardObject = treasureLand.gameObject;
        }
        else
        {
            // 方案2：通过父对象层级查找（备用）
            Transform current = transform.parent; // Grid
            if (current != null)
            {
                current = current.parent; // Board
                if (current != null)
                {
                    boardObject = current.gameObject;
                }
            }
        }
        
        if (boardObject != null)
        {
            // 使用默认参数：0.1秒，强度10（小幅度快速抖动）
            ScreenShakeManager.Instance.ShakeObject(boardObject);
            Debug.Log($"[GridCell] 触发Board抖动: {boardObject.name}");
        }
        else
        {
            Debug.LogWarning("[GridCell] 未找到Board对象，无法触发抖动");
        }
    }
    
    /// <summary>
    /// 物品从小放大的动画效果
    /// </summary>
    /// <param name="targetScale">目标缩放值</param>
    /// <param name="duration">动画持续时间（秒）</param>
    private System.Collections.IEnumerator ItemScaleUpAnimation(float targetScale, float duration = 0.3f)
    {
        if (itemBackgroundImage == null)
        {
            Debug.LogWarning("[GridCell] ItemBackgroundImage为空，无法播放缩放动画");
            yield break;
        }
        
        // 起始缩放：从目标的20%开始
        float startScale = targetScale * 0.2f;
        // 过冲缩放：目标的115%（制造弹性效果）
        float overshootScale = targetScale * 1.15f;
        
        // 第一阶段：从小放大到过冲（70%的时间）- 使用快速缓动
        float phase1Duration = duration * 0.7f;
        float elapsedTime = 0f;
        
        while (elapsedTime < phase1Duration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / phase1Duration;
            // 使用EaseOutCubic曲线，快速到达峰值不停顿
            float easedT = EaseOutCubic(t);
            float currentScale = Mathf.Lerp(startScale, overshootScale, easedT);
            itemBackgroundImage.transform.localScale = Vector3.one * currentScale;
            yield return null;
        }
        
        // 第二阶段：从过冲快速回弹到目标（30%的时间）
        float phase2Duration = duration * 0.3f;
        elapsedTime = 0f;
        
        while (elapsedTime < phase2Duration)
        {
            elapsedTime += Time.deltaTime;
            float t = elapsedTime / phase2Duration;
            // 使用EaseInQuad让回弹更快更自然
            float easedT = EaseInQuad(t);
            float currentScale = Mathf.Lerp(overshootScale, targetScale, easedT);
            itemBackgroundImage.transform.localScale = Vector3.one * currentScale;
            yield return null;
        }
        
        // 确保最终缩放值精确
        itemBackgroundImage.transform.localScale = Vector3.one * targetScale;
        
        Debug.Log($"[GridCell] 物品缩放动画完成: 格子({X},{Y}), 目标缩放={targetScale}");
    }
    
    /// <summary>
    /// EaseOutCubic缓动函数，快速减速但不会在终点停顿
    /// </summary>
    private float EaseOutCubic(float t)
    {
        return 1f - Mathf.Pow(1f - t, 3f);
    }
    
    /// <summary>
    /// EaseInQuad缓动函数，用于快速回弹
    /// </summary>
    private float EaseInQuad(float t)
    {
        return t * t;
    }
}
