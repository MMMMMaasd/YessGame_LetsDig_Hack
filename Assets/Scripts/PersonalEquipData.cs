using UnityEngine;

public enum EquipType { Helmet, Clothes, Shoes, Necklace, Wristband, Belt, Ring, Jewelry, Cape }
public enum EquipBonusType { Add, Mul, Super }
// 使用统一的稀有度枚举
// public enum EquipRarity { 普通, 稀有, 史诗, 传说 }

[System.Serializable]
public class PersonalEquipData
{
    public int ID;
    public string Name;
    public string Description;
    public EquipType Type;
    public EquipBonusType BonusType;
    public float StaminaBonus; // 加成数值
    public int Price;
    public TreasureRarity Rarity;
    public Sprite Icon;
    public int Value; // 装备价值
}

// 扩展方法，获取稀有度的中文显示名称
// 使用统一的稀有度扩展方法
// public static class EquipRarityExtensions
// {
//     public static string GetDisplayName(this EquipRarity rarity)
//     {
//         return rarity switch
//         {
//             EquipRarity.普通 => "普通",
//             EquipRarity.稀有 => "稀有",
//             EquipRarity.史诗 => "史诗",
//             EquipRarity.传说 => "传说",
//             _ => rarity.ToString()
//         };
//     }
// } 