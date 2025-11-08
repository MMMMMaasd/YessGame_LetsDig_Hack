using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

/// <summary>
/// 战利品掉落UI管理器 - 在主界面自动挖掘按钮周围显示掉落的地块
/// </summary>
public class LootDropUIManager : MonoBehaviour
{
    [Header("UI配置")]
    [SerializeField] private Transform lootContainer;         // 战利品容器（自动挖掘按钮周围）
    [SerializeField] private GameObject lootItemPrefab;        // 战利品Item预制体
    [SerializeField] private Button pickupAllButton;           // 一键拾取按钮
    [SerializeField] private TextMeshProUGUI totalCountText;   // 总数显示（可选）
    [SerializeField] private RectTransform flyToTarget;        // 拾取时飞向的目标位置（如背包按钮）
    
    [Header("掉落动画配置")]
    [SerializeField] private float dropRadius = 150f;          // 掉落半径
    [SerializeField] private float dropDuration = 0.5f;        // 掉落动画时长
    [SerializeField] private AnimationCurve dropCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    
    [Header("拾取飞行动画配置")]
    [SerializeField] private float flyDuration = 0.6f;         // 飞行动画时长
    [SerializeField] private AnimationCurve flyCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
    [SerializeField] private float flyHeightOffset = 100f;     // 飞行抛物线高度
    
    // 🔥 改为字典：uniqueID → UI实例（方便精准删除）
    private Dictionary<string, LootDropItemUI> activeLootItems = new Dictionary<string, LootDropItemUI>();
    private bool isInitialized = false; // 标记是否已初始化
    
    private void OnEnable()
    {
        // 🔥 每次激活时尝试刷新（处理界面切换返回的情况）
        if (isInitialized)
        {
            Debug.Log("[LootDropUIManager] OnEnable - 尝试刷新显示");
            RefreshLootDisplay();
        }
    }
    
    private void Start()
    {
        // 订阅战利品数据变更事件
        if (LootDropSystem.Instance != null)
        {
            LootDropSystem.Instance.OnLootDataChanged += RefreshLootDisplay;
        }
        
        // 绑定一键拾取按钮
        if (pickupAllButton != null)
        {
            pickupAllButton.onClick.AddListener(OnPickupAllClick);
        }
        
        // 🔥 延迟初始化，确保PlayerData已加载
        StartCoroutine(InitializeDisplay());
    }
    
    /// <summary>
    /// 延迟初始化显示（确保PlayerData已加载）
    /// </summary>
    private System.Collections.IEnumerator InitializeDisplay()
    {
        // 等待1帧，确保所有Manager初始化完成
        yield return null;
        
        // 等待DigManager初始化完成
        int maxWait = 100; // 最多等待100帧
        int waitCount = 0;
        while (DigManager.Instance == null || DigManager.Instance.Player == null)
        {
            yield return null;
            waitCount++;
            if (waitCount > maxWait)
            {
                Debug.LogWarning("[LootDropUIManager] 等待DigManager超时");
                yield break;
            }
        }
        
        Debug.Log("[LootDropUIManager] ✅ 初始化完成，开始显示战利品");
        
        // 初始显示
        RefreshLootDisplay();
        
        // 标记已初始化（后续OnEnable会生效）
        isInitialized = true;
    }
    
    private void OnDestroy()
    {
        if (LootDropSystem.Instance != null)
        {
            LootDropSystem.Instance.OnLootDataChanged -= RefreshLootDisplay;
        }
        
        if (pickupAllButton != null)
        {
            pickupAllButton.onClick.RemoveListener(OnPickupAllClick);
        }
    }
    
