using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using System.Collections;

/// <summary>
/// 界面类型枚举 - 用于区分不同界面的图标尺寸
/// </summary>
public enum UIContextType
{
    TreasureUI,  // 宝物界面
    DetailUI,    // 详情界面
    BattleUI,    // 战斗界面
    FormationUI  // 战斗编队界面（BattleFormationPopup）
}

/// <summary>
/// 宝物图标加载器 - 支持动态（Animator）和静态（Sprite）两种模式
/// 表驱动设计：根据Treasure.csv配置自动选择加载方式
/// 
/// 设计理念：
/// 1. 配置驱动：是否可动（IsAnimated）+ 动画路径（AnimatorPath）在CSV中配置
/// 2. 运行时控制：玩家数据（IsAnimatedUnlocked）决定当前是否显示动画
/// 3. 无缝切换：支持从静态切换到动态（品质提升后解锁）
/// 4. 尺寸配置：每个宝物可针对不同界面配置独立的显示尺寸
/// </summary>
public class TreasureIconLoader : MonoBehaviour
{
    [Header("UI引用")]
    [SerializeField] private Image staticIcon; // 静态图标Image组件
    [SerializeField] private Animator animatorComponent; // 动画Animator组件（需要在TreasureIcon上添加）
    
    [Header("UI上下文")]
    [SerializeField] private UIContextType uiContext = UIContextType.TreasureUI; // 当前所在界面类型
    
    [Header("当前加载状态")]
    [SerializeField] private bool isCurrentlyAnimated = false; // 当前是否显示动画
    [SerializeField] private string currentLoadedPath = ""; // 当前加载的资源路径
    
    // Addressables异步操作句柄
    private AsyncOperationHandle<Sprite> spriteHandle;
    private AsyncOperationHandle<RuntimeAnimatorController> animatorHandle;
    private bool hasValidHandles = false;
    
    private void Awake()
    {
        // 自动获取组件
        if (staticIcon == null)
            staticIcon = GetComponent<Image>();
        
        if (animatorComponent == null)
            animatorComponent = GetComponent<Animator>();
    }
    
    /// <summary>
    /// 设置UI上下文类型（在加载图标前调用）
    /// </summary>
    public void SetUIContext(UIContextType context)
    {
        uiContext = context;
    }
    
