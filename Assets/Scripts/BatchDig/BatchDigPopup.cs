using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 一键开启地块弹窗
/// </summary>
public class BatchDigPopup : MonoBehaviour
{
    [Header("UI组件")]
    [SerializeField] private GameObject popupPanel;
    [SerializeField] private Transform landListContainer;    // 地块列表容器（ScrollView的Content）
    [SerializeField] private GameObject landItemPrefab;      // 地块item预制体
    [SerializeField] private Button confirmButton;           // 确认按钮
    [SerializeField] private Button cancelButton;            // 取消按钮
    [SerializeField] private Button closeButton;             // 关闭按钮（右上角X）
    [SerializeField] private TextMeshProUGUI totalCountText; // 总数量文本
    [SerializeField] private GameObject emptyHintText;       // 空列表提示（可选）

    [Header("奖励弹窗")]
    [SerializeField] private GameObject universalRewardPopupPrefab; // UniversalRewardPopup prefab

    private List<string> selectedLandIDs = new List<string>(); // 选中的地块ID
    private Dictionary<string, BatchDigLandItem> landItems = new Dictionary<string, BatchDigLandItem>();
    private UI.UniversalRewardPopup rewardPopupInstance; // 运行时实例
    private System.Action onBatchDigCompleteCallback;    // 批量挖掘完成回调

    /// <summary>
    /// 设置批量挖掘完成回调
    /// </summary>
    public void SetOnBatchDigCompleteCallback(System.Action callback)
    {
        onBatchDigCompleteCallback = callback;
    }

    private void Awake()
    {
        // 🔥 自动查找子物体，避免 Inspector 引用错误
        if (landListContainer == null || landListContainer.gameObject.scene.name == null)
        {
            Debug.LogWarning("[BatchDigPopup] landListContainer未设置或引用了Prefab，尝试自动查找...");
            
            // 尝试通过路径查找
            Transform content = transform.Find("PopupPanel/LandListScrollView/Viewport/Content");
            if (content == null)
            {
                content = transform.Find("LandListScrollView/Viewport/Content");
            }
            
            if (content != null)
            {
                landListContainer = content;
                Debug.Log($"[BatchDigPopup] ✅ 自动找到 landListContainer: {GetGameObjectPath(content.gameObject)}");
            }
            else
            {
                Debug.LogError("[BatchDigPopup] ❌ 无法自动查找 landListContainer！请检查子物体结构！");
            }
        }

        if (confirmButton != null)
            confirmButton.onClick.AddListener(OnConfirm);

        if (cancelButton != null)
            cancelButton.onClick.AddListener(OnCancel);

        if (closeButton != null)
            closeButton.onClick.AddListener(OnClose);

        if (popupPanel != null)
            popupPanel.SetActive(false);
    }

    private void OnDestroy()
    {
        // 移除事件监听器，防止内存泄漏
        if (confirmButton != null)
            confirmButton.onClick.RemoveListener(OnConfirm);

        if (cancelButton != null)
            cancelButton.onClick.RemoveListener(OnCancel);

        if (closeButton != null)
            closeButton.onClick.RemoveListener(OnClose);

        // 🔥 如果 rewardPopupInstance 还存在，销毁它
        if (rewardPopupInstance != null)
        {
            Destroy(rewardPopupInstance.gameObject);
            rewardPopupInstance = null;
        }
    }

    /// <summary>
    /// 显示弹窗
    /// </summary>
    public void Show()
    {
        Debug.Log("[BatchDigPopup] 🔥 Show() 被调用");
        
        if (popupPanel != null)
        {
            popupPanel.SetActive(true);
            Debug.Log("[BatchDigPopup] ✅ popupPanel已激活");
        }
        else
        {
            Debug.LogWarning("[BatchDigPopup] ⚠️ popupPanel为null！弹窗无法显示！");
            // 如果popupPanel为null，尝试激活自身GameObject
            gameObject.SetActive(true);
        }

        selectedLandIDs.Clear();
        RefreshLandList();
    }

    /// <summary>
    /// 隐藏弹窗
    /// </summary>
    public void Hide()
    {
        if (popupPanel != null)
            popupPanel.SetActive(false);
    }

