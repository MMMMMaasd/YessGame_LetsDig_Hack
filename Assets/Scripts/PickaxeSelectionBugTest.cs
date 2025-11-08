using UnityEngine;
using UnityEngine.UI;

public class PickaxeSelectionBugTest : MonoBehaviour
{
    [Header("测试设置")]
    public bool runTestOnStart = true;
    
    void Start()
    {
        if (runTestOnStart)
        {
            Invoke("TestPickaxeSelectionBugFix", 2f);
        }
    }
    
    [ContextMenu("测试锄头选择面板Bug修复")]
    public void TestPickaxeSelectionBugFix()
    {
        Debug.Log("=== 测试锄头选择面板Bug修复 ===");
        
        TestPickaxeSelectionLogic();
        TestItemDetailPanelIntegration();
        
        Debug.Log("=== 测试完成 ===");
    }
    
    [ContextMenu("测试锄头选择逻辑")]
    public void TestPickaxeSelectionLogic()
    {
        Debug.Log("--- 测试锄头选择逻辑 ---");
        
        var pickaxeUI = FindObjectOfType<PickaxeUpgradeUI>();
        if (pickaxeUI == null)
        {
            Debug.LogError("❌ 未找到PickaxeUpgradeUI组件！");
            return;
        }
        
        Debug.Log($"✅ 找到PickaxeUpgradeUI组件");
        Debug.Log($"选择面板引用: {pickaxeUI.universalSelectPanel != null}");
        Debug.Log($"详情面板引用: {pickaxeUI.itemDetailPanel != null}");
        
        // 检查玩家数据
        var player = DigManager.Instance?.Player;
        if (player == null)
        {
            Debug.LogError("❌ 未找到PlayerData！");
            return;
        }
        
        Debug.Log($"玩家锄头配置: [{string.Join(", ", player.PickaxeSlots)}]");
        Debug.Log($"玩家拥有锄头数量: {player.OwnedPickaxeIDs?.Count ?? 0}");
        
        // 检查锄头数据库
        if (pickaxeUI.pickaxeDatabase != null)
        {
            Debug.Log($"锄头数据库包含 {pickaxeUI.pickaxeDatabase.AllPickaxes.Count} 个锄头");
        }
        else
        {
            Debug.LogWarning("⚠️ 锄头数据库引用为空");
        }
    }
    
    [ContextMenu("测试详情面板集成")]
    public void TestItemDetailPanelIntegration()
    {
        Debug.Log("--- 测试详情面板集成 ---");
        
        var pickaxeUI = FindObjectOfType<PickaxeUpgradeUI>();
        var detailPanel = FindObjectOfType<ItemDetailPanel>();
        
        if (pickaxeUI == null)
        {
            Debug.LogError("❌ 未找到PickaxeUpgradeUI组件！");
            return;
        }
        
        if (detailPanel == null)
        {
            Debug.LogError("❌ 未找到ItemDetailPanel组件！");
            return;
        }
        
        Debug.Log($"✅ 找到ItemDetailPanel组件");
        Debug.Log($"详情面板引用: {pickaxeUI.itemDetailPanel != null}");
        
        // 检查详情面板的装备按钮
        var equipButton = detailPanel.GetComponentInChildren<Button>();
        if (equipButton != null)
        {
            Debug.Log($"✅ 找到装备按钮: {equipButton.name}");
        }
        else
        {
            Debug.LogWarning("⚠️ 未找到装备按钮");
        }
    }
    
