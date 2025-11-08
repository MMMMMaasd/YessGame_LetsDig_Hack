# 🌟 凝练界面 - 简化版UI搭建指南

**功能**: 金币兑换淬心髓液（宝物升级材料）  
**设计**: 简洁清爽，重点突出

---

## 📋 Step 1: 创建场景

### 1.1 创建新场景
1. 在Unity中，`File → New Scene → Built-In → Empty`
2. 保存场景: `Ctrl+S` (Windows) 或 `Cmd+S` (Mac)
3. 场景名称: **`凝练界面`**
4. 保存位置: `Assets/Scenes/凝练界面.unity`

### 1.2 添加到Build Settings
1. `File → Build Settings`
2. 点击 `Add Open Scenes` 按钮
3. 确认 `凝练界面` 出现在 Scenes In Build 列表中

---

## 📋 Step 2: 创建Canvas

### 2.1 创建Canvas
1. 在Hierarchy中，`右键 → UI → Canvas`
2. 重命名为: `Canvas`

### 2.2 Canvas设置
选中Canvas，在Inspector中设置：
```
Canvas:
  - Render Mode: Screen Space - Camera
  - Render Camera: 拖拽 Main Camera 到这里
  - Plane Distance: 100

Canvas Scaler:
  - UI Scale Mode: Scale With Screen Size
  - Reference Resolution: 1080 x 1920
  - Screen Match Mode: Match Width Or Height
  - Match: 0.5
```

### 2.3 创建EventSystem
如果场景中没有EventSystem：
- `右键 → UI → Event System`

---

## 📋 Step 3: 创建背景

### 3.1 创建背景Image
1. 在Canvas下，`右键 → UI → Image`
2. 重命名为: `Background`

### 3.2 Background设置
```
Rect Transform:
  - Anchors: Stretch (左上角预设的右下角)
  - Left: 0, Top: 0, Right: 0, Bottom: 0

Image:
  - Color: (0.2, 0.2, 0.2, 1)  灰色背景
```

---

## 📋 Step 4: 创建玩家当前货币显示区域

**✨ 重要说明**: 此区域显示的金币和元宝会**实时监听**`PlayerData`的变化，与主界面保持同步！

### 4.1 创建PlayerCurrencyPanel
1. 在Canvas下，`右键 → UI → Panel`
2. 重命名为: `PlayerCurrencyPanel`

### 4.2 PlayerCurrencyPanel设置
```
Rect Transform:
  - Anchors: Top-Center
  - Width: 900, Height: 120
  - Pos X: 0, Pos Y: -80

Image:
  - Color: (0.1, 0.1, 0.1, 0.9)
```

### 4.3 创建当前金币显示

#### 4.3.1 创建容器
1. 在PlayerCurrencyPanel下，`右键 → Create Empty`
2. 重命名为: `PlayerGoldContainer`
3. 设置Rect Transform:
```
- Width: 400, Height: 100
- Pos X: -250, Pos Y: 0
```

#### 4.3.2 创建标签
1. 在PlayerGoldContainer下，`右键 → UI → Text - TextMeshPro`
2. 重命名为: `PlayerGoldLabel`
3. 设置:
```
Rect Transform:
  - Width: 150, Height: 60
  - Pos X: -100, Pos Y: 0

TextMeshProUGUI:
  - Text: "金币:"
  - Font Size: 40
  - Color: 黄色 (1, 0.8, 0, 1)
  - Alignment: Right + Middle
```

#### 4.3.3 创建金币数量文本
1. 在PlayerGoldContainer下，`右键 → UI → Text - TextMeshPro`
2. 重命名为: `PlayerGoldText`
3. 设置:
```
Rect Transform:
  - Width: 250, Height: 60
  - Pos X: 75, Pos Y: 0

TextMeshProUGUI:
  - Text: "999999"
  - Font Size: 48
  - Color: 黄色 (1, 0.8, 0, 1)
  - Alignment: Left + Middle
  - Font Style: Bold
```