    /// <summary>
    /// 根据配置和UI上下文应用图标尺寸
    /// </summary>
    private void ApplyIconSize(ConfigSystem.TreasureConfig config)
    {
        Debug.Log($"[TreasureIconLoader] ========== ApplyIconSize 被调用 ==========");
        Debug.Log($"[TreasureIconLoader] GameObject: {gameObject.name}");
        Debug.Log($"[TreasureIconLoader] 完整路径: {GetGameObjectPath()}");
        
        if (config == null)
        {
            Debug.LogError($"[TreasureIconLoader] ❌ config为null！");
            return;
        }
        
        Debug.Log($"[TreasureIconLoader] 配置宝物: {config.Name} ({config.DisplayName})");
        
        RectTransform rectTransform = GetComponent<RectTransform>();
        if (rectTransform == null)
        {
            Debug.LogError($"[TreasureIconLoader] ❌ 未找到RectTransform组件，无法设置尺寸");
            return;
        }
        
        // 记录设置前的尺寸
        Vector2 sizeBefore = rectTransform.sizeDelta;
        Debug.Log($"[TreasureIconLoader] 📏 设置前尺寸: {sizeBefore}");
        
        // 打印配置中的所有尺寸字段
        Debug.Log($"[TreasureIconLoader] 📋 配置尺寸数据:");
        Debug.Log($"[TreasureIconLoader]   - TreasureUIWidth: {config.TreasureUIWidth}");
        Debug.Log($"[TreasureIconLoader]   - TreasureUIHeight: {config.TreasureUIHeight}");
        Debug.Log($"[TreasureIconLoader]   - DetailUIWidth: {config.DetailUIWidth}");
        Debug.Log($"[TreasureIconLoader]   - DetailUIHeight: {config.DetailUIHeight}");
        Debug.Log($"[TreasureIconLoader]   - BattleUIWidth: {config.BattleUIWidth}");
        Debug.Log($"[TreasureIconLoader]   - BattleUIHeight: {config.BattleUIHeight}");
        Debug.Log($"[TreasureIconLoader]   - FormationUIWidth: {config.FormationUIWidth}");
        Debug.Log($"[TreasureIconLoader]   - FormationUIHeight: {config.FormationUIHeight}");
        
        // 打印当前UI上下文
        Debug.Log($"[TreasureIconLoader] 🎯 当前UI上下文: {uiContext}");
        
        // 根据UI上下文选择对应的尺寸
        int width = 500;
        int height = 500;
        
        switch (uiContext)
        {
            case UIContextType.TreasureUI:
                width = config.TreasureUIWidth;
                height = config.TreasureUIHeight;
                Debug.Log($"[TreasureIconLoader] ✅ 选择TreasureUI尺寸: {width}x{height}");
                break;
            case UIContextType.DetailUI:
                width = config.DetailUIWidth;
                height = config.DetailUIHeight;
                Debug.Log($"[TreasureIconLoader] ✅ 选择DetailUI尺寸: {width}x{height}");
                break;
            case UIContextType.BattleUI:
                width = config.BattleUIWidth;
                height = config.BattleUIHeight;
                Debug.Log($"[TreasureIconLoader] ✅ 选择BattleUI尺寸: {width}x{height}");
                break;
            case UIContextType.FormationUI:
                width = config.FormationUIWidth;
                height = config.FormationUIHeight;
                Debug.Log($"[TreasureIconLoader] ✅ 选择FormationUI尺寸: {width}x{height}");
                break;
        }
        
        // 设置RectTransform的sizeDelta
        rectTransform.sizeDelta = new Vector2(width, height);
        
        // 检查是否有Layout组件干扰
        var layoutElement = GetComponent<UnityEngine.UI.LayoutElement>();
        var contentSizeFitter = GetComponent<UnityEngine.UI.ContentSizeFitter>();
        var aspectRatioFitter = GetComponent<UnityEngine.UI.AspectRatioFitter>();
        
        if (layoutElement != null)
        {
            Debug.LogWarning($"[TreasureIconLoader] ⚠️ 检测到LayoutElement组件！");
            Debug.LogWarning($"[TreasureIconLoader]    preferredWidth: {layoutElement.preferredWidth}");
            Debug.LogWarning($"[TreasureIconLoader]    preferredHeight: {layoutElement.preferredHeight}");
        }
        
        if (contentSizeFitter != null)
        {
            Debug.LogWarning($"[TreasureIconLoader] ⚠️ 检测到ContentSizeFitter组件！");
            Debug.LogWarning($"[TreasureIconLoader]    horizontalFit: {contentSizeFitter.horizontalFit}");
            Debug.LogWarning($"[TreasureIconLoader]    verticalFit: {contentSizeFitter.verticalFit}");
        }
        
        if (aspectRatioFitter != null)
        {
            Debug.LogWarning($"[TreasureIconLoader] ⚠️ 检测到AspectRatioFitter组件！");
            Debug.LogWarning($"[TreasureIconLoader]    aspectMode: {aspectRatioFitter.aspectMode}");
            Debug.LogWarning($"[TreasureIconLoader]    aspectRatio: {aspectRatioFitter.aspectRatio}");
        }
        
        // 立即读取验证
        Vector2 sizeAfter = rectTransform.sizeDelta;
        Debug.Log($"[TreasureIconLoader] 📏 设置后尺寸: {sizeAfter}");
        
        // 验证是否设置成功
        if (Mathf.Abs(sizeAfter.x - width) < 0.1f && Mathf.Abs(sizeAfter.y - height) < 0.1f)
        {
            Debug.Log($"[TreasureIconLoader] ✅✅✅ 尺寸设置成功: {config.Name} ({config.DisplayName}) 在 {uiContext} = {width}x{height}");
        }
        else
        {
            Debug.LogError($"[TreasureIconLoader] ❌❌❌ 尺寸设置失败！");
            Debug.LogError($"[TreasureIconLoader]    目标: {width}x{height}");
            Debug.LogError($"[TreasureIconLoader]    实际: {sizeAfter}");
            Debug.LogError($"[TreasureIconLoader]    可能原因: Layout组件、父节点约束、或Anchors设置");
        }
        
        // 检查Anchors设置
        Debug.Log($"[TreasureIconLoader] 🔍 RectTransform详细信息:");
        Debug.Log($"[TreasureIconLoader]    anchorMin: {rectTransform.anchorMin}");
        Debug.Log($"[TreasureIconLoader]    anchorMax: {rectTransform.anchorMax}");
        Debug.Log($"[TreasureIconLoader]    pivot: {rectTransform.pivot}");
        Debug.Log($"[TreasureIconLoader]    sizeDelta: {rectTransform.sizeDelta}");
        Debug.Log($"[TreasureIconLoader]    rect.size: {rectTransform.rect.size}");
        
        Debug.Log($"[TreasureIconLoader] ========================================");
    }
    
