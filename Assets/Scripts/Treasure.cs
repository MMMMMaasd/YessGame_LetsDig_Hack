using System.Collections.Generic;
using UnityEngine;
using ConfigSystem;

public enum TreasureRarity
{
    凡品,
    下品,
    中品,
    上品,
    极品,
    仙品,
    完美,
    先天,
    至宝
}

[CreateAssetMenu(fileName = "New Treasure", menuName = "Game/Treasure")]
public class Treasure : ScriptableObject
{
    public string Treasure_ID; // 宝物ID - 唯一区分符
    public string treasureName; // 宝物名称
    public List<Vector2Int> Shape; // 格子分布（相对坐标）
    public List<Sprite> PartSprites; // 各格子部分插画
    public Sprite FullSprite; // 完整插画
    public bool IsInLand; // 是否在地块中
    public bool IsInInventory; // 是否在玩家仓库
    public float PassiveIncome; // 被动金钱收入
    public TreasureRarity Rarity; // 宝物稀有度
    public int Level = 1; // 宝物等级，默认为1级
    public string Description; // 宝物描述
    public int BaseValue; // 宝物基础价值
    public int RequiredFragments = 20; // 合成该宝物需要的碎片数量
    public int Quality = 5; // 宝物品质（默认为凡品=5）

    // 根据等级和品质计算实际价值
    public int GetActualValue()
    {
        // 🔧 修正的价值计算公式：价值 = 品质 × 等级 × 10 + 基础价值 + 等级加成
        int qualityValue = Quality * Level * 10;
        int baseValue = BaseValue;
        
        // 根据品级设置不同的价值增长节点（保留原有等级系统）
        int levelIncrease = 0;
        switch (Rarity)
        {
            case TreasureRarity.凡品:
                levelIncrease = (Level - 1) / 25 * 50;
                break;
            case TreasureRarity.下品:
                levelIncrease = (Level - 1) / 22 * 100;
                break;
            case TreasureRarity.中品:
                levelIncrease = (Level - 1) / 20 * 200;
                break;
            case TreasureRarity.上品:
                levelIncrease = (Level - 1) / 18 * 400;
                break;
            case TreasureRarity.极品:
                levelIncrease = (Level - 1) / 15 * 800;
                break;
            case TreasureRarity.仙品:
                levelIncrease = (Level - 1) / 12 * 1500;
                break;
            case TreasureRarity.完美:
                levelIncrease = (Level - 1) / 10 * 3000;
                break;
            case TreasureRarity.先天:
                levelIncrease = (Level - 1) / 8 * 6000;
                break;
            case TreasureRarity.至宝:
                levelIncrease = (Level - 1) / 5 * 12000;
                break;
        }
        
        return qualityValue + baseValue + levelIncrease;
    }
    
    /// <summary>
    /// 获取品质对应的基础数值
    /// </summary>
    public static int GetQualityBaseValue(TreasureRarity rarity)
    {
        switch (rarity)
        {
            case TreasureRarity.凡品: return 5;
            case TreasureRarity.下品: return 10;
            case TreasureRarity.中品: return 20;
            case TreasureRarity.上品: return 30;
            case TreasureRarity.极品: return 40;
            case TreasureRarity.仙品: return 60;
            case TreasureRarity.完美: return 100;
            case TreasureRarity.先天: return 150;
            case TreasureRarity.至宝: return 300;
            default: return 5;
        }
    }
    
    /// <summary>
    /// 初始化宝物品质（从配置中读取）
    /// </summary>
    public void InitializeQuality()
    {
        // 🔧 修复：从TreasureConfig中读取Quality值，而不是基于稀有度计算
        var config = ConfigManager.Instance?.GetTreasureConfigByName(treasureName);
        if (config != null)
        {
            Quality = config.Quality;
            Debug.Log($"[Treasure] 从配置读取品质: {treasureName} = {Quality}");
        }
        else
        {
            // 如果找不到配置，使用基于稀有度的默认值
            Quality = GetQualityBaseValue(Rarity);
            Debug.LogWarning($"[Treasure] 找不到宝物配置 {treasureName}，使用默认品质: {Quality}");
        }
    }

