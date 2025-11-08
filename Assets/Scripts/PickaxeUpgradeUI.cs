using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using UnityEngine.SceneManagement;
using System.Linq;

public class PickaxeUpgradeUI : MonoBehaviour
{
    public Transform equipGridParent; // 上方大九宫格父物体（9个Slot）
    public PickaxeDatabase pickaxeDatabase;
    public TMP_Text goldText;
    public UniversalSelectPanel universalSelectPanel; // 通用选择弹窗
    public Transform powerGridParent; // 下方小九宫格父物体（9个PowerSlot）
    public Sprite lockSprite; // Inspector拖未解锁状态下的sprite
    public Button goBackButton; // 拖拽GoBackButton
    public GameObject itemDetailPanel; // 物品详情面板

    public int selectingSlot = -1; // 改为public以便外部访问
    private GameObject cachedItemPrefab; // 缓存预制体引用
    private bool _ready = false; // 添加就绪状态标志

    void Start()
    {
        // 调试信息
        Debug.Log("=== PickaxeUpgradeUI 组件检查 ===");
        Debug.Log($"equipGridParent: {equipGridParent != null}");
        Debug.Log($"pickaxeDatabase: {pickaxeDatabase != null}");
        Debug.Log($"goldText: {goldText != null}");
        Debug.Log($"universalSelectPanel: {universalSelectPanel != null}");
        Debug.Log($"powerGridParent: {powerGridParent != null}");
        Debug.Log($"lockSprite: {lockSprite != null}");
        Debug.Log($"goBackButton: {goBackButton != null}");
        
        if (universalSelectPanel != null)
        {
            Debug.Log($"universalSelectPanel.selectPanel: {universalSelectPanel.selectPanel != null}");
            Debug.Log($"universalSelectPanel.listParent: {universalSelectPanel.listParent != null}");
            Debug.Log($"universalSelectPanel.itemPrefab: {universalSelectPanel.itemPrefab != null}");
            Debug.Log($"universalSelectPanel.closeButton: {universalSelectPanel.closeButton != null}");
            Debug.Log($"universalSelectPanel.clearButton: {universalSelectPanel.clearButton != null}");
        }
        
        // 尝试恢复itemPrefab引用
        RestoreItemPrefabReference();
        
        if (universalSelectPanel != null && universalSelectPanel.selectPanel != null)
            universalSelectPanel.selectPanel.SetActive(false); // 确保初始隐藏
        if (goBackButton != null)
            goBackButton.onClick.AddListener(OnGoBack);
        
        // 直接同步调用RefreshUI，不使用延迟协程
        RefreshUI();
        _ready = true;
        Debug.Log("PickaxeUpgradeUI 初始化完成，_ready = true");
    }

    void OnEnable()
    {
        // 每次启用时都尝试恢复引用
        RestoreItemPrefabReference();
        
        if (universalSelectPanel != null && universalSelectPanel.selectPanel != null)
            universalSelectPanel.selectPanel.SetActive(false); // 确保初始隐藏
        
        // 直接同步调用RefreshUI，不使用延迟协程
        RefreshUI();
        _ready = true;
        Debug.Log("PickaxeUpgradeUI OnEnable完成，_ready = true");
    }

