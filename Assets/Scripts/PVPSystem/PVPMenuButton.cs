using UnityEngine;
using UnityEngine.UI;

namespace PVPSystem
{
    /// <summary>
    /// PVP菜单按钮
    /// 用于从主菜单打开排行榜面板
    /// 可以直接挂载到主菜单的"斗宝"按钮上
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class PVPMenuButton : MonoBehaviour
    {
        [Header("UI引用")]
        [Tooltip("排行榜UI组件")]
        [SerializeField] private PVPRankingUI rankingUI;
        
        [Header("自动查找")]
        [Tooltip("如果未设置rankingUI，是否自动在场景中查找")]
        [SerializeField] private bool autoFindUI = true;
        
        private Button button;
        
        private void Awake()
        {
            button = GetComponent<Button>();
        }
        
        private void Start()
        {
            // 自动查找排行榜UI
            if (rankingUI == null && autoFindUI)
            {
                rankingUI = FindObjectOfType<PVPRankingUI>();
                
                if (rankingUI != null)
                {
                    Debug.Log("[PVPMenuButton] ✅ 自动找到PVPRankingUI");
                }
                else
                {
                    Debug.LogWarning("[PVPMenuButton] ⚠️ 未找到PVPRankingUI组件");
                }
            }
            
            // 绑定按钮点击事件
            if (button != null)
            {
                button.onClick.AddListener(OnButtonClick);
            }
        }
        
        /// <summary>
        /// 按钮点击事件
        /// </summary>
        private void OnButtonClick()
        {
            if (rankingUI != null)
            {
                Debug.Log("[PVPMenuButton] 🏆 打开排行榜");
                rankingUI.OpenRankingPanel();
            }
            else
            {
                Debug.LogError("[PVPMenuButton] ❌ PVPRankingUI未设置");
            }
        }
        
        /// <summary>
        /// 手动设置排行榜UI
        /// </summary>
        public void SetRankingUI(PVPRankingUI ui)
        {
            rankingUI = ui;
        }
    }
}

