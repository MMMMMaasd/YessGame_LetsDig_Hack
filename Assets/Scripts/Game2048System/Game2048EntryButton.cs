using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game2048System
{
    /// <summary>
    /// 主界面进入墓局按钮
    /// </summary>
    public class Game2048EntryButton : MonoBehaviour
    {
        private Button button;
        
        private void Awake()
        {
            button = GetComponent<Button>();
            if (button != null)
            {
                button.onClick.AddListener(OnButtonClick);
            }
            else
            {
                Debug.LogError("[Game2048EntryButton] 没有找到Button组件！");
            }
        }
        
        /// <summary>
        /// 按钮点击事件
        /// </summary>
        private void OnButtonClick()
        {
            Debug.Log("[Game2048EntryButton] 进入墓局界面");
            
            // 加载墓局界面场景
            SceneManager.LoadScene("墓局界面");
        }
        
        private void OnDestroy()
        {
            if (button != null)
            {
                button.onClick.RemoveListener(OnButtonClick);
            }
        }
    }
}

