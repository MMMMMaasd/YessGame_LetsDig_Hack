using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using ItemSystem;
using UI;

/// <summary>
/// 资源获取途径弹窗（新版）
/// 全局通用弹窗，支持跨场景使用
/// 显示指定资源的所有获取途径
/// </summary>
public class ResourceSourcePopup : MonoBehaviour
{
    private static ResourceSourcePopup _instance;
    public static ResourceSourcePopup Instance 
    { 
        get 
        {
            // 如果没有实例，尝试从场景中查找或创建
            if (_instance == null)
            {
                _instance = FindObjectOfType<ResourceSourcePopup>();
                
                // 如果场景中也没有，从Resources加载prefab
                if (_instance == null)
                {
                    GameObject prefab = Resources.Load<GameObject>("Prefabs/ResourceSourcePopup");
                    if (prefab != null)
                    {
                        // 🎯 查找Canvas并在其下实例化
                        Canvas canvas = FindObjectOfType<Canvas>();
                        if (canvas == null)
                        {
                            Debug.LogError("[ResourceSourcePopup] 未找到Canvas！");
                            return null;
                        }

                        GameObject instance = Instantiate(prefab, canvas.transform);
                        _instance = instance.GetComponent<ResourceSourcePopup>();
                        Debug.Log("[ResourceSourcePopup] 从Resources加载并实例化到Canvas");
                    }
                    else
                    {
                        Debug.LogError("[ResourceSourcePopup] 未找到预制体！请确保在 Resources/Prefabs/ 下有 ResourceSourcePopup.prefab");
                    }
                }
            }
            return _instance;
        }
    }

    [Header("UI组件")]
    [SerializeField] private GameObject popupPanel;
    [SerializeField] private GameObject contentPanel;
    [SerializeField] private Button closeButton;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private Transform sourceListContainer;
    [SerializeField] private GameObject sourceItemPrefab;

    [Header("资源显示")]
    [SerializeField] private Button resourceIconButton;     // 资源图标按钮
    [SerializeField] private Image resourceIcon;             // 资源图标
    [SerializeField] private TextMeshProUGUI ownedText;      // 拥有数量显示

    private List<GameObject> activeSourceItems = new List<GameObject>();
    private string currentResourceType;
    private string currentResourceID;
    private int currentOwned;
    private int currentRequired;

    private void Awake()
    {
        // 🎯 单例模式（不使用DontDestroyOnLoad，保持在Canvas层级下）
        if (_instance == null)
        {
            _instance = this;
            Debug.Log("[ResourceSourcePopup] 初始化为场景单例");
        }
        else if (_instance != this)
        {
            Debug.Log("[ResourceSourcePopup] 已存在实例，销毁重复对象");
            Destroy(gameObject);
            return;
        }

        // 🎯 确保在Canvas下
        EnsureUnderCanvas();
        
        InitializeUI();
    }

    private void OnDestroy()
    {
        // 清理单例引用
        if (_instance == this)
        {
            _instance = null;
            Debug.Log("[ResourceSourcePopup] 单例引用已清理");
        }
    }

    /// <summary>
    /// 🎯 智能识别调用者所在的Canvas并移动到该Canvas下
    /// </summary>
    /// <param name="callerTransform">调用者的Transform（通常是触发按钮）</param>
    private void MoveToCallerCanvas(Transform callerTransform)
    {
        if (callerTransform == null)
        {
            Debug.LogWarning("[ResourceSourcePopup] callerTransform为空，使用默认Canvas");
            EnsureUnderCanvas();
            return;
        }

        // 🎯 向上查找调用者所在的Canvas
        Canvas callerCanvas = callerTransform.GetComponentInParent<Canvas>();
        
        if (callerCanvas == null)
        {
            Debug.LogWarning("[ResourceSourcePopup] 未找到调用者的Canvas，使用默认Canvas");
            EnsureUnderCanvas();
            return;
        }

        // 🎯 移动到调用者所在的Canvas下（最下层，即最后渲染，显示在最上层）
        transform.SetParent(callerCanvas.transform, false);
        transform.SetAsLastSibling(); // 放到最下面，确保在最上层显示
        
        Debug.Log($"[ResourceSourcePopup] ✅ 智能移动到Canvas: {callerCanvas.name}");
    }

