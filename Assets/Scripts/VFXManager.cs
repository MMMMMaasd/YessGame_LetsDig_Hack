using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

public class VFXManager : MonoBehaviour
{
    public static VFXManager Instance { get; private set; }
    
    [System.Serializable]
    public class VFXEntry
    {
        public string name;        // 特效名称，如"BlockBreak"
        public GameObject prefab;  // 特效预制体
        [Tooltip("特效的首选缩放值，用于UI特效播放时。0或负数表示使用目标UI的缩放")]
        public float preferredScale = 1f; // 特效的首选缩放值
        // 移除：public AudioClip soundEffect; // 音效现在由SFXManager管理
    }
    
    [Header("特效配置")]
    public List<VFXEntry> vfxList = new List<VFXEntry>();
    
    private Dictionary<string, GameObject> vfxCache;
    private Dictionary<string, float> vfxScaleCache; // 缓存每个特效的首选缩放值
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeCache();
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    private void InitializeCache()
    {
        vfxCache = new Dictionary<string, GameObject>();
        vfxScaleCache = new Dictionary<string, float>();
        
        // 初始化特效缓存
        foreach (var entry in vfxList)
        {
            if (!string.IsNullOrEmpty(entry.name) && entry.prefab != null)
            {
                vfxCache[entry.name] = entry.prefab;
                vfxScaleCache[entry.name] = entry.preferredScale;
                // Debug.Log($"VFXManager: 注册特效 '{entry.name}' 首选缩放: {entry.preferredScale}");
            }
        }
        
        Debug.Log($"VFXManager: 总共注册了 {vfxCache.Count} 个特效");
    }
    
    // 核心播放接口
    public static void Play(string vfxName, Vector3 position)
    {
        if (Instance == null) 
        {
            Debug.LogWarning("VFXManager实例不存在，无法播放特效");
            return;
        }
        
        if (Instance.vfxCache.TryGetValue(vfxName, out GameObject prefab))
        {
            GameObject vfx = Instantiate(prefab, position, Quaternion.identity);
            Destroy(vfx, 3f); // 3秒后自动销毁
            Debug.Log($"播放特效: {vfxName} 在位置 {position}");
            
            // 播放对应音效（通过SFXManager）
            SFXManager.PlaySFX(vfxName);
        }
        else
        {
            Debug.LogWarning($"特效 '{vfxName}' 未找到");
        }
    }
    
    // 带旋转的播放接口
    public static void Play(string vfxName, Vector3 position, Quaternion rotation)
    {
        if (Instance == null) 
        {
            Debug.LogWarning("VFXManager实例不存在，无法播放特效");
            return;
        }
        
        if (Instance.vfxCache.TryGetValue(vfxName, out GameObject prefab))
        {
            GameObject vfx = Instantiate(prefab, position, rotation);
            Destroy(vfx, 3f); // 3秒后自动销毁
            Debug.Log($"播放特效: {vfxName} 在位置 {position} 旋转 {rotation}");
        }
        else
        {
            Debug.LogWarning($"特效 '{vfxName}' 未找到");
        }
    }
    
    // 带缩放的播放接口
    public static void Play(string vfxName, Vector3 position, Vector3 scale)
    {
        if (Instance == null) 
        {
            Debug.LogWarning("VFXManager实例不存在，无法播放特效");
            return;
        }
        
        if (Instance.vfxCache.TryGetValue(vfxName, out GameObject prefab))
        {
            GameObject vfx = Instantiate(prefab, position, Quaternion.identity);
            vfx.transform.localScale = scale;
            Destroy(vfx, 3f); // 3秒后自动销毁
            Debug.Log($"播放特效: {vfxName} 在位置 {position} 缩放 {scale}");
            
            // 播放对应音效（通过SFXManager）
            SFXManager.PlaySFX(vfxName);
        }
        else
        {
            Debug.LogWarning($"特效 '{vfxName}' 未找到");
        }
    }
    
