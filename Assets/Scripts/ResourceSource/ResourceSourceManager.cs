using System.Collections.Generic;

/// <summary>
/// 资源获取途径配置数据结构
/// 用于在ResourceSourcePopup中兼容现有UI组件
/// 注意：这只是一个数据传输对象(DTO)，不再用于配置加载
/// 实际配置现在使用ObtainMethodConfig.csv
/// </summary>
[System.Serializable]
public class ResourceSourceConfig
{
    public string ResourceID;           // 资源ID（已弃用，保留兼容）
    public string ResourceType;         // 资源类型（已弃用，保留兼容）
    public string SourceName;           // 获取途径名称（如"商店购买"）
    public string SourceDescription;    // 详细描述
    public string TargetUI;             // 跳转目标UI
    public int Priority;                // 优先级
    public bool IsEnabled;              // 是否启用
    public bool RequiresMaterial;       // 是否需要材料
    public int MaterialItemID;          // 材料ItemID
}
