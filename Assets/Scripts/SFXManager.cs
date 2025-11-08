using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

/// <summary>
/// 音效管理器 - 统一管理项目中的所有音效和背景音乐
/// 支持本地音效和Addressable音效的混合加载
/// </summary>
public class SFXManager : MonoBehaviour
{
    public static SFXManager Instance { get; private set; }
    
    [System.Serializable]
    public enum SFXCategory
    {
        UI,           // UI音效（按钮点击等）
        Gameplay,     // 游戏玩法音效（挖掘、战斗等）
        Ambient,      // 环境音效
        Music,        // 背景音乐
        Voice         // 语音
    }
    
    [System.Serializable]
    public enum SFXLoadType
    {
        Local,        // 本地Inspector配置
        Addressable,  // Addressable加载
        Auto          // 自动选择（优先本地，备用Addressable）
    }
    
    [System.Serializable]
    public class SFXEntry
    {
        public string name;                    // 音效名称
        public AudioClip clip;                 // 本地音效文件（可选）
        public string addressableKey;          // Addressable Key（可选）
        [Range(0f, 1f)] public float volume = 1f;     // 默认音量
        [Range(0.1f, 3f)] public float pitch = 1f;    // 默认音调
        public SFXCategory category;           // 音效分类
        public SFXLoadType loadType;          // 加载方式
    }
    
    [Header("音效配置")]
    public List<SFXEntry> sfxList = new List<SFXEntry>();
    
    [Header("音频源设置")]
    public AudioSource sfxAudioSource;     // SFX音效播放器
    public AudioSource musicAudioSource;   // 背景音乐播放器
    public AudioSource voiceAudioSource;   // 语音播放器
    
    [Header("音量控制")]
    [Range(0f, 1f)] public float masterVolume = 1f;
    [Range(0f, 1f)] public float sfxVolume = 1f;
    [Range(0f, 1f)] public float musicVolume = 1f;
    [Range(0f, 1f)] public float voiceVolume = 1f;
    
    [Header("预加载配置")]
    public bool preloadOnStart = true;
    public List<string> preloadList = new List<string>
    {
        "BlockBreak",     // 现有的Addressable音效
        "UI_ButtonClick",
        "ItemDiscovery"
    };
    
    // 缓存
    private Dictionary<string, SFXEntry> sfxCache;
    private Dictionary<string, AudioClip> addressableCache;
    
    // 背景音乐控制
    private Coroutine currentMusicFade;
    private string currentMusicName;
    
    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeManager();
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    private void Start()
    {
        if (preloadOnStart)
        {
            StartCoroutine(PreloadAddressableSounds());
        }
    }
    
    private void InitializeManager()
    {
        sfxCache = new Dictionary<string, SFXEntry>();
        addressableCache = new Dictionary<string, AudioClip>();
        
        // 确保有必要的AudioSource组件
        if (sfxAudioSource == null)
        {
            GameObject sfxGO = new GameObject("SFX AudioSource");
            sfxGO.transform.SetParent(transform);
            sfxAudioSource = sfxGO.AddComponent<AudioSource>();
        }
        
        if (musicAudioSource == null)
        {
            GameObject musicGO = new GameObject("Music AudioSource");
            musicGO.transform.SetParent(transform);
            musicAudioSource = musicGO.AddComponent<AudioSource>();
            musicAudioSource.loop = true;
        }
        
        if (voiceAudioSource == null)
        {
            GameObject voiceGO = new GameObject("Voice AudioSource");
            voiceGO.transform.SetParent(transform);
            voiceAudioSource = voiceGO.AddComponent<AudioSource>();
        }
        
        // 初始化音效缓存
        foreach (var entry in sfxList)
        {
            if (!string.IsNullOrEmpty(entry.name))
            {
                sfxCache[entry.name] = entry;
                Debug.Log($"[SFXManager] 注册音效: {entry.name} ({entry.loadType})");
            }
        }
        
        Debug.Log($"[SFXManager] 初始化完成，共注册 {sfxCache.Count} 个音效");
    }
    
    #region 公共音效播放接口
    
    /// <summary>
    /// 播放音效（基础版本）
    /// </summary>
    public static void PlaySFX(string sfxName)
    {
        if (Instance == null)
        {
            Debug.LogWarning("[SFXManager] Instance不存在，无法播放音效");
            return;
        }
        
        Instance.PlaySFXInternal(sfxName, -1f, -1f);
    }
    
