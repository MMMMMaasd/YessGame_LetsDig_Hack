using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using ConfigSystem;

/// <summary>
/// 奖励弹窗管理器 - 提供全局静态方法显示物品获取弹窗
/// 任何地方获取物品后都可以调用此管理器来显示奖励弹窗
/// </summary>
public class RewardPopupManager : MonoBehaviour
{
    private static RewardPopupManager _instance;
    public static RewardPopupManager Instance
    {
        get
        {
            if (_instance == null)
            {
                // 尝试在场景中查找
                _instance = FindObjectOfType<RewardPopupManager>();
                
                // 如果场景中没有,创建一个新的
                if (_instance == null)
                {
                    GameObject managerObj = new GameObject("RewardPopupManager");
                    _instance = managerObj.AddComponent<RewardPopupManager>();
                    DontDestroyOnLoad(managerObj); // 设置为跨场景持久化
                }
            }
            return _instance;
        }
    }

    [Header("弹窗预制体")]
    [SerializeField] private GameObject rewardPopupPrefab; // UniversalRewardPopup预制体

    private void Awake()
    {
        // 单例模式
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
            return;
        }

        // 如果没有设置预制体,尝试从Resources加载
        if (rewardPopupPrefab == null)
        {
            LoadRewardPopupPrefab();
        }
    }

    /// <summary>
    /// 从Resources或Addressables加载弹窗预制体
    /// </summary>
    private void LoadRewardPopupPrefab()
    {
        // 优先尝试从Resources加载
        rewardPopupPrefab = Resources.Load<GameObject>("Prefabs/UI/UniversalRewardPopup");
        
        if (rewardPopupPrefab != null)
        {
            Debug.Log("[RewardPopupManager] 从Resources加载弹窗预制体成功");
        }
        else
        {
            Debug.LogWarning("[RewardPopupManager] 无法加载弹窗预制体,请在Inspector中手动设置或确保预制体在Resources/Prefabs/UI/目录下");
        }
    }

    /// <summary>
    /// 显示物品奖励弹窗 - 全局静态方法
    /// </summary>
    /// <param name="itemRewards">物品奖励字典 (物品ID, 数量)</param>
    /// <param name="title">弹窗标题,默认为"恭喜获得"</param>
    /// <param name="onComplete">弹窗关闭后的回调</param>
    public static void ShowItemRewards(Dictionary<int, int> itemRewards, string title = "恭喜获得", System.Action onComplete = null)
    {
        if (itemRewards == null || itemRewards.Count == 0)
        {
            Debug.LogWarning("[RewardPopupManager] 奖励列表为空,跳过显示");
            onComplete?.Invoke();
            return;
        }

        Instance.ShowRewardPopupInternal(itemRewards, title, onComplete);
    }

    /// <summary>
    /// 显示物品奖励弹窗 - 简化版(单个物品)
    /// </summary>
    /// <param name="itemID">物品ID</param>
    /// <param name="quantity">数量</param>
    /// <param name="title">弹窗标题,默认为"恭喜获得"</param>
    /// <param name="onComplete">弹窗关闭后的回调</param>
    public static void ShowSingleItemReward(int itemID, int quantity, string title = "恭喜获得", System.Action onComplete = null)
    {
        var rewards = new Dictionary<int, int> { { itemID, quantity } };
        ShowItemRewards(rewards, title, onComplete);
    }

    /// <summary>
    /// 显示宝物奖励弹窗
    /// </summary>
    /// <param name="treasureIDs">宝物ID列表</param>
    /// <param name="title">弹窗标题,默认为"恭喜获得"</param>
    /// <param name="onComplete">弹窗关闭后的回调</param>
    public static void ShowTreasureRewards(List<string> treasureIDs, string title = "恭喜获得", System.Action onComplete = null)
    {
        if (treasureIDs == null || treasureIDs.Count == 0)
        {
            Debug.LogWarning("[RewardPopupManager] 宝物列表为空,跳过显示");
            onComplete?.Invoke();
            return;
        }

        Instance.ShowTreasureRewardPopupInternal(treasureIDs, title, onComplete);
    }

    /// <summary>
    /// 显示混合奖励弹窗(物品+宝物)
    /// </summary>
    /// <param name="itemRewards">物品奖励字典</param>
    /// <param name="treasureIDs">宝物ID列表</param>
    /// <param name="title">弹窗标题,默认为"恭喜获得"</param>
    /// <param name="onComplete">弹窗关闭后的回调</param>
    public static void ShowMixedRewards(Dictionary<int, int> itemRewards, List<string> treasureIDs, string title = "恭喜获得", System.Action onComplete = null)
    {
        Instance.ShowMixedRewardPopupInternal(itemRewards, treasureIDs, title, onComplete);
    }

    /// <summary>
    /// 内部方法 - 显示物品奖励弹窗
    /// </summary>
    private void ShowRewardPopupInternal(Dictionary<int, int> itemRewards, string title, System.Action onComplete)
    {
        if (rewardPopupPrefab == null)
        {
            Debug.LogError("[RewardPopupManager] 弹窗预制体未设置");
            onComplete?.Invoke();
            return;
        }

        // 查找Canvas
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[RewardPopupManager] 未找到Canvas");
            onComplete?.Invoke();
            return;
        }

        // 实例化弹窗
        GameObject popupObj = Instantiate(rewardPopupPrefab, canvas.transform);
        
        // 设置RectTransform填充整个Canvas（作为全屏覆盖层）
        RectTransform rectTransform = popupObj.GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            rectTransform.localScale = Vector3.one;
            rectTransform.localPosition = Vector3.zero;
        }
        
        var popup = popupObj.GetComponent<UI.UniversalRewardPopup>();

        if (popup == null)
        {
            Debug.LogError("[RewardPopupManager] UniversalRewardPopup组件未找到");
            Destroy(popupObj);
            onComplete?.Invoke();
            return;
        }

        // 准备奖励数据
        var rewards = new List<UI.UniversalRewardPopup.RewardData>();

        foreach (var itemReward in itemRewards)
        {
            int itemID = itemReward.Key;
            int quantity = itemReward.Value;

            // 获取物品配置
            var itemConfig = ConfigManager.Instance?.GetItemConfig(itemID);
            if (itemConfig != null)
            {
                rewards.Add(new UI.UniversalRewardPopup.RewardData
                {
                    itemName = itemConfig.Name,
                    quantity = quantity,
                    iconPath = itemConfig.IconPath,
                    displayName = itemConfig.DisplayName,
                    rarityString = itemConfig.Rarity,
                    isTreasure = false
                });

                Debug.Log($"[RewardPopupManager] 添加物品奖励: {itemConfig.DisplayName} x{quantity}");
            }
            else
            {
                Debug.LogWarning($"[RewardPopupManager] 未找到物品配置: ID={itemID}");
            }
        }

        // 显示弹窗
        if (rewards.Count > 0)
        {
            popup.ShowRewardPopup(title, rewards, onComplete);
            Debug.Log($"[RewardPopupManager] 显示奖励弹窗: {title}, 共{rewards.Count}个物品");
        }
        else
        {
            Debug.LogWarning("[RewardPopupManager] 没有有效的奖励数据");
            Destroy(popupObj);
            onComplete?.Invoke();
        }
    }

    /// <summary>
    /// 内部方法 - 显示宝物奖励弹窗
    /// </summary>
    private void ShowTreasureRewardPopupInternal(List<string> treasureIDs, string title, System.Action onComplete)
    {
        if (rewardPopupPrefab == null)
        {
            Debug.LogError("[RewardPopupManager] 弹窗预制体未设置");
            onComplete?.Invoke();
            return;
        }

        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[RewardPopupManager] 未找到Canvas");
            onComplete?.Invoke();
            return;
        }

        GameObject popupObj = Instantiate(rewardPopupPrefab, canvas.transform);
        
        // 设置RectTransform填充整个Canvas（作为全屏覆盖层）
        RectTransform rectTransform = popupObj.GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            rectTransform.localScale = Vector3.one;
            rectTransform.localPosition = Vector3.zero;
        }
        
        var popup = popupObj.GetComponent<UI.UniversalRewardPopup>();

        if (popup == null)
        {
            Debug.LogError("[RewardPopupManager] UniversalRewardPopup组件未找到");
            Destroy(popupObj);
            onComplete?.Invoke();
            return;
        }

        // 准备宝物奖励数据
        var rewards = new List<UI.UniversalRewardPopup.RewardData>();

        foreach (var treasureID in treasureIDs)
        {
            var treasureConfig = ConfigManager.Instance?.GetTreasureConfigByName(treasureID);
            if (treasureConfig != null)
            {
                rewards.Add(new UI.UniversalRewardPopup.RewardData
                {
                    itemName = treasureConfig.Name,
                    quantity = 1, // 宝物通常每次获得1个
                    iconPath = treasureConfig.IconPath,
                    displayName = treasureConfig.DisplayName,
                    rarityString = treasureConfig.Rarity,
                    isTreasure = true
                });

                Debug.Log($"[RewardPopupManager] 添加宝物奖励: {treasureConfig.DisplayName}");
            }
            else
            {
                Debug.LogWarning($"[RewardPopupManager] 未找到宝物配置: ID={treasureID}");
            }
        }

        if (rewards.Count > 0)
        {
            popup.ShowRewardPopup(title, rewards, onComplete);
            Debug.Log($"[RewardPopupManager] 显示宝物奖励弹窗: {title}, 共{rewards.Count}个宝物");
        }
        else
        {
            Debug.LogWarning("[RewardPopupManager] 没有有效的宝物奖励数据");
            Destroy(popupObj);
            onComplete?.Invoke();
        }
    }

    /// <summary>
    /// 内部方法 - 显示混合奖励弹窗
    /// </summary>
    private void ShowMixedRewardPopupInternal(Dictionary<int, int> itemRewards, List<string> treasureIDs, string title, System.Action onComplete)
    {
        if (rewardPopupPrefab == null)
        {
            Debug.LogError("[RewardPopupManager] 弹窗预制体未设置");
            onComplete?.Invoke();
            return;
        }

        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            Debug.LogError("[RewardPopupManager] 未找到Canvas");
            onComplete?.Invoke();
            return;
        }

        GameObject popupObj = Instantiate(rewardPopupPrefab, canvas.transform);
        
        // 设置RectTransform填充整个Canvas（作为全屏覆盖层）
        RectTransform rectTransform = popupObj.GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            rectTransform.localScale = Vector3.one;
            rectTransform.localPosition = Vector3.zero;
        }
        
        var popup = popupObj.GetComponent<UI.UniversalRewardPopup>();

        if (popup == null)
        {
            Debug.LogError("[RewardPopupManager] UniversalRewardPopup组件未找到");
            Destroy(popupObj);
            onComplete?.Invoke();
            return;
        }

        var rewards = new List<UI.UniversalRewardPopup.RewardData>();

        // 添加物品奖励
        if (itemRewards != null)
        {
            foreach (var itemReward in itemRewards)
            {
                int itemID = itemReward.Key;
                int quantity = itemReward.Value;

                var itemConfig = ConfigManager.Instance?.GetItemConfig(itemID);
                if (itemConfig != null)
                {
                    rewards.Add(new UI.UniversalRewardPopup.RewardData
                    {
                        itemName = itemConfig.Name,
                        quantity = quantity,
                        iconPath = itemConfig.IconPath,
                        displayName = itemConfig.DisplayName,
                        rarityString = itemConfig.Rarity,
                        isTreasure = false
                    });
                }
            }
        }

        // 添加宝物奖励
        if (treasureIDs != null)
        {
            foreach (var treasureID in treasureIDs)
            {
                var treasureConfig = ConfigManager.Instance?.GetTreasureConfigByName(treasureID);
                if (treasureConfig != null)
                {
                    rewards.Add(new UI.UniversalRewardPopup.RewardData
                    {
                        itemName = treasureConfig.Name,
                        quantity = 1,
                        iconPath = treasureConfig.IconPath,
                        displayName = treasureConfig.DisplayName,
                        rarityString = treasureConfig.Rarity,
                        isTreasure = true
                    });
                }
            }
        }

        if (rewards.Count > 0)
        {
            popup.ShowRewardPopup(title, rewards, onComplete);
            Debug.Log($"[RewardPopupManager] 显示混合奖励弹窗: {title}, 共{rewards.Count}个奖励");
        }
        else
        {
            Debug.LogWarning("[RewardPopupManager] 没有有效的奖励数据");
            Destroy(popupObj);
            onComplete?.Invoke();
        }
    }
}
