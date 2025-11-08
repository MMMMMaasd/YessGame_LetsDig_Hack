using UnityEngine;

/// <summary>
/// MasterParams数据结构（全局共享）
/// 用于从 MasterParams.json 加载配置参数
/// </summary>
[System.Serializable]
public class MasterParam
{
    public string Category;
    public string ParamKey;
    public float ParamValue;
    public string Description;
    public string Formula;
}

[System.Serializable]
public class MasterParamsWrapper
{
    public MasterParam[] items;
}
