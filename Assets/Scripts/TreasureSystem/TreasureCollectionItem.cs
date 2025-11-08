using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System;

namespace TreasureSystem
{
    /// <summary>
    /// 宝物收藏项目UI组件
    /// </summary>
    public class TreasureCollectionItem : MonoBehaviour
    {
        [Header("UI组件")]
        [SerializeField] private Image treasureIcon;                // 宝物图标
        [SerializeField] private TextMeshProUGUI treasureNameText;  // 宝物名称
        [SerializeField] private TextMeshProUGUI levelText;         // 等级文本
        [SerializeField] private Button itemButton;                 // 点击按钮
        [SerializeField] private Image backgroundImage;             // 背景图片
        
        // 私有变量
        private object _treasureData;
        private bool _isOwned;
        private Action<object, bool> _onClickCallback;
        
        void Awake()
        {
            if (itemButton == null)
                itemButton = GetComponent<Button>();
                
            if (itemButton != null)
                itemButton.onClick.AddListener(OnItemClick);
        }
        
        /// <summary>
        /// 设置宝物项目数据
        /// </summary>
        public void SetupTreasureItem(object treasureData, bool isOwned, Action<object, bool> onClickCallback)
        {
            _treasureData = treasureData;
            _isOwned = isOwned;
            _onClickCallback = onClickCallback;
            
            if (isOwned && treasureData is TreasureInstance treasureInstance)
            {
                SetupOwnedTreasure(treasureInstance);
            }
            else if (!isOwned && treasureData is Treasure treasure)
            {
                SetupUnownedTreasure(treasure);
            }
        }
        
        /// <summary>
        /// 设置已拥有的宝物
        /// </summary>
        void SetupOwnedTreasure(TreasureInstance treasureInstance)
        {
            var template = treasureInstance.Template;
            if (template == null) return;
            
            // ✅ 使用TreasureIconLoader加载图标（支持动态宝物）
            if (treasureIcon != null)
            {
                var iconLoader = treasureIcon.GetComponent<TreasureIconLoader>();
                if (iconLoader != null)
                {
                    Debug.Log($"[TreasureCollectionItem] ========== 开始加载宝物图标 ==========");
                    Debug.Log($"[TreasureCollectionItem] TreasureID: {treasureInstance.TreasureID}");
                    Debug.Log($"[TreasureCollectionItem] GameObject: {gameObject.name}");
                    
                    // 🔧 明确设置UI上下文为宝物界面
                    iconLoader.SetUIContext(UIContextType.TreasureUI);
                    Debug.Log($"[TreasureCollectionItem] ✅ 已设置UI上下文为TreasureUI");
                    
                    // 加载图标
                    iconLoader.LoadTreasureIcon(treasureInstance);
                    Debug.Log($"[TreasureCollectionItem] ✅ LoadTreasureIcon调用完成");
                    Debug.Log($"[TreasureCollectionItem] ==========================================");
                }
                else
                {
                    // 降级方案：使用静态Sprite
                    if (template.FullSprite != null)
                        treasureIcon.sprite = template.FullSprite;
                    Debug.LogWarning($"[TreasureCollectionItem] ⚠️ treasureIcon缺少TreasureIconLoader组件，使用静态图标");
                }
            }
            
            // 设置宝物名称
            if (treasureNameText != null)
                treasureNameText.text = template.treasureName;
            
            // 设置等级
            if (levelText != null)
            {
                levelText.text = $"{treasureInstance.Level}";
                levelText.gameObject.SetActive(true); // 已拥有的显示等级
            }
            
            // 设置为正常显示
            SetItemAppearance(true);
            
            // 设置稀有度背景颜色（使用当前稀有度，考虑升阶）
            SetRarityBackgroundColor(treasureInstance.GetCurrentRarity(), true);
        }
        
