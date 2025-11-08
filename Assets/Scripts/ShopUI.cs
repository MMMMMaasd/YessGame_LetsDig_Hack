using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public enum ShopTabType { Pickaxe, Equip, YardDecor }

public class ShopUI : MonoBehaviour, IUIRefreshable
{
    public Button pickaxeTabButton;
    public Button equipTabButton;
    public Button yardDecorTabButton;
    public GameObject goldButton; // 顶部金币按钮
    
    [Header("顶部显示")]
    public TMP_Text goldText; // 金币显示文本
    public TMP_Text netWorthText; // 身价显示文本
    public Transform itemListParent;
    public GameObject itemPrefab;
    public GameObject detailPanel;
    public Image detailIcon;
    public Image treasureIconBack; // 宝物背景（TreasureIcon_back）
    public TMP_Text detailName;
    public TMP_Text detailDesc;
    public TMP_Text detailPrice;
    public Button buyButton;
    public Button closeDetailButton;
    public TMP_Text detailLevel;
    public TMP_Text detailRarityText; // RarityText - 显示物品稀有度
    public Image detailRarityIcon; // RarityIcon - 显示物品稀有度图标
    public TMP_Text ownedCountText;
    public TMP_Text detailValue; // 物品价值显示
    public TMP_Text infoText; // InfoText - 显示不同物品类型的特定信息
    public PickaxeDatabase pickaxeDatabase;
    public PersonalEquipDatabase equipDatabase;
    public PersonalYardDecorDatabase yardDecorDatabase;
    
    [Header("NoGold Popup")]
    public GameObject noGoldPopup; // NoGoldPopup弹窗
    public Button buttonAD; // 观看广告按钮
    public Button buttonBack; // 返回按钮

    private ShopTabType currentTab = ShopTabType.Pickaxe;
    private int selectedItemId = -1;
    private ShopTabType selectedType;

    void Start()
    {
        pickaxeTabButton.onClick.AddListener(() => SwitchTab(ShopTabType.Pickaxe));
        equipTabButton.onClick.AddListener(() => SwitchTab(ShopTabType.Equip));
        yardDecorTabButton.onClick.AddListener(() => SwitchTab(ShopTabType.YardDecor));
        closeDetailButton.onClick.AddListener(() => detailPanel.SetActive(false));
        buyButton.onClick.AddListener(OnBuy);
        
        // NoGoldPopup按钮事件绑定
        if (buttonAD != null)
            buttonAD.onClick.AddListener(OnWatchAd);
        if (buttonBack != null)
            buttonBack.onClick.AddListener(OnNoGoldBack);
        
        // 初始化UI状态
        detailPanel.SetActive(false);
        if (noGoldPopup != null)
            noGoldPopup.SetActive(false);
            
        // 监听玩家数据变化事件
        DigManager.OnPlayerDataChanged += RefreshUI;
            
        // 等待DigManager和UIRefreshManager初始化后再执行
        StartCoroutine(InitializeAfterDigManager());
    }
    
    private System.Collections.IEnumerator InitializeAfterDigManager()
    {
        // 等待DigManager实例存在
        while (DigManager.Instance == null)
        {
            Debug.Log("ShopUI: 等待DigManager.Instance初始化...");
            yield return null;
        }
        
        // 等待Player数据加载
        while (DigManager.Instance.Player == null)
        {
            Debug.Log("ShopUI: 等待DigManager.Instance.Player初始化...");
            yield return null;
        }
        
        // 等待UIRefreshManager创建
        while (UIRefreshManager.Instance == null)
        {
            yield return null;
        }
        
        // 注册到UI刷新管理器
        UIRefreshManager.Instance.RegisterUI(this);
        
        Debug.Log("ShopUI: DigManager和Player已初始化，开始加载商店界面");
        
        SwitchTab(ShopTabType.Pickaxe);
        RefreshUI(); // 使用新的RefreshUI方法
    }
    
    void OnEnable()
    {
        // 每次启用界面时刷新UI
        if (DigManager.Instance != null && DigManager.Instance.Player != null)
        {
            RefreshUI();
        }
    }
    
    void OnDestroy()
    {
        // 注销UI刷新管理器
        if (UIRefreshManager.Instance != null)
        {
            UIRefreshManager.Instance.UnregisterUI(this);
        }
        
        // 取消监听事件，防止内存泄漏
        DigManager.OnPlayerDataChanged -= RefreshUI;
    }

