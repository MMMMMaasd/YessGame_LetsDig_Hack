using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MainMenuShowcaseManager : MonoBehaviour
{
    [Header("宝物界面面板")]
    public GameObject treasurePanel; // 整个宝物界面面板（包含background、TreasureShowcase、Top等）
    
    [Header("动画设置")]
    public float slideUpDuration = 0.6f; // 上滑动画持续时间
    public float slideUpOffset = -800f; // 上滑起始偏移量
    
    [Header("展示柜容器")]
    public Transform showcaseContent; // ScrollView中的Content，垂直布局容器
    public GameObject topTreasurePanelPrefab; // 特殊展示格预制体
    public GameObject normalTreasurePanelPrefab; // 普通展示格预制体
    public GameObject treasureShowPrefab; // 宝物展示实例预制体
    public Sprite addIcon; // 加号Sprite

    [Header("宝物选择面板")] 
    public DetailPanel_Treasure DetailPanelTreasure;  // 点击宝物弹出详情面板
    public GameObject selectPanel; // 宝物选择弹窗Panel
    public Transform selectListParent; // 弹窗内宝物列表父物体（Content，需挂GridLayoutGroup）
    public GameObject selectItemPrefab; // 弹窗内宝物Item预制体
    public Button cancelButton; // 取消按钮
    public Button clearButton; // 清空按钮
    public UniversalSelectPanel universalSelectPanel; // Inspector拖引用
    
    [Header("宝物仓库按钮")]
    public Button treasureWarehouseButton; // 宝物仓库按钮
    
    [Header("导航按钮")]
    public Button backButton; // 返回按钮
    
    [Header("物品详情面板")]
    public GameObject itemDetailPanel; // 物品详情面板
    
    [Header("宝物详情面板")]
    public DetailPanel_Treasure treasureDetailPanel; // 宝物详情面板
    
    [Header("解锁相关")]
    public GameObject unlockButtonPrefab; // 解锁按钮预制体
    public TMP_Text unlockCostText; // 解锁费用文本
    
    // 私有变量
    private int selectingPanelIndex = -1; // 当前选择的面板索引
    private int selectingSlotIndex = -1; // 当前选择的槽位索引
    // 移除selectingFromSpecialPanel变量，直接通过selectingPanelIndex == 0判断
    
    // 展示格面板引用列表
    private List<GameObject> showcasePanels = new List<GameObject>();
    private List<List<GameObject>> treasureSlots = new List<List<GameObject>>(); // 每个面板的3个槽位

    void OnEnable()
    {
        // 当界面激活时，刷新展台状态（确保显示最新状态）
        if (DigManager.Instance?.Player != null && DigManager.Instance.Player.Showcases != null)
        {
            Debug.Log("[MainMenuShowcaseManager] 界面激活，刷新展台状态");
            try
            {
                RefreshShowcases();
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[MainMenuShowcaseManager] OnEnable刷新失败: {e.Message}");
            }
        }
        else
        {
            Debug.LogWarning("[MainMenuShowcaseManager] OnEnable时Player或Showcases未就绪，跳过刷新");
        }
    }
    
    void Start()
    {
        // 检查必需组件
        if (showcaseContent == null)
        {
            Debug.LogError("showcaseContent未设置！");
            return;
        }
        if (topTreasurePanelPrefab == null)
        {
            Debug.LogError("topTreasurePanelPrefab未设置！");
            return;
        }
        if (normalTreasurePanelPrefab == null)
        {
            Debug.LogError("normalTreasurePanelPrefab未设置！");
            return;
        }
        if (treasureShowPrefab == null)
        {
            Debug.LogError("treasureShowPrefab未设置！");
            return;
        }
        if (addIcon == null)
        {
            Debug.LogError("addIcon未设置！");
            return;
        }
        if (universalSelectPanel == null)
        {
            Debug.LogError("universalSelectPanel未设置！");
            return;
        }
        
        // 设置宝物仓库按钮事件
        if (treasureWarehouseButton != null)
        {
            treasureWarehouseButton.onClick.AddListener(OnTreasureWarehouseClick);
        }
        
        // 🔧 新增：设置返回按钮事件
        if (backButton != null)
        {
            backButton.onClick.AddListener(OnBackButtonClick);
        }
        
        // 设置按钮事件
        if (cancelButton != null)
            cancelButton.onClick.AddListener(CloseSelectPanel);
        if (clearButton != null)
            clearButton.onClick.AddListener(OnClearShowcase);
            
        // 确保selectpanel在开始时是关闭的
        if (selectPanel != null)
        {
            selectPanel.SetActive(false);
        }
        
        // 订阅玩家数据变化事件，实时更新展台显示
        DigManager.OnPlayerDataChanged += OnPlayerDataChanged;
        
        // 等待DigManager完全初始化后再刷新
        StartCoroutine(InitializeAfterDigManager());
    }
    
    /// <summary>
    /// 等待DigManager完全初始化后再执行初始化
    /// </summary>
    private System.Collections.IEnumerator InitializeAfterDigManager()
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
        
        // 等待Player的关键数据初始化完成
        int maxWaitFrames = 300; // 最多等待5秒（60fps * 5）
        int waitFrames = 0;
        while (DigManager.Instance.Player.Showcases == null && waitFrames < maxWaitFrames)
        {
            yield return null;
            waitFrames++;
        }
        
        if (DigManager.Instance.Player.Showcases == null)
        {
            Debug.LogError("[MainMenuShowcaseManager] Player.Showcases初始化失败，跳过宝物界面初始化");
            yield break;
        }
        
        // 等待一帧确保数据完全加载
        yield return null;
        
        Debug.Log("[MainMenuShowcaseManager] DigManager和Player已完全初始化，开始刷新宝物展示界面");
        
        try
        {
            RefreshShowcases();
            
            // 播放宝物展示界面从下往上移动的动画
            PlayShowcaseAnimation();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[MainMenuShowcaseManager] 初始化失败: {e.Message}");
        }
    }
    
    /// <summary>
    /// 玩家数据变化时的事件处理
    /// </summary>
    private void OnPlayerDataChanged()
    {
        // 当玩家数据变化时（如宝物升级），刷新展台显示
        if (DigManager.Instance?.Player?.Showcases != null)
        {
            try
            {
                RefreshShowcases();
                Debug.Log("[MainMenuShowcaseManager] 玩家数据变化，已刷新展台显示");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[MainMenuShowcaseManager] 数据变化刷新失败: {e.Message}");
            }
        }
        else
        {
            Debug.LogWarning("[MainMenuShowcaseManager] 玩家数据变化但Showcases未就绪，跳过刷新");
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
    
    /// <summary>
    /// 播放宝物展示界面从下往上移动的动画
    /// </summary>
    private void PlayShowcaseAnimation()
    {
        // 如果treasurePanel字段已设置，使用它；否则使用当前gameObject
        GameObject targetPanel = treasurePanel != null ? treasurePanel : gameObject;
        
        // 确保界面是激活状态
        targetPanel.SetActive(true);
        
        // 使用从下往上移动动画（像卷轴一样拉展）
        UIAnimationManager.SlideUp(targetPanel, slideUpDuration, slideUpOffset, () => {
            Debug.Log("[MainMenuShowcaseManager] 宝物展示界面显示动画完成");
        });
    }

    public void RefreshShowcases()
    {
        Debug.Log("[MainMenuShowcaseManager] 开始刷新宝物展示界面");
        
        // 安全检查：确保所有必需的数据都已就绪
        if (DigManager.Instance == null)
        {
            Debug.LogError("[MainMenuShowcaseManager] DigManager.Instance 为空，无法刷新");
            return;
        }
        
        if (DigManager.Instance.Player == null)
        {
            Debug.LogError("[MainMenuShowcaseManager] DigManager.Instance.Player 为空，无法刷新");
            return;
        }
        
        if (DigManager.Instance.Player.Showcases == null)
        {
            Debug.LogError("[MainMenuShowcaseManager] Player.Showcases 为空，无法刷新");
            return;
        }
        
        if (DigManager.Instance.Player.ShowcaseStatus == null)
        {
            Debug.LogError("[MainMenuShowcaseManager] Player.ShowcaseStatus 为空，无法刷新");
            return;
        }
        
        try
        {
            // 首先同步展台宝物状态
            SyncShowcaseTreasuresWithInventory();
            
            ClearAllShowcasePanels();
            CreateShowcasePanels();
            SetupTreasureSlots();
            UpdateTreasureDisplays();
            
            Debug.Log("[MainMenuShowcaseManager] 宝物展示界面刷新完成");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[MainMenuShowcaseManager] RefreshShowcases执行失败: {e.Message}\n{e.StackTrace}");
        }
    }
    
    /// <summary>
    /// 同步展台宝物状态与库存宝物状态
    /// </summary>
    private void SyncShowcaseTreasuresWithInventory()
    {
        if (DigManager.Instance?.Player == null) return;
        
        if (DigManager.Instance.Player.Showcases == null || DigManager.Instance.Player.Inventory == null)
        {
            Debug.LogWarning("[MainMenuShowcaseManager] Showcases或Inventory为空，跳过同步");
            return;
        }
        
        Debug.Log("[MainMenuShowcaseManager] 开始同步展台宝物状态");
        
        for (int i = 0; i < DigManager.Instance.Player.Showcases.Count; i++)
        {
            var showcaseTreasure = DigManager.Instance.Player.Showcases[i];
            if (showcaseTreasure?.Template == null) continue;
            
            // 在库存中查找同名宝物
            var inventoryTreasure = DigManager.Instance.Player.Inventory.Find(t => 
                t?.Template != null && t.Template.treasureName == showcaseTreasure.Template.treasureName);
            
            if (inventoryTreasure != null)
            {
                // 检查是否需要同步状态
                if (showcaseTreasure.Level != inventoryTreasure.Level || 
                    showcaseTreasure.Exp != inventoryTreasure.Exp)
                {
                    Debug.Log($"[MainMenuShowcaseManager] 同步宝物状态: {showcaseTreasure.Template.treasureName} " +
                             $"展台Lv.{showcaseTreasure.Level}({showcaseTreasure.Exp}EXP) -> " +
                             $"库存Lv.{inventoryTreasure.Level}({inventoryTreasure.Exp}EXP)");
                    
                    // 同步等级和经验
                    showcaseTreasure.Level = inventoryTreasure.Level;
                    showcaseTreasure.Exp = inventoryTreasure.Exp;
                    
                    // 同步模板等级
                    if (showcaseTreasure.Template != null)
                    {
                        showcaseTreasure.Template.Level = inventoryTreasure.Level;
                    }
                }
            }
        }
        
        Debug.Log("[MainMenuShowcaseManager] 展台宝物状态同步完成");
    }
    
    private void ClearAllShowcasePanels()
    {
        // 清空所有展示格面板
        for (int i = showcaseContent.childCount - 1; i >= 0; i--)
        {
            var child = showcaseContent.GetChild(i);
            Destroy(child.gameObject);
        }
        showcasePanels.Clear();
        treasureSlots.Clear();
    }
    
    private void CreateShowcasePanels()
    {
        var playerData = DigManager.Instance.Player;
        
        // 创建特殊展示格（总是第一个）
        GameObject topPanel = Instantiate(topTreasurePanelPrefab, showcaseContent);
        showcasePanels.Add(topPanel);
        
        // 创建已解锁的普通展示格
        for (int i = 1; i < playerData.UnlockedShowcasePanels; i++)
        {
            GameObject normalPanel = Instantiate(normalTreasurePanelPrefab, showcaseContent);
            showcasePanels.Add(normalPanel);
        }
        
        // 创建一个锁定的展示格（用于解锁）
        GameObject lockedPanel = CreateLockedPanel();
        if (lockedPanel != null)
        {
            showcasePanels.Add(lockedPanel);
        }
    }
    
    private GameObject CreateLockedPanel()
    {
        GameObject lockedPanel = Instantiate(normalTreasurePanelPrefab, showcaseContent);
        
        // 禁用展示格的宝物位置并添加解锁按钮
        DisableTreasurePositions(lockedPanel);
        AddUnlockButton(lockedPanel);
        
        return lockedPanel;
    }
    
    private void DisableTreasurePositions(GameObject panel)
    {
        // 查找并禁用三个宝物位置
        Transform leftPos = panel.transform.Find("Treasure_Position_Left");
        Transform midPos = panel.transform.Find("Treasure_Position_Mid");
        Transform rightPos = panel.transform.Find("Treasure_Position_Right");
        
        if (leftPos != null) leftPos.gameObject.SetActive(false);
        if (midPos != null) midPos.gameObject.SetActive(false);
        if (rightPos != null) rightPos.gameObject.SetActive(false);
    }
    
    private void AddUnlockButton(GameObject panel)
    {
        if (unlockButtonPrefab != null)
        {
            GameObject unlockBtn = Instantiate(unlockButtonPrefab, panel.transform);
            Button button = unlockBtn.GetComponent<Button>();
            if (button != null)
            {
                button.onClick.AddListener(() => OnUnlockPanelClick());
            }
            
            // 设置解锁费用显示
            TMP_Text costText = unlockBtn.GetComponentInChildren<TMP_Text>();
            if (costText != null)
            {
                costText.text = $"解锁: {DigManager.Instance.Player.ShowcasePanelUnlockCost} 金币";
            }
        }
    }

    private void SetupTreasureSlots()
    {
        var playerData = DigManager.Instance.Player;
        
        // 为每个已解锁的面板设置宝物槽位
        for (int panelIndex = 0; panelIndex < playerData.UnlockedShowcasePanels; panelIndex++)
        {
            if (panelIndex >= showcasePanels.Count) break;
            
            GameObject panel = showcasePanels[panelIndex];
            List<GameObject> slots = new List<GameObject>();
            
            if (panelIndex == 0) // 特殊面板（Top Treasure Panel）
            {
                // 直接使用已经存在的宝物展示实例，不需要创建新的
                Transform leftSlot = panel.transform.Find("Treasure_Show_Top_left");
                Transform midSlot = panel.transform.Find("Treasure_Show_Top_mid");
                Transform rightSlot = panel.transform.Find("Treasure_Show_Top_right");
                
                if (leftSlot != null)
                {
                    SetupTopPanelSlot(leftSlot.gameObject, panelIndex, 0); // 左槽位
                    slots.Add(leftSlot.gameObject);
                }
                
                if (midSlot != null)
                {
                    SetupTopPanelSlot(midSlot.gameObject, panelIndex, 1); // 中槽位
                    slots.Add(midSlot.gameObject);
                }
                
                if (rightSlot != null)
                {
                    SetupTopPanelSlot(rightSlot.gameObject, panelIndex, 2); // 右槽位
                    slots.Add(rightSlot.gameObject);
                }
            }
            else // 普通面板
            {
                // 获取三个宝物位置
                Transform leftPos = panel.transform.Find("Treasure_Position_Left");
                Transform midPos = panel.transform.Find("Treasure_Position_Mid");
                Transform rightPos = panel.transform.Find("Treasure_Position_Right");
                
                // 为每个位置创建宝物展示槽位
                if (leftPos != null)
                {
                    GameObject slot = CreateTreasureSlot(leftPos, panelIndex, 0);
                    slots.Add(slot);
                }
                
                if (midPos != null)
                {
                    GameObject slot = CreateTreasureSlot(midPos, panelIndex, 1);
                    slots.Add(slot);
                }
                
                if (rightPos != null)
                {
                    GameObject slot = CreateTreasureSlot(rightPos, panelIndex, 2);
                    slots.Add(slot);
                }
            }
            
            treasureSlots.Add(slots);
        }
    }
    
    private void SetupTopPanelSlot(GameObject treasureSlot, int panelIndex, int slotIndex)
    {
        // 为特殊面板的已存在槽位设置按钮事件
        Button button = treasureSlot.GetComponentInChildren<Button>();
        if (button != null)
        {
            // 清除之前的监听器避免重复
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => OnTreasureSlotClick(panelIndex, slotIndex));
        }
        else
        {
            Debug.LogWarning($"在特殊面板槽位 {treasureSlot.name} 中未找到Button组件！");
        }
    }
    
    private GameObject CreateTreasureSlot(Transform position, int panelIndex, int slotIndex)
    {
        GameObject treasureSlot = Instantiate(treasureShowPrefab, position);
        
        // 设置按钮点击事件
        Button button = treasureSlot.GetComponentInChildren<Button>();
        if (button != null)
        {
            button.onClick.AddListener(() => OnTreasureSlotClick(panelIndex, slotIndex));
        }

        return treasureSlot;
    }
    
    private void UpdateTreasureDisplays()
    {
        var playerData = DigManager.Instance.Player;
        Debug.Log($"[MainMenuShowcaseManager] 开始更新宝物显示 - 面板数量: {treasureSlots.Count}");
        
        // 更新所有宝物展示
        for (int panelIndex = 0; panelIndex < treasureSlots.Count; panelIndex++)
        {
            Debug.Log($"[MainMenuShowcaseManager] 更新面板 {panelIndex} - 槽位数量: {treasureSlots[panelIndex].Count}");
            for (int slotIndex = 0; slotIndex < treasureSlots[panelIndex].Count; slotIndex++)
            {
                UpdateSingleTreasureDisplay(panelIndex, slotIndex);
            }
        }
        Debug.Log("[MainMenuShowcaseManager] 宝物显示更新完成");
    }
    
    private void UpdateSingleTreasureDisplay(int panelIndex, int slotIndex)
    {
        if (panelIndex >= treasureSlots.Count || slotIndex >= treasureSlots[panelIndex].Count)
            return;
            
        GameObject treasureSlot = treasureSlots[panelIndex][slotIndex];
        
        // 🔧🔧🔧 关键修复：Canvas UI应该使用Image组件，不是SpriteRenderer！
        Transform treasureSpriteTransform = treasureSlot.transform.Find("Treasure_Sprite");
        if (treasureSpriteTransform == null)
        {
            Debug.LogError($"在面板{panelIndex}槽位{slotIndex}中未找到Treasure_Sprite！槽位名称：{treasureSlot.name}");
            return;
        }
        
        // 🔧 获取所有Image组件（可能有多个）
        UnityEngine.UI.Image[] allImages = treasureSpriteTransform.GetComponents<UnityEngine.UI.Image>();
        UnityEngine.UI.Image treasureImage = allImages.Length > 0 ? allImages[0] : null;
        
        if (allImages.Length > 1)
        {
            Debug.LogWarning($"⚠️ Treasure_Sprite有{allImages.Length}个Image组件！只使用第一个，请手动删除多余的Image组件。");
            Debug.LogWarning($"   路径：{GetFullPath(treasureSpriteTransform)}");
        }
        
        // 检查是否有错误的SpriteRenderer
        SpriteRenderer treasureSprite = treasureSpriteTransform.GetComponent<SpriteRenderer>();
        if (treasureSprite != null)
        {
            Debug.LogError($"❌❌❌ 严重错误：在Canvas UI中检测到SpriteRenderer！");
            Debug.LogError($"   必须手动删除SpriteRenderer组件，只保留Image组件！");
            Debug.LogError($"   路径：{GetFullPath(treasureSpriteTransform)}");
        }
        
        if (treasureImage == null)
        {
            Debug.LogError($"❌ 在面板{panelIndex}槽位{slotIndex}中未找到Image组件！");
            Debug.LogError($"   请确保Treasure_Sprite GameObject上有Image组件！");
            return;
        }
        
        // 查找粒子特效组件
        ParticleSystem particleEffect = treasureSlot.GetComponentInChildren<ParticleSystem>();
        Debug.Log($"[MainMenuShowcaseManager] 面板{panelIndex}槽位{slotIndex} - 找到粒子特效: {(particleEffect != null ? "是" : "否")}");
        
        // 计算在玩家数据中的实际索引
        // 特殊面板（索引0）对应ShowcaseStatus的0-2
        // 普通面板（索引1）对应ShowcaseStatus的3-5
        int actualIndex = panelIndex * 3 + slotIndex;
        var playerData = DigManager.Instance.Player;
        
        Debug.Log($"[MainMenuShowcaseManager] 面板{panelIndex}槽位{slotIndex} - 实际索引: {actualIndex}");
        Debug.Log($"[MainMenuShowcaseManager] ShowcaseStatus数量: {playerData.ShowcaseStatus.Count}, Showcases数量: {playerData.Showcases.Count}");
        Debug.Log($"[MainMenuShowcaseManager] 面板类型: {(panelIndex == 0 ? "特殊面板" : "普通面板")}");
        
        // 检查是否有宝物
        bool hasTreasure = actualIndex < playerData.ShowcaseStatus.Count && 
                          playerData.ShowcaseStatus[actualIndex] == 1;
        TreasureInstance treasure = actualIndex < playerData.Showcases.Count ? 
                                   playerData.Showcases[actualIndex] : null;
        
        Debug.Log($"[MainMenuShowcaseManager] 面板{panelIndex}槽位{slotIndex} - 实际索引: {actualIndex}, 有宝物: {hasTreasure}, 宝物对象: {(treasure != null ? "存在" : "为空")}");
        
        // 显示所有ShowcaseStatus状态
        Debug.Log($"[MainMenuShowcaseManager] ShowcaseStatus状态: {string.Join(", ", playerData.ShowcaseStatus)}");
        
        if (hasTreasure && treasure != null && treasure.Template != null)
        {
            Debug.Log($"[MainMenuShowcaseManager] ========== 准备加载宝物（Image组件）==========");
            Debug.Log($"[MainMenuShowcaseManager] 面板{panelIndex}槽位{slotIndex}");
            Debug.Log($"[MainMenuShowcaseManager] 宝物: {treasure.Template.treasureName}");
            Debug.Log($"[MainMenuShowcaseManager] treasureImage GameObject: {treasureImage.gameObject.name}");
            Debug.Log($"[MainMenuShowcaseManager] treasureImage 完整路径: {GetFullPath(treasureImage.transform)}");
            
            // ✅ 使用TreasureIconLoader加载宝物（UI Image专用，支持动态动画）
            TreasureIconLoader iconLoader = treasureImage.GetComponent<TreasureIconLoader>();
            Debug.Log($"[MainMenuShowcaseManager] 现有TreasureIconLoader组件: {(iconLoader != null ? "存在" : "null")}");
            
            if (iconLoader == null)
            {
                // 自动添加组件
                Debug.Log($"[MainMenuShowcaseManager] 准备添加TreasureIconLoader组件到: {treasureImage.gameObject.name}");
                iconLoader = treasureImage.gameObject.AddComponent<TreasureIconLoader>();
                Debug.Log($"[MainMenuShowcaseManager] ✅ 已添加TreasureIconLoader组件");
            }
            
            // 🔧 确保有Animator组件（动态宝物需要）
            Animator animator = treasureImage.GetComponent<Animator>();
            if (animator == null)
            {
                animator = treasureImage.gameObject.AddComponent<Animator>();
                Debug.Log($"[MainMenuShowcaseManager] ✅ 自动添加Animator组件");
            }
            else
            {
                Debug.Log($"[MainMenuShowcaseManager] ✅ Animator组件已存在");
            }
            
            // 🔧 再次确认Animator是否成功添加
            Animator checkAnimator = treasureImage.GetComponent<Animator>();
            if (checkAnimator == null)
            {
                Debug.LogError($"[MainMenuShowcaseManager] ❌ Animator添加失败！GameObject: {treasureImage.gameObject.name}");
                Debug.LogError($"[MainMenuShowcaseManager]    路径: {GetFullPath(treasureImage.transform)}");
                Debug.LogError($"[MainMenuShowcaseManager]    GameObject活跃: {treasureImage.gameObject.activeInHierarchy}");
                Debug.LogError($"[MainMenuShowcaseManager]    GameObject层级: {treasureImage.gameObject.layer}");
            }
            else
            {
                Debug.Log($"[MainMenuShowcaseManager] ✅✅ 确认Animator组件存在: {checkAnimator.GetInstanceID()}");
            }
            
            // 🔧 确保Image完全不透明，正确显示
            treasureImage.color = new Color(1, 1, 1, 1); // 完全不透明白色
            
            // 加载宝物图标
            Debug.Log($"[MainMenuShowcaseManager] 🚀 调用 iconLoader.LoadTreasureIcon(treasure)");
            iconLoader.LoadTreasureIcon(treasure);
            Debug.Log($"[MainMenuShowcaseManager] ✅ LoadTreasureIcon 调用完成");
            
            treasureImage.gameObject.SetActive(true);
            Debug.Log($"[MainMenuShowcaseManager] ========== 宝物加载流程结束 ==========");
            
            // 🔧 使用当前实际稀有度（考虑升阶）
            TreasureRarity currentRarity = treasure.GetCurrentRarity();
            Debug.Log($"[MainMenuShowcaseManager] 面板{panelIndex}槽位{slotIndex} - 宝物: {treasure.Template.treasureName}, 稀有度: {currentRarity}");
            
            // 🔧🔧🔧 播放粒子特效并根据稀有度设置颜色
            if (particleEffect != null)
            {
                Debug.Log($"[MainMenuShowcaseManager] 面板{panelIndex}槽位{slotIndex} - 粒子特效状态: 播放中={particleEffect.isPlaying}, 激活={particleEffect.gameObject.activeInHierarchy}");
                
                // 🔧 确保光效GameObject是激活的
                particleEffect.gameObject.SetActive(true);
                
                // 🔧🔧🔧 确保光效在宝物后面：使用ParticleSystemRenderer的Sorting Order
                ParticleSystemRenderer particleRenderer = particleEffect.GetComponent<ParticleSystemRenderer>();
                if (particleRenderer != null)
                {
                    // 设置光效的Sorting Order为负数，确保在宝物Image（默认0）后面
                    particleRenderer.sortingOrder = -10;
                    Debug.Log($"[MainMenuShowcaseManager] 🔧 设置光效Sorting Order: -10（显示在宝物背景）");
                }
                else
                {
                    // 备用方案：调整Hierarchy顺序
                    int treasureSpriteIndex = treasureSpriteTransform.GetSiblingIndex();
                    int particleIndex = particleEffect.transform.GetSiblingIndex();
                    
                    if (particleIndex > treasureSpriteIndex)
                    {
                        particleEffect.transform.SetSiblingIndex(treasureSpriteIndex);
                        Debug.Log($"[MainMenuShowcaseManager] 🔧 备用方案：调整光效Hierarchy顺序");
                    }
                }
                
                if (!particleEffect.isPlaying)
                {
                    particleEffect.Play();
                    Debug.Log($"[MainMenuShowcaseManager] 面板{panelIndex}槽位{slotIndex} - 开始播放粒子特效");
                }
                
                // 根据宝物当前稀有度设置光效颜色
                SetTreasureGlowColor(particleEffect, currentRarity);
            }
            else
            {
                Debug.LogWarning($"[MainMenuShowcaseManager] 面板{panelIndex}槽位{slotIndex} - 粒子特效组件为空！");
            }
        }
        else
        {
            // 🔧 无宝物时：显示加号图标
            if (addIcon != null)
            {
                treasureImage.sprite = addIcon;
                treasureImage.color = new Color(1, 1, 1, 1); // 完全不透明
                treasureImage.gameObject.SetActive(true);
                
                // 🆕 设置加号图标的显示尺寸（使用RectTransform）
                RectTransform imageRect = treasureImage.GetComponent<RectTransform>();
                if (imageRect != null)
                {
                    // 设置合适的大小（200x200像素，清晰可见）
                    imageRect.sizeDelta = new Vector2(200f, 200f);
                    Debug.Log($"[MainMenuShowcaseManager] 面板{panelIndex}槽位{slotIndex} - 设置加号图标大小: 200x200");
                }
                
                Debug.Log($"[MainMenuShowcaseManager] 面板{panelIndex}槽位{slotIndex} - 显示加号图标（无宝物）");
            }
            else
            {
                // 如果没有加号图标，隐藏Image
                treasureImage.sprite = null;
                treasureImage.color = new Color(1, 1, 1, 0); // 完全透明
                treasureImage.gameObject.SetActive(false);
                Debug.LogWarning($"[MainMenuShowcaseManager] 面板{panelIndex}槽位{slotIndex} - addIcon为空，隐藏Image");
            }
            
            // 停止并隐藏粒子特效
            if (particleEffect != null)
            {
                if (particleEffect.isPlaying)
                {
                    particleEffect.Stop();
                    Debug.Log($"[MainMenuShowcaseManager] 面板{panelIndex}槽位{slotIndex} - 停止粒子特效");
                }
                particleEffect.gameObject.SetActive(false); // 隐藏光效
            }
        }
    }
    
    public void OnTreasureSlotClick(int panelIndex, int slotIndex)
    {
        selectingPanelIndex = panelIndex;
        selectingSlotIndex = slotIndex;
        
        // 计算在玩家数据中的实际索引
        int actualIndex = panelIndex * 3 + slotIndex;
        var playerData = DigManager.Instance.Player;
        
        // 检查是否有宝物
        bool hasTreasure = actualIndex < playerData.ShowcaseStatus.Count && 
                          playerData.ShowcaseStatus[actualIndex] == 1;
        TreasureInstance treasure = actualIndex < playerData.Showcases.Count ? 
                                   playerData.Showcases[actualIndex] : null;
        
        if (hasTreasure && treasure != null && treasure.Template != null)
        {
            // 有宝物时显示详情面板
            ShowTreasureDetailPanel(treasure);
        }
        else
        {
            // 没有宝物时直接显示选择面板
            ShowSelectPanel();
        }
    }
    
    public void OnTreasureWarehouseClick()
    {
        // 打开宝物仓库（不指定展台）
        selectingPanelIndex = -1; // 表示来自仓库，不是展台
        selectingSlotIndex = -1;
        ShowSelectPanel();
    }
    
    public void ShowTreasureDetailPanel(TreasureInstance treasure)
    {
        if (treasureDetailPanel != null && treasure != null)
        {
            // 🔧 计算展台索引（用于后续刷新最新数据）
            int actualIndex = selectingPanelIndex * 3 + selectingSlotIndex;
            
            // 设置详情面板内容（传入展台索引）
            treasureDetailPanel.SetTreasureData(treasure, actualIndex);
            
            // 设置按钮事件
            treasureDetailPanel.SetupButtons(
                onClose: () => CloseTreasureDetailPanel(),
                onReplace: () => OnDetailPanelReplace(),
                onClear: () => OnDetailPanelClear()
            );
            
            // 显示详情面板
            treasureDetailPanel.ShowPanel();
            
            Debug.Log($"[MainMenuShowcaseManager] 已显示宝物详情面板: {treasure.Template.treasureName}, 展台索引: {actualIndex}");
        }
        else
        {
            Debug.LogError("treasureDetailPanel未设置或treasure为空！");
        }
    }
    
    public void CloseTreasureDetailPanel()
    {
        if (treasureDetailPanel != null)
        {
            treasureDetailPanel.HidePanel();
        }
    }
    
    public void OnDetailPanelReplace()
    {
        // 关闭详情面板
        CloseTreasureDetailPanel();
        // 显示替换选择面板
        ShowSelectPanel();
    }
    
    public void OnDetailPanelClear()
    {
        // 清空当前选择的展示位
        if (selectingPanelIndex >= 0 && selectingSlotIndex >= 0)
        {
            int actualIndex = selectingPanelIndex * 3 + selectingSlotIndex;
            if (actualIndex < DigManager.Instance.Player.Showcases.Count)
            {
                // 使用新的展台维护方法
                DigManager.Instance.Player.RemoveTreasureFromShowcase(actualIndex);
                
                // 清除位置信息
                RemoveTreasurePosition(actualIndex);
                
                DigManager.Instance.SavePlayerData();
                RefreshShowcases();
            }
        }
        
        // 关闭详情面板
        CloseTreasureDetailPanel();
    }

    public void ShowSelectPanel()
    {
        Debug.Log("[MainMenuShowcaseManager] ShowSelectPanel() 被调用");
        
        if (universalSelectPanel != null)
        {
            // 显示所有宝物，不管是否已装备
            var allTreasures = new List<TreasureInstance>();
            foreach (var treasure in DigManager.Instance.Player.Inventory)
            {
                if (treasure != null && treasure.Template != null)
                {
                    allTreasures.Add(treasure);
                }
            }
            
            // 按稀有度从高到低排序（使用当前稀有度，考虑升阶）
            allTreasures.Sort((a, b) => {
                int rarityCompare = b.GetCurrentRarity().CompareTo(a.GetCurrentRarity());
                if (rarityCompare != 0) return rarityCompare;
                // 稀有度相同时按等级从高到低排序
                return b.Level.CompareTo(a.Level);
            });
            
            Debug.Log($"[MainMenuShowcaseManager] 找到 {allTreasures.Count} 个宝物，已按稀有度排序");
            
            universalSelectPanel.Show(
                allTreasures,
                t => t.Template.FullSprite,
                t => $"{t.Template.treasureName}({t.Level})", // 显示宝物名称和等级
                null,
                idx => {
                    // 点击物品时打开详情面板而不是直接选择
                    Debug.Log($"点击物品 {allTreasures[idx].Template.treasureName}，打开详情面板");
                    if (itemDetailPanel != null)
                    {
                        var detailPanelComponent = itemDetailPanel.GetComponent<ItemDetailPanel>();
                        if (detailPanelComponent != null)
                        {
                            bool isFromShowcase = selectingPanelIndex >= 0;
                            int showcaseIndex = isFromShowcase ? (selectingPanelIndex * 3 + selectingSlotIndex) : -1;
                            detailPanelComponent.ShowItemDetail(allTreasures[idx], ItemType.Treasure, isFromShowcase, showcaseIndex);
                            
                            //添加：将打开itemDetailPanel的父级Panel传入，方便选择完成后关闭
                            detailPanelComponent.parentPanel = universalSelectPanel.gameObject;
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
                false, // 只有来自展台时才显示清空按钮 --最新：已修改为：不显示清除按钮
                () => {
                    // 清空当前选择的展示位
                    if (selectingPanelIndex >= 0 && selectingSlotIndex >= 0)
                    {
                        int actualIndex = selectingPanelIndex * 3 + selectingSlotIndex;
                        if (actualIndex < DigManager.Instance.Player.Showcases.Count)
                        {
                            // 使用新的展台维护方法
                            DigManager.Instance.Player.RemoveTreasureFromShowcase(actualIndex);
                            DigManager.Instance.SavePlayerData();
                            RefreshShowcases();
                        }
                    }
                },
                t => {
                    // 判断宝物是否已装备到展台
                    // 使用宝物的唯一标识符进行比较，更可靠
                    if (t?.Template == null) return false;
                    
                    Debug.Log($"[MainMenuShowcaseManager] 检查宝物是否已装备: {t.Template.treasureName} Lv.{t.Level}");
                    
                    foreach (var showcase in DigManager.Instance.Player.Showcases)
                    {
                        if (showcase?.Template != null)
                        {
                            // 使用宝物模板ID进行比较，这样更可靠
                            // 同时检查是否是同一个宝物实例（通过名称识别）
                            bool isSameTreasure = showcase.Template.treasureName == t.Template.treasureName;
                            
                            Debug.Log($"[MainMenuShowcaseManager] 比较宝物: {t.Template.treasureName} vs {showcase.Template.treasureName}, 匹配: {isSameTreasure}");
                            
                            if (isSameTreasure)
                            {
                                Debug.Log($"[MainMenuShowcaseManager] 找到匹配的宝物，已装备到展台");
                                return true;
                            }
                        }
                    }
                    Debug.Log($"[MainMenuShowcaseManager] 未找到匹配，宝物未装备");
                    return false;
                },
                true, // 显示EquippedIndicator
                null, // onItemClick
                false, // 不播放显示动画
                false, // 不播放关闭动画
                t => t.GetCurrentRarity() // 获取宝物当前稀有度（考虑升阶），用于设置背景颜色
            );
            
        }
    }

    public void RefreshSelectPanel()
    {
        // 如果selectpanel当前是打开的，则刷新它
        if (selectPanel != null && selectPanel.activeInHierarchy)
        {
            ShowSelectPanel();
        }
    }

    public void OnSelectTreasure(TreasureInstance treasure)
    {
        if (selectingPanelIndex >= 0 && selectingSlotIndex >= 0)
        {
            int actualIndex = selectingPanelIndex * 3 + selectingSlotIndex;
            if (actualIndex < DigManager.Instance.Player.Showcases.Count)
            {
                if (treasure != null && treasure.Template != null)
                {
                    // 使用新的展台维护方法
                    DigManager.Instance.Player.PlaceTreasureOnShowcase(treasure, actualIndex);
                }
                else
                {
                    // 空宝物，移除
                    DigManager.Instance.Player.RemoveTreasureFromShowcase(actualIndex);
                }
                
                // 更新位置信息
                UpdateTreasurePosition(treasure, selectingPanelIndex, selectingSlotIndex);
                
                DigManager.Instance.SavePlayerData();
                RefreshShowcases();
            }
        }
        if (selectPanel != null)
            selectPanel.SetActive(false);
    }

    public void OnClearShowcase()
    {
        if (selectingPanelIndex >= 0 && selectingSlotIndex >= 0)
        {
            int actualIndex = selectingPanelIndex * 3 + selectingSlotIndex;
            if (actualIndex < DigManager.Instance.Player.Showcases.Count)
            {
                // 使用新的展台维护方法
                DigManager.Instance.Player.RemoveTreasureFromShowcase(actualIndex);
                
                // 清除位置信息
                RemoveTreasurePosition(actualIndex);
                
                DigManager.Instance.SavePlayerData();
                RefreshShowcases();
            }
        }
        if (selectPanel != null)
            selectPanel.SetActive(false);
    }
    
    private void UpdateTreasurePosition(TreasureInstance treasure, int panelIndex, int slotIndex)
    {
        if (treasure == null) return;
        
        var playerData = DigManager.Instance.Player;
        int actualIndex = panelIndex * 3 + slotIndex;
        
        // 查找是否已有位置记录
        var existingPosition = playerData.TreasurePositions.Find(p => 
            p.PanelIndex == panelIndex && p.SlotIndex == slotIndex);
        
        if (existingPosition == null)
        {
            // 添加新的位置记录（如果不存在）
            playerData.TreasurePositions.Add(new PlayerData.TreasurePosition(panelIndex, slotIndex));
        }
        // 如果已存在位置记录，不需要更新任何信息，因为位置信息不会改变
    }
    
    private void RemoveTreasurePosition(int actualIndex)
    {
        var playerData = DigManager.Instance.Player;
        int panelIndex = actualIndex / 3;
        int slotIndex = actualIndex % 3;
        
        // 移除位置记录
        playerData.TreasurePositions.RemoveAll(p => 
            p.PanelIndex == panelIndex && p.SlotIndex == slotIndex);
    }
    
    public void OnUnlockPanelClick()
    {
        var playerData = DigManager.Instance.Player;
        
        // 检查金币是否足够
        if (playerData.Gold >= playerData.ShowcasePanelUnlockCost)
        {
            // 扣除金币
            playerData.Gold -= playerData.ShowcasePanelUnlockCost;
            
            // 增加解锁的面板数量
            playerData.UnlockedShowcasePanels++;
            
            // 增加展示位容量
            int newSlotsNeeded = 3; // 每个面板3个槽位
            for (int i = 0; i < newSlotsNeeded; i++)
            {
                playerData.Showcases.Add(null);
                playerData.ShowcaseStatus.Add(0);
            }
            
            // 提高下次解锁费用
            playerData.ShowcasePanelUnlockCost = Mathf.RoundToInt(playerData.ShowcasePanelUnlockCost * 1.5f);
            
            // 保存数据并刷新界面
            DigManager.Instance.SavePlayerData();
            RefreshShowcases();
            
            Debug.Log($"成功解锁新展示格！现有{playerData.UnlockedShowcasePanels}个面板，下次解锁费用：{playerData.ShowcasePanelUnlockCost}");
        }
        else
        {
            Debug.Log($"金币不足！需要{playerData.ShowcasePanelUnlockCost}金币，当前只有{playerData.Gold}金币");
            // 这里可以添加UI提示
        }
    }

    public void CloseSelectPanel()
    {
        if (selectPanel != null)
            selectPanel.SetActive(false);
    }
    
    /// <summary>
    /// 根据宝物稀有度设置光效颜色
    /// </summary>
    /// <param name="particleEffect">粒子特效组件</param>
    /// <param name="rarity">宝物稀有度</param>
    private void SetTreasureGlowColor(ParticleSystem particleEffect, TreasureRarity rarity)
    {
        Debug.Log($"[MainMenuShowcaseManager] SetTreasureGlowColor 开始 - 粒子特效: {(particleEffect != null ? "存在" : "为空")}, GameConfigManager: {(GameConfigManager.Instance != null ? "存在" : "为空")}");
        
        if (particleEffect == null)
        {
            Debug.LogError("[MainMenuShowcaseManager] 粒子特效组件为空！");
            return;
        }
        
        if (GameConfigManager.Instance == null)
        {
            Debug.LogError("[MainMenuShowcaseManager] GameConfigManager实例为空！");
            return;
        }
        
        // 从GameConfigManager获取稀有度对应的颜色
        Color rarityColor = GameConfigManager.Instance.GetRarityColor(rarity);
        Debug.Log($"[MainMenuShowcaseManager] 获取稀有度颜色: {rarity} -> {rarityColor}");
        
        // 设置主粒子系统的颜色
        SetParticleSystemColor(particleEffect, rarityColor, rarity);
        
        // 设置所有子粒子系统的颜色
        ParticleSystem[] childParticleSystems = particleEffect.GetComponentsInChildren<ParticleSystem>();
        Debug.Log($"[MainMenuShowcaseManager] 找到 {childParticleSystems.Length} 个子粒子系统");
        
        foreach (ParticleSystem childPS in childParticleSystems)
        {
            if (childPS != particleEffect) // 跳过主粒子系统
            {
                Debug.Log($"[MainMenuShowcaseManager] 设置子粒子系统颜色: {childPS.name}");
                SetParticleSystemColor(childPS, rarityColor, rarity);
            }
        }
        
        // 强制重新启动粒子系统以确保颜色生效
        particleEffect.Stop();
        particleEffect.Play();
        Debug.Log($"[MainMenuShowcaseManager] 重新启动粒子系统，最终颜色: {rarityColor}");
    }
    
    /// <summary>
    /// 设置单个粒子系统的颜色
    /// </summary>
    private void SetParticleSystemColor(ParticleSystem particleSystem, Color rarityColor, TreasureRarity rarity)
    {
        if (particleSystem == null) return;
        
        var main = particleSystem.main;
        Debug.Log($"[MainMenuShowcaseManager] 设置粒子系统 {particleSystem.name} 颜色: {rarityColor}");
        
        // 🔧 降低光效透明度，防止太亮盖住宝物
        float glowAlpha = 0.4f; // 降低到40%透明度，让宝物更清晰
        
        // 如果是至宝（最高稀有度），使用特殊的彩虹效果
        if (rarity == TreasureRarity.至宝)
        {
            Debug.Log($"[MainMenuShowcaseManager] 检测到至宝，设置彩虹渐变效果: {particleSystem.name}");
            // 至宝使用渐变颜色（从白色到彩虹色）
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new GradientColorKey[] { 
                    new GradientColorKey(Color.white, 0.0f),
                    new GradientColorKey(rarityColor, 0.5f),
                    new GradientColorKey(Color.HSVToRGB(0.8f, 1f, 1f), 1.0f)
                },
                new GradientAlphaKey[] { 
                    new GradientAlphaKey(glowAlpha, 0.0f),  // 🔧 降低透明度
                    new GradientAlphaKey(glowAlpha, 1.0f)   // 🔧 降低透明度
                }
            );
            main.startColor = gradient;
        }
        else
        {
            // 普通稀有度使用纯色，但降低alpha
            Color glowColor = rarityColor;
            glowColor.a = glowAlpha; // 🔧 降低透明度
            main.startColor = glowColor;
        }
        
        Debug.Log($"[MainMenuShowcaseManager] 🔧 光效透明度已降低到 {glowAlpha}，让宝物更清晰");
        
        Debug.Log($"[MainMenuShowcaseManager] 粒子系统 {particleSystem.name} 颜色设置完成: {main.startColor}");
    }
    
    /// <summary>
    /// 返回按钮点击事件
    /// </summary>
    public void OnBackButtonClick()
    {
        // 🎯 智能返回到来源场景
        string returnScene = YardSystem.YardSceneTracker.GetReturnSceneName("宝物界面");  // 默认返回宝物界面
        
        Debug.Log($"╔════════════════════════════════════════╗");
        Debug.Log($"║  从展览界面返回                         ║");
        Debug.Log($"║  目标场景: {returnScene.PadRight(26)}║");
        Debug.Log($"╚════════════════════════════════════════╝");
        
        UnityEngine.SceneManagement.SceneManager.LoadScene(returnScene);
    }
    
    /// <summary>
    /// 获取GameObject的完整路径（用于调试）
    /// </summary>
    private string GetFullPath(Transform transform)
    {
        string path = transform.name;
        while (transform.parent != null)
        {
            transform = transform.parent;
            path = transform.name + "/" + path;
        }
        return path;
    }
}
