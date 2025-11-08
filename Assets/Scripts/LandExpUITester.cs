using UnityEngine;

/// <summary>
/// 地块经验UI测试器 - 专门用于测试挖掘界面的实时更新
/// </summary>
public class LandExpUITester : MonoBehaviour
{
    [Header("测试设置")]
    [Tooltip("是否启用自动测试")]
    public bool enableAutoTest = false;
    
    [Tooltip("自动测试间隔（秒）")]
    public float testInterval = 2f;
    
    [Tooltip("每次测试添加的经验")]
    public int expPerTest = 5;
    
    private float lastTestTime = 0f;

    void Update()
    {
        if (enableAutoTest && Time.time - lastTestTime >= testInterval)
        {
            TestAddExperienceToCurrentLand();
            lastTestTime = Time.time;
        }
        
        // 快捷键测试
        if (Input.GetKeyDown(KeyCode.E))
        {
            TestAddExperienceToCurrentLand();
        }
        
        if (Input.GetKeyDown(KeyCode.R))
        {
            TestRefreshUI();
        }
        
        if (Input.GetKeyDown(KeyCode.L))
        {
            TestShowLandInfo();
        }
    }

    /// <summary>
    /// 测试为当前地块添加经验
    /// </summary>
    [ContextMenu("测试添加经验")]
    public void TestAddExperienceToCurrentLand()
    {
        if (DigManager.Instance?.CurrentLand == null)
        {
            Debug.LogWarning("[LandExpUITester] 当前没有地块");
            return;
        }
        
        string landID = DigManager.Instance.CurrentLand.LandID;
        
        // 获取添加前的状态
        var beforeData = LandLevelManager.Instance?.GetLandExperience(landID);
        int beforeLevel = beforeData?.currentLevel ?? 1;
        int beforeExp = beforeData?.currentExp ?? 0;
        
        Debug.Log($"[LandExpUITester] 测试添加经验 - 添加前: 地块 {landID}, 等级 {beforeLevel}, 经验 {beforeExp}");
        
        // 添加经验
        bool leveledUp = LandLevelManager.Instance.AddLandExperience(landID, expPerTest);
        
        // 获取添加后的状态
        var afterData = LandLevelManager.Instance?.GetLandExperience(landID);
        int afterLevel = afterData?.currentLevel ?? 1;
        int afterExp = afterData?.currentExp ?? 0;
        
        Debug.Log($"[LandExpUITester] 测试添加经验 - 添加后: 地块 {landID}, 等级 {afterLevel}, 经验 {afterExp}, 是否升级: {leveledUp}");
        
        // 验证UI是否更新
        if (DigStatusManager.Instance?.landExpUI != null)
        {
            Debug.Log("[LandExpUITester] DigStatusManager的LandExpUI存在，应该会自动更新");
        }
        else
        {
            Debug.LogWarning("[LandExpUITester] DigStatusManager的LandExpUI不存在！");
        }
    }

    /// <summary>
    /// 测试手动刷新UI
    /// </summary>
    [ContextMenu("测试刷新UI")]
    public void TestRefreshUI()
    {
        Debug.Log("[LandExpUITester] 手动刷新UI");
        
        if (DigStatusManager.Instance != null)
        {
            DigStatusManager.Instance.RefreshLandExpDisplay();
            Debug.Log("[LandExpUITester] 已调用DigStatusManager.RefreshLandExpDisplay()");
        }
        else
        {
            Debug.LogError("[LandExpUITester] DigStatusManager.Instance 为 null");
        }
    }

    /// <summary>
    /// 显示当前地块信息
    /// </summary>
    [ContextMenu("显示地块信息")]
    public void TestShowLandInfo()
    {
        if (DigManager.Instance?.CurrentLand == null)
        {
            Debug.LogWarning("[LandExpUITester] 当前没有地块");
            return;
        }
        
        var currentLand = DigManager.Instance.CurrentLand;
        var expData = LandLevelManager.Instance?.GetLandExperience(currentLand.LandID);
        
        Debug.Log("========== 当前地块信息 ==========");
        Debug.Log($"地块ID: {currentLand.LandID}");
        Debug.Log($"地块名称: {currentLand.Name}");
        
        if (expData != null)
        {
            Debug.Log($"当前等级: {expData.currentLevel}");
            Debug.Log($"当前经验: {expData.currentExp}");
            Debug.Log($"挖掘次数: {expData.totalDigCount}");
            
            var levelData = LandLevelManager.Instance.GetLandLevelData(currentLand.LandID);
            Debug.Log($"等级名称: {levelData.displayName}");
            Debug.Log($"等级加成: +{levelData.levelBonus * 100:F1}%");
        }
        else
        {
            Debug.LogWarning("没有经验数据");
        }
        
        // 检查UI状态
        if (DigStatusManager.Instance?.landExpUI != null)
        {
            Debug.Log("✅ DigStatusManager的LandExpUI已连接");
        }
        else
        {
            Debug.LogError("❌ DigStatusManager的LandExpUI未连接");
        }
        
        Debug.Log("================================");
    }

    /// <summary>
    /// 测试升级效果
    /// </summary>
    [ContextMenu("强制升级测试")]
    public void TestForceLevel()
    {
        if (DigManager.Instance?.CurrentLand == null)
        {
            Debug.LogWarning("[LandExpUITester] 当前没有地块");
            return;
        }
        
        string landID = DigManager.Instance.CurrentLand.LandID;
        
        // 获取当前等级
        var expData = LandLevelManager.Instance?.GetLandExperience(landID);
        if (expData == null)
        {
            Debug.LogError("[LandExpUITester] 无法获取经验数据");
            return;
        }
        
        // 计算升级所需经验
        int nextLevel = expData.currentLevel + 1;
        int requiredExp = LandLevelManager.Instance.levelConfig.GetRequiredExpForLevel(nextLevel);
        int expNeeded = requiredExp - expData.currentExp;
        
        if (expNeeded > 0)
        {
            Debug.Log($"[LandExpUITester] 强制升级 - 需要添加 {expNeeded} 经验");
            LandLevelManager.Instance.AddLandExperience(landID, expNeeded);
        }
        else
        {
            Debug.Log("[LandExpUITester] 已经可以升级或已达最高等级");
        }
    }

    void OnGUI()
    {
        if (!Application.isPlaying) return;
        
        GUILayout.BeginArea(new Rect(Screen.width - 220, 10, 200, 300));
        GUILayout.Label("地块经验UI测试器", GUI.skin.box);
        
        if (GUILayout.Button("添加经验 (E键)"))
        {
            TestAddExperienceToCurrentLand();
        }
        
        if (GUILayout.Button("刷新UI (R键)"))
        {
            TestRefreshUI();
        }
        
        if (GUILayout.Button("显示地块信息 (L键)"))
        {
            TestShowLandInfo();
        }
        
        if (GUILayout.Button("强制升级"))
        {
            TestForceLevel();
        }
        
        GUILayout.Space(10);
        
        enableAutoTest = GUILayout.Toggle(enableAutoTest, "自动测试");
        
        if (enableAutoTest)
        {
            GUILayout.Label($"间隔: {testInterval:F1}秒");
            testInterval = GUILayout.HorizontalSlider(testInterval, 0.5f, 5f);
        }
        
        GUILayout.Space(10);
        GUILayout.Label("快捷键:");
        GUILayout.Label("E - 添加经验");
        GUILayout.Label("R - 刷新UI");
        GUILayout.Label("L - 显示信息");
        
        GUILayout.EndArea();
    }
}
