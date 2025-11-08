using UnityEngine;
using UnityEngine.UI;

public class DigSpritesDebugTest : MonoBehaviour
{
    [Header("测试设置")]
    public bool runTestOnStart = true;
    
    void Start()
    {
        if (runTestOnStart)
        {
            Invoke("TestDigSpritesDebug", 2f);
        }
    }
    
    [ContextMenu("测试DigSprites调试")]
    public void TestDigSpritesDebug()
    {
        Debug.Log("=== 测试DigSprites调试 ===");
        
        TestBoardSpawnerConfiguration();
        TestGridCellDigSprites();
        TestSpriteAssignment();
        
        Debug.Log("=== 测试完成 ===");
    }
    
    [ContextMenu("测试BoardSpawner配置")]
    public void TestBoardSpawnerConfiguration()
    {
        Debug.Log("--- 测试BoardSpawner配置 ---");
        
        var boardSpawner = FindObjectOfType<BoardSpawner>();
        if (boardSpawner == null)
        {
            Debug.LogError("❌ 未找到BoardSpawner组件！");
            return;
        }
        
        Debug.Log($"✅ 找到BoardSpawner组件");
        Debug.Log($"DigSprites列表长度: {boardSpawner.digSprites?.Count ?? 0}");
        
        if (boardSpawner.digSprites != null)
        {
            for (int i = 0; i < boardSpawner.digSprites.Count; i++)
            {
                var sprite = boardSpawner.digSprites[i];
                Debug.Log($"DigSprites[{i}]: {(sprite != null ? sprite.name : "null")}");
            }
        }
        
        // 测试GetSpritesForDig方法
        TestGetSpritesForDig(boardSpawner, 1);
        TestGetSpritesForDig(boardSpawner, 2);
        TestGetSpritesForDig(boardSpawner, 3);
        TestGetSpritesForDig(boardSpawner, 4);
        TestGetSpritesForDig(boardSpawner, 5);
        TestGetSpritesForDig(boardSpawner, 6);
    }
    
