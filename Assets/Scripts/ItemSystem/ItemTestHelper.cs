using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ItemSystem
{
    /// <summary>
    /// 物品系统测试助手 - 用于验证实时更新功能
    /// </summary>
    public class ItemTestHelper : MonoBehaviour
    {
        [Header("测试按钮")]
        [SerializeField] private Button addGoldButton;
        [SerializeField] private Button removeGoldButton;
        [SerializeField] private Button addFragmentButton;
        [SerializeField] private Button addEssenceButton;
        
        [Header("测试数值")]
        [SerializeField] private int goldAmount = 1000;
        [SerializeField] private int fragmentAmount = 5;
        [SerializeField] private int essenceAmount = 1;

        private void Start()
        {
            SetupButtons();
        }

        private void SetupButtons()
        {
            if (addGoldButton != null)
                addGoldButton.onClick.AddListener(() => TestAddGold());
                
            if (removeGoldButton != null)
                removeGoldButton.onClick.AddListener(() => TestRemoveGold());
                
            if (addFragmentButton != null)
                addFragmentButton.onClick.AddListener(() => TestAddFragment());
                
            if (addEssenceButton != null)
                addEssenceButton.onClick.AddListener(() => TestAddEssence());
        }

        private void TestAddGold()
        {
            // 通过DigManager添加金币，确保PlayerData同步
            if (DigManager.Instance != null)
            {
                DigManager.Instance.AddGold(goldAmount);
                Debug.Log($"[ItemTestHelper] 通过DigManager添加 {goldAmount} 金币");
            }
            else
            {
                ItemManager.Instance.AddItem(1, goldAmount);
                Debug.Log($"[ItemTestHelper] 通过ItemManager添加 {goldAmount} 金币");
            }
        }

        private void TestRemoveGold()
        {
            // 通过DigManager消费金币，确保PlayerData同步
            if (DigManager.Instance != null)
            {
                DigManager.Instance.SpendGold(goldAmount);
                Debug.Log($"[ItemTestHelper] 通过DigManager消费 {goldAmount} 金币");
            }
            else
            {
                ItemManager.Instance.RemoveItem(1, goldAmount);
                Debug.Log($"[ItemTestHelper] 通过ItemManager移除 {goldAmount} 金币");
            }
        }

        private void TestAddFragment()
        {
            ItemManager.Instance.AddItem(12, fragmentAmount);
            Debug.Log($"[ItemTestHelper] 添加 {fragmentAmount} 个炫灵魂珠碎片");
        }

        private void TestAddEssence()
        {
            ItemManager.Instance.AddItem(13, essenceAmount);
            Debug.Log($"[ItemTestHelper] 添加 {essenceAmount} 个淬灵髓液");
        }

        /// <summary>
        /// 通过代码快速测试（可在其他脚本中调用）
        /// </summary>
        public static void QuickTest()
        {
            if (ItemManager.Instance == null)
            {
                Debug.LogError("[ItemTestHelper] ItemManager not found!");
                return;
            }

            Debug.Log("=== 开始物品实时更新测试 ===");
            
            // 测试金币变化
            ItemManager.Instance.AddItem(1, 5000);
            Debug.Log("添加5000金币");
            
            // 等待一帧再继续
            var instance = FindObjectOfType<ItemTestHelper>();
            if (instance != null)
            {
                instance.StartCoroutine(instance.ContinueTest());
            }
        }

        private System.Collections.IEnumerator ContinueTest()
        {
            yield return new WaitForSeconds(1f);
            
            ItemManager.Instance.RemoveItem(1, 2000);
            Debug.Log("移除2000金币");
            
            yield return new WaitForSeconds(1f);
            
            ItemManager.Instance.AddItem(12, 20);
            Debug.Log("添加20个炫灵魂珠碎片");
            
            yield return new WaitForSeconds(1f);
            
            ItemManager.Instance.AddItem(13, 5);
            Debug.Log("添加5个淬灵髓液");
            
            Debug.Log("=== 物品实时更新测试完成 ===");
        }
    }
}