    void SwitchTab(ShopTabType tab)
    {
        currentTab = tab;
        RefreshUI(); // 切换标签时也要刷新UI
        foreach (Transform child in itemListParent) Destroy(child.gameObject);
        if (tab == ShopTabType.Pickaxe)
        {
            var sorted = new List<PickaxeData>(pickaxeDatabase.AllPickaxes);
            sorted.Sort((a, b) =>
            {
                int r = a.Rarity.CompareTo(b.Rarity);
                if (r != 0) return r;
                return a.Price.CompareTo(b.Price);
            });
            foreach (var pickaxe in sorted)
            {
                // 普通锄头现在也可以在商城里购买
                var go = Instantiate(itemPrefab, itemListParent);
                var icon = go.transform.Find("Icon").GetComponent<Image>();
                var price = go.transform.Find("Price").GetComponent<TMP_Text>();
                var owned = go.transform.Find("OwnedCount").GetComponent<TMP_Text>();
                icon.sprite = pickaxe.Icon;
                price.text = $"{pickaxe.Price} 图纸"; // 显示锄头图纸数量
                // 统计玩家拥有数量
                int count = 0;
                foreach (var id in DigManager.Instance.Player.OwnedPickaxeIDs)
                    if (id == pickaxe.PickaxeID) count++;
                owned.text = count.ToString();
                owned.gameObject.SetActive(true);
                go.GetComponent<Button>().onClick.AddListener(() => ShowDetail(pickaxe.PickaxeID, ShopTabType.Pickaxe));
            }
        }
        else if (tab == ShopTabType.Equip)
        {
            var owned = DigManager.Instance.Player.OwnedEquipIDs;
            var sorted = new List<PersonalEquipData>(equipDatabase.AllEquips);
            sorted.Sort((a, b) =>
            {
                int r = a.Rarity.CompareTo(b.Rarity);
                if (r != 0) return r;
                return a.Price.CompareTo(b.Price);
            });
            foreach (var equip in sorted)
            {
                if (owned.Contains(equip.ID)) continue;
                var go = Instantiate(itemPrefab, itemListParent);
                var icon = go.transform.Find("Icon").GetComponent<Image>();
                var price = go.transform.Find("Price").GetComponent<TMP_Text>();
                var ownedCount = go.transform.Find("OwnedCount");
                if (ownedCount != null) ownedCount.gameObject.SetActive(false);
                
                // 隐藏装备的数量面板
                var ownedCountPanel = go.transform.Find("OwnedCountPanel");
                if (ownedCountPanel != null) ownedCountPanel.gameObject.SetActive(false);
                
                icon.sprite = equip.Icon;
                price.text = equip.Price.ToString();
                go.GetComponent<Button>().onClick.AddListener(() => ShowDetail(equip.ID, ShopTabType.Equip));
            }
        }
        else if (tab == ShopTabType.YardDecor)
        {
            var owned = DigManager.Instance.Player.OwnedYardDecorIDs;
            var sorted = new List<PersonalYardDecorData>(yardDecorDatabase.AllDecors);
            sorted.Sort((a, b) =>
            {
                int r = a.Rarity.CompareTo(b.Rarity);
                if (r != 0) return r;
                return a.Price.CompareTo(b.Price);
            });
            foreach (var decor in sorted)
            {
                if (owned.Contains(decor.ID)) continue;
                var go = Instantiate(itemPrefab, itemListParent);
                var icon = go.transform.Find("Icon").GetComponent<Image>();
                var price = go.transform.Find("Price").GetComponent<TMP_Text>();
                var ownedCount = go.transform.Find("OwnedCount");
                if (ownedCount != null) ownedCount.gameObject.SetActive(false);
                
                // 隐藏装横的数量面板
                var ownedCountPanel = go.transform.Find("OwnedCountPanel");
                if (ownedCountPanel != null) ownedCountPanel.gameObject.SetActive(false);
                
                icon.sprite = decor.Icon;
                price.text = decor.Price.ToString();
                go.GetComponent<Button>().onClick.AddListener(() => ShowDetail(decor.ID, ShopTabType.YardDecor));
            }
        }
    }

