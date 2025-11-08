using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using YardSystem;  // 🆕 院子系统命名空间

public class PersonalYardUI : MonoBehaviour
{
    public Button roofButton;
    public Button leftWallButton;
    public Button rightWallButton;
    public Button altarButton;
    public Button gateButton;
    public PersonalYardDecorDatabase yardDecorDatabase;
    public UniversalSelectPanel selectPanel;
    [Header("空装饰显示")]
    public Sprite emptyHouseSprite; // 空装饰的sprite
    public Sprite emptyWallSprite;  // 空墙的sprite
    public Sprite emptyWellSprite;  // 空井的sprite
    public Sprite emptyAltarSprite; // 空祭坛的sprite
    public Sprite emptyGateSprite;  // 空门的sprite
    
    [Header("财神按钮")]
    public Button worshipGodButton; // 财神按钮
    public Image godImage; // God按钮的Image组件，用于显示选中的神祇头像
    
    [Header("神祇头像配置")]
    [Tooltip("神祇头像数组，顺序：财神(0), 妈祖(1), 土地爷(2), 星君(3)")]
    public Sprite[] godSprites = new Sprite[4]; // 神祇头像数组
    
    [Header("物品详情面板")]
    public GameObject itemDetailPanel; // 物品详情面板
    
    private YardDecorType currentSelectingType;

    void Start()
    {
        Debug.Log("[PersonalYardUI] Start方法开始");
        
        if (selectPanel != null && selectPanel.selectPanel != null)
            selectPanel.selectPanel.SetActive(false); // 确保初始隐藏
        
        // 检查按钮引用
        if (roofButton == null) Debug.LogError("[PersonalYardUI] roofButton 为空！");
        if (leftWallButton == null) Debug.LogError("[PersonalYardUI] leftWallButton 为空！");
        if (rightWallButton == null) Debug.LogError("[PersonalYardUI] rightWallButton 为空！");
        if (altarButton == null) Debug.LogError("[PersonalYardUI] altarButton 为空！");
        if (gateButton == null) Debug.LogError("[PersonalYardUI] gateButton 为空！");
        
        // 设置按钮点击事件
        roofButton?.onClick.AddListener(() => {
            Debug.Log("[PersonalYardUI] Roof按钮被点击");
            ShowSelectPanel(YardDecorType.Roof);
        });
        leftWallButton?.onClick.AddListener(() => {
            Debug.Log("[PersonalYardUI] LeftWall按钮被点击");
            ShowSelectPanel(YardDecorType.Wall);
        });
        rightWallButton?.onClick.AddListener(() => {
            Debug.Log("[PersonalYardUI] RightWall按钮被点击");
            ShowSelectPanel(YardDecorType.Well);
        });
        altarButton?.onClick.AddListener(() => {
            Debug.Log("[PersonalYardUI] Altar按钮被点击");
            ShowSelectPanel(YardDecorType.Altar);
        });
        gateButton?.onClick.AddListener(() => {
            Debug.Log("[PersonalYardUI] Gate按钮被点击");
            ShowSelectPanel(YardDecorType.Gate);
        });
        
        // 设置财神按钮
        if (worshipGodButton != null)
        {
            worshipGodButton.onClick.AddListener(OnWorshipGodClick);
        }
        
        
        RefreshUI();
        Debug.Log("[PersonalYardUI] Start方法完成");
    }
    void OnEnable()
    {
        if (selectPanel != null && selectPanel.selectPanel != null)
            selectPanel.selectPanel.SetActive(false); // 确保初始隐藏
        
        // 订阅玩家数据变更事件，确保神祇选择同步
        if (DigManager.Instance != null)
        {
            DigManager.OnPlayerDataChanged += RefreshUI;
        }
        
        RefreshUI();
    }
    
    void OnDisable()
    {
        // 取消订阅防止内存泄漏
        if (DigManager.Instance != null)
        {
            DigManager.OnPlayerDataChanged -= RefreshUI;
        }
    }

