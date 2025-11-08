using UnityEngine;
using ConfigSystem;

namespace ItemSystem
{
    /// <summary>
    /// 物品系统与现有PlayerData的桥接器
    /// 确保金币等资源在新旧系统间同步
    /// </summary>
    public class ItemPlayerDataBridge : MonoBehaviour
    {
        [Header("桥接设置")]
        [SerializeField] private bool enableBridge = true;
        [SerializeField] private bool syncOnStart = true;
        [SerializeField] private float syncInterval = 5f;

        // 单例
        private static ItemPlayerDataBridge _instance;
        public static ItemPlayerDataBridge Instance
        {
            get
            {
                if (_instance == null && Application.isPlaying)
                {
                    GameObject go = new GameObject("ItemPlayerDataBridge");
                    _instance = go.AddComponent<ItemPlayerDataBridge>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        private float _syncTimer;
        private bool _isInitialized;

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            if (enableBridge)
            {
                InitializeBridge();
            }
        }

        private void Update()
        {
            if (enableBridge && _isInitialized)
            {
                _syncTimer += Time.deltaTime;
                if (_syncTimer >= syncInterval)
                {
                    SyncPlayerDataToItems();
                    _syncTimer = 0f;
                }
            }
        }

        /// <summary>
        /// 初始化桥接系统
        /// </summary>
        private void InitializeBridge()
        {
            // 等待必要的系统初始化
            if (DigManager.Instance?.Player != null && ItemManager.Instance != null)
            {
                SetupBridge();
            }
            else
            {
                // 延迟初始化，直到两个系统都准备好
                Invoke(nameof(InitializeBridge), 0.5f);
            }
        }

        /// <summary>
        /// 设置桥接
        /// </summary>
        private void SetupBridge()
        {
            // 首次同步：将PlayerData的资源同步到ItemManager
            SyncPlayerDataToItems();

            // 监听ItemManager的变化，同步回PlayerData
            if (ItemManager.Instance != null)
            {
                ItemManager.Instance.OnItemChanged += OnItemChanged;
            }

            // 监听DigManager的玩家数据变化，同步到ItemManager
            DigManager.OnPlayerDataChanged += OnPlayerDataChanged;

            _isInitialized = true;
            Debug.Log("[ItemPlayerDataBridge] 桥接系统初始化完成");
        }

        /// <summary>
        /// 将PlayerData的资源同步到ItemManager
        /// </summary>
        public void SyncPlayerDataToItems()
        {
            if (DigManager.Instance?.Player == null || ItemManager.Instance == null)
                return;

            var player = DigManager.Instance.Player;

            // 金币不再是Item，由PlayerData直接管理
            // 可以扩展同步其他资源（钻石、体力等）
            // SyncResource(player.Diamond, 2); // 钻石
            // SyncResource(player.Stamina, 3); // 体力
        }

        /// <summary>
        /// 同步单个资源
        /// </summary>
        private void SyncResource(int playerAmount, int itemId)
        {
            int itemAmount = ItemManager.Instance.GetItemQuantity(itemId);
            
            if (playerAmount != itemAmount)
            {
                int difference = playerAmount - itemAmount;
                if (difference > 0)
                {
                    ItemManager.Instance.AddItem(itemId, difference, false);
                }
                else if (difference < 0)
                {
                    ItemManager.Instance.RemoveItem(itemId, -difference, false);
                }
            }
        }

        /// <summary>
        /// ItemManager物品变化时同步回PlayerData
        /// </summary>
        private void OnItemChanged(int itemId, int oldAmount, int newAmount)
        {
            if (DigManager.Instance?.Player == null)
                return;

            var player = DigManager.Instance.Player;

            // 根据物品ID同步回PlayerData
            switch (itemId)
            {
                case 1: // 地契（不需要同步回PlayerData，地契完全由ItemManager管理）
                    // 地契变化不需要特殊处理
                    break;
            }
        }

        /// <summary>
        /// 手动全量同步
        /// </summary>
        [ContextMenu("手动同步PlayerData到ItemManager")]
        public void ManualSyncToItems()
        {
            SyncPlayerDataToItems();
            Debug.Log("[Bridge] 手动同步完成");
        }

        /// <summary>
        /// 启用/禁用桥接
        /// </summary>
        public void SetBridgeEnabled(bool enabled)
        {
            enableBridge = enabled;
            Debug.Log($"[Bridge] 桥接系统 {(enabled ? "启用" : "禁用")}");
        }

        /// <summary>
        /// 监听DigManager的玩家数据变化
        /// </summary>
        private void OnPlayerDataChanged()
        {
            // 当DigManager的玩家数据变化时，同步到ItemManager
            SyncPlayerDataToItems();
        }

        private void OnDestroy()
        {
            if (ItemManager.Instance != null)
            {
                ItemManager.Instance.OnItemChanged -= OnItemChanged;
            }
            
            DigManager.OnPlayerDataChanged -= OnPlayerDataChanged;
        }
    }
}