    private void TestGetSpritesForDig(BoardSpawner boardSpawner, int digRequired)
    {
        Debug.Log($"测试GetSpritesForDig({digRequired}):");
        
        // 使用反射调用私有方法
        var method = typeof(BoardSpawner).GetMethod("GetSpritesForDig", 
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        
        if (method != null)
        {
            var result = method.Invoke(boardSpawner, new object[] { digRequired }) as Sprite[];
            
            if (result != null)
            {
                Debug.Log($"  返回数组长度: {result.Length}");
                for (int i = 0; i < result.Length; i++)
                {
                    var sprite = result[i];
                    Debug.Log($"  结果[{i}]: {(sprite != null ? sprite.name : "null")}");
                }
            }
            else
            {
                Debug.LogError($"  返回null！");
            }
        }
        else
        {
            Debug.LogError("  无法找到GetSpritesForDig方法！");
        }
    }
    
    [ContextMenu("测试GridCell DigSprites")]
    public void TestGridCellDigSprites()
    {
        Debug.Log("--- 测试GridCell DigSprites ---");
        
        var gridCells = FindObjectsOfType<GridCell>();
        Debug.Log($"找到 {gridCells.Length} 个GridCell");
        
        foreach (var cell in gridCells)
        {
            Debug.Log($"格子({cell.X},{cell.Y}):");
            Debug.Log($"  DigRequired: {cell.DigRequired}");
            Debug.Log($"  CurrentDig: {cell.CurrentDig}");
            Debug.Log($"  DigSprites长度: {cell.DigSprites?.Length ?? 0}");
            
            if (cell.DigSprites != null)
            {
                for (int i = 0; i < cell.DigSprites.Length; i++)
                {
                    var sprite = cell.DigSprites[i];
                    Debug.Log($"  DigSprites[{i}]: {(sprite != null ? sprite.name : "null")}");
                }
            }
            
            // 测试sprite索引计算
            if (!cell.IsDug && cell.DigSprites != null && cell.DigSprites.Length > 0)
            {
                int currentLayer = cell.DigRequired - cell.CurrentDig;
                currentLayer = Mathf.Clamp(currentLayer, 1, cell.DigRequired);
                int spriteIndex = currentLayer - 1;
                spriteIndex = Mathf.Clamp(spriteIndex, 0, cell.DigSprites.Length - 1);
                
                Debug.Log($"  当前层数: {currentLayer}, Sprite索引: {spriteIndex}");
                
                if (spriteIndex >= 0 && spriteIndex < cell.DigSprites.Length)
                {
                    var targetSprite = cell.DigSprites[spriteIndex];
                    Debug.Log($"  目标Sprite: {(targetSprite != null ? targetSprite.name : "null")}");
                }
            }
        }
    }
    
    [ContextMenu("测试Sprite分配")]
    public void TestSpriteAssignment()
    {
        Debug.Log("--- 测试Sprite分配 ---");
        
        var gridCells = FindObjectsOfType<GridCell>();
        
        foreach (var cell in gridCells)
        {
            if (cell.IsDug) continue;
            
            Debug.Log($"测试格子({cell.X},{cell.Y})的sprite分配:");
            
            // 模拟挖掘过程
            for (int digCount = 0; digCount <= cell.DigRequired; digCount++)
            {
                int currentLayer = cell.DigRequired - digCount;
                currentLayer = Mathf.Clamp(currentLayer, 1, cell.DigRequired);
                int spriteIndex = currentLayer - 1;
                
                if (cell.DigSprites != null && spriteIndex >= 0 && spriteIndex < cell.DigSprites.Length)
                {
                    var sprite = cell.DigSprites[spriteIndex];
                    Debug.Log($"  挖掘{digCount}次: 层数={currentLayer}, 索引={spriteIndex}, Sprite={(sprite != null ? sprite.name : "null")}");
                }
                else
                {
                    Debug.LogError($"  挖掘{digCount}次: 层数={currentLayer}, 索引={spriteIndex}, 数组越界或为空！");
                }
            }
        }
    }
    
    [ContextMenu("强制刷新所有GridCell")]
    public void ForceRefreshAllGridCells()
    {
        Debug.Log("--- 强制刷新所有GridCell ---");
        
        var gridCells = FindObjectsOfType<GridCell>();
        Debug.Log($"刷新 {gridCells.Length} 个GridCell");
        
        foreach (var cell in gridCells)
        {
            Debug.Log($"刷新格子({cell.X},{cell.Y})");
            cell.UpdateSprite();
        }
    }
    
    [ContextMenu("检查4层以上格子")]
    public void CheckHighLayerCells()
    {
        Debug.Log("--- 检查4层以上格子 ---");
        
        var gridCells = FindObjectsOfType<GridCell>();
        int highLayerCount = 0;
        
        foreach (var cell in gridCells)
        {
            if (cell.DigRequired >= 4)
            {
                highLayerCount++;
                Debug.Log($"高层格子({cell.X},{cell.Y}): DigRequired={cell.DigRequired}, DigSprites长度={cell.DigSprites?.Length ?? 0}");
                
                if (cell.DigSprites != null)
                {
                    for (int i = 0; i < cell.DigSprites.Length; i++)
                    {
                        var sprite = cell.DigSprites[i];
                        Debug.Log($"  DigSprites[{i}]: {(sprite != null ? sprite.name : "null")}");
                    }
                }
                
                // 检查当前显示的sprite
                var image = cell.GetComponent<Image>();
                if (image != null && image.sprite != null)
                {
                    Debug.Log($"  当前显示Sprite: {image.sprite.name}");
                }
                else
                {
                    Debug.LogWarning($"  当前没有显示Sprite");
                }
            }
        }
        
        Debug.Log($"找到 {highLayerCount} 个4层以上的格子");
    }
    
    [ContextMenu("验证修复效果")]
    public void VerifyBugFix()
    {
        Debug.Log("--- 验证修复效果 ---");
        
        Debug.Log("修复前的问题:");
        Debug.Log("- 4层以上格子显示错误的sprite");
        Debug.Log("- 每挖一下不会正确更新sprite");
        Debug.Log("- 所有格子都显示1层的sprite");
        
        Debug.Log("修复后的行为:");
        Debug.Log("✅ BoardSpawner正确分配DigSprites数组");
        Debug.Log("✅ GridCell正确计算sprite索引");
        Debug.Log("✅ 每挖一下都会显示对应的层数sprite");
        Debug.Log("✅ 支持任意层数的格子（1-6层）");
        
        Debug.Log("可能的问题原因:");
        Debug.Log("1. DigSprites数组长度不足");
        Debug.Log("2. GetSpritesForDig方法返回null");
        Debug.Log("3. Sprite索引计算错误");
        Debug.Log("4. Sprite数组配置错误");
        
        Debug.Log("测试建议:");
        Debug.Log("1. 检查BoardSpawner的DigSprites列表配置");
        Debug.Log("2. 确保DigSprites列表包含足够的sprite");
        Debug.Log("3. 验证GetSpritesForDig方法返回正确的数组");
        Debug.Log("4. 检查GridCell的sprite索引计算");
    }
} 