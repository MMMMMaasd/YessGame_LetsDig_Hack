using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

/// <summary>
/// 发现完整宝物弹窗
/// 当宝物被完整揭露时显示此界面
/// </summary>
public class FindTreasurePopup : MonoBehaviour
{
    [Header("===== UI组件引用 =====")]
    [Tooltip("关闭按钮（背景黑色按钮）")]
    public Button closeButton;
    
    [Tooltip("宝物图片（Treasure_Obtain）")]
    public Image treasureObtainImage;
    
    [Tooltip("品阶标签（Treasure_Rank_tag）")]
    public Image treasureRankTag;
    
    [Tooltip("品阶文本（rank_text，Treasure_Rank_tag的子物体）")]
    public TextMeshProUGUI rankText;
    
    [Tooltip("背景图（shaped_tag）")]
    public Image shapedTagBackground;
    
    [Tooltip("宝物名称文本（name_text，Treasure_Info_V2的子物体）")]
    public TextMeshProUGUI treasureNameText;
    
    [Tooltip("宝物图标（Treasure_Icon，Treasure_Info_V2的子物体）")]
    public Image treasureIconImage;
    
    [Tooltip("新获得标记（NEW_TREASURE，Treasure_Info_V2的子物体）")]
    public GameObject newTreasureMarker;
    
    [Tooltip("重复获得标记（REPEAT_TREASURE，Treasure_Info_V2的子物体）")]
    public GameObject repeatTreasureMarker;
    
    [Tooltip("宝物信息容器（Treasure_Info_V2）")]
    public GameObject treasureInfoContainer;
    
    [Tooltip("获得标题图片（Obtain_Title）")]
    public GameObject obtainTitleImage;
    
    [Tooltip("粒子特效1（Item_FX_yellow_Light）")]
    public GameObject particleFX1;
    
    [Tooltip("粒子特效2（VFX_find_full_treasure_blast）")]
    public GameObject particleFX2;
    
    [Header("===== 位移动画起始位置标记 =====")]
    [Tooltip("获得标题的起始位置标记")]
    public GameObject obtainTitleStartPosition;
    
    [Tooltip("宝物信息容器的起始位置标记")]
    public GameObject treasureInfoStartPosition;
    
    [Tooltip("品阶标签的起始位置标记")]
    public GameObject rankTagStartPosition;
    
    [Header("===== 动画参数设置 =====")]
    [Header("动画持续时间")]
    [SerializeField] private float backgroundScaleDuration = 0.7f;
    [SerializeField] private float particleScaleDuration = 2f;
    [SerializeField] private float treasureObtainScaleDuration = 1f;
    [SerializeField] private float rankTagScaleDuration = 2.5f;
    [SerializeField] private float obtainTitleScaleDuration = 1.5f;
    [SerializeField] private float infoContainerScaleDuration = 3f;
    
    [Header("动画播放延迟")]
    [SerializeField] private float backgroundDelay = 0f;
    [SerializeField] private float particleDelay = 0f;
    [SerializeField] private float treasureObtainDelay = 0.3f;
    [SerializeField] private float rankTagDelay = 0.3f;
    [SerializeField] private float obtainTitleDelay = 0.3f;
    [SerializeField] private float infoContainerDelay = 0.3f;
    
    [Header("动画起始缩放")]
    [SerializeField] private float scaleFrom = 0f;
    
    [Header("动画目标缩放")]
    #pragma warning disable 0414
    [SerializeField] private float scaleTo = 1f;
    #pragma warning restore 0414
    
    [Header("粒子特效缩放倍数")]
    [SerializeField] private float particleScaleMultiplier = 1f;
    
    [Header("宝物图片缩放倍数")]
    [Tooltip("控制所有宝物图片的整体大小。推荐值：0.5-1.0")]
    [SerializeField] private float treasureImageScaleMultiplier = 0.7f;
    
    [Header("回弹效果强度")]
    [Tooltip("回弹强度系数，数值越大回弹越明显。推荐值：6-12")]
    [SerializeField] private float overshootStrength = 5f;
    
    // 私有变量
    private TreasureInstance _currentTreasure;
    private Vector3 _originalBackgroundScale;
    private Vector3 _originalTreasureObtainScale;
    private Vector3 _originalRankTagScale;
    private Vector3 _originalObtainTitleScale;
    private Vector3 _originalInfoContainerScale;
    private Vector3 _originalParticleFX1Scale;
    private Vector3 _originalParticleFX2Scale;
    
    // 保存原始位置（用于位移动画）
    private Vector2 _originalObtainTitlePosition;
    private Vector2 _originalTreasureInfoPosition;
    private Vector2 _originalRankTagPosition;
    
    void Awake()
    {
        InitializeComponents();
        SaveOriginalScales();
    }
    
    void Start()
    {
        // 绑定关闭按钮事件
        if (closeButton != null)
        {
            closeButton.onClick.AddListener(ClosePopup);
        }
    }
    
