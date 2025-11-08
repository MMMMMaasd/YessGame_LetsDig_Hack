using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BattleSystem
{
    /// <summary>
    /// 快速战斗测试按钮
    /// 用于快速测试战斗入口，不需要完整的布阵UI
    /// </summary>
    public class QuickBattleTestButton : MonoBehaviour
    {
        [Header("==== 引用 ====")]
        [SerializeField] private Button battleButton;  // 战斗按钮
        
        [Header("==== 测试配置 ====")]
        [Tooltip("玩家测试宝物ID列表")]
        [SerializeField] private List<string> testPlayerTreasureIDs = new List<string>
        {
            "T_tongqian",       // 开元通宝
            "T_SilverBracelet", // 木剑
            "T_CyanJadeRing"    // 木质宝盒
        };
        
        private void Start()
        {
            if (battleButton != null)
            {
                battleButton.onClick.AddListener(OnBattleButtonClick);
            }
            else
            {
                Debug.LogWarning("[QuickBattleTestButton] ⚠️ battleButton 未设置！");
            }
        }
        
        private void OnBattleButtonClick()
        {
            Debug.Log("[QuickBattleTestButton] 点击战斗按钮");
            
            // 确保 BattleEntryManager 和 BattleEntryController 存在
            if (BattleEntryManager.Instance == null)
            {
                Debug.LogError("[QuickBattleTestButton] ❌ BattleEntryManager.Instance 不存在！");
                Debug.LogError("[QuickBattleTestButton] 💡 请在Scene中创建 BattleEntryManager GameObject");
                return;
            }
            
            if (BattleEntryController.Instance == null)
            {
                Debug.LogError("[QuickBattleTestButton] ❌ BattleEntryController.Instance 不存在！");
                Debug.LogError("[QuickBattleTestButton] 💡 请在Scene中创建 BattleEntryController GameObject");
                return;
            }
            
            // 设置玩家阵容（使用测试配置）
            BattleEntryManager.Instance.SetPlayerFormation(testPlayerTreasureIDs);
            
            // 进入战斗
            BattleEntryManager.Instance.EnterBattle();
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

