using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum ItemType
{
    Treasure,
    Equipment,
    YardDecor,
    Pickaxe
}

public class ItemDetailPanel : MonoBehaviour
{
    [Header("物品详情面板")]
    public GameObject detailPanel;
    public Image itemIcon;
    public Image treasureIconBack; // 宝物背景（TreasureIcon_back）
    public TMP_Text itemNameText;
    public TMP_Text itemRarityText;
    public Image itemRarityIcon; // 稀有度图标
    public Image currencyIcon; // 货币类型图标（金币或锄头图纸）
    public TMP_Text itemStatsText;
    public TMP_Text itemDescriptionText;
    public TMP_Text itemLevelText;
    public TMP_Text itemValueText; // 物品价值显示
    public TMP_Text itemNetWorthText; // 身价显示
    public TMP_Text itemOwnedCountText; // 拥有数量显示（用于锄头）
    public TMP_Text itemEquippedCountText; // 已装备数量显示（用于锄头）
    public Button equipButton;
    public Button closeButton;

    [HideInInspector] public GameObject parentPanel;  // 用于引用打开此panel的父级panel，好在使用完成后关闭
    private object currentItem;
    private ItemType itemType;
    private bool isFromSlot; // 是否来自特定槽位选择
    private int targetSlotIndex = -1; // 目标槽位索引
    
    private void Start()
    {
        if (equipButton != null)
            equipButton.onClick.AddListener(OnEquipClick);
            
        if (closeButton != null)
            closeButton.onClick.AddListener(OnCloseClick);
            
        // 确保详情面板在开始时是关闭的
        if (detailPanel != null)
        {
            detailPanel.SetActive(false);
        }
        
        // 订阅玩家数据变化事件，实时更新物品信息
        DigManager.OnPlayerDataChanged += OnPlayerDataChanged;
    }
    
    /// <summary>
    /// 玩家数据变化时的事件处理
    /// </summary>
    private void OnPlayerDataChanged()
    {
        // 如果当前有显示的物品且面板处于活跃状态，则更新UI
        if (currentItem != null && detailPanel != null && detailPanel.activeInHierarchy)
        {
            UpdateItemInfo();
            Debug.Log("[ItemDetailPanel] 玩家数据变化，已更新物品详情面板");
        }
    }
    
    /// <summary>
    /// 组件销毁时取消事件订阅
    /// </summary>
    private void OnDestroy()
    {
        // 取消事件订阅，避免内存泄漏
        DigManager.OnPlayerDataChanged -= OnPlayerDataChanged;
    }
    
    public void ShowItemDetail(object item, ItemType type, bool fromSlot = false, int slotIndex = -1)
    {
        currentItem = item;
        itemType = type;
        isFromSlot = fromSlot;
        targetSlotIndex = slotIndex;
        
        if (detailPanel != null)
        {
            detailPanel.SetActive(true);
            UpdateItemInfo();
        }
    }
    
    private void UpdateItemInfo()
    {
        if (currentItem == null) return;
        
        switch (itemType)
        {
            case ItemType.Treasure:
                UpdateTreasureInfo();
                break;
            case ItemType.Equipment:
                UpdateEquipmentInfo();
                break;
            case ItemType.YardDecor:
                UpdateYardDecorInfo();
                break;
            case ItemType.Pickaxe:
                UpdatePickaxeInfo();
                break;
        }
        
        // 更新装备按钮状态
        UpdateEquipButton();
    }
    
    /// <summary>
    /// 设置稀有度图标
    /// </summary>
    /// <param name="rarity">稀有度</param>
    public void SetRarityIcon(TreasureRarity rarity)
    {
        if (itemRarityIcon != null && GameConfigManager.Instance != null)
        {
            Sprite rarityIcon = GameConfigManager.Instance.GetRarityBackgroundTag(rarity);
            if (rarityIcon != null)
            {
                itemRarityIcon.sprite = rarityIcon;
                Debug.Log($"[ItemDetailPanel] 设置稀有度图标: {rarity}");
            }
            else
            {
                Debug.LogWarning($"[ItemDetailPanel] 无法加载稀有度图标: {rarity}");
            }
        }
        else
        {
            Debug.LogWarning("[ItemDetailPanel] itemRarityIcon或GameConfigManager为null");
        }
    }
    