    /// <summary>
    /// 刷新战利品显示（增量更新）
    /// </summary>
    private void RefreshLootDisplay()
    {
        if (LootDropSystem.Instance == null || lootContainer == null)
            return;
        
        Debug.Log("[LootDropUIManager] 刷新战利品显示");
        
        // 获取所有待拾取战利品
        var pendingLoots = LootDropSystem.Instance.GetAllPendingLoots();
        
        // 🔥 找出需要删除的UI（数据中不存在的）
        var toRemove = new List<string>();
        foreach (var kvp in activeLootItems)
        {
            string uniqueID = kvp.Key;
            if (!pendingLoots.Exists(l => l.uniqueID == uniqueID))
            {
                toRemove.Add(uniqueID);
            }
        }
        
        // 删除不存在的UI
        foreach (var uniqueID in toRemove)
        {
            RemoveLootItemUI(uniqueID);
        }
        
        // 🔥 找出需要添加的UI（UI中不存在的）
        int newItemIndex = 0;
        foreach (var lootData in pendingLoots)
        {
            if (!activeLootItems.ContainsKey(lootData.uniqueID))
            {
                CreateLootItemUI(lootData, newItemIndex);
            }
            newItemIndex++;
        }
        
        Debug.Log($"[LootDropUIManager] 当前显示战利品数量: {activeLootItems.Count}");
        
        // 更新总数显示
        UpdateTotalCount();
        
        // 更新一键拾取按钮状态
        if (pickupAllButton != null)
        {
            pickupAllButton.gameObject.SetActive(pendingLoots.Count > 0);
        }
    }
    
    /// <summary>
    /// 创建战利品Item UI
    /// </summary>
    private void CreateLootItemUI(LootDropData lootData, int index)
    {
        if (lootItemPrefab == null || lootContainer == null)
        {
            Debug.LogError("[LootDropUIManager] lootItemPrefab或lootContainer未设置");
            return;
        }
        
        // 实例化prefab
        GameObject itemObj = Instantiate(lootItemPrefab, lootContainer);
        var lootItemUI = itemObj.GetComponent<LootDropItemUI>();
        
        if (lootItemUI == null)
        {
            Debug.LogError("[LootDropUIManager] LootItemPrefab缺少LootDropItemUI组件");
            Destroy(itemObj);
            return;
        }
        
        // 计算环形位置
        Vector2 position = CalculateCircularPosition(index, LootDropSystem.Instance.GetAllPendingLoots().Count);
        
        // 初始化UI（传递uniqueID用于拾取）
        lootItemUI.Initialize(lootData, position, () => OnLootItemClick(lootData.uniqueID));
        
        // 播放掉落动画
        StartCoroutine(PlayDropAnimation(lootItemUI, position));
        
        // 🔥 添加到字典
        activeLootItems[lootData.uniqueID] = lootItemUI;
        
        Debug.Log($"[LootDropUIManager] ✅ 创建战利品UI: {lootData.landID} (ID: {lootData.uniqueID})");
    }
    
    /// <summary>
    /// 计算环形位置（围绕中心点，带随机偏移）
    /// </summary>
    private Vector2 CalculateCircularPosition(int index, int totalCount)
    {
        if (totalCount == 1)
        {
            // 只有一个时，随机偏移
            float randomAngle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            float randomDist = Random.Range(dropRadius * 0.3f, dropRadius * 0.7f);
            return new Vector2(Mathf.Cos(randomAngle) * randomDist, Mathf.Sin(randomAngle) * randomDist);
        }
        
        // 🎲 基础环形布局 + 随机偏移
        float angleStep = 360f / totalCount;
        float baseAngle = angleStep * index - 90f; // -90度让第一个在顶部
        
        // 🔥 添加角度随机偏移（±15度）
        float angleOffset = Random.Range(-15f, 15f);
        float finalAngle = (baseAngle + angleOffset) * Mathf.Deg2Rad;
        
        // 🔥 添加半径随机偏移（±30%）
        float radiusOffset = Random.Range(-dropRadius * 0.3f, dropRadius * 0.3f);
        float finalRadius = dropRadius + radiusOffset;
        
        // 计算最终位置
        float x = Mathf.Cos(finalAngle) * finalRadius;
        float y = Mathf.Sin(finalAngle) * finalRadius;
        
        return new Vector2(x, y);
    }
    
