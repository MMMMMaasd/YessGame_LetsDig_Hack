using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 地块闪光效果管理器
/// 根据地块中包含的宝物稀有度显示不同颜色的闪光效果
/// </summary>
public class LandGlowEffect : MonoBehaviour
{
    [Header("闪光效果配置")]
    [SerializeField] private GameObject glowEffectPrefab; // 闪光效果预制体
    [SerializeField] private Transform glowParent; // 闪光效果的父对象
    
    [Header("稀有度颜色配置")]
    [SerializeField] private Color rareGlowColor = new Color(0.5f, 0f, 1f, 0.8f); // 上品：紫色
    [SerializeField] private Color epicGlowColor = new Color(1f, 0.5f, 0f, 0.8f); // 极品：橙色
    [SerializeField] private Color immortalGlowColor = new Color(1f, 0f, 0f, 0.8f); // 仙品：红色
    [SerializeField] private Color perfectGlowColor = new Color(1f, 1f, 0f, 0.8f); // 完美：金黄色
    [SerializeField] private Color innateGlowColor = new Color(0f, 0.8f, 0.4f, 0.8f); // 先天：玛瑙绿色
    [SerializeField] private Color treasureGlowColor = new Color(1f, 1f, 1f, 0.8f); // 至宝：白色（用于彩色闪动）
    
    [Header("动画参数")]
    [SerializeField] private float glowDuration = 2f; // 闪光周期
    [SerializeField] private float glowIntensity = 1.5f; // 闪光强度
    [SerializeField] private AnimationCurve glowCurve = AnimationCurve.EaseInOut(0f, 0.3f, 1f, 1f); // 闪光曲线
    
    private GameObject currentGlowEffect; // 当前的闪光效果对象
    private Coroutine glowCoroutine; // 闪光动画协程
    private TreasureLand currentLand; // 当前检测的地块
    
    /// <summary>
    /// 检测地块中的宝物并启动相应的闪光效果
    /// </summary>
    /// <param name="treasureLand">要检测的地块</param>
    public void DetectAndShowGlow(TreasureLand treasureLand)
    {
        currentLand = treasureLand;
        
        // 停止之前的闪光效果
        StopGlowEffect();
        
        if (treasureLand?.Treasures == null || treasureLand.Treasures.Count == 0)
        {
            Debug.Log("[LandGlowEffect] 地块中没有宝物，不显示闪光效果");
            return;
        }
        
        // 只检测未被挖掘的宝物
        var undugTreasures = treasureLand.Treasures.Where(t => t != null && !t.IsDug).ToList();
        
        if (undugTreasures.Count == 0)
        {
            Debug.Log("[LandGlowEffect] 地块中所有宝物都已被挖掘，不显示闪光效果");
            return;
        }
        
        // 检测未挖掘宝物的最高稀有度
        TreasureRarity highestRarity = GetHighestRarity(undugTreasures);
        
        // 根据稀有度决定是否显示闪光
        if (ShouldShowGlow(highestRarity))
        {
            Color glowColor = GetGlowColor(highestRarity);
            StartGlowEffect(glowColor, highestRarity);
            
            Debug.Log($"[LandGlowEffect] 检测到未挖掘的{GetRarityDisplayName(highestRarity)}宝物，启动{GetColorName(glowColor, highestRarity)}闪光效果");
        }
        else
        {
            Debug.Log($"[LandGlowEffect] 未挖掘宝物最高稀有度为{GetRarityDisplayName(highestRarity)}，不显示闪光效果");
        }
    }
    
    /// <summary>
    /// 获取宝物列表中的最高稀有度
    /// </summary>
    private TreasureRarity GetHighestRarity(List<TreasureInstance> treasures)
    {
        TreasureRarity highest = TreasureRarity.凡品;
        
        foreach (var treasure in treasures)
        {
            // 🔧 使用当前实际稀有度（考虑升阶）
            if (treasure?.Template != null && (int)treasure.GetCurrentRarity() > (int)highest)
            {
                highest = treasure.GetCurrentRarity();
            }
        }
        
        return highest;
    }
    