    /// <summary>
    /// 设置背景颜色（TreasureIcon_back）
    /// </summary>
    /// <param name="rarity">稀有度</param>
    public void SetBackgroundColor(TreasureRarity rarity)
    {
        if (treasureIconBack != null && GameConfigManager.Instance != null)
        {
            Color rarityColor = GameConfigManager.Instance.GetRarityColor(rarity);
            treasureIconBack.color = rarityColor;
            Debug.Log($"[ItemDetailPanel] 设置背景颜色: {rarity} -> {rarityColor}");
        }
        else
        {
            Debug.LogWarning("[ItemDetailPanel] treasureIconBack或GameConfigManager为null");
        }
    }
    
    /// <summary>
    /// 设置物品背景颜色（基于物品稀有度）
    /// </summary>
    /// <param name="rarity">物品稀有度</param>
    public void SetItemBackgroundColor(ItemSystem.ItemRarity rarity)
    {
        if (treasureIconBack != null && GameConfigManager.Instance != null)
        {
            Color rarityColor = GameConfigManager.Instance.GetItemRarityColor(rarity);
            treasureIconBack.color = rarityColor;
            Debug.Log($"[ItemDetailPanel] 设置物品背景颜色: {rarity} -> {rarityColor}");
        }
        else
        {
            Debug.LogWarning("[ItemDetailPanel] treasureIconBack或GameConfigManager为null");
        }
    }
    
    private void UpdateTreasureInfo()
    {
        var treasure = currentItem as TreasureInstance;
        if (treasure == null || treasure.Template == null) return;
        
        var template = treasure.Template;
        
        // 更新宝物图标
        if (itemIcon != null)
        {
            itemIcon.sprite = template.FullSprite;
        }
        
        // 更新宝物名称
        if (itemNameText != null)
        {
            itemNameText.text = template.treasureName;
        }
        
        // 🔧 使用当前实际稀有度（考虑升阶）
        TreasureRarity currentRarity = treasure.GetCurrentRarity();
        
        // 更新稀有度
        if (itemRarityText != null)
        {
            itemRarityText.text = $"{currentRarity}";
        }
        
        // 设置稀有度图标
        SetRarityIcon(currentRarity);
        
        // 设置背景颜色
        SetBackgroundColor(currentRarity);
        
        // 更新属性
        if (itemStatsText != null)
        {
            // 🔧 修复：使用GetIncomePerVisitor方法（考虑等级、品质、星级、稀有度）
            itemStatsText.text = $"{treasure.GetTreasureIncome_WithoutShowcase():F1}/访客";
        }
        
        // 更新描述
        if (itemDescriptionText != null)
        {
            itemDescriptionText.text = template.Description;
        }
        
        // 更新等级
        if (itemLevelText != null)
        {
            itemLevelText.text = $"{treasure.Level}";
        }
        
        // 更新价值
        if (itemValueText != null)
        {
            int value = treasure.GetActualValue();
            itemValueText.text = NetWorthFormatter.FormatValue(value);
        }
        
        // 更新身价（宝物使用GetActualValue，会随着等级提升而增加）
        if (itemNetWorthText != null)
        {
            int netWorth = treasure.GetActualValue();
            itemNetWorthText.text = NetWorthFormatter.FormatNetWorthWithPrefix(netWorth);
        }
        
        // 隐藏锄头相关的文本
        if (itemOwnedCountText != null)
            itemOwnedCountText.text = "";
        if (itemEquippedCountText != null)
            itemEquippedCountText.text = "";
    }
    
