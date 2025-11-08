using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// 通用稀有度枚举，用于背景系统
public enum CommonRarity
{
    Common,    // 普通
    Rare,      // 稀有
    Epic,      // 史诗
    Legendary  // 传说
}

public class WorshipGodUI : MonoBehaviour, IUIRefreshable
{
    [Header("拜神界面")]
    public Button singleWorshipButton; // 单次拜神按钮
    public Button tenWorshipButton; // 十连拜神按钮
    public Button goBackButton; // 返回院子界面按钮

    public TMP_Text goldText; // 金币显示
    public TMP_Text netWorthText; // 身价显示
    
    [Header("神祇选择")]
    public Button godAvatarButton; // 神祇头像按钮（点击切换神祇）
    public Image godAvatarImage; // 神祇头像显示
    public TMP_Text godNameText; // 神祇名称显示
    public GameObject godSelectionPanel; // 神祇选择面板
    public Button[] godSelectionButtons = new Button[4]; // 四个神祇选择按钮
    public Button closeGodSelectionButton; // 关闭神祇选择面板按钮
    
    [Header("抽奖结果弹窗")]
    public GameObject resultPanel; // 结果弹窗
    public Transform resultListParent; // 结果列表父物体
    public GameObject resultItemPrefab; // 结果物品预制体
    public Button confirmButton; // 确认按钮
    public TMP_Text resultTitleText; // 结果标题
    
    [Header("神祇配置")]
    public List<GodConfig> godConfigs = new List<GodConfig>(); // 四个神祇的配置
    
    [Header("数据库引用")]
    [Tooltip("装备数据库引用 - 用于获取装备图标和信息")]
    public PersonalEquipDatabase equipDatabase;
    [Tooltip("锄头数据库引用 - 用于获取锄头图标和信息")]
    public PickaxeDatabase pickaxeDatabase;
    [Tooltip("院子装饰数据库引用 - 用于获取装饰图标和信息")]
    public PersonalYardDecorDatabase yardDecorDatabase;
    
    [Header("通用图标")]
    [Tooltip("金币图标 - 抽到金币时显示")]
    public Sprite goldIcon;
    [Tooltip("下次再来图标 - 抽到空奖时显示")]
    public Sprite tryAgainIcon;
    
    [Header("重复物品转化金币配置")]
    [Tooltip("已拥有装备转化为金币的数量")]
    public int duplicateEquipmentGold = 500;
    [Tooltip("已拥有院子装饰转化为金币的数量")]
    public int duplicateYardDecorGold = 800;
    
    [Header("稀有度背景配置")]
    [Tooltip("普通品质背景")]
    public Sprite commonBackground;
    [Tooltip("稀有品质背景")]
    public Sprite rareBackground;
    [Tooltip("史诗品质背景")]
    public Sprite epicBackground;
    [Tooltip("传说品质背景")]
    public Sprite legendaryBackground;
    
    [Header("金币数量背景配置")]
    [Tooltip("少量金币背景（默认）")]
    public Sprite lowGoldBackground;
    [Tooltip("中等金币背景阈值")]
    public int mediumGoldThreshold = 1000;
    [Tooltip("中等金币背景")]
    public Sprite mediumGoldBackground;
    [Tooltip("大量金币背景阈值")]
    public int highGoldThreshold = 5000;
    [Tooltip("大量金币背景")]
    public Sprite highGoldBackground;
    
    [Header("地块价格背景配置")]
    [Tooltip("低价地块背景")]
    public Sprite lowPriceLandBackground;
    [Tooltip("中价地块背景阈值")]
    public int mediumPriceLandThreshold = 10000;
    [Tooltip("中价地块背景")]
    public Sprite mediumPriceLandBackground;
    [Tooltip("高价地块背景阈值")]
    public int highPriceLandThreshold = 50000;
    [Tooltip("高价地块背景")]
    public Sprite highPriceLandBackground;
    
    private int currentGodIndex = 0; // 当前选择的神祇索引（从PlayerData加载）
    private List<WorshipResult> currentResults = new List<WorshipResult>();
    
    void Start()
    {
        SetupButtonEvents();
        InitializeGodConfigs();
        LoadPlayerGodSelection();
        InitializeGodSelectionPanel();
        
        // 订阅玩家数据变更事件以实现实时更新
        if (DigManager.Instance != null)
        {
            DigManager.OnPlayerDataChanged += RefreshUI;
        }
        
        // 调试：检查背景配置
        CheckBackgroundConfiguration();
        
        // 等待DigManager和UIRefreshManager初始化后再注册和刷新
        StartCoroutine(InitializeAfterManagers());
    }
    
    private void CheckBackgroundConfiguration()
    {
        Debug.Log("=== 背景配置检查 ===");
        Debug.Log($"commonBackground: {(commonBackground != null ? commonBackground.name : "null")}");
        Debug.Log($"rareBackground: {(rareBackground != null ? rareBackground.name : "null")}");
        Debug.Log($"epicBackground: {(epicBackground != null ? epicBackground.name : "null")}");
        Debug.Log($"legendaryBackground: {(legendaryBackground != null ? legendaryBackground.name : "null")}");
        Debug.Log($"lowGoldBackground: {(lowGoldBackground != null ? lowGoldBackground.name : "null")}");
        Debug.Log($"mediumGoldBackground: {(mediumGoldBackground != null ? mediumGoldBackground.name : "null")}");
        Debug.Log($"highGoldBackground: {(highGoldBackground != null ? highGoldBackground.name : "null")}");
        Debug.Log($"lowPriceLandBackground: {(lowPriceLandBackground != null ? lowPriceLandBackground.name : "null")}");
        Debug.Log($"mediumPriceLandBackground: {(mediumPriceLandBackground != null ? mediumPriceLandBackground.name : "null")}");
        Debug.Log($"highPriceLandBackground: {(highPriceLandBackground != null ? highPriceLandBackground.name : "null")}");
        Debug.Log("===================");
    }
    
    private System.Collections.IEnumerator InitializeAfterManagers()
    {
        // 等待DigManager实例存在
        while (DigManager.Instance == null)
        {
            yield return null;
        }
        
        // 等待Player数据加载
        while (DigManager.Instance.Player == null)
        {
            yield return null;
        }
        
        // 等待UIRefreshManager创建
        while (UIRefreshManager.Instance == null)
        {
            yield return null;
        }
        
        // 注册到UI刷新管理器
        UIRefreshManager.Instance.RegisterUI(this);
        
        // 刷新UI
        RefreshUI();
    }
    