    void ShowDetail(int id, ShopTabType type)
    {
        selectedItemId = id;
        selectedType = type;
        detailPanel.SetActive(true);
        
        // 如果detailRarityText未设置，尝试从detailPanel中查找RarityText组件
        if (detailRarityText == null && detailPanel != null)
        {
            Transform rarityTextTransform = detailPanel.transform.Find("RarityText");
            if (rarityTextTransform != null)
            {
                detailRarityText = rarityTextTransform.GetComponent<TMP_Text>();
                Debug.Log("[ShopUI] 自动找到RarityText组件");
            }
            else
            {
                // 递归查找RarityText
                detailRarityText = detailPanel.GetComponentInChildren<TMP_Text>();
                var allTexts = detailPanel.GetComponentsInChildren<TMP_Text>();
                foreach (var text in allTexts)
                {
                    if (text.gameObject.name == "RarityText")
                    {
                        detailRarityText = text;
                        Debug.Log("[ShopUI] 在子对象中找到RarityText组件");
                        break;
                    }
                }
            }
        }
        
        if (type == ShopTabType.Pickaxe)
        {
            var pickaxe = pickaxeDatabase.AllPickaxes.Find(p => p.PickaxeID == id);
            detailIcon.sprite = pickaxe.Icon;
            detailName.text = pickaxe.Name;
            detailDesc.text = pickaxe.Desc;
            detailLevel.text = pickaxe.Rarity.GetDisplayName();
            if (detailRarityText != null)
            {
                detailRarityText.text = pickaxe.Rarity.GetDisplayName();
                Debug.Log($"[ShopUI] 锄头稀有度已设置: {pickaxe.Rarity.GetDisplayName()}");
            }
            else
            {
                Debug.LogWarning("[ShopUI] detailRarityText为空，无法设置锄头稀有度");
            }
            
            // 设置稀有度图标
            SetRarityIcon(pickaxe.Rarity);
            detailPrice.text = pickaxe.Price.ToString();

            string textContent = "";
            
            // 显示锄头特定信息：挖掘力
            if (infoText != null)
            {
                textContent += $"挖掘力：{pickaxe.Power}";
            }
            
            // 显示身价（锄头使用Value字段作为身价）
            if (detailValue != null)
            {
                textContent += "\n";
                textContent += $"身价：{pickaxe.Value}";
            }

            infoText.text = textContent;
        }
        else if (type == ShopTabType.Equip)
        {
            var equip = equipDatabase.AllEquips.Find(e => e.ID == id);
            detailIcon.sprite = equip.Icon;
            detailName.text = equip.Name;
            detailDesc.text = equip.Description;
            detailLevel.text = equip.Rarity.GetDisplayName();
            if (detailRarityText != null)
            {
                detailRarityText.text = equip.Rarity.GetDisplayName();
                Debug.Log($"[ShopUI] 装备稀有度已设置: {equip.Rarity.GetDisplayName()}");
            }
            else
            {
                Debug.LogWarning("[ShopUI] detailRarityText为空，无法设置装备稀有度");
            }
            
            // 设置稀有度图标
            SetRarityIcon(equip.Rarity);
            detailPrice.text = equip.Price.ToString();
            
            // 显示身价
            if (detailValue != null)
            {
                detailValue.text = $"身价：{equip.Value}";
            }
            
            // 显示装备特定信息：体力加成
            if (infoText != null)
            {
                string bonusTypeText = equip.BonusType switch
                {
                    EquipBonusType.Add => "增加",
                    EquipBonusType.Mul => "倍数",
                    EquipBonusType.Super => "超级加成",
                    _ => "增加"
                };
                
                if (equip.BonusType == EquipBonusType.Mul)
                {
                    infoText.text = $"体力加成：{bonusTypeText} x{equip.StaminaBonus:F1}";
                }
                else
                {
                    infoText.text = $"体力加成：{bonusTypeText} +{equip.StaminaBonus:F0}";
                }
            }
        }
        else if (type == ShopTabType.YardDecor)
        {
            var decor = yardDecorDatabase.AllDecors.Find(d => d.ID == id);
            detailIcon.sprite = decor.Icon;
            detailName.text = decor.Name;
            detailDesc.text = decor.Description;
            detailLevel.text = decor.Rarity.GetDisplayName();
            if (detailRarityText != null)
            {
                detailRarityText.text = decor.Rarity.GetDisplayName();
                Debug.Log($"[ShopUI] 装饰稀有度已设置: {decor.Rarity.GetDisplayName()}");
            }
            else
            {
                Debug.LogWarning("[ShopUI] detailRarityText为空，无法设置装饰稀有度");
            }
            
            // 设置稀有度图标
            SetRarityIcon(decor.Rarity);
            detailPrice.text = decor.Price.ToString();
            
            // 显示身价
            if (detailValue != null)
            {
                detailValue.text = $"身价：{decor.Value}";
            }
            
            // 显示院子装饰特定信息：访客加成
            if (infoText != null)
            {
                string bonusTypeText = decor.BonusType switch
                {
                    YardDecorBonusType.Add => "增加",
                    YardDecorBonusType.Mul => "倍数",
                    _ => "增加"
                };
                
                if (decor.BonusType == YardDecorBonusType.Mul)
                {
                    infoText.text = $"访客加成：{bonusTypeText} x{decor.VisitorMul:F1}";
                }
                else
                {
                    infoText.text = $"访客加成：{bonusTypeText} +{decor.VisitorBonus}";
                }
            }
        }
    }

