using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.SceneManagement;

public class PersonalDressupUI : MonoBehaviour
{
    public Button helmetButton;  // 头部
    public Button clothesButton;  // 衣服
    public Button shoesButton;  // 鞋履
    public Button necklaceButton;  // 项链
    public Button WristbandButton;  // 护腕
    public Button beltButton;  // 腰带
    public Button ringButton;  // 戒指
    public Button JewelryButton;  // 宝珠
    public Button capeButton;  // 斗篷
    
    public Button PickAxeButton; // 锄头
    
    
    public Button goBackButton; // 回主界面按钮
    public Image avatarImage; // 玩家形象
    public PersonalEquipDatabase equipDatabase;
    public UniversalSelectPanel selectPanel;
    public Sprite emptyArmorSprite;
    
    [Header("物品详情面板")]
    public GameObject itemDetailPanel; // 物品详情面板
    
    private EquipType currentSelectingType;

    void Start()
    {
        if (selectPanel != null && selectPanel.selectPanel != null)
            selectPanel.selectPanel.SetActive(false); // 确保初始隐藏
        
        helmetButton.onClick.AddListener(() => ShowSelectPanel(EquipType.Helmet));
        clothesButton.onClick.AddListener(() => ShowSelectPanel(EquipType.Clothes));
        shoesButton.onClick.AddListener(() => ShowSelectPanel(EquipType.Shoes));
        necklaceButton.onClick.AddListener(() => ShowSelectPanel(EquipType.Necklace));
        WristbandButton.onClick.AddListener(() => ShowSelectPanel(EquipType.Wristband));
        beltButton.onClick.AddListener(() => ShowSelectPanel(EquipType.Belt));
        ringButton.onClick.AddListener(() => ShowSelectPanel(EquipType.Ring));
        JewelryButton.onClick.AddListener(() => ShowSelectPanel(EquipType.Jewelry));
        capeButton.onClick.AddListener(() => ShowSelectPanel(EquipType.Cape));
        
        if (PickAxeButton != null) PickAxeButton.onClick.AddListener(OnPickAxe);
        
        if (goBackButton != null)
            goBackButton.onClick.AddListener(OnGoBack);
        
        RefreshUI();
    }

    void OnEnable()
    {
        if (selectPanel != null && selectPanel.selectPanel != null)
            selectPanel.selectPanel.SetActive(false); // 确保初始隐藏
        RefreshUI();
    }

    public void RefreshUI()
    {
        var player = DigManager.Instance.Player;
        // 设置每个装备按钮的sprite
        SetButtonIcon(necklaceButton, player.Necklace);
        SetButtonIcon(helmetButton, player.Helmet);
        SetButtonIcon(ringButton, player.Ring);
        SetButtonIcon(clothesButton, player.Clothes);
        SetButtonIcon(WristbandButton, player.Wristband);
        SetButtonIcon(beltButton, player.Belt);
        SetButtonIcon(JewelryButton, player.Jewelry);
        SetButtonIcon(capeButton, player.Cape);
        SetButtonIcon(shoesButton, player.Shoes);
        // 可扩展：根据装备改变avatarImage
    }

    void SetButtonIcon(Button btn, int equipId)
    {
        if (btn == null) return;
        
        // 查找Background和equipmentSprite组件
        Transform backgroundTransform = btn.transform.Find("Background");
        Transform equipmentSpriteTransform = btn.transform.Find("equipmentSprite");
        
        Image backgroundImg = backgroundTransform?.GetComponent<Image>();
        Image equipmentSpriteImg = equipmentSpriteTransform?.GetComponent<Image>();
        
        if (equipmentSpriteImg == null)
        {
            // 如果找不到equipmentSprite，使用旧的方式（跳过第一个Image，即Background）
            var images = btn.GetComponentsInChildren<Image>();
            equipmentSpriteImg = images.Where(i => i.gameObject != btn.gameObject && i != backgroundImg).FirstOrDefault();
        }
        
        if (equipmentSpriteImg == null) return;
        
        var txt = btn.GetComponentInChildren<TMP_Text>();
        if (txt == null) return;
        
        if (equipId >= 0 && equipDatabase != null)
        {
            var equip = equipDatabase.GetEquipById(equipId);
            if (equip != null && equip.Icon != null)
            {
                // 设置装备精灵到equipmentSprite
                equipmentSpriteImg.sprite = equip.Icon;
                txt.color = Color.clear;
                
                // 设置背景颜色根据装备稀有度
                if (backgroundImg != null && GameConfigManager.Instance != null)
                {
                    Color rarityColor = GameConfigManager.Instance.GetRarityColor(equip.Rarity);
                    backgroundImg.color = rarityColor;
                    Debug.Log($"[PersonalDressupUI] 设置装备按钮背景颜色: {equip.Name}, 稀有度={equip.Rarity}, 颜色={rarityColor}");
                }
            }
            else
            {
                // 没有装备时显示空装备精灵
                equipmentSpriteImg.sprite = emptyArmorSprite;
                txt.color = Color.black;
                
                // 设置背景为默认颜色（白色）
                if (backgroundImg != null)
                {
                    backgroundImg.color = Color.white;
                }
            }
        }
        else
        {
            // 没有装备时显示空装备精灵
            equipmentSpriteImg.sprite = emptyArmorSprite;
            txt.color = Color.black;
            
            // 设置背景为默认颜色（白色）
            if (backgroundImg != null)
            {
                backgroundImg.color = Color.white;
            }
        }
    }
    
