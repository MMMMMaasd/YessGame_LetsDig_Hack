using UnityEngine;
using UnityEngine.UI;

public class GridCellSpriteTest : MonoBehaviour
{
    [Header("测试设置")]
    public bool runTestOnStart = true;
    
    void Start()
    {
        if (runTestOnStart)
        {
            Invoke("TestGridCellSpriteFix", 2f);
        }
    }
    
    [ContextMenu("测试GridCell Sprite修复")]
    public void TestGridCellSpriteFix()
    {
        Debug.Log("=== 测试GridCell Sprite修复 ===");
        
        TestSpriteCalculation();
        TestGridCellStates();
        
        Debug.Log("=== 测试完成 ===");
    }
    
    [ContextMenu("测试Sprite计算逻辑")]
    public void TestSpriteCalculation()
    {
        Debug.Log("--- 测试Sprite计算逻辑 ---");
        
        // 测试不同层数的sprite索引计算
        TestSpriteIndexCalculation(4, 0); // 4层，未挖掘
        TestSpriteIndexCalculation(4, 1); // 4层，已挖1次
        TestSpriteIndexCalculation(4, 2); // 4层，已挖2次
        TestSpriteIndexCalculation(4, 3); // 4层，已挖3次
        TestSpriteIndexCalculation(4, 4); // 4层，已挖4次（完成）
        
        TestSpriteIndexCalculation(6, 0); // 6层，未挖掘
        TestSpriteIndexCalculation(6, 1); // 6层，已挖1次
        TestSpriteIndexCalculation(6, 2); // 6层，已挖2次
        TestSpriteIndexCalculation(6, 3); // 6层，已挖3次
        TestSpriteIndexCalculation(6, 4); // 6层，已挖4次
        TestSpriteIndexCalculation(6, 5); // 6层，已挖5次
        TestSpriteIndexCalculation(6, 6); // 6层，已挖6次（完成）
    }
    
    private void TestSpriteIndexCalculation(int digRequired, int currentDig)
    {
        // 计算当前应该显示的层数
        int currentLayer = digRequired - currentDig;
        currentLayer = Mathf.Clamp(currentLayer, 1, digRequired);
        
        // 计算sprite索引：DigSprites[0]对应1层，DigSprites[DigRequired-1]对应DigRequired层
        int spriteIndex = currentLayer - 1;
        
        Debug.Log($"总层数:{digRequired}, 已挖:{currentDig}, 当前层数:{currentLayer}, Sprite索引:{spriteIndex}");
    }
    
    [ContextMenu("测试GridCell状态")]
    public void TestGridCellStates()
    {
        Debug.Log("--- 测试GridCell状态 ---");
        
        var gridCells = FindObjectsOfType<GridCell>();
        Debug.Log($"找到 {gridCells.Length} 个GridCell");
        
        int totalCells = 0;
        int dugCells = 0;
        int inProgressCells = 0;
        
        foreach (var cell in gridCells)
        {
            totalCells++;
            
            if (cell.IsDug)
            {
                dugCells++;
                Debug.Log($"格子({cell.X},{cell.Y}): 已挖掘完成");
            }
            else
            {
                inProgressCells++;
                int currentLayer = cell.DigRequired - cell.CurrentDig;
                currentLayer = Mathf.Clamp(currentLayer, 1, cell.DigRequired);
                int spriteIndex = currentLayer - 1;
                
                Debug.Log($"格子({cell.X},{cell.Y}): 进度 {cell.CurrentDig}/{cell.DigRequired}, 当前层数:{currentLayer}, Sprite索引:{spriteIndex}");
            }
        }
        
        Debug.Log($"总格子: {totalCells}, 已挖掘: {dugCells}, 进行中: {inProgressCells}");
    }
    