    void OnBuy()
    {
        var player = DigManager.Instance.Player;
        int itemPrice = 0;
        bool purchaseSuccessful = false;
        
        if (selectedType == ShopTabType.Pickaxe)
        {
            var pickaxe = pickaxeDatabase.AllPickaxes.Find(p => p.PickaxeID == selectedItemId);
            itemPrice = pickaxe.Price; // 现在表示需要的锄头图纸数量
            
            // 检查玩家是否有足够的锄头图纸（ID=20）
            int pickaxeBlueprintCount = ItemSystem.ItemManager.Instance.GetItemQuantity(20);
            
            if (pickaxeBlueprintCount >= pickaxe.Price)
            {
                // 消耗锄头图纸
                ItemSystem.ItemManager.Instance.UseItem(20, pickaxe.Price);
                player.OwnedPickaxeIDs.Add(pickaxe.PickaxeID); // 可重复购买
                DigManager.Instance.SavePlayerData();
                DigManager.Instance.NotifyPlayerDataChanged();
                RefreshUI();
                SwitchTab(ShopTabType.Pickaxe); // 只刷新ownedcount，不隐藏item
                purchaseSuccessful = true;
                Debug.Log($"[ShopUI] 使用 {pickaxe.Price} 个锄头图纸购买了 {pickaxe.Name}");
            }
            else
            {
                Debug.Log($"[ShopUI] 锄头图纸不足：需要 {pickaxe.Price} 个，拥有 {pickaxeBlueprintCount} 个");
            }
        }
        else if (selectedType == ShopTabType.Equip)
        {
            var equip = equipDatabase.AllEquips.Find(e => e.ID == selectedItemId);
            itemPrice = equip.Price;
            
            if (player.Gold >= equip.Price)
            {
                player.Gold -= equip.Price;
                player.AddEquip(equip.ID); // 只添加一次
                DigManager.Instance.SavePlayerData();
                DigManager.Instance.NotifyPlayerDataChanged();
                SwitchTab(ShopTabType.Equip); // 购买后item消失
                RefreshUI();
                purchaseSuccessful = true;
            }
        }
        else if (selectedType == ShopTabType.YardDecor)
        {
            var decor = yardDecorDatabase.AllDecors.Find(d => d.ID == selectedItemId);
            itemPrice = decor.Price;
            
            if (player.Gold >= decor.Price)
            {
                player.Gold -= decor.Price;
                player.AddYardDecor(decor.ID); // 只添加一次
                DigManager.Instance.SavePlayerData();
                DigManager.Instance.NotifyPlayerDataChanged();
                SwitchTab(ShopTabType.YardDecor); // 购买后item消失
                RefreshUI();
                purchaseSuccessful = true;
            }
        }
        
        if (purchaseSuccessful)
        {
            detailPanel.SetActive(false);
        }
        else
        {
            // 金钱不够，显示NoGoldPopup
            ShowNoGoldPopup();
        }
    }

