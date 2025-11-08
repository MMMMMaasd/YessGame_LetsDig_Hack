using UnityEngine;
using UnityEngine.EventSystems;

namespace YardSystem
{
    /// <summary>
    /// 自动为主相机添加Physics2DRaycaster
    /// 用于2D世界对象的点击检测
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class YardCameraRaycasterSetup : MonoBehaviour
    {
        private void Awake()
        {
            // 🎯 检查并添加Physics2DRaycaster
            Physics2DRaycaster raycaster = GetComponent<Physics2DRaycaster>();
            if (raycaster == null)
            {
                raycaster = gameObject.AddComponent<Physics2DRaycaster>();
                Debug.Log("[CameraRaycasterSetup] ✅ 已添加Physics2DRaycaster到相机");
            }
            
            // 🎯 检查场景中是否有EventSystem
            if (EventSystem.current == null)
            {
                Debug.LogWarning("[CameraRaycasterSetup] ⚠️ 场景中没有EventSystem！点击功能将无法工作！");
                Debug.LogWarning("[CameraRaycasterSetup] 💡 请在场景中添加EventSystem（右键 > UI > Event System）");
            }
            else
            {
                Debug.Log("[CameraRaycasterSetup] ✅ EventSystem已存在");
            }
        }
    }
}