    private void UpdateEquipmentInfo()
    {
        var equipment = currentItem as PersonalEquipData;
        if (equipment == null) return;
        
        // 更新装备图标
        if (itemIcon != null)
        {
            itemIcon.sprite = equipment.Icon;
        }
        
        // 加载货币类型图标（装备使用金币）
        if (currencyIcon != null)
        {
            UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>("gold_icon").Completed += (handle) =>
            {
                if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                {
                    currencyIcon.sprite = handle.Result;
                    currencyIcon.gameObject.SetActive(true);
                    Debug.Log("[ItemDetailPanel] 装备货币图标加载成功: 金币");
                }
                else
                {
                    Debug.LogWarning("[ItemDetailPanel] 装备货币图标加载失败: gold_icon");
                    currencyIcon.gameObject.SetActive(false);
                }
            };
        }
        
        // 更新装备名称
        if (itemNameText != null)
        {
            itemNameText.text = equipment.Name;
        }
        
        // 更新稀有度
        if (itemRarityText != null)
        {
            itemRarityText.text = $"{equipment.Rarity.GetDisplayName()}";
        }
        
        // 设置稀有度图标
        SetRarityIcon(equipment.Rarity);
        
        // 设置背景颜色
        SetBackgroundColor(equipment.Rarity);
        
        // 更新属性
        if (itemStatsText != null)
        {
            string statsText = "";
            switch (equipment.Type)
            {
                case EquipType.Necklace:
                    statsText = $"体力加成：+{equipment.StaminaBonus}";
                    break;
                case EquipType.Helmet:
                    statsText = $"体力加成：+{equipment.StaminaBonus}";
                    break;
                case EquipType.Ring:
                    statsText = $"体力加成：+{equipment.StaminaBonus}";
                    break;
                case EquipType.Clothes:
                    statsText = $"体力加成：+{equipment.StaminaBonus}";
                    break;
                case EquipType.Wristband:
                    statsText = $"体力加成：+{equipment.StaminaBonus}";
                    break;
                case EquipType.Belt:
                    statsText = $"体力加成：+{equipment.StaminaBonus}";
                    break;
                case EquipType.Jewelry:
                    statsText = $"体力加成：+{equipment.StaminaBonus}";
                    break;
                case EquipType.Cape:
                    statsText = $"体力加成：+{equipment.StaminaBonus}";
                    break;
                case EquipType.Shoes:
                    statsText = $"体力加成：+{equipment.StaminaBonus}";
                    break;
            }
            itemStatsText.text = statsText;
        }
        
        // 更新描述
        if (itemDescriptionText != null)
        {
            itemDescriptionText.text = equipment.Description;
        }
        
        // 更新等级（装备没有等级）
        if (itemLevelText != null)
        {
            itemLevelText.text = "";
        }
        
        // 更新价值
        if (itemValueText != null)
        {
            itemValueText.text = NetWorthFormatter.FormatValue(equipment.Value);
        }
        
        // 更新身价
        if (itemNetWorthText != null)
        {
            itemNetWorthText.text = NetWorthFormatter.FormatNetWorthWithPrefix(equipment.Value);
        }
        
        // 隐藏锄头相关的文本
        if (itemOwnedCountText != null)
            itemOwnedCountText.text = "";
        if (itemEquippedCountText != null)
            itemEquippedCountText.text = "";
    }
    
    private void UpdateYardDecorInfo()
    {
        var decor = currentItem as PersonalYardDecorData;
        if (decor == null) return;
        
        // 更新装饰图标
        if (itemIcon != null)
        {
            itemIcon.sprite = decor.Icon;
        }
        
        // 更新装饰名称
        if (itemNameText != null)
        {
            itemNameText.text = decor.Name;
        }
        
        // 更新稀有度
        if (itemRarityText != null)
        {
            itemRarityText.text = $"{decor.Rarity.GetDisplayName()}";
        }
        
        // 设置稀有度图标
        SetRarityIcon(decor.Rarity);
        
        // 设置背景颜色
        SetBackgroundColor(decor.Rarity);
        
        // 更新属性
        if (itemStatsText != null)
        {
            itemStatsText.text = $"访客加成：{decor.VisitorBonus}";
        }
        
        // 更新描述
        if (itemDescriptionText != null)
        {
            itemDescriptionText.text = decor.Description;
        }
        
        // 更新等级（装饰没有等级）
        if (itemLevelText != null)
        {
            itemLevelText.text = "";
        }
        
        // 更新价值
        if (itemValueText != null)
        {
            itemValueText.text = NetWorthFormatter.FormatValue(decor.Value);
        }
        
        // 更新身价
        if (itemNetWorthText != null)
        {
            itemNetWorthText.text = NetWorthFormatter.FormatNetWorthWithPrefix(decor.Value);
        }
        
        // 隐藏锄头相关的文本
        if (itemOwnedCountText != null)
            itemOwnedCountText.text = "";
        if (itemEquippedCountText != null)
            itemEquippedCountText.text = "";
    }
    
