using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace YardSystem
{
    /// <summary>
    /// 院子访客UI显示
    /// 显示当前访客数量和院子吸引力
    /// 🎯 只有在展览界面才显示动态访客数量，其他地方显示静态上限
    /// </summary>
    public class YardVisitorUI : MonoBehaviour
    {
        public static YardVisitorUI Instance { get; private set; }
        
        [Header("TextMeshPro文本")]
        [SerializeField] private TextMeshProUGUI visitorCountTextTMP;  // 访客数量
        [SerializeField] private TextMeshProUGUI attractionTextTMP;    // 吸引力
        [SerializeField] private TextMeshProUGUI ticketPriceTextTMP;  // 🆕 门票价钱（每访客收益）
        
        [Header("旧版Text（兼容）")]
        [SerializeField] private Text visitorCountTextLegacy;
        [SerializeField] private Text attractionTextLegacy;
        [SerializeField] private Text ticketPriceTextLegacy;  // 🆕 门票价钱（每访客收益）
        
        [Header("更新频率")]
        [SerializeField] private float updateInterval = 0.5f;  // 每0.5秒更新一次
        
        private float updateTimer = 0f;
        
        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        private void Update()
        {
            updateTimer += Time.deltaTime;
            
            if (updateTimer >= updateInterval)
            {
                UpdateUI();
                updateTimer = 0f;
            }
        }
        
        /// <summary>
        /// 更新UI显示（公共方法，可被其他系统调用）
        /// </summary>
        public void UpdateUI()
        {
            UpdateVisitorCount();
            UpdateAttraction();
            UpdateTicketPrice();  // 🆕 更新门票价钱
        }
        
        /// <summary>
        /// 更新访客数量显示
        /// 🆕 统一显示"访客X/Y"格式
        /// </summary>
        private void UpdateVisitorCount()
        {
            if (YardVisitorManager.Instance == null)
            {
                SetVisitorText("访客 --/--");
                return;
            }
            
            int currentCount = YardVisitorManager.Instance.GetCurrentVisitorCount();
            int maxCount = YardVisitorManager.Instance.GetMaxVisitorCount();
            
            // 🆕 统一显示"访客X/Y"格式，让玩家清晰看到当前访客和上限
            string text = $"访客 {currentCount}/{maxCount}";
            
            SetVisitorText(text);
        }
        
        /// <summary>
        /// 更新吸引力显示
        /// </summary>
        private void UpdateAttraction()
        {
            if (DigManager.Instance == null || DigManager.Instance.Player == null)
            {
                SetAttractionText("吸引力: --");
                return;
            }
            
            float attraction = DigManager.Instance.Player.GetTotalAttraction();
            string text = $"吸引力: {attraction:F0}";
            SetAttractionText(text);
        }
        
        /// <summary>
        /// 设置访客数量文本
        /// </summary>
        private void SetVisitorText(string text)
        {
            if (visitorCountTextTMP != null)
            {
                visitorCountTextTMP.text = text;
            }
            else if (visitorCountTextLegacy != null)
            {
                visitorCountTextLegacy.text = text;
            }
        }
        
        /// <summary>
        /// 设置吸引力文本
        /// </summary>
        private void SetAttractionText(string text)
        {
            if (attractionTextTMP != null)
            {
                attractionTextTMP.text = text;
            }
            else if (attractionTextLegacy != null)
            {
                attractionTextLegacy.text = text;
            }
        }
        
        /// <summary>
        /// 🆕 更新门票价钱（每访客收益）
        /// </summary>
        private void UpdateTicketPrice()
        {
            if (DigManager.Instance == null || DigManager.Instance.Player == null)
            {
                SetTicketPriceText("门票: --");
                return;
            }
            
            // 🎯 计算每访客收益（门票价钱）
            float ticketPrice = CalculateIncomePerVisitor();
            
            if (ticketPrice <= 0f)
            {
                SetTicketPriceText("门票: 0 (无宝物)");
                return;
            }
            
            // 🎯 格式化显示
            string formattedPrice = FormatIncome(ticketPrice);
            SetTicketPriceText($"门票: {formattedPrice}");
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
        /// 🆕 获取当前spawn间隔
        /// </summary>
        private float GetCurrentSpawnInterval()
        {
            if (YardVisitorManager.Instance == null)
            {
                return 30f;  // 默认30秒
            }
            
            // 从YardVisitorManager获取当前动态spawn间隔
            // 这个值会根据吸引力变化
            float baseInterval = 5f;  // 基础间隔，可以从YardVisitorManager读取
            float minInterval = 1f;
            
            // 🎯 获取吸引力
            float attraction = DigManager.Instance.Player.GetTotalAttraction();
            
            // 🎯 吸引力影响spawn速度
            // 每20吸引力减少1秒（最快1秒）
            float speedBonus = attraction / 20f;
            float currentInterval = Mathf.Max(minInterval, baseInterval - speedBonus);
            
            return currentInterval;
        }
        
    /// <summary>
    /// 🆕 格式化收益显示
    /// 🆕 已统一到TreasureValueSystem_Improved
    /// </summary>
    private string FormatIncome(float income)
    {
        return TreasureMathSystem_Value.FormatNumber(income);
    }
        
        /// <summary>
        /// � 设置门票价钱文本
        /// </summary>
        private void SetTicketPriceText(string text)
        {
            if (ticketPriceTextTMP != null)
            {
                ticketPriceTextTMP.text = text;
            }
            else if (ticketPriceTextLegacy != null)
            {
                ticketPriceTextLegacy.text = text;
            }
        }
    }
}