    // UI特效播放接口 - 指定父级
    public static void PlayUI(string vfxName, Transform parent, Vector3 localPosition)
    {
        if (Instance == null) 
        {
            Debug.LogWarning("VFXManager实例不存在，无法播放特效");
            return;
        }
        
        if (Instance.vfxCache.TryGetValue(vfxName, out GameObject prefab))
        {
            GameObject vfx = Instantiate(prefab, parent);
            vfx.transform.localPosition = localPosition;
            Destroy(vfx, 3f); // 3秒后自动销毁
            Debug.Log($"播放UI特效: {vfxName} 在父级 {parent.name} 位置 {localPosition}");
            
            // 播放对应音效（通过SFXManager）
            SFXManager.PlaySFX(vfxName);
        }
        else
        {
            Debug.LogWarning($"特效 '{vfxName}' 未找到");
        }
    }
    
    // UI特效播放接口 - 跟随UI元素
    public static void PlayUI(string vfxName, RectTransform targetUI)
    {
        if (Instance == null) 
        {
            Debug.LogWarning("VFXManager实例不存在，无法播放特效");
            return;
        }
        
        if (Instance.vfxCache.TryGetValue(vfxName, out GameObject prefab))
        {
            // 找到Grid父级（Board下的Grid层级）
            Transform gridParent = targetUI.parent;
            if (gridParent == null)
            {
                Debug.LogError("找不到Grid父级，无法播放UI特效");
                return;
            }
            
            // 在Grid下创建特效
            GameObject vfx = Instantiate(prefab, gridParent);
            
            
            // 设置位置为UI元素的位置
            RectTransform vfxRect = vfx.GetComponent<RectTransform>();
            if (vfxRect != null)
            {
                // 复制UI元素的锚点和大小属性
                vfxRect.sizeDelta = targetUI.sizeDelta;
                vfxRect.anchorMin = targetUI.anchorMin;
                vfxRect.anchorMax = targetUI.anchorMax;
                vfxRect.localScale = targetUI.localScale;
                vfxRect.localRotation = targetUI.localRotation;
                
                // 🎯 保持特效预制体原本的pivot，根据pivot差异计算位置偏移
                Vector2 targetSize = targetUI.sizeDelta;
                Vector2 targetPivot = targetUI.pivot;
                Vector2 vfxPivot = vfxRect.pivot; // 保持特效预制体原本的pivot
                
                // 计算pivot差异导致的偏移量
                Vector2 pivotOffset = new Vector2(
                    (vfxPivot.x - targetPivot.x) * targetSize.x,
                    (vfxPivot.y - targetPivot.y) * targetSize.y
                );
                
                // 设置特效位置 = 目标位置 + pivot偏移
                vfxRect.anchoredPosition = targetUI.anchoredPosition + pivotOffset;
            }
            else
            {
                // 如果没有RectTransform，使用本地坐标
                vfx.transform.localPosition = targetUI.localPosition;
                vfx.transform.localScale = targetUI.localScale;
                vfx.transform.localRotation = targetUI.localRotation;
            }
            
            Destroy(vfx, 3f); // 3秒后自动销毁
            Debug.Log($"播放UI特效: {vfxName} 跟随UI元素 {targetUI.name} 在Grid下");
            
            // 播放对应音效（通过SFXManager）
            SFXManager.PlaySFX(vfxName);
        }
        else
        {
            Debug.LogWarning($"特效 '{vfxName}' 未找到");
        }
    }
    
    // UI特效播放接口 - 在指定Canvas下播放
    public static void PlayUI(string vfxName, Canvas canvas, Vector3 worldPosition)
    {
        if (Instance == null) 
        {
            Debug.LogWarning("VFXManager实例不存在，无法播放特效");
            return;
        }
        
        if (Instance.vfxCache.TryGetValue(vfxName, out GameObject prefab))
        {
            GameObject vfx = Instantiate(prefab, canvas.transform);
            vfx.transform.position = worldPosition;
            Destroy(vfx, 3f); // 3秒后自动销毁
            Debug.Log($"播放UI特效: {vfxName} 在Canvas {canvas.name} 位置 {worldPosition}");
            
            // 播放对应音效（通过SFXManager）
            SFXManager.PlaySFX(vfxName);
        }
        else
        {
            Debug.LogWarning($"特效 '{vfxName}' 未找到");
        }
    }
    
