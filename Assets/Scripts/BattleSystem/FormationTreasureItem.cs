using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace BattleSystem
{
    /// <summary>
    /// 布阵宝物Item（点击式上阵）
    /// </summary>
    public class FormationTreasureItem : MonoBehaviour, IPointerClickHandler
    {
        [Header("UI引用")]
        public Image backgroundImage;           // 背景（稀有度颜色）
        public Image treasureIcon;              // 宝物图标
        public TextMeshProUGUI nameText;        // 宝物名称
        public TextMeshProUGUI levelText;       // 等级文本
        public Image battleTypeIcon;            // 战斗类型图标
        public GameObject selectedMask;         // 已选择遮罩
        
        [Header("战斗类型图标")]
        public Sprite attackTypeIcon;           // 裂金系（Attack）
        public Sprite defenseTypeIcon;          // 固金系（Defense）
        public Sprite supportTypeIcon;          // 聚金系（Support）
        public Sprite balancedTypeIcon;         // 化金系（Balanced）
        public Sprite agileTypeIcon;            // 幻金系（Agile）
        
        [Header("数据")]
        private TreasureInstance treasure;
        private BattleFormationManager manager;
        public string TreasureID { get; private set; }
        
        
        /// <summary>
        /// 初始化宝物Item
        /// </summary>
        public void Initialize(TreasureInstance treasureInstance, BattleFormationManager formationManager)
        {
            treasure = treasureInstance;
            manager = formationManager;
            TreasureID = treasureInstance.TreasureID;
            
            // 显示宝物信息
            DisplayTreasureInfo();
        }
        
        /// <summary>
        /// 显示宝物信息
        /// </summary>
        private void DisplayTreasureInfo()
        {
            if (treasure == null) return;
            
            // 名称
            if (nameText != null && treasure.Template != null)
            {
                nameText.text = treasure.Template.treasureName;
            }
            
            // 等级
            if (levelText != null)
            {
                levelText.text = $"Lv.{treasure.Level}";
            }
            
            // 稀有度背景色
            if (backgroundImage != null)
            {
                TreasureRarity currentRarity = treasure.GetCurrentRarity();
                Color rarityColor = GetRarityColor(currentRarity);
                backgroundImage.color = rarityColor;
            }
            
            // 加载宝物图标
            LoadTreasureIcon();
            
            // 显示战斗类型图标
            DisplayBattleTypeIcon();
            
            // 默认未选中
            SetSelected(false);
        }
        
        /// <summary>
        /// 加载宝物图标（使用TreasureIconLoader支持动态/静态）
        /// </summary>
        private void LoadTreasureIcon()
        {
            if (treasureIcon == null) return;
            
            // ✅ 使用TreasureIconLoader（支持动态宝物）
            TreasureIconLoader iconLoader = treasureIcon.GetComponent<TreasureIconLoader>();
            if (iconLoader != null)
            {
                // 🆕 设置UI上下文为FormationUI，使用FormationUIWidth/Height
                iconLoader.SetUIContext(UIContextType.FormationUI);
                iconLoader.LoadTreasureIcon(treasure); // 传入完整的TreasureInstance
            }
            else
            {
                Debug.LogWarning($"[FormationTreasureItem] ⚠️ treasureIcon缺少TreasureIconLoader组件！请在TreasureIcon上添加该组件");
            }
        }
        
        
        /// <summary>
        /// 获取稀有度颜色
        /// </summary>
        private Color GetRarityColor(TreasureRarity rarity)
        {
            // 使用GameConfigManager获取稀有度颜色（和宝物界面一样的逻辑）
            if (GameConfigManager.Instance != null)
            {
                return GameConfigManager.Instance.GetRarityColor(rarity);
            }
            
            // 备用颜色方案
            switch (rarity)
            {
                case TreasureRarity.凡品: return new Color(0.8f, 0.8f, 0.8f);
                case TreasureRarity.下品: return new Color(1f, 1f, 1f);
                case TreasureRarity.中品: return new Color(0.3f, 1f, 0.3f);
                case TreasureRarity.上品: return new Color(0.3f, 0.7f, 1f);
                case TreasureRarity.极品: return new Color(0.8f, 0.3f, 1f);
                case TreasureRarity.仙品: return new Color(1f, 0.6f, 0f);
                case TreasureRarity.完美: return new Color(1f, 0.3f, 0.3f);
                case TreasureRarity.先天: return new Color(1f, 1f, 0.3f);
                case TreasureRarity.至宝: return new Color(1f, 0.2f, 0.8f);
                default: return Color.white;
            }
        }
        
        /// <summary>
        /// 显示战斗类型图标
        /// </summary>
        private void DisplayBattleTypeIcon()
        {
            if (battleTypeIcon == null) return;
            
            var config = ConfigSystem.ConfigManager.Instance?.GetTreasureConfigByName(treasure.TreasureID);
            if (config == null) return;
            
            string battleType = config.BattleType;
            if (string.IsNullOrEmpty(battleType))
            {
                battleType = "Balanced";
            }
            
            // 根据战斗类型设置对应图标
            Sprite typeSprite = null;
            switch (battleType)
            {
                case "Attack":
                    typeSprite = attackTypeIcon;
                    break;
                case "Defense":
                    typeSprite = defenseTypeIcon;
                    break;
                case "Support":
                    typeSprite = supportTypeIcon;
                    break;
                case "Balanced":
                    typeSprite = balancedTypeIcon;
                    break;
                case "Agile":
                    typeSprite = agileTypeIcon;
                    break;
            }
            
            if (typeSprite != null)
            {
                battleTypeIcon.sprite = typeSprite;
                battleTypeIcon.gameObject.SetActive(true);
            }
            else
            {
                battleTypeIcon.gameObject.SetActive(false);
            }
        }
        
        /// <summary>
        /// 设置选中状态（立刻显示mask）
        /// </summary>
        public void SetSelected(bool isSelected)
        {
            if (selectedMask != null)
            {
                selectedMask.SetActive(isSelected);
            }
        }
        
        /// <summary>
        /// 点击宝物Item（将宝物放到选中的槽位）
        /// </summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (manager != null)
            {
                manager.OnTreasureItemClick(TreasureID);
                Debug.Log($"[FormationTreasureItem] 点击宝物: {treasure.Template?.treasureName}");
            }
        }
    }
}