### 4.4 创建当前元宝显示

#### 4.4.1 创建容器
1. 在PlayerCurrencyPanel下，`右键 → Create Empty`
2. 重命名为: `PlayerIngotContainer`
3. 设置Rect Transform:
```
- Width: 400, Height: 100
- Pos X: 250, Pos Y: 0
```

#### 4.4.2 创建标签
1. 在PlayerIngotContainer下，`右键 → UI → Text - TextMeshPro`
2. 重命名为: `PlayerIngotLabel`
3. 设置:
```
Rect Transform:
  - Width: 150, Height: 60
  - Pos X: -100, Pos Y: 0

TextMeshProUGUI:
  - Text: "元宝:"
  - Font Size: 40
  - Color: 橙色 (1, 0.5, 0, 1)
  - Alignment: Right + Middle
```

#### 4.4.3 创建元宝数量文本
1. 在PlayerIngotContainer下，`右键 → UI → Text - TextMeshPro`
2. 重命名为: `PlayerIngotText`
3. 设置:
```
Rect Transform:
  - Width: 250, Height: 60
  - Pos X: 75, Pos Y: 0

TextMeshProUGUI:
  - Text: "999"
  - Font Size: 48
  - Color: 橙色 (1, 0.5, 0, 1)
  - Alignment: Left + Middle
  - Font Style: Bold
```

---

## 📋 Step 5: 创建兑换信息显示区域

### 5.1 创建ExchangeInfoPanel
1. 在Canvas下，`右键 → UI → Panel`
2. 重命名为: `ExchangeInfoPanel`

### 5.2 ExchangeInfoPanel设置
```
Rect Transform:
  - Anchors: Top-Center
  - Width: 900, Height: 200
  - Pos X: 0, Pos Y: -250

Image:
  - Color: (0.15, 0.15, 0.15, 0.8)
```

### 5.3 创建GoldContainer（金币消耗显示）

#### 5.3.1 创建容器
1. 在ExchangeInfoPanel下，`右键 → Create Empty`
2. 重命名为: `GoldContainer`
3. 设置Rect Transform:
```
- Width: 400, Height: 150
- Pos X: -250, Pos Y: 0
```

#### 5.3.2 创建标题文本
1. 在GoldContainer下，`右键 → UI → Text - TextMeshPro`
2. 重命名为: `GoldLabel`
3. 设置:
```
Rect Transform:
  - Width: 400, Height: 60
  - Pos X: 0, Pos Y: 40

TextMeshProUGUI:
  - Text: "消耗金币"
  - Font Size: 40
  - Color: 黄色 (1, 0.8, 0, 1)
  - Alignment: Center + Middle
```

#### 5.3.3 创建金币数量文本
1. 在GoldContainer下，`右键 → UI → Text - TextMeshPro`
2. 重命名为: `GoldAmountText`
3. 设置:
```
Rect Transform:
  - Width: 400, Height: 80
  - Pos X: 0, Pos Y: -40

TextMeshProUGUI:
  - Text: "1000"
  - Font Size: 60
  - Color: 黄色 (1, 0.8, 0, 1)
  - Alignment: Center + Middle
  - Font Style: Bold
```

### 5.4 创建EssenceContainer（淬心髓液获得显示）

#### 5.4.1 创建容器
1. 在ExchangeInfoPanel下，`右键 → Create Empty`
2. 重命名为: `EssenceContainer`
3. 设置Rect Transform:
```
- Width: 400, Height: 150
- Pos X: 250, Pos Y: 0
```

#### 5.4.2 创建标题文本
1. 在EssenceContainer下，`右键 → UI → Text - TextMeshPro`
2. 重命名为: `EssenceLabel`
3. 设置:
```
Rect Transform:
  - Width: 400, Height: 60
  - Pos X: 0, Pos Y: 40

TextMeshProUGUI:
  - Text: "获得淬心髓液"
  - Font Size: 40
  - Color: 浅蓝色 (0.5, 0.8, 1, 1)
  - Alignment: Center + Middle
```

