using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UIElements;
using Image = UnityEngine.UI.Image;

public class TreasureProbSingleItem : MonoBehaviour
{
    public Image icon;
    public TMP_Text name;  // ⚠️ 字段名必须是"name"以匹配预制体！
    public TMP_Text rarity;
    public TMP_Text prob;
    
    // 兼容性属性：提供treasureName的访问
    private TMP_Text treasureName { get { return name; } set { name = value; } }
    
    [Header("品阶相关")]
    public Image rarityIcon; // 品阶图标，如果未设置则自动查找

    public void SetItem(Treasure treasure, float probability)
    {
        // 🔧 自动查找丢失的引用（修复merge冲突导致的预制体引用丢失）
        if (icon == null)
        {
            // 尝试多个可能的名称
            icon = transform.Find("TreasureIcon")?.GetComponent<Image>();
            if (icon == null) icon = transform.Find("Icon")?.GetComponent<Image>();
            if (icon == null)
            {
                Debug.LogError($"[TreasureProbSingleItem] ❌ 找不到Icon组件！预制体引用丢失！GameObject: {gameObject.name}");
                return;
            }
            Debug.LogWarning($"[TreasureProbSingleItem] ⚠️ Icon引用丢失，已自动查找并恢复");
        }
        
        if (name == null)
        {
            name = transform.Find("TreasureName")?.GetComponent<TMP_Text>();
            if (name == null)
            {
                Debug.LogError($"[TreasureProbSingleItem] ❌ 找不到Name/TreasureName组件！预制体引用丢失！");
                return;
            }
            Debug.LogWarning($"[TreasureProbSingleItem] ⚠️ Name引用丢失，已自动查找并恢复");
        }
        
        if (rarity == null)
        {
            // 尝试多个可能的名称
            rarity = transform.Find("TreasureRarityText")?.GetComponent<TMP_Text>();
            if (rarity == null) rarity = transform.Find("Rarity")?.GetComponent<TMP_Text>();
            if (rarity == null)
            {
                Debug.LogError($"[TreasureProbSingleItem] ❌ 找不到Rarity组件！预制体引用丢失！");
                return;
            }
            Debug.LogWarning($"[TreasureProbSingleItem] ⚠️ Rarity引用丢失，已自动查找并恢复");
        }
        
        if (prob == null)
        {
            // 尝试多个可能的名称
            prob = transform.Find("TreasureProb")?.GetComponent<TMP_Text>();
            if (prob == null) prob = transform.Find("Prob")?.GetComponent<TMP_Text>();
            if (prob == null)
            {
                Debug.LogError($"[TreasureProbSingleItem] ❌ 找不到Prob组件！预制体引用丢失！");
                return;
            }
            Debug.LogWarning($"[TreasureProbSingleItem] ⚠️ Prob引用丢失，已自动查找并恢复");
        }
        
        // 设置宝物信息
        icon.sprite = treasure.FullSprite;
        name.text = treasure.treasureName;
        rarity.text = treasure.Rarity.ToString();
        
        // 限制概率显示为最多1位小数
        float percentage = probability * 100f;
        if (percentage < 0.1f && percentage > 0f)
        {
            prob.text = "<0.1%";
        }
        else
        {
            prob.text = $"{percentage:F1}%";
        }
        
        // 设置品阶图标和颜色
        SetRarityStyle(treasure.Rarity);
        
        Debug.Log($"[TreasureProbSingleItem] ✅ 成功设置宝物: {treasure.treasureName}, 概率: {percentage:F2}%");
    }
    
    private void SetRarityStyle(TreasureRarity treasureRarity)
    {
        // 如果rarityIcon没有设置，尝试自动查找
        if (rarityIcon == null)
        {
            Transform rarityIconTransform = transform.Find("RarityIcon");
            if (rarityIconTransform != null)
            {
                rarityIcon = rarityIconTransform.GetComponent<Image>();
            }
        }
        
        // 检查GameConfigManager是否可用
        if (GameConfigManager.Instance == null || !GameConfigManager.Instance.IsRarityConfigInitialized())
        {
            Debug.LogWarning("TreasureProbSingleItem: GameConfigManager或品阶配置未初始化");
            return;
        }
        
        // 获取品阶配置
        Sprite rarityBgSprite = GameConfigManager.Instance.GetRarityBackgroundTag(treasureRarity);
        Color rarityColor = GameConfigManager.Instance.GetRarityColor(treasureRarity);
        
        // 应用品阶图标
        if (rarityIcon != null && rarityBgSprite != null)
        {
            rarityIcon.sprite = rarityBgSprite;
            rarityIcon.color = rarityColor;
        }
        
        /*// 应用品阶颜色到稀有度文本
        if (rarity != null)
        {
            rarity.color = rarityColor;
        }*/
    }
}
