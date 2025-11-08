using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// 地块经验调试器 - 用于验证地块经验系统的数据准确性
/// </summary>
public class LandExpDebugger : MonoBehaviour
{
    [Header("调试设置")]
    [Tooltip("是否启用详细调试日志")]
    public bool enableDetailedLogs = true;
    
    [Tooltip("是否在UI中显示调试信息")]
    public bool showDebugUI = true;
    
    [Header("测试功能")]
    [Tooltip("指定地块ID进行测试")]
    public string testLandID = "land_001";
    
    [Tooltip("添加经验数量")]
    public int expToAdd = 10;

    private void Start()
    {
        if (enableDetailedLogs)
        {
            Debug.Log("[LandExpDebugger] 地块经验调试器已启动");
            
            // 延迟执行初始验证，确保所有管理器都已初始化
            Invoke(nameof(PerformInitialValidation), 1f);
        }
    }

    /// <summary>
    /// 执行初始验证
    /// </summary>
    private void PerformInitialValidation()
    {
        Debug.Log("========== 地块经验系统验证开始 ==========");
        
        // 1. 验证管理器状态
        ValidateManagers();
        
        // 2. 验证配置文件
        ValidateConfiguration();
        
        // 3. 验证玩家数据
        ValidatePlayerData();
        
        // 4. 验证当前地块
        ValidateCurrentLand();
        
        Debug.Log("========== 地块经验系统验证结束 ==========");
    }

    /// <summary>
    /// 验证管理器状态
    /// </summary>
    private void ValidateManagers()
    {
        Debug.Log("--- 验证管理器状态 ---");
        
        // 检查LandLevelManager
        if (LandLevelManager.Instance == null)
        {
            Debug.LogError("❌ LandLevelManager.Instance 为 null！请确保场景中有LandLevelManager GameObject");
            return;
        }
        Debug.Log("✅ LandLevelManager 实例存在");
        
        // 检查DigManager
        if (DigManager.Instance == null)
        {
            Debug.LogError("❌ DigManager.Instance 为 null！");
            return;
        }
        Debug.Log("✅ DigManager 实例存在");
        
        // 检查配置
        if (LandLevelManager.Instance.levelConfig == null)
        {
            Debug.LogError("❌ LandLevelManager.levelConfig 为 null！请在Inspector中设置LandLevelConfig");
            return;
        }
        Debug.Log("✅ LandLevelConfig 配置存在");
    }

    /// <summary>
    /// 验证配置文件
    /// </summary>
    private void ValidateConfiguration()
    {
        Debug.Log("--- 验证配置文件 ---");
        
        var config = LandLevelManager.Instance.levelConfig;
        if (config == null) return;
        
        Debug.Log($"基础经验/挖掘: {config.baseExpPerDig}");
        Debug.Log($"最大等级: {config.maxLevel}");
        Debug.Log($"等级配置数量: {config.levelDataList.Count}");
        
        // 检查等级配置
        for (int i = 0; i < config.levelDataList.Count; i++)
        {
            var levelData = config.levelDataList[i];
            Debug.Log($"等级 {levelData.level}: 需要经验 {levelData.requiredExp}, " +
                     $"等级加成+{levelData.levelBonus * 100:F1}%");
        }
    }

    /// <summary>
    /// 验证玩家数据
    /// </summary>
    private void ValidatePlayerData()
    {
        Debug.Log("--- 验证玩家数据 ---");
        
        if (DigManager.Instance?.Player == null)
        {
            Debug.LogError("❌ 玩家数据为 null");
            return;
        }
        
        var player = DigManager.Instance.Player;
        Debug.Log($"玩家ID: {player.PlayerID}");
        Debug.Log($"地块经验数据数量: {player.LandExperiences.Count}");
        
        // 显示所有地块的经验数据
        foreach (var kvp in player.LandExperiences)
        {
            var landID = kvp.Key;
            var expData = kvp.Value;
            Debug.Log($"地块 {landID}: 等级 {expData.currentLevel}, 经验 {expData.currentExp}, 挖掘次数 {expData.totalDigCount}");
        }
    }

    /// <summary>
    /// 验证当前地块
    /// </summary>
    private void ValidateCurrentLand()
    {
        Debug.Log("--- 验证当前地块 ---");
        
        if (DigManager.Instance?.CurrentLand == null)
        {
            Debug.LogWarning("⚠️ 当前没有选中的地块");
            return;
        }
        
        var currentLand = DigManager.Instance.CurrentLand;
        Debug.Log($"当前地块ID: {currentLand.LandID}");
        Debug.Log($"当前地块名称: {currentLand.Name}");
        
        // 获取当前地块的经验数据
        var expData = LandLevelManager.Instance.GetLandExperience(currentLand.LandID);
        if (expData != null)
        {
            Debug.Log($"当前地块等级: {expData.currentLevel}");
            Debug.Log($"当前地块经验: {expData.currentExp}");
            Debug.Log($"挖掘次数: {expData.totalDigCount}");
            
            // 获取等级加成
            var bonus = LandLevelManager.Instance.GetLandLevelBonus(currentLand.LandID);
            Debug.Log($"等级加成: +{bonus.levelBonus * 100:F1}%");
        }
        else
        {
            Debug.LogWarning($"⚠️ 地块 {currentLand.LandID} 没有经验数据");
        }
    }