    private void UpdatePickaxeInfo()
    {
        var pickaxe = currentItem as PickaxeData;
        if (pickaxe == null) return;
        
        // 更新锄头图标
        if (itemIcon != null)
        {
            itemIcon.sprite = pickaxe.Icon;
        }
        
        // 加载货币类型图标（锄头使用锄头图纸）
        if (currencyIcon != null)
        {
            UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>("pickaxe_blueprint_icon").Completed += (handle) =>
            {
                if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                {
                    currencyIcon.sprite = handle.Result;
                    currencyIcon.gameObject.SetActive(true);
                    Debug.Log("[ItemDetailPanel] 锄头货币图标加载成功: 锄头图纸");
                }
                else
                {
                    Debug.LogWarning("[ItemDetailPanel] 锄头货币图标加载失败: pickaxe_blueprint_icon");
                    currencyIcon.gameObject.SetActive(false);
                }
            };
        }
        
        // 更新锄头名称
        if (itemNameText != null)
        {
            itemNameText.text = pickaxe.Name;
        }
        
        // 更新稀有度
        if (itemRarityText != null)
        {
            itemRarityText.text = $"{pickaxe.Rarity.GetDisplayName()}";
        }
        
        // 设置稀有度图标
        SetRarityIcon(pickaxe.Rarity);
        
        // 设置背景颜色
        SetBackgroundColor(pickaxe.Rarity);
        
        // 更新属性
        if (itemStatsText != null)
        {
            itemStatsText.text = $"挖掘力：{pickaxe.Power}";
        }
        
        // 更新描述
        if (itemDescriptionText != null)
        {
            itemDescriptionText.text = pickaxe.Desc;
        }
        
        // 更新等级（锄头没有等级）
        if (itemLevelText != null)
        {
            itemLevelText.text = "";
        }
        
        // 更新价值
        if (itemValueText != null)
        {
            itemValueText.text = NetWorthFormatter.FormatValue(pickaxe.Value);
        }
        
        // 更新身价
        if (itemNetWorthText != null)
        {
            itemNetWorthText.text = NetWorthFormatter.FormatNetWorthWithPrefix(pickaxe.Value);
        }
        
        // 更新拥有数量和已装备数量
        if (itemOwnedCountText != null)
        {
            itemOwnedCountText.text = $"拥有: {pickaxe.TotalOwnedCount}";
        }
        
        if (itemEquippedCountText != null)
        {
            itemEquippedCountText.text = $"已装备：{pickaxe.EquippedCount}";
        }
        
        // 重新计算已装备数量（确保数据准确）
        RecalculatePickaxeEquippedCount(pickaxe);
    }
    