    /// <summary>
    /// 初始化组件 - 如果未手动拖拽，则尝试通过名称查找
    /// </summary>
    void InitializeComponents()
    {
        if (closeButton == null)
            closeButton = FindComponentByName<Button>("Button_Black");
        
        if (treasureObtainImage == null)
            treasureObtainImage = FindComponentByName<Image>("Treasure_Obtain");
        
        if (treasureRankTag == null)
            treasureRankTag = FindComponentByName<Image>("Treasure_Rank_tag");
        
        if (rankText == null && treasureRankTag != null)
            rankText = treasureRankTag.GetComponent<RectTransform>().Find("rank_text")?.GetComponent<TextMeshProUGUI>();
        
        if (shapedTagBackground == null)
            shapedTagBackground = FindComponentByName<Image>("shaped_tag");
        
        // 查找 Treasure_Info_V2 容器
        RectTransform infoTransform = GetComponent<RectTransform>().Find("Treasure_Info_V2") as RectTransform;
        if (infoTransform == null)
            infoTransform = FindTransformByName(GetComponent<RectTransform>(), "Treasure_Info_V2") as RectTransform;
        
        if (infoTransform != null)
        {
            if (treasureInfoContainer == null)
                treasureInfoContainer = infoTransform.gameObject;
            
            if (treasureNameText == null)
                treasureNameText = infoTransform.Find("name_text")?.GetComponent<TextMeshProUGUI>();
            
            if (treasureIconImage == null)
            {
                RectTransform iconTransform = infoTransform.Find("Treasure_Icon") as RectTransform;
                if (iconTransform != null)
                    treasureIconImage = iconTransform.GetComponent<Image>();
            }
            
            if (newTreasureMarker == null)
            {
                RectTransform newMarker = infoTransform.Find("NEW_TREASURE") as RectTransform;
                if (newMarker != null)
                    newTreasureMarker = newMarker.gameObject;
            }
            
            if (repeatTreasureMarker == null)
            {
                RectTransform repeatMarker = infoTransform.Find("REPEAT_TREASURE") as RectTransform;
                if (repeatMarker != null)
                    repeatTreasureMarker = repeatMarker.gameObject;
            }
        }
        
        if (obtainTitleImage == null)
            obtainTitleImage = FindGameObjectByName("Obtain_Title");
        
        if (particleFX1 == null)
            particleFX1 = FindGameObjectByName("Item_FX_yellow_Light");
        
        if (particleFX2 == null)
            particleFX2 = FindGameObjectByName("VFX_find_full_treasure_blast");
        
        // 查找位置标记
        if (obtainTitleStartPosition == null)
            obtainTitleStartPosition = FindGameObjectByName("Obtain_Title_Position");
        
        if (treasureInfoStartPosition == null)
            treasureInfoStartPosition = FindGameObjectByName("Treasure_Info_Position");
        
        if (rankTagStartPosition == null)
            rankTagStartPosition = FindGameObjectByName("Rank_tag_Position");
        
        // 输出调试信息
        Debug.Log($"[FindTreasurePopup] 组件初始化完成:");
        Debug.Log($"  - closeButton: {(closeButton != null ? "✓" : "✗")}");
        Debug.Log($"  - treasureObtainImage: {(treasureObtainImage != null ? "✓" : "✗")}");
        Debug.Log($"  - treasureRankTag: {(treasureRankTag != null ? "✓" : "✗")}");
        Debug.Log($"  - shapedTagBackground: {(shapedTagBackground != null ? "✓" : "✗")}");
        Debug.Log($"  - treasureInfoContainer: {(treasureInfoContainer != null ? "✓" : "✗")}");
    }
    
    /// <summary>
    /// 保存所有元素的原始缩放值和位置
    /// </summary>
    void SaveOriginalScales()
    {
        if (shapedTagBackground != null)
            _originalBackgroundScale = shapedTagBackground.GetComponent<RectTransform>().localScale;
        
        if (treasureObtainImage != null)
        {
            // ✅ 应用宝物图片缩放倍数
            _originalTreasureObtainScale = treasureObtainImage.GetComponent<RectTransform>().localScale * treasureImageScaleMultiplier;
            Debug.Log($"[FindTreasurePopup] 宝物大图缩放设置: {_originalTreasureObtainScale} (倍数: {treasureImageScaleMultiplier})");
        }
        
        if (treasureRankTag != null)
        {
            _originalRankTagScale = treasureRankTag.GetComponent<RectTransform>().localScale;
            _originalRankTagPosition = treasureRankTag.GetComponent<RectTransform>().anchoredPosition;
        }
        
        if (obtainTitleImage != null)
        {
            _originalObtainTitleScale = obtainTitleImage.GetComponent<RectTransform>().localScale;
            _originalObtainTitlePosition = obtainTitleImage.GetComponent<RectTransform>().anchoredPosition;
        }
        
        if (treasureInfoContainer != null)
        {
            // ✅ 应用宝物图片缩放倍数到信息容器（包含小图标）
            _originalInfoContainerScale = treasureInfoContainer.GetComponent<RectTransform>().localScale * treasureImageScaleMultiplier;
            _originalTreasureInfoPosition = treasureInfoContainer.GetComponent<RectTransform>().anchoredPosition;
            Debug.Log($"[FindTreasurePopup] 宝物信息容器缩放设置: {_originalInfoContainerScale} (倍数: {treasureImageScaleMultiplier})");
        }
        
        if (particleFX1 != null)
            _originalParticleFX1Scale = particleFX1.transform.localScale;
        
        if (particleFX2 != null)
            _originalParticleFX2Scale = particleFX2.transform.localScale;
    }
    
