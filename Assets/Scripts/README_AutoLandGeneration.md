# 自动生成地块选项系统

## 概述
这个系统实现了根据GameConfig中的landGradeConfigs自动生成地块购买选项，替代了之前手动在场景中设置按钮的方式。

## 主要改进

### 1. **配置驱动**
- 地块选项完全由GameConfig.landGradeConfigs配置驱动
- 新增地块等级只需在配置中添加，无需修改代码
- 支持动态添加/删除地块等级

### 2. **LandGradeConfig扩展**
在LandGradeConfig中添加了两个新字段：
```csharp
[Header("UI显示")]
public Sprite landIcon;        // 地块图标
public Sprite landBackground;  // 地块修饰背景图（可选）
```

### 3. **自动生成逻辑**
- 根据landGradeConfigs列表自动生成地块选项
- 每个选项都是SelectLandUI预制体的实例
- 自动设置UI组件和绑定点击事件

## 使用方法

### 1. **场景设置**
1. 在"地块购买"场景中找到BuyLandUI组件
2. 设置以下引用：
   - **Select Land UI Prefab**: 拖入SelectLandUI预制体
   - **Land Options Content**: 拖入LandOptions的content（Grid Layout Group的父级）

### 2. **预制体结构要求**
SelectLandUI预制体必须包含以下子对象：
```
SelectLandUI (Button)
├── Title (TMP_Text)                    // 地块名称
├── landIcon (Image)                    // 地块图标
├── landIcon_backimage (Image)          // 地块背景图（可选）
├── yuanbao_cost_text (TMP_Text)        // 价格文本
└── ownNumber_UI (GameObject)           // 拥有数量UI
    └── ownNumber_Text (TMP_Text)       // 拥有数量文本
```

### 3. **配置地块**
在GameConfig.asset中为每个LandGradeConfig设置：
- **Land Icon**: 地块图标Sprite
- **Land Background**: 地块背景图Sprite（可选）

### 4. **添加新地块等级**
1. 在LandGrade枚举中添加新等级
2. 在GameConfig.asset的landGradeConfigs中添加新配置
3. 设置新地块的参数（价格、概率、尺寸等）
4. 设置UI显示资源（图标、背景图）
5. 运行游戏，新地块选项会自动生成

## 技术实现

### 核心方法

#### **GenerateLandOptions()**
- 清理之前生成的选项
- 遍历landGradeConfigs
- 为每个配置创建SelectLandUI实例
- 调用SetupLandOptionUI设置UI组件

#### **SetupLandOptionUI()**
- 设置地块名称
- 设置地块图标和背景图
- 设置价格文本
- 根据拥有数量显示/隐藏ownNumber_UI
- 绑定按钮点击事件

#### **RefreshGeneratedLandOptions()**
- 刷新所有生成的地块选项
- 更新拥有数量显示
- 更新价格显示

### 数据流
```
GameConfig.landGradeConfigs
    ↓
GenerateLandOptions()
    ↓
SetupLandOptionUI()
    ↓
SelectLandUI预制体实例
    ↓
UI显示和交互
```

## 优势

1. **扩展性强**: 添加新地块等级只需配置，无需代码修改
2. **维护性好**: 所有地块配置集中管理
3. **一致性**: 所有地块选项使用相同的UI结构
4. **动态性**: 支持运行时动态添加/删除地块等级

## 注意事项

1. **预制体结构**: 确保SelectLandUI预制体包含所有必需的UI组件
2. **配置完整性**: 每个LandGradeConfig都需要设置landIcon
3. **性能考虑**: 大量地块选项时注意性能优化
4. **UI布局**: 确保LandOptions的Grid Layout Group设置正确

## 迁移指南

### 从旧系统迁移
1. 删除场景中的手动设置的地块按钮
2. 设置BuyLandUI的新引用（预制体和content）
3. 在GameConfig中为现有地块配置图标
4. 删除BuyLandUI中不再使用的旧字段引用

### 兼容性
- 保持与现有地块详情弹窗的兼容性
- 保持与现有购买/挖掘逻辑的兼容性
- 保持与现有数据保存/加载的兼容性

