using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 场景加载器 - 用于场景间切换
/// </summary>
public class SceneLoader : MonoBehaviour
{
    /// <summary>
    /// 加载背包场景
    /// </summary>
    public void LoadInventoryScene()
    {
        SceneManager.LoadScene("背包界面");
        Debug.Log("[SceneLoader] 切换到背包界面");
    }

    /// <summary>
    /// 返回主界面
    /// </summary>
    public void LoadMainScene()
    {
        SceneManager.LoadScene("主界面");
        Debug.Log("[SceneLoader] 返回主界面");
    }

    /// <summary>
    /// 加载指定场景
    /// </summary>
    public void LoadScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
        Debug.Log($"[SceneLoader] 切换到场景: {sceneName}");
    }
}