    /// <summary>
    /// 播放音效（指定音量）
    /// </summary>
    public static void PlaySFX(string sfxName, float volume)
    {
        if (Instance == null)
        {
            Debug.LogWarning("[SFXManager] Instance不存在，无法播放音效");
            return;
        }
        
        Instance.PlaySFXInternal(sfxName, volume, -1f);
    }
    
    /// <summary>
    /// 播放音效（指定音量和音调）
    /// </summary>
    public static void PlaySFX(string sfxName, float volume, float pitch)
    {
        if (Instance == null)
        {
            Debug.LogWarning("[SFXManager] Instance不存在，无法播放音效");
            return;
        }
        
        Instance.PlaySFXInternal(sfxName, volume, pitch);
    }
    
    #endregion
    
    #region 背景音乐控制
    
    /// <summary>
    /// 播放背景音乐
    /// </summary>
    public static void PlayMusic(string musicName, bool loop = true)
    {
        if (Instance == null) return;
        
        Instance.PlayMusicInternal(musicName, loop);
    }
    
    /// <summary>
    /// 停止背景音乐
    /// </summary>
    public static void StopMusic(float fadeTime = 1f)
    {
        if (Instance == null) return;
        
        Instance.StopMusicInternal(fadeTime);
    }
    
    /// <summary>
    /// 淡入切换背景音乐
    /// </summary>
    public static void FadeToMusic(string musicName, float fadeTime = 2f)
    {
        if (Instance == null) return;
        
        Instance.FadeToMusicInternal(musicName, fadeTime);
    }
    
    #endregion
    
    #region 音量控制
    
    /// <summary>
    /// 设置主音量
    /// </summary>
    public static void SetMasterVolume(float volume)
    {
        if (Instance == null) return;
        
        Instance.masterVolume = Mathf.Clamp01(volume);
        Instance.UpdateAllVolumes();
    }
    
    /// <summary>
    /// 设置音效音量
    /// </summary>
    public static void SetSFXVolume(float volume)
    {
        if (Instance == null) return;
        
        Instance.sfxVolume = Mathf.Clamp01(volume);
        Instance.UpdateSFXVolume();
    }
    
    /// <summary>
    /// 设置音乐音量
    /// </summary>
    public static void SetMusicVolume(float volume)
    {
        if (Instance == null) return;
        
        Instance.musicVolume = Mathf.Clamp01(volume);
        Instance.UpdateMusicVolume();
    }
    
    #endregion
    
    #region 内部实现
    
    private void PlaySFXInternal(string sfxName, float volume, float pitch)
    {
        // 1. 查找SFX配置
        if (!sfxCache.TryGetValue(sfxName, out SFXEntry entry))
        {
            Debug.LogWarning($"[SFXManager] 音效 '{sfxName}' 未找到配置");
            return;
        }
        
        // 2. 使用默认值（如果参数为-1）
        float finalVolume = volume < 0 ? entry.volume : volume;
        float finalPitch = pitch < 0 ? entry.pitch : pitch;
        
        // 3. 根据加载类型处理
        switch (entry.loadType)
        {
            case SFXLoadType.Local:
                if (entry.clip != null)
                {
                    PlayLocalClip(entry.clip, finalVolume, finalPitch, entry.category);
                }
                else
                {
                    Debug.LogWarning($"[SFXManager] 音效 '{sfxName}' 配置为Local但未设置AudioClip");
                }
                break;
                
            case SFXLoadType.Addressable:
                if (!string.IsNullOrEmpty(entry.addressableKey))
                {
                    LoadAndPlayFromAddressables(entry.addressableKey, finalVolume, finalPitch, entry.category);
                }
                else
                {
                    Debug.LogWarning($"[SFXManager] 音效 '{sfxName}' 配置为Addressable但未设置Key");
                }
                break;
                
            case SFXLoadType.Auto:
                if (entry.clip != null)
                {
                    PlayLocalClip(entry.clip, finalVolume, finalPitch, entry.category);
                }
                else if (!string.IsNullOrEmpty(entry.addressableKey))
                {
                    LoadAndPlayFromAddressables(entry.addressableKey, finalVolume, finalPitch, entry.category);
                }
                else
                {
                    Debug.LogWarning($"[SFXManager] 音效 '{sfxName}' 配置为Auto但未设置Clip或Key");
                }
                break;
        }
    }
    