    /// <summary>
    /// 确保ResourceSourcePopup在Canvas层级下（默认方法）
    /// </summary>
    private void EnsureUnderCanvas()
    {
        // 检查是否已经在Canvas下
        Canvas parentCanvas = GetComponentInParent<Canvas>();
        if (parentCanvas != null)
        {
            Debug.Log("[ResourceSourcePopup] ✅ 已在Canvas层级下");
            return;
        }

        // 如果不在Canvas下，查找并设置到Canvas下
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas != null)
        {
            transform.SetParent(canvas.transform, false);
            Debug.Log("[ResourceSourcePopup] ✅ 已移动到Canvas层级下");
        }
        else
        {
            Debug.LogError("[ResourceSourcePopup] ❌ 未找到Canvas！");
        }
    }

    private void InitializeUI()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(ClosePopup);
        }

        if (resourceIconButton != null)
        {
            resourceIconButton.onClick.RemoveAllListeners();
            resourceIconButton.onClick.AddListener(OnResourceIconClick);
        }

        // 初始隐藏
        if (popupPanel != null)
        {
            popupPanel.SetActive(false);
        }
    }

    /// <summary>
    /// 显示资源获取途径弹窗
    /// </summary>
    /// <param name="resourceType">资源类型</param>
    /// <param name="resourceID">资源ID</param>
    /// <param name="resourceName">资源名称</param>
    /// <param name="owned">当前拥有数量</param>
    /// <param name="required">需求数量</param>
    /// <param name="callerTransform">调用者的Transform（用于智能识别Canvas层级）</param>
    public void ShowPopup(string resourceType, string resourceID, string resourceName, int owned, int required, Transform callerTransform = null)
    {
        // 🎯 智能识别并移动到调用者所在的Canvas层级
        if (callerTransform != null)
        {
            MoveToCallerCanvas(callerTransform);
        }

        // 检查ObtainMethodManager是否已加载配置
        if (!ResourceSource.ObtainMethodManager.Instance.IsConfigLoaded())
        {
            Debug.LogError("[ResourceSourcePopup] ObtainMethodManager配置未加载");
            return;
        }

        // 保存当前信息
        currentResourceType = resourceType;
        currentResourceID = resourceID;
        currentOwned = owned;
        currentRequired = required;

        // 🎯 新逻辑：从Item.csv的ObtainMethods字段解析获取途径
        List<ResourceSource.ObtainMethodConfig> obtainMethods = null;

        if (resourceType == "Item")
        {
            // 获取物品配置
            int itemID = int.Parse(resourceID);
            var itemConfig = ConfigSystem.ConfigManager.Instance?.GetItemConfig(itemID);
            
            if (itemConfig != null && !string.IsNullOrEmpty(itemConfig.ObtainMethods))
            {
                // 解析ObtainMethods（用分号分隔）
                obtainMethods = ResourceSource.ObtainMethodManager.Instance.ParseObtainMethods(itemConfig.ObtainMethods);
                Debug.Log($"[ResourceSourcePopup] 解析到 {obtainMethods.Count} 个获取途径: {itemConfig.ObtainMethods}");
            }
        }

        // 如果没有配置获取途径
        if (obtainMethods == null || obtainMethods.Count == 0)
        {
            Debug.LogWarning($"[ResourceSourcePopup] ❌ 未找到资源获取途径: {resourceType} - {resourceID}");
            Debug.LogWarning($"[ResourceSourcePopup] 💡 请在 Item.csv 的 ObtainMethods 字段中配置获取途径");
            
            // 显示提示弹窗
            ShowNoSourcesPopup(resourceName, owned, required);
            return;
        }

        // 显示弹窗
        if (popupPanel != null)
        {
            popupPanel.SetActive(true);
        }
        
        // 确保整个GameObject也是激活的
        if (gameObject != null)
        {
            gameObject.SetActive(true);
        }

        // 设置标题
        if (titleText != null)
        {
            titleText.text = "获取途径";
        }

        // 设置拥有数量显示
        if (ownedText != null)
        {
            ownedText.text = $"拥有：{owned} / 需求：{required}";
            // 根据是否足够设置颜色
            ownedText.color = owned >= required ? Color.green : Color.red;
        }

        // 加载资源图标
        LoadResourceIcon(resourceType, resourceID);

        // 清空旧的途径项
        ClearSourceItems();

        // 🎯 创建新的途径项（使用ObtainMethodConfig）
        foreach (var method in obtainMethods)
        {
            CreateSourceItemFromMethod(method);
        }

        Debug.Log($"[ResourceSourcePopup] 显示弹窗: {resourceName}，共 {obtainMethods.Count} 种途径");
    }

    /// <summary>
    /// 加载资源图标
    /// </summary>
    private async void LoadResourceIcon(string resourceType, string resourceID)
    {
        if (resourceIcon == null)
            return;

        try
        {
            if (resourceType == "Item")
            {
                // 加载物品图标
                int itemID = int.Parse(resourceID);
                var itemConfig = ConfigSystem.ConfigManager.Instance?.GetItemConfig(itemID);
                
                if (itemConfig != null && !string.IsNullOrEmpty(itemConfig.IconPath))
                {
                    var handle = Addressables.LoadAssetAsync<Sprite>(itemConfig.IconPath);
                    await handle.Task;
                    
                    if (handle.Status == AsyncOperationStatus.Succeeded && resourceIcon != null)
                    {
                        resourceIcon.sprite = handle.Result;
                    }
                }
            }
            else if (resourceType == "Gold")
            {
                // 金币图标（如果有的话）
                // 可以设置一个默认金币图标
            }
            else if (resourceType == "Land")
            {
                // 地块图标
                var landConfig = ConfigSystem.ConfigManager.Instance?.GetLandConfig(resourceID);
                if (landConfig != null && !string.IsNullOrEmpty(landConfig.IconPath))
                {
                    var handle = Addressables.LoadAssetAsync<Sprite>(landConfig.IconPath);
                    await handle.Task;
                    
                    if (handle.Status == AsyncOperationStatus.Succeeded && resourceIcon != null)
                    {
                        resourceIcon.sprite = handle.Result;
                    }
                }
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[ResourceSourcePopup] 加载资源图标失败: {e.Message}");
        }
    }

    /// <summary>
    /// 资源图标点击事件（显示物品详情）
    /// </summary>
    private void OnResourceIconClick()
    {
        Debug.Log($"[ResourceSourcePopup] 点击资源图标: {currentResourceType} - {currentResourceID}");

        if (currentResourceType == "Item")
        {
            int itemID = int.Parse(currentResourceID);
            
            // 调用UniversalItemDetailPopup显示物品详情
            var detailPopup = FindObjectOfType<UniversalItemDetailPopup>();
            if (detailPopup != null)
            {
                // 先获取物品名称
                var itemConfig = ConfigSystem.ConfigManager.Instance?.GetItemConfig(itemID);
                if (itemConfig != null)
                {
                    // 使用 DisplayName（如果有）或 Name
                    string displayName = !string.IsNullOrEmpty(itemConfig.DisplayName) 
                        ? itemConfig.DisplayName 
                        : itemConfig.Name;
                    
                    detailPopup.ShowItemDetailByName(displayName);
                    Debug.Log($"[ResourceSourcePopup] 显示物品详情: {displayName}");
                }
                else
                {
                    Debug.LogWarning($"[ResourceSourcePopup] 未找到物品配置: ID={itemID}");
                }
            }
            else
            {
                Debug.LogWarning("[ResourceSourcePopup] 未找到UniversalItemDetailPopup");
            }
        }
    }

    /// <summary>
    /// 🎯 创建单个途径项（使用ObtainMethodConfig）
    /// </summary>
    private void CreateSourceItemFromMethod(ResourceSource.ObtainMethodConfig method)
    {
        if (sourceItemPrefab == null || sourceListContainer == null)
        {
            Debug.LogError("[ResourceSourcePopup] sourceItemPrefab或sourceListContainer未设置");
            return;
        }

        GameObject itemObj = Instantiate(sourceItemPrefab, sourceListContainer);
        var itemUI = itemObj.GetComponent<ResourceSourceItemUI>();

        if (itemUI != null)
        {
            // 🎯 将ObtainMethodConfig转换为ResourceSourceConfig（为了兼容现有UI）
            var tempConfig = new ResourceSourceConfig
            {
                SourceName = method.ObtainMethodName,
                SourceDescription = method.Description,
                TargetUI = method.TargetUI,
                RequiresMaterial = method.RequiresMaterial,
                MaterialItemID = method.MaterialItemID
            };

            // 获取材料拥有量（如果需要材料）
            int materialOwned = 0;
            if (method.RequiresMaterial && method.MaterialItemID > 0)
            {
                materialOwned = ItemSystem.ItemManager.Instance?.GetItemQuantity(method.MaterialItemID) ?? 0;
            }

            itemUI.Initialize(tempConfig, materialOwned, () => OnMethodClick(method));
        }

        activeSourceItems.Add(itemObj);
    }

    /// <summary>
    /// 创建单个途径项（旧方法，保留兼容）
    /// </summary>
    private void CreateSourceItem(ResourceSourceConfig source)
    {
        if (sourceItemPrefab == null || sourceListContainer == null)
        {
            Debug.LogError("[ResourceSourcePopup] sourceItemPrefab或sourceListContainer未设置");
            return;
        }

        GameObject itemObj = Instantiate(sourceItemPrefab, sourceListContainer);
        var itemUI = itemObj.GetComponent<ResourceSourceItemUI>();

        if (itemUI != null)
        {
            // 获取材料拥有量（如果需要材料）
            int materialOwned = 0;
            if (source.RequiresMaterial && source.MaterialItemID > 0)
            {
                materialOwned = ItemSystem.ItemManager.Instance?.GetItemQuantity(source.MaterialItemID) ?? 0;
            }

            itemUI.Initialize(source, materialOwned, () => OnSourceItemClick(source));
        }

        activeSourceItems.Add(itemObj);
    }

    /// <summary>
    /// 🎯 途径项点击事件（使用ObtainMethodConfig）
    /// </summary>
    private void OnMethodClick(ResourceSource.ObtainMethodConfig method)
    {
        Debug.Log($"[ResourceSourcePopup] 点击途径: {method.ObtainMethodName} → {method.TargetUI}");

        // 关闭弹窗
        ClosePopup();

        // 导航到目标UI
        if (UINavigationManager.Instance != null)
        {
            UINavigationManager.Instance.NavigateToUI(method.TargetUI);
        }
        else
        {
            Debug.LogError("[ResourceSourcePopup] UINavigationManager未初始化");
        }
    }

    /// <summary>
    /// 途径项点击事件（旧方法，保留兼容）
    /// </summary>
    private void OnSourceItemClick(ResourceSourceConfig source)
    {
        Debug.Log($"[ResourceSourcePopup] 点击途径: {source.SourceName} → {source.TargetUI}");

        // 关闭弹窗
        ClosePopup();

        // 导航到目标UI
        if (UINavigationManager.Instance != null)
        {
            UINavigationManager.Instance.NavigateToUI(source.TargetUI);
        }
        else
        {
            Debug.LogError("[ResourceSourcePopup] UINavigationManager未初始化");
        }
    }

    /// <summary>
    /// 清空途径项
    /// </summary>
    private void ClearSourceItems()
    {
        foreach (var item in activeSourceItems)
        {
            if (item != null)
            {
                Destroy(item);
            }
        }
        activeSourceItems.Clear();
    }

    /// <summary>
    /// 显示"暂无获取途径"提示弹窗
    /// </summary>
    private void ShowNoSourcesPopup(string resourceName, int owned, int required)
    {
        // 显示弹窗
        if (popupPanel != null)
        {
            popupPanel.SetActive(true);
        }
        
        // 确保整个GameObject也是激活的
        if (gameObject != null)
        {
            gameObject.SetActive(true);
        }

        // 设置标题
        if (titleText != null)
        {
            titleText.text = "获取途径";
        }

        // 设置拥有数量显示
        if (ownedText != null)
        {
            ownedText.text = $"拥有：{owned} / 需求：{required}";
            ownedText.color = owned >= required ? Color.green : Color.red;
        }

        // 加载资源图标
        LoadResourceIcon(currentResourceType, currentResourceID);

        // 清空旧的途径项
        ClearSourceItems();

        // 🎯 创建一个提示项
        CreateNoSourceItem();

        Debug.Log($"[ResourceSourcePopup] 显示提示: {resourceName} - 暂无获取途径");
    }

    /// <summary>
    /// 创建"暂无获取途径"提示项
    /// </summary>
    private void CreateNoSourceItem()
    {
        if (sourceItemPrefab == null || sourceListContainer == null)
        {
            Debug.LogError("[ResourceSourcePopup] sourceItemPrefab或sourceListContainer未设置");
            return;
        }

        GameObject itemObj = Instantiate(sourceItemPrefab, sourceListContainer);
        var itemUI = itemObj.GetComponent<ResourceSourceItemUI>();

        if (itemUI != null)
        {
            // 创建一个临时的配置来显示提示信息
            var tempConfig = new ResourceSourceConfig
            {
                SourceName = "暂无获取途径",
                SourceDescription = "该物品暂时无法获取，敬请期待后续版本",
                TargetUI = "None",
                RequiresMaterial = false
            };

            itemUI.Initialize(tempConfig, 0, () => {
                Debug.Log("[ResourceSourcePopup] 该物品暂无获取途径");
                ClosePopup();
            });
        }

        activeSourceItems.Add(itemObj);
    }

    /// <summary>
    /// 关闭弹窗
    /// </summary>
    public void ClosePopup()
    {
        if (popupPanel != null)
        {
            popupPanel.SetActive(false);
        }

        ClearSourceItems();
        Debug.Log("[ResourceSourcePopup] 关闭弹窗");
    }

    /// <summary>
    /// 快捷方法：显示物品获取途径（完整版）
    /// </summary>
    public static void ShowItemSource(int itemID, string itemName, int owned, int required)
    {
        if (Instance != null)
        {
            Instance.ShowPopup("Item", itemID.ToString(), itemName, owned, required);
        }
    }

    /// <summary>
    /// 快捷方法：显示物品获取途径（简化版 - 自动获取拥有量）
    /// 适用于：背包界面、物品详情界面的"获取途径"按钮
    /// </summary>
    /// <param name="itemID">物品ID</param>
    /// <param name="callerTransform">调用者的Transform（用于智能识别Canvas层级）</param>
    public static void ShowItemSourceByID(int itemID, Transform callerTransform = null)
    {
        if (Instance == null) return;

        // 自动获取物品配置
        var itemConfig = ConfigSystem.ConfigManager.Instance?.GetItemConfig(itemID);
        if (itemConfig == null)
        {
            Debug.LogWarning($"[ResourceSourcePopup] 未找到物品配置: ID={itemID}");
            return;
        }

        string displayName = !string.IsNullOrEmpty(itemConfig.DisplayName) 
            ? itemConfig.DisplayName 
            : itemConfig.Name;

        // 获取玩家当前拥有量
        int owned = ItemManager.Instance?.GetItemQuantity(itemID) ?? 0;

        // 🎯 显示弹窗（需求数量设为0，表示仅查询，传递调用者transform）
        Instance.ShowPopup("Item", itemID.ToString(), displayName, owned, 0, callerTransform);
    }

    /// <summary>
    /// 快捷方法：显示物品获取途径（通过名称）
    /// </summary>
    public static void ShowItemSourceByName(string itemName)
    {
        if (Instance == null) return;

        var itemConfig = ConfigSystem.ConfigManager.Instance?.GetItemConfigByName(itemName);
        if (itemConfig == null)
        {
            Debug.LogWarning($"[ResourceSourcePopup] 未找到物品配置: Name={itemName}");
            return;
        }

        ShowItemSourceByID(itemConfig.ID);
    }

    /// <summary>
    /// 快捷方法：显示金币获取途径
    /// </summary>
    public static void ShowGoldSource(long owned, long required)
    {
        if (Instance != null)
        {
            Instance.ShowPopup("Gold", "0", "金币", (int)owned, (int)required);
        }
    }

    /// <summary>
    /// 快捷方法：显示金币获取途径（简化版 - 自动获取拥有量）
    /// </summary>
    public static void ShowGoldSource()
    {
        if (Instance == null) return;

        long owned = DigManager.Instance?.Player?.Gold ?? 0;
        Instance.ShowPopup("Gold", "0", "金币", (int)owned, 0);
    }

    /// <summary>
    /// 快捷方法：显示地块获取途径
    /// </summary>
    public static void ShowLandSource(string landID, string landName, int owned, int required)
    {
        if (Instance != null)
        {
            Instance.ShowPopup("Land", landID, landName, owned, required);
        }
    }
}
