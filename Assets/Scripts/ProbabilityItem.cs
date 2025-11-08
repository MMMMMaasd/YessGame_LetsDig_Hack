using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 概率条目组件
/// 用于显示单个稀有度的概率信息
/// </summary>
public class ProbabilityItem : MonoBehaviour
{
    [Header("UI组件")]
    public Image backgroundImage; // 背景图片
    public TMP_Text rarityText; // 稀有度文本
    public TMP_Text probabilityText; // 概率文本
    public Image rarityIcon; // 稀有度图标（可选）
    
    /// <summary>
    /// 设置概率条目数据
    /// </summary>
    /// <param name="rarity">稀有度</param>
    /// <param name="probability">概率（百分比）</param>
    /// <param name="color">稀有度颜色</param>
    public void SetData(TreasureRarity rarity, float probability, Color color)
    {
        // 设置背景颜色（完全不透明）
        if (backgroundImage != null)
        {
            Color bgColor = color;
            bgColor.a = 1.0f; // 完全不透明
            backgroundImage.color = bgColor;
        }
        
        // 设置稀有度文本
        if (rarityText != null)
        {
            rarityText.text = GetRarityDisplayName(rarity);
            rarityText.color = Color.white; // 统一使用白色
        }
        
        // 设置概率文本
        if (probabilityText != null)
        {
            probabilityText.text = $"{probability:F1}%";
            probabilityText.color = Color.white; // 统一使用白色
        }
        
        // 设置稀有度图标颜色（如果有）
        if (rarityIcon != null)
        {
            rarityIcon.color = color;
        }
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
}