    /// <summary>
    /// 设置拜神按钮的启用状态
    /// </summary>
    /// <param name="enabled">是否启用按钮</param>
    private void SetWorshipButtonsEnabled(bool enabled)
    {
        if (singleWorshipButton != null)
            singleWorshipButton.interactable = enabled;
        
        if (tenWorshipButton != null)
            tenWorshipButton.interactable = enabled;
        
        Debug.Log($"[WorshipGodUI] 拜神按钮状态设置为: {(enabled ? "启用" : "禁用")}");
    }
    
    /// <summary>
    /// 拜神动画序列：神祇头像抖动 -> 显示结果面板
    /// </summary>
    /// <param name="blessingMessage">祝福消息</param>
    private System.Collections.IEnumerator WorshipAnimationSequence(string blessingMessage)
    {
        Debug.Log("[WorshipGodUI] 开始拜神动画序列");
        
        // 开始神祇头像抖动动画
        yield return StartCoroutine(GodAvatarShakeAnimation(2.0f));
        
        // 抖动结束后显示结果面板
        ShowResultPanel(blessingMessage);
        
        Debug.Log("[WorshipGodUI] 拜神动画序列完成");
    }
    
    /// <summary>
    /// 神祇头像抖动动画
    /// </summary>
    /// <param name="duration">抖动持续时间</param>
    private System.Collections.IEnumerator GodAvatarShakeAnimation(float duration)
    {
        if (godAvatarButton == null)
        {
            Debug.LogWarning("[WorshipGodUI] godAvatarButton为null，无法执行抖动动画");
            yield break;
        }
        
        Debug.Log($"[WorshipGodUI] 开始神祇头像抖动动画，持续{duration}秒");
        
        // 保存原始位置和缩放
        Vector3 originalPosition = godAvatarButton.transform.localPosition;
        Vector3 originalScale = godAvatarButton.transform.localScale;
        
        float elapsed = 0f;
        float shakeIntensity = 10f; // 抖动强度
        float scaleIntensity = 0.1f; // 缩放强度
        
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            
            // 计算抖动偏移
            float shakeX = UnityEngine.Random.Range(-shakeIntensity, shakeIntensity);
            float shakeY = UnityEngine.Random.Range(-shakeIntensity, shakeIntensity);
            
            // 计算缩放变化
            float scaleOffset = UnityEngine.Random.Range(-scaleIntensity, scaleIntensity);
            
            // 应用抖动效果
            godAvatarButton.transform.localPosition = originalPosition + new Vector3(shakeX, shakeY, 0);
            godAvatarButton.transform.localScale = originalScale + Vector3.one * scaleOffset;
            
            yield return null; // 等待下一帧
        }
        
        // 恢复原始位置和缩放
        godAvatarButton.transform.localPosition = originalPosition;
        godAvatarButton.transform.localScale = originalScale;
        
