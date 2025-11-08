using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "PickaxeDatabase", menuName = "Game/PickaxeDatabase")]
public class PickaxeDatabase : ScriptableObject
{
    [Header("锄头数据库")]
    [Tooltip("所有锄头的配置数据。运行时数据（OwnedCount等）会被自动隐藏。")]
    public List<PickaxeData> AllPickaxes;
    
    [Space(10)]
    [Header("编辑器帮助")]
    [TextArea(3, 5)]
    [SerializeField]
    private string editorHelp = "编辑说明：\n• 基础信息：配置锄头ID、名称、描述\n• 属性设置：配置稀有度、价格、挖掘力、身价\n• 视觉设置：配置锄头图标\n• 运行时数据已自动隐藏，无需手动编辑";
    
    /// <summary>
    /// 通过ID获取锄头数据
    /// </summary>
    /// <param name="id">锄头ID</param>
    /// <returns>对应的锄头数据，如果找不到则返回null</returns>
    public PickaxeData GetPickaxeById(int id)
    {
        return AllPickaxes?.Find(p => p.PickaxeID == id);
    }
} 