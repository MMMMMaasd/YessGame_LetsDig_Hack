using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace YardSystem
{
    /// <summary>
    /// 展览界面返回按钮 - 智能返回到来源场景
    /// 挂载在展览界面的返回按钮上
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class ShowcaseReturnButton : MonoBehaviour
    {
        [Header("默认返回场景")]
        [Tooltip("如果没有记录来源场景，返回到这个场景")]
        public string defaultReturnScene = "MainMenu";
        
        private Button returnButton;
        
        private void Awake()
        {
            returnButton = GetComponent<Button>();
            if (returnButton != null)
            {
                returnButton.onClick.AddListener(OnReturnClick);
            }
            else
            {
                Debug.LogError("[ShowcaseReturnButton] 未找到Button组件！");
            }
        }
        
        /// <summary>
        /// 返回按钮点击
        /// </summary>
        private void OnReturnClick()
        {
            // 🎯 获取应该返回的场景
            string returnScene = YardSceneTracker.GetReturnSceneName(defaultReturnScene);
            
            Debug.Log($"╔════════════════════════════════════════╗");
            Debug.Log($"║  从展览界面返回                         ║");
            Debug.Log($"║  目标场景: {returnScene.PadRight(26)}║");
            Debug.Log($"╚════════════════════════════════════════╝");
            
            // 🎯 LoadScene返回
            SceneManager.LoadScene(returnScene);
        }
    }
}

