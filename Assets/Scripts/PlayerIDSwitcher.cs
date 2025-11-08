using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerIDSwitcher : MonoBehaviour
{
    [Header("UI组件")]
    public TMP_InputField playerIDInput;
    public Button switchButton;
    public TMP_Text currentPlayerIDText;
    public Button clearDataButton;
    
    [Header("预设PlayerID")]
    public string[] presetPlayerIDs = { "test_player_001", "test_player_002", "test_player_003" };
    
    void Start()
    {
        // 设置UI事件
        if (switchButton != null)
            switchButton.onClick.AddListener(SwitchPlayerID);
        
        if (clearDataButton != null)
            clearDataButton.onClick.AddListener(ClearCurrentPlayerData);
        
        // 显示当前PlayerID
        UpdatePlayerIDDisplay();
        
        // 设置默认值到输入框
        if (playerIDInput != null)
            playerIDInput.text = "test_player_001";
    }
    
    public void SwitchPlayerID()
    {
        if (playerIDInput != null && !string.IsNullOrEmpty(playerIDInput.text))
        {
            string newPlayerID = playerIDInput.text.Trim();
            
            if (DigManager.Instance != null && DigManager.Instance.Player != null)
            {
                // 保存当前数据
                DigManager.Instance.SavePlayerData();
                
                // 切换到新的PlayerID
                DigManager.Instance.Player.PlayerID = newPlayerID;
                
                // 检查是否是已有存档
                PlayerData loaded = PlayerDataStorage.Load(newPlayerID);
                if (loaded != null && loaded.PlayerID == newPlayerID)
                {
                    // 老玩家：加载存档数据
                    DigManager.Instance.Player = loaded;
                    Debug.Log($"加载已有存档: {newPlayerID}, Gold={loaded.Gold:N0}");
                }
                else
                {
                    Debug.Log($"新玩家ID: {newPlayerID}");
                    
                    // 调用遗留逻辑处理初始化
                    DigManager.Instance.InitOrLoadPlayerDataLegacy();
                    
                    // 最后用CSV设置金币
                    DigManager.Instance.Player.InitializeWithConfig();
                    Debug.Log($"新玩家金币设置完成: {newPlayerID}, Gold={DigManager.Instance.Player.Gold:N0}");
                    
                    // ⭐ 立即保存新玩家数据
                    DigManager.Instance.SavePlayerData();
                    Debug.Log($"新玩家数据已保存: {newPlayerID}");
                }
                
                Debug.Log($"已切换到PlayerID: {newPlayerID}");
                
                // 更新显示
                UpdatePlayerIDDisplay();
                
                // 通知UI更新
                DigManager.Instance.NotifyPlayerDataChanged();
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
    
    public void ClearCurrentPlayerData()
    {
        if (DigManager.Instance != null)
        {
            DigManager.Instance.ClearPlayerData();
            Debug.Log($"已清空PlayerID {DigManager.Instance.Player.PlayerID} 的数据");
            UpdatePlayerIDDisplay();
        }
    }
    
    // 快速切换到预设PlayerID
    public void SwitchToPreset(int index)
    {
        if (index >= 0 && index < presetPlayerIDs.Length)
        {
            if (playerIDInput != null)
            {
                playerIDInput.text = presetPlayerIDs[index];
                SwitchPlayerID();
            }
        }
    }
    
    // 清空所有存档数据（用于完全重置）
    [ContextMenu("清空所有存档")]
    public void ClearAllPlayerData()
    {
        foreach (string presetID in presetPlayerIDs)
        {
            PlayerDataStorage.Clear(presetID);
        }
        Debug.Log("已清空所有预设PlayerID的存档数据");
    }
} 