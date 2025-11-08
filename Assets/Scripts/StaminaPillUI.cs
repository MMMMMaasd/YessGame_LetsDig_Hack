using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using ItemSystem;
using ConfigSystem;

/// <summary>
/// 体力丹使用UI - 在挖掘界面显示可用的体力丹并允许使用
/// </summary>
public class StaminaPillUI : MonoBehaviour
{
    /// <summary>
    /// 体力丹UI模式
    /// </summary>
    public enum StaminaMode
    {
        LandDigging,    // 地块挖掘模式
        GuildMine       // 公会矿山模式
    }
    
    [Header("UI元素")]
    [Tooltip("体力丹背包面板")]
    public GameObject staminaPillPanel;
    
    [Tooltip("打开/关闭背包的按钮")]
    public Button toggleButton;
    
    [Tooltip("体力丹物品容器")]
    public Transform itemContainer;
    
    [Tooltip("体力丹物品预制体")]
    public GameObject staminaPillItemPrefab;
    
    [Tooltip("当前体力显示")]
    public TMP_Text currentStaminaText;
    
    [Tooltip("背包标题")]
    public TMP_Text panelTitleText;
    
    [Header("设置")]
    [Tooltip("体力模式 - 地块挖掘 or 公会矿山")]
    public StaminaMode staminaMode = StaminaMode.LandDigging;
    
    [Tooltip("是否在开始时自动隐藏面板")]
    public bool hideOnStart = true;
    
    [Tooltip("体力丹物品ID列表")]
    public int[] staminaPillIDs = { 27, 28 }; // 小体力丹, 中体力丹

    private bool isPanelOpen = false;
    private List<StaminaPillItem> pillItems = new List<StaminaPillItem>();

    void Start()
    {
        // 初始化UI
        if (hideOnStart && staminaPillPanel != null)
        {
            staminaPillPanel.SetActive(false);
            isPanelOpen = false;
        }
        
        // 设置按钮事件
        if (toggleButton != null)
        {
            toggleButton.onClick.AddListener(TogglePanel);
        }
        
        // 设置标题
        if (panelTitleText != null)
        {
            panelTitleText.text = "体力丹";
        }
        
        // 初始化体力丹列表
        RefreshStaminaPills();
        
        // 监听玩家数据变化
        DigManager.OnPlayerDataChanged += RefreshStaminaPills;
    }

    void OnDestroy()
    {
        // 取消事件监听
        DigManager.OnPlayerDataChanged -= RefreshStaminaPills;
    }

    /// <summary>
    /// 切换面板显示状态
    /// </summary>
    public void TogglePanel()
    {
        isPanelOpen = !isPanelOpen;
        
        if (staminaPillPanel != null)
        {
            staminaPillPanel.SetActive(isPanelOpen);
        }
        
        if (isPanelOpen)
        {
            RefreshStaminaPills();
        }
        
        // Debug.Log($"[StaminaPillUI] 体力丹面板: {(isPanelOpen ? "打开" : "关闭")}");
    }

    /// <summary>
    /// 刷新体力丹列表
    /// </summary>
    public void RefreshStaminaPills()
    {
        if (DigManager.Instance?.Player == null || ItemManager.Instance == null)
            return;
        
        // 清除现有物品
        ClearPillItems();
        
        // 更新当前体力显示
        UpdateCurrentStaminaDisplay();
        
        // 获取所有体力丹配置并按稀有度排序
        var pillConfigs = new List<(int id, ConfigSystem.ItemConfig config, int quantity)>();
        var player = DigManager.Instance.Player;
        
        foreach (int pillID in staminaPillIDs)
        {
            var config = ItemManager.Instance.GetItemConfig(pillID);
            if (config != null)
            {
                int quantity = 0;
                if (player.PlayerItems.ContainsKey(pillID))
                {
                    quantity = player.PlayerItems[pillID].Quantity;
                }
                pillConfigs.Add((pillID, config, quantity));
            }
        }
        
        // 排序：拥有的在前面，然后按稀有度从高到低排序
        pillConfigs.Sort((a, b) => {
            // 首先按是否拥有排序（拥有的在前）
            if (a.quantity > 0 && b.quantity == 0) return -1;
            if (a.quantity == 0 && b.quantity > 0) return 1;
            
            // 然后按稀有度排序（稀有度高的在前）
            var rarityA = (int)a.config.GetRarity();
            var rarityB = (int)b.config.GetRarity();
            return rarityB.CompareTo(rarityA);
        });
        
        // 创建所有体力丹UI（包括数量为0的）
        foreach (var (id, config, quantity) in pillConfigs)
        {
            CreateStaminaPillItem(id, quantity);
        }
        
        // Debug.Log($"[StaminaPillUI] 刷新体力丹列表，显示 {pillItems.Count} 种体力丹");
    }

