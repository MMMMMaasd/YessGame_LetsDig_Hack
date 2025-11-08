using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TreasureSystem
{
    /// <summary>
    /// 宝物详情弹窗
    /// </summary>
    public class TreasureDetailPopup : MonoBehaviour
    {
        [Header("弹窗组件")]
        [SerializeField] private GameObject popupPanel;              // 弹窗面板
        
        [Header("宝物信息显示")]
        [SerializeField] private Image treasureIcon;                // 宝物图标（中间大图）
        [SerializeField] private TextMeshProUGUI treasureNameText;  // 宝物名称（上方）
        [SerializeField] private TextMeshProUGUI rarityText;        // 品阶/稀有度文本（上方）
        [SerializeField] private TextMeshProUGUI valueText;         // 宝物价值文本（下方）
        [SerializeField] private TextMeshProUGUI incomeText;        // 赚钱速度文本（下方）
        [SerializeField] private TextMeshProUGUI qualityText;       // 品质文本（下方）
        
        [Header("功能按钮")]
        [SerializeField] private Button enhanceButton;              // 淬炼按钮
        [SerializeField] private Button closeButton;               // 关闭按钮
        
        [Header("弹窗预制体")]
        [SerializeField] private GameObject enhancePopupPrefab;     // 淬炼弹窗预制体
        
        // 私有变量
        private object _treasureData;
        private bool _isOwned;
        private bool _isShowing = false;
        
        void Awake()
        {
            InitializeComponents();
        }
        
        void InitializeComponents()
        {
            // 绑定按钮事件
            if (enhanceButton != null)
                enhanceButton.onClick.AddListener(OnEnhanceButtonClick);
                
            if (closeButton != null)
                closeButton.onClick.AddListener(ClosePopup);
            
            // 初始状态隐藏
            if (popupPanel != null)
                popupPanel.SetActive(false);
        }
        
        /// <summary>
        /// 显示宝物详情
        /// </summary>
        public void ShowTreasureDetail(object treasureData, bool isOwned)
        {
            if (_isShowing) return;
            
            _treasureData = treasureData;
            _isOwned = isOwned;
            _isShowing = true;
            
            // 设置弹窗位置（居中）
            SetupCenterPosition();
            
            // 设置宝物信息
            SetupTreasureInfo();
            
            // 更新按钮状态
            UpdateButtonStates();
            
            // 显示弹窗
            if (popupPanel != null)
                popupPanel.SetActive(true);
                
            Debug.Log($"[TreasureDetailPopup] 显示宝物详情: {GetTreasureName()}");
        }
        
        /// <summary>
        /// 设置弹窗居中位置
        /// </summary>
        void SetupCenterPosition()
        {
            RectTransform rectTransform = GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                rectTransform.anchorMin = new Vector2(0.5f, 0.5f);
                rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                rectTransform.pivot = new Vector2(0.5f, 0.5f);
                rectTransform.anchoredPosition = Vector2.zero;
                rectTransform.localScale = Vector3.one;
            }
        }
        
        /// <summary>
        /// 设置宝物信息
        /// </summary>
        void SetupTreasureInfo()
        {
            if (_isOwned && _treasureData is TreasureInstance treasureInstance)
            {
                SetupOwnedTreasureInfo(treasureInstance);
            }
            else if (!_isOwned && _treasureData is Treasure treasure)
            {
                SetupUnownedTreasureInfo(treasure);
            }
        }
        
        /// <summary>
        /// 设置已拥有宝物的信息
        /// </summary>
        void SetupOwnedTreasureInfo(TreasureInstance treasureInstance)
        {
            var template = treasureInstance.Template;
            if (template == null) return;
            
            // 设置图标
            if (treasureIcon != null && template.FullSprite != null)
                treasureIcon.sprite = template.FullSprite;
            
            // 设置名称
            if (treasureNameText != null)
                treasureNameText.text = template.treasureName;
            
            // 🔧 使用当前实际稀有度（考虑升阶）
            // 设置品阶/稀有度
            if (rarityText != null)
            {
                TreasureRarity currentRarity = treasureInstance.GetCurrentRarity();
                rarityText.text = currentRarity.ToString();
                rarityText.color = GetRarityColor(currentRarity);
            }
            
            // 设置宝物价值
            if (valueText != null)
            {
                // 🔧 修复：使用TreasureInstance的GetActualValue方法（考虑等级、品质、星级、稀有度）
                int actualValue = treasureInstance.GetActualValue();
                valueText.text = $"宝物价值: {FormatNumber(actualValue)}";
            }
            
            // 设置赚钱速度
            if (incomeText != null)
            {
                // 🔧 修复：使用TreasureInstance的GetIncomePerVisitor方法（考虑等级、品质、星级、稀有度）
                float income = treasureInstance.GetTreasureIncome_WithoutShowcase();
                incomeText.text = $"金币: {income:F1}/访客";
            }
            
            // 设置品质
            if (qualityText != null)
            {
                // 🔧 修复：使用TreasureInstance的品质而不是Template的品质
                qualityText.text = $"品质: {treasureInstance.Quality}";
            }
        }
        
        /// <summary>
        /// 设置未拥有宝物的信息
        /// </summary>
        void SetupUnownedTreasureInfo(Treasure treasure)
        {
            // 设置图标
            if (treasureIcon != null && treasure.FullSprite != null)
            {
                treasureIcon.sprite = treasure.FullSprite;
                treasureIcon.color = Color.gray; // 灰色显示
            }
            
            // 设置名称
            if (treasureNameText != null)
            {
                treasureNameText.text = treasure.treasureName;
                treasureNameText.color = Color.gray;
            }
            
            // 设置品阶/稀有度
            if (rarityText != null)
            {
                rarityText.text = treasure.Rarity.ToString();
                rarityText.color = Color.gray;
            }
            
            // 设置宝物价值（基础价值）
            if (valueText != null)
            {
                valueText.text = $"基础价值: {FormatNumber(treasure.BaseValue)}";
                valueText.color = Color.gray;
            }
            
            // 设置赚钱速度
            if (incomeText != null)
            {
                incomeText.text = $"金币: {treasure.PassiveIncome:F1}/访客";
                incomeText.color = Color.gray;
            }
            
            // 设置品质
            if (qualityText != null)
            {
                qualityText.text = $"品质: {treasure.Quality}";
                qualityText.color = Color.gray;
            }
        }
        
        /// <summary>
        /// 更新按钮状态
        /// </summary>
        void UpdateButtonStates()
        {
            // 淬炼按钮只对已拥有的宝物可用
            if (enhanceButton != null)
            {
                enhanceButton.gameObject.SetActive(_isOwned);
                enhanceButton.interactable = _isOwned;
            }
        }
        
        /// <summary>
        /// 淬炼按钮点击
        /// </summary>
        void OnEnhanceButtonClick()
        {
            if (!_isOwned || !(_treasureData is TreasureInstance treasureInstance))
            {
                Debug.LogWarning("[TreasureDetailPopup] 只有已拥有的宝物才能淬炼");
                return;
            }
            
            Debug.Log($"[TreasureDetailPopup] 点击淬炼按钮: {GetTreasureName()}");
            
            // 显示淬炼弹窗
            ShowEnhancePopup(treasureInstance);
        }
        
        /// <summary>
        /// 显示淬炼弹窗
        /// </summary>
        void ShowEnhancePopup(TreasureInstance treasureInstance)
        {
            if (enhancePopupPrefab == null)
            {
                Debug.LogError("[TreasureDetailPopup] enhancePopupPrefab未设置");
                return;
            }
            
            var canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                Debug.LogError("[TreasureDetailPopup] 找不到Canvas组件");
                return;
            }
            
            // 创建淬炼弹窗
            var enhancePopupObj = Instantiate(enhancePopupPrefab, canvas.transform);
            var enhancePopup = enhancePopupObj.GetComponent<TreasureEnhancePopup>();
            
            if (enhancePopup != null)
            {
                enhancePopup.ShowEnhancePopup(treasureInstance, () => {
                    // 淬炼完成后刷新宝物信息
                    SetupTreasureInfo();
                });
            }
            else
            {
                Debug.LogError("[TreasureDetailPopup] 淬炼弹窗预制体上没有TreasureEnhancePopup组件");
                Destroy(enhancePopupObj);
            }
        }
        
        /// <summary>
        /// 关闭弹窗
        /// </summary>
        public void ClosePopup()
        {
            if (!_isShowing) return;
            
            _isShowing = false;
            
            if (popupPanel != null)
                popupPanel.SetActive(false);
            
            if (gameObject != null)
                Destroy(gameObject);
                
            Debug.Log("[TreasureDetailPopup] 宝物详情弹窗已关闭");
        }
        
        
        /// <summary>
        /// 获取宝物名称
        /// </summary>
        string GetTreasureName()
        {
            if (_treasureData is TreasureInstance treasureInstance && treasureInstance.Template != null)
                return treasureInstance.Template.treasureName;
            else if (_treasureData is Treasure treasure)
                return treasure.treasureName;
            else
                return "未知宝物";
        }
        
        /// <summary>
        /// 获取稀有度颜色
        /// </summary>
        Color GetRarityColor(TreasureRarity rarity)
        {
            switch (rarity)
            {
                case TreasureRarity.凡品: return new Color(0.8f, 0.8f, 0.8f); // 灰色
                case TreasureRarity.下品: return new Color(1f, 1f, 1f);       // 白色
                case TreasureRarity.中品: return new Color(0.3f, 1f, 0.3f);   // 绿色
                case TreasureRarity.上品: return new Color(0.3f, 0.7f, 1f);   // 蓝色
                case TreasureRarity.极品: return new Color(0.8f, 0.3f, 1f);   // 紫色
                case TreasureRarity.仙品: return new Color(1f, 0.6f, 0f);     // 橙色
                case TreasureRarity.完美: return new Color(1f, 0.3f, 0.3f);   // 红色
                case TreasureRarity.先天: return new Color(1f, 1f, 0.3f);     // 金色
                case TreasureRarity.至宝: return new Color(1f, 0.2f, 0.8f);   // 粉色
                default: return Color.white;
            }
        }
        
        /// <summary>
        /// 格式化数字显示
        /// </summary>
        string FormatNumber(int number)
        {
            if (number >= 10000000) // 千万
                return (number / 10000000f).ToString("F1") + "千万";
            else if (number >= 1000000) // 百万
                return (number / 1000000f).ToString("F1") + "百万";
            else if (number >= 10000) // 万
                return (number / 10000f).ToString("F1") + "万";
            else if (number >= 1000) // 千
                return (number / 1000f).ToString("F1") + "千";
            else
                return number.ToString();
        }
    }
}