    /// <summary>
    /// 设置并显示宝物信息
    /// </summary>
    /// <param name="treasure">宝物实例</param>
    public void SetupAndShow(TreasureInstance treasure)
    {
        _currentTreasure = treasure;
        
        if (treasure == null)
        {
            Debug.LogError("[FindTreasurePopup] 传入的宝物实例为空！");
            return;
        }
        
        // 设置宝物信息
        SetupTreasureInfo(treasure);
        
        // 播放动画
        PlayShowAnimation();
    }
    
    /// <summary>
    /// 设置宝物信息
    /// </summary>
    void SetupTreasureInfo(TreasureInstance treasure)
    {
        Debug.Log($"[FindTreasurePopup] ========================================");
        Debug.Log($"[FindTreasurePopup] 🎯 开始设置宝物信息");
        Debug.Log($"[FindTreasurePopup] 宝物: {treasure?.Template?.treasureName ?? "null"}");
        Debug.Log($"[FindTreasurePopup] ========================================");
        
        // 检查是否是首次获得宝物
        bool isNewTreasure = CheckIfNewTreasure(treasure);
        
        Debug.Log($"[FindTreasurePopup] ========================================");
        Debug.Log($"[FindTreasurePopup] 📊 检查结果: isNewTreasure = {isNewTreasure}");
        Debug.Log($"[FindTreasurePopup] ========================================");
        
        // 1. 设置宝物名称
        if (treasureNameText != null)
        {
            string treasureName = treasure.Template?.treasureName ?? "未知宝物";
            if (!isNewTreasure)
            {
                // 重复获得显示"灵魄"（不是"--灵魄"）
                treasureName += "灵魄";
            }
            treasureNameText.text = treasureName;
            Debug.Log($"[FindTreasurePopup] 📝 设置宝物名称: {treasureName}");
        }
        
        // 2. 设置品阶标签图片和文本
        if (treasureRankTag != null || rankText != null)
        {
            TreasureRarity rarity = treasure.GetCurrentRarity();
            
            if (treasureRankTag != null && GameConfigManager.Instance != null)
            {
                Sprite rankSprite = GameConfigManager.Instance.GetRarityBackgroundTag(rarity);
                if (rankSprite != null)
                {
                    treasureRankTag.sprite = rankSprite;
                }
            }
            
            if (rankText != null)
            {
                rankText.text = rarity.ToString();
            }
        }
        
        // 3. 设置背景颜色
        if (shapedTagBackground != null)
        {
            TreasureRarity rarity = treasure.GetCurrentRarity();
            if (GameConfigManager.Instance != null)
            {
                Color rarityColor = GameConfigManager.Instance.GetRarityColor(rarity);
                shapedTagBackground.color = rarityColor;
                Debug.Log($"[FindTreasurePopup] 设置背景颜色: {rarity} -> {rarityColor}");
            }
        }
        
        // 4. 设置宝物sprite和动画
        SetupTreasureSprite(treasure, isNewTreasure);
        
        // 5. 设置宝物图标（传入isNewTreasure来决定显示宝物图标还是灵魄图标）
        SetupTreasureIcon(treasure, isNewTreasure);
        
        // 6. 设置新/重复获得标记
        SetupObtainMarkers(isNewTreasure);
    }
    
    /// <summary>
    /// 设置宝物Sprite和动画（Treasure_Obtain大图）
    /// </summary>
    void SetupTreasureSprite(TreasureInstance treasure, bool isNewTreasure)
    {
        if (treasureObtainImage == null)
        {
            Debug.LogWarning("[FindTreasurePopup] treasureObtainImage未设置，无法加载宝物图标");
            return;
        }
        
        // ✅ 使用TreasureIconLoader加载动态/静态图标
        TreasureIconLoader iconLoader = treasureObtainImage.GetComponent<TreasureIconLoader>();
        if (iconLoader == null)
        {
            // 自动添加TreasureIconLoader组件
            iconLoader = treasureObtainImage.gameObject.AddComponent<TreasureIconLoader>();
            Debug.Log("[FindTreasurePopup] ✅ 自动为treasureObtainImage添加TreasureIconLoader组件");
            
            // 确保有Animator组件
            if (treasureObtainImage.GetComponent<Animator>() == null)
            {
                Animator animator = treasureObtainImage.gameObject.AddComponent<Animator>();
                animator.enabled = true;
                Debug.Log("[FindTreasurePopup] ✅ 自动为treasureObtainImage添加Animator组件");
            }
        }
        
        // 加载宝物图标
        iconLoader.LoadTreasureIcon(treasure);
        Debug.Log($"[FindTreasurePopup] ✅ 使用TreasureIconLoader加载Treasure_Obtain: {treasure.TreasureID} (首次={isNewTreasure})");
    }
    