    private void PlayLocalClip(AudioClip clip, float volume, float pitch, SFXCategory category)
    {
        AudioSource targetSource = GetAudioSourceByCategory(category);
        if (targetSource == null) return;
        
        // 应用音量和音调
        float finalVolume = volume * GetCategoryVolume(category) * masterVolume;
        
        // 临时设置音调
        float originalPitch = targetSource.pitch;
        targetSource.pitch = pitch;
        
        targetSource.PlayOneShot(clip, finalVolume);
        
        // 恢复原始音调（对于OneShot这不是必需的，但保持一致性）
        StartCoroutine(RestorePitchAfterDelay(targetSource, originalPitch, clip.length));
        
        Debug.Log($"[SFXManager] 播放本地音效: {clip.name}, 音量: {finalVolume:F2}, 音调: {pitch:F2}");
    }
    
    private void LoadAndPlayFromAddressables(string addressableKey, float volume, float pitch, SFXCategory category)
    {
        // 先检查运行时缓存
        if (addressableCache.TryGetValue(addressableKey, out AudioClip cachedClip))
        {
            PlayLocalClip(cachedClip, volume, pitch, category);
            return;
        }
        
        // 从Addressables加载
        var handle = Addressables.LoadAssetAsync<AudioClip>(addressableKey);
        handle.Completed += (AsyncOperationHandle<AudioClip> operation) =>
        {
            if (operation.Status == AsyncOperationStatus.Succeeded)
            {
                AudioClip clip = operation.Result;
                addressableCache[addressableKey] = clip; // 缓存
                PlayLocalClip(clip, volume, pitch, category);
                Debug.Log($"[SFXManager] 播放Addressable音效: {addressableKey}");
            }
            else
            {
                Debug.LogError($"[SFXManager] 加载Addressable音效失败: {addressableKey}");
            }
        };
    }
    
    private AudioSource GetAudioSourceByCategory(SFXCategory category)
    {
        switch (category)
        {
            case SFXCategory.Music:
                return musicAudioSource;
            case SFXCategory.Voice:
                return voiceAudioSource;
            default:
                return sfxAudioSource;
        }
    }
    
    private float GetCategoryVolume(SFXCategory category)
    {
        switch (category)
        {
            case SFXCategory.Music:
                return musicVolume;
            case SFXCategory.Voice:
                return voiceVolume;
            default:
                return sfxVolume;
        }
    }
    
    private IEnumerator RestorePitchAfterDelay(AudioSource source, float originalPitch, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (source != null)
        {
            source.pitch = originalPitch;
        }
    }
    
    private void PlayMusicInternal(string musicName, bool loop)
    {
        if (!sfxCache.TryGetValue(musicName, out SFXEntry entry))
        {
            Debug.LogWarning($"[SFXManager] 背景音乐 '{musicName}' 未找到配置");
            return;
        }
        
        currentMusicName = musicName;
        musicAudioSource.loop = loop;
        
        if (entry.loadType == SFXLoadType.Local && entry.clip != null)
        {
            musicAudioSource.clip = entry.clip;
            musicAudioSource.volume = entry.volume * musicVolume * masterVolume;
            musicAudioSource.Play();
        }
        else if (!string.IsNullOrEmpty(entry.addressableKey))
        {
            LoadMusicFromAddressables(entry.addressableKey, entry.volume, loop);
        }
    }
    
    private void LoadMusicFromAddressables(string addressableKey, float volume, bool loop)
    {
        if (addressableCache.TryGetValue(addressableKey, out AudioClip cachedClip))
        {
            musicAudioSource.clip = cachedClip;
            musicAudioSource.volume = volume * musicVolume * masterVolume;
            musicAudioSource.loop = loop;
            musicAudioSource.Play();
            return;
        }
        
        var handle = Addressables.LoadAssetAsync<AudioClip>(addressableKey);
        handle.Completed += (AsyncOperationHandle<AudioClip> operation) =>
        {
            if (operation.Status == AsyncOperationStatus.Succeeded)
            {
                AudioClip clip = operation.Result;
                addressableCache[addressableKey] = clip;
                
                musicAudioSource.clip = clip;
                musicAudioSource.volume = volume * musicVolume * masterVolume;
                musicAudioSource.loop = loop;
                musicAudioSource.Play();
                
                Debug.Log($"[SFXManager] 播放Addressable背景音乐: {addressableKey}");
            }
            else
            {
                Debug.LogError($"[SFXManager] 加载Addressable背景音乐失败: {addressableKey}");
            }
        };
    }
    
    private void StopMusicInternal(float fadeTime)
    {
        if (currentMusicFade != null)
        {
            StopCoroutine(currentMusicFade);
        }
        
        if (fadeTime <= 0)
        {
            musicAudioSource.Stop();
            currentMusicName = null;
        }
        else
        {
            currentMusicFade = StartCoroutine(FadeOutMusic(fadeTime));
        }
    }
    