    public void RefreshUI()
    {
        Debug.Log("[PersonalYardUI] RefreshUI开始");
        var player = DigManager.Instance.Player;
        var db = yardDecorDatabase;

        Debug.Log($"[RefreshUI] 玩家装饰状态 - Roof:{player.Roof}, Wall:{player.Wall}, Well:{player.Well}, Altar:{player.Altar}, Gate:{player.Gate}");
        
        // 确保按钮映射正确
        SetButtonIcon(roofButton, player.Roof);
        SetButtonIcon(leftWallButton, player.Wall);  // 左墙显示Wall
        SetButtonIcon(rightWallButton, player.Well); // 右墙显示Well
        SetButtonIcon(altarButton, player.Altar);
        SetButtonIcon(gateButton, player.Gate);
        
        // 更新God按钮的sprite以匹配拜神界面选择的神祇
        UpdateGodButtonSprite();
        
        Debug.Log("[PersonalYardUI] RefreshUI完成");
    }

    void SetButtonIcon(Button btn, int decorId)
    {
        if (btn == null) return;
        var img = btn.GetComponent<Image>();
        if (img == null) return;
        var txt = btn.GetComponentInChildren<TMP_Text>();
        if (txt == null) return;
        
        if (decorId >= 0 && yardDecorDatabase != null)
        {
            var decor = yardDecorDatabase.GetDecorById(decorId);
            if (decor != null && decor.Icon != null)
            {
                img.sprite = decor.Icon;
                txt.color = Color.clear;
            }
            else
            {
                img.sprite = GetEmptySpriteForButton(btn);
                txt.color = Color.white;
            }
        }
        else
        {
            img.sprite = GetEmptySpriteForButton(btn);
            txt.color = Color.white;
        }
    }
    
    Sprite GetEmptySpriteForButton(Button btn)
    {
        // 根据按钮类型返回对应的空sprite
        if (btn == roofButton)
            return emptyHouseSprite ?? emptyHouseSprite;
        else if (btn == leftWallButton)
            return emptyWallSprite ?? emptyHouseSprite;
        else if (btn == rightWallButton)
            return emptyWellSprite ?? emptyHouseSprite;
        else if (btn == altarButton)
            return emptyAltarSprite ?? emptyHouseSprite;
        else if (btn == gateButton)
            return emptyGateSprite ?? emptyHouseSprite;
        else
            return emptyHouseSprite; // 默认使用emptyHouseSprite
    }

