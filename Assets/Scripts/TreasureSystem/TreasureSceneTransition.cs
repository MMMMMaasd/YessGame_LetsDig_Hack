using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

namespace TreasureSystem
{
    /// <summary>
    /// 宝物场景切换管理器
    /// 处理场景切换、数据传递和过渡效果
    /// </summary>
    public static class TreasureSceneTransition
    {
        // 静态数据存储（用于场景间传递）
        private static TreasureInstance _transferTreasure;
        private static string _previousSceneName;
        
        // 场景名称常量
        public const string UPGRADE_SCENE_NAME = "宝物升级界面";
        public const string MAIN_SCENE_NAME = "主界面";
        
        /// <summary>
        /// 加载升级场景（简单加载）
        /// </summary>
        public static void LoadUpgradeScene(TreasureInstance treasure)
        {
            if (treasure == null)
            {
                Debug.LogError("[TreasureSceneTransition] treasure为空，无法加载场景");
                return;
            }
            
            // 保存数据
            _transferTreasure = treasure;
            _previousSceneName = SceneManager.GetActiveScene().name;
            
            // 加载场景
            SceneManager.LoadScene(UPGRADE_SCENE_NAME);
            
            Debug.Log($"[TreasureSceneTransition] 加载升级场景: {treasure.TreasureID}");
        }
        
        /// <summary>
        /// 加载升级场景（带过渡效果）
        /// </summary>
        public static void LoadUpgradeSceneWithTransition(TreasureInstance treasure, System.Action onTransitionComplete = null)
        {
            if (treasure == null)
            {
                Debug.LogError("[TreasureSceneTransition] treasure为空，无法加载场景");
                return;
            }
            
            // 保存数据
            _transferTreasure = treasure;
            _previousSceneName = SceneManager.GetActiveScene().name;
            
            // 启动协程进行异步加载
            if (TransitionCoroutineRunner.Instance != null)
            {
                TransitionCoroutineRunner.Instance.StartCoroutine(
                    LoadSceneWithFade(UPGRADE_SCENE_NAME, onTransitionComplete)
                );
            }
            else
            {
                // 如果没有协程运行器，直接加载
                SceneManager.LoadScene(UPGRADE_SCENE_NAME);
                onTransitionComplete?.Invoke();
            }
        }
        
        /// <summary>
        /// 返回上一场景
        /// </summary>
        public static void ReturnToPreviousScene(string defaultScene = MAIN_SCENE_NAME)
        {
            string targetScene = string.IsNullOrEmpty(_previousSceneName) ? defaultScene : _previousSceneName;
            
            // 清空传递数据
            _transferTreasure = null;
            _previousSceneName = null;
            
            SceneManager.LoadScene(targetScene);
            
            Debug.Log($"[TreasureSceneTransition] 返回场景: {targetScene}");
        }
        
        /// <summary>
        /// 返回上一场景（带过渡效果）
        /// </summary>
        public static void ReturnToPreviousSceneWithTransition(string defaultScene = MAIN_SCENE_NAME, System.Action onTransitionComplete = null)
        {
            string targetScene = string.IsNullOrEmpty(_previousSceneName) ? defaultScene : _previousSceneName;
            
            // 清空传递数据
            _transferTreasure = null;
            _previousSceneName = null;
            
            if (TransitionCoroutineRunner.Instance != null)
            {
                TransitionCoroutineRunner.Instance.StartCoroutine(
                    LoadSceneWithFade(targetScene, onTransitionComplete)
                );
            }
            else
            {
                SceneManager.LoadScene(targetScene);
                onTransitionComplete?.Invoke();
            }
        }
        
        /// <summary>
        /// 获取传递的宝物数据
        /// </summary>
        public static TreasureInstance GetTransferredTreasure()
        {
            return _transferTreasure;
        }
        
        /// <summary>
        /// 获取上一场景名称
        /// </summary>
        public static string GetPreviousSceneName()
        {
            return _previousSceneName;
        }
        
        /// <summary>
        /// 异步加载场景（带淡入淡出效果）
        /// </summary>
        private static IEnumerator LoadSceneWithFade(string sceneName, System.Action onComplete = null)
        {
            // 淡出当前场景
            yield return FadeOut();
            
            // 异步加载场景
            AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName);
            asyncLoad.allowSceneActivation = false;
            
            // 等待加载完成
            while (asyncLoad.progress < 0.9f)
            {
                Debug.Log($"[TreasureSceneTransition] 加载进度: {asyncLoad.progress * 100}%");
                yield return null;
            }
            
            // 激活场景
            asyncLoad.allowSceneActivation = true;
            
            // 等待场景激活
            yield return new WaitUntil(() => asyncLoad.isDone);
            
            // 淡入新场景
            yield return FadeIn();
            
            // 回调
            onComplete?.Invoke();
        }
        
        /// <summary>
        /// 淡出效果
        /// </summary>
        private static IEnumerator FadeOut(float duration = 0.3f)
        {
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float alpha = Mathf.Lerp(0, 1, elapsed / duration);
                
                // 这里可以控制淡出UI或Canvas Group
                // 如果有全局Canvas Group，可以设置alpha
                
                yield return null;
            }
        }
        
        /// <summary>
        /// 淡入效果
        /// </summary>
        private static IEnumerator FadeIn(float duration = 0.3f)
        {
            float elapsed = 0f;
            
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float alpha = Mathf.Lerp(1, 0, elapsed / duration);
                
                // 这里可以控制淡入UI或Canvas Group
                
                yield return null;
            }
        }
    }
    
    /// <summary>
    /// 协程运行器（用于静态类运行协程）
    /// 需要在场景中添加此组件
    /// </summary>
    public class TransitionCoroutineRunner : MonoBehaviour
    {
        private static TransitionCoroutineRunner _instance;
        
        public static TransitionCoroutineRunner Instance
        {
            get
            {
                if (_instance == null)
                {
                    GameObject go = new GameObject("TransitionCoroutineRunner");
                    _instance = go.AddComponent<TransitionCoroutineRunner>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }
        
        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
            }
        }
    }
}