    /// <summary>
    /// 获取GameObject的完整路径
    /// </summary>
    private string GetGameObjectPath()
    {
        string path = gameObject.name;
        Transform parent = transform.parent;
        while (parent != null)
        {
            path = parent.name + "/" + path;
            parent = parent.parent;
        }
        return path;
    }
    
    /// <summary>
    /// 加载宝物图标（主入口）
    /// </summary>
    /// <param name="treasureInstance">宝物实例</param>
    public void LoadTreasureIcon(TreasureInstance treasureInstance)
    {
        if (treasureInstance == null || treasureInstance.Template == null)
        {
            Debug.LogWarning("[TreasureIconLoader] 宝物实例或模板为空，无法加载图标");
            return;
        }
        
        // 获取配置
        var config = ConfigSystem.ConfigManager.Instance?.GetTreasureConfigByName(treasureInstance.TreasureID);
        if (config == null)
        {
            Debug.LogWarning($"[TreasureIconLoader] 无法找到宝物配置: {treasureInstance.TreasureID}");
            return;
        }
        
        // 🆕 应用图标尺寸
        ApplyIconSize(config);
        
        // 判断是否应该显示动画
        // 对于已拥有的宝物，只要配置了IsAnimated=true就显示动画
        // IsAnimatedUnlocked字段保留用于未来可能的"条件解锁动画"功能
        // 🆕 如果是宝物界面（TreasureUI），强制显示静态图
        bool shouldShowAnimation = config.IsAnimated 
                                   && (uiContext != UIContextType.TreasureUI)
                                   ;
        
        Debug.Log($"[TreasureIconLoader] 🎯 {treasureInstance.TreasureID} 动画判定: IsAnimated={config.IsAnimated}, UIContext={uiContext}, 最终显示动画={shouldShowAnimation}");
        
        if (shouldShowAnimation && !string.IsNullOrEmpty(config.AnimatorPath))
        {
            // 加载动态Animator
            Debug.Log($"[TreasureIconLoader] ✅ 准备加载动画: {config.AnimatorPath}");
            LoadAnimatedIcon(config.AnimatorPath);
        }
        else
        {
            // 加载静态Sprite
            Debug.Log($"[TreasureIconLoader] ℹ️ 加载静态图标: {config.IconPath}");
            LoadStaticIcon(config.IconPath);
        }
    }
    