    /// <summary>
    /// 创建体力丹物品UI
    /// </summary>
    private void CreateStaminaPillItem(int itemID, int quantity)
    {
        if (staminaPillItemPrefab == null || itemContainer == null)
            return;
        
        var itemConfig = ItemManager.Instance.GetItemConfig(itemID);
        if (itemConfig == null)
            return;
        
        // 创建物品UI
        GameObject itemObj = Instantiate(staminaPillItemPrefab, itemContainer);
        StaminaPillItem pillItem = itemObj.GetComponent<StaminaPillItem>();
        
        if (pillItem == null)
        {
            pillItem = itemObj.AddComponent<StaminaPillItem>();
            
            // 自动查找UI组件并设置引用
            SetupStaminaPillItemReferences(pillItem, itemObj);
        }
        
        // 设置物品数据
        pillItem.Initialize(itemID, quantity, this);
        pillItems.Add(pillItem);
    }
    
    /// <summary>
    /// 自动设置StaminaPillItem的UI组件引用
    /// </summary>
    private void SetupStaminaPillItemReferences(StaminaPillItem pillItem, GameObject itemObj)
    {
        
        // 获取所有子对象的UI组件
        var allImages = itemObj.GetComponentsInChildren<Image>(true);
        var allTexts = itemObj.GetComponentsInChildren<TMP_Text>(true);
        var button = itemObj.GetComponent<Button>();
        
        
        // 设置按钮引用
        if (button != null)
        {
            pillItem.useButton = button;
        }
        
        // 智能匹配UI组件
        foreach (var image in allImages)
        {
            string name = image.name.ToLower();
            string objName = image.gameObject.name.ToLower();
            
            if ((name.Contains("icon") || objName.Contains("icon")) && pillItem.iconImage == null)
            {
                pillItem.iconImage = image;
            }
            else if ((name.Contains("background") || objName.Contains("background") || name.Contains("bg") || objName.Contains("bg")) && pillItem.backgroundImage == null)
            {
                pillItem.backgroundImage = image;
            }
        }
        
        foreach (var text in allTexts)
        {
            string name = text.name.ToLower();
            string objName = text.gameObject.name.ToLower();
            
            if ((name.Contains("name") || objName.Contains("name")) && pillItem.nameText == null)
            {
                pillItem.nameText = text;
            }
            else if ((name.Contains("quantity") || objName.Contains("quantity") || name.Contains("qty") || objName.Contains("qty")) && pillItem.quantityText == null)
            {
                pillItem.quantityText = text;
            }
            else if ((name.Contains("effect") || objName.Contains("effect") || name.Contains("desc") || objName.Contains("desc")) && pillItem.effectText == null)
            {
                pillItem.effectText = text;
            }
        }
        
    }

    /// <summary>
    /// 清除所有体力丹物品UI
    /// </summary>
    private void ClearPillItems()
    {
        foreach (var item in pillItems)
        {
            if (item != null && item.gameObject != null)
            {
                Destroy(item.gameObject);
            }
        }
        pillItems.Clear();
    }

