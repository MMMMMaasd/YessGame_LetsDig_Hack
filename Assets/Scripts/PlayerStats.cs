using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// ⚠️ 注意：此脚本已过时，推荐使用新的 GenericStatsDisplay 组件！
/// 
/// GenericStatsDisplay 是一个更加灵活和解耦的UI显示系统：
/// - 支持任意组合显示各种玩家数据
/// - 通过Inspector配置，无需修改代码
/// - 统一的数据计算逻辑
/// - 更容易维护和扩展
/// 
/// 使用方法：
/// 1. 在UI对象上添加 GenericStatsDisplay 组件
/// 2. 在 Display Items 列表中添加要显示的数据项
/// 3. 为每个数据项配置：
///    - Stat Type: 选择要显示的数据类型（如 TotalIncomePerSecond, YardProsperity 等）
///    - Text Component: 拖入对应的 TextMeshProUGUI 组件
///    - Prefix: 显示前缀（如 "金币速度: "）
///    - Suffix: 显示后缀（如 "/秒"）
///    - Use Number Format: 是否使用格式化（1000 -> 1K）
/// 
/// 示例配置：
/// - 每秒总赚金: Type=TotalIncomePerSecond, Prefix="", Suffix="/秒"
/// - 院子繁荣度: Type=YardProsperity, Prefix="繁荣度: ", Suffix=""
/// - 院子倍率: Type=YardMultiplier, Prefix="倍率: ", Suffix=""
/// 
/// 此脚本（PlayerStats）仅为向后兼容保留，新UI请使用 GenericStatsDisplay
/// </summary>
public class PlayerStats : MonoBehaviour, IUIRefreshable
{
    [Header("UI组件")]
    public TextMeshProUGUI staminaText;
    public TextMeshProUGUI goldText; // 可选：显示当前金币
    
    [Header("院子访客系统显示")]
    public TextMeshProUGUI visitorCountText;   // 访客数量（当前/上限）
    public TextMeshProUGUI attractionText;     // 吸引力
    public TextMeshProUGUI ticketPriceText;    // 门票价钱（每访客收益）
    public TextMeshProUGUI goldPerSecondText;  // 每秒金币收入速度
    
    [Header("显示设置")]
    public bool showCurrentGold = true;
    public bool showStamina = true;
    public bool showVisitorCount = true;
    public bool showAttraction = true;
    public bool showTicketPrice = true;
    public bool showGoldPerSecond = true;
    
    [Header("更新频率")]
    public float updateInterval = 1.0f; // 每秒更新一次
    
    #pragma warning disable 0414
    private float updateTimer = 0f;
    #pragma warning restore 0414
    private PersonalYardDecorDatabase yardDb;
    private PersonalEquipDatabase equipDb;
    
    void Start()
    {
        // 加载数据库
        yardDb = Resources.Load<PersonalYardDecorDatabase>("Data/PersonalYardDecorDatabase");
        equipDb = Resources.Load<PersonalEquipDatabase>("Data/PersonalEquipDatabase");
        
        if (yardDb == null)
        {
            Debug.LogWarning("PlayerStats: 无法加载PersonalYardDecorDatabase");
        }
        
        if (equipDb == null)
        {
            Debug.LogWarning("PlayerStats: 无法加载PersonalEquipDatabase");
        }
        
        // 等待DigManager和UIRefreshManager初始化后再注册
        StartCoroutine(InitializeAfterManagers());
    }
    
    private System.Collections.IEnumerator InitializeAfterManagers()
    {
        Debug.Log("[PlayerStats] 🚀 开始初始化协程...");
        
        // 等待DigManager实例存在
        while (DigManager.Instance == null)
        {
            yield return null;
        }
        Debug.Log("[PlayerStats] ✅ DigManager.Instance已就绪");
        
        // 等待Player数据加载
        while (DigManager.Instance.Player == null)
        {
            yield return null;
        }
        Debug.Log("[PlayerStats] ✅ Player数据已加载");
        
        // 等待UIRefreshManager创建
        while (UIRefreshManager.Instance == null)
        {
            yield return null;
        }
        Debug.Log("[PlayerStats] ✅ UIRefreshManager已就绪");
        
        // 注册到UI刷新管理器
        UIRefreshManager.Instance.RegisterUI(this);
        Debug.Log("[PlayerStats] ✅ 已注册到UIRefreshManager");
        
        // 初始更新
        Debug.Log("[PlayerStats] 🔄 执行初始更新...");
        UpdateStats();
    }
    