        /// <summary>
        /// 设置未拥有的宝物
        /// </summary>
        void SetupUnownedTreasure(Treasure treasure)
        {
            Debug.Log($"[TreasureCollectionItem] ========== 设置未拥有的宝物 ==========");
            Debug.Log($"[TreasureCollectionItem] TreasureID: {treasure.Treasure_ID}");
            Debug.Log($"[TreasureCollectionItem] DisplayName: {treasure.treasureName}");
            
            // ✅ 使用TreasureIconLoader加载图标并应用尺寸（未拥有的宝物）
            if (treasureIcon != null)
            {
                var iconLoader = treasureIcon.GetComponent<TreasureIconLoader>();
                if (iconLoader != null)
                {
                    Debug.Log($"[TreasureCollectionItem] 🔧 使用TreasureIconLoader加载未拥有宝物");
                    
                    // 🔧 明确设置UI上下文为宝物界面
                    iconLoader.SetUIContext(UIContextType.TreasureUI);
                    Debug.Log($"[TreasureCollectionItem] ✅ 已设置UI上下文为TreasureUI");
                    
                    // 🔧 使用treasureID加载（未拥有，所以传ID而不是instance）
                    iconLoader.LoadTreasureIcon(treasure.Treasure_ID);
                    Debug.Log($"[TreasureCollectionItem] ✅ LoadTreasureIcon(ID)调用完成");
                }
                else
                {
                    Debug.LogWarning($"[TreasureCollectionItem] ⚠️ treasureIcon缺少TreasureIconLoader组件");
                    // 降级方案：使用静态Sprite
                    if (treasure.FullSprite != null)
                        treasureIcon.sprite = treasure.FullSprite;
                }
            }
            
            // 设置宝物名称
            if (treasureNameText != null)
                treasureNameText.text = treasure.treasureName;
            
            // 设置等级（未拥有的不显示等级）
            if (levelText != null)
            {
                levelText.gameObject.SetActive(false); // 未拥有的隐藏等级
            }
            
            // 设置为灰色显示
            SetItemAppearance(false);
            
            // 设置稀有度背景颜色（灰色版本）
            SetRarityBackgroundColor(treasure.Rarity, false);
            
            Debug.Log($"[TreasureCollectionItem] ==========================================");
        }
        
        /// <summary>
        /// 设置项目外观（拥有/未拥有）
        /// </summary>
        void SetItemAppearance(bool isOwned)
        {
            Color targetColor = isOwned ? Color.white : Color.gray;
            
            if (treasureIcon != null)
                treasureIcon.color = targetColor;
                
            if (backgroundImage != null)
                backgroundImage.color = isOwned ? Color.white : new Color(0.7f, 0.7f, 0.7f, 1f);
            
            if (treasureNameText != null)
                treasureNameText.color = isOwned ? Color.white : Color.gray;
                
            if (levelText != null)
                levelText.color = isOwned ? Color.black : Color.gray;
        }
        
        /// <summary>
        /// 项目点击事件
        /// </summary>
        void OnItemClick()
        {
            _onClickCallback?.Invoke(_treasureData, _isOwned);
        }
        
        /// <summary>
        /// 设置稀有度背景颜色
        /// </summary>
        void SetRarityBackgroundColor(TreasureRarity rarity, bool isOwned)
        {
            if (backgroundImage == null) return;
            
            Color rarityColor = GetRarityColor(rarity);
            
            if (isOwned)
            {
                // 已拥有：使用稀有度颜色
                backgroundImage.color = rarityColor;
            }
            else
            {
                // 未拥有：使用稀有度颜色的灰色版本
                backgroundImage.color = Color.Lerp(rarityColor, Color.gray, 0.6f);
            }
        }
        
        /// <summary>
        /// 获取稀有度颜色
        /// </summary>
        Color GetRarityColor(TreasureRarity rarity)
        {
            // 🔧 从GameConfigManager获取稀有度颜色
            if (GameConfigManager.Instance != null)
            {
                return GameConfigManager.Instance.GetRarityColor(rarity);
            }
            
            // 备用颜色方案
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
        string FormatNumber(long number) // 🔧 改为long支持大数值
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
        
        /// <summary>
        /// 格式化数字显示（int重载版本，兼容旧代码）
        /// </summary>
        string FormatNumber(int number)
        {
            return FormatNumber((long)number);
        }
    }
}
