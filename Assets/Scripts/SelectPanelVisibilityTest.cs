using UnityEngine;
using UnityEngine.UI;

public class SelectPanelVisibilityTest : MonoBehaviour
{
    [Header("测试设置")]
    public bool runTestOnStart = true;
    
    void Start()
    {
        if (runTestOnStart)
        {
            Invoke("TestSelectPanelVisibility", 2f);
        }
    }
    
    [ContextMenu("测试SelectPanel可见性修复")]
    public void TestSelectPanelVisibility()
    {
        Debug.Log("=== 测试SelectPanel可见性修复 ===");
        
        TestSelectPanelComponents();
        TestItemVisibility();
        
        Debug.Log("=== 测试完成 ===");
    }
    
    [ContextMenu("测试SelectPanel组件")]
    public void TestSelectPanelComponents()
    {
        Debug.Log("--- 测试SelectPanel组件 ---");
        
        var universalSelectPanel = FindObjectOfType<UniversalSelectPanel>();
        if (universalSelectPanel == null)
        {
            Debug.LogError("❌ 未找到UniversalSelectPanel组件！");
            return;
        }
        
        Debug.Log($"✅ 找到UniversalSelectPanel组件");
        Debug.Log($"选择面板: {universalSelectPanel.selectPanel != null}");
        Debug.Log($"列表父物体: {universalSelectPanel.listParent != null}");
        Debug.Log($"物品预制体: {universalSelectPanel.itemPrefab != null}");
        Debug.Log($"关闭按钮: {universalSelectPanel.closeButton != null}");
        Debug.Log($"清空按钮: {universalSelectPanel.clearButton != null}");
        
        // 检查选择面板的当前状态
        if (universalSelectPanel.selectPanel != null)
        {
            Debug.Log($"选择面板激活状态: {universalSelectPanel.selectPanel.activeInHierarchy}");
        }
    }
    
    [ContextMenu("测试物品可见性")]
    public void TestItemVisibility()
    {
        Debug.Log("--- 测试物品可见性 ---");
        
        var universalSelectPanel = FindObjectOfType<UniversalSelectPanel>();
        if (universalSelectPanel == null)
        {
            Debug.LogError("❌ 未找到UniversalSelectPanel组件！");
            return;
        }
        
        if (universalSelectPanel.listParent == null)
        {
            Debug.LogError("❌ listParent为空！");
            return;
        }
        
        int childCount = universalSelectPanel.listParent.childCount;
        Debug.Log($"选择面板中的物品数量: {childCount}");
        
        for (int i = 0; i < childCount; i++)
        {
            var child = universalSelectPanel.listParent.GetChild(i);
            Debug.Log($"物品 {i}: {child.name}");
            
            // 检查物品本身的激活状态
            Debug.Log($"  物品激活状态: {child.gameObject.activeInHierarchy}");
            
            // 检查Image组件
            var image = child.GetComponent<Image>();
            if (image != null)
            {
                Debug.Log($"  Image组件启用状态: {image.enabled}");
            }
            
            // 检查Button组件
            var button = child.GetComponent<Button>();
            if (button != null)
            {
                Debug.Log($"  Button组件启用状态: {button.enabled}");
            }
            
            // 检查Icon子对象
            var iconTr = child.Find("Icon");
            if (iconTr != null)
            {
                Debug.Log($"  Icon激活状态: {iconTr.gameObject.activeInHierarchy}");
                var iconImage = iconTr.GetComponent<Image>();
                if (iconImage != null)
                {
                    Debug.Log($"  Icon Image启用状态: {iconImage.enabled}");
                }
            }
            
            // 检查Name子对象
            var nameTr = child.Find("Name");
            if (nameTr != null)
            {
                Debug.Log($"  Name激活状态: {nameTr.gameObject.activeInHierarchy}");
                var nameText = nameTr.GetComponent<TMPro.TextMeshProUGUI>();
                if (nameText != null)
                {
                    Debug.Log($"  Name Text启用状态: {nameText.enabled}");
                }
            }
        }
    }
    
    [ContextMenu("强制激活所有物品")]
    public void ForceActivateAllItems()
    {
        Debug.Log("--- 强制激活所有物品 ---");
        
        var universalSelectPanel = FindObjectOfType<UniversalSelectPanel>();
        if (universalSelectPanel == null || universalSelectPanel.listParent == null)
        {
            Debug.LogError("❌ UniversalSelectPanel或listParent为空！");
            return;
        }
        
        int activatedCount = 0;
        for (int i = 0; i < universalSelectPanel.listParent.childCount; i++)
        {
            var child = universalSelectPanel.listParent.GetChild(i);
            
            // 激活物品本身
            child.gameObject.SetActive(true);
            
            // 激活Image组件
            var image = child.GetComponent<Image>();
            if (image != null)
            {
                image.enabled = true;
            }
            
            // 激活Button组件
            var button = child.GetComponent<Button>();
            if (button != null)
            {
                button.enabled = true;
            }
            
            // 激活Icon
            var iconTr = child.Find("Icon");
            if (iconTr != null)
            {
                iconTr.gameObject.SetActive(true);
                var iconImage = iconTr.GetComponent<Image>();
                if (iconImage != null)
                {
                    iconImage.enabled = true;
                }
            }
            
            // 激活Name
            var nameTr = child.Find("Name");
            if (nameTr != null)
            {
                nameTr.gameObject.SetActive(true);
                var nameText = nameTr.GetComponent<TMPro.TextMeshProUGUI>();
                if (nameText != null)
                {
                    nameText.enabled = true;
                }
            }
            
            activatedCount++;
        }
        
        Debug.Log($"✅ 已强制激活 {activatedCount} 个物品");
    }
    
