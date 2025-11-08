using UnityEngine;

namespace YardSystem
{
    /// <summary>
    /// 院子场景控制器
    /// 自动通知YardVisitorManager场景切换事件
    /// </summary>
    public class YardSceneController : MonoBehaviour
    {
        private void OnEnable()
        {
            // 🆕 进入院子场景
            if (YardVisitorManager.Instance != null)
            {
                YardVisitorManager.Instance.EnterYardScene();
            }
            else
            {
                Debug.LogWarning("[YardSceneController] YardVisitorManager不存在，请确保它已创建并设置为DontDestroyOnLoad");
            }
        }
        
        private void OnDisable()
        {
            // 🆕 离开院子场景
            if (YardVisitorManager.Instance != null)
            {
                YardVisitorManager.Instance.LeaveYardScene();
            }
        }
    }
}

