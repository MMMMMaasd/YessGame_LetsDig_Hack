using UnityEngine;

namespace TreasureSystem
{
    /// <summary>
    /// 宝物UI管理器 - 统一管理所有宝物相关UI的显示
    /// 🆕 简化UI调用
    /// </summary>
    public class TreasureUIManager : MonoBehaviour
    {
        public static TreasureUIManager Instance { get; private set; }
        
        [Header("UI预制体引用")]
        [SerializeField] private GameObject treasureUpgradePopupPrefab;      // 升级/突破弹窗预制体
        [SerializeField] private GameObject treasureDetailPopupPrefab;       // 详情弹窗预制体
        [SerializeField] private GameObject treasureEnhancePopupPrefab;      // 淬炼弹窗预制体
        
        [Header("UI容器")]
        [SerializeField] private Transform uiContainer;                      // UI容器（Canvas）
        
        // 当前显示的UI实例
        private TreasureUpgradePopup _currentUpgradePopup;
        private TreasureDetailPopup _currentDetailPopup;
        private TreasureEnhancePopup _currentEnhancePopup;
        
        private void Awake()
        {
            // 单例模式
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
                return;
            }
            
            // 如果没有指定容器，尝试查找Canvas
            if (uiContainer == null)
            {
                Canvas canvas = FindObjectOfType<Canvas>();
                if (canvas != null)
                {
                    uiContainer = canvas.transform;
                }
                else
                {
                    Debug.LogWarning("[TreasureUIManager] 未找到Canvas，将在运行时创建");
                }
            }
        }
        
        // ========================================
        // 公共API - 显示各种UI
        // ========================================
        
        /// <summary>
        /// 显示宝物升级/突破弹窗
        /// </summary>
        /// <param name="treasure">要升级的宝物</param>
        /// <param name="onComplete">完成回调</param>
        public void ShowUpgradePopup(TreasureInstance treasure, System.Action onComplete = null)
        {
            if (treasure == null)
            {
                Debug.LogError("[TreasureUIManager] treasure为空，无法显示升级弹窗");
                return;
            }
            
            // 检查是否已有实例
            if (_currentUpgradePopup != null)
            {
                _currentUpgradePopup.ShowPopup(treasure, onComplete);
                return;
            }
            
            // 实例化预制体
            GameObject popupGO = InstantiatePopup(treasureUpgradePopupPrefab, "TreasureUpgradePopup");
            if (popupGO == null) return;
            
            // 获取组件
            _currentUpgradePopup = popupGO.GetComponent<TreasureUpgradePopup>();
            if (_currentUpgradePopup == null)
            {
                Debug.LogError("[TreasureUIManager] 预制体缺少TreasureUpgradePopup组件");
                Destroy(popupGO);
                return;
            }
            
            // 显示弹窗
            _currentUpgradePopup.ShowPopup(treasure, onComplete);
            
            Debug.Log($"[TreasureUIManager] 显示升级弹窗: {treasure.TreasureID}");
        }
        
        /// <summary>
        /// 显示宝物详情弹窗
        /// </summary>
        public void ShowDetailPopup(TreasureInstance treasure)
        {
            if (treasure == null)
            {
                Debug.LogError("[TreasureUIManager] treasure为空");
                return;
            }
            
            // 检查是否已有实例
            if (_currentDetailPopup != null)
            {
                _currentDetailPopup.ShowTreasureDetail(treasure, true);
                return;
            }
            
            // 实例化预制体
            GameObject popupGO = InstantiatePopup(treasureDetailPopupPrefab, "TreasureDetailPopup");
            if (popupGO == null) return;
            
            // 获取组件
            _currentDetailPopup = popupGO.GetComponent<TreasureDetailPopup>();
            if (_currentDetailPopup == null)
            {
                Debug.LogError("[TreasureUIManager] 预制体缺少TreasureDetailPopup组件");
                Destroy(popupGO);
                return;
            }
            
            // 显示弹窗
            _currentDetailPopup.ShowTreasureDetail(treasure, true);
        }
        
        /// <summary>
        /// 显示宝物淬炼弹窗
        /// </summary>
        public void ShowEnhancePopup(TreasureInstance treasure, System.Action onComplete = null)
        {
            if (treasure == null)
            {
                Debug.LogError("[TreasureUIManager] treasure为空");
                return;
            }
            
            // 检查是否已有实例
            if (_currentEnhancePopup != null)
            {
                _currentEnhancePopup.ShowEnhancePopup(treasure, onComplete);
                return;
            }
            
            // 实例化预制体
            GameObject popupGO = InstantiatePopup(treasureEnhancePopupPrefab, "TreasureEnhancePopup");
            if (popupGO == null) return;
            
            // 获取组件
            _currentEnhancePopup = popupGO.GetComponent<TreasureEnhancePopup>();
            if (_currentEnhancePopup == null)
            {
                Debug.LogError("[TreasureUIManager] 预制体缺少TreasureEnhancePopup组件");
                Destroy(popupGO);
                return;
            }
            
            // 显示弹窗
            _currentEnhancePopup.ShowEnhancePopup(treasure, onComplete);
        }
        