    /// <summary>
    /// 设置宝物图标（Treasure_Icon小图标）
    /// </summary>
    void SetupTreasureIcon(TreasureInstance treasure, bool isNewTreasure)
    {
        if (treasureIconImage == null)
        {
            Debug.LogWarning("[FindTreasurePopup] treasureIconImage未设置，无法加载宝物小图标");
            return;
        }
        
        if (isNewTreasure)
        {
            // ✅ 首次获得宝物：显示宝物图标
            treasureIconImage.gameObject.SetActive(true);
            
            TreasureIconLoader iconLoader = treasureIconImage.GetComponent<TreasureIconLoader>();
            if (iconLoader == null)
            {
                // 自动添加TreasureIconLoader组件
                iconLoader = treasureIconImage.gameObject.AddComponent<TreasureIconLoader>();
                Debug.Log("[FindTreasurePopup] ✅ 自动为treasureIconImage添加TreasureIconLoader组件");
                
                // 确保有Animator组件
                if (treasureIconImage.GetComponent<Animator>() == null)
                {
                    Animator animator = treasureIconImage.gameObject.AddComponent<Animator>();
                    animator.enabled = true;
                    Debug.Log("[FindTreasurePopup] ✅ 自动为treasureIconImage添加Animator组件");
                }
            }
            
            // 加载宝物图标
            iconLoader.LoadTreasureIcon(treasure);
            Debug.Log($"[FindTreasurePopup] ✅ 首次获得，加载宝物图标: {treasure.TreasureID}");
        }
        else
        {
            // ✅ 重复获得（灵魄）：加载灵魄Item图标
            LoadFragmentIcon(treasure);
        }
    }
    
    /// <summary>
    /// 加载灵魄Item图标（从Item.csv/json配置）
    /// </summary>
    void LoadFragmentIcon(TreasureInstance treasure)
    {
        Debug.Log($"[FindTreasurePopup] ========== 开始加载灵魄图标 ==========");
        Debug.Log($"[FindTreasurePopup] 宝物: {treasure?.Template?.treasureName ?? "null"} (ID: {treasure?.TreasureID ?? "null"})");
        
        if (treasureIconImage == null)
        {
            Debug.LogWarning("[FindTreasurePopup] ⚠️ treasureIconImage未设置，无法加载灵魄图标");
            return;
        }
        
        // 获取宝物配置
        var treasureConfig = ConfigSystem.ConfigManager.Instance?.GetTreasureConfigByName(treasure.TreasureID);
        if (treasureConfig == null)
        {
            Debug.LogWarning($"[FindTreasurePopup] ❌ 无法找到宝物配置: {treasure.TreasureID}");
            treasureIconImage.gameObject.SetActive(false);
            return;
        }
        
        Debug.Log($"[FindTreasurePopup] ✅ 找到宝物配置: {treasureConfig.DisplayName}");
        
        // 获取灵魄Item ID
        int fragmentItemID = treasureConfig.FragmentItemID;
        Debug.Log($"[FindTreasurePopup] FragmentItemID = {fragmentItemID}");
        
        if (fragmentItemID <= 0)
        {
            Debug.LogWarning($"[FindTreasurePopup] ❌ 宝物 {treasure.TreasureID} 没有配置FragmentItemID或FragmentItemID<=0");
            treasureIconImage.gameObject.SetActive(false);
            return;
        }
        
        // 从Item配置获取图标路径
        var itemConfig = ConfigSystem.ConfigManager.Instance?.GetItemConfig(fragmentItemID);
        if (itemConfig == null)
        {
            Debug.LogWarning($"[FindTreasurePopup] ❌ 无法找到灵魄Item配置: ItemID={fragmentItemID}");
            treasureIconImage.gameObject.SetActive(false);
            return;
        }
        
        Debug.Log($"[FindTreasurePopup] ✅ 找到灵魄Item配置: {itemConfig.DisplayName}");
        Debug.Log($"[FindTreasurePopup] 原始IconPath: '{itemConfig.IconPath}'");
        
        if (string.IsNullOrEmpty(itemConfig.IconPath))
        {
            Debug.LogWarning($"[FindTreasurePopup] ❌ 灵魄Item的IconPath为空: ItemID={fragmentItemID}");
            treasureIconImage.gameObject.SetActive(false);
            return;
        }
        
        // 显示图标GameObject
        treasureIconImage.gameObject.SetActive(true);
        Debug.Log($"[FindTreasurePopup] ✅ treasureIconImage已激活");
        
        // ✅ 从IconPath中移除可能的GroupName（例如"Items/"或"Treasures/"）
        string originalPath = itemConfig.IconPath;
        string iconPath = originalPath;
        
        if (iconPath.Contains("/"))
        {
            iconPath = iconPath.Substring(iconPath.LastIndexOf('/') + 1);
            Debug.Log($"[FindTreasurePopup] 🔄 移除GroupName:");
            Debug.Log($"[FindTreasurePopup]    原路径: '{originalPath}'");
            Debug.Log($"[FindTreasurePopup]    新路径: '{iconPath}'");
        }
        else
        {
            Debug.Log($"[FindTreasurePopup] ℹ️ IconPath中没有'/'，直接使用: '{iconPath}'");
        }
        
        Debug.Log($"[FindTreasurePopup] 🚀 准备通过Addressables加载: '{iconPath}'");
        
        // 使用Addressables加载
        Addressables.LoadAssetAsync<Sprite>(iconPath).Completed += (handle) =>
        {
            Debug.Log($"[FindTreasurePopup] Addressables加载完成，状态: {handle.Status}");
            
            if (handle.Status == AsyncOperationStatus.Succeeded && handle.Result != null && treasureIconImage != null)
            {
                treasureIconImage.sprite = handle.Result;
                Debug.Log($"[FindTreasurePopup] ✅✅✅ 灵魄图标加载成功！");
                Debug.Log($"[FindTreasurePopup]    Key: '{iconPath}'");
                Debug.Log($"[FindTreasurePopup]    Sprite Name: {handle.Result.name}");
                Debug.Log($"[FindTreasurePopup]    Sprite Size: {handle.Result.rect.width}x{handle.Result.rect.height}");
            }
            else
            {
                Debug.LogError($"[FindTreasurePopup] ❌❌❌ 灵魄图标加载失败！");
                Debug.LogError($"[FindTreasurePopup]    Key: '{iconPath}'");
                Debug.LogError($"[FindTreasurePopup]    Status: {handle.Status}");
                
                if (handle.Status == AsyncOperationStatus.Failed)
                {
                    Debug.LogError($"[FindTreasurePopup]    Exception: {handle.OperationException?.Message ?? "null"}");
                }
                
                if (handle.Result == null)
                {
                    Debug.LogError($"[FindTreasurePopup]    Result is null");
                }
                
                if (treasureIconImage == null)
                {
                    Debug.LogError($"[FindTreasurePopup]    treasureIconImage is null");
                }
                
                Debug.LogError($"[FindTreasurePopup] 💡 请检查:");
                Debug.LogError($"[FindTreasurePopup]    1. Addressables中是否有Key='{iconPath}'的资源");
                Debug.LogError($"[FindTreasurePopup]    2. 资源是否被标记为Addressable");
                Debug.LogError($"[FindTreasurePopup]    3. Group名称是否正确（当前移除了GroupName）");
                
                if (treasureIconImage != null)
                {
                    treasureIconImage.gameObject.SetActive(false);
                }
            }
        };
        
        Debug.Log($"[FindTreasurePopup] ========== 灵魄图标加载请求已发出 ==========");
    }
    
