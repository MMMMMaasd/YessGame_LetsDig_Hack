using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

namespace BattleSystem
{
    /// <summary>
    /// 布阵槽位（点击式上阵）
    /// </summary>
    public class FormationSlot : MonoBehaviour, IPointerClickHandler
    {
        [Header("UI引用")]
        public Image treasureIcon;              // 宝物图标
        public Image backgroundImage;           // 背景图片
        public TextMeshProUGUI slotNumberText;  // 槽位编号文本（可选）
        
        [Header("槽位数据")]
        private int slotIndex;
        private string currentTreasureID;
        private BattleFormationManager manager;
        private bool isSelected = false; // 是否被选中（等待玩家点击宝物）
        
        /// <summary>
        /// 初始化槽位
        /// </summary>
        public void Initialize(int index, BattleFormationManager formationManager)
        {
            slotIndex = index;
            manager = formationManager;
            
            if (slotNumberText != null)
            {
                slotNumberText.text = (index + 1).ToString();
            }
            
            ClearSlot();
        }
        
        /// <summary>
        /// 设置宝物
        /// </summary>
        public void SetTreasure(string treasureID)
        {
            currentTreasureID = treasureID;
            
            // 确保有图标子对象
            EnsureTreasureIconExists();
            
            // 加载宝物图标和背景颜色
            LoadTreasureIcon(treasureID);
            
            // 设置背景颜色（使用玩家宝物的当前稀有度）
            SetBackgroundColor(treasureID);
        }
        
        /// <summary>
        /// 确保存在宝物图标子对象
        /// </summary>
        private void EnsureTreasureIconExists()
        {
            if (treasureIcon == null)
            {
                // 自动创建一个图标子对象（带Image、Animator、TreasureIconLoader）
                GameObject iconObj = new GameObject("TreasureIcon", typeof(Image), typeof(Animator), typeof(TreasureIconLoader));
                iconObj.transform.SetParent(transform, false);
                
                treasureIcon = iconObj.GetComponent<Image>();
                
                // ✅ 禁用Raycast，让点击事件穿透到父对象FormationSlot
                treasureIcon.raycastTarget = false;
                
                // ✅ 配置Animator（不设置Controller，由TreasureIconLoader动态加载）
                Animator animator = iconObj.GetComponent<Animator>();
                if (animator != null)
                {
                    animator.enabled = true; // 确保启用
                }
                
                // 设置为居中（尺寸由TreasureIconLoader根据CSV配置自动设置）
                RectTransform iconRect = iconObj.GetComponent<RectTransform>();
                iconRect.anchorMin = new Vector2(0.5f, 0.5f);
                iconRect.anchorMax = new Vector2(0.5f, 0.5f);
                iconRect.pivot = new Vector2(0.5f, 0.5f);
                iconRect.anchoredPosition = Vector2.zero;
                // 🆕 不再手动设置sizeDelta，由TreasureIconLoader根据FormationUIWidth/Height配置自动设置
                
                Debug.Log($"[FormationSlot] ✅ 自动创建宝物图标子对象（已添加Image、Animator、TreasureIconLoader）");
            }
            else
            {
                // treasureIcon已存在，确保它有Animator和TreasureIconLoader组件
                GameObject iconObj = treasureIcon.gameObject;
                
                // ✅ 禁用Raycast，让点击事件穿透到父对象FormationSlot
                treasureIcon.raycastTarget = false;
                
                // ✅ 确保有Animator组件
                if (iconObj.GetComponent<Animator>() == null)
                {
                    Animator animator = iconObj.AddComponent<Animator>();
                    animator.enabled = true;
                    Debug.Log($"[FormationSlot] ✅ 为现有TreasureIcon添加Animator组件");
                }
                
                // ✅ 确保有TreasureIconLoader组件
                if (iconObj.GetComponent<TreasureIconLoader>() == null)
                {
                    iconObj.AddComponent<TreasureIconLoader>();
                    Debug.Log($"[FormationSlot] ✅ 为现有TreasureIcon添加TreasureIconLoader组件");
                }
            }
        }
        