    private void UpdateEquipButton()
    {
        if (equipButton == null) return;
        
        bool isEquipped = false;
        bool canEquip = true;
        string buttonText = "装备";
        
        if (DigManager.Instance != null)
        {
            switch (itemType)
            {
                case ItemType.Treasure:
                    // 检查宝物是否在展台上
                    var treasure = currentItem as TreasureInstance;
                    if (treasure?.Template != null)
                    {
                        // 使用名称和等级比较而不是对象引用比较
                        foreach (var showcase in DigManager.Instance.Player.Showcases)
                        {
                            if (showcase?.Template != null && 
                                showcase.Template.treasureName == treasure.Template.treasureName &&
                                showcase.Level == treasure.Level)
                            {
                                isEquipped = true;
                                break;
                            }
                        }
                    }
                    
                    // 设置按钮文本和状态
                    if (isEquipped)
                    {
                        buttonText = "已装备";
                        canEquip = false;
                    }
                    else
                    {
                        buttonText = "装备";
                        canEquip = true;
                    }
                    break;
                    
                case ItemType.Equipment:
                    // 检查装备是否已装备
                    var equipment = currentItem as PersonalEquipData;
                    if (equipment != null)
                    {
                        var player = DigManager.Instance.Player;
                        switch (equipment.Type)
                        {
                            case EquipType.Necklace: isEquipped = player.Necklace == equipment.ID; break;
                            case EquipType.Helmet: isEquipped = player.Helmet == equipment.ID; break;
                            case EquipType.Ring: isEquipped = player.Ring == equipment.ID; break;
                            case EquipType.Clothes: isEquipped = player.Clothes == equipment.ID; break;
                            case EquipType.Wristband: isEquipped = player.Wristband == equipment.ID; break;
                            case EquipType.Belt: isEquipped = player.Belt == equipment.ID; break;
                            case EquipType.Jewelry: isEquipped = player.Jewelry == equipment.ID; break;
                            case EquipType.Cape: isEquipped = player.Cape == equipment.ID; break;
                            case EquipType.Shoes: isEquipped = player.Shoes == equipment.ID; break;
                        }
                        
                        // 设置按钮文本和状态
                        if (isEquipped)
                        {
                            buttonText = "已装备";
                            canEquip = false;
                        }
                        else
                        {
                            buttonText = "装备";
                            canEquip = true;
                        }
                    }
                    break;
                    
                case ItemType.YardDecor:
                    // 检查装饰是否已装备
                    var decor = currentItem as PersonalYardDecorData;
                    if (decor != null)
                    {
                        var player = DigManager.Instance.Player;
                        switch (decor.Type)
                        {
                            case YardDecorType.Roof: isEquipped = player.Roof == decor.ID; break;
                            case YardDecorType.Wall: isEquipped = player.Wall == decor.ID; break;
                            case YardDecorType.Well: isEquipped = player.Well == decor.ID; break;
                            case YardDecorType.Altar: isEquipped = player.Altar == decor.ID; break;
                            case YardDecorType.Gate: isEquipped = player.Gate == decor.ID; break;
                        }
                        
                        // 设置按钮文本和状态
                        if (isEquipped)
                        {
                            buttonText = "已装备";
                            canEquip = false;
                        }
                        else
                        {
                            buttonText = "装备";
                            canEquip = true;
                        }
                    }
                    break;
                    
                case ItemType.Pickaxe:
                    // 锄头的新逻辑：检查是否已装备，如果已装备则显示"已装备"且不可点击
                    var pickaxe = currentItem as PickaxeData;
                    if (pickaxe != null)
                    {
                        // 检查是否已装备
                        bool pickaxeIsEquipped = false;
                        for (int i = 0; i < DigManager.Instance.Player.PickaxeInstanceSlots.Length; i++)
                        {
                            // 检查InstanceID是否匹配
                            if (DigManager.Instance.Player.PickaxeInstanceSlots[i] == pickaxe.InstanceID)
                            {
                                pickaxeIsEquipped = true;
                                break;
                            }
                        }
                        
                        if (pickaxeIsEquipped)
                        {
                            buttonText = "已装备";
                            canEquip = false;
                        }
                        else
                        {
                            // 检查是否还有空槽位
                            bool hasEmptySlot = false;
                            for (int i = 0; i < DigManager.Instance.Player.PickaxeSlots.Length; i++)
                            {
                                if (DigManager.Instance.Player.PickaxeSlots[i] == 0)
                                {
                                    hasEmptySlot = true;
                                    break;
                                }
                            }
                            
                            if (hasEmptySlot)
                            {
                                buttonText = "装备";
                                canEquip = true;
                            }
                            else
                            {
                                buttonText = "槽位已满";
                                canEquip = false;
                            }
                        }
                    }
                    break;
            }
        }
        
        // 更新按钮文本和状态
        var buttonTextComponent = equipButton.GetComponentInChildren<TMP_Text>();
        if (buttonTextComponent != null)
        {
            // 统一处理所有物品类型的按钮文本和状态
            buttonTextComponent.text = buttonText;
            equipButton.interactable = canEquip;
        }
    }
    
    public void OnEquipClick()
    {
        if (currentItem == null || DigManager.Instance == null) return;
        
        switch (itemType)
        {
            case ItemType.Treasure:
                HandleTreasureEquip();
                break;
            case ItemType.Equipment:
                HandleEquipmentEquip();
                break;
            case ItemType.YardDecor:
                HandleYardDecorEquip();
                break;
            case ItemType.Pickaxe:
                HandlePickaxeEquip();
                break;
        }
        
        // 更新UI
        UpdateEquipButton();
        
        // 通知数据变更
        DigManager.Instance.NotifyPlayerDataChanged();
        
        // 添加：设置完成后关闭 panel（父级panel如果存在也一起关闭）
        if (parentPanel != null)
        {
            parentPanel.SetActive(false);
        }
        if (detailPanel != null)
        {
            detailPanel.SetActive(false);
        }
    }
    
