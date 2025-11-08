using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class GameConfigTest : MonoBehaviour
{
    [Header("PlayerID管理")]
    public TMP_InputField playerIDInput;
    public Button setPlayerIDButton;
    public TMP_Text currentPlayerIDText;
    
    void Start()
    {
        // 设置UI事件
        if (setPlayerIDButton != null)
            setPlayerIDButton.onClick.AddListener(SetPlayerID);
        
        // 延迟执行，确保所有管理器都已初始化
        Invoke("TestGameConfig", 2f);
    }
    
    public void SetPlayerID()
    {
        if (playerIDInput != null && !string.IsNullOrEmpty(playerIDInput.text))
        {
            string newPlayerID = playerIDInput.text.Trim();
            
            if (DigManager.Instance != null && DigManager.Instance.Player != null)
            {
                DigManager.Instance.Player.PlayerID = newPlayerID;
                DigManager.Instance.SavePlayerData();
                Debug.Log($"PlayerID已设置为: {newPlayerID}");
                
                // 更新显示
                UpdatePlayerIDDisplay();
            }
        }
    }
    
    public void UpdatePlayerIDDisplay()
    {
        if (currentPlayerIDText != null && DigManager.Instance != null && DigManager.Instance.Player != null)
        {
            currentPlayerIDText.text = $"当前PlayerID: {DigManager.Instance.Player.PlayerID}";
        }
    }
    
    void TestGameConfig()
    {
        Debug.Log("=== GameConfig测试开始 ===");
        
        if (GameConfigManager.Instance == null)
        {
            Debug.LogError("GameConfigManager.Instance为空！");
            return;
        }
        
        if (GameConfigManager.Instance.gameConfig == null)
        {
            Debug.LogError("GameConfig为空！");
            return;
        }
        
        var config = GameConfigManager.Instance.gameConfig;
        Debug.Log($"GameConfig测试结果:");
        Debug.Log($"- 初始金币: {config.initialGold}");
        Debug.Log($"- 初始体力: {config.initialStamina}");
        // 初始身价已移除，现在身价只基于宝物价值实时计算
        Debug.Log($"- 被动收入间隔: {config.passiveIncomeInterval}秒");
        Debug.Log($"- 幸运值阈值数量: {config.luckBonusThresholds.Count}");
        for (int i = 0; i < config.luckBonusThresholds.Count; i++)
        {
            var threshold = config.luckBonusThresholds[i];
            Debug.Log($"  - 阈值{i + 1}: {threshold.threshold} (概率提升: {threshold.bonus * 100:F1}%)");
        }
        Debug.Log($"- 聚宝盆初始容量: {config.treasureBowlInitialCapacity}");
        Debug.Log($"- 展台数量: {config.showcaseCount}");
        Debug.Log($"- 锄头格子数量: {config.pickaxeSlotCount}");
        
        if (DigManager.Instance != null)
        {
            Debug.Log($"DigManager测试结果:");
            Debug.Log($"- 玩家金币: {DigManager.Instance.Player.Gold}");
            Debug.Log($"- 玩家体力: {DigManager.Instance.Player.Stamina}");
            Debug.Log($"- 玩家身价: {NetWorthFormatter.FormatNetWorth(DigManager.Instance.Player.NetWorth)}");
            Debug.Log($"- 幸运值阈值数量: {DigManager.Instance.Player.LuckBonusThresholds.Count}");
            for (int i = 0; i < DigManager.Instance.Player.LuckBonusThresholds.Count; i++)
            {
                var threshold = DigManager.Instance.Player.LuckBonusThresholds[i];
                Debug.Log($"  - 阈值{i + 1}: {threshold.threshold} (概率提升: {threshold.bonus * 100:F1}%)");
            }
            Debug.Log($"- 聚宝盆容量: {DigManager.Instance.Player.TreasureBowlCapacity}");
            Debug.Log($"- 展台数量: {DigManager.Instance.Player.Showcases.Count}");
            Debug.Log($"- 锄头格子数量: {DigManager.Instance.Player.PickaxeSlots.Length}");
        }
        else
        {
            Debug.LogError("DigManager.Instance为空！");
        }
        
        Debug.Log("=== GameConfig测试结束 ===");
        
        // 测试地块等级配置
        TestLandGradeConfigs();
        
        // 更新PlayerID显示
        UpdatePlayerIDDisplay();
    }

    void TestLandGradeConfigs()
    {
        if (GameConfigManager.Instance == null)
        {
            Debug.LogError("GameConfigManager未找到！");
            return;
        }
        
        var config = GameConfigManager.Instance.gameConfig;
        if (config == null)
        {
            Debug.LogError("GameConfig未找到！");
            return;
        }
        
        Debug.Log("=== 测试地块等级配置 ===");
        
        // 测试所有等级的地块配置
        string[] landIDs = { "land_D", "land_C", "land_B", "land_A", "land_S", "land_SSS" };
        
        foreach (var landID in landIDs)
        {
            var landConfig = config.GetLandGradeConfig(landID);
            if (landConfig != null)
            {
                Debug.Log($"{landID}地块配置:");
                Debug.Log($"  尺寸: {landConfig.rows}x{landConfig.cols}");
                Debug.Log($"  价格: {landConfig.price}");
                Debug.Log($"  宝物数量上限: {landConfig.maxObjectCount}");
                Debug.Log($"  使用自定义布局: {landConfig.useCustomLayout}");
                
                if (landConfig.useCustomLayout)
                {
                    var customLayout = landConfig.GetCustomLayout();
                    if (customLayout != null)
                    {
                        Debug.Log($"  自定义布局尺寸: {customLayout.GetLength(0)}x{customLayout.GetLength(1)}");
                        // 显示前几个格子的值作为示例
                        string sampleValues = "";
                        for (int i = 0; i < Mathf.Min(3, customLayout.GetLength(0)); i++)
                        {
                            for (int j = 0; j < Mathf.Min(3, customLayout.GetLength(1)); j++)
                            {
                                sampleValues += customLayout[i, j] + " ";
                            }
                        }
                        Debug.Log($"  示例格子值: {sampleValues}");
                    }
                }
                else
                {
                    // 测试默认布局生成
                    var defaultLayout = TreasureLand.GenerateGridLayout(landID);
                    Debug.Log($"  默认布局尺寸: {defaultLayout.GetLength(0)}x{defaultLayout.GetLength(1)}");
                    // 显示前几个格子的值作为示例
                    string sampleValues = "";
                    for (int i = 0; i < Mathf.Min(3, defaultLayout.GetLength(0)); i++)
                    {
                        for (int j = 0; j < Mathf.Min(3, defaultLayout.GetLength(1)); j++)
                        {
                            sampleValues += defaultLayout[i, j] + " ";
                        }
                    }
                    Debug.Log($"  示例格子值: {sampleValues}");
                }
            }
            else
            {
                Debug.LogWarning($"{landID}级地块配置未找到！");
            }
            Debug.Log("---");
        }
        
        Debug.Log("=== 测试完成 ===");
    }
}
 