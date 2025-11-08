using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// UI导航管理器
/// 处理跳转到不同场景的逻辑
/// </summary>
public class UINavigationManager : MonoBehaviour
{
    public static UINavigationManager Instance { get; private set; }

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 导航到指定场景
    /// </summary>
    /// <param name="sceneName">场景名称（直接从CSV中读取，如"地块挖掘界面"）</param>
    public void NavigateToUI(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName))
        {
            Debug.LogWarning("[UINavigationManager] 场景名称为空");
            return;
        }

        // 🎯 如果是"None"或"Disabled"，表示该途径不可跳转
        if (sceneName == "None" || sceneName == "Disabled")
        {
            Debug.Log($"[UINavigationManager] 该获取途径暂不可跳转: {sceneName}");
            return;
        }

        // 🎯 特殊处理：公会界面需要根据玩家状态判断
        if (sceneName == "公会界面_已加入")
        {
            sceneName = GetGuildSceneName();
            Debug.Log($"[UINavigationManager] 🏛️ 公会状态判断完成，跳转到: {sceneName}");
        }

        Debug.Log($"[UINavigationManager] 导航到场景: {sceneName}");

        // 🎯 直接加载场景（sceneName就是Unity场景的真实名称）
        try
        {
            SceneManager.LoadScene(sceneName);
            Debug.Log($"[UINavigationManager] ✅ 场景切换成功: {sceneName}");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[UINavigationManager] ❌ 场景切换失败: {sceneName}\n{e.Message}");
        }
    }

    /// <summary>
    /// 根据玩家公会状态获取正确的公会场景名称
    /// </summary>
    /// <returns>公会界面_已加入 或 公会界面_未加入</returns>
    private string GetGuildSceneName()
    {
        // 检查玩家是否加入公会
        if (GuildSystem.GuildManager.Instance != null && GuildSystem.GuildManager.Instance.HasJoinedGuild())
        {
            return "公会界面_已加入";
        }
        else
        {
            return "公会界面_未加入";
        }
    }
}

