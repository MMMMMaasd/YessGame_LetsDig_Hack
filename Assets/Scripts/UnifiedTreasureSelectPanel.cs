using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UnifiedTreasureSelectPanel : MonoBehaviour
{
    [Header("宝物选择面板")]
    public GameObject selectPanel;
    public Transform treasureListParent;
    public GameObject treasureItemPrefab;
    public Button closeButton;
    
    [Header("宝物详情面板")]
    public TreasureDetailPanel treasureDetailPanel;
    
    private bool isFromShowcase = false;
    private int targetShowcaseIndex = -1;
    
    private void Start()
    {
        if (closeButton != null)
            closeButton.onClick.AddListener(OnCloseClick);
    }
    
    public void ShowTreasureSelect(bool fromShowcase = false, int showcaseIndex = -1)
    {
        isFromShowcase = fromShowcase;
        targetShowcaseIndex = showcaseIndex;
        
        if (selectPanel != null)
        {
            selectPanel.SetActive(true);
            RefreshTreasureList();
        }
    }
    
    private void RefreshTreasureList()
    {
        if (treasureListParent == null || treasureItemPrefab == null) return;
        
        // 清空现有内容
        foreach (Transform child in treasureListParent)
        {
            Destroy(child.gameObject);
        }
        
        if (DigManager.Instance == null) return;
        
        // 获取所有宝物
        var allTreasures = new List<TreasureInstance>();
        
        // 收集所有未被装备的宝物
        var equippedTreasures = new HashSet<TreasureInstance>();
        Debug.Log($"[UnifiedTreasureSelectPanel] 检查Showcases列表，数量: {DigManager.Instance.Player.Showcases.Count}");
        for (int i = 0; i < DigManager.Instance.Player.Showcases.Count; i++)
        {
            var t = DigManager.Instance.Player.Showcases[i];
            Debug.Log($"[UnifiedTreasureSelectPanel] Showcases[{i}]: {(t != null ? t.Template?.treasureName : "null")}, ShowcaseStatus[{i}]: {DigManager.Instance.Player.ShowcaseStatus[i]}");
            if (t != null && t.Template != null)
            {
                equippedTreasures.Add(t);
            }
        }
        Debug.Log($"[UnifiedTreasureSelectPanel] 已装备宝物数量: {equippedTreasures.Count}");
        
        // 添加所有宝物（包括已装备的）
        foreach (var treasure in DigManager.Instance.Player.Inventory)
        {
            if (treasure != null && treasure.Template != null)
            {
                allTreasures.Add(treasure);
            }
        }
        
        // 创建宝物列表
        for (int i = 0; i < allTreasures.Count; i++)
        {
            var treasure = allTreasures[i];
            var item = Instantiate(treasureItemPrefab, treasureListParent);
            
            // 设置宝物图标
            var iconImage = item.transform.Find("Icon")?.GetComponent<Image>();
            if (iconImage != null)
            {
                iconImage.sprite = treasure.Template.FullSprite;
            }
            
            // 设置宝物名称和等级
            var nameText = item.transform.Find("Name")?.GetComponent<TMP_Text>();
            if (nameText != null)
            {
                nameText.text = $"{treasure.Template.treasureName} Lv.{treasure.Level}";
            }
            
            // 设置已装备指示器
            var equippedIndicator = item.transform.Find("EquippedIndicator");
            if (equippedIndicator != null)
            {
                equippedIndicator.gameObject.SetActive(equippedTreasures.Contains(treasure));
            }
            
            // 设置点击事件
            var button = item.GetComponent<Button>();
            if (button != null)
            {
                int index = i; // 捕获循环变量
                button.onClick.AddListener(() => OnTreasureItemClick(treasure));
            }
        }
    }
    
    private void OnTreasureItemClick(TreasureInstance treasure)
    {
        if (treasureDetailPanel != null)
        {
            treasureDetailPanel.ShowTreasureDetail(treasure, isFromShowcase, targetShowcaseIndex);
        }
    }
    
    public void OnCloseClick()
    {
        if (selectPanel != null)
        {
            selectPanel.SetActive(false);
        }
    }
} 