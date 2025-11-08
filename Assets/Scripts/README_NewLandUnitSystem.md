# 新地块单元系统说明

## 概述

新的地块单元系统允许你创建高度灵活的地块配置，支持任意尺寸和复杂的层数布局。每个地块由多个地块单元组成，每个地块单元可以有不同的层数和每层的Sprite。

## 系统架构

### 1. LandUnit (地块单元)
- **位置**: `Assets/Scripts/LandUnit.cs`
- **功能**: 定义单个地块单元的属性
- **主要字段**:
  - `layerCount`: 层数
  - `layerSprites`: 每层的Sprite数组
  - `isDiggable`: 是否可挖掘
  - `digCost`: 挖掘消耗的体力

### 2. LandUnitDatabase (地块单元数据库)
- **位置**: `Assets/Scripts/LandUnitDatabase.cs`
- **功能**: 管理所有地块单元Prefab
- **自动加载**: 从 `Resources/Data/LandUnits` 文件夹自动加载

### 3. LandConfig (地块配置)
- **位置**: `Assets/Scripts/LandConfig.cs`
- **功能**: 配置地块的尺寸和每个位置的地块单元
- **主要字段**:
  - `rows`, `cols`: 地块尺寸
  - `landUnitLayout`: 地块单元布局数组

### 4. LandConfigEditor (自定义编辑器)
- **位置**: `Assets/Scripts/Editor/LandConfigEditor.cs`
- **功能**: 在Inspector中可视化编辑地块单元布局

## 使用方法

### 1. 创建地块单元

1. 在Project窗口中右键 → Create → Game → Land Unit
2. 设置单元名称、ID和图标
3. 设置层数 (`layerCount`)
4. 为每层拖入对应的Sprite到 `layerSprites` 数组
5. 配置其他属性（挖掘消耗、视觉效果等）

### 2. 创建地块配置

1. 在Project窗口中右键 → Create → Game → Land Config
2. 设置地块名称、ID和图标
3. 设置网格尺寸 (`rows`, `cols`)
4. 在Inspector中使用网格编辑器设置每个位置的地块单元

### 3. 配置地块单元布局

在LandConfig的Inspector中：

- **网格编辑器**: 可视化编辑每个位置的地块单元
- **拖拽操作**: 直接拖拽LandUnit到网格位置
- **批量操作**: 批量设置多个位置的地块单元
- **随机填充**: 随机填充整个网格
- **填充默认**: 用1层单元填充所有位置

### 4. 创建地块单元数据库

1. 在Project窗口中右键 → Create → Game → Land Unit Database
2. 将文件放在 `Resources` 文件夹中
3. 设置自动加载路径（默认: `Data/LandUnits`）

## 工作流程

### 设计阶段
1. 创建各种层数的地块单元
2. 设计地块的尺寸和布局
3. 在Inspector中配置地块单元布局

### 运行时
1. 系统根据配置生成地块
2. 每个格子显示对应地块单元的层数和Sprite
3. 玩家挖掘时逐层减少

## 优势

- **高度灵活**: 支持任意尺寸和复杂布局
- **易于配置**: 在Inspector中直观地拖拽设置
- **可重用性**: 地块单元可以在多个地块中重复使用
- **维护性好**: 修改地块单元会自动影响所有使用它的地块
- **扩展性强**: 可以轻松添加新的地块单元类型

## 示例配置

### 5x5地块，中心3x3为2层，边缘为1层
```
1 1 1 1 1
1 2 2 2 1
1 2 2 2 1
1 2 2 2 1
1 1 1 1 1
```

### 4x8地块，十字架形状为3层，其余为1层
```
1 1 1 1 1 1 1 1
1 1 1 3 1 1 1 1
1 1 1 3 1 1 1 1
1 1 1 1 1 1 1 1
```

## 注意事项

1. **Resources文件夹**: 地块单元必须放在Resources文件夹中才能被自动加载
2. **层数匹配**: 确保地块单元的层数与layerSprites数组长度一致
3. **配置验证**: 使用Inspector中的验证功能检查配置完整性
4. **性能考虑**: 大量地块单元可能影响性能，建议合理规划

## 故障排除

### 常见问题

1. **地块单元不显示**: 检查是否放在Resources文件夹中
2. **层数不匹配**: 确保layerCount与layerSprites数组长度一致
3. **Inspector显示异常**: 尝试重新选择LandConfig对象

### 调试信息

- 查看Console中的日志信息
- 使用Inspector中的验证功能
- 检查地块单元数据库的统计信息

## 未来扩展

- 支持地块单元的动态加载
- 添加地块单元的组合规则
- 实现地块单元的热更新
- 支持更复杂的视觉效果






