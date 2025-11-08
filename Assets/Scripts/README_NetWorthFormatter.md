# 身价格式化系统

## 概述
身价格式化系统提供了统一的数字显示格式，特别针对游戏中的身价和价值显示进行了优化。

## 功能特性

### 1. 负数显示为"欠债"格式
- `-1000000` → `"欠债100万"`
- `-900000` → `"欠债90万"`
- `-50000` → `"欠债5万"`
- `-10000` → `"欠债1万"`
- `-9999` → `"欠债9999"`

### 2. 正数超过1万显示为"万"格式
- `1000000` → `"100万"`
- `500000` → `"50万"`
- `10000` → `"1万"`
- `9999` → `"9999"`

### 3. 支持自定义前缀
- 身价显示：`"身价：欠债100万"`
- 价值显示：`"价值：50万"`
- 自定义前缀：`"总价值：100万"`

## 使用方法

### 基本格式化
```csharp
// 格式化身价
string formatted = NetWorthFormatter.FormatNetWorth(-1000000);
// 结果: "欠债100万"

// 带前缀的格式化
string withPrefix = NetWorthFormatter.FormatNetWorthWithPrefix(-1000000);
// 结果: "身价：欠债100万"

// 格式化价值
string value = NetWorthFormatter.FormatValue(500000);
// 结果: "价值：50万"
```

### 在UI中使用
```csharp
// 主界面身价显示
netWorthText.text = NetWorthFormatter.FormatNetWorthWithPrefix(player.NetWorth);

// 物品详情面板
itemNetWorthText.text = NetWorthFormatter.FormatNetWorthWithPrefix(item.Value);
itemValueText.text = NetWorthFormatter.FormatValue(item.Value);
```

## 已更新的文件

### 1. 新增文件
- `Assets/Scripts/NetWorthFormatter.cs` - 核心格式化工具类
- `Assets/Scripts/NetWorthFormatterTest.cs` - 测试脚本
- `Assets/Scripts/README_NetWorthFormatter.md` - 本文档

### 2. 修改的文件
- `Assets/Scripts/MainMenuUI.cs` - 主界面身价显示
- `Assets/Scripts/ItemDetailPanel.cs` - 物品详情面板显示
- `Assets/Scripts/DigManager.cs` - Debug日志输出
- `Assets/Scripts/PlayerData.cs` - Debug日志输出
- `Assets/Scripts/WorshipGodUI.cs` - Debug日志输出
- `Assets/Scripts/GameConfigTest.cs` - 测试脚本输出

## 格式化规则

### 负数规则
1. 绝对值 ≥ 10000：显示为"欠债X万"
2. 绝对值 < 10000：显示为"欠债X"

### 正数规则
1. 数值 ≥ 10000：显示为"X万"
2. 数值 < 10000：显示为原始数字

### 边界值处理
- 0：显示为"0"
- 9999：显示为"9999"
- 10000：显示为"1万"
- -9999：显示为"欠债9999"
- -10000：显示为"欠债1万"

## 测试

### 自动测试
将`NetWorthFormatterTest`脚本添加到场景中，会自动运行测试。

### 手动测试
在Inspector中右键点击`NetWorthFormatterTest`组件，选择：
- "测试身价格式化" - 测试基本格式化功能
- "测试带前缀的格式化" - 测试带前缀的格式化
- "测试价值格式化" - 测试价值格式化

### 测试用例
```csharp
// 负数测试
-1000000 → "欠债100万"
-900000 → "欠债90万"
-50000 → "欠债5万"
-10000 → "欠债1万"
-9999 → "欠债9999"

// 正数测试
1000000 → "100万"
500000 → "50万"
10000 → "1万"
9999 → "9999"
100 → "100"
```

## 注意事项

1. **性能考虑**：格式化方法使用字符串插值，性能良好
2. **精度处理**：万位显示使用float类型，支持小数显示
3. **国际化**：目前仅支持中文格式，如需其他语言可扩展
4. **扩展性**：可以轻松添加其他单位（如"亿"）的支持

## 未来扩展

### 可能的改进
1. 添加"亿"单位支持
2. 支持不同语言的格式化
3. 添加货币符号支持
4. 支持科学计数法显示

### 使用示例
```csharp
// 未来可能的扩展
NetWorthFormatter.FormatNetWorth(100000000); // "1亿"
NetWorthFormatter.FormatNetWorth(150000000); // "1.5亿"
NetWorthFormatter.FormatNetWorth(-200000000); // "欠债2亿"
``` 