    private void FadeToMusicInternal(string musicName, float fadeTime)
    {
        if (currentMusicFade != null)
        {
            StopCoroutine(currentMusicFade);
        }
        
        currentMusicFade = StartCoroutine(FadeToMusicCoroutine(musicName, fadeTime));
    }
    
    private IEnumerator FadeOutMusic(float fadeTime)
    {
        float startVolume = musicAudioSource.volume;
        float timer = 0;
        
        while (timer < fadeTime)
        {
            timer += Time.deltaTime;
            musicAudioSource.volume = Mathf.Lerp(startVolume, 0, timer / fadeTime);
            yield return null;
        }
        
        musicAudioSource.Stop();
        currentMusicName = null;
        currentMusicFade = null;
    }
    
    private IEnumerator FadeToMusicCoroutine(string musicName, float fadeTime)
    {
        // 淡出当前音乐
        if (musicAudioSource.isPlaying)
        {
            float startVolume = musicAudioSource.volume;
            float timer = 0;
            
            while (timer < fadeTime * 0.5f)
            {
                timer += Time.deltaTime;
                musicAudioSource.volume = Mathf.Lerp(startVolume, 0, timer / (fadeTime * 0.5f));
                yield return null;
            }
            
            musicAudioSource.Stop();
        }
        
        // 播放新音乐
        PlayMusicInternal(musicName, true);
        
        // 淡入新音乐
        if (musicAudioSource.isPlaying)
        {
            float targetVolume = musicAudioSource.volume;
            musicAudioSource.volume = 0;
            float timer = 0;
            
            while (timer < fadeTime * 0.5f)
            {
                timer += Time.deltaTime;
                musicAudioSource.volume = Mathf.Lerp(0, targetVolume, timer / (fadeTime * 0.5f));
                yield return null;
            }
        }
        
        currentMusicFade = null;
    }
    
    private void UpdateAllVolumes()
    {
        UpdateSFXVolume();
        UpdateMusicVolume();
        UpdateVoiceVolume();
    }
    
    private void UpdateSFXVolume()
    {
        // SFX音量会在播放时动态应用，这里不需要特殊处理
    }
    
    private void UpdateMusicVolume()
    {
        if (musicAudioSource.isPlaying && !string.IsNullOrEmpty(currentMusicName))
        {
            if (sfxCache.TryGetValue(currentMusicName, out SFXEntry entry))
            {
                musicAudioSource.volume = entry.volume * musicVolume * masterVolume;
            }
        }
    }
    
    private void UpdateVoiceVolume()
    {
        // 语音音量会在播放时动态应用，这里不需要特殊处理
    }
    
    private IEnumerator PreloadAddressableSounds()
    {
        Debug.Log("[SFXManager] 开始预加载Addressable音效...");
        
        foreach (string soundName in preloadList)
        {
            if (sfxCache.TryGetValue(soundName, out SFXEntry entry))
            {
                if (entry.loadType == SFXLoadType.Addressable || 
                    (entry.loadType == SFXLoadType.Auto && entry.clip == null))
                {
                    if (!string.IsNullOrEmpty(entry.addressableKey) && 
                        !addressableCache.ContainsKey(entry.addressableKey))
                    {
                        var handle = Addressables.LoadAssetAsync<AudioClip>(entry.addressableKey);
                        yield return handle;
                        
                        if (handle.Status == AsyncOperationStatus.Succeeded)
                        {
                            addressableCache[entry.addressableKey] = handle.Result;
                            Debug.Log($"[SFXManager] 预加载音效成功: {entry.addressableKey}");
                        }
                        else
                        {
                            Debug.LogError($"[SFXManager] 预加载音效失败: {entry.addressableKey}");
                        }
                    }
                }
            }
        }
        
        Debug.Log($"[SFXManager] 预加载完成，共缓存 {addressableCache.Count} 个Addressable音效");
    }
    
    #endregion
    
    #region 调试和工具方法
    
    /// <summary>
    /// 获取当前播放的背景音乐名称
    /// </summary>
    public static string GetCurrentMusicName()
    {
        return Instance?.currentMusicName;
    }
    
    /// <summary>
    /// 检查音效是否已配置
    /// </summary>
    public static bool HasSFX(string sfxName)
    {
        return Instance?.sfxCache.ContainsKey(sfxName) ?? false;
    }
    
    /// <summary>
    /// 获取所有已配置的音效名称
    /// </summary>
    public static List<string> GetAllSFXNames()
    {
        if (Instance?.sfxCache == null) return new List<string>();
        
        return new List<string>(Instance.sfxCache.Keys);
    }
    
    #endregion
}