    /// <summary>
    /// 判断是否应该显示闪光效果
    /// </summary>
    private bool ShouldShowGlow(TreasureRarity rarity)
    {
        // 上品及以上显示闪光
        return (int)rarity >= (int)TreasureRarity.上品;
    }
    
    /// <summary>
    /// 根据稀有度获取闪光颜色
    /// </summary>
    private Color GetGlowColor(TreasureRarity rarity)
    {
        switch (rarity)
        {
            case TreasureRarity.上品:
                return rareGlowColor; // 紫色
            case TreasureRarity.极品:
                return epicGlowColor; // 橙色
            case TreasureRarity.仙品:
                return immortalGlowColor; // 红色
            case TreasureRarity.完美:
                return perfectGlowColor; // 金黄色
            case TreasureRarity.先天:
                return innateGlowColor; // 玛瑙绿色
            case TreasureRarity.至宝:
                return treasureGlowColor; // 白色（用于彩色闪动）
            default:
                return rareGlowColor; // 默认紫色
        }
    }
    
    /// <summary>
    /// 启动闪光效果
    /// </summary>
    private void StartGlowEffect(Color glowColor, TreasureRarity rarity)
    {
        // 创建闪光效果对象
        if (glowEffectPrefab != null)
        {
            Transform parent = glowParent != null ? glowParent : transform;
            currentGlowEffect = Instantiate(glowEffectPrefab, parent);
            
            // 确保闪光效果在Board后面（更低的sibling index）
            EnsureGlowBehindBoard();
            
            // 设置闪光效果的颜色
            SetGlowColor(currentGlowEffect, glowColor);
            
            // 启动闪光动画
            glowCoroutine = StartCoroutine(GlowAnimation(currentGlowEffect, glowColor));
            
            Debug.Log($"[LandGlowEffect] 启动{GetRarityDisplayName(rarity)}宝物闪光效果，颜色：{GetColorName(glowColor, rarity)}");
        }
        else
        {
            Debug.LogWarning("[LandGlowEffect] 闪光效果预制体未设置");
        }
    }
    
    /// <summary>
    /// 确保闪光效果在Board后面
    /// </summary>
    private void EnsureGlowBehindBoard()
    {
        if (currentGlowEffect == null) return;
        
        // 查找Board对象
        Transform boardTransform = FindBoardTransform();
        
        if (boardTransform != null)
        {
            // 将闪光效果移动到Board前面（更低的sibling index）
            int boardIndex = boardTransform.GetSiblingIndex();
            currentGlowEffect.transform.SetSiblingIndex(boardIndex);
            
            Debug.Log($"[LandGlowEffect] 闪光效果已移动到Board后面，Board索引：{boardIndex}，闪光索引：{currentGlowEffect.transform.GetSiblingIndex()}");
        }
        else
        {
            // 如果找不到Board，将闪光效果移动到最前面
            currentGlowEffect.transform.SetAsFirstSibling();
            Debug.LogWarning("[LandGlowEffect] 找不到Board对象，将闪光效果移动到最前面");
        }
    }
    
    /// <summary>
    /// 查找Board对象
    /// </summary>
    private Transform FindBoardTransform()
    {
        Transform parent = glowParent != null ? glowParent : transform.parent;
        if (parent == null) return null;
        
        // 查找名称包含"Board"的子对象
        foreach (Transform child in parent)
        {
            if (child.name.Contains("Board"))
            {
                return child;
            }
        }
        
        return null;
    }
    
    /// <summary>
    /// 设置闪光效果的颜色
    /// </summary>
    private void SetGlowColor(GameObject glowEffect, Color color)
    {
        // 尝试获取Image组件并设置颜色
        Image[] images = glowEffect.GetComponentsInChildren<Image>();
        foreach (var image in images)
        {
            image.color = color;
        }
        
        // 尝试获取SpriteRenderer组件并设置颜色
        SpriteRenderer[] renderers = glowEffect.GetComponentsInChildren<SpriteRenderer>();
        foreach (var renderer in renderers)
        {
            renderer.color = color;
        }
        
        // 尝试获取ParticleSystem组件并设置颜色
        ParticleSystem[] particles = glowEffect.GetComponentsInChildren<ParticleSystem>();
        foreach (var particle in particles)
        {
            var main = particle.main;
            main.startColor = color;
        }
    }
    
