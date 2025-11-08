# 🎰 拜财神系统设置指南

## 🎯 **系统概述**

拜财神系统是基于现有拜神系统的简化版本，专门用于物品抽奖，具有以下特色：
- **连击机制**：类似寻宝镜，有概率触发连续抽奖
- **音效递增**：每次连击音调提升，营造老虎机感觉
- **物品奖池**：抽取所有游戏内物品，概率可配置
- **双重货币**：支持元宝或拜神贴进行抽奖

---

## 📋 **已创建的内容**

### ✅ **新增物品**：
- **拜神贴** (ID: 31)
  - 稀有度：史诗 (Epic)
  - 图标路径：`worship_ticket_icon`
  - 用途：替代元宝进行拜财神

### ✅ **新增脚本**：
- **WorshipCaishenUI.cs**：拜财神主要逻辑
- **CaishenPoolItem**：抽奖池配置类
- **ItemReward**：奖励数据类

---

## 🛠️ **手动设置步骤**

### **第一步：复制拜神界面场景**

1. **复制场景文件**：
   ```
   复制：Assets/Scenes/拜神界面.unity
   重命名为：Assets/Scenes/拜财神界面.unity
   ```

2. **修改场景内容**：
   - 删除神祇选择相关UI
   - 删除十连抽按钮
   - 保留单次抽奖按钮
   - 保留结果显示面板

### **第二步：修改UI组件**

1. **主要GameObject结构**：
   ```
   Canvas
   ├── Background (背景)
   ├── CaishenAvatar (财神头像)
   ├── PlayerInfo (玩家信息显示)
   │   ├── GoldText (金币显示)
   │   ├── YuanbaoText (元宝显示)
   │   └── NetWorthText (身价显示)
   ├── WorshipButton (拜财神按钮)
   ├── GoBackButton (返回按钮)
   ├── ResultPanel (结果弹窗)
   │   ├── ResultTitle (结果标题)
   │   ├── ResultList (结果列表)
   │   └── ConfirmButton (确认按钮)
   └── ComboEffectParent (连击特效容器)
   ```

2. **替换脚本组件**：
   - 删除原有的 `WorshipGodUI` 组件
   - 添加 `WorshipCaishenUI` 组件

### **第三步：设置WorshipCaishenUI组件**

在Inspector中设置以下字段：

```
[拜财神界面]
✅ worshipButton: 拜财神按钮
✅ goBackButton: 返回按钮
✅ goldText: 金币显示Text
✅ yuanbaoText: 元宝显示Text (显示PlayerData.Ingots)
✅ netWorthText: 身价显示Text

[财神显示]
✅ caishenAvatarImage: 财神头像Image (可选)
✅ caishenNameText: 财神名称Text

[抽奖结果弹窗]
✅ resultPanel: 结果弹窗GameObject
✅ resultListParent: 结果列表父物体Transform
✅ resultItemPrefab: 结果物品预制体
✅ confirmButton: 确认按钮
✅ resultTitleText: 结果标题Text

[连击动画]
✅ comboEffectPrefab: 连击特效预制体（可选）
✅ comboEffectParent: 连击特效父物体
✅ audioSource: 音效播放器
✅ comboPitchClips: 连击音效数组

[抽奖配置]
✅ yuanbaoPrice: 5 (元宝花费)
✅ worshipTicketID: 31 (拜神贴ID)
✅ comboChance: 0.3 (连击概率30%)
✅ maxComboCount: 5 (最大连击5次)
```

### **第四步：自动导入物品抽奖池**

现在有一键自动导入功能！在Inspector中点击按钮即可：

```
🎰 在WorshipCaishenUI组件的Inspector中：
1. 找到"自动配置工具"区域
2. 点击"🎰 自动导入所有物品并分配概率"按钮
3. 确认对话框中点击"确定"

✅ 自动分配规则：
- 史诗物品：总共3%（平均分配给所有史诗物品）
- 传说物品：总共1%（平均分配给所有传说物品）
- 无双物品：总共0.1%（平均分配给所有无双物品）
- 普通物品：剩余95.9%（平均分配给所有普通物品）
- 稀有物品：0%（暂时不分配）

🎁 新手玩家自动获得10个拜神贴
💰 优先使用拜神贴，没有时才消耗元宝
📊 Inspector中会显示详细的概率统计信息
```

### **第五步：创建必要的预制体**

1. **连击特效预制体**（可选）：
   ```
   ComboEffect
   ├── Background (Image - 特效背景)
   ├── ComboText (TextMeshProUGUI - 显示"连击 x2")
   └── ParticleSystem (粒子特效 - 可选)
   ```

2. **结果物品预制体**：
   - 可以复用现有的拜神结果预制体
   - 确保有Icon、Name、Quantity、Background组件

### **第六步：添加音效资源**

1. **准备音效文件**：
   - 创建5个不同音调的音效文件
   - 命名为：combo_sound_1.wav, combo_sound_2.wav, etc.

2. **设置AudioSource**：
   - 在场景中添加AudioSource组件
   - 将音效文件拖入 `comboPitchClips` 数组

---

## 🎨 **UI设计建议**

### **财神头像**：
- 使用金色调的财神形象
- 支持抖动动画效果

### **按钮设计**：
- 拜财神按钮：金色主题，显示当前花费
- 返回按钮：简洁设计

### **结果显示**：
- 支持物品稀有度背景色
- 连击时显示特殊标题

---

## 🔧 **功能特色**

### **连击机制**：
- 每次抽奖后30%概率再来一次
- 最多连击5次
- 音调递增营造紧张感

### **双重货币**：
- 优先使用拜神贴
- 没有拜神贴时使用5元宝 (PlayerData.Ingots)

### **物品奖池**：
- 包含所有游戏内物品
- 概率可在Inspector中调整
- 自动验证概率总和

---

## 🚀 **测试步骤**

1. **基础测试**：
   - 给玩家一些元宝和拜神贴
   - 测试单次抽奖功能
   - 验证资源消耗正确

2. **连击测试**：
   - 调高连击概率测试连击效果
   - 验证音效递增
   - 检查连击特效显示

3. **概率测试**：
   - 多次抽奖验证物品分布
   - 调整概率配置
   - 确认稀有物品概率合理

---

## 📝 **注意事项**

1. **元宝系统**：确保PlayerData中有Yuanbao字段
2. **音效资源**：需要准备不同音调的音效文件
3. **图标资源**：确保拜神贴有对应的图标资源
4. **概率平衡**：根据游戏经济调整物品概率

---

## 🎯 **后续扩展**

1. **更多特效**：添加更华丽的连击特效
2. **音效优化**：使用更好的音效资源
3. **概率调整**：根据玩家反馈调整概率
4. **新物品**：随时添加新的抽奖物品

## 🆕 **最新更新**

### **自动导入功能**：
- ✅ Inspector中新增"🎰 自动导入所有物品并分配概率"按钮
- ✅ 从Unity项目中的Item.json文件读取（不是CSV）
- ✅ 支持多个路径：StreamingAssets/Config/、Config/、Resources/Config/
- ✅ 点击即可立即在Editor中看到导入结果，无需运行游戏
- ✅ 自动按稀有度分配：史诗3%，传说1%，无双0.1%

### **院子界面导航**：
- ✅ 院子界面的财神按钮现在直接进入"拜财神界面"
- ✅ 移除了财神头像根据玩家选择变化的逻辑
- ✅ PersonalYardUI.cs 已自动更新

完成这些设置后，您就有了一个完整的拜财神系统！🎰✨
