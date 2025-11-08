using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace GuildSystem
{
    /// <summary>
    /// 矿山格子组件
    /// 复用GridCell的核心逻辑，适配公会矿山系统
    /// </summary>
    public class MineGridCell : MonoBehaviour
    {
        [Header("UI引用（自动查找）")]
        public Image background;            // 格子背景
        public Image icon;                  // 宝物/物品图标
        public Image dugMask;               // 已挖遮罩
        public TextMeshProUGUI hardnessText; // 硬度文字
        
        [Header("格子数据")]
        public int X;                       // X坐标
        public int Y;                       // Y坐标
        public int Layer;                   // 层数
        public int Hardness;                // 硬度
        public bool IsDug;                  // 是否已挖
        
        private GuildMineInfo mineInfo;
        private Button button;
        
        void Awake()
        {
            // 自动查找组件
            button = GetComponent<Button>();
            if (button != null)
            {
                button.onClick.AddListener(OnClick);
            }
            
            background = GetComponent<Image>();
            
            // 查找子对象
            Transform iconTrans = transform.Find("Icon");
            if (iconTrans != null) icon = iconTrans.GetComponent<Image>();
            
            Transform dugMaskTrans = transform.Find("DugMask");
            if (dugMaskTrans != null) dugMask = dugMaskTrans.GetComponent<Image>();
            
            Transform hardnessTrans = transform.Find("HardnessText");
            if (hardnessTrans != null) hardnessText = hardnessTrans.GetComponent<TextMeshProUGUI>();
        }
        
        /// <summary>
        /// 初始化格子
        /// </summary>
        public void Initialize(GuildMineInfo mine, int layer, int x, int y, int hardness)
        {
            mineInfo = mine;
            Layer = layer;
            X = x;
            Y = y;
            Hardness = hardness;
            IsDug = false;
            
            // 设置硬度显示
            if (hardnessText != null)
            {
                hardnessText.text = hardness.ToString();
            }
            
            // 设置背景颜色（根据硬度）
            if (background != null)
            {
                background.color = GetHardnessColor(hardness);
            }
            
            // 默认隐藏图标和遮罩
            if (icon != null) icon.gameObject.SetActive(false);
            if (dugMask != null) dugMask.gameObject.SetActive(false);
        }
        
        /// <summary>
        /// 设置宝物
        /// </summary>
        public void SetTreasure(int treasureID)
        {
            if (icon == null) return;
            
            // TODO: 从TreasureDatabase加载宝物图标
            var treasureConfig = ConfigSystem.ConfigManager.Instance?.GetTreasureConfig(treasureID);
            if (treasureConfig != null)
            {
                // 加载图标（使用Addressables）
                UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(treasureConfig.IconPath).Completed += (handle) =>
                {
                    if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                    {
                        if (icon != null)
                        {
                            icon.sprite = handle.Result;
                            icon.gameObject.SetActive(true);
                            icon.color = Color.white; // 宝物用白色
                        }
                    }
                };
            }
        }
        
        /// <summary>
        /// 设置物品
        /// </summary>
        public void SetItem(int itemID, int count)
        {
            if (icon == null) return;
            
            // TODO: 从ItemManager加载物品图标
            var itemConfig = ConfigSystem.ConfigManager.Instance?.GetItemConfig(itemID);
            if (itemConfig != null)
            {
                // 加载图标
                UnityEngine.AddressableAssets.Addressables.LoadAssetAsync<Sprite>(itemConfig.IconPath).Completed += (handle) =>
                {
                    if (handle.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
                    {
                        if (icon != null)
                        {
                            icon.sprite = handle.Result;
                            icon.gameObject.SetActive(true);
                            icon.color = Color.yellow; // 物品用黄色区分
                        }
                    }
                };
            }
        }
        
        /// <summary>
        /// 设置已挖状态
        /// </summary>
        public void SetDugState(bool isDug)
        {
            IsDug = isDug;
            
            if (dugMask != null)
            {
                dugMask.gameObject.SetActive(isDug);
            }
            
            // 已挖的格子不可点击
            if (button != null)
            {
                button.interactable = !isDug;
            }
        }
        
        /// <summary>
        /// 点击格子
        /// </summary>
        void OnClick()
        {
            if (IsDug)
            {
                Debug.Log($"[MineGridCell] 格子({X},{Y})已被挖掘");
                return;
            }
            
            Debug.Log($"[MineGridCell] 点击格子({X},{Y})，层{Layer}，硬度{Hardness}");
            
            // TODO: 调用GuildMineManager的挖掘逻辑
            // GuildMineManager.Instance.DigCell(...)
            
            // 暂时模拟挖掘
            SetDugState(true);
        }
        
        /// <summary>
        /// 根据硬度获取颜色
        /// </summary>
        Color GetHardnessColor(int hardness)
        {
            switch (hardness)
            {
                case 1: return new Color(0.8f, 0.7f, 0.6f, 1f); // 浅棕色
                case 2: return new Color(0.7f, 0.6f, 0.5f, 1f); // 中棕色
                case 3: return new Color(0.6f, 0.5f, 0.4f, 1f); // 深棕色
                case 4: return new Color(0.5f, 0.5f, 0.5f, 1f); // 灰色
                case 5: return new Color(0.4f, 0.4f, 0.4f, 1f); // 深灰色
                default: return Color.gray;
            }
        }
    }
}

