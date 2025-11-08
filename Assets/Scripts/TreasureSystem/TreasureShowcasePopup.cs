using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace TreasureSystem
{
    /// <summary>
    /// 宝物展柜弹窗
    /// </summary>
    public class TreasureShowcasePopup : MonoBehaviour
    {
        [Header("弹窗组件")]
        [SerializeField] private GameObject popupPanel;              // 弹窗面板
        
        [Header("展柜显示")]
        [SerializeField] private Transform showcaseContainer;        // 展柜容器
        [SerializeField] private GameObject showcaseSlotPrefab;      // 展柜槽位预制体
        
        [Header("宝物选择")]
        [SerializeField] private Transform treasureListContainer;    // 宝物列表容器
        [SerializeField] private GameObject treasureSelectItemPrefab; // 宝物选择项预制体
        
        [Header("操作按钮")]
        [SerializeField] private Button saveButton;                 // 保存按钮
        [SerializeField] private Button cancelButton;              // 取消按钮
        
        // 私有变量
        private List<TreasureInstance> _availableTreasures = new List<TreasureInstance>();
        private List<TreasureInstance> _showcaseTreasures = new List<TreasureInstance>();
        private bool _isShowing = false;
        
        void Awake()
        {
            InitializeComponents();
        }
        
        void InitializeComponents()
        {
            // 绑定按钮事件
            if (saveButton != null)
                saveButton.onClick.AddListener(OnSaveButtonClick);
                
            if (cancelButton != null)
                cancelButton.onClick.AddListener(ClosePopup);
            
            // 初始状态隐藏
            if (popupPanel != null)
                popupPanel.SetActive(false);
        }
        
        /// <summary>
        /// 显示展柜弹窗
        /// </summary>
        public void ShowShowcasePopup(List<TreasureInstance> availableTreasures)
        {
            if (_isShowing) return;
            
            _availableTreasures = new List<TreasureInstance>(availableTreasures);
            _isShowing = true;
            
            // 设置弹窗位置（居中）
            SetupCenterPosition();
            
            // 加载当前展柜配置
            LoadCurrentShowcase();
            
            // 创建展柜槽位
            CreateShowcaseSlots();
            
            // 创建宝物选择列表
            CreateTreasureSelectList();
            
            // 显示弹窗
            if (popupPanel != null)
                popupPanel.SetActive(true);
                
            Debug.Log($"[TreasureShowcasePopup] 显示展柜弹窗，可用宝物: {_availableTreasures.Count}个");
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
        /// 加载当前展柜配置
        /// </summary>
        void LoadCurrentShowcase()
        {
            var player = DigManager.Instance?.Player;
            if (player?.Showcases != null)
            {
                _showcaseTreasures = new List<TreasureInstance>(player.Showcases);
            }
            else
            {
                _showcaseTreasures = new List<TreasureInstance>();
            }
        }
        
        /// <summary>
        /// 创建展柜槽位
        /// </summary>
        void CreateShowcaseSlots()
        {
            if (showcaseContainer == null || showcaseSlotPrefab == null) return;
            
            // 清除现有槽位
            foreach (Transform child in showcaseContainer)
            {
                Destroy(child.gameObject);
            }
            
            // 创建展柜槽位（根据玩家解锁的展示格数量）
            var player = DigManager.Instance?.Player;
            int showcaseSlots = player?.UnlockedShowcasePanels * 3 ?? 6; // 默认6个槽位
            
            for (int i = 0; i < showcaseSlots; i++)
            {
                var slotObj = Instantiate(showcaseSlotPrefab, showcaseContainer);
                var slot = slotObj.GetComponent<ShowcaseSlot>();
                
                if (slot != null)
                {
                    TreasureInstance treasure = i < _showcaseTreasures.Count ? _showcaseTreasures[i] : null;
                    slot.SetupSlot(i, treasure, OnSlotClick);
                }
            }
        }
        
        /// <summary>
        /// 创建宝物选择列表
        /// </summary>
        void CreateTreasureSelectList()
        {
            if (treasureListContainer == null || treasureSelectItemPrefab == null) return;
            
            // 清除现有列表
            foreach (Transform child in treasureListContainer)
            {
                Destroy(child.gameObject);
            }
            
            // 创建宝物选择项目
            foreach (var treasure in _availableTreasures)
            {
                var itemObj = Instantiate(treasureSelectItemPrefab, treasureListContainer);
                var item = itemObj.GetComponent<TreasureSelectItem>();
                
                if (item != null)
                {
                    item.SetupSelectItem(treasure, OnTreasureSelectClick);
                }
            }
        }
        
        /// <summary>
        /// 展柜槽位点击事件
        /// </summary>
        void OnSlotClick(int slotIndex, TreasureInstance currentTreasure)
        {
            Debug.Log($"[TreasureShowcasePopup] 点击展柜槽位: {slotIndex}");
            
            // 如果槽位有宝物，移除它
            if (currentTreasure != null)
            {
                if (slotIndex < _showcaseTreasures.Count)
                {
                    _showcaseTreasures[slotIndex] = null;
                }
                
                // 刷新展柜显示
                CreateShowcaseSlots();
            }
        }
        
        /// <summary>
        /// 宝物选择点击事件
        /// </summary>
        void OnTreasureSelectClick(TreasureInstance treasure)
        {
            Debug.Log($"[TreasureShowcasePopup] 选择宝物: {treasure.Template?.treasureName}");
            
            // 找到第一个空槽位
            for (int i = 0; i < _showcaseTreasures.Count; i++)
            {
                if (_showcaseTreasures[i] == null)
                {
                    _showcaseTreasures[i] = treasure;
                    
                    // 刷新展柜显示
                    CreateShowcaseSlots();
                    break;
                }
            }
        }
        
        /// <summary>
        /// 保存按钮点击
        /// </summary>
        void OnSaveButtonClick()
        {
            var player = DigManager.Instance?.Player;
            if (player == null) return;
            
            // 保存展柜配置 - 使用新的维护方法
            if (player.Showcases == null)
                player.Showcases = new List<TreasureInstance>();
            
            // 先清空所有展台（使用新方法）
            for (int i = 0; i < player.Showcases.Count; i++)
            {
                if (player.Showcases[i] != null)
                {
                    player.RemoveTreasureFromShowcase(i);
                }
            }
            
            // 然后放入新的宝物配置（使用新方法）
            for (int i = 0; i < _showcaseTreasures.Count && i < player.Showcases.Count; i++)
            {
                if (_showcaseTreasures[i] != null)
                {
                    player.PlaceTreasureOnShowcase(_showcaseTreasures[i], i);
                }
            }
            
            // 保存数据
            DigManager.Instance.SavePlayerData();
            
            Debug.Log("[TreasureShowcasePopup] 展柜配置已保存");
            
            // 关闭弹窗
            ClosePopup();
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
                
            Debug.Log("[TreasureShowcasePopup] 展柜弹窗已关闭");
        }
    }
    
    /// <summary>
    /// 展柜槽位组件
    /// </summary>
    public class ShowcaseSlot : MonoBehaviour
    {
        [Header("UI组件")]
        [SerializeField] private Image slotIcon;
        [SerializeField] private Button slotButton;
        
        private int _slotIndex;
        private TreasureInstance _currentTreasure;
        private System.Action<int, TreasureInstance> _onClickCallback;
        
        public void SetupSlot(int index, TreasureInstance treasure, System.Action<int, TreasureInstance> onClickCallback)
        {
            _slotIndex = index;
            _currentTreasure = treasure;
            _onClickCallback = onClickCallback;
            
            // 设置槽位显示
            if (slotIcon != null)
            {
                if (treasure?.Template?.FullSprite != null)
                {
                    slotIcon.sprite = treasure.Template.FullSprite;
                    slotIcon.color = Color.white;
                }
                else
                {
                    slotIcon.sprite = null;
                    slotIcon.color = new Color(0.5f, 0.5f, 0.5f, 0.5f); // 空槽位
                }
            }
            
            // 绑定点击事件
            if (slotButton != null)
            {
                slotButton.onClick.RemoveAllListeners();
                slotButton.onClick.AddListener(() => _onClickCallback?.Invoke(_slotIndex, _currentTreasure));
            }
        }
    }
    
    /// <summary>
    /// 宝物选择项组件
    /// </summary>
    public class TreasureSelectItem : MonoBehaviour
    {
        [Header("UI组件")]
        [SerializeField] private Image treasureIcon;
        [SerializeField] private TextMeshProUGUI treasureNameText;
        [SerializeField] private Button selectButton;
        
        private TreasureInstance _treasure;
        private System.Action<TreasureInstance> _onSelectCallback;
        
        public void SetupSelectItem(TreasureInstance treasure, System.Action<TreasureInstance> onSelectCallback)
        {
            _treasure = treasure;
            _onSelectCallback = onSelectCallback;
            
            // 设置宝物图标
            if (treasureIcon != null && treasure.Template?.FullSprite != null)
                treasureIcon.sprite = treasure.Template.FullSprite;
            
            // 设置宝物名称
            if (treasureNameText != null && treasure.Template != null)
                treasureNameText.text = treasure.Template.treasureName;
            
            // 绑定选择事件
            if (selectButton != null)
            {
                selectButton.onClick.RemoveAllListeners();
                selectButton.onClick.AddListener(() => _onSelectCallback?.Invoke(_treasure));
            }
        }
    }
}