    /// <summary>
    /// 加载宝物图标（Overload：只传treasureID）
    /// 会从PlayerData中查找对应的TreasureInstance，如果找不到则默认显示静态图标
    /// </summary>
    /// <param name="treasureID">宝物ID</param>
    public void LoadTreasureIcon(string treasureID)
    {
        if (string.IsNullOrEmpty(treasureID))
        {
            Debug.LogWarning("[TreasureIconLoader] treasureID为空，无法加载图标");
            return;
        }
        
        Debug.Log($"[TreasureIconLoader] ========== 开始加载宝物图标: {treasureID} ==========");
        
        // 获取配置
        var config = ConfigSystem.ConfigManager.Instance?.GetTreasureConfigByName(treasureID);
        if (config == null)
        {
            Debug.LogWarning($"[TreasureIconLoader] ❌ 无法找到宝物配置: {treasureID}");
            return;
        }
        
        Debug.Log($"[TreasureIconLoader] 📋 配置读取成功:");
        Debug.Log($"  - IsAnimated: {config.IsAnimated}");
        Debug.Log($"  - AnimatorPath: {config.AnimatorPath}");
        Debug.Log($"  - IconPath: {config.IconPath}");
        
        // 🆕 应用图标尺寸
        ApplyIconSize(config);
        
        // 尝试从PlayerData中查找对应的TreasureInstance
        bool isAnimatedUnlocked = false;
        
        var playerData = DigManager.Instance?.Player;
        if (playerData != null && playerData.Inventory != null)
        {
            var treasureInstance = playerData.Inventory.Find(t => t.TreasureID == treasureID);
            if (treasureInstance != null)
            {
                isAnimatedUnlocked = treasureInstance.IsAnimatedUnlocked;
                Debug.Log($"[TreasureIconLoader] 📦 找到PlayerData中的宝物实例:");
                Debug.Log($"  - TreasureID: {treasureInstance.TreasureID}");
                Debug.Log($"  - IsAnimatedUnlocked: {isAnimatedUnlocked}");
            }
            else
            {
                Debug.Log($"[TreasureIconLoader] ⚠️ PlayerData中未找到宝物实例: {treasureID}（将使用默认静态图标）");
            }
        }
        else
        {
            Debug.LogWarning($"[TreasureIconLoader] ⚠️ PlayerData或Inventory为空");
        }
        
        // 判断是否应该显示动画
        // 对于已拥有的宝物，只要配置了IsAnimated=true就显示动画
        // IsAnimatedUnlocked字段保留用于未来可能的"条件解锁动画"功能
        // 🆕 如果是宝物界面（TreasureUI），强制显示静态图
        bool shouldShowAnimation = config.IsAnimated 
                                   && (uiContext != UIContextType.TreasureUI)
                                   ;
        
        Debug.Log($"[TreasureIconLoader] 🎬 动画判定:");
        Debug.Log($"  - config.IsAnimated: {config.IsAnimated}");
        Debug.Log($"  - uiContext: {uiContext}");
        Debug.Log($"  - shouldShowAnimation: {shouldShowAnimation}");
        
        if (shouldShowAnimation && !string.IsNullOrEmpty(config.AnimatorPath))
        {
            // 加载动态Animator
            Debug.Log($"[TreasureIconLoader] ✅ 准备加载动态Animator: {config.AnimatorPath}");
            LoadAnimatedIcon(config.AnimatorPath);
        }
        else
        {
            // 加载静态Sprite
            Debug.Log($"[TreasureIconLoader] ✅ 准备加载静态Sprite: {config.IconPath}");
            LoadStaticIcon(config.IconPath);
        }
    }
    
