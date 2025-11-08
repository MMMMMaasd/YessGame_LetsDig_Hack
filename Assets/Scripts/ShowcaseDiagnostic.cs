using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 展览界面诊断工具
/// 用于检查光效和加号图标的显示问题
/// </summary>
public class ShowcaseDiagnostic : MonoBehaviour
{
    [Header("诊断设置")]
    [Tooltip("按下此键触发诊断（默认F12）")]
    public KeyCode diagnosticKey = KeyCode.F12;
    
    private void Update()
    {
        if (Input.GetKeyDown(diagnosticKey))
        {
            RunDiagnostic();
        }
    }
    
    /// <summary>
    /// 运行完整诊断
    /// </summary>
    [ContextMenu("运行诊断")]
    public void RunDiagnostic()
    {
        Debug.Log("========== 展览界面诊断开始 ==========");
        Debug.Log($"诊断时间: {System.DateTime.Now:yyyy-MM-dd HH:mm:ss}");
        
        // 1. 检查MainMenuShowcaseManager
        CheckShowcaseManager();
        
        // 2. 检查所有Treasure_Show实例
        CheckTreasureShowInstances();
        
        // 3. 检查粒子特效
        CheckParticleSystems();
        
        Debug.Log("========== 展览界面诊断结束 ==========");
    }
    