    void OnDestroy()
    {
        // 注销UI刷新管理器
        if (UIRefreshManager.Instance != null)
        {
            UIRefreshManager.Instance.UnregisterUI(this);
        }
    }
    
    // Update方法已移除 - 现在由UIRefreshManager统一管理UI刷新
    
    /// <summary>
    /// 实现IUIRefreshable接口 - 由UIRefreshManager调用
    /// </summary>
    public void RefreshUI()
    {
        UpdateStats();
    }
    
    void UpdateStats()
    {
        // 🎯 检查DigManager是否存在
        if (DigManager.Instance == null)
        {
            Debug.LogWarning("[PlayerStats] ⚠️ DigManager.Instance为空");
            SetDefaultTexts();
            return;
        }
        
        if (DigManager.Instance.Player == null)
        {
            Debug.LogWarning("[PlayerStats] ⚠️ DigManager.Instance.Player为空");
            SetDefaultTexts();
            return;
        }
        
        var player = DigManager.Instance.Player;
        Debug.Log($"[PlayerStats] ✅ 开始更新统计信息");
        
        // 更新体力显示
        if (showStamina && staminaText != null)
        {
            int currentStamina = player.GetTotalStamina(equipDb);
            staminaText.text = $"体力: {currentStamina}";
        }
        
        // 🎯 更新访客数量显示（当前/上限）
        if (showVisitorCount && visitorCountText != null)
        {
            if (YardSystem.YardVisitorManager.Instance != null)
            {
                int currentCount = YardSystem.YardVisitorManager.Instance.GetCurrentVisitorCount();
                int maxCount = YardSystem.YardVisitorManager.Instance.GetMaxVisitorCount();
                visitorCountText.text = $"访客 {currentCount}/{maxCount}";
                Debug.Log($"[PlayerStats] 📊 访客数量: {currentCount}/{maxCount}");
            }
            else
            {
                visitorCountText.text = "访客 --/--";
                Debug.LogWarning("[PlayerStats] ⚠️ YardVisitorManager.Instance为空");
            }
        }
        
        // 🎯 更新吸引力显示
        if (showAttraction && attractionText != null)
        {
            float attraction = player.GetTotalAttraction();
            attractionText.text = $"吸引力: {attraction:F0}";
            Debug.Log($"[PlayerStats] 📊 吸引力: {attraction:F0}");
        }
        
        // 🎯 更新门票价钱显示（每访客收益）
        if (showTicketPrice && ticketPriceText != null)
        {
            float ticketPrice = CalculateIncomePerVisitor(player);
            if (ticketPrice > 0f)
            {
                string formattedPrice = FormatIncome(ticketPrice);
                ticketPriceText.text = $"门票: {formattedPrice}";
                Debug.Log($"[PlayerStats] 💰 门票价钱: {formattedPrice}");
            }
            else
            {
                ticketPriceText.text = "门票: 0";
            }
        }
        
        // 🎯 更新每秒金币收入显示
        if (showGoldPerSecond && goldPerSecondText != null)
        {
            float goldPerSecond = CalculateGoldPerSecond(player);
            if (goldPerSecond > 0f)
            {
                string formattedGPS = FormatIncome(goldPerSecond);
                goldPerSecondText.text = $"{formattedGPS}/秒";
                Debug.Log($"[PlayerStats] 💰 每秒金币: {formattedGPS}");
            }
            else
            {
                goldPerSecondText.text = "0/秒";
            }
        }
        
        // 更新当前金币显示（可选）
        if (showCurrentGold && goldText != null)
        {
            goldText.text = $"{FormatNumber(player.Gold)}";
        }
    }
    
