using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

/// <summary>
/// 展览界面宝物Sprite加载器（用于SpriteRenderer）
/// 支持动态动画和静态图标，并自动规范化sprite大小
/// 🆕 支持从配置读取每个宝物的独立尺寸设置
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class TreasureShowcaseSpriteLoader : MonoBehaviour
{
    [Header("大小限制（备用，优先使用配置）")]
    [Tooltip("最大宽度（Unity单位），当配置不可用时使用")]
    [SerializeField] private float maxWidth = 3f;
    
    [Tooltip("最大高度（Unity单位），当配置不可用时使用")]
    [SerializeField] private float maxHeight = 3f;
    
    [Header("尺寸配置")]
    [Tooltip("是否使用配置的尺寸（否则使用maxWidth/maxHeight）")]
    [SerializeField] private bool useConfigSize = true;
    
    private SpriteRenderer spriteRenderer;
    private Animator animatorComponent;
    
    // Addressables资源句柄（用于内存管理）
    private AsyncOperationHandle<RuntimeAnimatorController> animatorHandle;
    private AsyncOperationHandle<Sprite> spriteHandle;
    
    private void Awake()
    {
        Debug.Log($"[TreasureShowcaseSpriteLoader] ========== Awake 初始化 ==========");
        Debug.Log($"[TreasureShowcaseSpriteLoader] GameObject: {gameObject.name}");
        Debug.Log($"[TreasureShowcaseSpriteLoader] 完整路径: {GetFullPath(transform)}");
        
        spriteRenderer = GetComponent<SpriteRenderer>();
        animatorComponent = GetComponent<Animator>();
        
        Debug.Log($"[TreasureShowcaseSpriteLoader] 初始组件状态:");
        Debug.Log($"[TreasureShowcaseSpriteLoader]    SpriteRenderer: {(spriteRenderer != null ? "✓" : "❌ 缺失！")}");
        Debug.Log($"[TreasureShowcaseSpriteLoader]    Animator: {(animatorComponent != null ? "✓" : "需要添加")}");
        
        // 如果没有Animator组件，自动添加
        if (animatorComponent == null)
        {
            animatorComponent = gameObject.AddComponent<Animator>();
            animatorComponent.enabled = true;
            Debug.Log($"[TreasureShowcaseSpriteLoader] ✅ 自动添加Animator组件");
        }
        
        // 警告：如果没有SpriteRenderer，这个组件将无法工作
        if (spriteRenderer == null)
        {
            Debug.LogError($"[TreasureShowcaseSpriteLoader] ❌❌❌ 严重错误：此GameObject没有SpriteRenderer组件！");
            Debug.LogError($"[TreasureShowcaseSpriteLoader] 组件添加到了错误的GameObject上！");
            Debug.LogError($"[TreasureShowcaseSpriteLoader] 应该添加到有SpriteRenderer的GameObject上（Treasure_Sprite）");
        }
        else
        {
            // 🔧🔧🔧 关键修复：在Awake时就强制设置Sorting Layer！
            Debug.LogWarning($"[TreasureShowcaseSpriteLoader] 🔧 Awake时强制设置Sorting Layer");
            Debug.LogWarning($"[TreasureShowcaseSpriteLoader]    修改前: sortingLayer='{spriteRenderer.sortingLayerName}', sortingOrder={spriteRenderer.sortingOrder}");
            
            spriteRenderer.sortingLayerName = "Default";
            spriteRenderer.sortingOrder = 100;
            
            Debug.Log($"[TreasureShowcaseSpriteLoader]    修改后: sortingLayer='{spriteRenderer.sortingLayerName}', sortingOrder={spriteRenderer.sortingOrder}");
            
            // 🔧 强制设置Z位置
            Vector3 worldPos = transform.position;
            if (worldPos.z >= 0)
            {
                transform.position = new Vector3(worldPos.x, worldPos.y, -1f);
                Debug.Log($"[TreasureShowcaseSpriteLoader]    Z位置修正: {worldPos.z} -> -1");
            }
        }
        
        Debug.Log($"[TreasureShowcaseSpriteLoader] ========== Awake 完成 ==========");
    }
    
    /// <summary>
    /// 获取GameObject的完整路径（用于调试）
    /// </summary>
    private string GetFullPath(Transform transform)
    {
        string path = transform.name;
        while (transform.parent != null)
        {
            transform = transform.parent;
            path = transform.name + "/" + path;
        }
        return path;
    }
    
    /// <summary>
    /// 加载宝物图标
    /// </summary>
    public void LoadTreasureIcon(TreasureInstance treasureInstance)
    {
        if (treasureInstance == null)
        {
            Debug.LogWarning("[TreasureShowcaseSpriteLoader] treasureInstance为空");
            return;
        }
        
        // 释放之前的资源
        ReleaseResources();
        
        // 获取配置
        var config = ConfigSystem.ConfigManager.Instance?.GetTreasureConfigByName(treasureInstance.TreasureID);
        if (config == null)
        {
            Debug.LogWarning($"[TreasureShowcaseSpriteLoader] 无法找到宝物配置: {treasureInstance.TreasureID}");
            return;
        }
        
        // 判断是否显示动画
        bool shouldShowAnimation = config.IsAnimated;
        
        Debug.Log($"[TreasureShowcaseSpriteLoader] 🎯 {treasureInstance.TreasureID} 动画判定: IsAnimated={config.IsAnimated}, 最终显示动画={shouldShowAnimation}");
        
        if (shouldShowAnimation && !string.IsNullOrEmpty(config.AnimatorPath))
        {
            // 加载动态Animator
            LoadAnimatedIcon(config.AnimatorPath, config);
        }
        else
        {
            // 加载静态Sprite
            LoadStaticIcon(config.IconPath, config);
        }
    }
    
    /// <summary>
    /// 加载动态图标（Animator）- 使用同步加载避免GameObject被销毁
    /// </summary>
    private void LoadAnimatedIcon(string animatorPath, ConfigSystem.TreasureConfig config = null)
    {
        Debug.Log($"[TreasureShowcaseSpriteLoader] ========== 开始加载动态图标（同步） ==========");
        Debug.Log($"[TreasureShowcaseSpriteLoader] 原始路径: '{animatorPath}'");
        
        // 移除可能的GroupName
        string cleanPath = animatorPath;
        if (cleanPath.Contains("/"))
        {
            cleanPath = cleanPath.Substring(cleanPath.LastIndexOf('/') + 1);
            Debug.Log($"[TreasureShowcaseSpriteLoader] 移除GroupName后: '{cleanPath}'");
        }
        
        Debug.Log($"[TreasureShowcaseSpriteLoader] 🚀 同步加载: {cleanPath}");
        Debug.Log($"[TreasureShowcaseSpriteLoader] GameObject: {gameObject.name}");
        Debug.Log($"[TreasureShowcaseSpriteLoader] SpriteRenderer: {(spriteRenderer != null ? "✓" : "✗")}");
        Debug.Log($"[TreasureShowcaseSpriteLoader] Animator: {(animatorComponent != null ? "✓" : "✗")}");
        
        try
        {
            // ✅ 使用同步加载（WaitForCompletion）
            animatorHandle = Addressables.LoadAssetAsync<RuntimeAnimatorController>(cleanPath);
            RuntimeAnimatorController controller = animatorHandle.WaitForCompletion();
            
            if (controller != null && animatorComponent != null && spriteRenderer != null)
            {
                // 设置Animator Controller
                animatorComponent.runtimeAnimatorController = controller;
                animatorComponent.enabled = true;
                
                // 确保SpriteRenderer启用
                spriteRenderer.enabled = true;
                
                // 播放动画
                animatorComponent.Play(0, 0, 0f);
                
                // 应用大小限制
                ApplySizeConstraints(config);
                
                Debug.Log($"[TreasureShowcaseSpriteLoader] ✅✅✅ 成功加载动态图标: {cleanPath}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] Animator Controller: {controller.name}");
                
                // 🔍 关键诊断：检查渲染状态
                Debug.Log($"[TreasureShowcaseSpriteLoader] ========== 渲染状态诊断 ==========");
                Debug.Log($"[TreasureShowcaseSpriteLoader] SpriteRenderer.enabled: {spriteRenderer.enabled}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] SpriteRenderer.sprite: {(spriteRenderer.sprite != null ? spriteRenderer.sprite.name : "❌ NULL")}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] SpriteRenderer.color: {spriteRenderer.color}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] SpriteRenderer.sortingLayerName: {spriteRenderer.sortingLayerName}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] SpriteRenderer.sortingOrder: {spriteRenderer.sortingOrder}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] GameObject.layer: {LayerMask.LayerToName(gameObject.layer)}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] Transform.position: {transform.position}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] Transform.localPosition: {transform.localPosition}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] Transform.localScale: {transform.localScale}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] Animator.enabled: {animatorComponent.enabled}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] Animator.isActiveAndEnabled: {animatorComponent.isActiveAndEnabled}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] Animator.runtimeAnimatorController: {animatorComponent.runtimeAnimatorController.name}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] GameObject.activeSelf: {gameObject.activeSelf}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] GameObject.activeInHierarchy: {gameObject.activeInHierarchy}");
                
                // 🔧 强制修复：改为Default Sorting Layer
                Debug.LogWarning($"[TreasureShowcaseSpriteLoader] ⚠️⚠️⚠️ 【动态图标】当前sortingLayer是'{spriteRenderer.sortingLayerName}'，强制改为'Default'");
                spriteRenderer.sortingLayerName = "Default";
                spriteRenderer.sortingOrder = 100; // 设置高优先级
                Debug.Log($"[TreasureShowcaseSpriteLoader] ✅ 已修改为 sortingLayer='Default', sortingOrder=100");
                
                // 🔧 强制修复：确保Z位置在相机前面
                Vector3 worldPos = transform.position;
                Debug.LogWarning($"[TreasureShowcaseSpriteLoader] ⚠️ 当前世界Z位置: {worldPos.z}");
                if (worldPos.z >= 0)
                {
                    transform.position = new Vector3(worldPos.x, worldPos.y, -1f);
                    Debug.Log($"[TreasureShowcaseSpriteLoader] ✅ 已强制调整Z位置到-1: {transform.position}");
                }
                else
                {
                    Debug.Log($"[TreasureShowcaseSpriteLoader] ℹ️ Z位置正常: {worldPos.z}");
                }
            }
            else
            {
                Debug.LogError($"[TreasureShowcaseSpriteLoader] ❌ 加载失败");
                Debug.LogError($"[TreasureShowcaseSpriteLoader]    Controller: {(controller != null ? "✓" : "✗")}");
                Debug.LogError($"[TreasureShowcaseSpriteLoader]    AnimatorComponent: {(animatorComponent != null ? "✓" : "✗")}");
                Debug.LogError($"[TreasureShowcaseSpriteLoader]    SpriteRenderer: {(spriteRenderer != null ? "✓" : "✗")}");
                
                // 回退：使用静态图标
                Debug.LogWarning($"[TreasureShowcaseSpriteLoader] ⚠️ 回退到静态加载");
                LoadStaticIconFallback();
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[TreasureShowcaseSpriteLoader] ❌❌❌ 加载异常: {e.Message}");
            Debug.LogError($"[TreasureShowcaseSpriteLoader] Stack: {e.StackTrace}");
            
            // 回退：使用静态图标
            LoadStaticIconFallback();
        }
    }
    
    /// <summary>
    /// 加载静态图标（Sprite）- 使用同步加载避免GameObject被销毁
    /// </summary>
    private void LoadStaticIcon(string iconPath, ConfigSystem.TreasureConfig config = null)
    {
        Debug.Log($"[TreasureShowcaseSpriteLoader] ========== 开始加载静态图标（同步） ==========");
        Debug.Log($"[TreasureShowcaseSpriteLoader] 原始路径: '{iconPath}'");
        
        // 移除可能的GroupName
        string cleanPath = iconPath;
        if (cleanPath.Contains("/"))
        {
            cleanPath = cleanPath.Substring(cleanPath.LastIndexOf('/') + 1);
            Debug.Log($"[TreasureShowcaseSpriteLoader] 移除GroupName后: '{cleanPath}'");
        }
        
        Debug.Log($"[TreasureShowcaseSpriteLoader] 🚀 同步加载: {cleanPath}");
        Debug.Log($"[TreasureShowcaseSpriteLoader] GameObject: {gameObject.name}");
        Debug.Log($"[TreasureShowcaseSpriteLoader] SpriteRenderer: {(spriteRenderer != null ? "✓" : "✗")}");
        
        // 禁用Animator
        if (animatorComponent != null)
        {
            animatorComponent.enabled = false;
            animatorComponent.runtimeAnimatorController = null;
            Debug.Log($"[TreasureShowcaseSpriteLoader] ✓ 已禁用Animator");
        }
        
        try
        {
            // ✅ 使用同步加载（WaitForCompletion）
            spriteHandle = Addressables.LoadAssetAsync<Sprite>(cleanPath);
            Sprite sprite = spriteHandle.WaitForCompletion();
            
            if (sprite != null && spriteRenderer != null)
            {
                spriteRenderer.sprite = sprite;
                spriteRenderer.enabled = true;
                
                // 应用大小限制
                ApplySizeConstraints(config);
                
                Debug.Log($"[TreasureShowcaseSpriteLoader] ✅✅✅ 成功加载静态图标: {cleanPath}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] Sprite Name: {sprite.name}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] Sprite Size: {sprite.rect.width}x{sprite.rect.height}");
                
                // 🔍 关键诊断：检查渲染状态
                Debug.Log($"[TreasureShowcaseSpriteLoader] ========== 渲染状态诊断 ==========");
                Debug.Log($"[TreasureShowcaseSpriteLoader] SpriteRenderer.enabled: {spriteRenderer.enabled}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] SpriteRenderer.sprite: {(spriteRenderer.sprite != null ? spriteRenderer.sprite.name : "❌ NULL")}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] SpriteRenderer.color: {spriteRenderer.color}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] SpriteRenderer.sortingLayerName: {spriteRenderer.sortingLayerName}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] SpriteRenderer.sortingOrder: {spriteRenderer.sortingOrder}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] GameObject.layer: {LayerMask.LayerToName(gameObject.layer)}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] Transform.position: {transform.position}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] Transform.localPosition: {transform.localPosition}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] Transform.localScale: {transform.localScale}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] GameObject.activeSelf: {gameObject.activeSelf}");
                Debug.Log($"[TreasureShowcaseSpriteLoader] GameObject.activeInHierarchy: {gameObject.activeInHierarchy}");
                
                // 🔧 强制修复：改为Default Sorting Layer
                Debug.LogWarning($"[TreasureShowcaseSpriteLoader] ⚠️⚠️⚠️ 【静态图标】当前sortingLayer是'{spriteRenderer.sortingLayerName}'，强制改为'Default'");
                spriteRenderer.sortingLayerName = "Default";
                spriteRenderer.sortingOrder = 100; // 设置高优先级
                Debug.Log($"[TreasureShowcaseSpriteLoader] ✅ 已修改为 sortingLayer='Default', sortingOrder=100");
                
                // 🔧 强制修复：确保Z位置在相机前面
                Vector3 worldPos = transform.position;
                Debug.LogWarning($"[TreasureShowcaseSpriteLoader] ⚠️ 当前世界Z位置: {worldPos.z}");
                if (worldPos.z >= 0)
                {
                    transform.position = new Vector3(worldPos.x, worldPos.y, -1f);
                    Debug.Log($"[TreasureShowcaseSpriteLoader] ✅ 已强制调整Z位置到-1: {transform.position}");
                }
                else
                {
                    Debug.Log($"[TreasureShowcaseSpriteLoader] ℹ️ Z位置正常: {worldPos.z}");
                }
            }
            else
            {
                Debug.LogError($"[TreasureShowcaseSpriteLoader] ❌ 加载失败");
                Debug.LogError($"[TreasureShowcaseSpriteLoader]    Sprite: {(sprite != null ? "✓" : "✗")}");
                Debug.LogError($"[TreasureShowcaseSpriteLoader]    SpriteRenderer: {(spriteRenderer != null ? "✓" : "✗")}");
            }
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[TreasureShowcaseSpriteLoader] ❌❌❌ 加载异常: {e.Message}");
            Debug.LogError($"[TreasureShowcaseSpriteLoader] Stack: {e.StackTrace}");
        }
    }
    
    /// <summary>
    /// 回退方法：当动态加载失败时使用当前宝物的静态图标
    /// </summary>
    private void LoadStaticIconFallback()
    {
        // 尝试使用SpriteRenderer当前的sprite（如果已经有的话）
        if (spriteRenderer != null && spriteRenderer.sprite != null)
        {
            Debug.Log($"[TreasureShowcaseSpriteLoader] 使用现有sprite作为回退");
            spriteRenderer.enabled = true;
            ApplySizeConstraints();
        }
        else
        {
            Debug.LogWarning($"[TreasureShowcaseSpriteLoader] 回退失败：没有可用的sprite");
        }
    }
    
    /// <summary>
    /// 应用大小限制，确保sprite不超过指定尺寸
    /// 🆕 支持从配置读取每个宝物的独立尺寸
    /// </summary>
    private void ApplySizeConstraints(ConfigSystem.TreasureConfig config = null)
    {
        if (spriteRenderer == null || spriteRenderer.sprite == null)
            return;
        
        // 获取sprite的原始尺寸（像素）
        Sprite sprite = spriteRenderer.sprite;
        float pixelWidth = sprite.rect.width;
        float pixelHeight = sprite.rect.height;
        float pixelsPerUnit = sprite.pixelsPerUnit;
        
        // 计算在Unity世界空间中的实际尺寸
        float actualWidth = pixelWidth / pixelsPerUnit;
        float actualHeight = pixelHeight / pixelsPerUnit;
        
        // 确定目标尺寸（从配置或使用默认值）
        float targetWidth = maxWidth;
        float targetHeight = maxHeight;
        
        if (useConfigSize && config != null)
        {
            // 🆕 使用配置的尺寸（展览界面使用TreasureUI尺寸，而非DetailUI）
            // 将像素尺寸转换为Unity单位（假设100像素 = 1单位）
            targetWidth = config.TreasureUIWidth / 100f;
            targetHeight = config.TreasureUIHeight / 100f;
            Debug.Log($"[TreasureShowcaseSpriteLoader] 📐 使用展览配置尺寸: {config.TreasureUIWidth}x{config.TreasureUIHeight}px = {targetWidth:F2}x{targetHeight:F2}单位");
        }
        else
        {
            Debug.Log($"[TreasureShowcaseSpriteLoader] 📐 使用默认尺寸: {maxWidth:F2} x {maxHeight:F2} 单位");
        }
        
        Debug.Log($"[TreasureShowcaseSpriteLoader] 原始尺寸: {actualWidth:F2} x {actualHeight:F2} 单位");
        Debug.Log($"[TreasureShowcaseSpriteLoader] 目标尺寸: {targetWidth:F2} x {targetHeight:F2} 单位");
        
        // 计算缩放比例
        float scaleX = targetWidth / actualWidth;
        float scaleY = targetHeight / actualHeight;
        float finalScale = Mathf.Min(scaleX, scaleY); // 保持宽高比
        
        // 应用缩放
        transform.localScale = new Vector3(finalScale, finalScale, 1f);
        
        Debug.Log($"[TreasureShowcaseSpriteLoader] ✅ 应用缩放: {finalScale:F2} (最终尺寸: {actualWidth * finalScale:F2} x {actualHeight * finalScale:F2})");
    }
    
    /// <summary>
    /// 释放Addressables资源
    /// </summary>
    private void ReleaseResources()
    {
        if (animatorHandle.IsValid())
        {
            Addressables.Release(animatorHandle);
        }
        
        if (spriteHandle.IsValid())
        {
            Addressables.Release(spriteHandle);
        }
    }
    
    private void OnDestroy()
    {
        ReleaseResources();
    }
}

