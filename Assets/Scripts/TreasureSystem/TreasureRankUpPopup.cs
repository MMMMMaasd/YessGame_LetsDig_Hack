using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using ItemSystem;

/// <summary>
/// 宝物升阶弹窗
/// </summary>
public class TreasureRankUpPopup : MonoBehaviour
{
    [Header("UI引用")]
    public TextMeshProUGUI titleText;
    public Image treasureImage;
    public TextMeshProUGUI currentRarityText;
    public TextMeshProUGUI targetRarityText;
    public TextMeshProUGUI multiplierChangeText;
    public TextMeshProUGUI qualityChangeText;
    public Image rankUpItemImage;
    public TextMeshProUGUI rankUpItemCountText;
    public Button rankUpButton;
    public Button closeButton;

    private TreasureInstance _currentTreasure;
    private TreasureRarity _targetRarity;
    private int _requiredItemID;
    private int _requiredItemCount;

    private void Awake()
    {
        if (rankUpButton != null)
            rankUpButton.onClick.AddListener(OnRankUpClicked);
        
        if (closeButton != null)
            closeButton.onClick.AddListener(OnCloseClicked);
    }

    /// <summary>
    /// 显示升阶界面
    /// </summary>
    public void Show(TreasureInstance treasure)
    {
        if (treasure == null || treasure.Template == null)
        {
            Debug.LogError("[TreasureRankUpPopup] 宝物数据为空！");
            return;
        }

        _currentTreasure = treasure;
        
        // 检查是否可以升阶
        if (!CanRankUp(treasure, out _targetRarity))
        {
            Debug.LogWarning($"[TreasureRankUpPopup] 宝物{treasure.Template.treasureName}无法升阶（已达最高品阶或不符合条件）");
            return;
        }

        // 获取升阶道具信息（从配置读取）
        _requiredItemID = treasure.GetRankUpItemID();
        _requiredItemCount = treasure.GetRankUpItemCount();

        // 刷新UI
        RefreshUI();
        
        gameObject.SetActive(true);
    }

    /// <summary>
    /// 检查是否可以升阶
    /// </summary>
    private bool CanRankUp(TreasureInstance treasure, out TreasureRarity targetRarity)
    {
        // 🔧 使用当前实际稀有度（考虑升阶）
        TreasureRarity currentRarity = treasure.GetCurrentRarity();
        targetRarity = currentRarity;
        
        // 检查是否已是最高品阶
        if (currentRarity == TreasureRarity.至宝)
        {
            return false;
        }

        // 计算目标品阶（确保不跳阶，只能升到下一个品阶）
        targetRarity = (TreasureRarity)((int)currentRarity + 1);
        return true;
    }


