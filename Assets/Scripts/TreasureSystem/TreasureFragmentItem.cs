using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace TreasureSystem
{
    /// <summary>
    /// 宝物碎片Item组件
    /// 显示单个宝物的碎片收集进度
    /// </summary>
    public class TreasureFragmentItem : MonoBehaviour
    {
        [Header("UI组件")]
        [SerializeField] private Image treasureIcon;            // 宝物图标
        [SerializeField] private Image backgroundImage;         // 背景图片（用于显示灰度）
        [SerializeField] private Slider progressSlider;         // 进度条
        [SerializeField] private TextMeshProUGUI progressText;  // 进度文本 (x/y)
        [SerializeField] private Button itemButton;             // Item按钮
        
        private TreasureFragmentData _fragmentData;
        private TreasureFragmentCollectionUI _manager;
        
        private void Awake()
        {
            if (itemButton != null)
            {
                itemButton.onClick.AddListener(OnItemClick);
            }
        }
        
        private void OnDestroy()
        {
            if (itemButton != null)
            {
                itemButton.onClick.RemoveListener(OnItemClick);
            }
        }
        
        /// <summary>
        /// 初始化碎片Item
        /// </summary>
        public void Initialize(TreasureFragmentData fragmentData, TreasureFragmentCollectionUI manager)
        {
            _fragmentData = fragmentData;
            _manager = manager;
            
            // 加载宝物图标
            LoadTreasureIcon();
            
            // 设置进度条
            if (progressSlider != null)
            {
                progressSlider.maxValue = fragmentData.RequiredFragments;
                progressSlider.value = fragmentData.OwnedFragments;
            }
            
            // 设置进度文本
            if (progressText != null)
            {
                progressText.text = $"{fragmentData.OwnedFragments}/{fragmentData.RequiredFragments}";
            }
            
            // 🎯 设置背景颜色（拥有碎片亮色，没有碎片灰色）
            bool hasFragments = fragmentData.OwnedFragments > 0;
            
            if (backgroundImage != null)
            {
                if (hasFragments)
                {
                    backgroundImage.color = Color.white; // 亮色
                }
                else
                {
                    backgroundImage.color = new Color(0.5f, 0.5f, 0.5f, 1f); // 灰色
                }
            }
            
            // 🎯 如果没有碎片，图标也设置为灰度
            if (treasureIcon != null)
            {
                if (hasFragments)
                {
                    treasureIcon.color = Color.white; // 亮色
                }
                else
                {
                    treasureIcon.color = new Color(0.5f, 0.5f, 0.5f, 1f); // 灰色
                }
            }
            
            Debug.Log($"[TreasureFragmentItem] 初始化: {fragmentData.TreasureName}, 碎片: {fragmentData.OwnedFragments}/{fragmentData.RequiredFragments}, 有碎片: {hasFragments}, 已拥有宝物: {fragmentData.IsOwned}");
        }
        
        /// <summary>
        /// 加载宝物图标
        /// </summary>
        private void LoadTreasureIcon()
        {
            if (treasureIcon == null || string.IsNullOrEmpty(_fragmentData.IconPath))
            {
                return;
            }
            
            // 从IconPath中提取key（例如 "Treasures/开元通宝" -> "开元通宝"）
            string iconKey = _fragmentData.IconPath;
            if (iconKey.Contains("/"))
            {
                iconKey = iconKey.Substring(iconKey.LastIndexOf('/') + 1);
            }
            
            Addressables.LoadAssetAsync<Sprite>(iconKey).Completed += (handle) =>
            {
                if (handle.Status == AsyncOperationStatus.Succeeded && treasureIcon != null)
                {
                    treasureIcon.sprite = handle.Result;
                    // Debug.Log($"[TreasureFragmentItem] 图标加载成功: {iconKey}");
                }
                else
                {
                    Debug.LogWarning($"[TreasureFragmentItem] 图标加载失败: {iconKey}");
                }
            };
        }
        
        /// <summary>
        /// 点击Item时打开兑换弹窗
        /// </summary>
        private void OnItemClick()
        {
            Debug.Log($"[TreasureFragmentItem] 点击: {_fragmentData.TreasureName}");
            
            if (_manager != null)
            {
                _manager.OpenExchangePopup(_fragmentData);
            }
        }
    }
}