        Debug.Log("[WorshipGodUI] 神祇头像抖动动画结束");
    }
    
    void SetupButtonEvents()
    {
        if (singleWorshipButton != null)
            singleWorshipButton.onClick.AddListener(OnSingleWorship);
        if (tenWorshipButton != null)
            tenWorshipButton.onClick.AddListener(OnTenWorship);
        if (goBackButton != null)
            goBackButton.onClick.AddListener(OnGoBack);

        if (confirmButton != null)
            confirmButton.onClick.AddListener(OnConfirmResult);
        if (godAvatarButton != null)
            godAvatarButton.onClick.AddListener(OnGodAvatarClick);
        if (closeGodSelectionButton != null)
            closeGodSelectionButton.onClick.AddListener(OnCloseGodSelection);
            
        // 设置神祇选择按钮事件
        for (int i = 0; i < godSelectionButtons.Length; i++)
        {
            int index = i; // 捕获循环变量
            if (godSelectionButtons[i] != null)
                godSelectionButtons[i].onClick.AddListener(() => OnSelectGod(index));
        }
    }
    
    void InitializeGodConfigs()
    {
        // 如果配置为空，创建默认配置
        if (godConfigs.Count == 0)
        {
            godConfigs = new List<GodConfig>
            {
                CreateDefaultGodConfig("财神", GodType.CaiShen),
                CreateDefaultGodConfig("妈祖", GodType.MaZu),
                CreateDefaultGodConfig("土地爷", GodType.TuDiYe),
                CreateDefaultGodConfig("星君", GodType.XingJun)
            };
        }
    }
    
    GodConfig CreateDefaultGodConfig(string name, GodType type)
    {
        var config = new GodConfig();
        config.godName = name;
        config.godType = type;
        config.InitializeDefaultPool();
        return config;
    }
    
    void OnEnable()
    {
        LoadPlayerGodSelection();
        
        // 确保订阅数据变更事件
        if (DigManager.Instance != null)
        {
            DigManager.OnPlayerDataChanged += RefreshUI;
        }
        
        RefreshUI();
    }
    
    void OnDisable()
    {
        // 注销UI刷新管理器
        if (UIRefreshManager.Instance != null)
        {
            UIRefreshManager.Instance.UnregisterUI(this);
        }
        
        // 取消订阅防止内存泄漏
        if (DigManager.Instance != null)
        {
            DigManager.OnPlayerDataChanged -= RefreshUI;
        }
    }
    
    /// <summary>
    /// 初始化神祇选择面板状态
    /// </summary>
    void InitializeGodSelectionPanel()
    {
        // 确保选择面板初始状态是隐藏的
        if (godSelectionPanel != null)
        {
            godSelectionPanel.SetActive(false);
            Debug.Log("[WorshipGodUI] 神祇选择面板初始化为隐藏状态");
        }
    }
    
    /// <summary>
    /// 从PlayerData加载神祇选择
    /// </summary>
    void LoadPlayerGodSelection()
    {
        if (DigManager.Instance?.Player != null)
        {
            currentGodIndex = DigManager.Instance.Player.SelectedGodIndex;
            // 确保索引在有效范围内
            if (currentGodIndex < 0 || currentGodIndex >= godConfigs.Count)
            {
                currentGodIndex = 0;
                SavePlayerGodSelection();
            }
            Debug.Log($"[WorshipGodUI] 加载玩家神祇选择: {currentGodIndex} ({GetCurrentGod().godName})");
        }
    }
    
    /// <summary>
    /// 保存神祇选择到PlayerData
    /// </summary>
    void SavePlayerGodSelection()
    {
        if (DigManager.Instance?.Player != null)
        {
            DigManager.Instance.Player.SelectedGodIndex = currentGodIndex;
            DigManager.Instance.SavePlayerData();
            Debug.Log($"[WorshipGodUI] 保存玩家神祇选择: {currentGodIndex} ({GetCurrentGod().godName})");
        }
    }
    
    public void RefreshUI()
    {
        if (goldText != null)
            goldText.text = $"{DigManager.Instance.Player.Gold}";
        
        if (netWorthText != null)
            netWorthText.text = NetWorthFormatter.FormatNetWorth(DigManager.Instance.Player.NetWorth);
        
        UpdateWorshipButtonPrices();
        UpdateGodDisplay();
    }
    
    void UpdateWorshipButtonPrices()
    {
        var currentGod = GetCurrentGod();
        
        // 更新单次拜神按钮价格
        if (singleWorshipButton != null)
        {
            var singleText = singleWorshipButton.GetComponentInChildren<TMP_Text>();
            if (singleText != null)
            {
                singleText.text = $"拜一次 {currentGod.singleWorshipPrice}金币";
            }
        }
        
        // 更新十连拜神按钮价格
        if (tenWorshipButton != null)
        {
            var tenText = tenWorshipButton.GetComponentInChildren<TMP_Text>();
            if (tenText != null)
            {
                tenText.text = $"拜十次 {currentGod.tenWorshipPrice}金币";
            }
        }
    }
    
    void UpdateGodDisplay()
    {
        var currentGod = GetCurrentGod();
        
        if (godAvatarImage != null && currentGod.godAvatar != null)
            godAvatarImage.sprite = currentGod.godAvatar;
            
        if (godNameText != null)
            godNameText.text = currentGod.godName;
    }
    
    GodConfig GetCurrentGod()
    {
        if (currentGodIndex >= 0 && currentGodIndex < godConfigs.Count)
            return godConfigs[currentGodIndex];
        return godConfigs[0]; // 默认返回第一个神祇
    }
    
    public void OnGodAvatarClick()
    {
        if (godSelectionPanel != null)
        {
            godSelectionPanel.SetActive(true);
            UpdateGodSelectionPanel();
        }
    }
    
    void UpdateGodSelectionPanel()
    {
        for (int i = 0; i < godSelectionButtons.Length && i < godConfigs.Count; i++)
        {
            if (godSelectionButtons[i] != null)
            {
                // 查找Icon子对象的Image组件
                var iconImage = godSelectionButtons[i].transform.Find("Icon")?.GetComponent<Image>();
                var buttonText = godSelectionButtons[i].GetComponentInChildren<TMP_Text>();
                
                // 更新Icon的sprite
                if (iconImage != null && godConfigs[i].godAvatar != null)
                {
                    iconImage.sprite = godConfigs[i].godAvatar;
                    Debug.Log($"[WorshipGodUI] 更新神祇选择按钮{i}的Icon: {godConfigs[i].godName} -> {godConfigs[i].godAvatar.name}");
                }
                else if (iconImage == null)
                {
                    Debug.LogWarning($"[WorshipGodUI] 神祇选择按钮{i}没有找到Icon子对象");
                }
                    
                if (buttonText != null)
                    buttonText.text = godConfigs[i].godName;
                    
                // 高亮当前选择的神祇（禁用当前选中的按钮）
                godSelectionButtons[i].interactable = (i != currentGodIndex);
            }
        }
    }
    
    public void OnSelectGod(int godIndex)
    {
        if (godIndex >= 0 && godIndex < godConfigs.Count)
        {
            currentGodIndex = godIndex;
            SavePlayerGodSelection(); // 保存选择到PlayerData
            RefreshUI(); // 立即更新UI，包括神祇头像
            OnCloseGodSelection(); // 关闭选择面板
            
            Debug.Log($"切换到神祇: {GetCurrentGod().godName}");
        }
    }
    
    public void OnCloseGodSelection()
    {
        if (godSelectionPanel != null)
            godSelectionPanel.SetActive(false);
    }
    
    public void OnGoBack()
    {
        Debug.Log("[WorshipGodUI] 返回院子界面");
        UnityEngine.SceneManagement.SceneManager.LoadScene("院子界面");
    }
    
    public void OnSingleWorship()
    {
        var currentGod = GetCurrentGod();
        
        if (DigManager.Instance.Player.Gold < currentGod.singleWorshipPrice)
        {
            Debug.Log($"金币不足，无法拜神，需要{currentGod.singleWorshipPrice}金币");
            return;
        }
        
        DigManager.Instance.Player.Gold -= currentGod.singleWorshipPrice;
        currentResults = GenerateWorshipResults(1, currentGod);
        
        // 禁用拜神按钮，开始神祇头像抖动动画，然后显示结果
        SetWorshipButtonsEnabled(false);
        StartCoroutine(WorshipAnimationSequence($"{currentGod.godName}保佑！"));
        RefreshUI();
    }
    
    public void OnTenWorship()
    {
        var currentGod = GetCurrentGod();
        
        if (DigManager.Instance.Player.Gold < currentGod.tenWorshipPrice)
        {
            Debug.Log($"金币不足，无法十连拜神，需要{currentGod.tenWorshipPrice}金币");
            return;
        }
        
        DigManager.Instance.Player.Gold -= currentGod.tenWorshipPrice;
        currentResults = GenerateWorshipResults(10, currentGod);
        
        // 禁用拜神按钮，开始神祇头像抖动动画，然后显示结果
        SetWorshipButtonsEnabled(false);
        StartCoroutine(WorshipAnimationSequence($"{currentGod.godName}保佑！"));
        RefreshUI();
    }
    
    private List<WorshipResult> GenerateWorshipResults(int count, GodConfig god)
    {
        var results = new List<WorshipResult>();
        
        for (int i = 0; i < count; i++)
        {
            var result = GenerateSingleResult(god);
            results.Add(result);
        }
        
        return results;
    }
    
    private WorshipResult GenerateSingleResult(GodConfig god)
    {
        // 验证概率总和
        god.ValidateProbabilities();
        
        float random = Random.Range(0f, 100f); // 改为0-100的随机数
        float cumulativeProbability = 0f;
        
        // 遍历统一奖池
        foreach (var poolItem in god.godPool)
        {
            cumulativeProbability += poolItem.probability;
            if (random <= cumulativeProbability)
            {
                return ConvertPoolItemToResult(poolItem);
            }
        }
        
        // 默认返回"下次再来"
        return new WorshipResult { type = WorshipResultType.TryAgain };
    }
    
        private WorshipResult ConvertPoolItemToResult(GodPoolItem poolItem)
    {
        var result = new WorshipResult();
        
        switch (poolItem.rewardType)
        {
            case RewardType.Land:
                result.type = WorshipResultType.Land;
                result.landConfig = GetLandConfigByID(poolItem.landID);
                break;
                
            case RewardType.Equipment:
                if (CanGetEquipment(poolItem.equipmentId))
                {
                    result.type = WorshipResultType.Equipment;
                    result.equipmentId = poolItem.equipmentId;
            }
            else
            {
                    // 已拥有装备转化为金币 - 创建转化结果
                    result.type = WorshipResultType.Equipment; // 先显示为装备
                    result.equipmentId = poolItem.equipmentId;
                    result.isConversion = true;
                    result.originalType = WorshipResultType.Equipment;
                    result.originalEquipmentId = poolItem.equipmentId;
                    result.conversionGoldAmount = duplicateEquipmentGold;
                    Debug.Log($"装备{poolItem.equipmentId}已拥有，将转化为{duplicateEquipmentGold}金币");
                }
                break;
                
            case RewardType.Pickaxe:
                // 锄头不检查重复，直接给予
                result.type = WorshipResultType.Pickaxe;
                result.pickaxeId = poolItem.pickaxeId;
                break;
                
            case RewardType.YardDecor:
                if (CanGetYardDecor(poolItem.yardDecorId))
                {
                    result.type = WorshipResultType.YardDecor;
                    result.yardDecorId = poolItem.yardDecorId;
            }
            else
            {
                    // 已拥有装饰转化为金币 - 创建转化结果
                    result.type = WorshipResultType.YardDecor; // 先显示为装饰
                    result.yardDecorId = poolItem.yardDecorId;
                    result.isConversion = true;
                    result.originalType = WorshipResultType.YardDecor;
                    result.originalYardDecorId = poolItem.yardDecorId;
                    result.conversionGoldAmount = duplicateYardDecorGold;
                    Debug.Log($"装饰{poolItem.yardDecorId}已拥有，将转化为{duplicateYardDecorGold}金币");
                }
                break;
                
            case RewardType.Gold:
                result.type = WorshipResultType.Gold;
                result.goldAmount = poolItem.goldAmount;
                break;
                
            case RewardType.TryAgain:
                result.type = WorshipResultType.TryAgain;
                break;
        }
        
        return result;
    }
    
    private GameConfig.LandGradeConfig GetLandConfigByID(string landID)
    {
        if (GameConfigManager.Instance?.gameConfig?.landGradeConfigs != null)
        {
            return GameConfigManager.Instance.gameConfig.landGradeConfigs
                .Find(config => config.landID == landID);
        }
        return null;
    }
    
    private bool CanGetEquipment(int equipmentId)
    {
        var player = DigManager.Instance?.Player;
        var ownedEquips = player?.OwnedEquipIDs ?? new List<int>();
        return !ownedEquips.Contains(equipmentId);
    }
    
        
    private bool CanGetYardDecor(int yardDecorId)
    {
        var player = DigManager.Instance?.Player;
        var ownedDecors = player?.OwnedYardDecorIDs ?? new List<int>();
        return !ownedDecors.Contains(yardDecorId);
    }
    
    private void ShowResultPanel(string title)
    {
        if (resultPanel != null)
        {
            resultPanel.SetActive(true);
            if (resultTitleText != null)
                resultTitleText.text = title;
            
            // 清空现有结果
            foreach (Transform child in resultListParent)
            {
                Destroy(child.gameObject);
            }
            
            // 显示结果
            foreach (var result in currentResults)
            {
                var itemObj = Instantiate(resultItemPrefab, resultListParent);
                
                // 调试：检查预制体结构
                Debug.Log($"[WorshipGodUI] ResultItem子对象数量: {itemObj.transform.childCount}");
                for (int i = 0; i < itemObj.transform.childCount; i++)
                {
                    var child = itemObj.transform.GetChild(i);
                    Debug.Log($"[WorshipGodUI] 子对象{i}: {child.name}, 有Image组件: {child.GetComponent<Image>() != null}");
                    if (child.name == "Background" && child.GetComponent<Image>() != null)
                    {
                        var bgImg = child.GetComponent<Image>();
                        Debug.Log($"[WorshipGodUI] Background初始状态 - Sprite: {(bgImg.sprite != null ? bgImg.sprite.name : "null")}, Color: {bgImg.color}");
                    }
                }
                
                var iconImage = itemObj.transform.Find("Icon")?.GetComponent<Image>();
                var nameText = itemObj.transform.Find("Name")?.GetComponent<TMP_Text>();
                var backgroundImage = itemObj.transform.Find("Background")?.GetComponent<Image>(); // 正确获取Background子对象的Image组件
                
                if (iconImage != null && nameText != null)
                {
                    // 设置背景
                    if (backgroundImage != null)
                    {
                        Sprite bgSprite = GetResultBackground(result);
                        if (bgSprite != null)
                        {
                            backgroundImage.sprite = bgSprite;
                            // 确保背景颜色是白色，这样sprite才能正常显示
                            backgroundImage.color = Color.white;
                            Debug.Log($"[WorshipGodUI] 设置物品背景: {result.type} -> {bgSprite.name}, 背景颜色已设置为白色");
                            Debug.Log($"[WorshipGodUI] 设置后Background状态 - Sprite: {(backgroundImage.sprite != null ? backgroundImage.sprite.name : "null")}, Color: {backgroundImage.color}");
                        }
                        else
                        {
                            Debug.LogWarning($"[WorshipGodUI] 无法获取物品背景: {result.type}");
                        }
                    }
                    else
                    {
                        Debug.LogError("[WorshipGodUI] 无法找到Background子对象或其Image组件");
                    }
                    
                    if (result.isConversion)
                    {
                        // 转化物品：先显示原物品，然后启动转化动画
                        StartCoroutine(PlayConversionAnimation(iconImage, nameText, backgroundImage, result));
                    }
                    else
                    {
                        // 普通物品：直接显示
                        iconImage.sprite = GetResultIcon(result);
                    nameText.text = GetResultName(result);
                    }
                }
                else
                {
                    Debug.LogError("[WorshipGodUI] 无法找到Icon或Name子对象");
                }
            }
        }
    }
    
    private System.Collections.IEnumerator PlayConversionAnimation(Image iconImage, TMP_Text nameText, Image backgroundImage, WorshipResult result)
    {
        // 第一阶段：显示原物品
        iconImage.sprite = GetOriginalResultIcon(result);
        nameText.text = GetOriginalResultName(result);
        
        // 等待0.5秒
        yield return new WaitForSeconds(0.5f);
        
        // 第二阶段：快速切换到金币
        iconImage.sprite = goldIcon;
        nameText.text = $"{result.conversionGoldAmount}";
        
        // 更新背景为金币背景
        if (backgroundImage != null)
        {
            Sprite goldBgSprite = GetGoldAmountBackground(result.conversionGoldAmount);
            if (goldBgSprite != null)
            {
                backgroundImage.sprite = goldBgSprite;
                backgroundImage.color = Color.white; // 确保背景颜色是白色
                Debug.Log($"[WorshipGodUI] 转化后更新背景为金币背景，背景颜色已设置为白色");
            }
        }
        
        // 可选：添加一个小的缩放动画效果
        if (iconImage != null)
        {
            var originalScale = iconImage.transform.localScale;
            iconImage.transform.localScale = originalScale * 1.2f;
            
            // 在0.2秒内缩回原大小
            float elapsedTime = 0f;
            float animationDuration = 0.2f;
            
            while (elapsedTime < animationDuration)
            {
                elapsedTime += Time.deltaTime;
                float progress = elapsedTime / animationDuration;
                float currentScale = Mathf.Lerp(1.2f, 1f, progress);
                iconImage.transform.localScale = originalScale * currentScale;
                yield return null;
            }
            
            iconImage.transform.localScale = originalScale;
        }
    }
    
    private Sprite GetOriginalResultIcon(WorshipResult result)
    {
        switch (result.originalType)
        {
            case WorshipResultType.Equipment:
                if (equipDatabase != null)
                {
                    var equip = equipDatabase.GetEquipById(result.originalEquipmentId);
                    return equip?.Icon ?? goldIcon;
                }
                break;
                
            case WorshipResultType.YardDecor:
                if (yardDecorDatabase != null)
                {
                    var decor = yardDecorDatabase.GetDecorById(result.originalYardDecorId);
                    return decor?.Icon ?? goldIcon;
                }
                break;
        }
        return goldIcon;
    }
    
    private string GetOriginalResultName(WorshipResult result)
    {
        switch (result.originalType)
        {
            case WorshipResultType.Equipment:
                if (equipDatabase != null)
                {
                    var equip = equipDatabase.GetEquipById(result.originalEquipmentId);
                    if (equip != null && !string.IsNullOrEmpty(equip.Name))
                    {
                        return equip.Name;
                    }
                }
                return $"装备{result.originalEquipmentId}";
                
            case WorshipResultType.YardDecor:
                if (yardDecorDatabase != null)
                {
                    var decor = yardDecorDatabase.GetDecorById(result.originalYardDecorId);
                    if (decor != null && !string.IsNullOrEmpty(decor.Name))
                    {
                        return decor.Name;
                    }
                }
                return $"装饰{result.originalYardDecorId}";
        }
        return "未知物品";
    }
    
    private Sprite GetResultIcon(WorshipResult result)
    {
        switch (result.type)
        {
            case WorshipResultType.Land:
                // 从LandConfig获取地块图标
                if (result.landConfig != null && result.landConfig.landIcon != null)
                {
                    return result.landConfig.landIcon;
                }
                Debug.LogWarning($"地块图标未找到: landConfig={result.landConfig?.landName}");
                break;
                
            case WorshipResultType.Equipment:
                // 从Inspector引用的装备数据库获取装备图标
                if (equipDatabase != null)
                {
                    var equip = equipDatabase.GetEquipById(result.equipmentId);
                    if (equip?.Icon != null)
                    {
                        return equip.Icon;
                    }
                    Debug.LogWarning($"装备图标未找到: equipmentId={result.equipmentId}");
                }
                else
                {
                    Debug.LogError("equipDatabase未在Inspector中设置！");
                }
                break;
                
            case WorshipResultType.Pickaxe:
                // 从Inspector引用的锄头数据库获取锄头图标
                if (pickaxeDatabase != null)
                {
                    var pickaxe = pickaxeDatabase.GetPickaxeById(result.pickaxeId);
                    if (pickaxe?.Icon != null)
                    {
                        return pickaxe.Icon;
                    }
                    Debug.LogWarning($"锄头图标未找到: pickaxeId={result.pickaxeId}");
                }
                else
                {
                    Debug.LogError("pickaxeDatabase未在Inspector中设置！");
                }
                break;
                
            case WorshipResultType.YardDecor:
                // 从Inspector引用的院子装饰数据库获取装饰图标
                if (yardDecorDatabase != null)
                {
                    var decor = yardDecorDatabase.GetDecorById(result.yardDecorId);
                    if (decor?.Icon != null)
                    {
                        return decor.Icon;
                    }
                    Debug.LogWarning($"装饰图标未找到: yardDecorId={result.yardDecorId}");
                }
                else
                {
                    Debug.LogError("yardDecorDatabase未在Inspector中设置！");
                }
                break;
                
            case WorshipResultType.Gold:
                // 返回Inspector中设置的金币图标
                if (goldIcon != null)
                {
                    return goldIcon;
                }
                Debug.LogWarning("goldIcon未在Inspector中设置！");
                break;
                
            case WorshipResultType.TryAgain:
                // 返回Inspector中设置的"下次再来"图标
                if (tryAgainIcon != null)
                {
                    return tryAgainIcon;
                }
                Debug.LogWarning("tryAgainIcon未在Inspector中设置！");
                break;
        }
        return null;
    }
    

    
    private string GetResultName(WorshipResult result)
    {
        switch (result.type)
        {
                         case WorshipResultType.Land:
                return result.landConfig?.landName ?? "未知地块";
                
            case WorshipResultType.Equipment:
                // 从Inspector引用的装备数据库获取装备名称
                if (equipDatabase != null)
                {
                    var equip = equipDatabase.GetEquipById(result.equipmentId);
                    if (equip != null && !string.IsNullOrEmpty(equip.Name))
                    {
                        return equip.Name;
                    }
                    Debug.LogWarning($"装备名称未找到: equipmentId={result.equipmentId}");
                }
                else
                {
                    Debug.LogError("equipDatabase未在Inspector中设置！");
                }
                return $"装备{result.equipmentId}";
                
            case WorshipResultType.Pickaxe:
                // 从Inspector引用的锄头数据库获取锄头名称
                if (pickaxeDatabase != null)
                {
                    var pickaxe = pickaxeDatabase.GetPickaxeById(result.pickaxeId);
                    if (pickaxe != null && !string.IsNullOrEmpty(pickaxe.Name))
                    {
                        return pickaxe.Name;
                    }
                    Debug.LogWarning($"锄头名称未找到: pickaxeId={result.pickaxeId}");
                }
                else
                {
                    Debug.LogError("pickaxeDatabase未在Inspector中设置！");
                }
                return $"锄头{result.pickaxeId}";
                
            case WorshipResultType.YardDecor:
                // 从Inspector引用的院子装饰数据库获取装饰名称
                if (yardDecorDatabase != null)
                {
                    var decor = yardDecorDatabase.GetDecorById(result.yardDecorId);
                    if (decor != null && !string.IsNullOrEmpty(decor.Name))
                    {
                        return decor.Name;
                    }
                    Debug.LogWarning($"装饰名称未找到: yardDecorId={result.yardDecorId}");
                }
                else
                {
                    Debug.LogError("yardDecorDatabase未在Inspector中设置！");
                }
                return $"装饰{result.yardDecorId}";
                
            case WorshipResultType.Gold:
                return $"{result.goldAmount}";
                
            case WorshipResultType.TryAgain:
                return "下次再来";
        }
        return "未知物品";
    }
    
    private Sprite GetResultBackground(WorshipResult result)
    {
        Sprite bgSprite = null;
        string debugInfo = "";
        
        switch (result.type)
        {
            case WorshipResultType.Equipment:
                var equipRarity = GetEquipmentRarity(result.equipmentId);
                bgSprite = GetRarityBackground(equipRarity);
                debugInfo = $"装备ID={result.equipmentId}, 稀有度={equipRarity}";
                break;
                
            case WorshipResultType.Pickaxe:
                var pickaxeRarity = GetPickaxeRarity(result.pickaxeId);
                bgSprite = GetRarityBackground(pickaxeRarity);
                debugInfo = $"锄头ID={result.pickaxeId}, 稀有度={pickaxeRarity}";
                break;
                
            case WorshipResultType.YardDecor:
                var decorRarity = GetYardDecorRarity(result.yardDecorId);
                bgSprite = GetRarityBackground(decorRarity);
                debugInfo = $"装饰ID={result.yardDecorId}, 稀有度={decorRarity}";
                break;
                
            case WorshipResultType.Land:
                bgSprite = GetLandPriceBackground(result.landConfig);
                debugInfo = $"地块={result.landConfig?.landName}, 价格={result.landConfig?.price}";
                break;
                
            case WorshipResultType.Gold:
                int goldAmount = result.isConversion ? result.conversionGoldAmount : result.goldAmount;
                bgSprite = GetGoldAmountBackground(goldAmount);
                debugInfo = $"金币数量={goldAmount}, 转化={result.isConversion}";
                break;
                
            case WorshipResultType.TryAgain:
                bgSprite = commonBackground;
                debugInfo = "下次再来";
                break;
                
            default:
                bgSprite = commonBackground;
                debugInfo = "未知类型";
                break;
        }
        
        Debug.Log($"[WorshipGodUI] 获取背景: {result.type} ({debugInfo}) -> {(bgSprite != null ? bgSprite.name : "null")}");
        return bgSprite;
    }
    
    private Sprite GetRarityBackground(CommonRarity rarity)
    {
        switch (rarity)
        {
            case CommonRarity.Common:
                return commonBackground;
            case CommonRarity.Rare:
                return rareBackground;
            case CommonRarity.Epic:
                return epicBackground;
            case CommonRarity.Legendary:
                return legendaryBackground;
            default:
                return commonBackground;
        }
    }
    
    private Sprite GetGoldAmountBackground(int goldAmount)
    {
        if (goldAmount >= highGoldThreshold && highGoldBackground != null)
        {
            return highGoldBackground;
        }
        else if (goldAmount >= mediumGoldThreshold && mediumGoldBackground != null)
        {
            return mediumGoldBackground;
        }
        else
        {
            return lowGoldBackground ?? commonBackground;
        }
    }
    
    private Sprite GetLandPriceBackground(GameConfig.LandGradeConfig landConfig)
    {
        if (landConfig == null)
            return lowPriceLandBackground ?? commonBackground;
            
        int landPrice = landConfig.price;
        
        if (landPrice >= highPriceLandThreshold && highPriceLandBackground != null)
        {
            return highPriceLandBackground;
        }
        else if (landPrice >= mediumPriceLandThreshold && mediumPriceLandBackground != null)
        {
            return mediumPriceLandBackground;
        }
        else
        {
            return lowPriceLandBackground ?? commonBackground;
        }
    }
    
    private CommonRarity GetEquipmentRarity(int equipmentId)
    {
        if (equipDatabase != null)
        {
            var equip = equipDatabase.GetEquipById(equipmentId);
            if (equip != null)
            {
                return ConvertToCommonRarity(equip.Rarity.ToString());
            }
        }
        return CommonRarity.Common;
    }
    
    private CommonRarity GetPickaxeRarity(int pickaxeId)
    {
        if (pickaxeDatabase != null)
        {
            var pickaxe = pickaxeDatabase.GetPickaxeById(pickaxeId);
            if (pickaxe != null)
            {
                return ConvertTreasureRarityToCommonRarity(pickaxe.Rarity);
            }
        }
        return CommonRarity.Common;
    }
    
    private CommonRarity GetYardDecorRarity(int yardDecorId)
    {
        if (yardDecorDatabase != null)
        {
            var decor = yardDecorDatabase.GetDecorById(yardDecorId);
            if (decor != null)
            {
                return ConvertTreasureRarityToCommonRarity(decor.Rarity);
            }
        }
        return CommonRarity.Common;
    }
    
    private CommonRarity ConvertTreasureRarityToCommonRarity(TreasureRarity rarity)
    {
        return rarity switch
        {
            TreasureRarity.凡品 => CommonRarity.Common,
            TreasureRarity.下品 => CommonRarity.Rare,
            TreasureRarity.中品 => CommonRarity.Epic,
            TreasureRarity.上品 => CommonRarity.Legendary,
            TreasureRarity.极品 => CommonRarity.Legendary,
            TreasureRarity.仙品 => CommonRarity.Legendary,
            TreasureRarity.完美 => CommonRarity.Legendary,
            TreasureRarity.先天 => CommonRarity.Legendary,
            TreasureRarity.至宝 => CommonRarity.Legendary,
            _ => CommonRarity.Common
        };
    }
    
    private CommonRarity ConvertToCommonRarity(string rarityString)
    {
        switch (rarityString)
        {
            case "普通":
                return CommonRarity.Common;
            case "稀有":
                return CommonRarity.Rare;
            case "史诗":
                return CommonRarity.Epic;
            case "传说":
                return CommonRarity.Legendary;
            default:
                return CommonRarity.Common;
        }
    }
    
    public void OnConfirmResult()
    {
        Debug.Log("开始确认拜神结果...");
        
        // 将结果添加到玩家数据（排除"下次再来"）
        foreach (var result in currentResults)
        {
            if (result.type != WorshipResultType.TryAgain)
            {
                ApplyResultToPlayer(result);
            }
        }
        
        // 保存数据
        DigManager.Instance.SavePlayerData();
        DigManager.Instance.NotifyPlayerDataChanged();
        
        // 重新计算身价
        var equipDatabase = FindObjectOfType<PersonalEquipDatabase>();
        var yardDatabase = FindObjectOfType<PersonalYardDecorDatabase>();
        // 身价现在会自动更新，不需要手动计算
        
        RefreshUI();
        
        // 关闭结果弹窗
        if (resultPanel != null)
            resultPanel.SetActive(false);
        
        // 重新启用拜神按钮
        SetWorshipButtonsEnabled(true);
        
        currentResults.Clear();
        Debug.Log("拜神结果确认完成，拜神按钮已重新启用");
    }
    
    private void ApplyResultToPlayer(WorshipResult result)
    {
        // 如果是转化物品，直接给金币而不给原物品
        if (result.isConversion)
        {
            DigManager.Instance.Player.Gold += result.conversionGoldAmount;
            Debug.Log($"拜神转化获得金币: {result.conversionGoldAmount} (原物品已拥有)");
            return;
        }
        
        // 普通物品处理
        switch (result.type)
        {
                         case WorshipResultType.Land:
                if (result.landConfig != null)
                {
                    DigManager.Instance.Player.AddLandCount(result.landConfig.landID, 1);
                    Debug.Log($"拜神获得地块: {result.landConfig.landName}");
                }
                break;
            case WorshipResultType.Equipment:
                DigManager.Instance.Player.AddEquip(result.equipmentId);
                Debug.Log($"拜神获得装备: ID={result.equipmentId}");
                break;
            case WorshipResultType.Pickaxe:
                DigManager.Instance.Player.AddPickaxe(result.pickaxeId);
                Debug.Log($"拜神获得锄头: ID={result.pickaxeId}");
                break;
            case WorshipResultType.YardDecor:
                DigManager.Instance.Player.AddYardDecor(result.yardDecorId);
                Debug.Log($"拜神获得院子装饰: ID={result.yardDecorId}");
                break;
            case WorshipResultType.Gold:
                DigManager.Instance.Player.Gold += result.goldAmount;
                Debug.Log($"拜神获得金币: {result.goldAmount}");
                break;
        }
    }
    

}