    /// <summary>
    /// 播放掉落动画
    /// </summary>
    private System.Collections.IEnumerator PlayDropAnimation(LootDropItemUI lootItem, Vector2 targetPosition)
    {
        if (lootItem == null)
            yield break;
        
        RectTransform rectTransform = lootItem.GetComponent<RectTransform>();
        if (rectTransform == null)
            yield break;
        
        // 从中心位置开始，带缩放效果
        Vector2 startPos = Vector2.zero;
        Vector3 startScale = Vector3.zero;
        Vector3 targetScale = Vector3.one;
        
        float elapsed = 0f;
        
        while (elapsed < dropDuration)
        {
            // 🔥 检查对象是否还存在（防止拾取时被销毁）
            if (lootItem == null || rectTransform == null)
                yield break;
            
            elapsed += Time.deltaTime;
            float t = dropCurve.Evaluate(elapsed / dropDuration);
            
            rectTransform.anchoredPosition = Vector2.Lerp(startPos, targetPosition, t);
            rectTransform.localScale = Vector3.Lerp(startScale, targetScale, t);
            
            yield return null;
        }
        
        // 🔥 最后再次检查
        if (lootItem != null && rectTransform != null)
        {
            rectTransform.anchoredPosition = targetPosition;
            rectTransform.localScale = targetScale;
        }
    }
    
    /// <summary>
    /// 移除指定的战利品UI
    /// </summary>
    private void RemoveLootItemUI(string uniqueID)
    {
        if (activeLootItems.TryGetValue(uniqueID, out var lootItem))
        {
            if (lootItem != null)
            {
                Destroy(lootItem.gameObject);
                Debug.Log($"[LootDropUIManager] 🗑️ 删除战利品UI: {uniqueID}");
            }
            activeLootItems.Remove(uniqueID);
        }
    }
    
    /// <summary>
    /// 清空所有战利品UI
    /// </summary>
    private void ClearLootItems()
    {
        foreach (var kvp in activeLootItems)
        {
            if (kvp.Value != null)
            {
                Destroy(kvp.Value.gameObject);
            }
        }
        activeLootItems.Clear();
        Debug.Log("[LootDropUIManager] 🗑️ 清空所有战利品UI");
    }
    
    /// <summary>
    /// 战利品Item点击事件（通过uniqueID拾取）
    /// </summary>
    private void OnLootItemClick(string uniqueID)
    {
        Debug.Log($"[LootDropUIManager] 拾取战利品: {uniqueID}");
        
        // 🎬 播放飞行动画，完成后再真正拾取
        if (activeLootItems.TryGetValue(uniqueID, out var lootItemUI))
        {
            StartCoroutine(PickupWithFlyAnimation(uniqueID, lootItemUI));
        }
    }
    
    /// <summary>
    /// 拾取战利品并播放飞行动画
    /// </summary>
    private System.Collections.IEnumerator PickupWithFlyAnimation(string uniqueID, LootDropItemUI lootItemUI)
    {
        if (lootItemUI == null)
            yield break;
        
        // 🎬 播放飞向目标的动画
        yield return StartCoroutine(PlayFlyToTargetAnimation(lootItemUI));
        
        // 🎁 飞行完成后，真正拾取数据
        if (LootDropSystem.Instance != null)
        {
            LootDropSystem.Instance.PickupLoot(uniqueID);
        }
        
        // UI会通过OnLootDataChanged事件自动刷新（删除已拾取的UI）
    }
    
