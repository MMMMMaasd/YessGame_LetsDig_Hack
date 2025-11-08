using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UnifiedItemSelectPanel : MonoBehaviour
{
    [Header("物品选择面板")]
    public GameObject selectPanel;
    public Transform itemListParent;
    public GameObject itemPrefab;
    public Button closeButton;
    public TMP_Text panelTitleText;
    
    [Header("物品详情面板")]
    public GameObject itemDetailPanel; // 改为GameObject类型
    
    private ItemType currentItemType = ItemType.Treasure;
    private bool isFromSlot = false;
    private int targetSlotIndex = -1;
    
    private void Start()
    {
        if (closeButton != null)
            closeButton.onClick.AddListener(OnCloseClick);
            
        // 确保面板在开始时是关闭的
        if (selectPanel != null)
        {
            selectPanel.SetActive(false);
        }
    }
    
    public void ShowItemSelect(ItemType itemType, bool fromSlot = false, int slotIndex = -1)
    {
        currentItemType = itemType;
        isFromSlot = fromSlot;
        targetSlotIndex = slotIndex;
        
        Debug.Log($"UnifiedItemSelectPanel: 打开物品选择面板，类型={itemType}, 来自槽位={fromSlot}, 槽位索引={slotIndex}");
        
        if (selectPanel != null)
        {
            selectPanel.SetActive(true);
            UpdatePanelTitle();
            RefreshItemList();
        }
        else
        {
            Debug.LogError("UnifiedItemSelectPanel: selectPanel未设置！");
        }
    }
    
    private void UpdatePanelTitle()
    {
        if (panelTitleText != null)
        {
            switch (currentItemType)
            {
                case ItemType.Treasure:
                    panelTitleText.text = "宝物仓库";
                    break;
                case ItemType.Equipment:
                    panelTitleText.text = "装备仓库";
                    break;
                case ItemType.YardDecor:
                    panelTitleText.text = "装饰仓库";
                    break;
            }
        }
    }
    
    private void RefreshItemList()
    {
        Debug.Log("UnifiedItemSelectPanel: 开始刷新物品列表");
        
        if (itemListParent == null)
        {
            Debug.LogError("UnifiedItemSelectPanel: itemListParent未设置！");
            return;
        }
        
        if (itemPrefab == null)
        {
            Debug.LogError("UnifiedItemSelectPanel: itemPrefab未设置！");
            return;
        }
        
        // 设置GridLayoutGroup
        var gridLayout = itemListParent.GetComponent<GridLayoutGroup>();
        if (gridLayout != null)
        {
            gridLayout.cellSize = new Vector2(180, 220);
            gridLayout.spacing = new Vector2(30, 30);
            gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            gridLayout.constraintCount = 3;
            Debug.Log("UnifiedItemSelectPanel: 设置GridLayoutGroup完成");
        }
        else
        {
            Debug.LogWarning("UnifiedItemSelectPanel: itemListParent没有GridLayoutGroup组件");
        }
        
        // 清空现有内容
        foreach (Transform child in itemListParent)
        {
            Destroy(child.gameObject);
        }
        
        if (DigManager.Instance == null)
        {
            Debug.LogError("UnifiedItemSelectPanel: DigManager.Instance为空！");
            return;
        }
        
        // 获取所有物品
        var allItems = new List<object>();
        
        switch (currentItemType)
        {
            case ItemType.Treasure:
                // 获取所有宝物
                Debug.Log($"UnifiedItemSelectPanel: 玩家库存中有 {DigManager.Instance.Player.Inventory.Count} 个宝物");
                foreach (var treasure in DigManager.Instance.Player.Inventory)
                {
                    if (treasure != null && treasure.Template != null)
                    {
                        allItems.Add(treasure);
                        Debug.Log($"UnifiedItemSelectPanel: 添加宝物 {treasure.Template.treasureName} Lv.{treasure.Level}");
                    }
                }
                break;
                
            case ItemType.Equipment:
                // 获取所有装备（这里需要根据你的装备系统来实现）
                // 暂时为空
                break;
                
            case ItemType.YardDecor:
                // 获取所有装饰（这里需要根据你的装饰系统来实现）
                // 暂时为空
                break;
        }
        
        Debug.Log($"UnifiedItemSelectPanel: 总共找到 {allItems.Count} 个物品");
        
        // 创建物品列表
        for (int i = 0; i < allItems.Count; i++)
        {
            var item = allItems[i];
            var itemObj = Instantiate(itemPrefab, itemListParent);
            
            // 确保物品对象是激活的
            itemObj.SetActive(true);
            
            // 参考UniversalSelectPanel的做法，强制设置缩放和位置
            itemObj.transform.localScale = Vector3.one;
            var rect = itemObj.GetComponent<RectTransform>();
            if (rect != null) {
                rect.anchorMin = new Vector2(0, 1);
                rect.anchorMax = new Vector2(0, 1);
                rect.pivot = new Vector2(0, 1);
                rect.anchoredPosition = Vector2.zero;
                rect.localScale = Vector3.one;
            }
            
            Debug.Log($"UnifiedItemSelectPanel: 创建物品 {i}: {item}");
            
            // 设置物品图标
            var iconImage = itemObj.transform.Find("Icon")?.GetComponent<Image>();
            if (iconImage != null)
            {
                SetItemIcon(iconImage, item);
                // 确保图标是激活的
                iconImage.gameObject.SetActive(true);
            }
            else
            {
                Debug.LogWarning($"UnifiedItemSelectPanel: 物品 {i} 没有找到Icon子物体");
            }
            
            // 设置物品名称
            var nameText = itemObj.transform.Find("Name")?.GetComponent<TMP_Text>();
            if (nameText != null)
            {
                SetItemName(nameText, item);
                // 确保名称是激活的
                nameText.gameObject.SetActive(true);
            }
            else
            {
                Debug.LogWarning($"UnifiedItemSelectPanel: 物品 {i} 没有找到Name子物体");
            }
            
            // 设置已装备指示器
            var equippedIndicator = itemObj.transform.Find("EquippedIndicator");
            if (equippedIndicator != null)
            {
                bool isEquipped = CheckItemEquipped(item);
                equippedIndicator.gameObject.SetActive(isEquipped);
            }
            
            // 设置点击事件
            var button = itemObj.GetComponent<Button>();
            if (button != null)
            {
                int index = i; // 捕获循环变量
                button.onClick.AddListener(() => OnItemClick(item));
                // 确保按钮是激活的
                button.gameObject.SetActive(true);
                Debug.Log($"UnifiedItemSelectPanel: 为物品 {i} 设置点击事件");
            }
            else
            {
                Debug.LogWarning($"UnifiedItemSelectPanel: 物品 {i} 没有Button组件");
            }
        }
        
        // 强制刷新布局
        Canvas.ForceUpdateCanvases();
        if (itemListParent is RectTransform rectTransform)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(rectTransform);
        }
    }
    
    private void SetItemIcon(Image iconImage, object item)
    {
        switch (currentItemType)
        {
            case ItemType.Treasure:
                var treasure = item as TreasureInstance;
                if (treasure != null && treasure.Template != null)
                {
                    iconImage.sprite = treasure.Template.FullSprite;
                    Debug.Log($"UnifiedItemSelectPanel: 设置宝物图标 {treasure.Template.treasureName}");
                }
                break;
                
            case ItemType.Equipment:
                var equipment = item as PersonalEquipData;
                if (equipment != null)
                {
                    iconImage.sprite = equipment.Icon;
                }
                break;
                
            case ItemType.YardDecor:
                var decor = item as PersonalYardDecorData;
                if (decor != null)
                {
                    iconImage.sprite = decor.Icon;
                }
                break;
        }
    }
    
    private void SetItemName(TMP_Text nameText, object item)
    {
        switch (currentItemType)
        {
            case ItemType.Treasure:
                var treasure = item as TreasureInstance;
                if (treasure != null && treasure.Template != null)
                {
                    nameText.text = $"{treasure.Template.treasureName} Lv.{treasure.Level}";
                    Debug.Log($"UnifiedItemSelectPanel: 设置宝物名称 {nameText.text}");
                }
                break;
                
            case ItemType.Equipment:
                var equipment = item as PersonalEquipData;
                if (equipment != null)
                {
                    nameText.text = equipment.Name;
                }
                break;
                
            case ItemType.YardDecor:
                var decor = item as PersonalYardDecorData;
                if (decor != null)
                {
                    nameText.text = decor.Name;
                }
                break;
        }
    }
    
    private bool CheckItemEquipped(object item)
    {
        switch (currentItemType)
        {
            case ItemType.Treasure:
                var treasure = item as TreasureInstance;
                if (treasure != null)
                {
                    // 检查宝物是否在展台上
                    foreach (var showcase in DigManager.Instance.Player.Showcases)
                    {
                        if (showcase == treasure)
                        {
                            return true;
                        }
                    }
                }
                break;
                
            case ItemType.Equipment:
                // 装备系统待实现
                break;
                
            case ItemType.YardDecor:
                // 装饰系统待实现
                break;
        }
        
        return false;
    }
    
    private void OnItemClick(object item)
    {
        Debug.Log($"UnifiedItemSelectPanel: 点击物品 {item}");
        
        if (itemDetailPanel != null)
        {
            // 获取ItemDetailPanel组件
            var detailPanelComponent = itemDetailPanel.GetComponent<ItemDetailPanel>();
            if (detailPanelComponent != null)
            {
                detailPanelComponent.ShowItemDetail(item, currentItemType, isFromSlot, targetSlotIndex);
                Debug.Log($"UnifiedItemSelectPanel: 打开物品详情面板");
            }
            else
            {
                Debug.LogError("UnifiedItemSelectPanel: itemDetailPanel上没有ItemDetailPanel组件！");
            }
        }
        else
        {
            Debug.LogError("UnifiedItemSelectPanel: itemDetailPanel未设置！");
        }
    }
    
    public void OnCloseClick()
    {
        Debug.Log("UnifiedItemSelectPanel: 关闭选择面板");
        if (selectPanel != null)
        {
            selectPanel.SetActive(false);
        }
    }
} 