    /// <summary>
    /// 刷新UI显示
    /// </summary>
    private void RefreshUI()
    {
        if (_currentTreasure == null) return;

        // 标题
        if (titleText != null)
            titleText.text = $"{_currentTreasure.Template.treasureName} - 品阶升阶";

        // 宝物图标
        if (treasureImage != null && _currentTreasure.Template != null)
        {
            // 使用Template的FullSprite（已经是Sprite对象）
            if (_currentTreasure.Template.FullSprite != null)
            {
                treasureImage.sprite = _currentTreasure.Template.FullSprite;
            }
            else
            {
                Debug.LogWarning($"[TreasureRankUpPopup] 宝物 {_currentTreasure.Template.treasureName} 没有FullSprite");
            }
        }

        // 当前稀有度（使用实际稀有度）
        if (currentRarityText != null)
            currentRarityText.text = _currentTreasure.GetCurrentRarity().ToString();

        // 目标稀有度
        if (targetRarityText != null)
            targetRarityText.text = _targetRarity.ToString();

        // 品质提升乘数变化（使用实际稀有度）
        float currentMultiplier = GetEssenceMultiplier(_currentTreasure.GetCurrentRarity());
        float targetMultiplier = GetEssenceMultiplier(_targetRarity);
        if (multiplierChangeText != null)
            multiplierChangeText.text = $"品质提升乘数：{currentMultiplier:F1} → {targetMultiplier:F1}";

        // 最终品质变化
        int currentQuality = _currentTreasure.Quality;
        int targetQuality = CalculateQualityAfterRankUp();
        if (qualityChangeText != null)
            qualityChangeText.text = $"最终品质变化：{currentQuality} → {targetQuality}";

        // 升阶道具
        if (rankUpItemImage != null && _requiredItemID > 0)
        {
            var itemConfig = ItemManager.Instance?.GetItemConfig(_requiredItemID);
            if (itemConfig != null && !string.IsNullOrEmpty(itemConfig.IconPath))
            {
                // 使用Addressables加载道具图标
                LoadItemIcon(itemConfig.IconPath, rankUpItemImage);
            }
            else
            {
                Debug.LogWarning($"[TreasureRankUpPopup] 道具ID {_requiredItemID} 的IconPath为空");
            }
        }

        // 道具数量
        if (rankUpItemCountText != null)
        {
            int currentCount = ItemManager.Instance?.GetItemAmount(_requiredItemID) ?? 0;
            rankUpItemCountText.text = $"{currentCount}/{_requiredItemCount}";
            
            // 根据是否足够改变颜色
            if (currentCount >= _requiredItemCount)
                rankUpItemCountText.color = Color.green;
            else
                rankUpItemCountText.color = Color.red;
        }

        // 升阶按钮状态
        if (rankUpButton != null)
        {
            bool canAfford = CanAffordRankUp();
            rankUpButton.interactable = canAfford;
        }
    }

    /// <summary>
    /// 获取稀有度对应的淬灵髓液效率
    /// </summary>
    private float GetEssenceMultiplier(TreasureRarity rarity)
    {
        string key = $"essenceMultiplier_{rarity}";
        return GetMasterParam(key, "QualitySystem", 1.0f);
    }

    /// <summary>
    /// 从MasterParams获取参数
    /// </summary>
    private float GetMasterParam(string key, string category, float defaultValue)
    {
        string jsonPath = System.IO.Path.Combine(Application.streamingAssetsPath, "Config", "MasterParams.json");
        if (System.IO.File.Exists(jsonPath))
        {
            string jsonText = System.IO.File.ReadAllText(jsonPath);
            string wrappedJson = "{\"items\":" + jsonText + "}";
            var wrapper = JsonUtility.FromJson<MasterParamsWrapper>(wrappedJson);
            
            if (wrapper != null && wrapper.items != null)
            {
                foreach (var param in wrapper.items)
                {
                    if (param.Category == category && param.ParamKey == key)
                    {
                        return param.ParamValue;
                    }
                }
            }
        }
        
        return defaultValue;
    }

    /// <summary>
    /// 计算升阶后的品质
    /// </summary>
    private int CalculateQualityAfterRankUp()
    {
        if (_currentTreasure == null) return 0;

        float targetMultiplier = GetEssenceMultiplier(_targetRarity);
        
        int newQuality = _currentTreasure.BaseQuality + 
                        Mathf.RoundToInt(_currentTreasure.QualityFromEssence * targetMultiplier) +
                        Mathf.RoundToInt(_currentTreasure.QualityFromMethod1 * 1.0f) +
                        Mathf.RoundToInt(_currentTreasure.QualityFromMethod2 * 1.0f);
        
        return Mathf.Max(1, newQuality);
    }

    /// <summary>
    /// 检查是否有足够的道具
    /// </summary>
    private bool CanAffordRankUp()
    {
        int currentCount = ItemManager.Instance?.GetItemAmount(_requiredItemID) ?? 0;
        return currentCount >= _requiredItemCount;
    }