    /// <summary>
    /// 闪光动画协程
    /// </summary>
    private System.Collections.IEnumerator GlowAnimation(GameObject glowEffect, Color baseColor)
    {
        if (glowEffect == null) yield break;
        
        float elapsed = 0f;
        bool isRainbowEffect = (baseColor == treasureGlowColor); // 至宝使用彩色闪动
        
        while (glowEffect != null)
        {
            elapsed += Time.deltaTime;
            
            Color currentColor;
            
            if (isRainbowEffect)
            {
                // 至宝：彩色闪动效果
                currentColor = GetRainbowColor(elapsed);
                
                // 应用闪光强度
                float normalizedTime = (elapsed % glowDuration) / glowDuration;
                float intensity = glowCurve.Evaluate(normalizedTime) * glowIntensity;
                currentColor *= intensity;
                currentColor.a = treasureGlowColor.a; // 保持透明度
            }
            else
            {
                // 其他稀有度：单色闪光
                float normalizedTime = (elapsed % glowDuration) / glowDuration;
                float intensity = glowCurve.Evaluate(normalizedTime) * glowIntensity;
                
                currentColor = baseColor * intensity;
                currentColor.a = baseColor.a; // 保持透明度
            }
            
            SetGlowColor(glowEffect, currentColor);
            
            yield return null;
        }
    }
    
    /// <summary>
    /// 获取彩虹色（至宝专用）
    /// </summary>
    private Color GetRainbowColor(float time)
    {
        // 使用HSV颜色空间创建彩虹效果
        float hue = (time * 0.5f) % 1f; // 色相随时间变化
        return Color.HSVToRGB(hue, 0.8f, 1f); // 饱和度0.8，亮度1.0
    }
    
    /// <summary>
    /// 停止闪光效果
    /// </summary>
    public void StopGlowEffect()
    {
        if (glowCoroutine != null)
        {
            StopCoroutine(glowCoroutine);
            glowCoroutine = null;
        }
        
        if (currentGlowEffect != null)
        {
            Destroy(currentGlowEffect);
            currentGlowEffect = null;
        }
        
        Debug.Log("[LandGlowEffect] 停止闪光效果");
    }
    
    /// <summary>
    /// 获取稀有度显示名称
    /// </summary>
    private string GetRarityDisplayName(TreasureRarity rarity)
    {
        return rarity switch
        {
            TreasureRarity.凡品 => "凡品",
            TreasureRarity.下品 => "下品", 
            TreasureRarity.中品 => "中品",
            TreasureRarity.上品 => "上品",
            TreasureRarity.极品 => "极品",
            TreasureRarity.仙品 => "仙品",
            TreasureRarity.完美 => "完美",
            TreasureRarity.先天 => "先天",
            TreasureRarity.至宝 => "至宝",
            _ => rarity.ToString()
        };
    }
    
    /// <summary>
    /// 获取颜色名称（用于调试）
    /// </summary>
    private string GetColorName(Color color, TreasureRarity rarity)
    {
        switch (rarity)
        {
            case TreasureRarity.上品: return "紫色";
            case TreasureRarity.极品: return "橙色";
            case TreasureRarity.仙品: return "红色";
            case TreasureRarity.完美: return "金黄色";
            case TreasureRarity.先天: return "玛瑙绿色";
            case TreasureRarity.至宝: return "彩色闪动";
            default: return "未知颜色";
        }
    }
    
    /// <summary>
    /// 当对象被销毁时清理资源
    /// </summary>
    private void OnDestroy()
    {
        StopGlowEffect();
    }
    
    /// <summary>
    /// 手动刷新闪光效果（在宝物被挖掘后调用）
    /// </summary>
    public void RefreshGlowEffect()
    {
        if (currentLand != null)
        {
            DetectAndShowGlow(currentLand);
        }
    }
}