    /// <summary>
    /// 刷新地块列表
    /// </summary>
    private void RefreshLandList()
    {
        // 🔍 检查必要组件
        if (landListContainer == null)
        {
            Debug.LogError("[BatchDigPopup] landListContainer为null！请在Inspector中设置ScrollView的Content！");
            return;
        }

        if (landItemPrefab == null)
        {
            Debug.LogError("[BatchDigPopup] landItemPrefab为null！请在Inspector中设置地块Item预制体！");
            return;
        }

        // 🔍 检查是否是场景实例
        if (landListContainer.gameObject.scene.name == null)
        {
            Debug.LogError("[BatchDigPopup] ⚠️ landListContainer不是场景实例！它是一个Prefab Asset！");
            Debug.LogError($"  - landListContainer路径: {GetGameObjectPath(landListContainer.gameObject)}");
            return;
        }

        Debug.Log($"[BatchDigPopup] ✅ landListContainer检查通过: {GetGameObjectPath(landListContainer.gameObject)}");

        // 清空现有列表
        foreach (Transform child in landListContainer)
        {
            Destroy(child.gameObject);
        }
        landItems.Clear();

        // 获取所有可批量挖掘的地块
        var batchDiggableLands = BatchDigManager.Instance.GetBatchDiggableLands();

        // 🔥 即使没有地块，也要显示提示信息
        if (batchDiggableLands.Count == 0)
        {
            Debug.LogWarning("[BatchDigPopup] 没有可批量挖掘的地块");
            
            // 显示空列表提示
            if (emptyHintText != null)
                emptyHintText.SetActive(true);
            
            // 禁用确认按钮
            if (confirmButton != null)
                confirmButton.interactable = false;
            
            UpdateTotalCount();
            return;
        }

        // 隐藏空列表提示
        if (emptyHintText != null)
            emptyHintText.SetActive(false);
        
        // 启用确认按钮
        if (confirmButton != null)
            confirmButton.interactable = true;

        // 创建地块item
        foreach (var landID in batchDiggableLands)
        {
            var landConfig = ConfigSystem.ConfigManager.Instance?.GetLandConfig(landID);
            if (landConfig == null) continue;

            var itemGO = Instantiate(landItemPrefab, landListContainer);
            var landItem = itemGO.GetComponent<BatchDigLandItem>();

            if (landItem != null)
            {
                int digCount = BatchDigManager.Instance.GetBatchDigCount(landID);
                landItem.Initialize(landID, landConfig.LandName, landConfig.IconPath, digCount, OnLandSelected);
                landItems[landID] = landItem;
            }
        }

        UpdateTotalCount();
    }

    /// <summary>
    /// 地块选中回调
    /// </summary>
    private void OnLandSelected(string landID, bool isSelected)
    {
        if (isSelected)
        {
            if (!selectedLandIDs.Contains(landID))
                selectedLandIDs.Add(landID);
        }
        else
        {
            selectedLandIDs.Remove(landID);
        }

        UpdateTotalCount();
    }

    /// <summary>
    /// 更新总数量文本
    /// </summary>
    private void UpdateTotalCount()
    {
        int totalCount = 0;
        foreach (var landID in selectedLandIDs)
        {
            totalCount += BatchDigManager.Instance.GetBatchDigCount(landID);
        }

        if (totalCountText != null)
        {
            totalCountText.text = $"共选中 {selectedLandIDs.Count} 种地块，将开启 {totalCount} 个地块";
        }
    }

    /// <summary>
    /// 确认按钮点击
    /// </summary>
    private void OnConfirm()
    {
        if (selectedLandIDs.Count == 0)
        {
            Debug.LogWarning("[BatchDigPopup] 未选中任何地块");
            return;
        }

        // 执行批量挖掘
        var allRewards = new List<BatchDigReward>();

        foreach (var landID in selectedLandIDs)
        {
            // GetBatchDigCount 已经限制为每次最多10个
            int digCount = BatchDigManager.Instance.GetBatchDigCount(landID);
            
            Debug.Log($"[BatchDigPopup] 开启地块 {landID}: 本次开启 {digCount} 个");
            
            var rewards = BatchDigManager.Instance.PerformBatchDig(landID, digCount);
            allRewards.AddRange(rewards);
        }

        // 合并相同的奖励
        var mergedRewards = MergeRewards(allRewards);

        // 🔥 清空选中列表（已经执行完批量挖掘）
        selectedLandIDs.Clear();
        
        // 🔥 刷新列表（地块数量已经改变，可能有地块 < 10 需要移除）
        RefreshLandList();
        
        // 🔥 调用批量挖掘完成回调（通知BuyLandUI刷新）
        onBatchDigCompleteCallback?.Invoke();

        // 🔥 显示奖励弹窗，但不关闭 BatchDigPopup
        // BatchDigPopup 只有点击 closeButton 才关闭
        ShowRewards(mergedRewards);
    }

    /// <summary>
    /// 合并相同的奖励
    /// </summary>
    private List<BatchDigReward> MergeRewards(List<BatchDigReward> rewards)
    {
        var merged = new Dictionary<string, BatchDigReward>();

        foreach (var reward in rewards)
        {
            string key = reward.type == BatchDigRewardType.Treasure
                ? $"treasure_{reward.treasureID}"
                : $"item_{reward.itemID}";

            if (merged.ContainsKey(key))
            {
                merged[key].quantity += reward.quantity;
            }
            else
            {
                merged[key] = reward;
            }
        }

        return new List<BatchDigReward>(merged.Values);
    }