    // UI特效播放接口 - 只播放视觉特效，不播放音效
    public static void PlayVFXOnly(string vfxName, RectTransform targetUI)
    {
        if (Instance == null) 
        {
            Debug.LogWarning("VFXManager实例不存在，无法播放特效");
            return;
        }
        
        if (Instance.vfxCache.TryGetValue(vfxName, out GameObject prefab))
        {
            // 找到Grid父级（Board下的Grid层级）
            Transform gridParent = targetUI.parent;
            if (gridParent == null)
            {
                Debug.LogError("找不到Grid父级，无法播放UI特效");
                return;
            }
            
            // 在Grid下创建特效
            GameObject vfx = Instantiate(prefab, gridParent);
            
            // 🎯 获取特效的首选缩放值
            float preferredScale = 1f;
            if (Instance.vfxScaleCache.TryGetValue(vfxName, out float configuredScale))
            {
                preferredScale = configuredScale;
            }
            
            // 设置位置为UI元素的位置
            RectTransform vfxRect = vfx.GetComponent<RectTransform>();
            if (vfxRect != null)
            {
                // 复制UI元素的锚点和大小属性
                vfxRect.sizeDelta = targetUI.sizeDelta;
                vfxRect.anchorMin = targetUI.anchorMin;
                vfxRect.anchorMax = targetUI.anchorMax;
                vfxRect.localRotation = targetUI.localRotation;
                
                // 🎯 保持特效预制体原本的pivot，根据pivot差异计算位置偏移
                Vector2 targetSize = targetUI.sizeDelta;
                Vector2 targetPivot = targetUI.pivot;
                Vector2 vfxPivot = vfxRect.pivot; // 保持特效预制体原本的pivot
                
                // 计算pivot差异导致的偏移量
                // 如果目标是左上角(0,1)，特效是中心(0.5,0.5)，需要向右下偏移
                Vector2 pivotOffset = new Vector2(
                    (vfxPivot.x - targetPivot.x) * targetSize.x,
                    (vfxPivot.y - targetPivot.y) * targetSize.y
                );
                
                // 设置特效位置 = 目标位置 + pivot偏移
                vfxRect.anchoredPosition = targetUI.anchoredPosition + pivotOffset;
                
                // ✨ 使用首选缩放值（如果配置为0或负数，则使用targetUI的缩放）
                if (preferredScale > 0)
                {
                    vfxRect.localScale = Vector3.one * preferredScale;
                }
                else
                {
                    vfxRect.localScale = targetUI.localScale;
                }
                
                Debug.Log($"[VFXManager] 特效位置计算: 目标Pivot={targetPivot}, 特效Pivot={vfxPivot}, 偏移={pivotOffset}, 最终位置={vfxRect.anchoredPosition}");
            }
            else
            {
                // 如果没有RectTransform，使用本地坐标
                vfx.transform.localPosition = targetUI.localPosition;
                vfx.transform.localRotation = targetUI.localRotation;
                
                // ✨ 使用首选缩放值（如果配置为0或负数，则使用targetUI的缩放）
                if (preferredScale > 0)
                {
                    vfx.transform.localScale = Vector3.one * preferredScale;
                }
                else
                {
                    vfx.transform.localScale = targetUI.localScale;
                }
            }
            
            Destroy(vfx, 3f); // 3秒后自动销毁
            Debug.Log($"播放UI视觉特效（无音效）: {vfxName} 跟随UI元素 {targetUI.name} 在Grid下 缩放: {(preferredScale > 0 ? preferredScale.ToString() : "继承")}");
            
            // 注意：这里不播放音效，只播放视觉特效
        }
        else
        {
            Debug.LogWarning($"特效 '{vfxName}' 未找到");
        }
    }
    
