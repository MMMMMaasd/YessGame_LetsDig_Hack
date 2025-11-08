# 地块经验UI设置指南

## 📋 概述
本指南将帮助你在Unity中设置地块经验显示UI，包括在地块详情面板和挖掘界面中显示地块等级、经验和加成信息。

## 🎯 需要设置的场景

### 1. 地块购买界面 (`地块购买.unity`)
- **位置**: `Canvas Pop Up/LandDetailPanel`
- **用途**: 显示详细的地块经验信息，包括等级、经验进度、加成效果

### 2. 挖掘界面 (`挖掘界面.unity`)
- **位置**: 主UI区域
- **用途**: 显示当前地块的基本等级信息

## 🔧 设置步骤

### 步骤1：在地块详情面板中添加经验UI

#### 1.1 打开地块购买场景
1. 在Project中找到 `Assets/Scenes/地块购买.unity`
2. 双击打开场景

#### 1.2 找到地块详情面板
1. 在Hierarchy中展开 `Canvas Pop Up`
2. 找到 `LandDetailPanel`
3. 展开查看其子对象结构

#### 1.3 创建地块经验UI区域
在 `LandDetailPanel` 中创建以下UI结构：

```
LandDetailPanel
├── (现有的UI元素...)
└── LandExpPanel                    [GameObject]
    ├── LandLevelText               [TextMeshPro - Text (UI)]
    ├── ExpProgressGroup            [GameObject]
    │   ├── LandExpText             [TextMeshPro - Text (UI)]
    │   └── LandExpSlider           [Slider]
    │       ├── Background          [Image]
    │       └── Fill Area           [GameObject]
    │           └── Fill            [Image]
    ├── LandBonusText               [TextMeshPro - Text (UI)]
    └── TotalDigCountText           [TextMeshPro - Text (UI)]
```

#### 1.4 设置UI元素属性

**LandExpPanel:**
- **RectTransform**: 设置合适的位置和大小
- **Layout**: 建议使用Vertical Layout Group

**LandLevelText:**
- **Text**: "Lv.1 初级地块"
- **Font Size**: 18-24
- **Color**: 醒目的颜色（如金色）
- **Alignment**: Center

**LandExpText:**
- **Text**: "经验: 0 / 50"
- **Font Size**: 14-16
- **Color**: 白色或浅色

**LandExpSlider:**
- **Min Value**: 0
- **Max Value**: 100
- **Value**: 0
- **Fill Color**: 蓝色或绿色

**LandBonusText:**
- **Text**: "等级加成:\n• 宝物掉落率: +0.0%\n..."
- **Font Size**: 12-14
- **Color**: 浅绿色
- **Alignment**: Left

**TotalDigCountText:**
- **Text**: "挖掘次数: 0"
- **Font Size**: 12-14
- **Color**: 灰色

#### 1.5 添加LandExpUI组件
1. 选中 `LandExpPanel`
2. 在Inspector中点击 `Add Component`
3. 搜索并添加 `LandExpUI` 脚本
4. 将对应的UI元素拖拽到相应字段：
   - **Land Level Text** → `LandLevelText`
   - **Land Exp Text** → `LandExpText`
   - **Land Exp Slider** → `LandExpSlider`
   - **Land Bonus Text** → `LandBonusText`
   - **Total Dig Count Text** → `TotalDigCountText`

#### 1.6 连接到BuyLandUI
1. 选中 `BuyLandUIController` GameObject
2. 在Inspector中找到 `BuyLandUI` 组件
3. 将 `LandExpPanel` 拖拽到 `Land Exp UI` 字段

### 步骤2：在挖掘界面中添加经验UI

#### 2.1 打开挖掘界面场景
1. 在Project中找到 `Assets/Scenes/挖掘界面.unity`
2. 双击打开场景

#### 2.2 找到合适的位置
在主UI区域（通常是Canvas的子对象）找到合适的位置添加地块经验显示

#### 2.3 创建简化的经验UI
创建一个简化版本的经验UI：

```
Canvas
├── (现有的UI元素...)
└── LandExpDisplay                  [GameObject]
    └── LandLevelText               [TextMeshPro - Text (UI)]
```

#### 2.4 设置简化UI
**LandLevelText:**
- **Text**: "Lv.1 初级地块"
- **Font Size**: 16-20
- **Position**: 屏幕上方或侧边合适位置

#### 2.5 添加组件并连接
1. 给 `LandExpDisplay` 添加 `LandExpUI` 组件
2. 设置 `Show Detailed Exp` = false
3. 设置 `Show Bonus Info` = false
4. 只连接 `Land Level Text` 字段

#### 2.6 连接到DigStatusManager
1. 找到 `DigStatusManager` GameObject
2. 将 `LandExpDisplay` 拖拽到 `Land Exp UI` 字段

## 🎨 UI样式建议

### 颜色方案
- **等级文本**: 金色 (#FFD700) 或橙色 (#FFA500)
- **经验文本**: 白色 (#FFFFFF) 或浅蓝色 (#87CEEB)
- **经验条**: 蓝色到绿色渐变
- **加成文本**: 浅绿色 (#90EE90)
- **统计文本**: 灰色 (#C0C0C0)

### 布局建议
- 使用 **Vertical Layout Group** 自动排列
- 设置合适的 **Spacing** (5-10像素)
- 使用 **Content Size Fitter** 自适应大小

### 动画效果
- 等级提升时可以添加闪烁或缩放动画
- 经验条填充可以使用平滑过渡

## 🧪 测试步骤

1. **运行地块购买场景**
   - 点击任意地块
   - 检查详情面板是否显示经验信息

2. **运行挖掘界面**
   - 进入挖掘界面
   - 检查是否显示当前地块等级
   - 挖掘几次，观察经验是否增加

3. **检查升级效果**
   - 连续挖掘直到升级
   - 观察UI是否正确更新

## 🐛 常见问题

### 问题1: UI不显示
- 检查LandExpUI组件是否正确添加
- 检查UI元素引用是否正确连接
- 检查LandLevelManager是否在场景中

### 问题2: 经验不更新
- 检查LandLevelManager的配置文件是否正确设置
- 检查挖掘逻辑是否调用了经验添加方法

### 问题3: 升级不生效
- 检查LandLevelConfig中的经验需求设置
- 检查Console是否有相关错误日志

## 📝 注意事项

1. **确保场景中有LandLevelManager**
2. **LandLevelConfig.asset必须正确配置**
3. **UI元素的RectTransform要设置合适的锚点**
4. **文本组件使用TextMeshPro以获得更好效果**
5. **测试不同分辨率下的UI显示效果**
