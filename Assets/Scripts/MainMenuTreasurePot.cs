using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class MainMenuTreasurePot : MonoBehaviour
{
    [Header("聚宝盆设置")]
    public Image treasurePotImage; // 聚宝盆图片
    public Button treasurePotButton; // 聚宝盆按钮
    public int goldAmount = 100; // 每次点击爆出的金币数量（可在Inspector中调整）
    
    [Header("微信小游戏风格设置")]
    public bool enableContinuousClick = true; // 启用连续点击
    public float clickCooldown = 0.1f; // 点击冷却时间（秒）
    public int maxClicksPerSecond = 10; // 每秒最大点击次数
    
    [Header("动画设置")]
    public float shakeDuration = 0.3f; // 震动持续时间
    public float shakeIntensity = 10f; // 震动强度
    public float scaleMultiplier = 1.2f; // 点击时的缩放倍数
    
    [Header("粒子特效")]
    public GameObject coinParticleEffect; // 金币粒子特效（预留，由teammate添加）
    public Transform particleSpawnPoint; // 粒子特效生成位置
    
    [Header("音效")]
    public AudioSource audioSource; // 音效播放器
    public AudioClip clickSound; // 点击音效
    public AudioClip coinSound; // 金币音效
    
    private Vector3 originalPosition; // 原始位置
    private Vector3 originalScale; // 原始缩放
    private bool isAnimating = false; // 是否正在播放动画
    private float lastClickTime = 0f; // 上次点击时间
    private int clickCount = 0; // 点击计数
    private float clickTimer = 0f; // 点击计时器
    
    private void Start()
    {
        // 记录原始位置和缩放
        originalPosition = transform.position;
        originalScale = transform.localScale;
        
        // 设置按钮点击事件
        if (treasurePotButton != null)
        {
            treasurePotButton.onClick.AddListener(OnTreasurePotClick);
        }
        
        Debug.Log($"[MainMenuTreasurePot] 聚宝盆初始化完成，每次点击爆出金币: {goldAmount}");
    }
    
    private void Update()
    {
        // 重置每秒点击计数
        clickTimer += Time.deltaTime;
        if (clickTimer >= 1f)
        {
            clickCount = 0;
            clickTimer = 0f;
        }
    }
    
    /// <summary>
    /// 聚宝盆点击事件
    /// </summary>
    public void OnTreasurePotClick()
    {
        if (!enableContinuousClick && isAnimating) return; // 防止重复点击
        
        // 检查点击冷却时间
        if (Time.time - lastClickTime < clickCooldown) return;
        
        // 检查每秒最大点击次数
        if (clickCount >= maxClicksPerSecond) return;
        
        lastClickTime = Time.time;
        clickCount++;
        
        Debug.Log($"[MainMenuTreasurePot] 聚宝盆被点击，爆出金币: {goldAmount}，点击次数: {clickCount}");
        
        // 播放点击动画（如果启用连续点击，使用简化动画）
        if (enableContinuousClick)
        {
            StartCoroutine(PlayQuickClickAnimation());
        }
        else
        {
            StartCoroutine(PlayClickAnimation());
        }
        
        // 播放聚宝盆点击音效
        SFXManager.PlaySFX("TreasurePot_Click");
        
        // 添加金币到玩家数据
        AddGoldToPlayer();
        
        // 播放粒子特效（预留）
        PlayCoinParticleEffect();
    }
    
    /// <summary>
    /// 播放点击动画
    /// </summary>
    private IEnumerator PlayClickAnimation()
    {
        isAnimating = true;
        
        // 缩放动画
        Vector3 targetScale = originalScale * scaleMultiplier;
        float elapsedTime = 0f;
        
        // 放大
        while (elapsedTime < 0.1f)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / 0.1f;
            transform.localScale = Vector3.Lerp(originalScale, targetScale, progress);
            yield return null;
        }
        
        // 震动动画
        elapsedTime = 0f;
        Vector3 startPosition = transform.position;
        
        while (elapsedTime < shakeDuration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / shakeDuration;
            
            // 震动效果
            float shakeX = Random.Range(-shakeIntensity, shakeIntensity);
            float shakeY = Random.Range(-shakeIntensity, shakeIntensity);
            transform.position = startPosition + new Vector3(shakeX, shakeY, 0);
            
            yield return null;
        }
        
        // 恢复原始状态
        transform.position = originalPosition;
        transform.localScale = originalScale;
        
        isAnimating = false;
    }
    
    /// <summary>
    /// 播放快速点击动画（用于连续点击）
    /// </summary>
    private IEnumerator PlayQuickClickAnimation()
    {
        // 快速缩放效果
        Vector3 targetScale = originalScale * (scaleMultiplier * 0.8f);
        float elapsedTime = 0f;
        
        // 快速放大
        while (elapsedTime < 0.05f)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / 0.05f;
            transform.localScale = Vector3.Lerp(originalScale, targetScale, progress);
            yield return null;
        }
        
        // 快速恢复
        elapsedTime = 0f;
        while (elapsedTime < 0.05f)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / 0.05f;
            transform.localScale = Vector3.Lerp(targetScale, originalScale, progress);
            yield return null;
        }
        
        transform.localScale = originalScale;
    }
    
    /// <summary>
    /// 播放点击音效 - 已迁移到SFXManager
    /// </summary>
    [System.Obsolete("已迁移到SFXManager，请使用SFXManager.PlaySFX('TreasurePot_Click')")]
    private void PlayClickSound()
    {
        SFXManager.PlaySFX("TreasurePot_Click");
    }
    
    /// <summary>
    /// 添加金币到玩家数据
    /// 🆕 动态计算：每次获得当前赚金速度的1/20
    /// </summary>
    private void AddGoldToPlayer()
    {
        if (DigManager.Instance != null && DigManager.Instance.Player != null)
        {
            // 获取当前每秒赚金速度
            float incomePerSecond = 0f;
            if (GoldSpeedCalculateManager.Instance != null)
            {
                incomePerSecond = GoldSpeedCalculateManager.Instance.GetCurrentIncomePerSecond();
            }
            else
            {
                // Fallback：直接计算
                incomePerSecond = TreasureMathSystem_GoldSpeed.CalculatePlayerTotalIncome(DigManager.Instance.Player);
            }
            
            // 计算1/20的赚金速度（至少为1金币）
            int goldToAdd = Mathf.Max(1, Mathf.RoundToInt(incomePerSecond / 20f));
            
            DigManager.Instance.AddGold(goldToAdd);
            Debug.Log($"[MainMenuTreasurePot] 已添加金币: {goldToAdd}（当前赚金速度: {incomePerSecond:F1}/秒 的1/20），当前总金币: {DigManager.Instance.Player.Gold}");
        }
        else
        {
            Debug.LogWarning("[MainMenuTreasurePot] DigManager或Player为null，无法添加金币");
        }
    }
    
    /// <summary>
    /// 播放金币粒子特效（预留）
    /// </summary>
    private void PlayCoinParticleEffect()
    {
        if (coinParticleEffect != null && particleSpawnPoint != null)
        {
            // 在指定位置生成粒子特效
            GameObject effect = Instantiate(coinParticleEffect, particleSpawnPoint.position, particleSpawnPoint.rotation);
            
            // 播放金币掉落音效
            SFXManager.PlaySFX("Coin_Drop");
            
            Debug.Log("[MainMenuTreasurePot] 播放金币粒子特效");
        }
        else
        {
            Debug.Log("[MainMenuTreasurePot] 粒子特效或生成位置未设置，跳过粒子特效");
        }
    }
    
    /// <summary>
    /// 设置每次爆出的金币数量（可在运行时调用）
    /// </summary>
    /// <param name="amount">金币数量</param>
    public void SetGoldAmount(int amount)
    {
        goldAmount = amount;
        Debug.Log($"[MainMenuTreasurePot] 设置爆出金币数量: {goldAmount}");
    }
    
    /// <summary>
    /// 设置聚宝盆图片
    /// </summary>
    /// <param name="sprite">聚宝盆图片</param>
    public void SetTreasurePotSprite(Sprite sprite)
    {
        if (treasurePotImage != null)
        {
            treasurePotImage.sprite = sprite;
            Debug.Log("[MainMenuTreasurePot] 设置聚宝盆图片");
        }
    }
    
    private void OnDestroy()
    {
        // 清理按钮事件
        if (treasurePotButton != null)
        {
            treasurePotButton.onClick.RemoveListener(OnTreasurePotClick);
        }
    }
}
