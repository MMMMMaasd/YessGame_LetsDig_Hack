using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using ItemSystem;
using ConfigSystem;

/// <summary>
/// 拜财神UI - 基于拜神系统的简化版本，专门用于物品抽奖
/// 支持连击形式的抽奖，类似寻宝镜的连续抽奖机制
/// </summary>
public class WorshipCaishenUI : MonoBehaviour, IUIRefreshable
{
    [Header("拜财神界面")]
    public Button worshipButton; // 拜财神按钮（单次，支持连击）
    public Button goBackButton; // 返回按钮
    public TMP_Text goldText; // 金币显示
    public TMP_Text yuanbaoText; // 元宝显示
    public TMP_Text netWorthText; // 身价显示
    
    [Header("财神显示")]
    public TMP_Text caishenNameText; // 财神名称
    
    [Header("抽奖结果弹窗")]
    public GameObject resultPanel; // 结果弹窗
    public Transform resultListParent; // 结果列表父物体
    public GameObject resultItemPrefab; // 结果物品预制体
    public Button confirmButton; // 确认按钮
    public TMP_Text resultTitleText; // 结果标题
    
    [Header("寻宝镜式连击")]
    public Button comboButton; // "再来一次"按钮
    public TMP_Text comboButtonText; // 连击按钮文本
    public GameObject comboIndicator; // 连击指示器
    
    [Header("连击动画")]
    public GameObject comboEffectPrefab; // 连击特效预制体
    public Transform comboEffectParent; // 连击特效父物体
    public AudioSource audioSource; // 音效播放器
    public AudioClip[] comboPitchClips; // 不同音调的连击音效
    
    [Header("抽奖配置")]
    [Tooltip("使用元宝的花费")]
    public int yuanbaoPrice = 5;
    [Tooltip("拜神贴物品ID")]
    public int worshipTicketID = 31;
    [Tooltip("连击概率（每次抽奖后再来一次的概率）")]
    public float comboChance = 0.3f;
    [Tooltip("最大连击次数")]
    public int maxComboCount = 5;
    
    [Header("自动配置")]
    [Tooltip("点击自动从CSV导入所有物品并按稀有度分配概率")]
    public bool autoImportItems = false;
    
    [Header("物品抽奖池配置")]
    [Tooltip("物品抽奖池 - 所有可能抽到的物品及其概率")]
    public List<CaishenPoolItem> itemPool = new List<CaishenPoolItem>();
    
    // 私有变量
    private List<CaishenItemReward> currentResults = new List<CaishenItemReward>();
    private int currentComboCount = 0;
    private bool isWorshipping = false;
    private bool canCombo = false; // 是否可以连击
    private bool isFirstDraw = true; // 是否是首次抽奖
    
    void Start()
    {
        SetupUI();
        InitializeItemPool();
        RefreshUI();
        
        // 订阅玩家数据变更事件
        if (DigManager.Instance != null)
        {
            DigManager.OnPlayerDataChanged += RefreshUI;
        }
        
        StartCoroutine(InitializeAfterManagers());
    }
    
    void OnDestroy()
    {
        // 取消订阅
        if (DigManager.Instance != null)
        {
            DigManager.OnPlayerDataChanged -= RefreshUI;
        }
    }
    
    void SetupUI()
    {
        // 设置按钮事件
        if (worshipButton != null)
            worshipButton.onClick.AddListener(OnWorshipCaishen);
        if (goBackButton != null)
            goBackButton.onClick.AddListener(OnGoBack);
        if (confirmButton != null)
            confirmButton.onClick.AddListener(OnConfirmResult);
        if (comboButton != null)
            comboButton.onClick.AddListener(OnComboClick);
        
        // 设置财神显示
        if (caishenNameText != null)
            caishenNameText.text = "财神";
        
        // 初始隐藏结果面板和连击按钮
        if (resultPanel != null)
            resultPanel.SetActive(false);
        if (comboButton != null)
            comboButton.gameObject.SetActive(false);
        if (comboIndicator != null)
            comboIndicator.SetActive(false);
    }
    