    /// <summary>
    /// 尝试恢复itemPrefab引用
    /// </summary>
    void RestoreItemPrefabReference()
    {
        if (universalSelectPanel != null && universalSelectPanel.itemPrefab == null)
        {
            Debug.Log("检测到itemPrefab引用丢失，尝试恢复...");
            
            // 方法1: 尝试从缓存恢复
            if (cachedItemPrefab != null)
            {
                universalSelectPanel.itemPrefab = cachedItemPrefab;
                Debug.Log("从缓存恢复itemPrefab引用成功");
                return;
            }
            
            // 方法2: 从Resources加载（多个可能的路径）
            GameObject loadedPrefab = null;
            
            // 尝试多个可能的路径
            string[] possiblePaths = {
                "Prefabs/SelectItem",
                "SelectItem",
                "UI/SelectItem",
                "Assets/Prefabs/SelectItem",
                "SelectItem.prefab"
            };
            
            foreach (string path in possiblePaths)
            {
                loadedPrefab = Resources.Load<GameObject>(path);
                if (loadedPrefab != null)
                {
                    universalSelectPanel.itemPrefab = loadedPrefab;
                    cachedItemPrefab = loadedPrefab;
                    Debug.Log($"从Resources路径 '{path}' 加载itemPrefab成功");
                    return;
                }
            }
            
            // 方法3: 从场景中查找SelectItem预制体实例
            var selectItemsInScene = FindObjectsOfType<Transform>()
                .Where(t => t.name.Contains("SelectItem") || t.name.Contains("Item"))
                .Select(t => t.gameObject)
                .ToArray();
            
            if (selectItemsInScene.Length > 0)
            {
                // 找到第一个合适的预制体实例
                var firstItem = selectItemsInScene[0];
                Debug.Log($"在场景中找到SelectItem实例: {firstItem.name}");
                
                // 创建一个新的预制体实例作为模板
                var newPrefab = Instantiate(firstItem);
                DestroyImmediate(newPrefab); // 立即销毁，只保留预制体引用
                
                // 尝试从原始对象获取预制体
                #if UNITY_EDITOR
                var originalPrefab = UnityEditor.PrefabUtility.GetCorrespondingObjectFromSource(firstItem);
                if (originalPrefab != null)
                {
                    universalSelectPanel.itemPrefab = originalPrefab as GameObject;
                    cachedItemPrefab = originalPrefab as GameObject;
                    Debug.Log($"从场景实例恢复itemPrefab引用成功");
                    return;
                }
                #endif
            }
            
            // 方法4: 使用AssetDatabase（仅编辑器模式）
            #if UNITY_EDITOR
            string[] guids = UnityEditor.AssetDatabase.FindAssets("SelectItem t:Prefab");
            if (guids.Length > 0)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
                loadedPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (loadedPrefab != null)
                {
                    universalSelectPanel.itemPrefab = loadedPrefab;
                    cachedItemPrefab = loadedPrefab;
                    Debug.Log($"从AssetDatabase加载itemPrefab成功: {path}");
                    return;
                }
            }
            
            // 尝试查找任何包含"Item"的预制体
            guids = UnityEditor.AssetDatabase.FindAssets("Item t:Prefab");
            foreach (string guid in guids)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                if (path.Contains("Select") || path.Contains("Item"))
                {
                    loadedPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (loadedPrefab != null)
                    {
                        universalSelectPanel.itemPrefab = loadedPrefab;
                        cachedItemPrefab = loadedPrefab;
                        Debug.Log($"从AssetDatabase找到替代itemPrefab: {path}");
                        return;
                    }
                }
            }
            #endif
            
            // 方法5: 创建临时的SelectItem预制体
            Debug.LogWarning("无法找到SelectItem预制体，尝试创建临时预制体...");
            var tempPrefab = CreateTemporarySelectItemPrefab();
            if (tempPrefab != null)
            {
                universalSelectPanel.itemPrefab = tempPrefab;
                cachedItemPrefab = tempPrefab;
                Debug.Log("创建临时SelectItem预制体成功");
                return;
            }
            