    /// <summary>
    /// 使用体力丹
    /// </summary>
    public void UseStaminaPill(int itemID)
    {
        if (DigManager.Instance?.Player == null || ItemManager.Instance == null)
        {
            return;
        }
        
        var player = DigManager.Instance.Player;
        var itemConfig = ItemManager.Instance.GetItemConfig(itemID);
        
        if (itemConfig == null)
        {
            return;
        }
        
        // 检查是否拥有该物品
        if (!player.PlayerItems.ContainsKey(itemID) || player.PlayerItems[itemID].Quantity <= 0)
        {
          
            return;
        }
        
        // 获取体力恢复数值
        int staminaRestore = itemConfig.EffectValue;
        
        // 🆕 根据模式检查当前体力是否已满
        bool isStaminaFull = false;
        
        if (staminaMode == StaminaMode.LandDigging)
        {
            // 地块挖掘模式：检查DigStatusManager的体力
            if (DigStatusManager.Instance != null)
            {
                int maxStamina = DigStatusManager.Instance.GetMaxStamina();
                isStaminaFull = DigStatusManager.Instance.CurrentStamina >= maxStamina;
            }
        }
        else if (staminaMode == StaminaMode.GuildMine)
        {
            // 公会矿山模式：检查PlayerData的矿山体力
            isStaminaFull = player.MineStamina >= player.MaxMineStamina;
        }
        
        if (isStaminaFull)
        {
            string modeInfo = staminaMode == StaminaMode.GuildMine ? "矿山" : "地块";
            Debug.LogWarning($"[StaminaPillUI] {modeInfo}体力已满，无需使用 {itemConfig.DisplayName}");
            ShowMessage($"{modeInfo}体力已满！");
            return;
        }
        
        // 🆕 根据模式恢复体力
        int actualRestore = 0;
        
        if (staminaMode == StaminaMode.LandDigging)
        {
            // 地块挖掘模式：恢复DigStatusManager的体力
            if (DigStatusManager.Instance != null)
            {
                actualRestore = DigStatusManager.Instance.RestoreStamina(staminaRestore);
            }
        }
        else if (staminaMode == StaminaMode.GuildMine)
        {
            // 公会矿山模式：恢复PlayerData的矿山体力
            int beforeRestore = player.MineStamina;
            int maxStamina = player.MaxMineStamina;
            
            if (beforeRestore < maxStamina)
            {
                player.MineStamina = Mathf.Min(player.MineStamina + staminaRestore, maxStamina);
                actualRestore = player.MineStamina - beforeRestore;
                Debug.Log($"[StaminaPillUI-Mine] 矿山体力恢复: {beforeRestore} → {player.MineStamina} (+{actualRestore})");
            }
            else
            {
                Debug.Log($"[StaminaPillUI-Mine] 矿山体力已满: {player.MineStamina}/{maxStamina}");
            }
        }
        
        if (actualRestore > 0)
        {
            // 消耗物品
            player.PlayerItems[itemID].Quantity--;
            if (player.PlayerItems[itemID].Quantity <= 0)
            {
                // 不要删除，保持为0以便显示
                player.PlayerItems[itemID].Quantity = 0;
            }
            
            // 保存玩家数据
            DigManager.Instance.SavePlayerData();
            
            // 通知UI更新
            DigManager.Instance.NotifyPlayerDataChanged();
            
            // 🆕 如果是矿山模式，通知矿山UI刷新
            if (staminaMode == StaminaMode.GuildMine)
            {
                var mineUI = FindObjectOfType<GuildSystem.GuildMineUI>();
                if (mineUI != null)
                {
                    mineUI.UpdateStaminaUI();
                }
            }
            
            // 立即刷新UI显示
            RefreshStaminaPills();
            
            Debug.Log($"[StaminaPillUI] 使用了 {itemConfig.DisplayName}，恢复 {actualRestore} 点体力");
            ShowMessage($"使用 {itemConfig.DisplayName}\n恢复 {actualRestore} 点体力！");
        }
        else
        {
            string modeInfo = staminaMode == StaminaMode.GuildMine ? "矿山" : "地块";
            Debug.LogWarning($"[StaminaPillUI] {modeInfo}体力已满，无法恢复");
            ShowMessage($"{modeInfo}体力已满！");
        }
    }

    /// <summary>
    /// 更新当前体力显示
    /// </summary>
    private void UpdateCurrentStaminaDisplay()
    {
        if (currentStaminaText == null)
            return;
        
        int currentStamina = 0;
        int maxStamina = 0;
        
        if (staminaMode == StaminaMode.LandDigging)
        {
            // 地块挖掘模式：显示DigStatusManager的体力
            if (DigStatusManager.Instance != null)
            {
                currentStamina = DigStatusManager.Instance.CurrentStamina;
                maxStamina = DigStatusManager.Instance.GetMaxStamina();
            }
        }
        else if (staminaMode == StaminaMode.GuildMine)
        {
            // 公会矿山模式：显示PlayerData的矿山体力
            var player = DigManager.Instance?.Player;
            if (player != null)
            {
                currentStamina = player.MineStamina;
                maxStamina = player.MaxMineStamina;
            }
        }
        
        currentStaminaText.text = $"当前体力: {currentStamina} / {maxStamina}";
    }

