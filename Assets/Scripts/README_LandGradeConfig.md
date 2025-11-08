# 地块等级配置系统

## 概述
地块等级配置系统允许为不同等级的地块设置自定义的挖掘布局。每个格子中的数字代表该位置需要挖掘的层数。

## 默认配置

当勾选"Use Custom Layout"时，系统会根据地块等级自动设置以下默认配置：

| 等级 | 尺寸 | 每格子挖掘层数 | 说明 |
|------|------|----------------|------|
| D    | 5x5  | 1层           | 基础地块，适合新手 |
| C    | 6x6  | 2层           | 初级地块，增加挑战 |
| B    | 7x7  | 3层           | 中级地块，中等难度 |
| A    | 8x8  | 4层           | 高级地块，较高难度 |
| S    | 9x9  | 5层           | 专家地块，高难度 |
| SSS  | 10x10| 6层           | 大师地块，最高难度 |

## 使用方法

### 在Inspector中配置
1. 选择GameConfig资源文件
2. 在Land Grade Configs列表中找到要配置的地块等级
3. 勾选"Use Custom Layout"
4. 系统会自动设置默认的尺寸和挖掘层数
5. 在网格编辑器中可以修改每个格子的挖掘层数（1-10层）
6. 点击"Apply Layout"按钮应用更改

### 自定义布局
- 可以修改网格尺寸（Columns x Rows）
- 每个格子可以设置1-10层的挖掘深度
- 支持非正方形布局
- 布局会自动保存到GameConfig中

## 技术实现

### 核心类
- `GameConfig.LandGradeConfig`: 地块配置数据结构
- `LandGradeConfigEditor`: 自定义编辑器，提供可视化布局编辑
- `TreasureLand.GenerateGridLayout()`: 生成地块布局的核心方法

### 数据存储
- 布局数据以一维数组形式存储在`customLayoutArray`中
- 通过`GetCustomLayout()`和`SetCustomLayout()`方法进行二维数组转换
- 支持序列化和反序列化

### 运行时使用
```csharp
// 获取地块配置
var config = GameConfigManager.Instance.gameConfig.GetLandGradeConfig(LandGrade.S);

// 检查是否使用自定义布局
if (config.useCustomLayout)
{
    var layout = config.GetCustomLayout();
    // 使用自定义布局
}
else
{
    var layout = TreasureLand.GenerateGridLayout(LandGrade.S);
    // 使用默认布局
}
```

## 注意事项
1. 修改布局后需要点击"Apply Layout"按钮才能保存
2. 挖掘层数限制在1-10层之间
3. 布局更改会影响新生成的地块，不影响已存在的地块
4. 建议在游戏开发阶段就确定好各等级的默认布局 