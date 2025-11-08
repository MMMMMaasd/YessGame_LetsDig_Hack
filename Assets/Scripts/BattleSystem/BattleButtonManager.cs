using UnityEngine;
using UnityEngine.UI;
using PVPSystem;

namespace BattleSystem
{
    /// <summary>
    /// 主界面战斗按钮管理器
    /// 点击后打开PVP斗宝排行榜
    /// </summary>
    public class BattleButtonManager : MonoBehaviour
    {
        [Header("引用")]
        [SerializeField] private Button battleButton;                    // 主界面的战斗按钮
        [SerializeField] private GameObject pvpRankingMainPopup;         // PVP排行榜主面板（Popup）
        
        private void Start()
        {
            if (battleButton != null)
            {
                battleButton.onClick.AddListener(OnBattleButtonClick);
            }
            else
            {
                Debug.LogWarning("[BattleButtonManager] ⚠️ battleButton 未设置！");
            }
            
            if (pvpRankingMainPopup == null)
            {
                Debug.LogWarning("[BattleButtonManager] ⚠️ pvpRankingMainPopup 未设置！尝试自动查找...");
                var panel = FindObjectOfType<PVPRankingMainPanel>();
                if (panel != null)
                {
                    pvpRankingMainPopup = panel.gameObject;
                    Debug.Log("[BattleButtonManager] ✅ 自动找到 PVPRankingMainPopup");
                }
            }
        }
        
        /// <summary>
        /// 战斗按钮点击事件
        /// </summary>
        private void OnBattleButtonClick()
        {
            Debug.Log("[BattleButtonManager] 🎯 点击战斗按钮 → 打开PVP斗宝排行榜");
            
            if (pvpRankingMainPopup != null)
            {
                pvpRankingMainPopup.SetActive(true);
            }
            else
            {
                Debug.LogError("[BattleButtonManager] ❌ pvpRankingMainPopup 未设置！无法打开PVP排行榜");
            }
        }
        
        private void OnDestroy()
        {
            if (battleButton != null)
            {
                battleButton.onClick.RemoveListener(OnBattleButtonClick);
            }
        }
    }
}

