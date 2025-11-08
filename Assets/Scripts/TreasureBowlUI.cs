using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class TreasureBowlUI : MonoBehaviour
{
    [Header("聚宝盆按钮")]
    public Button treasureBowlButton;
    public TMP_Text treasureBowlText;
    
    [Header("聚宝盆弹窗")]
    public GameObject treasureBowlPanel;
    public TMP_Text currentGoldText;
    public TMP_Text capacityText;
    public TMP_Text upgradeCostText;
    public Button collectButton;
    public Button upgradeButton;
    public Button closeButton;
    
    private void Start()
    {
        // 设置按钮事件
        if (treasureBowlButton != null)
            treasureBowlButton.onClick.AddListener(OnTreasureBowlClick);
            
        if (collectButton != null)
            collectButton.onClick.AddListener(OnCollectClick);
            
        if (upgradeButton != null)
            upgradeButton.onClick.AddListener(OnUpgradeClick);
            
        if (closeButton != null)
            closeButton.onClick.AddListener(OnCloseClick);
            
        // 初始化UI
        UpdateTreasureBowlDisplay();
        
        // 检查聚宝盆初始化
        CheckTreasureBowlInitialization();
    }
    
    private void CheckTreasureBowlInitialization()
    {
        if (DigManager.Instance != null && DigManager.Instance.Player != null)
        {
            var player = DigManager.Instance.Player;
            Debug.Log($"聚宝盆初始化检查 - 当前容量:{player.TreasureBowlCapacity}, 当前金币:{player.TreasureBowlGold}");
            
            if (GameConfigManager.Instance != null && GameConfigManager.Instance.gameConfig != null)
            {
                var config = GameConfigManager.Instance.gameConfig;
                Debug.Log($"GameConfig聚宝盆设置 - 初始容量:{config.treasureBowlInitialCapacity}, 升级费用:{config.treasureBowlUpgradeCost}, 每级增加:{config.treasureBowlCapacityIncrease}");
                
                if (player.TreasureBowlCapacity != config.treasureBowlInitialCapacity)
                {
                    Debug.LogWarning($"聚宝盆容量不匹配！期望:{config.treasureBowlInitialCapacity}, 实际:{player.TreasureBowlCapacity}");
                }
                else
                {
                    Debug.Log("聚宝盆容量设置正确！");
                }
            }
        }
    }
    
    private void Update()
    {
        // 实时更新聚宝盆显示
        UpdateTreasureBowlDisplay();
    }
    
    public void OnTreasureBowlClick()
    {
        ShowTreasureBowlPanel();
    }
    
    public void ShowTreasureBowlPanel()
    {
        if (treasureBowlPanel != null)
        {
            treasureBowlPanel.SetActive(true);
            UpdatePanelInfo();
        }
    }
    
    public void OnCollectClick()
    {
        if (DigManager.Instance != null)
        {
            long collected = DigManager.Instance.Player.CollectTreasureBowl();
            DigManager.Instance.AddGold(collected);
            DigManager.Instance.SavePlayerData();
            Debug.Log($"收集聚宝盆金币：{collected}");
            UpdatePanelInfo();
        }
    }
    
    public void OnUpgradeClick()
    {
        if (DigManager.Instance != null)
        {
            if (DigManager.Instance.Player.CanUpgradeTreasureBowl())
            {
                DigManager.Instance.Player.UpgradeTreasureBowl();
                DigManager.Instance.SavePlayerData();
                Debug.Log($"升级聚宝盆容量到：{DigManager.Instance.Player.TreasureBowlCapacity}");
                UpdatePanelInfo();
            }
            else
            {
                Debug.Log("金币不足，无法升级聚宝盆");
            }
        }
    }
    
    public void OnCloseClick()
    {
        if (treasureBowlPanel != null)
        {
            treasureBowlPanel.SetActive(false);
        }
    }
    
    private void UpdateTreasureBowlDisplay()
    {
        if (DigManager.Instance == null || DigManager.Instance.Player == null) return;
        
        var player = DigManager.Instance.Player;
        
        // 更新聚宝盆按钮显示
        if (treasureBowlText != null)
        {
            treasureBowlText.text = $"{player.TreasureBowlGold}/{player.TreasureBowlCapacity}";
        }
        
        // 添加调试信息
        if (GameConfigManager.Instance != null && GameConfigManager.Instance.gameConfig != null)
        {
            var config = GameConfigManager.Instance.gameConfig;
            // Debug.Log($"聚宝盆联动检查 - GameConfig初始容量:{config.treasureBowlInitialCapacity}, 当前容量:{player.TreasureBowlCapacity}, 当前金币:{player.TreasureBowlGold}");
        }
    }
    
    private void UpdatePanelInfo()
    {
        if (DigManager.Instance == null || DigManager.Instance.Player == null) return;
        
        var player = DigManager.Instance.Player;
        
        // 更新当前金币显示
        if (currentGoldText != null)
        {
            currentGoldText.text = $"当前金币：{player.TreasureBowlGold}";
        }
        
        // 更新容量显示
        if (capacityText != null)
        {
            capacityText.text = $"容量上限：{player.TreasureBowlCapacity}";
        }
        
        // 更新升级费用显示
        if (upgradeCostText != null)
        {
            long upgradeCost = player.GetUpgradeCost();
            upgradeCostText.text = $"下一级升级费用：{upgradeCost} 金币";
            
            // 添加升级费用计算调试信息
            if (GameConfigManager.Instance != null && GameConfigManager.Instance.gameConfig != null)
            {
                var config = GameConfigManager.Instance.gameConfig;
                int currentLevel = (int)((player.TreasureBowlCapacity - config.treasureBowlInitialCapacity) / config.treasureBowlCapacityIncrease + 1);
                Debug.Log($"聚宝盆升级费用计算 - 当前容量:{player.TreasureBowlCapacity}, 初始容量:{config.treasureBowlInitialCapacity}, 每级增加:{config.treasureBowlCapacityIncrease}, 当前等级:{currentLevel}, 基础费用:{config.treasureBowlUpgradeCost}, 最终费用:{upgradeCost}");
            }
        }
        
        // 更新按钮状态
        if (collectButton != null)
        {
            collectButton.interactable = player.TreasureBowlGold > 0;
        }
        
        if (upgradeButton != null)
        {
            upgradeButton.interactable = player.CanUpgradeTreasureBowl();
        }
    }
} 