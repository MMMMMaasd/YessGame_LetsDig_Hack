# 地块单元数组结构说明

## 数组维度结构

### 重要说明
地块单元数组使用以下结构：
```csharp
LandUnit[,] landUnitLayout = new LandUnit[cols, rows];
```

**注意**：第一个维度是列数(cols)，第二个维度是行数(rows)

### 为什么这样设计？

1. **坐标系统一致性**：
   - Unity中通常使用 `[x, y]` 坐标系统
   - `x` 代表列索引，`y` 代表行索引
   - 数组访问：`landUnitLayout[x, y]`

2. **视觉布局匹配**：
   - 网格显示时，从左到右是 `x` 轴（列）
   - 从上到下是 `y` 轴（行）
   - 这与Unity的UI坐标系统保持一致

## 坐标映射示例

### 5x3 地块的数组结构
```csharp
// 配置：rows = 3, cols = 5
// 数组：landUnitLayout[5, 3]

// 访问位置 (2, 1) 的格子：
LandUnit unit = landUnitLayout[2, 1];
// 这表示第3列，第2行的格子
```

### 视觉表示
```
[0,0] [1,0] [2,0] [3,0] [4,0]  ← y=0 (第1行)
[0,1] [1,1] [2,1] [3,1] [4,1]  ← y=1 (第2行)  
[0,2] [1,2] [2,2] [3,2] [4,2]  ← y=2 (第3行)
  ↑     ↑     ↑     ↑     ↑
 x=0   x=1   x=2   x=3   x=4
(第1列)(第2列)(第3列)(第4列)(第5列)
```

## 常见错误和解决方案

### 错误1：数组越界
```csharp
// ❌ 错误：访问超出范围的索引
for (int x = 0; x < rows; x++)        // 应该是 cols
{
    for (int y = 0; y < cols; y++)    // 应该是 rows
    {
        var unit = landUnitLayout[x, y];
    }
}

// ✅ 正确：使用正确的维度
for (int x = 0; x < cols; x++)        // 列数
{
    for (int y = 0; y < rows; y++)    // 行数
    {
        var unit = landUnitLayout[x, y];
    }
}
```

### 错误2：验证逻辑错误
```csharp
// ❌ 错误：验证逻辑
if (landUnitLayout.GetLength(0) != rows || 
    landUnitLayout.GetLength(1) != cols)

// ✅ 正确：验证逻辑
if (landUnitLayout.GetLength(0) != cols || 
    landUnitLayout.GetLength(1) != rows)
```

## 调试技巧

### 1. 检查数组尺寸
```csharp
Debug.Log($"数组尺寸: {landUnitLayout.GetLength(0)} x {landUnitLayout.GetLength(1)}");
Debug.Log($"配置尺寸: {cols} x {rows}");
```

### 2. 验证坐标范围
```csharp
if (x >= 0 && x < landUnitLayout.GetLength(0) && 
    y >= 0 && y < landUnitLayout.GetLength(1))
{
    // 安全的数组访问
    var unit = landUnitLayout[x, y];
}
```

### 3. 使用常量避免混淆
```csharp
const int COL_INDEX = 0;  // 列索引
const int ROW_INDEX = 1;  // 行索引

int actualCols = landUnitLayout.GetLength(COL_INDEX);
int actualRows = landUnitLayout.GetLength(ROW_INDEX);
```

## 最佳实践

1. **始终使用 `[cols, rows]` 的数组结构**
2. **在循环中使用正确的边界条件**
3. **验证逻辑要与数组结构匹配**
4. **添加调试信息显示实际数组尺寸**
5. **使用有意义的变量名（如 `gridCols`, `gridRows`）**

## 总结

记住这个简单的规则：
- **数组维度**：`[列数, 行数]`
- **访问方式**：`landUnitLayout[x, y]` 其中 `x` 是列索引，`y` 是行索引
- **验证逻辑**：`GetLength(0) == cols && GetLength(1) == rows`

这样设计确保了坐标系统的一致性和代码的可维护性。