    /// <summary>
    /// 初始化物品抽奖池
    /// </summary>
    void InitializeItemPool()
    {
        if (itemPool.Count == 0)
        {
            AutoImportAllItems();
        }
        
        ValidatePoolProbabilities();
    }
    
    /// <summary>
    /// 自动从CSV导入所有物品并按稀有度分配概率
    /// </summary>
    [ContextMenu("自动导入所有物品")]
    public void AutoImportAllItems()
    {
        if (ConfigManager.Instance == null)
        {
            Debug.LogError("[WorshipCaishenUI] ConfigManager未初始化，无法导入物品");
            return;
        }
        
        itemPool.Clear();
        
        // 获取所有物品配置
        var allItemConfigs = ConfigManager.Instance.GetAllItemConfigs();
        
        // 按稀有度分组
        var commonItems = new List<ConfigSystem.ItemConfig>();
        var rareItems = new List<ConfigSystem.ItemConfig>();
        var epicItems = new List<ConfigSystem.ItemConfig>();
        var legendaryItems = new List<ConfigSystem.ItemConfig>();
        var mythicItems = new List<ConfigSystem.ItemConfig>();
        
        foreach (var config in allItemConfigs)
        {
            // 排除测试物品
            if (config.ID == 99) continue; // 暂时卡
            
            var rarity = config.GetRarity();
            switch (rarity)
            {
                case ItemSystem.ItemRarity.Common:
                    commonItems.Add(config);
                    break;
                case ItemSystem.ItemRarity.Rare:
                    rareItems.Add(config);
                    break;
                case ItemSystem.ItemRarity.Epic:
                    epicItems.Add(config);
                    break;
                case ItemSystem.ItemRarity.Legendary:
                    legendaryItems.Add(config);
                    break;
                case ItemSystem.ItemRarity.Mythic:
                    mythicItems.Add(config);
                    break;
            }
        }
        
        // 计算每个稀有度的总概率和单个物品概率
        float commonTotalProb = 95.9f; // 剩余概率给普通物品
        float rareTotalProb = 0f; // 稀有物品暂时不分配
        float epicTotalProb = 3f;   // 史诗物品总共3%
        float legendaryTotalProb = 1f; // 传说物品总共1%
        float mythicTotalProb = 0.1f;  // 无双物品总共0.1%
        
        // 分配概率
        if (commonItems.Count > 0)
        {
            float probPerCommon = commonTotalProb / commonItems.Count;
            foreach (var item in commonItems)
            {
                itemPool.Add(new CaishenPoolItem { itemID = item.ID, probability = probPerCommon });
            }
        }
        
        if (rareItems.Count > 0)
        {
            float probPerRare = rareTotalProb / rareItems.Count;
            foreach (var item in rareItems)
            {
                itemPool.Add(new CaishenPoolItem { itemID = item.ID, probability = probPerRare });
            }
        }
        
        if (epicItems.Count > 0)
        {
            float probPerEpic = epicTotalProb / epicItems.Count;
            foreach (var item in epicItems)
            {
                itemPool.Add(new CaishenPoolItem { itemID = item.ID, probability = probPerEpic });
            }
        }
        
        if (legendaryItems.Count > 0)
        {
            float probPerLegendary = legendaryTotalProb / legendaryItems.Count;
            foreach (var item in legendaryItems)
            {
                itemPool.Add(new CaishenPoolItem { itemID = item.ID, probability = probPerLegendary });
            }
        }
        
        if (mythicItems.Count > 0)
        {
            float probPerMythic = mythicTotalProb / mythicItems.Count;
            foreach (var item in mythicItems)
            {
                itemPool.Add(new CaishenPoolItem { itemID = item.ID, probability = probPerMythic });
            }
        }
        
        Debug.Log($"[WorshipCaishenUI] 自动导入完成！");
        Debug.Log($"[WorshipCaishenUI] 普通物品: {commonItems.Count}个，每个{(commonTotalProb / Mathf.Max(1, commonItems.Count)):F3}%");
        Debug.Log($"[WorshipCaishenUI] 稀有物品: {rareItems.Count}个，每个{(rareTotalProb / Mathf.Max(1, rareItems.Count)):F3}%");
        Debug.Log($"[WorshipCaishenUI] 史诗物品: {epicItems.Count}个，每个{(epicTotalProb / Mathf.Max(1, epicItems.Count)):F3}%");
        Debug.Log($"[WorshipCaishenUI] 传说物品: {legendaryItems.Count}个，每个{(legendaryTotalProb / Mathf.Max(1, legendaryItems.Count)):F3}%");
        Debug.Log($"[WorshipCaishenUI] 无双物品: {mythicItems.Count}个，每个{(mythicTotalProb / Mathf.Max(1, mythicItems.Count)):F3}%");
        
        ValidatePoolProbabilities();
    }
    
