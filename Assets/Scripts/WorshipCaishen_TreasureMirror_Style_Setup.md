# 🎰 拜财神 - 寻宝镜式连击体验设置指南

## 🎯 **新连击机制说明**

### **寻宝镜式体验**：
```
玩家点击"拜财神" → 单次抽奖 → 显示奖励 → "再来一次！"按钮出现
玩家点击"再来一次" → 免费连击 → 显示新奖励 → 可能再次出现连击机会
...直到连击结束或达到最大次数
```

### **与之前的区别**：
- **之前**：自动连击，一次性显示所有奖励
- **现在**：手动连击，每次显示单个奖励，玩家主动点击"再来一次"

---

## 🛠️ **手动UI设置步骤**

### **1. 在WorshipCaishenUI预制体中添加连击UI组件**：

#### **A. 连击按钮 (ComboButton)**：
1. 在`ResultPanel`下创建新的Button：`ComboButton`
2. 设置Button文本为："再来一次！"
3. 设置按钮样式（建议使用醒目的颜色，如金色或红色）
4. 将此Button拖拽到`WorshipCaishenUI`脚本的`comboButton`字段

#### **B. 连击按钮文本 (ComboButtonText)**：
1. 找到`ComboButton`下的Text组件
2. 将此Text拖拽到`WorshipCaishenUI`脚本的`comboButtonText`字段

#### **C. 连击指示器 (ComboIndicator)**：
1. 创建一个GameObject：`ComboIndicator`
2. 添加Image组件，设置为闪烁或发光的图标
3. 将此GameObject拖拽到`WorshipCaishenUI`脚本的`comboIndicator`字段

### **2. 调整现有UI布局**：

#### **A. 结果面板按钮布局**：
```
ResultPanel/
├── ResultTitle (显示"财神保佑！"或"连击 x2！")
├── ResultList (显示当前奖励)
├── ButtonGroup/
│   ├── ComboButton (新增 - "再来一次！")
│   └── ConfirmButton (原有 - "确认")
└── ComboIndicator (新增 - 连击特效)
```

#### **B. 按钮显示逻辑**：
- **有连击机会时**：显示`ComboButton`，隐藏`ConfirmButton`
- **无连击机会时**：显示`ConfirmButton`，隐藏`ComboButton`

### **3. 脚本字段配置**：

在`WorshipCaishenUI`组件的Inspector中设置：

```
[寻宝镜式连击]
├── Combo Button: 拖拽ComboButton
├── Combo Button Text: 拖拽ComboButton的Text
└── Combo Indicator: 拖拽ComboIndicator GameObject
```

---

## 🎮 **游戏体验流程**

### **首次抽奖**：
1. 玩家点击"拜财神"按钮
2. 消耗拜神贴或5元宝
3. 播放财神抖动动画
4. 显示单个奖励结果
5. 判断连击概率

### **连击阶段**：
1. 如果触发连击：显示"再来一次！"按钮
2. 玩家点击连击按钮（**免费**）
3. 播放更高音调的音效
4. 显示新的奖励
5. 重复判断连击

### **结束阶段**：
1. 连击结束或达到最大次数
2. 显示"确认"按钮
3. 玩家点击确认，关闭结果面板

---

## 🎵 **音效设计建议**

### **音调递增**：
```csharp
// 在PlayComboSound方法中
float pitch = 1.0f + (currentComboCount - 1) * 0.2f; // 每次连击音调提升0.2
audioSource.pitch = pitch;
```

### **连击特效**：
- 第1次：普通音效
- 第2次：音调提升，添加"叮"声
- 第3次：更高音调，添加"叮叮"声
- 第4次+：最高音调，添加"叮叮叮"声

---

## 🎯 **核心代码逻辑**

### **连击判断**：
```csharp
// 在ShowSingleDrawResult()中
bool canContinueCombo = currentComboCount < maxComboCount;
if (canContinueCombo)
{
    float random = Random.Range(0f, 1f);
    canCombo = random < comboChance; // 30%概率连击
}
```

### **按钮切换**：
```csharp
if (canCombo)
    ShowComboButton();  // 显示"再来一次！"
else
    ShowConfirmButton(); // 显示"确认"
```

### **免费连击**：
```csharp
// OnComboClick()中不消耗货币
// 直接调用StartCoroutine(WorshipSequence());
```

---

## ✨ **用户体验优势**

1. **🎯 参与感更强**：每次连击都需要玩家主动点击
2. **🎲 悬念递增**：每次都有"还能再来吗？"的期待
3. **🎵 音效递进**：音调提升营造兴奋感
4. **🎰 上瘾机制**：类似老虎机的"再转一次"心理
5. **💰 免费连击**：连击不消耗额外货币，增加爽快感

这种设计让玩家在每次连击时都有主动选择的感觉，大大增强了游戏的参与感和上瘾性！🎉
