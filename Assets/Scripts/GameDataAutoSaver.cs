using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 游戏数据自动保存器
/// 确保在所有关键时刻保存玩家数据
/// </summary>
public class GameDataAutoSaver : MonoBehaviour
{
    public static GameDataAutoSaver Instance { get; private set; }

    [Header("自动保存设置")]
    [SerializeField] private float autoSaveInterval = 60f;  // 每60秒自动保存一次
    [SerializeField] private bool saveOnSceneChange = true;  // 场景切换时保存
    [SerializeField] private bool saveOnApplicationPause = true;  // 应用暂停时保存（移动平台）
    
    private float timeSinceLastSave = 0f;
    private string currentSceneName = "";

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Debug.Log("[GameDataAutoSaver] 🌍 初始化完成（DontDestroyOnLoad）");
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        
        // 订阅场景切换事件
        if (saveOnSceneChange)
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            Debug.Log("[GameDataAutoSaver] 📡 已订阅场景切换事件");
        }
    }

    private void Update()
    {
        // 定时自动保存
        timeSinceLastSave += Time.deltaTime;
        
        if (timeSinceLastSave >= autoSaveInterval)
        {
            SavePlayerData("定时自动保存");
            timeSinceLastSave = 0f;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Debug.Log($"[GameDataAutoSaver] 🔄 场景加载: {scene.name}");
        currentSceneName = scene.name;
    }

    private void OnSceneUnloaded(Scene scene)
    {
        Debug.Log($"[GameDataAutoSaver] 🚪 场景卸载: {scene.name}，触发保存");
        SavePlayerData($"场景卸载({scene.name})");
    }

    private void OnApplicationQuit()
    {
        Debug.Log($"[GameDataAutoSaver] 🚪 游戏退出，触发保存");
        SavePlayerData("游戏退出");
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (saveOnApplicationPause && pauseStatus)
        {
            // 应用进入后台（移动平台）
            Debug.Log($"[GameDataAutoSaver] ⏸️ 应用暂停（进入后台），触发保存");
            SavePlayerData("应用暂停");
        }
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (saveOnApplicationPause && !hasFocus)
        {
            // 应用失去焦点
            Debug.Log($"[GameDataAutoSaver] 👁️ 应用失去焦点，触发保存");
            SavePlayerData("应用失去焦点");
        }
    }

    /// <summary>
    /// 保存玩家数据（通用方法）
    /// </summary>
    private void SavePlayerData(string reason)
    {
        if (DigManager.Instance == null || DigManager.Instance.Player == null)
        {
            Debug.LogWarning($"[GameDataAutoSaver] ⚠️ 无法保存：DigManager或Player为null (原因:{reason})");
            return;
        }

        try
        {
            Debug.Log($"[GameDataAutoSaver] 💾 触发保存 (原因:{reason}, PlayerID:{DigManager.Instance.Player.PlayerID})");
            
            DigManager.Instance.SavePlayerData();
            
            Debug.Log($"[GameDataAutoSaver] ✅ 保存完成 (原因:{reason})");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[GameDataAutoSaver] ❌ 保存失败 (原因:{reason}), 异常: {e.Message}\n{e.StackTrace}");
        }
    }

    /// <summary>
    /// 手动触发保存（供外部调用）
    /// </summary>
    public void ManualSave(string reason = "手动保存")
    {
        SavePlayerData(reason);
        timeSinceLastSave = 0f;  // 重置定时器
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            // 取消订阅
            if (saveOnSceneChange)
            {
                SceneManager.sceneLoaded -= OnSceneLoaded;
                SceneManager.sceneUnloaded -= OnSceneUnloaded;
            }
            
            Debug.Log("[GameDataAutoSaver] 📡 取消订阅场景事件");
        }
    }
}

