using UnityEngine;

/// <summary>
/// 金币速度计算管理器
/// 负责每秒计算并发放金币
/// </summary>
public class GoldSpeedCalculateManager : MonoBehaviour
{
    public static GoldSpeedCalculateManager Instance { get; private set; }
    
    private float updateTimer = 0f;
    private const float UPDATE_INTERVAL = 5f; // 每秒更新一次
   
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    private void Update()
    {
        if (DigManager.Instance == null || DigManager.Instance.Player == null)
            return;
        
        updateTimer += Time.deltaTime;
        
        if (updateTimer >= UPDATE_INTERVAL)
        {
            ProcessGoldIncome();
            updateTimer = 0f;
        }
    }
    
    /// <summary>
    /// 处理金币收入（每秒）
    /// </summary>
    private void ProcessGoldIncome()
    {
        var player = DigManager.Instance.Player;
        
        // 计算每秒总收入
        float incomePerSecond = TreasureMathSystem_GoldSpeed.CalculatePlayerTotalIncome(player);
        
        if (incomePerSecond > 0f)
        {
            long goldToAdd = Mathf.RoundToInt(incomePerSecond);
            DigManager.Instance.AddGold(goldToAdd);
            
            // Debug日志（可选）
            // Debug.Log($"[GoldSpeedCalculateManager] +{goldToAdd}金币/秒");
        }
    }
    
    /// <summary>
    /// 获取当前每秒收入（用于UI显示）
    /// </summary>
    public float GetCurrentIncomePerSecond()
    {
        if (DigManager.Instance == null || DigManager.Instance.Player == null)
            return 0f;
        
        return TreasureMathSystem_GoldSpeed.CalculatePlayerTotalIncome(DigManager.Instance.Player);
    }
}