    void ShowSelectPanel(YardDecorType type)
    {
        Debug.Log($"[ShowSelectPanel] 开始显示选择面板，类型: {type}");
        
        currentSelectingType = type;
        
        if (selectPanel == null)
        {
            Debug.LogError("[ShowSelectPanel] selectPanel 为空！");
            return;
        }
        
        if (yardDecorDatabase == null)
        {
            Debug.LogError("[ShowSelectPanel] yardDecorDatabase 为空！");
            return;
        }
        
        var player = DigManager.Instance.Player;
        if (player == null)
        {
            Debug.LogError("[ShowSelectPanel] player 为空！");
            return;
        }
        
        var owned = player.OwnedYardDecorIDs;
        Debug.Log($"[ShowSelectPanel] 玩家拥有的装饰ID: {string.Join(",", owned)}");
        
        // 显示所有装饰，不管是否已装备
        var allDecors = yardDecorDatabase.AllDecors.FindAll(d => d.Type == type && owned.Contains(d.ID));
        
        // 按稀有度从高到低排序（稀有度数值越大越稀有）
        allDecors.Sort((a, b) => {
            int rarityCompare = b.Rarity.CompareTo(a.Rarity);
            if (rarityCompare != 0) return rarityCompare;
            // 稀有度相同时按访客加成从高到低排序
            return b.VisitorBonus.CompareTo(a.VisitorBonus);
        });
        
        Debug.Log($"[ShowSelectPanel] 类型={type}, 拥有的装饰={string.Join(",", owned)}，allDecors={string.Join(",", allDecors.ConvertAll(d=>d.ID.ToString()))}，已按稀有度排序");
        
        if (allDecors.Count == 0)
        {
            Debug.LogWarning($"[ShowSelectPanel] 没有找到可用的装饰，类型: {type}");
            // 即使没有可用装饰，也显示空面板
        }
        
        selectPanel.Show(
            allDecors,
            d => d.Icon,
            d => d.Name,
            null,
            idx => { 
                // 点击物品时打开详情面板而不是直接选择
                Debug.Log($"点击装饰 {allDecors[idx].Name}，打开详情面板");
                if (itemDetailPanel != null)
                {
                    var detailPanelComponent = itemDetailPanel.GetComponent<ItemDetailPanel>();
                    if (detailPanelComponent != null)
                    {
                        detailPanelComponent.ShowItemDetail(allDecors[idx], ItemType.YardDecor, true, (int)type);
                        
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
            () => { OnSelectDecor(type, -1); },
            d => {
                // 判断装饰是否已装备
                switch (type)
                {
                    case YardDecorType.Roof: return player.Roof == d.ID;
                    case YardDecorType.Wall: return player.Wall == d.ID;
                    case YardDecorType.Well: return player.Well == d.ID;
                    case YardDecorType.Altar: return player.Altar == d.ID;
                    case YardDecorType.Gate: return player.Gate == d.ID;
                    default: return false;
                }
            },
            true, // 显示EquippedIndicator
            null, // onItemClick
            false, // 不播放显示动画
            false, // 不播放关闭动画
            d => d.Rarity // 获取院子装饰稀有度，用于设置背景颜色
        );
    }

    void OnSelectDecor(YardDecorType type, int id)
    {
        var player = DigManager.Instance.Player;
        switch(type)
        {
            case YardDecorType.Roof: player.Roof = id; break;
            case YardDecorType.Wall: player.Wall = id; break;
            case YardDecorType.Well: player.Well = id; break;
            case YardDecorType.Altar: player.Altar = id; break;
            case YardDecorType.Gate: player.Gate = id; break;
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
    
    public void OnWorshipGodClick()
    {
        Debug.Log("[PersonalYardUI] 财神按钮被点击，进入拜财神界面");
        UnityEngine.SceneManagement.SceneManager.LoadScene("拜财神界面");
    }

    void UpdateGodButtonSprite()
    {
        if (godImage == null)
        {
            Debug.LogWarning("[PersonalYardUI] godImage引用为空，无法更新神祇sprite");
            return;
        }
        
        var player = DigManager.Instance?.Player;
        if (player == null)
        {
            Debug.LogWarning("[PersonalYardUI] 无法获取玩家数据");
            return;
        }
        
        // 获取玩家选择的神祇sprite
        Sprite selectedGodSprite = GetSelectedGodSprite(player.SelectedGodIndex);
        if (selectedGodSprite != null)
        {
            godImage.sprite = selectedGodSprite;
            Debug.Log($"[PersonalYardUI] 更新God按钮sprite为神祇索引: {player.SelectedGodIndex}");
        }
        else
        {
            Debug.LogWarning($"[PersonalYardUI] 无法获取神祇索引{player.SelectedGodIndex}的sprite");
        }
    }
    
    Sprite GetSelectedGodSprite(int godIndex)
    {
        // 从Inspector配置的神祇头像数组中获取
        if (godSprites != null && godIndex >= 0 && godIndex < godSprites.Length)
        {
            Sprite sprite = godSprites[godIndex];
            if (sprite != null)
            {
                return sprite;
            }
            else
            {
                Debug.LogWarning($"[PersonalYardUI] 神祇索引{godIndex}的头像未在Inspector中设置");
            }
        }
        
        // 如果Inspector中没有配置，返回默认头像（财神）
        if (godSprites != null && godSprites.Length > 0 && godSprites[0] != null)
        {
            Debug.Log($"[PersonalYardUI] 使用默认神祇头像（财神）");
            return godSprites[0];
        }
        
        Debug.LogWarning($"[PersonalYardUI] 无法获取神祇索引{godIndex}的头像，请在Inspector中配置godSprites数组");
        return null;
    }

    void OnGoBack()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene("主界面");
    }
} 