            // 方法6: 尝试从UniversalSelectPanel本身恢复
            if (universalSelectPanel != null)
            {
                // 检查UniversalSelectPanel是否有自己的恢复机制
                var restoreMethod = universalSelectPanel.GetType().GetMethod("RestoreItemPrefabReference", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                if (restoreMethod != null)
                {
                    restoreMethod.Invoke(universalSelectPanel, null);
                    if (universalSelectPanel.itemPrefab != null)
                    {
                        cachedItemPrefab = universalSelectPanel.itemPrefab;
                        Debug.Log("通过UniversalSelectPanel恢复itemPrefab引用成功");
                        return;
                    }
                }
            }
            
            Debug.LogError("无法恢复itemPrefab引用！请检查SelectItem预制体是否存在");
        }
        else if (universalSelectPanel != null && universalSelectPanel.itemPrefab != null)
        {
            // 缓存当前有效的引用
            cachedItemPrefab = universalSelectPanel.itemPrefab;
        }
    }
    
    /// <summary>
    /// 创建临时的SelectItem预制体
    /// </summary>
    GameObject CreateTemporarySelectItemPrefab()
    {
        try
        {
            // 创建一个简单的UI按钮作为SelectItem
            var go = new GameObject("SelectItem");
            
            // 添加必要的组件
            var rectTransform = go.AddComponent<RectTransform>();
            var image = go.AddComponent<Image>();
            var button = go.AddComponent<Button>();
            
            // 设置基本属性
            rectTransform.sizeDelta = new Vector2(180, 220);
            image.color = Color.white;
            
            // 创建Icon子对象
            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(go.transform);
            var iconRect = iconGo.AddComponent<RectTransform>();
            var iconImage = iconGo.AddComponent<Image>();
            iconRect.anchorMin = new Vector2(0, 0);
            iconRect.anchorMax = new Vector2(1, 1);
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;
            
            // 创建Name子对象
            var nameGo = new GameObject("Name");
            nameGo.transform.SetParent(go.transform);
            var nameRect = nameGo.AddComponent<RectTransform>();
            var nameText = nameGo.AddComponent<TMPro.TextMeshProUGUI>();
            nameRect.anchorMin = new Vector2(0, 0);
            nameRect.anchorMax = new Vector2(1, 0.3f);
            nameRect.offsetMin = new Vector2(10, 10);
            nameRect.offsetMax = new Vector2(-10, -10);
            nameText.text = "Item";
            nameText.fontSize = 14;
            nameText.alignment = TMPro.TextAlignmentOptions.Center;
            
            return go;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"创建临时SelectItem预制体失败: {e.Message}");
            return null;
        }
    }

    // 工具方法：将UI格子索引转换为实际九宫格索引（上下翻转）
    public int ToLogicIndex(int uiIdx)
    {
        int x = uiIdx % 3;
        int y = uiIdx / 3;
        int logicY = 2 - y;
        return logicY * 3 + x;
    }

    public void RefreshUI()
    {
        var player = DigManager.Instance.Player;
        // 金币
        if (goldText != null)
            goldText.text = DigManager.Instance.Player.Gold.ToString();
        // 刷新装备九宫格
        for (int i = 0; i < 9; i++)
        {
            int logicIdx = ToLogicIndex(i);
            Transform slot = equipGridParent.GetChild(i);
            Button btn = slot.GetComponent<Button>();
            Image icon = slot.Find("Icon").GetComponent<Image>();
            Image backgroundImg = slot.Find("Background") ? slot.Find("Background").GetComponent<Image>() : null;
            Image lockImg = slot.Find("Lock") ? slot.Find("Lock").GetComponent<Image>() : null;
            TMP_Text levelText = slot.Find("LevelText") ? slot.Find("LevelText").GetComponent<TMP_Text>() : null;
            int idx = i;
            btn.onClick.RemoveAllListeners();
            int pickaxeId = player.PickaxeSlots[logicIdx];
            if (pickaxeId == -1)
            {
                // 未解锁
                icon.enabled = true;
                if (lockSprite != null) icon.sprite = lockSprite;
                if (lockImg) lockImg.enabled = true;
                if (levelText)
                {
                    int unlockPrice = GetUnlockPrice();
                    levelText.text = $"{unlockPrice}金币解锁";
                }
                
                // 设置背景为默认颜色（灰色表示未解锁）
                if (backgroundImg != null)
                {
                    backgroundImg.color = Color.gray;
                }
                
                btn.interactable = true;
                btn.onClick.AddListener(() => TryUnlockSlot(idx));
            }
            else
            {
                if (lockImg) lockImg.enabled = false;
                btn.interactable = true;
                if (pickaxeId == 0)
                {
                    icon.enabled = false;
                    if (levelText) levelText.text = "未装备";
                    
                    // 设置背景为默认颜色（白色表示空槽位）
                    if (backgroundImg != null)
                    {
                        backgroundImg.color = Color.white;
                    }
                }
                else
                {
                    var pickaxe = pickaxeDatabase.AllPickaxes.Find(p => p.PickaxeID == pickaxeId);
                    if (pickaxe != null)
                    {
                        icon.enabled = true;
                        icon.sprite = pickaxe.Icon;
                        if (levelText) levelText.text = $"Lv.{pickaxe.Rarity.GetDisplayName()}";
                        
                        // 设置背景颜色根据锄头稀有度
                        if (backgroundImg != null && GameConfigManager.Instance != null)
                        {
                            Color rarityColor = GameConfigManager.Instance.GetRarityColor(pickaxe.Rarity);
                            backgroundImg.color = rarityColor;
                            Debug.Log($"[PickaxeUpgradeUI] 设置锄头槽位背景颜色: {pickaxe.Name}, 稀有度={pickaxe.Rarity}, 颜色={rarityColor}");
                        }
                    }
                    else
                    {
                        icon.enabled = false;
                        if (levelText) levelText.text = "?";
                        
                        // 设置背景为默认颜色（白色表示未知锄头）
                        if (backgroundImg != null)
                        {
                            backgroundImg.color = Color.white;
                        }
                    }
                }
                btn.onClick.AddListener(() => ShowSelectPanel(idx));
            }
        }
        // 下方九宫格（power展示）排序修正
        for (int i = 0; i < 9; i++)
        {
            Transform slot = powerGridParent.GetChild(i);
            TMP_Text powerText = slot.GetComponentInChildren<TMP_Text>();
            int logicIdx = ToLogicIndex(i);
            int pickaxeID = DigManager.Instance.Player.PickaxeSlots[logicIdx];
            int power = 0;
            if (pickaxeID > 0)
            {
                var pickaxe = pickaxeDatabase.AllPickaxes.Find(p => p.PickaxeID == pickaxeID);
                if (pickaxe != null) power = pickaxe.Power;
            }
            powerText.text = power.ToString();
        }
    }

    private int GetUnlockPrice()
    {
        var player = DigManager.Instance.Player;
        
        // 计算已解锁的格子数量（不包括-1的未解锁格子）
        int unlockedCount = 0;
        for (int i = 0; i < player.PickaxeSlots.Length; i++)
        {
            if (player.PickaxeSlots[i] != -1) // -1表示未解锁，>=0表示已解锁
            {
                unlockedCount++;
            }
        }
        
        // 基础价格
        int basePrice = 1000;
        if (GameConfigManager.Instance != null)
        {
            basePrice = GameConfigManager.Instance.GetPickaxeSlotUnlockPrice();
        }
        
        // 按照2的幂次方递增：第1个解锁1000，第2个2000，第3个4000...
        // unlockedCount-1是因为已经有一个默认解锁的格子，所以新解锁的是第unlockedCount个
        int multiplier = 1 << (unlockedCount - 1); // 2^(unlockedCount-1)
        int finalPrice = basePrice * multiplier;
        
        Debug.Log($"计算解锁价格: 已解锁格子数={unlockedCount}, 基础价格={basePrice}, 倍数={multiplier}, 最终价格={finalPrice}");
        
        return finalPrice;
    }
    
    void TryUnlockSlot(int idx)
    {
        var player = DigManager.Instance.Player;
        int logicIdx = ToLogicIndex(idx);
        
        // 从GameConfigManager获取解锁价格
        int unlockPrice = GetUnlockPrice();
        
        if (player.PickaxeSlots[logicIdx] == -1 && player.Gold >= unlockPrice)
        {
            player.Gold -= unlockPrice;
            
            // 使用PlayerData的方法来解锁格子
            player.UnlockPickaxeSlot(logicIdx);
            
            DigManager.Instance.SavePlayerData();
            DigManager.Instance.NotifyPlayerDataChanged();
            RefreshUI();
            
            Debug.Log($"解锁格子 {idx} 成功，设置为空槽位，花费 {unlockPrice} 金币");
        }
        else if (player.PickaxeSlots[logicIdx] == -1)
        {
            Debug.Log("金币不足，无法解锁该格子");
        }
    }

    public void ShowSelectPanel(int idx)
    {
        // 检查就绪状态
        if (!_ready)
        {
            Debug.LogWarning("数据还没准备好，延迟到下一帧打开SelectPanel");
            StartCoroutine(OpenSelectPanelNextFrame(idx));
            return;
        }
        
        // 在显示面板前先尝试恢复引用
        RestoreItemPrefabReference();
        
        // 检查必要组件是否存在
        if (universalSelectPanel == null)
        {
            Debug.LogError("UniversalSelectPanel 引用为空！");
            return;
        }
        
        if (universalSelectPanel.selectPanel == null)
        {
            Debug.LogError("UniversalSelectPanel.selectPanel 引用为空！");
            return;
        }
        
        if (universalSelectPanel.itemPrefab == null)
        {
            Debug.LogError("UniversalSelectPanel.itemPrefab 引用为空！请在Inspector中设置SelectItem预制体");
            Debug.LogError("尝试恢复引用失败，请检查SelectItem预制体是否存在");
            return;
        }
        
        if (universalSelectPanel.listParent == null)
        {
            Debug.LogError("UniversalSelectPanel.listParent 引用为空！");
            return;
        }

        selectingSlot = idx;
        
        // 获取玩家拥有的所有锄头ID（包括重复的）
        var player = DigManager.Instance.Player;
        
        // 强制检查和初始化OwnedPickaxeIDs
        if (player.OwnedPickaxeIDs == null)
        {
            Debug.LogWarning("OwnedPickaxeIDs为null，正在初始化...");
            player.OwnedPickaxeIDs = new List<int>();
        }
        
        // 如果OwnedPickaxeIDs为空，但PickaxeSlots中有装备的锄头，则添加对应的ID
        if (player.OwnedPickaxeIDs.Count == 0)
        {
            Debug.LogWarning("OwnedPickaxeIDs为空，正在从PickaxeSlots恢复数据...");
            var equippedIds = new HashSet<int>();
            for (int i = 0; i < player.PickaxeSlots.Length; i++)
            {
                if (player.PickaxeSlots[i] > 0)
                {
                    equippedIds.Add(player.PickaxeSlots[i]);
                }
            }
            
            // 添加所有已装备的锄头ID
            foreach (var id in equippedIds)
            {
                player.OwnedPickaxeIDs.Add(id);
            }
            
            // 如果还是没有数据，添加默认的ID为1的锄头
            if (player.OwnedPickaxeIDs.Count == 0)
            {
                Debug.LogWarning("没有找到已装备的锄头，添加默认ID为1的锄头");
                player.OwnedPickaxeIDs.Add(1);
            }
        }
        
        var availablePickaxes = new List<PickaxeData>();
        
        // 调试信息
        Debug.Log($"=== ShowSelectPanel 调试信息 ===");
        Debug.Log($"选中格子索引: {idx}, 逻辑索引: {ToLogicIndex(idx)}");
        Debug.Log($"玩家拥有锄头ID数量: {player.OwnedPickaxeIDs.Count}");
        Debug.Log($"玩家拥有锄头IDs: [{string.Join(", ", player.OwnedPickaxeIDs)}]");
        Debug.Log($"当前格子装备的锄头ID: {player.PickaxeSlots[ToLogicIndex(idx)]}");
        
        // 统计每个锄头ID的总数量
        var pickaxeCount = new Dictionary<int, int>();
        foreach (var id in player.OwnedPickaxeIDs)
        {
            if (!pickaxeCount.ContainsKey(id))
                pickaxeCount[id] = 0;
            pickaxeCount[id]++;
        }
        
        Debug.Log($"锄头ID统计: {string.Join(", ", pickaxeCount.Select(kvp => $"ID{kvp.Key}:{kvp.Value}个"))}");
        
        // 统计已被装备的锄头ID数量（包括当前格子）
        var equippedCount = new Dictionary<int, int>();
        for (int uiIdx = 0; uiIdx < 9; uiIdx++)
        {
            int logicIdx = ToLogicIndex(uiIdx); // 转换为逻辑索引
            int id = player.PickaxeSlots[logicIdx]; // 使用逻辑索引访问PickaxeSlots
            if (id > 0)
            {
                if (!equippedCount.ContainsKey(id))
                    equippedCount[id] = 0;
                equippedCount[id]++;
            }
        }
        
        Debug.Log($"已装备锄头统计: {string.Join(", ", equippedCount.Select(kvp => $"ID{kvp.Key}:{kvp.Value}个"))}");
        
        // 添加索引映射调试信息
        Debug.Log($"=== 索引映射调试 ===");
        Debug.Log($"选中格子UI索引: {idx}, 逻辑索引: {ToLogicIndex(idx)}");
        Debug.Log($"当前格子装备的锄头ID: {player.PickaxeSlots[ToLogicIndex(idx)]}");
        Debug.Log($"PickaxeSlots完整状态: [{string.Join(", ", player.PickaxeSlots)}]");
        
        // 为每个拥有的锄头创建独立的item（比如3把黑锄头显示3个item）
        int instanceIdCounter = 1; // 从1开始，避免与空槽位（0）冲突
        bool firstCommonPickaxeCreated = false; // 标记是否已创建第一个普通锄头实例
        foreach (var ownedId in player.OwnedPickaxeIDs)
        {
            var pickaxe = pickaxeDatabase.AllPickaxes.Find(p => p.PickaxeID == ownedId);
            if (pickaxe != null)
            {
                // 特殊处理：第一个普通锄头实例使用-1作为InstanceID，与初始装备状态一致
                int instanceID;
                if (pickaxe.PickaxeID == 1 && !firstCommonPickaxeCreated)
                {
                    instanceID = -1;
                    firstCommonPickaxeCreated = true;
                }
                else
                {
                    instanceID = instanceIdCounter++;
                }
                
                // 每个锄头都创建一个独立的item，分配唯一的InstanceID
                var pickaxeInstance = new PickaxeData
                {
                    PickaxeID = pickaxe.PickaxeID,
                    InstanceID = instanceID, // 使用计算出的实例ID
                    Name = pickaxe.Name,
                    Desc = pickaxe.Desc,
                    Rarity = pickaxe.Rarity,
                    Price = pickaxe.Price,
                    Power = pickaxe.Power,
                    Icon = pickaxe.Icon,
                    Value = pickaxe.Value // 锄头价值
                };
                availablePickaxes.Add(pickaxeInstance);
                Debug.Log($"添加独立锄头: {pickaxe.Name} (ID: {pickaxe.PickaxeID}, InstanceID: {pickaxeInstance.InstanceID})");
            }
            else
            {
                Debug.LogWarning($"未找到锄头ID{ownedId}的数据库记录");
            }
        }
        
        // 按稀有度从高到低排序（稀有度数值越大越稀有）
        availablePickaxes.Sort((a, b) => {
            int rarityCompare = b.Rarity.CompareTo(a.Rarity);
            if (rarityCompare != 0) return rarityCompare;
            // 稀有度相同时按挖掘力从高到低排序
            return b.Power.CompareTo(a.Power);
        });
        
        Debug.Log($"最终锄头种类数量: {availablePickaxes.Count}，已按稀有度排序");
        
        universalSelectPanel.Show(
            availablePickaxes,
            p => p.Icon,
            p => p.Name, // 只显示名称，不显示数量信息
            p => p.Desc,
            selectedIdx => {
                if (selectingSlot >= 0)
                {
                    var selectedPickaxe = availablePickaxes[selectedIdx];
                    
                    // 不立即装备，只是打开详情面板
                    // 装备逻辑将在ItemDetailPanel的装备按钮中执行
                    Debug.Log($"选择了锄头: {selectedPickaxe.Name}，打开详情面板");
                    
                    // 打开ItemDetailPanel
                    if (itemDetailPanel != null)
                    {
                        var detailPanelComponent = itemDetailPanel.GetComponent<ItemDetailPanel>();
                        if (detailPanelComponent != null)
                        {
                            detailPanelComponent.ShowItemDetail(selectedPickaxe, ItemType.Pickaxe, true, ToLogicIndex(selectingSlot));
                            
                            //添加：将打开itemDetailPanel的父级Panel传入，方便选择完成后关闭
                            detailPanelComponent.parentPanel = universalSelectPanel.gameObject;
                        }
                        else
                        {
                            Debug.LogError("PickaxeUpgradeUI: itemDetailPanel上没有ItemDetailPanel组件！");
                        }
                    }
                    else
                    {
                        Debug.LogError("PickaxeUpgradeUI: itemDetailPanel未设置！");
                    }
                }
            },
            true, // 显示清空按钮
            () => {
                // 清空当前格子的装备
                if (selectingSlot >= 0)
                {
                    int logicIdx = ToLogicIndex(selectingSlot);
                    int equippedPickaxeId = player.PickaxeSlots[logicIdx];
                    
                    // 如果原来装备了锄头，将其重新添加到玩家拥有的列表中
                    if (equippedPickaxeId > 0)
                    {
                        player.AddPickaxe(equippedPickaxeId);
                        Debug.Log($"卸下锄头ID{equippedPickaxeId}，重新添加到拥有列表");
                    }
                    
                    player.PickaxeSlots[logicIdx] = 0;
                    player.PickaxeInstanceSlots[logicIdx] = 0;
                    DigManager.Instance.SavePlayerData();
                    DigManager.Instance.NotifyPlayerDataChanged();
                    RefreshUI();
                    
                    // 刷新选择面板以更新可用数量显示
                    RefreshSelectPanel();
                }
            },
            p => {
                // 判断锄头实例是否已装备到任何槽位
                for (int i = 0; i < player.PickaxeInstanceSlots.Length; i++)
                {
                    // 检查InstanceID是否匹配
                    if (player.PickaxeInstanceSlots[i] == p.InstanceID)
                    {
                        return true;
                    }
                }
                return false;
            }, // 判断锄头实例是否已装备
            true, // 显示EquippedIndicator
            (pickaxe) => {
                // 详情面板已经在选择时打开了，这里不需要重复打开
                Debug.Log($"锄头详情面板已通过选择打开: {pickaxe.Name}");
            },
            false, // 不播放显示动画
            false, // 不播放关闭动画
            p => p.Rarity // 获取锄头稀有度，用于设置背景颜色
        );
    }

    System.Collections.IEnumerator OpenSelectPanelNextFrame(int idx)
    {
        yield return null; // 等待一帧
        ShowSelectPanel(idx); // 重新调用
    }
    
    /// <summary>
    /// 刷新选择面板（如果正在显示）
    /// </summary>
    public void RefreshSelectPanel()
    {
        if (selectingSlot >= 0 && universalSelectPanel != null && 
            universalSelectPanel.selectPanel != null && 
            universalSelectPanel.selectPanel.activeInHierarchy)
        {
            // 重新打开选择面板以刷新显示
            ShowSelectPanel(selectingSlot);
        }
    }
    
    /// <summary>
    /// 强制刷新整个界面，包括选择面板
    /// </summary>
    public void ForceRefreshAll()
    {
        // 刷新主界面
        RefreshUI();
        
        // 如果选择面板正在显示，重新打开它以刷新数据
        if (selectingSlot >= 0 && universalSelectPanel != null && 
            universalSelectPanel.selectPanel != null && 
            universalSelectPanel.selectPanel.activeInHierarchy)
        {
            // 先关闭面板
            universalSelectPanel.selectPanel.SetActive(false);
            
            // 等待一帧后重新打开
            StartCoroutine(ReopenSelectPanelNextFrame());
        }
    }
    
    private System.Collections.IEnumerator ReopenSelectPanelNextFrame()
    {
        yield return null; // 等待一帧
        ShowSelectPanel(selectingSlot); // 重新打开选择面板
    }

    private void OnGoBack()
    {
        SceneManager.LoadScene("主界面");
    }
} 