    /// <summary>
    /// 验证抽奖池概率总和
    /// </summary>
    void ValidatePoolProbabilities()
    {
        float totalProbability = 0f;
        foreach (var item in itemPool)
        {
            totalProbability += item.probability;
        }
        
        if (Mathf.Abs(totalProbability - 100f) > 0.01f)
        {
            Debug.LogWarning($"[WorshipCaishenUI] 抽奖池概率总和不等于100%: {totalProbability}%");
        }
    }
    
    /// <summary>
    /// 拜财神按钮点击事件
    /// </summary>
    public void OnWorshipCaishen()
    {
        if (isWorshipping) return;
        
        // 检查是否有足够的资源
        bool hasIngots = DigManager.Instance.Player.Ingots >= yuanbaoPrice;
        bool hasTicket = ItemManager.Instance.GetItemQuantity(worshipTicketID) > 0;
        
        if (!hasIngots && !hasTicket)
        {
            Debug.Log($"[WorshipCaishenUI] 资源不足，需要{yuanbaoPrice}元宝或1个拜神贴");
            ShowMessage($"需要{yuanbaoPrice}元宝或拜神贴！");
            return;
        }
        
        // 消耗资源（优先使用拜神贴）
        if (hasTicket)
        {
            ItemManager.Instance.RemoveItem(worshipTicketID, 1);
            Debug.Log("[WorshipCaishenUI] 使用拜神贴进行抽奖");
        }
        else
        {
            DigManager.Instance.Player.Ingots -= yuanbaoPrice;
            Debug.Log($"[WorshipCaishenUI] 使用{yuanbaoPrice}元宝进行抽奖");
        }
        
        // 设置为首次抽奖
        isFirstDraw = true;
        
        // 开始抽奖
        StartCoroutine(WorshipSequence());
        RefreshUI();
    }
    
    /// <summary>
    /// 开始抽奖序列（寻宝镜式体验）
    /// </summary>
    IEnumerator WorshipSequence()
    {
        isWorshipping = true;
        
        // 如果是首次抽奖，清空结果
        if (isFirstDraw)
        {
            currentResults.Clear();
            currentComboCount = 0;
        }
        
        SetWorshipButtonEnabled(false);
        
        // 执行单次抽奖
        yield return StartCoroutine(PerformSingleDraw());
        
        // 显示单次结果并判断连击
        ShowSingleDrawResult();
    }
    