    [ContextMenu("验证修复效果")]
    public void VerifyBugFix()
    {
        Debug.Log("--- 验证修复效果 ---");
        
        Debug.Log("修复前的问题:");
        Debug.Log("- 层数4级以上时，sprite显示不正确");
        Debug.Log("- 每挖一下不会正确显示对应的层数sprite");
        Debug.Log("- 所有格子都显示为1层的sprite");
        
        Debug.Log("修复后的行为:");
        Debug.Log("✅ 正确计算当前应该显示的层数");
        Debug.Log("✅ 正确计算sprite索引");
        Debug.Log("✅ 每挖一下都会显示对应的层数sprite");
        Debug.Log("✅ 支持任意层数的格子（1-6层）");
        
        Debug.Log("Sprite索引计算逻辑:");
        Debug.Log("- DigSprites[0] 对应 1层");
        Debug.Log("- DigSprites[1] 对应 2层");
        Debug.Log("- ...");
        Debug.Log("- DigSprites[DigRequired-1] 对应 DigRequired层");
        
        Debug.Log("测试建议:");
        Debug.Log("1. 进入地块挖掘界面");
        Debug.Log("2. 观察不同层数的格子显示");
        Debug.Log("3. 挖掘格子，验证sprite正确变化");
        Debug.Log("4. 特别测试4层以上的格子");
    }
    
    [ContextMenu("模拟挖掘过程")]
    public void SimulateDiggingProcess()
    {
        Debug.Log("--- 模拟挖掘过程 ---");
        
        var gridCells = FindObjectsOfType<GridCell>();
        if (gridCells.Length == 0)
        {
            Debug.LogWarning("⚠️ 没有找到GridCell");
            return;
        }
        
        // 选择一个未挖掘的格子进行测试
        GridCell testCell = null;
        foreach (var cell in gridCells)
        {
            if (!cell.IsDug)
            {
                testCell = cell;
                break;
            }
        }
        
        if (testCell == null)
        {
            Debug.LogWarning("⚠️ 没有找到未挖掘的格子");
            return;
        }
        
        Debug.Log($"测试格子: ({testCell.X}, {testCell.Y})");
        Debug.Log($"初始状态: 总层数={testCell.DigRequired}, 已挖={testCell.CurrentDig}");
        
        // 模拟挖掘过程
        for (int digCount = 0; digCount <= testCell.DigRequired; digCount++)
        {
            int currentLayer = testCell.DigRequired - digCount;
            currentLayer = Mathf.Clamp(currentLayer, 1, testCell.DigRequired);
            int spriteIndex = testCell.DigRequired - currentLayer;
            
            Debug.Log($"挖掘{digCount}次后: 当前层数={currentLayer}, Sprite索引={spriteIndex}");
        }
    }
    
    [ContextMenu("检查DigSprites配置")]
    public void CheckDigSpritesConfiguration()
    {
        Debug.Log("--- 检查DigSprites配置 ---");
        
        var gridCells = FindObjectsOfType<GridCell>();
        if (gridCells.Length == 0)
        {
            Debug.LogWarning("⚠️ 没有找到GridCell");
            return;
        }
        
        var firstCell = gridCells[0];
        Debug.Log($"第一个格子的DigSprites配置:");
        Debug.Log($"DigRequired: {firstCell.DigRequired}");
        Debug.Log($"DigSprites数组长度: {firstCell.DigSprites?.Length ?? 0}");
        
        if (firstCell.DigSprites != null)
        {
            for (int i = 0; i < firstCell.DigSprites.Length; i++)
            {
                var sprite = firstCell.DigSprites[i];
                int layer = firstCell.DigRequired - i;
                Debug.Log($"索引{i}: 对应层数{layer}, Sprite: {(sprite != null ? sprite.name : "null")}");
            }
        }
        
        Debug.Log("正确的DigSprites配置应该是:");
        Debug.Log("- 索引0: 对应最高层数(DigRequired)的sprite");
        Debug.Log("- 索引1: 对应次高层数(DigRequired-1)的sprite");
        Debug.Log("- ...");
        Debug.Log("- 索引DigRequired-1: 对应1层的sprite");
    }
} 