    private void HandleTreasureEquip()
    {
        var treasure = currentItem as TreasureInstance;
        if (treasure == null) return;
        
        if (isFromSlot)
        {
            // 来自展台选择，直接装备到指定展台
            if (targetSlotIndex >= 0 && targetSlotIndex < DigManager.Instance.Player.Showcases.Count)
            {
                // 使用新的展台维护方法
                DigManager.Instance.Player.PlaceTreasureOnShowcase(treasure, targetSlotIndex);
                DigManager.Instance.SavePlayerData();
                Debug.Log($"宝物 {treasure.Template.treasureName} 已装备到展台 {targetSlotIndex}");
            }
        }
        else
        {
            // 来自仓库，找到第一个空展台
            for (int i = 0; i < DigManager.Instance.Player.Showcases.Count; i++)
            {
                if (DigManager.Instance.Player.ShowcaseStatus[i] == 0)
                {
                    // 使用新的展台维护方法
                    DigManager.Instance.Player.PlaceTreasureOnShowcase(treasure, i);
                    DigManager.Instance.SavePlayerData();
                    Debug.Log($"宝物 {treasure.Template.treasureName} 已装备到展台 {i}");
                    break;
                }
            }
        }
        
        // 通知主界面刷新
        var mainMenuUI = FindObjectOfType<MainMenuShowcaseManager>();
        if (mainMenuUI != null)
        {
            mainMenuUI.RefreshShowcases();
            // 刷新selectpanel以更新EquippedIndicator
            mainMenuUI.RefreshSelectPanel();
        }
        
        // 刷新详情面板显示
        UpdateItemInfo();
        
        // 不关闭详情面板，保持打开状态
        Debug.Log("宝物装备完成，详情面板保持打开状态");
    }
    
    private void HandleEquipmentEquip()
    {
        var equipment = currentItem as PersonalEquipData;
        if (equipment == null) return;
        
        if (DigManager.Instance == null) return;
        
        var player = DigManager.Instance.Player;
        
        // 根据装备类型装备到对应槽位
        switch (equipment.Type)
        {
            case EquipType.Necklace:
                player.Necklace = equipment.ID;
                break;
            case EquipType.Helmet:
                player.Helmet = equipment.ID;
                break;
            case EquipType.Ring:
                player.Ring = equipment.ID;
                break;
            case EquipType.Clothes:
                player.Clothes = equipment.ID;
                break;
            case EquipType.Wristband:
                player.Wristband = equipment.ID;
                break;
            case EquipType.Belt:
                player.Belt = equipment.ID;
                break;
            case EquipType.Jewelry:
                player.Jewelry = equipment.ID;
                break;
            case EquipType.Cape:
                player.Cape = equipment.ID;
                break;
            case EquipType.Shoes:
                player.Shoes = equipment.ID;
                break;
        }
        
        DigManager.Instance.SavePlayerData();
        DigManager.Instance.NotifyPlayerDataChanged();
        
        Debug.Log($"装备 {equipment.Name} 已装备到 {equipment.Type} 槽位");
        
        // 通知装备界面刷新
        var dressupUI = FindObjectOfType<PersonalDressupUI>();
        if (dressupUI != null)
        {
            dressupUI.RefreshUI();
            dressupUI.RefreshSelectPanel();
        }
        
        // 通知主界面刷新（如果有体力显示等）
        var mainMenuUI = FindObjectOfType<MainMenuUI>();
        if (mainMenuUI != null)
        {
            mainMenuUI.RefreshAll();
        }
        
        // 刷新详情面板显示
        UpdateItemInfo();
        
        // 不关闭详情面板，保持打开状态
        Debug.Log("装备装备完成，详情面板保持打开状态");
    }
    