    /// <summary>
    /// 🎯 计算每访客收益（暂时保留，未来可能移除）
    /// 注意：新系统不再使用访客模式
    /// </summary>
    private float CalculateIncomePerVisitor(PlayerData player)
    {
        // 返回0，因为新系统不使用访客
        return 0f;
    }
    
    /// <summary>
    /// 🎯 计算每秒金币收入（增量游戏改革）
    /// 🔥 新系统：直接从GoldSpeedCalculateManager获取
    /// </summary>
    private float CalculateGoldPerSecond(PlayerData player)
    {
        // 使用新的金币速度计算管理器
        if (GoldSpeedCalculateManager.Instance != null)
        {
            return GoldSpeedCalculateManager.Instance.GetCurrentIncomePerSecond();
        }
        
        // Fallback：如果Manager未初始化，直接计算
        return TreasureMathSystem_GoldSpeed.CalculatePlayerTotalIncome(player);
    }
    
    /// <summary>
    /// 🎯 格式化收益数字
    /// </summary>
    private string FormatIncome(float income)
    {
        return TreasureMathSystem_Value.FormatNumber(income);
    }
    
    /// <summary>
    /// 获取当前spawn间隔
    /// </summary>
    private float GetVisitorSpawnInterval()
    {
        if (YardSystem.YardVisitorManager.Instance != null)
        {
            return YardSystem.YardVisitorManager.Instance.GetCurrentSpawnInterval();
        }
        
        return 5f; // Fallback：使用基础间隔5秒
    }
    /// <summary>
    /// 格式化数字显示
    /// </summary>
    private string FormatNumber(int number)
    {
        return TreasureMathSystem_Value.FormatNumber((long)number);
    }
    
    private string FormatNumber(long number)
    {
        return TreasureMathSystem_Value.FormatNumber(number);
    }
    
    /// <summary>
    /// 设置默认文本（当数据不可用时）
    /// </summary>
    private void SetDefaultTexts()
    {
        if (staminaText != null) staminaText.text = "体力: --";
        if (visitorCountText != null) visitorCountText.text = "访客 --/--";
        if (attractionText != null) attractionText.text = "吸引力: --";
        if (ticketPriceText != null) ticketPriceText.text = "门票: --";
        if (goldPerSecondText != null) goldPerSecondText.text = "金币/秒: --";
        if (goldText != null) goldText.text = "金币: --";
    }
    
    /// <summary>
    /// 手动刷新统计信息
    /// </summary>
    public void RefreshStats()
    {
        UpdateStats();
    }
    
    /// <summary>
    /// 获取详细的统计信息（用于调试或其他用途）
    /// </summary>
    public void LogDetailedStats()
    {
        if (DigManager.Instance == null || DigManager.Instance.Player == null)
        {
            Debug.Log("PlayerStats: 玩家数据不可用");
            return;
        }
        
        var player = DigManager.Instance.Player;
        int stamina = player.GetTotalStamina(equipDb);
        float goldPerSecond = CalculateGoldPerSecond(player);
        
        Debug.Log($"=== 玩家统计信息 ===");
        Debug.Log($"体力: {stamina}");
        Debug.Log($"每秒金币: {goldPerSecond:F2}");
        Debug.Log($"当前金币: {player.Gold}");
        
        // 显示展示宝物详情
        if (player.Showcases != null)
        {
            Debug.Log($"展示宝物数量: {player.Showcases.Count}");
            for (int i = 0; i < player.Showcases.Count; i++)
            {
                var treasure = player.Showcases[i];
                if (treasure != null && treasure.Template != null)
                {
                    /*float income = TreasureValueSystem_Improved.CalculateIncomePerVisitor(
                        treasure.Template.PassiveIncome,
                        treasure.Level,
                        treasure.Quality,
                        treasure.Star,
                        treasure.GetCurrentRarity()
                    );
                    Debug.Log($"  - 宝物{i}: {treasure.Template.treasureName} (Lv{treasure.Level}) - 每访客收入: {income:F1}");*/
                }
            }
        }
    }
    
    /// <summary>
    /// 设置更新频率
    /// </summary>
    public void SetUpdateInterval(float interval)
    {
        updateInterval = Mathf.Max(0.1f, interval);
    }
}
