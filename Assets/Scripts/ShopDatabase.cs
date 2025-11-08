using System.Collections.Generic;
using UnityEngine;

public enum ShopItemType
{
    Tool,
    Booth,
    Pickaxe,
    Equipment
}

[System.Serializable]
public class ShopItem
{
    public string Name;
    public ShopItemType Type;
    public Sprite Icon;
    public int Price;
    public string Description;
    // 可扩展更多字段
}

[CreateAssetMenu(fileName = "ShopDatabase", menuName = "Game/ShopDatabase")]
public class ShopDatabase : ScriptableObject
{
    public List<ShopItem> Items;
} 