    // 根据等级计算实际的被动收入
    public float GetActualPassiveIncome()
    {
        float baseIncome = PassiveIncome;
        
        // 根据品级设置不同的升级倍数
        float multiplier = 1.0f;
        switch (Rarity)
        {
            case TreasureRarity.凡品:
                // 凡品宝物：每25级翻倍
                multiplier = Mathf.Pow(2.0f, (Level - 1) / 25);
                break;
            case TreasureRarity.下品:
                // 下品宝物：每22级翻倍
                multiplier = Mathf.Pow(2.0f, (Level - 1) / 22);
                break;
            case TreasureRarity.中品:
                // 中品宝物：每20级翻倍
                multiplier = Mathf.Pow(2.0f, (Level - 1) / 20);
                break;
            case TreasureRarity.上品:
                // 上品宝物：每18级翻倍
                multiplier = Mathf.Pow(2.0f, (Level - 1) / 18);
                break;
            case TreasureRarity.极品:
                // 极品宝物：每15级翻倍
                multiplier = Mathf.Pow(2.0f, (Level - 1) / 15);
                break;
            case TreasureRarity.仙品:
                // 仙品宝物：每12级翻倍
                multiplier = Mathf.Pow(2.0f, (Level - 1) / 12);
                break;
            case TreasureRarity.完美:
                // 完美宝物：每10级翻倍
                multiplier = Mathf.Pow(2.0f, (Level - 1) / 10);
                break;
            case TreasureRarity.先天:
                // 先天宝物：每8级翻倍
                multiplier = Mathf.Pow(2.0f, (Level - 1) / 8);
                break;
            case TreasureRarity.至宝:
                // 至宝：每5级翻倍
                multiplier = Mathf.Pow(2.0f, (Level - 1) / 5);
                break;
        }
        
        return baseIncome * multiplier;
    }

    // 获取升级所需的下一个等级
    public int GetNextLevel()
    {
        return Level + 1;
    }

    // 获取升级后的被动收入
    public float GetNextLevelPassiveIncome()
    {
        int nextLevel = GetNextLevel();
        float baseIncome = PassiveIncome;
        
        float multiplier = 1.0f;
        switch (Rarity)
        {
            case TreasureRarity.凡品:
                multiplier = Mathf.Pow(2.0f, (nextLevel - 1) / 25);
                break;
            case TreasureRarity.下品:
                multiplier = Mathf.Pow(2.0f, (nextLevel - 1) / 22);
                break;
            case TreasureRarity.中品:
                multiplier = Mathf.Pow(2.0f, (nextLevel - 1) / 20);
                break;
            case TreasureRarity.上品:
                multiplier = Mathf.Pow(2.0f, (nextLevel - 1) / 18);
                break;
            case TreasureRarity.极品:
                multiplier = Mathf.Pow(2.0f, (nextLevel - 1) / 15);
                break;
            case TreasureRarity.仙品:
                multiplier = Mathf.Pow(2.0f, (nextLevel - 1) / 12);
                break;
            case TreasureRarity.完美:
                multiplier = Mathf.Pow(2.0f, (nextLevel - 1) / 10);
                break;
            case TreasureRarity.先天:
                multiplier = Mathf.Pow(2.0f, (nextLevel - 1) / 8);
                break;
            case TreasureRarity.至宝:
                multiplier = Mathf.Pow(2.0f, (nextLevel - 1) / 5);
                break;
        }
        
        return baseIncome * multiplier;
    }
}

// 扩展方法，获取稀有度的中文显示名称
public static class TreasureRarityExtensions
{
    public static string GetDisplayName(this TreasureRarity rarity)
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