    /// <summary>
    /// 显示奖励
    /// </summary>
    private void ShowRewards(List<BatchDigReward> rewards)
    {
        Debug.Log($"[BatchDigPopup] 🎁 ShowRewards 被调用，奖励数量: {rewards.Count}");
        
        if (rewards.Count == 0)
        {
            Debug.LogWarning("[BatchDigPopup] ⚠️ 没有任何奖励");
            return;
        }

        // 🔥 动态实例化 UniversalRewardPopup（确保是场景实例）
        if (universalRewardPopupPrefab == null)
        {
            Debug.LogError("[BatchDigPopup] ❌ universalRewardPopupPrefab 为null！请在Inspector中设置！");
            return;
        }

        // 🔥 找到当前界面的Canvas（和RankUI一样的方法）
        Canvas currentCanvas = GetComponentInParent<Canvas>();
        if (currentCanvas == null)
        {
            Debug.LogError("[BatchDigPopup] ❌ 无法找到父Canvas！");
            return;
        }

        Debug.Log($"[BatchDigPopup] ✅ 找到父Canvas: {currentCanvas.name}");

        // 在Canvas下创建弹窗
        GameObject popupObj = Instantiate(universalRewardPopupPrefab, currentCanvas.transform);
        rewardPopupInstance = popupObj.GetComponent<UI.UniversalRewardPopup>();

        if (rewardPopupInstance == null)
        {
            Debug.LogError("[BatchDigPopup] ❌ UniversalRewardPopup 组件不存在！");
            Destroy(popupObj);
            return;
        }

        Debug.Log($"[BatchDigPopup] ✅ 动态实例化 UniversalRewardPopup 成功");

        // 转换为UniversalRewardPopup的数据格式
        var rewardDataList = new List<UI.UniversalRewardPopup.RewardData>();

        foreach (var reward in rewards)
        {
            string displayName = "";
            string iconPath = "";
            string rarityString = "";
            bool isTreasure = false;

            if (reward.type == BatchDigRewardType.Treasure)
            {
                displayName = reward.treasureName;
                iconPath = reward.iconPath;
                rarityString = reward.rarity?.ToString() ?? ""; // 宝物稀有度
                isTreasure = true;
                Debug.Log($"[BatchDigPopup]   宝物: {displayName} x{reward.quantity} (稀有度: {rarityString})");
            }
            else
            {
                displayName = reward.itemName;
                iconPath = reward.iconPath;
                rarityString = reward.rarity?.ToString() ?? ""; // 道具稀有度（包括灵魄）
                isTreasure = false;
                Debug.Log($"[BatchDigPopup]   道具: {displayName} x{reward.quantity} (稀有度: {rarityString})");
            }

            rewardDataList.Add(new UI.UniversalRewardPopup.RewardData
            {
                itemName = displayName,
                displayName = displayName,
                iconPath = iconPath,
                quantity = reward.quantity,
                rarityString = rarityString,
                isTreasure = isTreasure
            });
        }

        Debug.Log($"[BatchDigPopup] 📋 准备显示 {rewardDataList.Count} 个奖励");

        // 🔥 显示奖励弹窗，并在关闭时销毁实例
        try
        {
            rewardPopupInstance.ShowRewardPopup("恭喜获得", rewardDataList, () =>
            {
                Debug.Log("[BatchDigPopup] UniversalRewardPopup 关闭，销毁实例");
                if (rewardPopupInstance != null)
                {
                    Destroy(rewardPopupInstance.gameObject);
                    rewardPopupInstance = null;
                }
            });
            Debug.Log("[BatchDigPopup] ✅ UniversalRewardPopup.ShowRewardPopup 调用成功");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[BatchDigPopup] ❌ 显示奖励弹窗时出错: {e.Message}");
            Debug.LogError($"[BatchDigPopup] 堆栈: {e.StackTrace}");
            
            // 出错时也要销毁实例
            if (rewardPopupInstance != null)
            {
                Destroy(rewardPopupInstance.gameObject);
                rewardPopupInstance = null;
            }
        }
    }

    /// <summary>
    /// 取消按钮点击
    /// </summary>
    private void OnCancel()
    {
        Hide();
    }

    /// <summary>
    /// 关闭按钮点击（右上角X）
    /// </summary>
    private void OnClose()
    {
        Hide();
    }

    /// <summary>
    /// 获取GameObject在Hierarchy中的完整路径
    /// </summary>
    private string GetGameObjectPath(GameObject obj)
    {
        if (obj == null) return "null";

        string path = obj.name;
        Transform parent = obj.transform.parent;

        while (parent != null)
        {
            path = parent.name + "/" + path;
            parent = parent.parent;
        }

        return path;
    }
}