    /// <summary>
    /// 设置新/重复获得标记
    /// </summary>
    void SetupObtainMarkers(bool isNewTreasure)
    {
        Debug.Log($"[FindTreasurePopup] ========== 设置获得标记 ==========");
        Debug.Log($"[FindTreasurePopup] isNewTreasure = {isNewTreasure}");
        
        if (newTreasureMarker != null)
        {
            newTreasureMarker.SetActive(isNewTreasure);
            Debug.Log($"[FindTreasurePopup] NEW_TREASURE 标记 → {(isNewTreasure ? "✅ 显示" : "❌ 隐藏")}");
        }
        else
        {
            Debug.LogWarning($"[FindTreasurePopup] ⚠️ newTreasureMarker 为 null！");
        }
        
        if (repeatTreasureMarker != null)
        {
            repeatTreasureMarker.SetActive(!isNewTreasure);
            Debug.Log($"[FindTreasurePopup] REPEAT_TREASURE 标记 → {(!isNewTreasure ? "✅ 显示" : "❌ 隐藏")}");
        }
        else
        {
            Debug.LogWarning($"[FindTreasurePopup] ⚠️ repeatTreasureMarker 为 null！");
        }
        
        Debug.Log($"[FindTreasurePopup] 最终状态: {(isNewTreasure ? "【首次获得】" : "【重复获得 - 灵魄】")}");
    }
    
    /// <summary>
    /// 检查是否是第一次获得此宝物
    /// 
    /// 🎯 核心逻辑（与DigManager.CollectTreasures紧密结合）：
    /// - DigManager.CollectTreasures先被调用：
    ///   - 如果是首次获得 → 宝物被添加到Inventory
    ///   - 如果是重复获得 → 宝物不添加到Inventory，转为灵魄Item
    /// - 然后FindTreasurePopup.Show被调用
    /// 
    /// 所以检查方法：
    /// - 如果传入的treasure实例在Inventory中 → 首次获得 ✅
    /// - 如果传入的treasure实例不在Inventory中 → 重复获得（已转为灵魄） ✅
    /// </summary>
    bool CheckIfNewTreasure(TreasureInstance treasure)
    {
        Debug.Log($"[FindTreasurePopup] ========== 开始检查宝物获得状态 ==========");
        Debug.Log($"[FindTreasurePopup] 当前宝物: {treasure?.Template?.treasureName ?? "null"} (ID: {treasure?.TreasureID ?? "null"})");
        
        if (DigManager.Instance?.Player?.Inventory == null)
        {
            Debug.LogWarning($"[FindTreasurePopup] ⚠️ DigManager.Instance或Player.Inventory为空，默认为首次获得");
            return true; // 默认为新宝物
        }
        
        int totalInventorySize = DigManager.Instance.Player.Inventory.Count;
        Debug.Log($"[FindTreasurePopup] 玩家背包总宝物数: {totalInventorySize}");
        
        // ✅ 关键判断：检查传入的treasure实例是否在Inventory中
        bool isInInventory = DigManager.Instance.Player.Inventory.Contains(treasure);
        Debug.Log($"[FindTreasurePopup] 传入的treasure实例是否在Inventory中: {isInInventory}");
        
        if (isInInventory)
        {
            // 宝物在Inventory中 → 说明是首次获得（被CollectTreasures添加进去的）
            Debug.Log($"[FindTreasurePopup] ✅ 宝物在Inventory中 → 首次获得");
            Debug.Log($"[FindTreasurePopup] ========== 结果：首次获得 ==========");
            return true;
        }
        else
        {
            // 宝物不在Inventory中 → 说明是重复获得（被CollectTreasures转为灵魄Item了）
            Debug.Log($"[FindTreasurePopup] ✅ 宝物不在Inventory中 → 重复获得（已转为灵魄）");
            Debug.Log($"[FindTreasurePopup] ========== 结果：重复获得（灵魄） ==========");
            return false;
        }
    }
    