        // ========================================
        // 便捷方法 - 快速操作
        // ========================================
        
        /// <summary>
        /// 快速升级宝物（直接显示UI）
        /// </summary>
        public static void QuickUpgrade(TreasureInstance treasure)
        {
            if (Instance != null)
            {
                Instance.ShowUpgradePopup(treasure);
            }
            else
            {
                Debug.LogError("[TreasureUIManager] Instance为空，请确保场景中存在TreasureUIManager");
            }
        }
        
        /// <summary>
        /// 快速查看宝物详情
        /// </summary>
        public static void QuickViewDetail(TreasureInstance treasure)
        {
            if (Instance != null)
            {
                Instance.ShowDetailPopup(treasure);
            }
            else
            {
                Debug.LogError("[TreasureUIManager] Instance为空");
            }
        }
        
        /// <summary>
        /// 快速淬炼宝物
        /// </summary>
        public static void QuickEnhance(TreasureInstance treasure)
        {
            if (Instance != null)
            {
                Instance.ShowEnhancePopup(treasure);
            }
            else
            {
                Debug.LogError("[TreasureUIManager] Instance为空");
            }
        }
        
        // ========================================
        // 内部辅助方法
        // ========================================
        
        /// <summary>
        /// 实例化弹窗预制体
        /// </summary>
        private GameObject InstantiatePopup(GameObject prefab, string defaultName)
        {
            if (prefab == null)
            {
                Debug.LogWarning($"[TreasureUIManager] {defaultName}预制体未设置，尝试动态创建");
                return CreateBasicPopup(defaultName);
            }
            
            // 确保有UI容器
            EnsureUIContainer();
            
            // 实例化
            GameObject popupGO = Instantiate(prefab, uiContainer);
            popupGO.name = defaultName;
            
            return popupGO;
        }
        
        /// <summary>
        /// 确保UI容器存在
        /// </summary>
        private void EnsureUIContainer()
        {
            if (uiContainer != null) return;
            
            // 查找现有Canvas
            Canvas canvas = FindObjectOfType<Canvas>();
            if (canvas != null)
            {
                uiContainer = canvas.transform;
                return;
            }
            
            // 创建新Canvas
            GameObject canvasGO = new GameObject("TreasureUICanvas");
            canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGO.AddComponent<UnityEngine.UI.CanvasScaler>();
            canvasGO.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            
            uiContainer = canvasGO.transform;
            
            Debug.Log("[TreasureUIManager] 已创建新Canvas");
        }
        
        /// <summary>
        /// 创建基础弹窗（当预制体缺失时）
        /// </summary>
        private GameObject CreateBasicPopup(string name)
        {
            Debug.LogWarning($"[TreasureUIManager] 创建基础{name}，功能可能不完整");
            
            EnsureUIContainer();
            
            GameObject popup = new GameObject(name);
            popup.transform.SetParent(uiContainer);
            
            // 添加RectTransform
            RectTransform rt = popup.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(1000, 700);
            rt.anchoredPosition = Vector2.zero;
            
            // 添加背景
            UnityEngine.UI.Image bg = popup.AddComponent<UnityEngine.UI.Image>();
            bg.color = new Color(0.2f, 0.2f, 0.2f, 0.95f);
            
            return popup;
        }
        
        // ========================================
        // 清理方法
        // ========================================
        
        /// <summary>
        /// 关闭所有弹窗
        /// </summary>
        public void CloseAllPopups()
        {
            if (_currentUpgradePopup != null)
            {
                _currentUpgradePopup.gameObject.SetActive(false);
            }
            
            if (_currentDetailPopup != null)
            {
                _currentDetailPopup.gameObject.SetActive(false);
            }
            
            if (_currentEnhancePopup != null)
            {
                _currentEnhancePopup.gameObject.SetActive(false);
            }
            
            Debug.Log("[TreasureUIManager] 已关闭所有弹窗");
        }
        
        /// <summary>
        /// 销毁所有弹窗实例
        /// </summary>
        public void DestroyAllPopups()
        {
            if (_currentUpgradePopup != null)
            {
                Destroy(_currentUpgradePopup.gameObject);
                _currentUpgradePopup = null;
            }
            
            if (_currentDetailPopup != null)
            {
                Destroy(_currentDetailPopup.gameObject);
                _currentDetailPopup = null;
            }
            
            if (_currentEnhancePopup != null)
            {
                Destroy(_currentEnhancePopup.gameObject);
                _currentEnhancePopup = null;
            }
            
            Debug.Log("[TreasureUIManager] 已销毁所有弹窗");
        }
    }
}