    /// <summary>
    /// 播放飞向目标的动画
    /// </summary>
    private System.Collections.IEnumerator PlayFlyToTargetAnimation(LootDropItemUI lootItemUI)
    {
        if (lootItemUI == null)
            yield break;
        
        var rectTransform = lootItemUI.GetComponent<RectTransform>();
        if (rectTransform == null)
            yield break;
        
        // 如果没有设置目标位置，直接返回
        if (flyToTarget == null)
        {
            Debug.LogWarning("[LootDropUIManager] 未设置flyToTarget，跳过飞行动画");
            yield break;
        }
        
        Vector2 startPos = rectTransform.anchoredPosition;
        
        // 🔥 计算目标的真实中心位置（相对于同一父物体）
        Vector2 targetPos = GetTargetCenterPosition(rectTransform, flyToTarget);
        
        Vector3 startScale = rectTransform.localScale;
        Vector3 targetScale = Vector3.one * 0.3f; // 飞行过程中缩小
        
        float elapsed = 0f;
        
        while (elapsed < flyDuration)
        {
            // 检查对象是否还存在
            if (lootItemUI == null || rectTransform == null)
                yield break;
            
            elapsed += Time.deltaTime;
            float t = flyCurve.Evaluate(elapsed / flyDuration);
            
            // 🎢 抛物线飞行（中间升高）
            Vector2 currentPos = Vector2.Lerp(startPos, targetPos, t);
            float height = Mathf.Sin(t * Mathf.PI) * flyHeightOffset; // 抛物线高度
            currentPos.y += height;
            
            rectTransform.anchoredPosition = currentPos;
            rectTransform.localScale = Vector3.Lerp(startScale, targetScale, t);
            
            yield return null;
        }
        
        // 最后确保到达目标位置
        if (lootItemUI != null && rectTransform != null)
        {
            rectTransform.anchoredPosition = targetPos;
            rectTransform.localScale = targetScale;
        }
    }
    
    /// <summary>
    /// 获取目标RectTransform的中心位置（相对于战利品的父物体）
    /// </summary>
    private Vector2 GetTargetCenterPosition(RectTransform from, RectTransform target)
    {
        // 获取目标的世界中心位置
        Vector3 targetWorldCenter = target.TransformPoint(target.rect.center);
        
        // 转换为战利品父物体的本地坐标
        Vector2 targetLocalPos = from.parent.InverseTransformPoint(targetWorldCenter);
        
        return targetLocalPos;
    }
    
    /// <summary>
    /// 一键拾取按钮点击
    /// </summary>
    private void OnPickupAllClick()
    {
        Debug.Log("[LootDropUIManager] 一键拾取所有战利品");
        
        StartCoroutine(PickupAllWithAnimation());
    }
    
    /// <summary>
    /// 一键拾取所有战利品（带动画）
    /// </summary>
    private System.Collections.IEnumerator PickupAllWithAnimation()
    {
        var lootsCopy = new List<KeyValuePair<string, LootDropItemUI>>(activeLootItems);
        
        // 🎬 让所有战利品依次飞行（每个间隔0.05秒）
        foreach (var kvp in lootsCopy)
        {
            if (kvp.Value != null)
            {
                StartCoroutine(PickupWithFlyAnimation(kvp.Key, kvp.Value));
                yield return new WaitForSeconds(0.05f); // 小间隔，制造连续飞行效果
            }
        }
        
        Debug.Log($"[LootDropUIManager] ✅ 一键拾取完成！");
    }
    
    /// <summary>
    /// 更新总数显示
    /// </summary>
    private void UpdateTotalCount()
    {
        if (totalCountText == null || LootDropSystem.Instance == null)
            return;
        
        int currentCount = LootDropSystem.Instance.GetCurrentPendingCount();
        int maxCount = LootDropSystem.Instance.GetMaxPendingLootCount();
        
        if (currentCount > 0)
        {
            // 🔧 显示格式：当前数量/上限 (例如: 战利品 45/100)
            totalCountText.text = $"战利品 {currentCount}/{maxCount}";
            
            // 🔧 如果接近上限（80%以上），改变颜色提示玩家
            if (currentCount >= maxCount * 0.8f)
            {
                totalCountText.color = new Color(1f, 0.5f, 0f); // 橙色警告
            }
            else
            {
                totalCountText.color = Color.white; // 正常白色
            }
            
            totalCountText.gameObject.SetActive(true);
        }
        else
        {
            totalCountText.gameObject.SetActive(false);
        }
    }
}