#### 5.4.3 创建淬心髓液数量文本
1. 在EssenceContainer下，`右键 → UI → Text - TextMeshPro`
2. 重命名为: `EssenceAmountText`
3. 设置:
```
Rect Transform:
  - Width: 400, Height: 80
  - Pos X: 0, Pos Y: -40

TextMeshProUGUI:
  - Text: "1"
  - Font Size: 60
  - Color: 浅蓝色 (0.5, 0.8, 1, 1)
  - Alignment: Center + Middle
  - Font Style: Bold
```

---

## 📋 Step 6: 创建中间消费预览

### 6.1 创建CostPreviewText
1. 在Canvas下，`右键 → UI → Text - TextMeshPro`
2. 重命名为: `CostPreviewText`

### 6.2 CostPreviewText设置
```
Rect Transform:
  - Anchors: Center
  - Width: 800, Height: 150
  - Pos X: 0, Pos Y: 50

TextMeshProUGUI:
  - Text: "1000金币 → 1淬心髓液"
  - Font Size: 55
  - Color: 白色
  - Alignment: Center + Middle
  - Font Style: Bold
```

---

## 📋 Step 7: 创建兑换按钮

### 7.1 创建兑换按钮
1. 在Canvas下，`右键 → UI → Button - TextMeshPro`
2. 重命名为: `ExchangeButton`

### 7.2 ExchangeButton设置
```
Rect Transform:
  - Anchors: Center
  - Width: 400, Height: 120
  - Pos X: 0, Pos Y: -150

Image (Button组件):
  - Color: 绿色 (0.2, 0.8, 0.2, 1)

Button:
  - Transition: Color Tint
  - Highlighted Color: (0.3, 1, 0.3, 1)
  - Pressed Color: (0.1, 0.6, 0.1, 1)
```

### 7.3 按钮文本设置
选中ExchangeButton下的`Text (TMP)`，设置:
```
TextMeshProUGUI:
  - Text: "兑换"
  - Font Size: 60
  - Color: 白色
  - Alignment: Center + Middle
  - Font Style: Bold
```

---

## 📋 Step 8: 创建十连和百连选项

### 8.1 创建TogglePanel
1. 在Canvas下，`右键 → UI → Panel`
2. 重命名为: `TogglePanel`

### 8.2 TogglePanel设置
```
Rect Transform:
  - Anchors: Center
  - Width: 700, Height: 120
  - Pos X: 0, Pos Y: -320

Image:
  - Color: (0.15, 0.15, 0.15, 0.5)
```

### 8.3 创建十连Toggle

#### 8.3.1 创建Toggle
1. 在TogglePanel下，`右键 → UI → Toggle`
2. 重命名为: `TenToggle`
3. 设置Rect Transform:
```
- Width: 300, Height: 80
- Pos X: -200, Pos Y: 0
```

#### 8.3.2 设置Toggle Label文本
选中TenToggle下的`Label`，设置:
```
TextMeshProUGUI:
  - Text: "十连"
  - Font Size: 48
  - Color: 白色
  - Alignment: Left + Middle
```

#### 8.3.3 **重要！Toggle颜色会自动实时更新**
脚本会在每帧自动更新Toggle的Background颜色：
```
未选中时: 灰色 (0.5, 0.5, 0.5)
选中时: 绿色 (0.2, 0.8, 0.2)
```
**点击Toggle时颜色会实时切换，无需手动配置！**

### 8.4 创建百连Toggle

#### 8.4.1 创建Toggle
1. 在TogglePanel下，`右键 → UI → Toggle`
2. 重命名为: `HundredToggle`
3. 设置Rect Transform:
```
- Width: 300, Height: 80
- Pos X: 200, Pos Y: 0
```