// 神祇类型枚举
public enum GodType
{
    CaiShen,    // 财神
    MaZu,       // 妈祖
    TuDiYe,     // 土地爷
    XingJun     // 星君
}

// 神祇配置类
[System.Serializable]
public class GodConfig
{
    [Header("神祇基本信息")]
    public string godName = "财神";
    public GodType godType = GodType.CaiShen;
    public Sprite godAvatar; // 神祇头像
    
    [Header("拜神价格")]
    public int singleWorshipPrice = 1000;
    public int tenWorshipPrice = 9000;
    
    [Header("统一抽奖池配置")]
    [Tooltip("所有奖励类型都在这个池子里配置，概率总和必须等于100%")]
    public List<GodPoolItem> godPool = new List<GodPoolItem>();
    
    [Header("概率验证（只读）")]
    [SerializeField, Range(0f, 100f)]
    [Tooltip("当前配置的总概率，应该等于100%")]
    private float totalProbability = 0f;
    
    public void ValidateProbabilities()
    {
        totalProbability = 0f;
        if (godPool != null)
        {
            foreach (var item in godPool)
            {
                totalProbability += item.probability;
            }
        }
        
        if (Mathf.Abs(totalProbability - 100f) > 0.01f)
        {
            Debug.LogWarning($"神祇 {godName} 的概率总和为 {totalProbability:F2}%，应该等于100%");
        }
    }
    