    /// <summary>
    /// 手动测试添加经验（在Inspector中调用）
    /// </summary>
    [ContextMenu("测试添加经验")]
    public void TestAddExperience()
    {
        if (string.IsNullOrEmpty(testLandID))
        {
            Debug.LogError("请设置测试地块ID");
            return;
        }
        
        Debug.Log($"--- 测试为地块 {testLandID} 添加 {expToAdd} 经验 ---");
        
        // 获取添加前的状态
        var beforeData = LandLevelManager.Instance.GetLandExperience(testLandID);
        int beforeLevel = beforeData?.currentLevel ?? 1;
        int beforeExp = beforeData?.currentExp ?? 0;
        
        Debug.Log($"添加前: 等级 {beforeLevel}, 经验 {beforeExp}");
        
        // 添加经验
        bool leveledUp = LandLevelManager.Instance.AddLandExperience(testLandID, expToAdd);
        
        // 获取添加后的状态
        var afterData = LandLevelManager.Instance.GetLandExperience(testLandID);
        int afterLevel = afterData?.currentLevel ?? 1;
        int afterExp = afterData?.currentExp ?? 0;
        
        Debug.Log($"添加后: 等级 {afterLevel}, 经验 {afterExp}");
        Debug.Log($"是否升级: {(leveledUp ? "是" : "否")}");
        
        // 如果有UI，刷新显示
        RefreshAllLandExpUI();
    }

    /// <summary>
    /// 刷新所有地块经验UI
    /// </summary>
    public void RefreshAllLandExpUI()
    {
        // 刷新BuyLandUI
        var buyLandUI = FindObjectOfType<BuyLandUI>();
        if (buyLandUI != null && buyLandUI.landExpUI != null)
        {
            buyLandUI.landExpUI.RefreshDisplay();
            Debug.Log("已刷新BuyLandUI的经验显示");
        }
        
        // 刷新DigStatusManager
        var digStatusManager = FindObjectOfType<DigStatusManager>();
        if (digStatusManager != null && digStatusManager.landExpUI != null)
        {
            digStatusManager.landExpUI.RefreshDisplay();
            Debug.Log("已刷新DigStatusManager的经验显示");
        }
    }

    /// <summary>
    /// 重置指定地块的经验（测试用）
    /// </summary>
    [ContextMenu("重置测试地块经验")]
    public void ResetTestLandExperience()
    {
        if (string.IsNullOrEmpty(testLandID))
        {
            Debug.LogError("请设置测试地块ID");
            return;
        }
        
        if (DigManager.Instance?.Player == null)
        {
            Debug.LogError("玩家数据不存在");
            return;
        }
        
        // 重置经验数据
        if (DigManager.Instance.Player.LandExperiences.ContainsKey(testLandID))
        {
            var expData = DigManager.Instance.Player.LandExperiences[testLandID];
            expData.currentLevel = 1;
            expData.currentExp = 0;
            expData.totalDigCount = 0;
            
            Debug.Log($"已重置地块 {testLandID} 的经验数据");
            RefreshAllLandExpUI();
        }
        else
        {
            Debug.LogWarning($"地块 {testLandID} 没有经验数据");
        }
    }

    /// <summary>
    /// 显示所有地块的经验统计
    /// </summary>
    [ContextMenu("显示所有地块经验")]
    public void ShowAllLandExperience()
    {
        if (DigManager.Instance?.Player == null)
        {
            Debug.LogError("玩家数据不存在");
            return;
        }
        
        Debug.Log("========== 所有地块经验统计 ==========");
        
        var landExps = DigManager.Instance.Player.LandExperiences;
        if (landExps.Count == 0)
        {
            Debug.Log("没有地块经验数据");
            return;
        }
        
        foreach (var kvp in landExps)
        {
            var landID = kvp.Key;
            var expData = kvp.Value;
            var levelData = LandLevelManager.Instance.GetLandLevelData(landID);
            
            Debug.Log($"地块 {landID}:");
            Debug.Log($"  等级: {expData.currentLevel} ({levelData.displayName})");
            Debug.Log($"  经验: {expData.currentExp}");
            Debug.Log($"  挖掘次数: {expData.totalDigCount}");
            Debug.Log($"  最后挖掘: {expData.GetLastDigDateTime():yyyy-MM-dd HH:mm:ss}");
        }
    }

    private void OnGUI()
    {
        if (!showDebugUI) return;
        
        GUILayout.BeginArea(new Rect(10, 10, 300, 200));
        GUILayout.Label("地块经验调试器", GUI.skin.box);
        
        if (GUILayout.Button("执行完整验证"))
        {
            PerformInitialValidation();
        }
        
        if (GUILayout.Button("测试添加经验"))
        {
            TestAddExperience();
        }
        
        if (GUILayout.Button("刷新所有UI"))
        {
            RefreshAllLandExpUI();
        }
        
        if (GUILayout.Button("显示所有地块经验"))
        {
            ShowAllLandExperience();
        }
        
        GUILayout.EndArea();
    }
}
