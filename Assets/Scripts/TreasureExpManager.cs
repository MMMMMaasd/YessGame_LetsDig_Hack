using UnityEngine;

public class TreasureExpManager : MonoBehaviour
{
    [Header("经验值配置")]
    public TreasureExpConfig expConfig;
    
    private static TreasureExpManager _instance;
    public static TreasureExpManager Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = FindObjectOfType<TreasureExpManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("TreasureExpManager");
                    _instance = go.AddComponent<TreasureExpManager>();
                    DontDestroyOnLoad(go);
                }
            }
            return _instance;
        }
    }
    
    void Awake()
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
    
    /// <summary>
    /// 获取经验值配置
    /// </summary>
    /// <returns>经验值配置，如果未设置则返回null</returns>
    public TreasureExpConfig GetExpConfig()
    {
        if (expConfig == null)
        {
            Debug.LogError("[TreasureExpManager] 经验值配置未设置！请在Inspector中分配TreasureExpConfig。");
        }
        return expConfig;
    }
    
    /// <summary>
    /// 设置经验值配置
    /// </summary>
    /// <param name="config">经验值配置</param>
    public void SetExpConfig(TreasureExpConfig config)
    {
        expConfig = config;
    }
}