#### 8.4.2 设置Toggle Label文本
选中HundredToggle下的`Label`，设置:
```
TextMeshProUGUI:
  - Text: "百连"
  - Font Size: 48
  - Color: 白色
  - Alignment: Left + Middle
```

#### 8.4.3 **重要！Toggle颜色会自动实时更新**
同样，百连Toggle的颜色也会由脚本自动实时更新，无需手动配置。

---

## 📋 Step 9: 创建返回按钮

### 9.1 创建返回按钮
1. 在Canvas下，`右键 → UI → Button - TextMeshPro`
2. 重命名为: `BackButton`

### 9.2 BackButton设置
```
Rect Transform:
  - Anchors: Top-Left
  - Width: 200, Height: 100
  - Pos X: 120, Pos Y: -900

Image (Button组件):
  - Color: (0.3, 0.3, 0.3, 1)

Button:
  - Transition: Color Tint
```

### 9.3 按钮文本设置
选中BackButton下的`Text (TMP)`，设置:
```
TextMeshProUGUI:
  - Text: "返回"
  - Font Size: 48
  - Color: 白色
  - Alignment: Center + Middle
```

---

## 📋 Step 10: 挂载ConcentrationUI脚本

### 10.1 创建空GameObject
1. 在Canvas下，`右键 → Create Empty`
2. 重命名为: `ConcentrationUIManager`

### 10.2 添加脚本
1. 选中`ConcentrationUIManager`
2. 在Inspector中，点击`Add Component`
3. 搜索`ConcentrationUI`，添加脚本

### 10.3 拖拽所有UI元素到脚本参数

**重要**: 按照以下顺序拖拽（共11个参数）：

#### 玩家当前货币显示 (Player Currency Display)
- `Player Gold Text`: 拖拽 `PlayerCurrencyPanel → PlayerGoldContainer → PlayerGoldText`
- `Player Ingot Text`: 拖拽 `PlayerCurrencyPanel → PlayerIngotContainer → PlayerIngotText`

#### 兑换信息显示 (Exchange Info Display)
- `Gold Amount Text`: 拖拽 `ExchangeInfoPanel → GoldContainer → GoldAmountText`
- `Essence Amount Text`: 拖拽 `ExchangeInfoPanel → EssenceContainer → EssenceAmountText`

#### 中间消费预览 (Cost Preview)
- `Cost Preview Text`: 拖拽 `CostPreviewText`

#### 兑换选项 (Exchange Options)
- `Ten Toggle`: 拖拽 `TogglePanel → TenToggle`
- `Hundred Toggle`: 拖拽 `TogglePanel → HundredToggle`

#### 操作按钮 (Buttons)
- `Exchange Button`: 拖拽 `ExchangeButton`
- `Back Button`: 拖拽 `BackButton`

#### 奖励弹窗 (Reward Popup)
- `Reward Popup Prefab`: 拖拽 `Assets/Prefabs/UI/UniversalRewardPopup(Clone)`
  - **注意**: 找到场景中的`UniversalRewardPopup(Clone)`预制体

#### 兑换配置 (Exchange Config)
- `Base Gold Cost`: 输入 `1000`
- `Essence Item ID`: 输入 `43` (下品淬心髓液)

---

## 📋 Step 11: 添加场景加载按钮到主界面

### 10.1 打开主界面场景
1. `Project → Scenes → 主界面.unity`
2. 双击打开

### 10.2 创建凝练按钮
复制现有按钮或从头创建，重命名为: `ConcentrationButton`

### 10.3 添加SceneLoader组件
1. 选中`ConcentrationButton`
2. 在Inspector中，点击`Add Component`
3. 搜索`SceneLoader`，添加组件

