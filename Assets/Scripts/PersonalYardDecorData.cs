using UnityEngine;

public enum YardDecorType { Roof, Wall, Well, Altar, Gate }
public enum YardDecorBonusType { Add, Mul }
// 使用统一的稀有度枚举
// public enum YardDecorRarity { 普通, 稀有, 史诗, 传说 }

[System.Serializable]
public class PersonalYardDecorData
{
    public int ID;
    public string Name;
    public string Description;
    public YardDecorType Type;
    public YardDecorBonusType BonusType; // 新增：加成类型
    public int VisitorBonus; // 加法加成
    public float VisitorMul = 1f; // 乘法加成，默认为1
    public int Price;
    public TreasureRarity Rarity;
    public Sprite Icon;
    public int Value; // 院子装饰价值
}

// 扩展方法，获取稀有度的中文显示名称
// 使用统一的稀有度扩展方法
// public static class YardDecorRarityExtensions
// {
//     public static string GetDisplayName(this YardDecorRarity rarity)
//     {
//         return rarity switch
//         {
//             YardDecorRarity.普通 => "普通",
//             YardDecorRarity.稀有 => "稀有",
//             YardDecorRarity.史诗 => "史诗",
//             YardDecorRarity.传说 => "传说",
//             _ => rarity.ToString()
//         };
//     }
// } 