    /// <summary>
    /// 显示消息提示
    /// </summary>
    private void ShowMessage(string message)
    {
        // 这里可以显示一个临时的消息提示
        // 暂时使用Debug.Log，后续可以改为UI提示
        Debug.Log($"[体力丹提示] {message}");
        
        // 可以在这里添加UI消息显示逻辑
        // 比如显示一个淡入淡出的文本提示
    }
}

/// <summary>
/// 单个体力丹物品UI组件
/// </summary>
public class StaminaPillItem : MonoBehaviour
{
    [Header("UI元素")]
    [Tooltip("体力丹图标")]
    public Image iconImage;
    
    [Tooltip("稀有度背景")]
    public Image backgroundImage;
    
    [Tooltip("体力丹名称")]
    public TMP_Text nameText;
    
    [Tooltip("数量显示")]
    public TMP_Text quantityText;
    
    [Tooltip("效果描述")]
    public TMP_Text effectText;
    
    [Tooltip("使用按钮")]
    public Button useButton;
    
    private int itemID;
    private int quantity;
    private StaminaPillUI parentUI;

    /// <summary>
    /// 初始化体力丹物品
    /// </summary>
    public void Initialize(int id, int qty, StaminaPillUI parent)
    {
        itemID = id;
        quantity = qty;
        parentUI = parent;
        
        UpdateDisplay();
        
        // 设置按钮事件 - 优先使用指定的useButton，否则使用自身的Button组件
        Button targetButton = useButton != null ? useButton : GetComponent<Button>();
        
        if (targetButton != null)
        {
            targetButton.onClick.RemoveAllListeners();
            targetButton.onClick.AddListener(OnUseButtonClick);
            // Debug.Log($"[StaminaPillItem] 为体力丹 {id} 设置点击事件，按钮: {targetButton.name}");
        }
        else
        {
            Debug.LogError($"[StaminaPillItem] 体力丹物品 {id} 找不到可用的按钮组件！");
        }
    }

    /// <summary>
    /// 更新显示
    /// </summary>
    private void UpdateDisplay()
    {
        if (ItemManager.Instance == null) return;
        
        var itemConfig = ItemManager.Instance.GetItemConfig(itemID);
        if (itemConfig == null) return;
        
        // 设置名称
        if (nameText != null)
        {
            nameText.text = itemConfig.DisplayName;
        }
        
        // 设置数量
        if (quantityText != null)
        {
            quantityText.text = $"x{quantity}";
        }
        
        // 设置效果描述
        if (effectText != null)
        {
            effectText.text = itemConfig.Description;
        }
        
        // 设置稀有度背景色
        if (backgroundImage != null)
        {
            var rarity = itemConfig.GetRarity();
            backgroundImage.color = GameConfigManager.Instance.GetItemRarityColor(rarity);
        }
        
        // 从Addressables加载图标
        if (iconImage != null && !string.IsNullOrEmpty(itemConfig.IconPath))
        {
            LoadItemIcon(itemConfig.IconPath);
        }
        
        // 设置按钮可交互性（数量为0时变灰且不可点击）
        SetInteractable(quantity > 0);
        
        // 设置整体透明度（数量为0时变灰）
        SetAlpha(quantity > 0 ? 1f : 0.5f);
    }
    
    /// <summary>
    /// 从Addressables加载物品图标
    /// </summary>
    private void LoadItemIcon(string iconPath)
    {
        if (iconImage == null || string.IsNullOrEmpty(iconPath))
            return;
        
        // 使用Addressables加载图标
        UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(iconPath).Completed += (handle) =>
        {
            if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
            {
                if (iconImage != null) // 确保组件还存在
                {
                    iconImage.sprite = handle.Result;
                }
            }
            else
            {
                Debug.LogWarning($"[StaminaPillItem] 无法加载图标: {iconPath}");
            }
        };
    }
    
    /// <summary>
    /// 设置按钮可交互性
    /// </summary>
    private void SetInteractable(bool interactable)
    {
        Button targetButton = useButton != null ? useButton : GetComponent<Button>();
        if (targetButton != null)
        {
            targetButton.interactable = interactable;
        }
    }
    
    /// <summary>
    /// 设置整体透明度
    /// </summary>
    private void SetAlpha(float alpha)
    {
        var canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null)
        {
            canvasGroup = gameObject.AddComponent<CanvasGroup>();
        }
        canvasGroup.alpha = alpha;
    }

    /// <summary>
    /// 使用按钮点击事件
    /// </summary>
    private void OnUseButtonClick()
    {
        if (parentUI != null)
        {
            parentUI.UseStaminaPill(itemID);
        }
    }
}