    void OnPickAxe()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene("锄头装配");
    }

    void ShowSelectPanel(EquipType type)
    {
        currentSelectingType = type;
        var player = DigManager.Instance.Player;
        var owned = player.OwnedEquipIDs;
        
        // 显示所有装备，不管是否已装备
        var allEquips = equipDatabase.AllEquips.FindAll(e => e.Type == type && owned.Contains(e.ID));
        
        // 按稀有度从高到低排序（稀有度数值越大越稀有）
        allEquips.Sort((a, b) => {
            int rarityCompare = b.Rarity.CompareTo(a.Rarity);
            if (rarityCompare != 0) return rarityCompare;
            // 稀有度相同时按价值从高到低排序
            return b.Value.CompareTo(a.Value);
        });
        
        Debug.Log($"[ShowSelectPanel] type={type}, owned={string.Join(",", owned)}，allEquips={string.Join(",", allEquips.ConvertAll(e=>e.ID.ToString()))}，已按稀有度排序");
        
        selectPanel.Show(
            allEquips,
            e => e.Icon,
            e => e.Name,
            null, // 不传Desc
            idx => { 
                // 点击物品时打开详情面板而不是直接选择
                Debug.Log($"点击装备 {allEquips[idx].Name}，打开详情面板");
                if (itemDetailPanel != null)
                {
                    var detailPanelComponent = itemDetailPanel.GetComponent<ItemDetailPanel>();
                    if (detailPanelComponent != null)
                    {
                        detailPanelComponent.ShowItemDetail(allEquips[idx], ItemType.Equipment, true, (int)type);
                        
                        //添加：将打开itemDetailPanel的父级Panel传入，方便选择完成后关闭
                        detailPanelComponent.parentPanel = selectPanel.gameObject;
                    }
                    else
                    {
                        Debug.LogError("ItemDetailPanel组件未找到！");
                    }
                }
                else
                {
                    Debug.LogError("itemDetailPanel未设置！");
                }
                // 不关闭selectpanel，让详情面板覆盖在上面
            },
            true, // 显示清空按钮
            () => { OnSelectEquip(type, -1); },
            e => {
                // 判断装备是否已装备
                switch (type)
                {
                    case EquipType.Necklace: return player.Necklace == e.ID;
                    case EquipType.Helmet: return player.Helmet == e.ID;
                    case EquipType.Ring: return player.Ring == e.ID;
                    case EquipType.Clothes: return player.Clothes == e.ID;
                    case EquipType.Wristband: return player.Wristband == e.ID;
                    case EquipType.Belt: return player.Belt == e.ID;
                    case EquipType.Jewelry: return player.Jewelry == e.ID;
                    case EquipType.Cape: return player.Cape == e.ID;
                    case EquipType.Shoes: return player.Shoes == e.ID;
                    default: return false;
                }
            },
            true, // 显示EquippedIndicator
            null, // onItemClick
            false, // 不播放显示动画
            false, // 不播放关闭动画
            e => e.Rarity // 获取装备稀有度，用于设置背景颜色
        );
    }

    void OnSelectEquip(EquipType type, int id)
    {
        var player = DigManager.Instance.Player;
        switch(type)
        {
            case EquipType.Necklace: player.Necklace = id; break;
            case EquipType.Helmet: player.Helmet = id; break;
            case EquipType.Ring: player.Ring = id; break;
            case EquipType.Clothes: player.Clothes = id; break;
            case EquipType.Wristband: player.Wristband = id; break;
            case EquipType.Belt: player.Belt = id; break;
            case EquipType.Jewelry: player.Jewelry = id; break;
            case EquipType.Cape: player.Cape = id; break;
            case EquipType.Shoes: player.Shoes = id; break;
        }
        DigManager.Instance.SavePlayerData();
        DigManager.Instance.NotifyPlayerDataChanged();
        RefreshUI();
        // 刷新selectpanel以更新EquippedIndicator
        RefreshSelectPanel();
    }

    public void RefreshSelectPanel()
    {
        // 如果selectpanel当前是打开的，则刷新它
        if (selectPanel != null && selectPanel.selectPanel != null && selectPanel.selectPanel.activeInHierarchy)
        {
            // 先关闭面板，然后重新显示
            selectPanel.selectPanel.SetActive(false);
            ShowSelectPanel(currentSelectingType);
        }
    }

    void OnDisable()
    {
        DigManager.Instance.SavePlayerData(); // 离开界面时再保存一次，确保装备状态写入
    }

    void OnGoBack()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene("主界面");
    }
} 