    /// <summary>
    /// 升阶按钮点击
    /// </summary>
    private void OnRankUpClicked()
    {
        if (_currentTreasure == null)
        {
            Debug.LogError("[TreasureRankUpPopup] 宝物数据为空！");
            return;
        }

        if (!CanAffordRankUp())
        {
            Debug.LogWarning("[TreasureRankUpPopup] 道具不足，无法升阶！");
            // TODO: 显示提示弹窗
            return;
        }

        // 消耗道具
        bool consumed = ItemManager.Instance?.RemoveItem(_requiredItemID, _requiredItemCount, false) ?? false;
        if (!consumed)
        {
            Debug.LogError("[TreasureRankUpPopup] 消耗道具失败！");
            return;
        }

        // 执行升阶
        TreasureRarity oldRarity = _currentTreasure.GetCurrentRarity();
        bool success = _currentTreasure.TryRankUp(_targetRarity);
        if (success)
        {
            Debug.Log($"[TreasureRankUpPopup] ✅ 升阶成功！{_currentTreasure.Template.treasureName} 从 {oldRarity} 升至 {_targetRarity}");
            
            // 验证升阶是否生效
            Debug.Log($"[TreasureRankUpPopup] 验证：HasRankUp={_currentTreasure.HasRankUp}, CurrentRarity={_currentTreasure.CurrentRarity}");
            
            // TODO: 播放升阶特效和音效
            
            // 🔧 立即强制保存数据（多重保险）
            if (DigManager.Instance != null && DigManager.Instance.Player != null)
            {
                Debug.Log($"[TreasureRankUpPopup] 开始保存玩家数据...");
                
                // 方法1：通过DigManager保存
                DigManager.Instance.SavePlayerData();
                
                Debug.Log($"[TreasureRankUpPopup] ✅ 玩家数据已保存到: {Application.persistentDataPath}");
                Debug.Log($"[TreasureRankUpPopup] 宝物 {_currentTreasure.TreasureID} 升阶数据已持久化");
            }
            else
            {
                Debug.LogError("[TreasureRankUpPopup] ❌ DigManager或Player为空，无法保存数据！");
            }
            
            // 关闭弹窗
            OnCloseClicked();
            
            // 🔧 刷新宝物详情界面
            RefreshTreasureDetailUI();
        }
        else
        {
            Debug.LogError("[TreasureRankUpPopup] ❌ 升阶失败！");
            // 退还道具
            if (ItemManager.Instance != null)
                ItemManager.Instance.AddItem(_requiredItemID, _requiredItemCount);
        }
    }
    
    /// <summary>
    /// 刷新宝物详情界面
    /// </summary>
    private void RefreshTreasureDetailUI()
    {
        // 查找宝物详情界面的UI组件
        var detailUI = FindObjectOfType<TreasureSystem.TreasureDetailSceneUI>();
        if (detailUI != null)
        {
            // 触发刷新（通过重新加载数据）
            detailUI.SendMessage("LoadTreasureData", SendMessageOptions.DontRequireReceiver);
            Debug.Log("[TreasureRankUpPopup] 已通知详情界面刷新");
        }
    }

    /// <summary>
    /// 关闭按钮点击
    /// </summary>
    private void OnCloseClicked()
    {
        gameObject.SetActive(false);
        _currentTreasure = null;
    }

    /// <summary>
    /// 加载道具图标（使用Addressables）
    /// </summary>
    private void LoadItemIcon(string iconPath, Image targetImage)
    {
        if (string.IsNullOrEmpty(iconPath) || targetImage == null)
        {
            Debug.LogWarning($"[TreasureRankUpPopup] LoadItemIcon: iconPath或targetImage为空");
            return;
        }

        // 使用Addressables加载图标
        UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(iconPath).Completed += (handle) =>
        {
            if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
            {
                if (targetImage != null) // 确保组件还存在
                {
                    targetImage.sprite = handle.Result;
                    Debug.Log($"[TreasureRankUpPopup] ✅ 成功加载道具图标: {iconPath}");
                }
            }
            else
            {
                Debug.LogError($"[TreasureRankUpPopup] ❌ 加载道具图标失败: {iconPath}");
            }
        };
    }

    /// <summary>
    /// MasterParams包装类
    /// </summary>
    [System.Serializable]
    private class MasterParamsWrapper
    {
        public List<MasterParam> items;
    }

    [System.Serializable]
    private class MasterParam
    {
        public string Category;
        public string ParamKey;
        public float ParamValue;
        public string Description;
        public string Formula;
    }
}

