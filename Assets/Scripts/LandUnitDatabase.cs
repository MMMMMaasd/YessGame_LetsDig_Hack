using UnityEngine;
using System.Collections.Generic;
using System.Linq;

[CreateAssetMenu(fileName = "LandUnitDatabase", menuName = "Game/Land Unit Database")]
public class LandUnitDatabase : ScriptableObject
{
    [Header("地块单元集合")]
    public List<LandUnit> landUnits = new List<LandUnit>();
    
    [Header("自动加载设置")]
    public bool autoLoadFromResources = true;
    public string resourcesPath = "Data/LandUnits";
    
    private static LandUnitDatabase _instance;
    public static LandUnitDatabase Instance
    {
        get
        {
            if (_instance == null)
            {
                _instance = Resources.Load<LandUnitDatabase>("Data/LandUnitDatabase");
                if (_instance == null)
                {
                    Debug.LogError("找不到LandUnitDatabase，请在Resources文件夹中创建");
                }
            }
            return _instance;
        }
    }
    
    private void OnEnable()
    {
        if (autoLoadFromResources)
        {
            LoadLandUnitsFromResources();
        }
    }
    
    // 从Resources文件夹加载地块单元
    public void LoadLandUnitsFromResources()
    {
        if (string.IsNullOrEmpty(resourcesPath))
            return;
            
        var loadedUnits = Resources.LoadAll<LandUnit>(resourcesPath);
        landUnits.Clear();
        landUnits.AddRange(loadedUnits);
        
        Debug.Log($"从Resources/{resourcesPath}加载了{landUnits.Count}个地块单元");
    }
    
    // 根据ID获取地块单元
    public LandUnit GetLandUnitByID(string unitID)
    {
        return landUnits.FirstOrDefault(unit => unit.unitID == unitID);
    }
    
    // 根据名称获取地块单元
    public LandUnit GetLandUnitByName(string unitName)
    {
        return landUnits.FirstOrDefault(unit => unit.unitName == unitName);
    }
    
    // 获取所有指定层数的地块单元
    public List<LandUnit> GetLandUnitsByLayerCount(int layerCount)
    {
        return landUnits.Where(unit => unit.layerCount == layerCount).ToList();
    }
    
    // 获取所有可挖掘的地块单元
    public List<LandUnit> GetDiggableLandUnits()
    {
        return landUnits.Where(unit => unit.isDiggable).ToList();
    }
    
    // 验证所有地块单元配置
    public List<string> ValidateAllLandUnits()
    {
        var allIssues = new List<string>();
        
        foreach (var unit in landUnits)
        {
            if (unit == null)
            {
                allIssues.Add("存在空的地块单元引用");
                continue;
            }
            
            var issues = unit.GetConfigIssues();
            foreach (var issue in issues)
            {
                allIssues.Add($"[{unit.unitName}] {issue}");
            }
        }
        
        return allIssues;
    }
    
    // 获取统计信息
    public string GetDatabaseInfo()
    {
        int totalUnits = landUnits.Count;
        int validUnits = landUnits.Count(unit => unit != null && unit.IsConfigValid());
        int invalidUnits = totalUnits - validUnits;
        
        var layerCounts = landUnits
            .Where(unit => unit != null)
            .GroupBy(unit => unit.layerCount)
            .OrderBy(group => group.Key)
            .Select(group => $"{group.Key}层: {group.Count()}个");
        
        return $"地块单元数据库信息:\n" +
               $"总数: {totalUnits}\n" +
               $"有效: {validUnits}\n" +
               $"无效: {invalidUnits}\n" +
               $"层数分布: {string.Join(", ", layerCounts)}";
    }
}