    /// <summary>
    /// 加载静态图标（Sprite）
    /// </summary>
    private void LoadStaticIcon(string iconPath)
    {
        if (string.IsNullOrEmpty(iconPath))
        {
            Debug.LogWarning("[TreasureIconLoader] 静态图标路径为空");
            return;
        }
        
        // 如果已经加载了相同的静态图标，跳过
        if (!isCurrentlyAnimated && currentLoadedPath == iconPath)
        {
            Debug.Log($"[TreasureIconLoader] 静态图标已加载: {iconPath}，跳过重复加载");
            return;
        }
        
        // 释放之前的资源
        ReleaseResources();
        
        // 禁用Animator
        if (animatorComponent != null)
        {
            animatorComponent.enabled = false;
            animatorComponent.runtimeAnimatorController = null;
        }
        
        // 启用Image并加载Sprite
        if (staticIcon != null)
        {
            staticIcon.enabled = true;
            
            // 通过Addressables加载Sprite
            spriteHandle = Addressables.LoadAssetAsync<Sprite>(iconPath);
            spriteHandle.Completed += handle =>
            {
                if (handle.Status == AsyncOperationStatus.Succeeded)
                {
                    staticIcon.sprite = handle.Result;
                    currentLoadedPath = iconPath;
                    isCurrentlyAnimated = false;
                    hasValidHandles = true;
                    
                    Debug.Log($"[TreasureIconLoader] ✅ 成功加载静态图标: {iconPath}");
                }
                else
                {
                    Debug.LogError($"[TreasureIconLoader] ❌ 加载静态图标失败: {iconPath}");
                }
            };
        }
    }
    
