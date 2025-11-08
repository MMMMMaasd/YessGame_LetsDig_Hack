using UnityEngine;

public class GameConfigInitializer : MonoBehaviour
{
    void Awake()
    {
        // 确保GameConfigManager存在
        if (GameConfigManager.Instance == null)
        {
            GameObject gameConfigManager = new GameObject("GameConfigManager");
            gameConfigManager.AddComponent<GameConfigManager>();
            Debug.Log("GameConfigInitializer: 创建了GameConfigManager");
        }
        else
        {
            Debug.Log("GameConfigInitializer: GameConfigManager已存在");
        }
    }
} 