    /// <summary>
    /// 播放显示动画
    /// </summary>
    void PlayShowAnimation()
    {
        // 在动画开始前，先将所有需要动画的元素设置为初始缩放（从0开始）
        SetInitialScales();
        
        StartCoroutine(AnimationSequence());
    }
    
    /// <summary>
    /// 设置所有需要动画元素的初始缩放值
    /// </summary>
    void SetInitialScales()
    {
        Vector3 initialScale = Vector3.one * scaleFrom;
        
        if (shapedTagBackground != null)
            shapedTagBackground.GetComponent<RectTransform>().localScale = initialScale;
        
        if (particleFX1 != null)
        {
            particleFX1.transform.localScale = initialScale;
            // 停止粒子播放，等待手动播放
            ParticleSystem ps1 = particleFX1.GetComponent<ParticleSystem>();
            if (ps1 != null)
            {
                ps1.Stop();
            }
        }
        
        if (particleFX2 != null)
        {
            particleFX2.transform.localScale = initialScale;
            // 停止粒子播放，等待手动播放
            ParticleSystem ps2 = particleFX2.GetComponent<ParticleSystem>();
            if (ps2 != null)
            {
                ps2.Stop();
            }
        }
        
        if (treasureObtainImage != null)
            treasureObtainImage.GetComponent<RectTransform>().localScale = initialScale;
        
        if (treasureRankTag != null)
            treasureRankTag.GetComponent<RectTransform>().localScale = initialScale;
        
        if (obtainTitleImage != null)
            obtainTitleImage.GetComponent<RectTransform>().localScale = initialScale;
        
        if (treasureInfoContainer != null)
            treasureInfoContainer.GetComponent<RectTransform>().localScale = initialScale;
    }
    
    /// <summary>
    /// 动画序列协程
    /// </summary>
    IEnumerator AnimationSequence()
    {
        // 1. 背景放大动画
        if (shapedTagBackground != null)
        {
            yield return new WaitForSeconds(backgroundDelay);
            StartCoroutine(ScaleAnimationRectTransform(shapedTagBackground.GetComponent<RectTransform>(), _originalBackgroundScale, backgroundScaleDuration));
        }
        
        // 2. 粒子特效放大
        if (particleFX1 != null)
        {
            yield return new WaitForSeconds(particleDelay - backgroundDelay);
            StartCoroutine(ScaleAnimationTransform(particleFX1.transform, _originalParticleFX1Scale * particleScaleMultiplier, particleScaleDuration));
        }
        
        if (particleFX2 != null)
        {
            StartCoroutine(ScaleAnimationTransform(particleFX2.transform, _originalParticleFX2Scale * particleScaleMultiplier, particleScaleDuration));
        }
        
        // 3. 宝物图片放大
        if (treasureObtainImage != null)
        {
            yield return new WaitForSeconds(treasureObtainDelay - particleDelay);
            StartCoroutine(ScaleAnimationRectTransform(treasureObtainImage.GetComponent<RectTransform>(), _originalTreasureObtainScale, treasureObtainScaleDuration));
        }
        
        // 4. 品阶标签放大+位移
        if (treasureRankTag != null)
        {
            yield return new WaitForSeconds(rankTagDelay - treasureObtainDelay);
            
            // 如果有位置标记，使用组合动画；否则使用纯缩放动画
            if (rankTagStartPosition != null)
            {
                Vector2 startPos = rankTagStartPosition.GetComponent<RectTransform>().anchoredPosition;
                StartCoroutine(ScaleAndMoveAnimationRectTransform(
                    treasureRankTag.GetComponent<RectTransform>(), 
                    _originalRankTagScale, 
                    startPos, 
                    _originalRankTagPosition, 
                    rankTagScaleDuration));
            }
            else
            {
                StartCoroutine(ScaleAnimationRectTransform(treasureRankTag.GetComponent<RectTransform>(), _originalRankTagScale, rankTagScaleDuration));
            }
        }
        
        // 5. 获得标题放大+位移
        if (obtainTitleImage != null)
        {
            yield return new WaitForSeconds(obtainTitleDelay - rankTagDelay);
            
            // 如果有位置标记，使用组合动画；否则使用纯缩放动画
            if (obtainTitleStartPosition != null)
            {
                Vector2 startPos = obtainTitleStartPosition.GetComponent<RectTransform>().anchoredPosition;
                StartCoroutine(ScaleAndMoveAnimationRectTransform(
                    obtainTitleImage.GetComponent<RectTransform>(), 
                    _originalObtainTitleScale, 
                    startPos, 
                    _originalObtainTitlePosition, 
                    obtainTitleScaleDuration));
            }
            else
            {
                StartCoroutine(ScaleAnimationRectTransform(obtainTitleImage.GetComponent<RectTransform>(), _originalObtainTitleScale, obtainTitleScaleDuration));
            }
        }
        
        // 6. 宝物信息容器放大+位移
        if (treasureInfoContainer != null)
        {
            yield return new WaitForSeconds(infoContainerDelay - obtainTitleDelay);
            
            // 如果有位置标记，使用组合动画；否则使用纯缩放动画
            if (treasureInfoStartPosition != null)
            {
                Vector2 startPos = treasureInfoStartPosition.GetComponent<RectTransform>().anchoredPosition;
                StartCoroutine(ScaleAndMoveAnimationRectTransform(
                    treasureInfoContainer.GetComponent<RectTransform>(), 
                    _originalInfoContainerScale, 
                    startPos, 
                    _originalTreasureInfoPosition, 
                    infoContainerScaleDuration));
            }
            else
            {
                StartCoroutine(ScaleAnimationRectTransform(treasureInfoContainer.GetComponent<RectTransform>(), _originalInfoContainerScale, infoContainerScaleDuration));
            }
        }
    }
    