        /// <summary>
        /// 清空槽位
        /// </summary>
        public void ClearSlot()
        {
            currentTreasureID = null;
            
            if (treasureIcon != null)
            {
                treasureIcon.gameObject.SetActive(false);
            }
            
            if (backgroundImage != null)
            {
                // 设置为空槽位颜色
                backgroundImage.color = new Color(0.3f, 0.3f, 0.3f, 1f);
            }
        }
        
        /// <summary>
        /// 加载宝物图标（使用TreasureIconLoader支持动态/静态）
        /// </summary>
        private void LoadTreasureIcon(string treasureID)
        {
            if (treasureIcon != null)
            {
                // ✅ 使用TreasureIconLoader（支持动态宝物）
                TreasureIconLoader iconLoader = treasureIcon.GetComponent<TreasureIconLoader>();
                if (iconLoader != null)
                {
                    // 🆕 设置UI上下文为TreasureUI，使用TreasureUIWidth/Height（500x500）
                    // FormationSlot是编队槽位，需要大图显示，和宝物界面一样
                    iconLoader.SetUIContext(UIContextType.TreasureUI);
                    iconLoader.LoadTreasureIcon(treasureID);
                    treasureIcon.gameObject.SetActive(true);
                }
                else
                {
                    Debug.LogWarning($"[FormationSlot] ⚠️ treasureIcon缺少TreasureIconLoader组件！请在TreasureIcon上添加该组件");
                    treasureIcon.gameObject.SetActive(true);
                }
            }
        }
        
        /// <summary>
        /// 设置背景颜色（根据玩家宝物的当前稀有度）
        /// </summary>
        private void SetBackgroundColor(string treasureID)
        {
            if (backgroundImage == null) return;
            
            // 获取玩家的宝物实例
            var playerData = DigManager.Instance?.Player;
            if (playerData == null)
            {
                Debug.LogWarning($"[FormationSlot] 无法获取玩家数据");
                return;
            }
            
            var treasure = playerData.Inventory?.Find(t => t.TreasureID == treasureID);
            if (treasure == null)
            {
                Debug.LogWarning($"[FormationSlot] 玩家没有宝物: {treasureID}");
                return;
            }
            
            // 使用当前稀有度（可能已升阶）
            TreasureRarity currentRarity = treasure.GetCurrentRarity();
            Color rarityColor = GetRarityColor(currentRarity);
            backgroundImage.color = rarityColor;
            
            Debug.Log($"[FormationSlot] 设置宝物 {treasureID} 背景颜色，当前稀有度: {currentRarity}");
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
        /// 点击槽位（选中或下阵）
        /// </summary>
        public void OnPointerClick(PointerEventData eventData)
        {
            if (manager == null) return;
            
            if (!string.IsNullOrEmpty(currentTreasureID))
            {
                // 已有宝物 → 下阵
                manager.DeselectSlot(slotIndex);
                Debug.Log($"[FormationSlot] 下阵槽位 {slotIndex} 的宝物");
            }
            else
            {
                // 空槽位 → 选中（等待玩家点击宝物）
                manager.SelectSlot(slotIndex);
                Debug.Log($"[FormationSlot] 选中槽位 {slotIndex}，等待选择宝物");
            }
        }
        
        /// <summary>
        /// 设置槽位选中状态（高亮显示）
        /// </summary>
        public void SetSelected(bool selected)
        {
            isSelected = selected;
            
            if (backgroundImage != null && string.IsNullOrEmpty(currentTreasureID))
            {
                // 空槽位时，选中显示高亮颜色
                if (isSelected)
                {
                    backgroundImage.color = new Color(0.5f, 0.8f, 1f, 1f); // 浅蓝色高亮
                }
                else
                {
                    backgroundImage.color = new Color(0.3f, 0.3f, 0.3f, 1f); // 灰色
                }
            }
        }
    }
}