    /// <summary>
    /// 执行单次抽奖
    /// </summary>
    IEnumerator PerformSingleDraw()
    {
        currentComboCount++;
        
        // 播放抖动动画
        yield return StartCoroutine(CaishenShakeAnimation());
        
        // 生成抽奖结果
        var reward = GenerateSingleReward();
        currentResults.Add(reward);
        
        // 播放连击音效（音调递增）
        PlayComboSound(currentComboCount);
        
        // 显示连击特效
        ShowComboEffect(currentComboCount);
        
        Debug.Log($"[WorshipCaishenUI] 第{currentComboCount}次抽奖: {reward.itemName} x{reward.quantity}");
        
        // 发放奖励
        ItemManager.Instance.AddItem(reward.itemID, reward.quantity);
    }
    
    /// <summary>
    /// 显示单次抽奖结果并判断是否可以连击
    /// </summary>
    void ShowSingleDrawResult()
    {
        if (resultPanel == null || resultListParent == null || resultItemPrefab == null)
            return;
        
        // 清除之前的结果显示
        foreach (Transform child in resultListParent)
        {
            Destroy(child.gameObject);
        }
        
        // 显示当前抽奖结果
        var latestReward = currentResults[currentResults.Count - 1];
        GameObject resultItem = Instantiate(resultItemPrefab, resultListParent);
        SetupResultItem(resultItem, latestReward);
        
        // 设置标题
        if (resultTitleText != null)
        {
            if (currentComboCount == 1)
            {
                resultTitleText.text = "财神保佑！";
            }
            else
            {
                resultTitleText.text = $"连击 x{currentComboCount}！";
            }
        }
        
        // 判断是否可以连击
        bool canContinueCombo = currentComboCount < maxComboCount;
        if (canContinueCombo)
        {
            float random = Random.Range(0f, 1f);
            canCombo = random < comboChance;
        }
        else
        {
            canCombo = false;
        }
        
        // 显示连击按钮或确认按钮
        if (canCombo)
        {
            ShowComboButton();
        }
        else
        {
            ShowConfirmButton();
        }
        
        // 显示结果面板
        resultPanel.SetActive(true);
        
        SetWorshipButtonEnabled(true);
        isWorshipping = false;
    }
    
    /// <summary>
    /// 财神抖动动画（已移除头像显示）
    /// </summary>
    IEnumerator CaishenShakeAnimation()
    {
        // 财神头像已移除，不再需要震动动画
        yield break;
    }
    
    /// <summary>
    /// 生成单次抽奖结果
    /// </summary>
    CaishenItemReward GenerateSingleReward()
    {
        float random = Random.Range(0f, 100f);
        float cumulativeProbability = 0f;
        
        foreach (var poolItem in itemPool)
        {
            cumulativeProbability += poolItem.probability;
            if (random <= cumulativeProbability)
            {
                var itemConfig = ConfigManager.Instance.GetItemConfig(poolItem.itemID);
                if (itemConfig != null)
                {
                    return new CaishenItemReward
                    {
                        itemID = poolItem.itemID,
                        itemName = itemConfig.DisplayName,
                        quantity = 1,
                        iconPath = itemConfig.IconPath,
                        rarity = itemConfig.GetRarity()
                    };
                }
            }
        }
        
        // 默认返回地契
        var defaultConfig = ConfigManager.Instance.GetItemConfig(1);
        return new CaishenItemReward
        {
            itemID = 1,
            itemName = defaultConfig?.DisplayName ?? "地契",
            quantity = 1,
            iconPath = defaultConfig?.IconPath ?? "land_deed_icon",
            rarity = ItemSystem.ItemRarity.Common
        };
    }
    
    /// <summary>
    /// 播放连击音效
    /// </summary>
    void PlayComboSound(int comboCount)
    {
        if (audioSource == null || comboPitchClips == null || comboPitchClips.Length == 0)
            return;
        
        // 根据连击数选择音效，音调递增
        int clipIndex = Mathf.Min(comboCount - 1, comboPitchClips.Length - 1);
        if (comboPitchClips[clipIndex] != null)
        {
            audioSource.clip = comboPitchClips[clipIndex];
            audioSource.pitch = 1f + (comboCount - 1) * 0.2f; // 每次连击音调提高0.2
            audioSource.Play();
        }
    }
    