    /// <summary>
    /// 自动填充奖池 - 从数据库中提取所有ID并平均分配概率
    /// </summary>
    public void AutoFillPool(PersonalEquipDatabase equipDb = null, PickaxeDatabase pickaxeDb = null, PersonalYardDecorDatabase yardDecorDb = null)
    {
        if (godPool == null)
            godPool = new List<GodPoolItem>();
            
        godPool.Clear();
        
        List<GodPoolItem> items = new List<GodPoolItem>();
        
        switch (godType)
        {
            case GodType.CaiShen: // 财神 - 自动填充金币奖励
                items.Add(new GodPoolItem { rewardType = RewardType.Gold, goldAmount = 100 });
                items.Add(new GodPoolItem { rewardType = RewardType.Gold, goldAmount = 500 });
                items.Add(new GodPoolItem { rewardType = RewardType.Gold, goldAmount = 1000 });
                items.Add(new GodPoolItem { rewardType = RewardType.Gold, goldAmount = 2000 });
                items.Add(new GodPoolItem { rewardType = RewardType.Gold, goldAmount = 5000 });
                items.Add(new GodPoolItem { rewardType = RewardType.Gold, goldAmount = 10000 });
                break;
                
            case GodType.TuDiYe: // 土地爷 - 自动填充地块
                var gameConfig = GameConfigManager.Instance?.gameConfig;
                if (gameConfig?.landGradeConfigs != null)
                {
                    foreach (var landConfig in gameConfig.landGradeConfigs)
                    {
                        items.Add(new GodPoolItem { 
                            rewardType = RewardType.Land, 
                            landID = landConfig.landID 
                        });
                    }
                }
                break;
                
            case GodType.MaZu: // 妈祖 - 自动填充装备和锄头
                // 添加装备
                if (equipDb?.AllEquips != null)
                {
                    foreach (var equip in equipDb.AllEquips)
                    {
                        items.Add(new GodPoolItem { 
                            rewardType = RewardType.Equipment, 
                            equipmentId = equip.ID 
                        });
                    }
                }
                else
                {
                    Debug.LogWarning("equipDatabase未传入，无法自动填充装备");
                }
                
                // 添加锄头
                if (pickaxeDb?.AllPickaxes != null)
                {
                    foreach (var pickaxe in pickaxeDb.AllPickaxes)
                    {
                        items.Add(new GodPoolItem { 
                            rewardType = RewardType.Pickaxe, 
                            pickaxeId = pickaxe.PickaxeID 
                        });
                    }
                }
                else
                {
                    Debug.LogWarning("pickaxeDatabase未传入，无法自动填充锄头");
                }
                break;
                
            case GodType.XingJun: // 星君 - 自动填充院子装饰
                if (yardDecorDb?.AllDecors != null)
                {
                    foreach (var decor in yardDecorDb.AllDecors)
                    {
                        items.Add(new GodPoolItem { 
                            rewardType = RewardType.YardDecor, 
                            yardDecorId = decor.ID 
                        });
                    }
                }
                else
                {
                    Debug.LogWarning("yardDecorDatabase未传入，无法自动填充院子装饰");
                }
                break;
        }
        
        // 添加"下次再来"选项
        items.Add(new GodPoolItem { rewardType = RewardType.TryAgain });
        
        // 平均分配概率
        if (items.Count > 0)
        {
            float baseRewardProbability = 80f; // 实际奖励占80%
            float tryAgainProbability = 20f;   // 下次再来占20%
            
            int rewardItemCount = items.Count - 1; // 除去"下次再来"
            if (rewardItemCount > 0)
            {
                float individualProbability = baseRewardProbability / rewardItemCount;
                
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i].rewardType == RewardType.TryAgain)
                    {
                        items[i].probability = tryAgainProbability;
                    }
                    else
                    {
                        items[i].probability = individualProbability;
                    }
                }
            }
        }
        
        godPool.AddRange(items);
        ValidateProbabilities();
        
        Debug.Log($"神祇 {godName} 自动填充完成，共 {godPool.Count} 个奖励项");
    }
    

    
    public void InitializeDefaultPool()
    {
        if (godPool == null)
            godPool = new List<GodPoolItem>();
            
        godPool.Clear();
        
        // 根据神祇类型设置默认池子
        switch (godType)
        {
            case GodType.CaiShen: // 财神专门金币
                godPool.Add(new GodPoolItem { rewardType = RewardType.Gold, goldAmount = 100, probability = 30f });
                godPool.Add(new GodPoolItem { rewardType = RewardType.Gold, goldAmount = 500, probability = 20f });
                godPool.Add(new GodPoolItem { rewardType = RewardType.Gold, goldAmount = 2000, probability = 10f });
                godPool.Add(new GodPoolItem { rewardType = RewardType.Gold, goldAmount = 10000, probability = 5f });
                godPool.Add(new GodPoolItem { rewardType = RewardType.TryAgain, probability = 35f });
                break;
                
            case GodType.TuDiYe: // 土地爷专门地块
                godPool.Add(new GodPoolItem { rewardType = RewardType.Land, landID = "land_D", probability = 40f });
                godPool.Add(new GodPoolItem { rewardType = RewardType.Land, landID = "land_C", probability = 30f });
                godPool.Add(new GodPoolItem { rewardType = RewardType.Land, landID = "land_B", probability = 15f });
                godPool.Add(new GodPoolItem { rewardType = RewardType.Land, landID = "land_A", probability = 10f });
                godPool.Add(new GodPoolItem { rewardType = RewardType.TryAgain, probability = 5f });
                break;
                
            case GodType.MaZu: // 妈祖专门锄头和装备
                godPool.Add(new GodPoolItem { rewardType = RewardType.Equipment, equipmentId = 1, probability = 3f });
                godPool.Add(new GodPoolItem { rewardType = RewardType.Equipment, equipmentId = 2, probability = 3f });
                godPool.Add(new GodPoolItem { rewardType = RewardType.Pickaxe, pickaxeId = 1, probability = 5f });
                godPool.Add(new GodPoolItem { rewardType = RewardType.Pickaxe, pickaxeId = 2, probability = 5f });
                godPool.Add(new GodPoolItem { rewardType = RewardType.TryAgain, probability = 84f });
                break;
                
            case GodType.XingJun: // 星君专门院子装饰
                godPool.Add(new GodPoolItem { rewardType = RewardType.YardDecor, yardDecorId = 101, probability = 4f });
                godPool.Add(new GodPoolItem { rewardType = RewardType.YardDecor, yardDecorId = 102, probability = 4f });
                godPool.Add(new GodPoolItem { rewardType = RewardType.YardDecor, yardDecorId = 103, probability = 2f });
                godPool.Add(new GodPoolItem { rewardType = RewardType.TryAgain, probability = 90f });
                break;
        }
        
        ValidateProbabilities();
    }
}