    /// <summary>
    /// 实现IUIRefreshable接口 - 由UIRefreshManager调用
    /// </summary>
    public void RefreshUI()
    {
        // 检查DigManager是否存在
        if (DigManager.Instance == null)
        {
            Debug.LogError("ShopUI.RefreshUI: DigManager.Instance为null！");
            return;
        }
        
        if (DigManager.Instance.Player == null)
        {
            Debug.LogError("ShopUI.RefreshUI: DigManager.Instance.Player为null！");
            return;
        }
        
        long currentGold = DigManager.Instance.Player.Gold;
        Debug.Log($"ShopUI.RefreshUI: 当前玩家金币数量: {currentGold}");
        
        // 更新金币显示
        if (goldText != null)
        {
            goldText.text = currentGold.ToString();
            Debug.Log($"ShopUI.RefreshUI: 已更新goldText显示为: {currentGold}");
        }
        else if (goldButton != null)
        {
            // 向后兼容，如果goldText没有设置，尝试使用goldButton的子组件
            var goldButtonText = goldButton.GetComponentInChildren<TMP_Text>();
            if (goldButtonText != null)
            {
                goldButtonText.text = currentGold.ToString();
                Debug.Log($"ShopUI.RefreshUI: 已更新goldButton文本显示为: {currentGold}");
            }
        }
        else
        {
            Debug.LogWarning("ShopUI.RefreshUI: goldText和goldButton都为null！");
        }
        
        // 更新身价显示
        if (netWorthText != null)
        {
            // 重新计算身价
            var equipDb = Resources.Load<PersonalEquipDatabase>("Data/PersonalEquipDatabase");
            var yardDb = Resources.Load<PersonalYardDecorDatabase>("Data/PersonalYardDecorDatabase");
            // 身价现在会自动更新，直接显示即可
            if (netWorthText != null)
            {
                netWorthText.text = NetWorthFormatter.FormatNetWorth(DigManager.Instance.Player.NetWorth);
            }
        }
    }
    
    /// <summary>
    /// 设置稀有度图标
    /// </summary>
    /// <param name="rarity">稀有度</param>
    private void SetRarityIcon(TreasureRarity rarity)
    {
        Debug.Log($"[ShopUI] SetRarityIcon调用 - 稀有度: {rarity}");
        
        // 检查detailPanel是否有ItemDetailPanel组件
        if (detailPanel != null)
        {
            ItemDetailPanel itemDetailPanel = detailPanel.GetComponent<ItemDetailPanel>();
            if (itemDetailPanel != null)
            {
                Debug.Log("[ShopUI] 找到ItemDetailPanel组件，使用ItemDetailPanel设置稀有度图标和背景颜色");
                // 使用ItemDetailPanel的SetRarityIcon方法
                itemDetailPanel.SetRarityIcon(rarity);
                // 使用ItemDetailPanel的SetBackgroundColor方法
                itemDetailPanel.SetBackgroundColor(rarity);
                return;
            }
        }
        
        // 如果没有ItemDetailPanel组件，使用传统方式
        Debug.LogWarning("[ShopUI] 未找到ItemDetailPanel组件，无法设置稀有度图标");
    }
    
    // 保留旧方法以确保向后兼容
    void RefreshGold()
    {
        RefreshUI();
    }

    void OnGoBack()
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene("主界面");
    }
    
    /// <summary>
    /// 显示金钱不足弹窗
    /// </summary>
    void ShowNoGoldPopup()
    {
        if (noGoldPopup != null)
        {
            noGoldPopup.SetActive(true);
            Debug.Log("显示金钱不足弹窗");
        }
        else
        {
            Debug.LogWarning("NoGoldPopup引用为空，请在Inspector中设置");
        }
    }
    
    /// <summary>
    /// 观看广告获得金钱 - 预留接口方法
    /// </summary>
    void OnWatchAd()
    {
        Debug.Log("玩家点击观看广告按钮");
        
        // TODO: 这里是观看广告的具体实现
        // 可以调用广告SDK的方法
        // 成功观看广告后给予玩家金钱奖励
        
        // 临时实现：直接给予一些金钱用于测试
        // 实际项目中应该在广告观看成功回调中执行
        OnAdWatchSuccess();
    }
    
    /// <summary>
    /// 广告观看成功回调 - 预留接口方法
    /// </summary>
    void OnAdWatchSuccess()
    {
        var player = DigManager.Instance.Player;
        int adReward = 1000; // 观看广告获得的金钱，可以配置化
        
        player.Gold += adReward;
        DigManager.Instance.SavePlayerData();
        DigManager.Instance.NotifyPlayerDataChanged();
        RefreshUI();
        
        Debug.Log($"观看广告成功，获得 {adReward} 金币");
        
        // 关闭NoGoldPopup
        if (noGoldPopup != null)
            noGoldPopup.SetActive(false);
    }
    
    /// <summary>
    /// NoGoldPopup返回按钮点击事件
    /// </summary>
    void OnNoGoldBack()
    {
        Debug.Log("玩家点击返回按钮，关闭弹窗");
        
        // 关闭NoGoldPopup
        if (noGoldPopup != null)
            noGoldPopup.SetActive(false);
            
        // 关闭商品详情面板
        if (detailPanel != null)
            detailPanel.SetActive(false);
    }
} 