    /// <summary>
    /// 缩放动画协程（RectTransform版本 - 用于UI元素）
    /// </summary>
    IEnumerator ScaleAnimationRectTransform(RectTransform target, Vector3 targetScale, float duration)
    {
        if (target == null) yield break;
        
        Vector3 startScale = Vector3.zero;
        float elapsedTime = 0f;
        
        // 设置初始缩放
        target.localScale = startScale;
        
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / duration;
            
            // 使用EaseOutBack缓动函数，产生弹性效果
            float easedProgress = EaseOutBack(progress);
            
            // ✅ 使用LerpUnclamped允许easedProgress超过1，实现真正的回弹效果
            target.localScale = Vector3.LerpUnclamped(startScale, targetScale, easedProgress);
            
            yield return null;
        }
        
        // 确保最终缩放准确
        target.localScale = targetScale;
    }
    
    /// <summary>
    /// 缩放动画协程（Transform版本 - 用于粒子特效等非UI元素）
    /// </summary>
    IEnumerator ScaleAnimationTransform(Transform target, Vector3 targetScale, float duration)
    {
        if (target == null) yield break;
        
        // 手动播放粒子特效（如果有ParticleSystem组件）
        ParticleSystem ps = target.GetComponent<ParticleSystem>();
        if (ps != null)
        {
            ps.Play();
        }
        
        Vector3 startScale = Vector3.zero;
        float elapsedTime = 0f;
        
        // 设置初始缩放
        target.localScale = startScale;
        
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / duration;
            
            // 使用EaseOutBack缓动函数，产生弹性效果
            float easedProgress = EaseOutBack(progress);
            
            // ✅ 使用LerpUnclamped允许easedProgress超过1，实现真正的回弹效果
            target.localScale = Vector3.LerpUnclamped(startScale, targetScale, easedProgress);
            
            yield return null;
        }
        
        // 确保最终缩放准确
        target.localScale = targetScale;
    }
    
    /// <summary>
    /// 缩放和位移组合动画协程（RectTransform版本 - 带回弹效果）
    /// </summary>
    IEnumerator ScaleAndMoveAnimationRectTransform(RectTransform target, Vector3 targetScale, Vector2 startPos, Vector2 targetPos, float duration)
    {
        if (target == null) yield break;
        
        Vector3 startScale = Vector3.zero;
        float elapsedTime = 0f;
        
        // 设置初始缩放和位置
        target.localScale = startScale;
        target.anchoredPosition = startPos;
        
        while (elapsedTime < duration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / duration;
            
            // 使用EaseOutBack缓动函数，产生弹性效果
            float easedProgress = EaseOutBack(progress);
            
            // 使用LerpUnclamped允许easedProgress超过1，实现真正的回弹效果
            target.localScale = Vector3.LerpUnclamped(startScale, targetScale, easedProgress);
            target.anchoredPosition = Vector2.LerpUnclamped(startPos, targetPos, easedProgress);
            
            yield return null;
        }
        
        // 确保最终缩放和位置准确
        target.localScale = targetScale;
        target.anchoredPosition = targetPos;
    }
    
    /// <summary>
    /// EaseOutBack缓动函数 - 产生弹性超出效果
    /// 使用overshootStrength参数控制回弹强度
    /// 推荐值：6-12，数值越大回弹越明显
    /// </summary>
    float EaseOutBack(float t)
    {
        float c1 = overshootStrength;
        float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(t - 1f, 3f) + c1 * Mathf.Pow(t - 1f, 2f);
    }
    
    /// <summary>
    /// 静态方法：显示宝物发现弹窗
    /// </summary>
    /// <param name="treasure">宝物实例</param>
    /// <param name="popupPrefab">弹窗预制体（可选，如果为null则尝试从Resources加载）</param>
    /// <param name="targetCanvas">目标Canvas（可选，如果为null则自动查找Canvas_Dig）</param>
    public static void Show(TreasureInstance treasure, GameObject popupPrefab = null, Canvas targetCanvas = null)
    {
        if (treasure == null)
        {
            Debug.LogError("[FindTreasurePopup] 无法显示弹窗：宝物实例为空");
            return;
        }
        
        // 查找Canvas - 优先使用指定的Canvas，然后是Canvas_Dig，最后回退到任意Canvas
        Canvas canvas = targetCanvas;
        
        if (canvas == null)
        {
            // 尝试查找Canvas_Dig
            GameObject canvasDigObj = GameObject.Find("Canvas-Dig");
            if (canvasDigObj != null)
            {
                canvas = canvasDigObj.GetComponent<Canvas>();
                if (canvas != null)
                {
                    Debug.Log("[FindTreasurePopup] ✅ 找到Canvas-Dig，在此Canvas下生成弹窗");
                }
            }
        }
        
        if (canvas == null)
        {
            // 回退：查找任意Canvas
            canvas = FindObjectOfType<Canvas>();
            if (canvas != null)
            {
                Debug.LogWarning($"[FindTreasurePopup] ⚠️ 未找到Canvas-Dig，使用 {canvas.name} 作为弹窗容器");
            }
        }
        
        if (canvas == null)
        {
            Debug.LogError("[FindTreasurePopup] 无法显示弹窗：找不到Canvas");
            return;
        }
        
        // 如果没有提供prefab，尝试从Resources加载
        if (popupPrefab == null)
        {
            popupPrefab = Resources.Load<GameObject>("Prefabs/FindTreasurePopup");
            if (popupPrefab == null)
            {
                Debug.LogError("[FindTreasurePopup] 无法加载弹窗预制体，请确保在 Resources/Prefabs/ 下存在 FindTreasurePopup.prefab");
                return;
            }
        }
        
        // 实例化弹窗
        GameObject popupObj = Instantiate(popupPrefab, canvas.transform);
        FindTreasurePopup popup = popupObj.GetComponent<FindTreasurePopup>();
        
        if (popup != null)
        {
            popup.SetupAndShow(treasure);
            string treasureName = treasure.Template?.treasureName ?? "未知宝物";
            Debug.Log($"[FindTreasurePopup] ✅ 显示宝物发现弹窗: {treasureName}");
        }
        else
        {
            Debug.LogError("[FindTreasurePopup] 预制体上没有FindTreasurePopup组件");
            Destroy(popupObj);
        }
    }
    
    /// <summary>
    /// 关闭弹窗
    /// </summary>
    public void ClosePopup()
    {
        Debug.Log("[FindTreasurePopup] 关闭弹窗");
        
        // 播放关闭动画（如果需要）
        PlayCloseAnimation();
        
        // 直接销毁弹窗
        Destroy(gameObject);
    }
    
    /// <summary>
    /// 播放关闭动画（预留方法，未来可添加动画效果）
    /// </summary>
    private void PlayCloseAnimation()
    {
        // TODO: 在这里添加关闭动画效果（如需要）
        // 例如：淡出、缩小等效果
    }
    
    // ===== 工具方法 =====
    
    /// <summary>
    /// 通过名称查找组件（递归搜索所有子物体）
    /// </summary>
    T FindComponentByName<T>(string objectName) where T : Component
    {
        Transform foundTransform = FindTransformByName(transform, objectName);
        if (foundTransform != null)
        {
            T component = foundTransform.GetComponent<T>();
            if (component != null)
            {
                Debug.Log($"[FindTreasurePopup] 找到组件: {objectName} ({typeof(T).Name})");
                return component;
            }
        }
        
        Debug.LogWarning($"[FindTreasurePopup] 未找到组件: {objectName} ({typeof(T).Name})");
        return null;
    }
    
    /// <summary>
    /// 递归查找Transform（按名称）
    /// </summary>
    Transform FindTransformByName(Transform parent, string name)
    {
        // 直接查找子物体
        Transform direct = parent.Find(name);
        if (direct != null)
            return direct;
        
        // 递归查找
        foreach (Transform child in parent)
        {
            Transform result = FindTransformByName(child, name);
            if (result != null)
                return result;
        }
        
        return null;
    }
    
    /// <summary>
    /// 通过名称查找GameObject（递归搜索所有子物体）
    /// </summary>
    GameObject FindGameObjectByName(string objectName)
    {
        Transform foundTransform = FindTransformByName(GetComponent<RectTransform>(), objectName);
        if (foundTransform != null)
        {
            Debug.Log($"[FindTreasurePopup] 找到GameObject: {objectName}");
            return foundTransform.gameObject;
        }
        
        Debug.LogWarning($"[FindTreasurePopup] 未找到GameObject: {objectName}");
        return null;
    }
}