// 更新后的WorshipResult类
[System.Serializable]
public class WorshipResult
{
    public WorshipResultType type;
    public GameConfig.LandGradeConfig landConfig; // 使用LandGradeConfig代替landID
    public int equipmentId;
    public int pickaxeId;
    public int yardDecorId;
    public int goldAmount;
    
    // 动态转化相关
    public bool isConversion = false;                    // 是否是转化结果
    public WorshipResultType originalType;               // 转化前的类型
    public int originalEquipmentId;                      // 转化前的装备ID
    public int originalYardDecorId;                      // 转化前的装饰ID
    public int conversionGoldAmount;                     // 转化后的金币数量
}

public enum WorshipResultType
{
    Land,
    Equipment,
    Pickaxe,
    YardDecor,
    Gold,
    TryAgain
}

public enum RewardType
{
    Land,
    Equipment,
    Pickaxe,
    YardDecor,
    Gold,
    TryAgain
}

// 统一的神祇奖池项
[System.Serializable]
public class GodPoolItem
{
    [Header("奖励类型")]
    public RewardType rewardType = RewardType.TryAgain;
    
    [Header("奖励参数")]
    [Tooltip("地块ID（当类型为Land时使用）")]
    public string landID = "";
    
    [Tooltip("装备ID（当类型为Equipment时使用）")]
    public int equipmentId = 0;
    
    [Tooltip("锄头ID（当类型为Pickaxe时使用）")]
    public int pickaxeId = 0;
    
    [Tooltip("院子装饰ID（当类型为YardDecor时使用）")]
    public int yardDecorId = 0;
    
    [Tooltip("金币数量（当类型为Gold时使用）")]
    public int goldAmount = 0;
    
    [Header("概率设置")]
    [Range(0f, 100f)]
    [Tooltip("获得此奖励的概率（百分比）")]
    public float probability = 10f;
} 