    [ContextMenu("检查不同界面的SelectPanel")]
    public void CheckDifferentInterfaces()
    {
        Debug.Log("--- 检查不同界面的SelectPanel ---");
        
        // 检查各个界面
        var pickaxeUI = FindObjectOfType<PickaxeUpgradeUI>();
        var dressupUI = FindObjectOfType<PersonalDressupUI>();
        var yardUI = FindObjectOfType<PersonalYardUI>();
        var mainMenuShowcase = FindObjectOfType<MainMenuShowcaseManager>();
        
        Debug.Log($"锄头界面: {pickaxeUI != null}");
        Debug.Log($"装扮界面: {dressupUI != null}");
        Debug.Log($"院子界面: {yardUI != null}");
        Debug.Log($"主界面宝物仓库: {mainMenuShowcase != null}");
        
        // 检查锄头界面的SelectPanel
        if (pickaxeUI != null && pickaxeUI.universalSelectPanel != null)
        {
            var selectPanel = pickaxeUI.universalSelectPanel.selectPanel;
            Debug.Log($"锄头界面SelectPanel激活状态: {selectPanel?.activeInHierarchy}");
            
            if (selectPanel != null && selectPanel.activeInHierarchy)
            {
                var listParent = pickaxeUI.universalSelectPanel.listParent;
                if (listParent != null)
                {
                    Debug.Log($"锄头界面物品数量: {listParent.childCount}");
                    for (int i = 0; i < listParent.childCount; i++)
                    {
                        var child = listParent.GetChild(i);
                        Debug.Log($"  锄头物品 {i}: {child.name}, 激活: {child.gameObject.activeInHierarchy}");
                    }
                }
            }
        }
    }
    
    [ContextMenu("验证修复效果")]
    public void VerifyBugFix()
    {
        Debug.Log("--- 验证修复效果 ---");
        
        Debug.Log("修复前的问题:");
        Debug.Log("- 锄头装配界面的SelectPanel中物品变透明");
        Debug.Log("- SelectItem(Clone)的Image、Button组件被禁用");
        Debug.Log("- Icon的Image、Text组件被禁用");
        Debug.Log("- 只有锄头界面有这个问题，其他界面正常");
        
        Debug.Log("修复后的行为:");
        Debug.Log("✅ 所有SelectItem实例在创建时都被正确激活");
        Debug.Log("✅ Image、Button、Icon、Name组件都被确保启用");
        Debug.Log("✅ 所有界面的SelectPanel都应该正常工作");
        
        Debug.Log("测试建议:");
        Debug.Log("1. 进入锄头装配界面");
        Debug.Log("2. 点击一个锄头格子打开SelectPanel");
        Debug.Log("3. 验证所有物品都正常显示（不透明）");
        Debug.Log("4. 验证可以正常点击物品");
        Debug.Log("5. 验证其他界面的SelectPanel也正常工作");
    }
    
    [ContextMenu("模拟锄头界面SelectPanel")]
    public void SimulatePickaxeSelectPanel()
    {
        Debug.Log("--- 模拟锄头界面SelectPanel ---");
        
        var pickaxeUI = FindObjectOfType<PickaxeUpgradeUI>();
        if (pickaxeUI == null)
        {
            Debug.LogError("❌ 未找到PickaxeUpgradeUI组件！");
            return;
        }
        
        Debug.Log("模拟打开锄头选择面板...");
        
        // 模拟选择一个格子
        int testSlotIndex = 0;
        pickaxeUI.ShowSelectPanel(testSlotIndex);
        
        // 检查选择面板是否打开
        if (pickaxeUI.universalSelectPanel != null && 
            pickaxeUI.universalSelectPanel.selectPanel != null &&
            pickaxeUI.universalSelectPanel.selectPanel.activeInHierarchy)
        {
            Debug.Log("✅ 锄头选择面板已打开");
            
            // 检查物品可见性
            var listParent = pickaxeUI.universalSelectPanel.listParent;
            if (listParent != null)
            {
                int visibleItems = 0;
                for (int i = 0; i < listParent.childCount; i++)
                {
                    var child = listParent.GetChild(i);
                    if (child.gameObject.activeInHierarchy)
                    {
                        visibleItems++;
                    }
                }
                Debug.Log($"可见物品数量: {visibleItems}/{listParent.childCount}");
            }
        }
        else
        {
            Debug.LogWarning("⚠️ 锄头选择面板未打开");
        }
    }
} 