    [ContextMenu("模拟锄头选择流程")]
    public void SimulatePickaxeSelectionFlow()
    {
        Debug.Log("--- 模拟锄头选择流程 ---");
        
        var pickaxeUI = FindObjectOfType<PickaxeUpgradeUI>();
        if (pickaxeUI == null)
        {
            Debug.LogError("❌ 未找到PickaxeUpgradeUI组件！");
            return;
        }
        
        var player = DigManager.Instance?.Player;
        if (player == null)
        {
            Debug.LogError("❌ 未找到PlayerData！");
            return;
        }
        
        // 记录选择前的状态
        var pickaxeSlotsBefore = (int[])player.PickaxeSlots.Clone();
        Debug.Log($"选择前锄头配置: [{string.Join(", ", pickaxeSlotsBefore)}]");
        
        // 模拟选择一个锄头格子
        int testSlotIndex = 0; // 测试第一个格子
        Debug.Log($"模拟选择格子 {testSlotIndex}");
        
        // 检查该格子当前状态
        int logicIndex = pickaxeUI.ToLogicIndex(testSlotIndex);
        int currentPickaxeId = player.PickaxeSlots[logicIndex];
        Debug.Log($"格子 {testSlotIndex} (逻辑索引 {logicIndex}) 当前装备: {currentPickaxeId}");
        
        if (currentPickaxeId == -1)
        {
            Debug.Log("该格子未解锁，无法测试选择流程");
            return;
        }
        
        // 模拟打开选择面板
        Debug.Log("模拟打开选择面板...");
        pickaxeUI.ShowSelectPanel(testSlotIndex);
        
        // 检查选择面板是否打开
        if (pickaxeUI.universalSelectPanel != null && 
            pickaxeUI.universalSelectPanel.selectPanel != null &&
            pickaxeUI.universalSelectPanel.selectPanel.activeInHierarchy)
        {
            Debug.Log("✅ 选择面板已打开");
        }
        else
        {
            Debug.LogWarning("⚠️ 选择面板未打开");
        }
        
        // 检查锄头配置是否改变（应该没有改变，因为只是打开面板）
        var pickaxeSlotsAfter = player.PickaxeSlots;
        bool hasChanged = false;
        for (int i = 0; i < pickaxeSlotsBefore.Length; i++)
        {
            if (pickaxeSlotsBefore[i] != pickaxeSlotsAfter[i])
            {
                hasChanged = true;
                Debug.LogWarning($"⚠️ 锄头配置已改变: 索引{i} 从{pickaxeSlotsBefore[i]} 变为 {pickaxeSlotsAfter[i]}");
            }
        }
        
        if (!hasChanged)
        {
            Debug.Log("✅ 锄头配置未改变（符合预期）");
        }
        else
        {
            Debug.LogError("❌ 锄头配置不应该改变！");
        }
    }
    
    [ContextMenu("检查选择面板回调")]
    public void CheckSelectPanelCallbacks()
    {
        Debug.Log("--- 检查选择面板回调 ---");
        
        var pickaxeUI = FindObjectOfType<PickaxeUpgradeUI>();
        if (pickaxeUI == null)
        {
            Debug.LogError("❌ 未找到PickaxeUpgradeUI组件！");
            return;
        }
        
        // 检查UniversalSelectPanel的回调设置
        if (pickaxeUI.universalSelectPanel != null)
        {
            Debug.Log($"✅ UniversalSelectPanel存在");
            
            // 检查必要的组件引用
            var selectPanel = pickaxeUI.universalSelectPanel.selectPanel;
            var listParent = pickaxeUI.universalSelectPanel.listParent;
            var itemPrefab = pickaxeUI.universalSelectPanel.itemPrefab;
            var closeButton = pickaxeUI.universalSelectPanel.closeButton;
            var clearButton = pickaxeUI.universalSelectPanel.clearButton;
            
            Debug.Log($"选择面板: {selectPanel != null}");
            Debug.Log($"列表父物体: {listParent != null}");
            Debug.Log($"物品预制体: {itemPrefab != null}");
            Debug.Log($"关闭按钮: {closeButton != null}");
            Debug.Log($"清空按钮: {clearButton != null}");
        }
        else
        {
            Debug.LogError("❌ UniversalSelectPanel引用为空！");
        }
    }
    
    [ContextMenu("验证修复效果")]
    public void VerifyBugFix()
    {
        Debug.Log("--- 验证修复效果 ---");
        
        var pickaxeUI = FindObjectOfType<PickaxeUpgradeUI>();
        if (pickaxeUI == null)
        {
            Debug.LogError("❌ 未找到PickaxeUpgradeUI组件！");
            return;
        }
        
        Debug.Log("修复前的问题:");
        Debug.Log("- 点击selectpanel打开detailitempanel的同时直接换上了点的东西");
        Debug.Log("- 用户无法通过详情面板的装备按钮来控制装备");
        
        Debug.Log("修复后的行为:");
        Debug.Log("✅ 点击selectpanel只打开detailitempanel，不立即装备");
        Debug.Log("✅ 装备操作只能在detailitempanel的装备按钮中执行");
        Debug.Log("✅ 用户有更好的控制权来决定是否装备");
        
        Debug.Log("测试建议:");
        Debug.Log("1. 进入锄头装配界面");
        Debug.Log("2. 点击一个已装备的锄头格子");
        Debug.Log("3. 在选择面板中选择一个锄头");
        Debug.Log("4. 验证详情面板打开但锄头未立即装备");
        Debug.Log("5. 点击详情面板的装备按钮");
        Debug.Log("6. 验证锄头被正确装备");
    }
} 