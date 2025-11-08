# 体力丹UI手动设置指南

## 🎯 **修复内容总结**

我已经修复了StaminaPillUI的所有问题：

### ✅ **已修复的问题**：
1. **正确显示物品信息**：名称、数量、描述都从CSV配置正确读取
2. **稀有度背景色**：根据物品稀有度显示对应颜色（蓝/紫/橙/红）
3. **图标加载**：从CSV的AddressablePath加载正确的图标
4. **数量为0的显示**：显示0数量并变灰不可点击，不会消失
5. **排序功能**：拥有的在上面，按稀有度从高到低排序

---

## 🛠️ **手动设置步骤**

### **第一步：更新StaminaPillItem预制体**

1. **找到预制体**：`Assets/Prefabs/StaminaPillItem.prefab`

2. **添加Background Image组件**：
   - 在StaminaPillItem预制体中添加一个新的Image组件
   - 命名为 `Background` 或 `RarityBG`
   - 设置为背景层（在其他UI元素后面）

3. **设置StaminaPillItem脚本引用**：
   ```
   StaminaPillItem组件中需要设置：
   - iconImage: 图标Image组件
   - backgroundImage: 新添加的背景Image组件  
   - nameText: 名称Text组件
   - quantityText: 数量Text组件
   - effectText: 效果描述Text组件
   - useButton: 使用按钮组件
   ```

### **第二步：检查InfoGroup结构**

确保StaminaPillItem预制体中有以下结构：
```
StaminaPillItem (根对象)
├── Background (Image - 稀有度背景)
├── IconImage (Image - 物品图标)
├── InfoGroup
│   ├── NameText (TextMeshProUGUI - 物品名称)
│   ├── QuantityText (TextMeshProUGUI - 数量显示)
│   └── EffectText (TextMeshProUGUI - 效果描述)
└── UseButton (Button - 使用按钮)
```

### **第三步：配置StaminaPillUI**

1. **找到StaminaPillUI脚本**：在挖掘界面的StaminaPillUI组件上

2. **设置体力丹ID数组**：
   ```csharp
   staminaPillIDs = { 26, 27, 28 }  // 小、中、大体力丹
   ```

3. **确保引用正确**：
   - `staminaPillPanel`: 体力丹面板GameObject
   - `toggleButton`: 打开/关闭按钮
   - `itemContainer`: 物品容器Transform
   - `staminaPillItemPrefab`: StaminaPillItem预制体
   - `currentStaminaText`: 当前体力显示Text

---

## 🎨 **稀有度颜色配置**

体力丹将按以下颜色显示：
- **史诗 (Epic)** - 小体力丹：紫色
- **传说 (Legendary)** - 中体力丹：橙色  
- **无双 (Mythic)** - 大体力丹：红色

---

## 🔄 **排序逻辑**

体力丹将按以下顺序显示：
1. **拥有数量 > 0** 的在前面
2. **拥有数量 = 0** 的在后面
3. 在各自组内按**稀有度从高到低**排序

---

## 🎮 **使用逻辑**

- **有体力丹时**：正常显示，可点击使用
- **没有体力丹时**：显示"x0"，变灰50%透明度，不可点击
- **使用后**：立即刷新UI，数量减1，如果变为0则变灰

---

## 🐛 **如果遇到问题**

1. **图标不显示**：检查CSV中的IconPath是否正确，确保Addressables中有对应资源
2. **背景色不对**：确保backgroundImage引用正确，检查ItemRarityConfig配置，确保GameConfigManager.Instance可用
3. **排序不对**：确保staminaPillIDs数组包含所有体力丹ID
4. **点击无效**：检查Button组件和useButton引用是否正确

---

## 📝 **注意事项**

- 使用体力丹后，物品数量为0时**不会删除**PlayerData中的记录，只是数量变为0
- UI会**实时刷新**，使用后立即更新显示
- 支持**Addressables图标加载**，确保图标资源已正确配置
- **稀有度背景色**使用ItemRarityConfig系统，与背包保持一致

---

## ✨ **测试建议**

1. 给玩家一些体力丹：`ItemManager.Instance.AddItem(26, 5)` 等
2. 测试使用功能：点击体力丹应该恢复体力
3. 测试0数量显示：用完体力丹后应该显示灰色x0
4. 测试排序：不同稀有度的体力丹应该按正确顺序排列
