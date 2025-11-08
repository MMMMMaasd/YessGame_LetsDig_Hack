using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using System.Collections.Generic;

/// <summary>
/// Addressables音效管理器 - 演示如何将音效迁移到Addressables
/// </summary>
public class AddressableAudioManager : MonoBehaviour
{
    [Header("音效配置")]
    [SerializeField] private AudioSource audioSource;
    
    // 音效缓存
    private Dictionary<string, AudioClip> audioCache = new Dictionary<string, AudioClip>();
    
    // 单例
    private static AddressableAudioManager _instance;
    public static AddressableAudioManager Instance
    {
        get
        {
            if (_instance == null && Application.isPlaying)
            {
                GameObject go = new GameObject("AddressableAudioManager");
                _instance = go.AddComponent<AddressableAudioManager>();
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
            
            // 确保有AudioSource
            if (audioSource == null)
                audioSource = gameObject.AddComponent<AudioSource>();
        }
        else if (_instance != this)
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 播放音效（Addressables版本）
    /// </summary>
    public static void PlaySound(string addressableKey, float volume = 1f)
    {
        if (Instance == null) return;
        
        Instance.PlaySoundInternal(addressableKey, volume);
    }

    private void PlaySoundInternal(string addressableKey, float volume)
    {
        // 先检查缓存
        if (audioCache.TryGetValue(addressableKey, out AudioClip cachedClip))
        {
            audioSource.PlayOneShot(cachedClip, volume);
            Debug.Log($"播放缓存音效: {addressableKey}");
            return;
        }

        // 从Addressables加载
        LoadAndPlayAudio(addressableKey, volume);
    }

    private void LoadAndPlayAudio(string addressableKey, float volume)
    {
        var handle = Addressables.LoadAssetAsync<AudioClip>(addressableKey);
        handle.Completed += (AsyncOperationHandle<AudioClip> operation) =>
        {
            if (operation.Status == AsyncOperationStatus.Succeeded)
            {
                AudioClip clip = operation.Result;
                
                // 缓存音效
                audioCache[addressableKey] = clip;
                
                // 播放音效
                if (audioSource != null)
                {
                    audioSource.PlayOneShot(clip, volume);
                    Debug.Log($"播放Addressables音效: {addressableKey}");
                }
            }
            else
            {
                Debug.LogError($"加载音效失败: {addressableKey}");
            }
        };
    }

    /// <summary>
    /// 预加载常用音效
    /// </summary>
    public void PreloadCommonSounds()
    {
        string[] commonSounds = {
            "DigSound",      // 挖掘音效
            "ClickSound",    // 点击音效
            "CoinSound",     // 金币音效
            "TreasureFound"  // 发现宝物音效
        };

        foreach (string soundKey in commonSounds)
        {
            PreloadSound(soundKey);
        }
    }

    private void PreloadSound(string addressableKey)
    {
        if (audioCache.ContainsKey(addressableKey)) return;

        var handle = Addressables.LoadAssetAsync<AudioClip>(addressableKey);
        handle.Completed += (AsyncOperationHandle<AudioClip> operation) =>
        {
            if (operation.Status == AsyncOperationStatus.Succeeded)
            {
                audioCache[addressableKey] = operation.Result;
                Debug.Log($"预加载音效完成: {addressableKey}");
            }
        };
    }

    private void OnDestroy()
    {
        // 释放Addressables资源
        foreach (var kvp in audioCache)
        {
            if (kvp.Value != null)
            {
                Addressables.Release(kvp.Value);
            }
        }
        audioCache.Clear();
    }
}