    // UI特效播放接口 - 只播放视觉特效，不播放音效，支持自定义缩放（覆盖配置）
    public static void PlayVFXOnly(string vfxName, RectTransform targetUI, float customScale)
    {
        if (Instance == null) 
        {
            Debug.LogWarning("VFXManager实例不存在，无法播放特效");
            return;
        }
        
        if (Instance.vfxCache.TryGetValue(vfxName, out GameObject prefab))
        {
            // 找到Grid父级（Board下的Grid层级）
            Transform gridParent = targetUI.parent;
            if (gridParent == null)
            {
                Debug.LogError("找不到Grid父级，无法播放UI特效");
                return;
            }
            
            // 在Grid下创建特效
            GameObject vfx = Instantiate(prefab, gridParent);
            
            // 设置位置为UI元素的位置
            RectTransform vfxRect = vfx.GetComponent<RectTransform>();
            if (vfxRect != null)
            {
                // 复制UI元素的锚点和大小属性
                vfxRect.sizeDelta = targetUI.sizeDelta;
                vfxRect.anchorMin = targetUI.anchorMin;
                vfxRect.anchorMax = targetUI.anchorMax;
                vfxRect.localRotation = targetUI.localRotation;
                
                // 🎯 保持特效预制体原本的pivot，根据pivot差异计算位置偏移
                Vector2 targetSize = targetUI.sizeDelta;
                Vector2 targetPivot = targetUI.pivot;
                Vector2 vfxPivot = vfxRect.pivot; // 保持特效预制体原本的pivot
                
                // 计算pivot差异导致的偏移量
                Vector2 pivotOffset = new Vector2(
                    (vfxPivot.x - targetPivot.x) * targetSize.x,
                    (vfxPivot.y - targetPivot.y) * targetSize.y
                );
                
                // 设置特效位置 = 目标位置 + pivot偏移
                vfxRect.anchoredPosition = targetUI.anchoredPosition + pivotOffset;
                
                // 🎯 使用自定义缩放（如果为0或负数，则使用配置的首选缩放）
                if (customScale > 0)
                {
                    vfxRect.localScale = Vector3.one * customScale;
                }
                else
                {
                    // 使用配置的首选缩放
                    float preferredScale = 1f;
                    if (Instance.vfxScaleCache.TryGetValue(vfxName, out float configuredScale) && configuredScale > 0)
                    {
                        preferredScale = configuredScale;
                    }
                    vfxRect.localScale = Vector3.one * preferredScale;
                }
                
                Debug.Log($"[VFXManager] 特效位置计算（自定义缩放）: 目标Pivot={targetPivot}, 特效Pivot={vfxPivot}, 偏移={pivotOffset}, 最终位置={vfxRect.anchoredPosition}");
            }
            else
            {
                // 如果没有RectTransform，使用本地坐标
                vfx.transform.localPosition = targetUI.localPosition;
                vfx.transform.localRotation = targetUI.localRotation;
                
                // 🎯 使用自定义缩放（如果为0或负数，则使用配置的首选缩放）
                if (customScale > 0)
                {
                    vfx.transform.localScale = Vector3.one * customScale;
                }
                else
                {
                    // 使用配置的首选缩放
                    float preferredScale = 1f;
                    if (Instance.vfxScaleCache.TryGetValue(vfxName, out float configuredScale) && configuredScale > 0)
                    {
                        preferredScale = configuredScale;
                    }
                    vfx.transform.localScale = Vector3.one * preferredScale;
                }
            }
            
            Destroy(vfx, 3f); // 3秒后自动销毁
            Debug.Log($"播放UI视觉特效（无音效，自定义缩放）: {vfxName} 跟随UI元素 {targetUI.name} 在Grid下 缩放: {customScale}");
            
            // 注意：这里不播放音效，只播放视觉特效
        }
        else
        {
            Debug.LogWarning($"特效 '{vfxName}' 未找到");
        }
    }
    
    // 音效播放方法已迁移到SFXManager
    // 为了向后兼容，保留这些方法但重定向到SFXManager
    [System.Obsolete("请使用SFXManager.PlaySFX()代替")]
    public static void PlaySound(string soundName)
    {
        SFXManager.PlaySFX(soundName);
    }
    
    [System.Obsolete("请使用SFXManager.PlaySFX()代替")]
    public static void PlaySound(string soundName, float volume)
    {
        SFXManager.PlaySFX(soundName, volume);
    }
}

