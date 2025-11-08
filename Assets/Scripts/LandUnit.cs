using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "New Land Unit", menuName = "Game/Land Unit")]
public class LandUnit : ScriptableObject
{
    [Header("基础信息")]
    public string unitName = "地块单元";
    public string unitID = "unit_001";
    public Sprite unitIcon;
    
    [Header("层数配置")]
    public int layerCount = 1;
    [Tooltip("每层的Sprite，从底层到顶层排列")]
    public List<Sprite> layerSprites = new List<Sprite>();
    
    [Header("挖掘配置")]
    public bool isDiggable = true;
    public int digCost = 1; // 挖掘消耗的体力
    
    [Header("视觉效果")]
    public Color tintColor = Color.white;
    public bool useCustomScale = false;
    public Vector3 customScale = Vector3.one;
    
    [Header("描述信息")]
    [TextArea(2, 4)]
    public string description = "地块单元描述";
    
    // 验证配置完整性
    public bool IsConfigValid()
    {
        if (string.IsNullOrEmpty(unitName))
            return false;
            
        if (layerCount <= 0)
            return false;
            
        if (layerSprites == null || layerSprites.Count != layerCount)
            return false;
            
        // 检查每层都有对应的Sprite
        for (int i = 0; i < layerSprites.Count; i++)
        {
            if (layerSprites[i] == null)
                return false;
        }
        
        return true;
    }
    
    // 获取配置问题列表
    public List<string> GetConfigIssues()
    {
        var issues = new List<string>();
        
        if (string.IsNullOrEmpty(unitName))
            issues.Add("单元名称未设置");
            
        if (layerCount <= 0)
            issues.Add("层数必须大于0");
            
        if (layerSprites == null || layerSprites.Count != layerCount)
            issues.Add($"层数({layerCount})与Sprite数量({layerSprites?.Count ?? 0})不匹配");
            
        for (int i = 0; i < layerSprites.Count; i++)
        {
            if (layerSprites[i] == null)
                issues.Add($"第{i+1}层的Sprite未设置");
        }
        
        if (unitIcon == null)
            issues.Add("单元图标未设置");
            
        return issues;
    }
    
    // 获取指定层的Sprite
    public Sprite GetLayerSprite(int layerIndex)
    {
        if (layerIndex < 0 || layerIndex >= layerSprites.Count)
            return null;
        return layerSprites[layerIndex];
    }
    
    // 获取所有层的Sprite数组
    public Sprite[] GetAllLayerSprites()
    {
        return layerSprites.ToArray();
    }
}


[System.Serializable]
public class LandUnitGridCell
{
    public int x_in_land;
    public int y_in_land;
    public LandUnit landUnit;
}