    /// <summary>
    /// 显示连击特效
    /// </summary>
    void ShowComboEffect(int comboCount)
    {
        if (comboEffectPrefab == null || comboEffectParent == null)
            return;
        
        GameObject effect = Instantiate(comboEffectPrefab, comboEffectParent);
        
        // 设置连击数显示
        var comboText = effect.GetComponentInChildren<TMP_Text>();
        if (comboText != null)
        {
            comboText.text = $"连击 x{comboCount}";
        }
        
        // 自动销毁特效
        Destroy(effect, 2f);
    }
    
    /// <summary>
    /// 显示抽奖结果
    /// </summary>
    void ShowResults()
    {
        if (resultPanel == null || resultListParent == null || resultItemPrefab == null)
            return;
        
        // 清除之前的结果
        foreach (Transform child in resultListParent)
        {
            Destroy(child.gameObject);
        }
        
        // 发放奖励并显示结果
        foreach (var reward in currentResults)
        {
            // 发放奖励
            ItemManager.Instance.AddItem(reward.itemID, reward.quantity);
            
            // 创建结果显示
            GameObject resultItem = Instantiate(resultItemPrefab, resultListParent);
            SetupResultItem(resultItem, reward);
        }
        
        // 设置结果标题
        if (resultTitleText != null)
        {
            string title = currentResults.Count == 1 ? "财神保佑！" : $"财神大发慈悲！{currentResults.Count}连击！";
            resultTitleText.text = title;
        }
        
        // 显示结果面板
        resultPanel.SetActive(true);
        
        // 保存玩家数据
        DigManager.Instance.SavePlayerData();
        DigManager.Instance.NotifyPlayerDataChanged();
    }
    
    /// <summary>
    /// 设置结果物品显示
    /// </summary>
    void SetupResultItem(GameObject resultItem, CaishenItemReward reward)
    {
        // 设置物品图标
        var iconImage = resultItem.transform.Find("Icon")?.GetComponent<Image>();
        if (iconImage != null && !string.IsNullOrEmpty(reward.iconPath))
        {
            LoadItemIcon(reward.iconPath, iconImage);
        }
        
        // 设置物品名称
        var nameText = resultItem.transform.Find("Name")?.GetComponent<TMP_Text>();
        if (nameText != null)
        {
            nameText.text = reward.itemName;
        }
        
        // 设置数量
        var quantityText = resultItem.transform.Find("Quantity")?.GetComponent<TMP_Text>();
        if (quantityText != null)
        {
            quantityText.text = $"x{reward.quantity}";
        }
        
        // 设置稀有度背景
        var backgroundImage = resultItem.transform.Find("Background")?.GetComponent<Image>();
        if (backgroundImage != null)
        {
            backgroundImage.color = GameConfigManager.Instance.GetItemRarityColor(reward.rarity);
        }
    }
    
    /// <summary>
    /// 加载物品图标
    /// </summary>
    void LoadItemIcon(string iconPath, Image targetImage)
    {
        if (string.IsNullOrEmpty(iconPath) || targetImage == null)
            return;
        
        UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(iconPath).Completed += (handle) =>
        {
            if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
            {
                if (targetImage != null)
                {
                    targetImage.sprite = handle.Result;
                }
            }
        };
    }
    
    /// <summary>
    /// 确认结果按钮点击事件
    /// </summary>
    public void OnConfirmResult()
    {
        if (resultPanel != null)
        {
            resultPanel.SetActive(false);
        }
        
        // 重置状态
        isFirstDraw = true;
        canCombo = false;
        currentResults.Clear();
        
        RefreshUI();
    }
    
