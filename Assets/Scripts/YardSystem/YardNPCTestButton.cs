using UnityEngine;
using UnityEngine.UI;
using TMPro;  // 🎯 使用TextMeshPro

namespace YardSystem
{
    /// <summary>
    /// NPC测试按钮
    /// 用于在院子界面测试NPC生成
    /// 支持TextMeshPro
    /// </summary>
    public class YardNPCTestButton : MonoBehaviour
    {
        [Header("UI引用")]
        [SerializeField] private Button spawnButton;
        
        [Header("文本类型（选择一种）")]
        [SerializeField] private TextMeshProUGUI buttonTextTMP;  // 🎯 TMP版本
        [SerializeField] private TextMeshProUGUI npcCountTextTMP;  // 🎯 TMP版本
        
        [Header("旧版Text（不推荐）")]
        [SerializeField] private Text buttonTextLegacy;
        [SerializeField] private Text npcCountTextLegacy;

        private void Start()
        {
            // 🎯 绑定按钮事件
            if (spawnButton != null)
            {
                spawnButton.onClick.AddListener(OnSpawnButtonClick);
            }

            // 🎯 初始化按钮文本
            UpdateButtonText();
        }

        private void Update()
        {
            // 🎯 更新NPC数量显示
            if (Time.frameCount % 30 == 0)  // 每0.5秒更新一次
            {
                UpdateNPCCountText();
            }
        }

        /// <summary>
        /// 点击按钮生成NPC
        /// </summary>
        private void OnSpawnButtonClick()
        {
            if (YardNPCSpawner.Instance == null)
            {
                Debug.LogError("[NPCTestButton] ❌ 找不到YardNPCSpawner！");
                return;
            }

            // 🎯 生成一个NPC
            GameObject npc = YardNPCSpawner.Instance.SpawnNPC();
            
            if (npc != null)
            {
                Debug.Log($"[NPCTestButton] ✅ 生成NPC成功: {npc.name}");
                UpdateNPCCountText();
            }
            else
            {
                Debug.LogWarning("[NPCTestButton] ⚠️ 生成NPC失败（可能已达上限）");
            }
        }

        /// <summary>
        /// 更新按钮文本
        /// </summary>
        private void UpdateButtonText()
        {
            // 🎯 优先使用TMP
            if (buttonTextTMP != null)
            {
                buttonTextTMP.text = "生成访客";
            }
            else if (buttonTextLegacy != null)
            {
                buttonTextLegacy.text = "生成访客";
            }
        }

        /// <summary>
        /// 更新NPC数量文本
        /// </summary>
        private void UpdateNPCCountText()
        {
            if (YardNPCSpawner.Instance == null) return;

            int count = YardNPCSpawner.Instance.GetActiveNPCCount();
            string text = $"访客数量: {count}";

            // 🎯 优先使用TMP
            if (npcCountTextTMP != null)
            {
                npcCountTextTMP.text = text;
            }
            else if (npcCountTextLegacy != null)
            {
                npcCountTextLegacy.text = text;
            }
        }

        private void OnDestroy()
        {
            // 🎯 解绑按钮事件
            if (spawnButton != null)
            {
                spawnButton.onClick.RemoveListener(OnSpawnButtonClick);
            }
        }
    }
}