### 10.4 绑定按钮事件
1. 选中`ConcentrationButton`
2. 在Inspector中找到`Button`组件
3. 在`On Click ()`事件列表中：
   - 点击`+`添加新事件
   - 将`ConcentrationButton`自己拖拽到Object框
   - 选择函数: `SceneLoader → LoadScene(string)`
   - 在下方文本框输入: **`凝练界面`**

---

## 📋 Step 11: 测试

### 11.1 基础测试
1. 在Unity编辑器中，打开`主界面`场景
2. 点击Play按钮
3. 点击`凝练`按钮
4. 检查是否正确加载到凝练界面

### 11.2 功能测试

✅ **显示测试**:
- [ ] 顶部显示"消耗金币: 1000"和"获得淬心髓液: 1"
- [ ] 中间显示"1000金币 → 1淬心髓液"

✅ **Toggle测试**:
- [ ] 勾选"十连"，顶部变为"10000"和"10"，中间变为"10000金币 → 10淬心髓液"
- [ ] 勾选"百连"，顶部变为"100000"和"100"，中间变为"100000金币 → 100淬心髓液"
- [ ] 勾选"十连"后再勾选"百连"，"十连"自动取消
- [ ] 取消所有勾选，恢复为单次兑换

✅ **兑换测试**:
- [ ] 金币充足时，点击兑换按钮
- [ ] 金币扣除正确
- [ ] 弹出"恭喜获得"弹窗
- [ ] 弹窗显示正确的淬心髓液图标和数量
- [ ] 顶部显示更新

✅ **不足测试**:
- [ ] 金币不足时，中间显示"(金币不足)"红字
- [ ] 兑换按钮变灰/不可点击

✅ **返回测试**:
- [ ] 点击返回按钮
- [ ] 正确返回到主界面

---

## 📋 UI层级结构总览

```
Canvas
├─ Background (背景)
├─ TopPanel (顶部显示)
│  ├─ GoldContainer
│  │  ├─ GoldLabel ("消耗金币")
│  │  └─ GoldAmountText (动态显示消耗数量)
│  └─ EssenceContainer
│     ├─ EssenceLabel ("获得淬心髓液")
│     └─ EssenceAmountText (动态显示获得数量)
├─ CostPreviewText (中间预览: "1000金币 → 1淬心髓液")
├─ ExchangeButton (兑换按钮)
├─ TogglePanel
│  ├─ TenToggle (十连)
│  └─ HundredToggle (百连)
├─ BackButton (返回)
└─ ConcentrationUIManager (脚本挂载)
```

---

## 🎯 简化设计的优势

### 1. **清晰直观**
```
顶部: 消耗多少 → 获得多少
中间: 一句话总结（1000金币 → 1淬心髓液）
下面: 快速选择（十连/百连）+ 兑换按钮
```

### 2. **动态更新**
```
勾选十连 → 所有数字自动×10
勾选百连 → 所有数字自动×100
取消勾选 → 恢复单次
```

### 3. **金币不足提示**
```
金币充足: "1000金币 → 1淬心髓液"
金币不足: "1000金币 → 1淬心髓液 (金币不足)" ← 红字
```

---

## ✅ 完成检查清单

- [ ] 场景已创建并添加到Build Settings
- [ ] Canvas和EventSystem正确设置
- [ ] 所有UI元素已创建
- [ ] ConcentrationUI脚本已创建
- [ ] 所有UI元素已拖拽到脚本参数（共9个）
- [ ] 兑换配置正确（金币成本1000、物品ID 43）
- [ ] 主界面的凝练按钮已添加
- [ ] SceneLoader组件正确配置
- [ ] 所有功能测试通过
- [ ] 无Console报错

---

## 🎉 完成！

现在你的凝练界面更加简洁清爽：
- ✅ 顶部清晰显示消耗和获得
- ✅ 中间一句话总结
- ✅ Toggle动态更新所有数字
- ✅ 金币不足自动提示
- ✅ 代码更简洁，维护更容易

如有问题，请查看Console的详细报错信息！🚀

