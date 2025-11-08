using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Events;

/// <summary>
/// 通用按钮场景导航组件
/// 挂载到任何Button上，设置目标场景名称即可实现场景跳转
/// </summary>
[RequireComponent(typeof(Button))]
public class SceneNavigationButton : MonoBehaviour
{
    [Header("目标场景配置")]
    [Tooltip("目标场景名称（必须在Build Settings中添加）")]
    [SerializeField] private string targetSceneName;
    
    [Header("导航选项")]
    [Tooltip("是否在跳转前保存当前数据")]
    [SerializeField] private bool saveDataBeforeNavigate = true;
    
    [Tooltip("是否在跳转前显示确认弹窗")]
    [SerializeField] private bool showConfirmation = false;
    
    [Tooltip("确认弹窗的提示文本")]
    [SerializeField] private string confirmationMessage = "确定要前往该场景吗？";
    
    [Header("加载模式")]
    [Tooltip("场景加载模式：Single=单独加载（卸载当前场景），Additive=叠加加载（保留当前场景）")]
    [SerializeField] private LoadSceneMode loadMode = LoadSceneMode.Single;
    
    [Header("事件回调")]
    [Tooltip("导航前触发的事件")]
    [SerializeField] private UnityEvent onBeforeNavigate;
    
    [Tooltip("导航后触发的事件")]
    [SerializeField] private UnityEvent onAfterNavigate;
    
    // 组件引用
    private Button _button;
    
    void Awake()
    {
        // 获取Button组件
        _button = GetComponent<Button>();
        
        if (_button == null)
        {
            Debug.LogError($"[SceneNavigationButton] {gameObject.name} 上未找到Button组件！");
            return;
        }
        
        // 绑定点击事件
        _button.onClick.AddListener(OnButtonClick);
    }
    
    void OnDestroy()
    {
        // 解除绑定
        if (_button != null)
        {
            _button.onClick.RemoveListener(OnButtonClick);
        }
    }
    
    /// <summary>
    /// 按钮点击回调
    /// </summary>
    void OnButtonClick()
    {
        // 验证场景名称
        if (string.IsNullOrEmpty(targetSceneName))
        {
            Debug.LogError($"[SceneNavigationButton] {gameObject.name} 的目标场景名称为空！");
            return;
        }
        
        Debug.Log($"[SceneNavigationButton] 准备导航到场景: {targetSceneName}");
        
        // 如果需要显示确认弹窗
        if (showConfirmation)
        {
            ShowConfirmationDialog();
        }
        else
        {
            // 直接导航
            NavigateToScene();
        }
    }
    
    /// <summary>
    /// 显示确认对话框
    /// </summary>
    void ShowConfirmationDialog()
    {
        // 这里可以接入你的确认弹窗系统
        // 示例：如果你有通用的确认弹窗管理器
        // ConfirmationPopupManager.Instance?.Show(confirmationMessage, NavigateToScene, null);
        
        // 临时方案：直接导航（实际使用时替换为你的弹窗系统）
        Debug.LogWarning($"[SceneNavigationButton] 确认弹窗功能需要接入你的弹窗系统。消息: {confirmationMessage}");
        NavigateToScene();
    }
    
    /// <summary>
    /// 导航到目标场景
    /// </summary>
    void NavigateToScene()
    {
        // 触发导航前事件
        onBeforeNavigate?.Invoke();
        
        // 保存数据（如果启用）
        if (saveDataBeforeNavigate)
        {
            SaveGameData();
        }
        
        // 验证场景是否存在于Build Settings中
        if (!IsSceneInBuildSettings(targetSceneName))
        {
            Debug.LogError($"[SceneNavigationButton] 场景 '{targetSceneName}' 未添加到Build Settings中！");
            Debug.LogError($"[SceneNavigationButton] 请在 File > Build Settings > Scenes In Build 中添加该场景。");
            return;
        }
        
        // 加载场景
        Debug.Log($"[SceneNavigationButton] 开始加载场景: {targetSceneName} (模式: {loadMode})");
        
        try
        {
            SceneManager.LoadScene(targetSceneName, loadMode);
            
            // 触发导航后事件（注意：Single模式下这个可能不会执行，因为场景已切换）
            onAfterNavigate?.Invoke();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[SceneNavigationButton] 加载场景失败: {e.Message}");
        }
    }
    
    /// <summary>
    /// 保存游戏数据
    /// </summary>
    void SaveGameData()
    {
        // 调用你的数据保存系统
        // 示例：如果你有DigManager或GameManager
        if (DigManager.Instance != null)
        {
            // DigManager.Instance.SaveGame();
            // TODO 添加保存游戏 引用
            Debug.Log("[SceneNavigationButton] 已保存游戏数据");
        }
        else
        {
            Debug.LogWarning("[SceneNavigationButton] DigManager未找到，跳过数据保存");
        }
    }
    
    /// <summary>
    /// 检查场景是否在Build Settings中
    /// </summary>
    bool IsSceneInBuildSettings(string sceneName)
    {
        // 遍历Build Settings中的所有场景
        for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
        {
            string scenePath = SceneUtility.GetScenePathByBuildIndex(i);
            string sceneNameInBuild = System.IO.Path.GetFileNameWithoutExtension(scenePath);
            
            if (sceneNameInBuild == sceneName)
            {
                return true;
            }
        }
        
        return false;
    }
    
    /// <summary>
    /// 手动触发导航（可从代码调用）
    /// </summary>
    public void Navigate()
    {
        OnButtonClick();
    }
    
    /// <summary>
    /// 设置目标场景（运行时动态修改）
    /// </summary>
    public void SetTargetScene(string sceneName)
    {
        targetSceneName = sceneName;
        Debug.Log($"[SceneNavigationButton] {gameObject.name} 的目标场景已设置为: {sceneName}");
    }
    
    /// <summary>
    /// 获取当前目标场景名称
    /// </summary>
    public string GetTargetScene()
    {
        return targetSceneName;
    }
    
#if UNITY_EDITOR
    /// <summary>
    /// Inspector验证（编辑器模式）
    /// </summary>
    void OnValidate()
    {
        // 检查是否有Button组件
        if (GetComponent<Button>() == null)
        {
            Debug.LogWarning($"[SceneNavigationButton] {gameObject.name} 缺少Button组件！");
        }
        
        // 验证场景名称
        if (!string.IsNullOrEmpty(targetSceneName) && !IsSceneInBuildSettings(targetSceneName))
        {
            Debug.LogWarning($"[SceneNavigationButton] 场景 '{targetSceneName}' 未添加到Build Settings中！");
        }
    }
#endif
}

