using UnityEngine;

namespace YardSystem
{
    /// <summary>
    /// 场景跟踪器 - 记录玩家从哪个场景来，用于正确返回
    /// </summary>
    public static class YardSceneTracker
    {
        /// <summary>
        /// 上一个场景名字
        /// </summary>
        public static string PreviousSceneName { get; private set; } = "";
        
        /// <summary>
        /// 记录当前场景，准备跳转到新场景
        /// </summary>
        public static void RecordCurrentScene(string currentSceneName)
        {
            PreviousSceneName = currentSceneName;
            Debug.Log($"[YardSceneTracker] 📝 记录来源场景: {PreviousSceneName}");
        }
        
        /// <summary>
        /// 获取应该返回的场景名字
        /// </summary>
        public static string GetReturnSceneName(string defaultSceneName = "MainMenu")
        {
            if (string.IsNullOrEmpty(PreviousSceneName))
            {
                Debug.LogWarning($"[YardSceneTracker] ⚠️ 没有记录来源场景，返回默认场景: {defaultSceneName}");
                return defaultSceneName;
            }
            
            Debug.Log($"[YardSceneTracker] ✅ 返回场景: {PreviousSceneName}");
            return PreviousSceneName;
        }
        
        /// <summary>
        /// 清除记录
        /// </summary>
        public static void Clear()
        {
            PreviousSceneName = "";
            Debug.Log($"[YardSceneTracker] 🗑️ 清除场景记录");
        }
    }
}