    /// <summary>
    /// 加载动态图标（Animator）
    /// </summary>
    private void LoadAnimatedIcon(string animatorPath)
    {
        Debug.Log($"[TreasureIconLoader] 🎬 LoadAnimatedIcon 被调用，路径: {animatorPath}");
        
        if (string.IsNullOrEmpty(animatorPath))
        {
            Debug.LogWarning("[TreasureIconLoader] ⚠️ 动画路径为空");
            return;
        }
        
        // 如果已经加载了相同的动画，跳过
        if (isCurrentlyAnimated && currentLoadedPath == animatorPath)
        {
            Debug.Log($"[TreasureIconLoader] 动态图标已加载: {animatorPath}，跳过重复加载");
            return;
        }
        
        // 释放之前的资源
        Debug.Log($"[TreasureIconLoader] 🔄 释放之前的资源...");
        ReleaseResources();
        
        // ⚠️ 关键：Image组件必须保持enabled，Animator需要它来显示Sprite！
        // 只清空sprite，但保持Image启用
        if (staticIcon != null)
        {
            staticIcon.sprite = null; // 清空静态sprite
            staticIcon.enabled = true; // ✅ 保持Image启用！Animator需要它！
            Debug.Log($"[TreasureIconLoader] ✅ Image组件已清空sprite但保持启用（Animator需要）");
        }
        
        // 🔧 确保Animator组件存在（重新获取+自动添加）
        // 重新获取，因为可能在Awake之后被其他代码添加了
        animatorComponent = GetComponent<Animator>();
        
        if (animatorComponent == null)
        {
            Debug.LogWarning($"[TreasureIconLoader] ⚠️ Animator组件未找到，自动添加...");
            animatorComponent = gameObject.AddComponent<Animator>();
            Debug.Log($"[TreasureIconLoader] ✅ 已自动添加Animator组件");
        }
        else
        {
            Debug.Log($"[TreasureIconLoader] ✅ Animator组件已存在（可能由其他代码添加）");
        }
        
        // 启用Animator并加载AnimatorController
        if (animatorComponent != null)
        {
            Debug.Log($"[TreasureIconLoader] ✅ Animator组件存在，准备加载Controller...");
            animatorComponent.enabled = true;
            
            // 通过Addressables加载RuntimeAnimatorController
            Debug.Log($"[TreasureIconLoader] 📦 开始Addressables.LoadAssetAsync: {animatorPath}");
            animatorHandle = Addressables.LoadAssetAsync<RuntimeAnimatorController>(animatorPath);
            animatorHandle.Completed += handle =>
            {
                Debug.Log($"[TreasureIconLoader] 📦 Addressables加载回调触发，状态: {handle.Status}");
                
                if (handle.Status == AsyncOperationStatus.Succeeded)
                {
                    if (animatorComponent != null)
                    {
                        animatorComponent.runtimeAnimatorController = handle.Result;
                        currentLoadedPath = animatorPath;
                        isCurrentlyAnimated = true;
                        hasValidHandles = true;
                        
                        Debug.Log($"[TreasureIconLoader] ✅✅✅ 成功加载动态图标: {animatorPath}");
                        Debug.Log($"[TreasureIconLoader]   - Animator.enabled: {animatorComponent.enabled}");
                        Debug.Log($"[TreasureIconLoader]   - Animator.runtimeAnimatorController: {animatorComponent.runtimeAnimatorController?.name}");
                        Debug.Log($"[TreasureIconLoader]   - Animator.isInitialized: {animatorComponent.isInitialized}");
                        Debug.Log($"[TreasureIconLoader]   - Animator所在GameObject: {animatorComponent.gameObject.name}");
                        
                        // 🔍 检查Image组件状态
                        if (staticIcon != null)
                        {
                            Debug.Log($"[TreasureIconLoader]   - Image.enabled: {staticIcon.enabled}");
                            Debug.Log($"[TreasureIconLoader]   - Image.sprite: {staticIcon.sprite?.name ?? "null"}");
                            Debug.Log($"[TreasureIconLoader]   - Image.color: {staticIcon.color}");
                        }
                        
                        // ⚠️ 强制播放动画（如果有默认状态）
                        if (animatorComponent.runtimeAnimatorController != null)
                        {
                            animatorComponent.Play(0, 0, 0f); // 播放第0层的第0个状态
                            Debug.Log($"[TreasureIconLoader]   - 已调用Animator.Play()强制播放动画");
                        }
                    }
                    else
                    {
                        Debug.LogError($"[TreasureIconLoader] ❌ Animator组件在回调时为null！");
                    }
                }
                else
                {
                    Debug.LogError($"[TreasureIconLoader] ❌ 加载动态图标失败: {animatorPath}");
                    Debug.LogError($"[TreasureIconLoader]   - 错误状态: {handle.Status}");
                    if (handle.OperationException != null)
                    {
                        Debug.LogError($"[TreasureIconLoader]   - 异常: {handle.OperationException.Message}");
                    }
                }
            };
        }
        else
        {
            // 🔧 这个分支理论上不应该到达，因为上面已经自动添加了Animator
            Debug.LogError("[TreasureIconLoader] ❌ 严重错误：Animator组件添加失败！");
            Debug.LogError($"[TreasureIconLoader]   - GameObject名称: {gameObject.name}");
            Debug.LogError($"[TreasureIconLoader]   - GameObject路径: {GetGameObjectPath(gameObject)}");
            Debug.LogError($"[TreasureIconLoader]   - 这不应该发生，请检查GameObject是否已被销毁");
        }
    }
    
    /// <summary>
    /// 获取GameObject的完整路径（用于debug）
    /// </summary>
    private string GetGameObjectPath(GameObject obj)
    {
        string path = obj.name;
        Transform parent = obj.transform.parent;
        while (parent != null)
        {
            path = parent.name + "/" + path;
            parent = parent.parent;
        }
        return path;
    }
    
    /// <summary>
    /// 释放Addressables资源
    /// </summary>
    private void ReleaseResources()
    {
        if (hasValidHandles)
        {
            if (spriteHandle.IsValid())
            {
                Addressables.Release(spriteHandle);
                Debug.Log($"[TreasureIconLoader] 释放静态图标资源: {currentLoadedPath}");
            }
            
            if (animatorHandle.IsValid())
            {
                Addressables.Release(animatorHandle);
                Debug.Log($"[TreasureIconLoader] 释放动态图标资源: {currentLoadedPath}");
            }
            
            hasValidHandles = false;
        }
        
        currentLoadedPath = "";
    }
    
    private void OnDestroy()
    {
        // 组件销毁时释放资源
        ReleaseResources();
    }
}