    /// <summary>
    /// 连击按钮点击
    /// </summary>
    void OnComboClick()
    {
        if (!canCombo || isWorshipping)
            return;
        
        // 设置为非首次抽奖
        isFirstDraw = false;
        
        // 隐藏结果面板，开始下一次抽奖
        if (resultPanel != null)
            resultPanel.SetActive(false);
        
        // 开始连击抽奖（不消耗货币）
        StartCoroutine(WorshipSequence());
    }
    
    /// <summary>
    /// 显示连击按钮
    /// </summary>
    void ShowComboButton()
    {
        if (comboButton != null)
        {
            comboButton.gameObject.SetActive(true);
            if (comboButtonText != null)
                comboButtonText.text = "再来一次！";
        }
        
        if (confirmButton != null)
            confirmButton.gameObject.SetActive(false);
        
        if (comboIndicator != null)
            comboIndicator.SetActive(true);
    }
    
    /// <summary>
    /// 显示确认按钮
    /// </summary>
    void ShowConfirmButton()
    {
        if (comboButton != null)
            comboButton.gameObject.SetActive(false);
        
        if (confirmButton != null)
            confirmButton.gameObject.SetActive(true);
        
        if (comboIndicator != null)
            comboIndicator.SetActive(false);
    }
    
    /// <summary>
    /// 返回按钮点击事件
    /// </summary>
    public void OnGoBack()
    {
        // 返回主界面或上一个界面
        UnityEngine.SceneManagement.SceneManager.LoadScene("主界面");
    }
    
    /// <summary>
    /// 设置拜财神按钮可用性
    /// </summary>
    void SetWorshipButtonEnabled(bool enabled)
    {
        if (worshipButton != null)
        {
            worshipButton.interactable = enabled;
        }
    }
    
    /// <summary>
    /// 显示消息提示
    /// </summary>
    void ShowMessage(string message)
    {
        Debug.Log($"[WorshipCaishenUI] {message}");
        // 这里可以添加UI消息提示
    }
    
    /// <summary>
    /// 刷新UI显示
    /// </summary>
    public void RefreshUI()
    {
        if (DigManager.Instance?.Player == null) return;
        
        var player = DigManager.Instance.Player;
        
        // 更新金币显示
        if (goldText != null)
        {
            goldText.text = player.Gold.ToString();
        }
        
        // 更新元宝显示
        if (yuanbaoText != null)
        {
            yuanbaoText.text = player.Ingots.ToString();
        }
        
        // 更新身价显示
        if (netWorthText != null)
        {
            netWorthText.text = NetWorthFormatter.FormatNetWorthWithPrefix(player.NetWorth);
        }
        
        // 更新拜财神按钮文本
        UpdateWorshipButtonText();
    }
    
    /// <summary>
    /// 更新拜财神按钮文本
    /// </summary>
    void UpdateWorshipButtonText()
    {
        if (worshipButton == null) return;
        
        var buttonText = worshipButton.GetComponentInChildren<TMP_Text>();
        if (buttonText != null)
        {
            int ticketCount = ItemManager.Instance.GetItemQuantity(worshipTicketID);
            if (ticketCount > 0)
            {
                buttonText.text = $"拜财神 (拜神贴 x1) 拥有:{ticketCount}";
            }
            else
            {
                buttonText.text = $"拜财神 ({yuanbaoPrice}元宝)";
            }
        }
    }
    
    private System.Collections.IEnumerator InitializeAfterManagers()
    {
        while (DigManager.Instance == null || DigManager.Instance.Player == null)
        {
            yield return null;
        }
        
        RefreshUI();
    }
}

/// <summary>
/// 财神抽奖池物品
/// </summary>
[System.Serializable]
public class CaishenPoolItem
{
    [Tooltip("物品ID")]
    public int itemID;
    
    [Tooltip("抽中概率（百分比）")]
    public float probability;
}

/// <summary>
/// 拜财神物品奖励数据
/// </summary>
public class CaishenItemReward
{
    public int itemID;
    public string itemName;
    public int quantity;
    public string iconPath;
    public ItemSystem.ItemRarity rarity;
}