    /// <summary>
    /// 检查MainMenuShowcaseManager组件
    /// </summary>
    private void CheckShowcaseManager()
    {
        Debug.Log("\n【1/3】检查 MainMenuShowcaseManager");
        Debug.Log("--------------------------------------------------");
        
        var manager = FindObjectOfType<MainMenuShowcaseManager>();
        
        if (manager == null)
        {
            Debug.LogError("❌ 未找到 MainMenuShowcaseManager！");
            Debug.LogError("   请确保展览界面场景中有此组件");
            return;
        }
        
        Debug.Log("✓ 找到 MainMenuShowcaseManager");
        
        // 检查addIcon
        var addIconField = manager.GetType().GetField("addIcon", 
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
        
        if (addIconField != null)
        {
            Sprite addIcon = addIconField.GetValue(manager) as Sprite;
            
            if (addIcon == null)
            {
                Debug.LogError("❌ addIcon 未设置（为None）！");
                Debug.LogError("   解决方案：");
                Debug.LogError("   1. 在Project窗口搜索加号图标");
                Debug.LogError("   2. 将其拖到MainMenuShowcaseManager的Add Icon字段");
            }
            else
            {
                Debug.Log($"✓ addIcon 已设置: {addIcon.name}");
            }
        }
        
        // 检查Prefab引用
        var prefabFields = new[] { "topTreasurePanelPrefab", "normalTreasurePanelPrefab", "treasureShowPrefab" };
        foreach (var fieldName in prefabFields)
        {
            var field = manager.GetType().GetField(fieldName, 
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            
            if (field != null)
            {
                GameObject prefab = field.GetValue(manager) as GameObject;
                if (prefab == null)
                {
                    Debug.LogWarning($"⚠️  {fieldName} 未设置");
                }
                else
                {
                    Debug.Log($"✓ {fieldName}: {prefab.name}");
                }
            }
        }
    }
    
    /// <summary>
    /// 检查所有Treasure_Show实例
    /// </summary>
    private void CheckTreasureShowInstances()
    {
        Debug.Log("\n【2/3】检查 Treasure_Show 实例");
        Debug.Log("--------------------------------------------------");
        
        // 查找所有名称包含"Treasure_Show"的GameObject
        var allObjects = FindObjectsOfType<GameObject>();
        int foundCount = 0;
        
        foreach (var obj in allObjects)
        {
            if (obj.name.Contains("Treasure_Show"))
            {
                foundCount++;
                Debug.Log($"\n✓ 找到: {obj.name}");
                Debug.Log($"   完整路径: {GetFullPath(obj.transform)}");
                Debug.Log($"   激活状态: {obj.activeSelf}");
                
                // 检查子对象
                Debug.Log("   子对象:");
                foreach (Transform child in obj.transform)
                {
                    Debug.Log($"     - {child.name} (active={child.gameObject.activeSelf})");
                    
                    // 检查Scale
                    Vector3 scale = child.localScale;
                    if (scale.x < 0.1f || scale.y < 0.1f || scale.z < 0.1f)
                    {
                        Debug.LogWarning($"       ⚠️  Scale异常小: {scale}");
                    }
                    else if (scale.x > 10f || scale.y > 10f || scale.z > 10f)
                    {
                        Debug.LogWarning($"       ⚠️  Scale异常大: {scale}");
                    }
                    
                    // 检查是否有Image组件
                    var image = child.GetComponent<Image>();
                    if (image != null)
                    {
                        string spriteName = image.sprite != null ? image.sprite.name : "null";
                        Debug.Log($"       Image: sprite={spriteName}, color={image.color}");
                    }
                    
                    // 检查是否有ParticleSystem
                    var ps = child.GetComponent<ParticleSystem>();
                    if (ps != null)
                    {
                        Debug.Log($"       ✓ ParticleSystem: isPlaying={ps.isPlaying}, emission={ps.emission.enabled}");
                    }
                    
                    // 检查孙级对象
                    if (child.childCount > 0)
                    {
                        foreach (Transform grandchild in child)
                        {
                            Debug.Log($"       - {grandchild.name} (active={grandchild.gameObject.activeSelf})");
                            
                            var grandPs = grandchild.GetComponent<ParticleSystem>();
                            if (grandPs != null)
                            {
                                Debug.Log($"         ✓ ParticleSystem: isPlaying={grandPs.isPlaying}");
                            }
                        }
                    }
                }
            }
        }
        
        if (foundCount == 0)
        {
            Debug.LogWarning("⚠️  未找到任何 Treasure_Show 实例");
            Debug.LogWarning("   可能原因：");
            Debug.LogWarning("   1. 未进入展览界面");
            Debug.LogWarning("   2. Prefab实例化失败");
        }
        else
        {
            Debug.Log($"\n✓ 总共找到 {foundCount} 个 Treasure_Show 实例");
        }
    }
    
    /// <summary>
    /// 检查所有粒子系统
    /// </summary>
    private void CheckParticleSystems()
    {
        Debug.Log("\n【3/3】检查所有粒子系统");
        Debug.Log("--------------------------------------------------");
        
        var allParticleSystems = FindObjectsOfType<ParticleSystem>();
        
        if (allParticleSystems.Length == 0)
        {
            Debug.LogWarning("⚠️  场景中未找到任何粒子系统！");
            return;
        }
        
        Debug.Log($"✓ 找到 {allParticleSystems.Length} 个粒子系统");
        
        foreach (var ps in allParticleSystems)
        {
            // 只检查展览界面相关的粒子系统
            if (ps.name.Contains("Item_FX") || ps.name.Contains("Light") || ps.name.Contains("Glow"))
            {
                Debug.Log($"\n✓ {ps.name}");
                Debug.Log($"   路径: {GetFullPath(ps.transform)}");
                Debug.Log($"   激活: {ps.gameObject.activeSelf}");
                Debug.Log($"   正在播放: {ps.isPlaying}");
                Debug.Log($"   粒子数量: {ps.particleCount}");
                Debug.Log($"   发射器启用: {ps.emission.enabled}");
                
                // 检查Renderer
                var renderer = ps.GetComponent<ParticleSystemRenderer>();
                if (renderer != null)
                {
                    Debug.Log($"   渲染器启用: {renderer.enabled}");
                    Debug.Log($"   sortingLayerName: {renderer.sortingLayerName}");
                    Debug.Log($"   sortingOrder: {renderer.sortingOrder}");
                }
                
                // 检查主模块颜色
                var main = ps.main;
                Debug.Log($"   主颜色: {main.startColor.color}");
                Debug.Log($"   大小: {main.startSize.constant}");
                Debug.Log($"   生命周期: {main.startLifetime.constant}");
            }
        }
    }
    
    /// <summary>
    /// 获取GameObject的完整路径
    /// </summary>
    private string GetFullPath(Transform transform)
    {
        string path = transform.name;
        while (transform.parent != null)
        {
            transform = transform.parent;
            path = transform.name + "/" + path;
        }
        return path;
    }
}

