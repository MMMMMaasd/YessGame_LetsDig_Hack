using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TreasureSystem
{
    /// <summary>
    /// 宝物界面返回按钮 - 返回主界面
    /// 挂载在宝物界面的返回按钮上
    /// </summary>
    [RequireComponent(typeof(Button))]
    public class TreasureReturnButton : MonoBehaviour
    {
        [Header("返回场景设置")]
        [Tooltip("要返回的场景名称")]
        public string returnSceneName = "主界面";
        
        [Header("可选设置")]
        [Tooltip("是否在返回时保存玩家数据")]
        public bool saveDataOnReturn = true;
        
        private Button returnButton;
        
        private void Awake()
        {
            returnButton = GetComponent<Button>();
            if (returnButton != null)
            {
                returnButton.onClick.AddListener(OnReturnClick);
                Debug.Log("[TreasureReturnButton] 返回按钮已绑定");
            }
            else
            {
                Debug.LogError("[TreasureReturnButton] 未找到Button组件！请确保此脚本挂载在Button上");
            }
        }
        
        /// <summary>
        /// 返回按钮点击事件
        /// </summary>
        private void OnReturnClick()
        {
            Debug.Log($"[TreasureReturnButton] 从宝物界面返回到 {returnSceneName}");
            
            // 可选：保存玩家数据
            if (saveDataOnReturn && DigManager.Instance != null)
            {
                DigManager.Instance.SavePlayerData();
                Debug.Log("[TreasureReturnButton] 已保存玩家数据");
            }
            
            // 加载目标场景
            try
            {
                SceneManager.LoadScene(returnSceneName);
                Debug.Log($"[TreasureReturnButton] ✅ 成功切换到场景: {returnSceneName}");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[TreasureReturnButton] ❌ 场景加载失败: {e.Message}");
            }
        }
        
        /// <summary>
        /// 清理事件监听
        /// </summary>
        private void OnDestroy()
        {
            if (returnButton != null)
            {
                returnButton.onClick.RemoveListener(OnReturnClick);
            }
        }
    }
}

