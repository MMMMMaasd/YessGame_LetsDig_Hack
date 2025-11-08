using UnityEngine;
using System.IO;
using System.Collections.Generic;

public class DataExportTool : MonoBehaviour
{
    [Header("导出设置")]
    public string exportPath = "Assets/ExportedData/";
    public bool exportOnStart = false;
    
    void Start()
    {
        if (exportOnStart)
        {
            ExportAllData();
        }
    }
    
    [ContextMenu("导出所有数据")]
    public void ExportAllData()
    {
        // 确保导出目录存在
        if (!Directory.Exists(exportPath))
        {
            Directory.CreateDirectory(exportPath);
        }
        
        // 导出宝物数据库
        ExportTreasureDatabase();
        
        // 导出装备数据库
        ExportEquipDatabase();
        
        // 导出院子装饰数据库
        ExportYardDecorDatabase();
        
        // 导出锄头数据库
        ExportPickaxeDatabase();
        
        // 导出游戏配置
        ExportGameConfig();
        
        Debug.Log($"所有数据已导出到: {exportPath}");
    }
    
    void ExportTreasureDatabase()
    {
        var db = Resources.Load<TreasureDatabase>("Data/TreasureDatabase");
        if (db != null)
        {
            var treasureData = new List<object>();
            foreach (var treasure in db.AllTreasures)
            {
                treasureData.Add(new
                {
                    name = treasure.treasureName,
                    description = treasure.Description,
                    rarity = treasure.Rarity.ToString(),
                    baseValue = treasure.BaseValue,
                    passiveIncome = treasure.PassiveIncome,
                    fullSprite = treasure.FullSprite != null ? treasure.FullSprite.name : "",
                    partSprites = treasure.PartSprites != null ? 
                        System.Array.ConvertAll(treasure.PartSprites.ToArray(), s => s != null ? s.name : "") : 
                        new string[0]
                });
            }
            
            string json = JsonUtility.ToJson(new { treasures = treasureData }, true);
            File.WriteAllText(Path.Combine(exportPath, "treasures.json"), json);
            Debug.Log("宝物数据库已导出");
        }
    }
    
    void ExportEquipDatabase()
    {
        var db = Resources.Load<PersonalEquipDatabase>("Data/PersonalEquipDatabase");
        if (db != null)
        {
            var equipData = new List<object>();
            foreach (var equip in db.AllEquips)
            {
                equipData.Add(new
                {
                    id = equip.ID,
                    name = equip.Name,
                    description = equip.Description,
                    type = equip.Type.ToString(),
                    rarity = equip.Rarity.ToString(),
                    value = equip.Value,
                    staminaBonus = equip.StaminaBonus,
                    bonusType = equip.BonusType.ToString(),
                    icon = equip.Icon != null ? equip.Icon.name : ""
                });
            }
            
            string json = JsonUtility.ToJson(new { equipment = equipData }, true);
            File.WriteAllText(Path.Combine(exportPath, "equipment.json"), json);
            Debug.Log("装备数据库已导出");
        }
    }
    
    void ExportYardDecorDatabase()
    {
        var db = Resources.Load<PersonalYardDecorDatabase>("Data/PersonalYardDecorDatabase");
        if (db != null)
        {
            var decorData = new List<object>();
            foreach (var decor in db.AllDecors)
            {
                decorData.Add(new
                {
                    id = decor.ID,
                    name = decor.Name,
                    description = decor.Description,
                    type = decor.Type.ToString(),
                    rarity = decor.Rarity.ToString(),
                    value = decor.Value,
                    visitorBonus = decor.VisitorBonus,
                    visitorMul = decor.VisitorMul,
                    bonusType = decor.BonusType.ToString(),
                    icon = decor.Icon != null ? decor.Icon.name : ""
                });
            }
            
            string json = JsonUtility.ToJson(new { yardDecorations = decorData }, true);
            File.WriteAllText(Path.Combine(exportPath, "yard_decorations.json"), json);
            Debug.Log("院子装饰数据库已导出");
        }
    }
    
    void ExportPickaxeDatabase()
    {
        var db = Resources.Load<PickaxeDatabase>("Data/PickaxeDatabase");
        if (db != null)
        {
            var pickaxeData = new List<object>();
            foreach (var pickaxe in db.AllPickaxes)
            {
                pickaxeData.Add(new
                {
                    id = pickaxe.PickaxeID,
                    name = pickaxe.Name,
                    description = pickaxe.Desc,
                    rarity = pickaxe.Rarity.GetDisplayName(),
                    power = pickaxe.Power,
                    price = pickaxe.Price,
                    value = pickaxe.Value,
                    icon = pickaxe.Icon != null ? pickaxe.Icon.name : ""
                });
            }
            
            string json = JsonUtility.ToJson(new { pickaxes = pickaxeData }, true);
            File.WriteAllText(Path.Combine(exportPath, "pickaxes.json"), json);
            Debug.Log("锄头数据库已导出");
        }
    }
    
    void ExportGameConfig()
    {
        if (GameConfigManager.Instance != null && GameConfigManager.Instance.gameConfig != null)
        {
            var config = GameConfigManager.Instance.gameConfig;
            var configData = new
            {
                playerSettings = new
                {
                    initialGold = config.initialGold,
                    initialStamina = config.initialStamina,
                    // initialNetWorth已移除，身价现在只基于宝物价值实时计算
                    initialVisitorCount = config.initialVisitorCount
                },
                passiveIncomeSettings = new
                {
                    interval = config.passiveIncomeInterval,
                    visitorMultiplier = config.visitorIncomeMultiplier
                },
                worshipSettings = new
                {
                    singlePrice = config.worshipSinglePrice,
                    tenPrice = config.worshipTenPrice
                },
                pickaxeSettings = new
                {
                    unlockPrice = config.pickaxeSlotUnlockPrice
                },
                initialEquipment = new
                {
                    startWithNoEquipment = config.startWithNoEquipment,
                    equipIDs = config.initialEquipIDs,
                    yardDecorIDs = config.initialYardDecorIDs,
                    pickaxeIDs = config.initialPickaxeIDs
                },
                landGrades = config.landGradeConfigs
            };
            
            string json = JsonUtility.ToJson(configData, true);
            File.WriteAllText(Path.Combine(exportPath, "game_config.json"), json);
            Debug.Log("游戏配置已导出");
        }
    }
    
    [ContextMenu("从JSON导入数据")]
    public void ImportFromJSON()
    {
        Debug.Log("从JSON导入数据功能需要根据具体需求实现");
        // 这里可以实现从JSON文件导入数据的功能
        // 可以用于游戏上线后的数据更新
    }
} 