    private void HandleYardDecorEquip()
    {
        var decor = currentItem as PersonalYardDecorData;
        if (decor == null || DigManager.Instance == null) return;
        
        var player = DigManager.Instance.Player;
        
        // 根据装饰类型装备到对应位置
        switch (decor.Type)
        {
            case YardDecorType.Roof:
                player.Roof = decor.ID;
                Debug.Log($"装备院子装饰：{decor.Name} 到屋顶");
                break;
            case YardDecorType.Wall:
                player.Wall = decor.ID;
                Debug.Log($"装备院子装饰：{decor.Name} 到墙壁");
                break;
            case YardDecorType.Well:
                player.Well = decor.ID;
                Debug.Log($"装备院子装饰：{decor.Name} 到水井");
                break;
            case YardDecorType.Altar:
                player.Altar = decor.ID;
                Debug.Log($"装备院子装饰：{decor.Name} 到祭坛");
                break;
            case YardDecorType.Gate:
                player.Gate = decor.ID;
                Debug.Log($"装备院子装饰：{decor.Name} 到大门");
                break;
        }
        
        // 保存数据
        DigManager.Instance.SavePlayerData();
        DigManager.Instance.NotifyPlayerDataChanged();
        
        // 通知院子界面刷新
        var yardUI = FindObjectOfType<PersonalYardUI>();
        if (yardUI != null)
        {
            yardUI.RefreshUI();
            yardUI.RefreshSelectPanel();
        }
        
        // 通知主界面刷新（如果有访客数量显示等）
        var mainMenuUI = FindObjectOfType<MainMenuUI>();
        if (mainMenuUI != null)
        {
            mainMenuUI.RefreshAll();
        }
        
        // 刷新详情面板显示
        UpdateItemInfo();
        
        // 不关闭详情面板，保持打开状态
        Debug.Log("院子装饰装备完成，详情面板保持打开状态");
    }
    
    private void HandlePickaxeEquip()
    {
        var pickaxe = currentItem as PickaxeData;
        if (pickaxe == null || DigManager.Instance == null || !isFromSlot || targetSlotIndex < 0) return;
        
        var player = DigManager.Instance.Player;
        
        // 锄头的新逻辑：每个锄头都是独立的，不需要检查数量
        // 直接装备即可
        
        // 装备锄头到指定槽位
        int logicIndex = targetSlotIndex; // 假设targetSlotIndex已经是逻辑索引
        player.PickaxeSlots[logicIndex] = pickaxe.PickaxeID;
        player.PickaxeInstanceSlots[logicIndex] = pickaxe.InstanceID;
        
        // 特殊处理：如果装备的是第一个普通锄头实例（InstanceID=-1）到中间格子，保持-1状态
        if (pickaxe.PickaxeID == 1 && pickaxe.InstanceID == -1 && logicIndex == 4)
        {
            player.PickaxeInstanceSlots[logicIndex] = -1;
        }
        
        // 锄头装备后不从拥有列表中移除，保持与装备/装横一致的行为
        // 玩家可以拥有多个相同ID的锄头，装备一个不影响拥有数量
        
        Debug.Log($"装备锄头：{pickaxe.Name} 到槽位 {logicIndex}，保持拥有数量不变");
        Debug.Log($"当前PickaxeSlots状态: [{string.Join(", ", player.PickaxeSlots)}]");
        Debug.Log($"当前拥有锄头: [{string.Join(", ", player.OwnedPickaxeIDs)}]");
        
        // 保存数据
        DigManager.Instance.SavePlayerData();
        DigManager.Instance.NotifyPlayerDataChanged();
        
        // 立即刷新ItemDetailPanel显示
        UpdatePickaxeInfo();
        UpdateEquipButton();
        
        // 通知锄头界面刷新
        var pickaxeUI = FindObjectOfType<PickaxeUpgradeUI>();
        if (pickaxeUI != null)
        {
            pickaxeUI.RefreshUI(); // 刷新UI
            pickaxeUI.RefreshSelectPanel(); // 刷新选择面板，更新EquippedIndicator
        }
        
        // 不关闭详情面板，保持打开状态
        Debug.Log("装备完成，详情面板保持打开状态");
    }
    
    /// <summary>
    /// 重新计算锄头的已装备数量
    /// </summary>
    private void RecalculatePickaxeEquippedCount(PickaxeData pickaxe)
    {
        if (DigManager.Instance?.Player == null) return;
        
        var player = DigManager.Instance.Player;
        int equippedCount = 0;
        
        // 统计该锄头ID在所有槽位中的装备数量
        for (int i = 0; i < player.PickaxeSlots.Length; i++)
        {
            if (player.PickaxeSlots[i] == pickaxe.PickaxeID)
            {
                equippedCount++;
            }
        }
        
        // 更新锄头数据
        pickaxe.EquippedCount = equippedCount;
        
        // 更新显示
        if (itemEquippedCountText != null)
        {
            itemEquippedCountText.text = $"已装备：{equippedCount}";
        }
    }
    
    public void OnCloseClick()
    {
        if (detailPanel != null)
        {
            detailPanel.SetActive(false);
        }
    }
}
