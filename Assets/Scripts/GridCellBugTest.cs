using UnityEngine;

public class GridCellBugTest : MonoBehaviour
{
    [Header("测试设置")]
    public bool runTestOnStart = true;
    
    void Start()
    {
        if (runTestOnStart)
        {
            Invoke("TestGridCellBugFix", 2f);
        }
    }
    
    [ContextMenu("测试GridCell Bug修复")]
    public void TestGridCellBugFix()
    {
        Debug.Log("=== 测试GridCell Bug修复 ===");
        
        TestGridCellStates();
        TestDiggableCells();
        
        Debug.Log("=== 测试完成 ===");
    }
    
    [ContextMenu("测试格子状态")]
    public void TestGridCellStates()
    {
        Debug.Log("--- 测试格子状态 ---");
        
        var gridCells = FindObjectsOfType<GridCell>();
        Debug.Log($"找到 {gridCells.Length} 个格子");
        
        int dugCount = 0;
        int notDugCount = 0;
        
        foreach (var cell in gridCells)
        {
            if (cell.IsDug)
            {
                dugCount++;
                Debug.Log($"格子({cell.X}, {cell.Y}): 已挖掘完成");
            }
            else
            {
                notDugCount++;
                Debug.Log($"格子({cell.X}, {cell.Y}): 未挖掘 (进度: {cell.CurrentDig}/{cell.DigRequired})");
            }
        }
        
        Debug.Log($"已挖掘格子: {dugCount}个");
        Debug.Log($"未挖掘格子: {notDugCount}个");
    }
    
    [ContextMenu("测试可挖掘格子")]
    public void TestDiggableCells()
    {
        Debug.Log("--- 测试可挖掘格子 ---");
        
        var gridCells = FindObjectsOfType<GridCell>();
        var player = DigManager.Instance?.Player;
        
        if (player == null)
        {
            Debug.LogError("❌ 未找到PlayerData！");
            return;
        }
        
        Debug.Log($"玩家体力: {DigStatusManager.Instance?.CurrentStamina ?? 0}");
        Debug.Log($"锄头配置: [{string.Join(", ", player.PickaxeSlots)}]");
        
        // 检查每个格子的可挖掘性
        foreach (var cell in gridCells)
        {
            if (cell.IsDug)
            {
                Debug.Log($"格子({cell.X}, {cell.Y}): 已挖掘完成，不应消耗体力");
            }
            else
            {
                Debug.Log($"格子({cell.X}, {cell.Y}): 可挖掘 (进度: {cell.CurrentDig}/{cell.DigRequired})");
            }
        }
    }
    
    [ContextMenu("模拟点击已挖掘格子")]
    public void SimulateClickDugCell()
    {
        Debug.Log("--- 模拟点击已挖掘格子 ---");
        
        var gridCells = FindObjectsOfType<GridCell>();
        var dugCells = new System.Collections.Generic.List<GridCell>();
        
        // 找到已挖掘的格子
        foreach (var cell in gridCells)
        {
            if (cell.IsDug)
            {
                dugCells.Add(cell);
            }
        }
        
        if (dugCells.Count == 0)
        {
            Debug.LogWarning("⚠️ 没有找到已挖掘的格子");
            return;
        }
        
        // 记录点击前的体力
        int staminaBefore = DigStatusManager.Instance?.CurrentStamina ?? 0;
        Debug.Log($"点击前体力: {staminaBefore}");
        
        // 模拟点击已挖掘的格子
        var targetCell = dugCells[0];
        Debug.Log($"模拟点击已挖掘格子: ({targetCell.X}, {targetCell.Y})");
        
        // 调用OnClick方法
        targetCell.OnClick();
        
        // 检查体力是否被消耗
        int staminaAfter = DigStatusManager.Instance?.CurrentStamina ?? 0;
        Debug.Log($"点击后体力: {staminaAfter}");
        
        if (staminaBefore == staminaAfter)
        {
            Debug.Log("✅ 修复成功：点击已挖掘格子没有消耗体力");
        }
        else
        {
            Debug.LogError("❌ 修复失败：点击已挖掘格子仍然消耗了体力");
        }
    }
    
    [ContextMenu("模拟点击未挖掘格子")]
    public void SimulateClickUndugCell()
    {
        Debug.Log("--- 模拟点击未挖掘格子 ---");
        
        var gridCells = FindObjectsOfType<GridCell>();
        var undugCells = new System.Collections.Generic.List<GridCell>();
        
        // 找到未挖掘的格子
        foreach (var cell in gridCells)
        {
            if (!cell.IsDug)
            {
                undugCells.Add(cell);
            }
        }
        
        if (undugCells.Count == 0)
        {
            Debug.LogWarning("⚠️ 没有找到未挖掘的格子");
            return;
        }
        
        // 记录点击前的体力
        int staminaBefore = DigStatusManager.Instance?.CurrentStamina ?? 0;
        Debug.Log($"点击前体力: {staminaBefore}");
        
        // 模拟点击未挖掘的格子
        var targetCell = undugCells[0];
        Debug.Log($"模拟点击未挖掘格子: ({targetCell.X}, {targetCell.Y})");
        
        // 调用OnClick方法
        targetCell.OnClick();
        
        // 检查体力是否被消耗
        int staminaAfter = DigStatusManager.Instance?.CurrentStamina ?? 0;
        Debug.Log($"点击后体力: {staminaAfter}");
        
        if (staminaBefore > staminaAfter)
        {
            Debug.Log("✅ 正常：点击未挖掘格子消耗了体力");
        }
        else
        {
            Debug.LogWarning("⚠️ 异常：点击未挖掘格子没有消耗体力");
        }
    }
    
    [ContextMenu("检查九宫格挖掘逻辑")]
    public void CheckNineGridDigLogic()
    {
        Debug.Log("--- 检查九宫格挖掘逻辑 ---");
        
        var gridCells = FindObjectsOfType<GridCell>();
        if (gridCells.Length == 0)
        {
            Debug.LogWarning("⚠️ 没有找到格子");
            return;
        }
        
        // 选择一个中心格子进行测试
        var centerCell = gridCells[0];
        Debug.Log($"中心格子: ({centerCell.X}, {centerCell.Y})");
        
        // 计算九宫格范围
        Vector2Int[] offsets = new Vector2Int[] {
            new Vector2Int(-1, 1), new Vector2Int(0, 1), new Vector2Int(1, 1),
            new Vector2Int(-1, 0), new Vector2Int(0, 0), new Vector2Int(1, 0),
            new Vector2Int(-1, -1), new Vector2Int(0, -1), new Vector2Int(1, -1)
        };
        
        Debug.Log("九宫格范围:");
        for (int i = 0; i < 9; i++)
        {
            int px = centerCell.X + offsets[i].x;
            int py = centerCell.Y + offsets[i].y;
            
            // 查找对应的格子
            GridCell cell = null;
            foreach (var c in gridCells)
            {
                if (c.LandRef == centerCell.LandRef && c.X == px && c.Y == py)
                {
                    cell = c;
                    break;
                }
            }
            
            if (cell != null)
            {
                string status = cell.IsDug ? "已挖掘" : $"未挖掘({cell.CurrentDig}/{cell.DigRequired})";
                Debug.Log($"  位置({px}, {py}): {status}");
            }
            else
            {
                Debug.Log($"  位置({px}, {py}): 超出边界");
            }
        }
    }
} 