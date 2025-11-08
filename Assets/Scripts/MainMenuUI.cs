using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuUI : MonoBehaviour, IUIRefreshable
{

    public Button PickAxeButton;

    public TMP_Text goldText;
    public TMP_Text landDeedText;  // 地契数量text
    public TMP_Text IngotsText;   // 元宝数量text
    public TMP_Text staminaText; // 实时显示装备加成后体力
    public TMP_Text netWorthText; // 身价显示
    
    [Header("院子访客系统显示")]
    public TMP_Text visitorCountText; // 访客数量（当前/上限）
    public TMP_Text attractionText;   // 吸引力
    public TMP_Text ticketPriceText;  // 门票价钱（每访客收益）

    private PersonalEquipDatabase equipDb;
    private PersonalYardDecorDatabase yardDb;

    void Start()
    {
        equipDb = Resources.Load<PersonalEquipDatabase>("Data/PersonalEquipDatabase");
        yardDb = Resources.Load<PersonalYardDecorDatabase>("Data/PersonalYardDecorDatabase");

        DigManager.OnPlayerDataChanged += RefreshAll;
        
        // 等待DigManager初始化后再注册UI刷新管理器和刷新UI
        StartCoroutine(InitializeAfterDigManager());
    }
    
    private System.Collections.IEnumerator InitializeAfterDigManager()
    {
        // 等待DigManager实例存在
        while (DigManager.Instance == null)
        {
            yield return null;
        }
        
        // 等待Player数据加载
        while (DigManager.Instance.Player == null)
        {
            yield return null;
        }
        
        // 等待UIRefreshManager创建
        while (UIRefreshManager.Instance == null)
        {
            yield return null;
        }
        
        // 注册到UI刷新管理器
        UIRefreshManager.Instance.RegisterUI(this);
        
        Debug.Log("[MainMenuUI] DigManager和Player已初始化，开始刷新UI");
        RefreshAll();
    }

    void OnDestroy()
    {
        // 注销UI刷新管理器
        if (UIRefreshManager.Instance != null)
        {
            UIRefreshManager.Instance.UnregisterUI(this);
        }
        
        DigManager.OnPlayerDataChanged -= RefreshAll;
    }







    // Update方法已移除 - 现在由UIRefreshManager统一管理UI刷新

    public void RefreshAll()
    {
        RefreshGold();
        RefreshIngots();
        RefreshLandDeed();
        RefreshStamina();
        RefreshNetWorth();
        
        // 🆕 刷新院子访客系统显示
        RefreshVisitorCount();
        RefreshAttraction();
        RefreshTicketPrice();
    }
    
    void RefreshNetWorth()
    {
        if (netWorthText != null)
        {
            // 身价现在通过NetWorth属性实时计算，只基于宝物价值
            netWorthText.text = NetWorthFormatter.FormatNetWorthWithPrefix(DigManager.Instance.Player.NetWorth);
        }
    }

    void RefreshGold()
    {
        goldText.text = ItemSystem.NumberFormatter.FormatNumber(DigManager.Instance.Player.Gold);
    }

    void RefreshIngots()
    {
        IngotsText.text = ItemSystem.NumberFormatter.FormatNumber(DigManager.Instance.Player.Ingots);
    }
    
    void RefreshLandDeed()
    {
        int landDeedCount = ItemSystem.ItemManager.Instance?.GetItemAmount(1) ?? 0;
         landDeedText.text = $"{landDeedCount}";
    }

    void RefreshStamina()
    {
        if (staminaText != null && equipDb != null)
            staminaText.text = "体力： " + DigManager.Instance.Player.GetTotalStamina(equipDb);
    }

    /// <summary>
    /// 🆕 刷新访客数量显示（当前/上限）
    /// </summary>
    void RefreshVisitorCount()
    {
        if (visitorCountText == null) return;
        
        if (YardSystem.YardVisitorManager.Instance == null)
        {
            visitorCountText.text = "访客 --/--";
            return;
        }
        
        int currentCount = YardSystem.YardVisitorManager.Instance.GetCurrentVisitorCount();
        int maxCount = YardSystem.YardVisitorManager.Instance.GetMaxVisitorCount();
        visitorCountText.text = $"访客 {currentCount}/{maxCount}";
    }
    
    /// <summary>
    /// 🆕 刷新吸引力显示
    /// </summary>
    void RefreshAttraction()
    {
        if (attractionText == null) return;
        
        if (DigManager.Instance == null || DigManager.Instance.Player == null)
        {
            attractionText.text = "吸引力: --";
            return;
        }
        
        float attraction = DigManager.Instance.Player.GetTotalAttraction();
        attractionText.text = $"吸引力: {attraction:F0}";
    }
    
    /// <summary>
    /// 🆕 刷新门票价钱显示（每访客收益）
    /// </summary>
    void RefreshTicketPrice()
    {
        if (ticketPriceText == null) return;
        
        if (DigManager.Instance == null || DigManager.Instance.Player == null)
        {
            ticketPriceText.text = "门票: --";
            return;
        }
        
        // 🎯 计算每访客收益（门票价钱）
        float ticketPrice = CalculateIncomePerVisitor();
        
        if (ticketPrice <= 0f)
        {
            ticketPriceText.text = "门票: 0";
            return;
        }
        
        // 🎯 格式化显示
        string formattedPrice = FormatIncome(ticketPrice);
        ticketPriceText.text = $"门票: {formattedPrice}";
    }
    
    /// <summary>
    /// 🆕 计算每访客收益（所有展台宝物 + 吸引力加成）
    /// 🆕 已统一到TreasureValueSystem_Improved
    /// </summary>
    private float CalculateIncomePerVisitor()
    {
        // 🆕 使用统一方法计算最终收益（包含吸引力加成）
        return 0f; // 新系统不使用访客模式
    }
    
    /// <summary>
    /// 🆕 格式化收益数字
    /// 🆕 已统一到TreasureValueSystem_Improved
    /// </summary>
    private string FormatIncome(float income)
    {
        return TreasureMathSystem_Value.FormatNumber(income);
    }
    
    /// <summary>
    /// 实现IUIRefreshable接口 - 由UIRefreshManager调用
    /// </summary>
    public void RefreshUI()
    {
        RefreshGold();
        RefreshNetWorth();
        RefreshStamina();
        
        // 🆕 刷新院子访客系统显示
        // RefreshVisitorCount();
        // RefreshAttraction();
        RefreshTicketPrice();
    }
}
