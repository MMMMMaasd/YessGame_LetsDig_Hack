using System;
using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Linq; // Added for .Where() and .Select()

public class UniversalSelectPanel : MonoBehaviour
{
    public GameObject selectPanel;
    public Transform listParent;
    public GameObject itemPrefab;
    public Button closeButton;
    public Button clearButton; // 新增

    private Action<int> onSelectCallback;
    private Action onClearCallback;
    private bool shouldPlayHideAnimation = true;

    /// <summary>
    /// 尝试恢复itemPrefab引用
    /// </summary>
    void RestoreItemPrefabReference()
    {
        if (itemPrefab == null)
        {
            Debug.Log("UniversalSelectPanel: 检测到itemPrefab引用丢失，尝试恢复...");
            
            // 方法1: 从Resources加载（多个可能的路径）
            GameObject loadedPrefab = null;
            
            // 尝试多个可能的路径
            string[] possiblePaths = {
                "Prefabs/SelectItem",
                "SelectItem",
                "UI/SelectItem",
                "Assets/Prefabs/SelectItem",
                "SelectItem.prefab"
            };
            
            foreach (string path in possiblePaths)
            {
                loadedPrefab = Resources.Load<GameObject>(path);
                if (loadedPrefab != null)
                {
                    itemPrefab = loadedPrefab;
                    Debug.Log($"UniversalSelectPanel: 从Resources路径 '{path}' 加载itemPrefab成功");
                    return;
                }
            }
            
            // 方法2: 从场景中查找SelectItem预制体实例
            var selectItemsInScene = FindObjectsOfType<Transform>()
                .Where(t => t.name.Contains("SelectItem") || t.name.Contains("Item"))
                .Select(t => t.gameObject)
                .ToArray();
            
            if (selectItemsInScene.Length > 0)
            {
                // 找到第一个合适的预制体实例
                var firstItem = selectItemsInScene[0];
                Debug.Log($"UniversalSelectPanel: 在场景中找到SelectItem实例: {firstItem.name}");
                
                // 尝试从原始对象获取预制体
                #if UNITY_EDITOR
                var originalPrefab = UnityEditor.PrefabUtility.GetCorrespondingObjectFromSource(firstItem);
                if (originalPrefab != null)
                {
                    itemPrefab = originalPrefab as GameObject;
                    Debug.Log($"UniversalSelectPanel: 从场景实例恢复itemPrefab引用成功");
                    return;
                }
                #endif
            }
            
            // 方法3: 使用AssetDatabase（仅编辑器模式）
            #if UNITY_EDITOR
            string[] guids = UnityEditor.AssetDatabase.FindAssets("SelectItem t:Prefab");
            if (guids.Length > 0)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
                loadedPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (loadedPrefab != null)
                {
                    itemPrefab = loadedPrefab;
                    Debug.Log($"UniversalSelectPanel: 从AssetDatabase加载itemPrefab成功: {path}");
                    return;
                }
            }
            
            // 尝试查找任何包含"Item"的预制体
            guids = UnityEditor.AssetDatabase.FindAssets("Item t:Prefab");
            foreach (string guid in guids)
            {
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                if (path.Contains("Select") || path.Contains("Item"))
                {
                    loadedPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (loadedPrefab != null)
                    {
                        itemPrefab = loadedPrefab;
                        Debug.Log($"UniversalSelectPanel: 从AssetDatabase找到替代itemPrefab: {path}");
                        return;
                    }
                }
            }
            #endif
            
            // 方法4: 创建临时的SelectItem预制体
            Debug.LogWarning("UniversalSelectPanel: 无法找到SelectItem预制体，尝试创建临时预制体...");
            var tempPrefab = CreateTemporarySelectItemPrefab();
            if (tempPrefab != null)
            {
                itemPrefab = tempPrefab;
                Debug.Log("UniversalSelectPanel: 创建临时SelectItem预制体成功");
                return;
            }
            
            Debug.LogError("UniversalSelectPanel: 无法恢复itemPrefab引用！请检查SelectItem预制体是否存在");
        }
    }
    
    /// <summary>
    /// 创建临时的SelectItem预制体
    /// </summary>
    GameObject CreateTemporarySelectItemPrefab()
    {
        try
        {
            // 创建一个简单的UI按钮作为SelectItem
            var go = new GameObject("SelectItem");
            
            // 添加必要的组件
            var rectTransform = go.AddComponent<RectTransform>();
            var image = go.AddComponent<Image>();
            var button = go.AddComponent<Button>();
            
            // 设置基本属性
            rectTransform.sizeDelta = new Vector2(180, 220);
            image.color = Color.white;
            
            // 创建Icon子对象
            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(go.transform);
            var iconRect = iconGo.AddComponent<RectTransform>();
            var iconImage = iconGo.AddComponent<Image>();
            iconRect.anchorMin = new Vector2(0, 0);
            iconRect.anchorMax = new Vector2(1, 1);
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;
            
            // 创建Name子对象
            var nameGo = new GameObject("Name");
            nameGo.transform.SetParent(go.transform);
            var nameRect = nameGo.AddComponent<RectTransform>();
            var nameText = nameGo.AddComponent<TMPro.TextMeshProUGUI>();
            nameRect.anchorMin = new Vector2(0, 0);
            nameRect.anchorMax = new Vector2(1, 0.3f);
            nameRect.offsetMin = new Vector2(10, 10);
            nameRect.offsetMax = new Vector2(-10, -10);
            nameText.text = "Item";
            nameText.fontSize = 14;
            nameText.alignment = TMPro.TextAlignmentOptions.Center;
            
            return go;
        }
        catch (System.Exception e)
        {
            Debug.LogError($"UniversalSelectPanel: 创建临时SelectItem预制体失败: {e.Message}");
            return null;
        }
    }

    /// <summary>
    /// 通用选择面板展示方法
    /// </summary>
    /// <typeparam name="T">数据类型</typeparam>
    /// <param name="dataList">数据列表</param>
    /// <param name="getIcon">获取icon的方法</param>
    /// <param name="getName">获取名字的方法</param>
    /// <param name="getDesc">获取描述的方法（可为null）</param>
    /// <param name="onSelect">选择回调，参数为索引</param>
    /// <param name="showClearButton">是否显示清空按钮</param>
    /// <param name="onClear">清空回调</param>
    /// <param name="isEquipped">判断是否已装备的方法（可为null）</param>
    /// <param name="showEquippedIndicator">是否显示已装备指示器</param>
    public void Show<T>(List<T> dataList, Func<T, Sprite> getIcon, Func<T, string> getName, Func<T, string> getDesc, Action<int> onSelect, bool showClearButton = false, Action onClear = null, Func<T, bool> isEquipped = null, bool showEquippedIndicator = true, System.Action<T> onItemClick = null, bool playAnimation = true, bool playHideAnimation = true)
    {
        // 调用带稀有度颜色的重载方法，传入null表示不设置背景颜色
        Show(dataList, getIcon, getName, getDesc, onSelect, showClearButton, onClear, isEquipped, showEquippedIndicator, onItemClick, playAnimation, playHideAnimation, null);
    }
    
    /// <summary>
    /// 通用选择面板展示方法（支持稀有度背景颜色）
    /// </summary>
    /// <typeparam name="T">数据类型</typeparam>
    /// <param name="dataList">数据列表</param>
    /// <param name="getIcon">获取icon的方法</param>
    /// <param name="getName">获取名字的方法</param>
    /// <param name="getDesc">获取描述的方法（可为null）</param>
    /// <param name="onSelect">选择回调，参数为索引</param>
    /// <param name="showClearButton">是否显示清空按钮</param>
    /// <param name="onClear">清空回调</param>
    /// <param name="isEquipped">判断是否已装备的方法（可为null）</param>
    /// <param name="showEquippedIndicator">是否显示已装备指示器</param>
    /// <param name="getRarity">获取稀有度的方法（可为null，用于设置背景颜色）</param>
    public void Show<T>(List<T> dataList, Func<T, Sprite> getIcon, Func<T, string> getName, Func<T, string> getDesc, Action<int> onSelect, bool showClearButton = false, Action onClear = null, Func<T, bool> isEquipped = null, bool showEquippedIndicator = true, System.Action<T> onItemClick = null, bool playAnimation = true, bool playHideAnimation = true, Func<T, TreasureRarity> getRarity = null)
    {
        Debug.Log($"[UniversalSelectPanel] Show方法开始，数据类型: {typeof(T).Name}, 数据数量: {dataList?.Count ?? 0}, playAnimation: {playAnimation}");
        
        if (selectPanel == null || listParent == null || itemPrefab == null)
        {
            Debug.LogError("UniversalSelectPanel: 必要引用未设置！");
            Debug.LogError($"selectPanel: {(selectPanel != null ? "已设置" : "为空")}");
            Debug.LogError($"listParent: {(listParent != null ? "已设置" : "为空")}");
            Debug.LogError($"itemPrefab: {(itemPrefab != null ? "已设置" : "为空")}");
            return;
        }
        
        // 确保dataList不为null
        if (dataList == null)
        {
            Debug.LogWarning("[UniversalSelectPanel] dataList为空，初始化为空列表");
            dataList = new List<T>();
        }
        
        selectPanel.SetActive(true);
        onSelectCallback = onSelect;
        onClearCallback = onClear;
        shouldPlayHideAnimation = playHideAnimation;
        
        // 根据参数决定是否播放从下往上的动画效果
        Debug.Log($"[UniversalSelectPanel] playAnimation参数: {playAnimation}");
        if (playAnimation)
        {
            Debug.Log("[UniversalSelectPanel] 播放从下往上的动画效果");
            PlayShowAnimation();
        }
        else
        {
            Debug.Log("[UniversalSelectPanel] 跳过动画，直接显示面板");
        }
        
        // 清空现有内容
        foreach (Transform child in listParent) Destroy(child.gameObject);
        
        Debug.Log($"[UniversalSelectPanel] 开始创建 {dataList.Count} 个项目");
        
        for (int i = 0; i < dataList.Count; i++)
        {
            var data = dataList[i];
            var item = Instantiate(itemPrefab, listParent);
            
            // 确保item本身是激活的
            item.SetActive(true);
            
            item.transform.localScale = Vector3.one; // 强制不缩放
            var rect = item.GetComponent<RectTransform>();
            if (rect != null) {
                rect.anchorMin = new Vector2(0, 1);
                rect.anchorMax = new Vector2(0, 1);
                rect.pivot = new Vector2(0, 1);
                rect.anchoredPosition = Vector2.zero;
                rect.localScale = Vector3.one;
            }
            
            // 确保所有主要组件都是激活的
            var itemImage = item.GetComponent<Image>();
            if (itemImage != null)
            {
                itemImage.enabled = true;
            }
            
            var itemButton = item.GetComponent<Button>();
            if (itemButton != null)
            {
                itemButton.enabled = true;
            }
            
            var iconTr = item.transform.Find("Icon");
            var nameTr = item.transform.Find("Name");
            var equippedIndicatorTr = item.transform.Find("EquippedIndicator");
            
            // 确保Icon组件是激活的
            if (iconTr != null)
            {
                iconTr.gameObject.SetActive(true);
                var img = iconTr.GetComponent<Image>();
                if (img != null)
                {
                    img.enabled = true;
                    if (getIcon != null)
                        img.sprite = getIcon(data);
                }
            }
            
            // 确保Name组件是激活的
            if (nameTr != null)
            {
                nameTr.gameObject.SetActive(true);
                var txt = nameTr.GetComponent<TMP_Text>();
                if (txt != null)
                {
                    txt.enabled = true;
                    if (getName != null)
                        txt.text = getName(data);
                }
            }
            
            // 设置稀有度背景颜色（如果提供了getRarity方法）
            if (getRarity != null && itemImage != null)
            {
                TreasureRarity rarity = getRarity(data);
                Color rarityColor = GameConfigManager.Instance.GetRarityColor(rarity);
                itemImage.color = rarityColor;
                Debug.Log($"[UniversalSelectPanel] 设置物品 {i} 背景颜色: 稀有度={rarity}, 颜色={rarityColor}");
            }
            
            // 设置已装备指示器（根据showEquippedIndicator参数决定是否显示）
            if (equippedIndicatorTr != null && isEquipped != null && showEquippedIndicator)
            {
                bool equipped = isEquipped(data);
                Debug.Log($"[UniversalSelectPanel] 检查物品 {i} 是否已装备: {equipped}");
                equippedIndicatorTr.gameObject.SetActive(equipped);
            }
            else if (equippedIndicatorTr != null)
            {
                // 如果不显示EquippedIndicator，则隐藏它
                Debug.Log($"[UniversalSelectPanel] 隐藏EquippedIndicator - isEquipped: {(isEquipped != null ? "存在" : "为空")}, showEquippedIndicator: {showEquippedIndicator}");
                equippedIndicatorTr.gameObject.SetActive(false);
            }
            
            int idx = i;
            if (itemButton != null)
            {
                // 清除之前的监听器，避免重复注册
                itemButton.onClick.RemoveAllListeners();
                itemButton.onClick.AddListener(() => { 
                    // 如果有ItemDetailPanel回调，先调用它
                    if (onItemClick != null)
                    {
                        onItemClick(data);
                    }
                    // 然后调用选择回调
                    onSelectCallback?.Invoke(idx); 
                });
            }
        }
        
        Debug.Log($"[UniversalSelectPanel] 创建了 {dataList.Count} 个项目");
        
        // 清空按钮逻辑
        if (clearButton != null)
        {
            clearButton.onClick.RemoveAllListeners();
            if (showClearButton && onClear != null)
            {
                clearButton.onClick.AddListener(() => { onClearCallback?.Invoke(); selectPanel.SetActive(false); });
            }
            else if (showClearButton)
            {
                clearButton.onClick.AddListener(() => selectPanel.SetActive(false));
            }
        }
        // Robust coroutine to set clear button active state after panel is shown
        StartCoroutine(EnsureClearButtonActive(showClearButton));
        
        Debug.Log("[UniversalSelectPanel] Show方法完成");
    }
    
    /// <summary>
    /// 播放显示动画（从下往上移动）
    /// </summary>
    private void PlayShowAnimation()
    {
        if (selectPanel != null)
        {
            UIAnimationManager.SlideUp(selectPanel, 0.4f, -500f, () => {
                Debug.Log("[UniversalSelectPanel] 选择面板显示动画完成");
            });
        }
    }
    
    /// <summary>
    /// 播放隐藏动画（从上往下移动）
    /// </summary>
    private void PlayHideAnimation(System.Action onComplete = null)
    {
        if (selectPanel != null)
        {
            UIAnimationManager.SlideDown(selectPanel, 0.3f, -500f, () => {
                onComplete?.Invoke();
            });
        }
    }

    private IEnumerator EnsureClearButtonActive(bool showClearButton)
    {
        yield return null; // Wait one frame
        if (clearButton != null)
        {
            clearButton.gameObject.SetActive(showClearButton);
        }
    }

    void Start()
    {
        if (closeButton != null)
            closeButton.onClick.AddListener(OnCloseButtonClick);
        if (clearButton != null)
            clearButton.gameObject.SetActive(false); // 默认隐藏
    }
    
    private void OnCloseButtonClick()
    {
        Debug.Log($"[UniversalSelectPanel] 关闭按钮点击，shouldPlayHideAnimation: {shouldPlayHideAnimation}");
        if (shouldPlayHideAnimation)
        {
            Debug.Log("[UniversalSelectPanel] 播放关闭动画");
            PlayHideAnimation(() => selectPanel.SetActive(false));
        }
        else
        {
            Debug.Log("[UniversalSelectPanel] 直接关闭，不播放动画");
            selectPanel.SetActive(false);
        }
    }
    
    /// <summary>
    /// 刷新选择面板中的已装备指示器
    /// </summary>
    public void RefreshEquippedIndicators()
    {
        if (selectPanel == null || !selectPanel.activeInHierarchy) return;
        
        // 遍历所有子项目，更新已装备指示器
        for (int i = 0; i < listParent.childCount; i++)
        {
            var child = listParent.GetChild(i);
            var equippedIndicatorTr = child.Find("EquippedIndicator");
            
            if (equippedIndicatorTr != null)
            {
                // 这里需要根据具体的数据类型来判断是否已装备
                // 由于这是一个通用面板，我们需要通过回调来判断
                // 暂时先隐藏所有指示器，让调用方重新调用Show方法来刷新
                equippedIndicatorTr.gameObject.SetActive(false);
            }
        }
    }
}