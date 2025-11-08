# 新宝物概率系统使用说明

## 概述
本系统已从旧的稀有度概率系统重构为新的具体宝物抽取系统。每个地块现在可以单独配置可抽取的宝物列表和对应的概率。

## 主要变化

### 1. **宝物品级系统更新**
旧的稀有度系统（普通、稀有、史诗、传说）已替换为新的品级系统：
- **凡品** - 基础宝物，幸运值加成0.5x
- **下品** - 低级宝物，幸运值加成0.7x
- **中品** - 中级宝物，幸运值加成1.0x（标准）
- **上品** - 中高级宝物，幸运值加成1.3x
- **极品** - 高级宝物，幸运值加成1.6x
- **仙品** - 稀有宝物，幸运值加成2.0x
- **完美** - 完美宝物，幸运值加成2.5x
- **先天** - 先天宝物，幸运值加成3.0x
- **至宝** - 最高级宝物，幸运值加成4.0x

### 2. **地块宝物配置系统**
每个地块现在需要配置：
- **Treasure Drops**: 可抽取的宝物列表
- **Probability**: 每个宝物的抽取概率
- **Max Treasure Count**: 最大宝物数量

## 配置方法

### 1. **在GameConfig.asset中配置**
1. 选择`Assets/Resources/Data/GameConfig.asset`
2. 在`Land Grade Configs`中找到要配置的地块等级
3. 在`Treasure Drop Configuration`部分：
   - 设置`Treasure Count`（宝物数量）
   - 为每个宝物设置：
     - `Treasure`: 选择宝物预制体
     - `Probability`: 设置抽取概率（0.0-1.0）

### 2. **概率设置建议**
- 所有宝物的概率总和建议不超过1.0
- 高品级宝物建议设置较低概率
- 系统会自动重新平衡概率总和

## 技术实现

### 1. **核心数据结构**
```csharp
[System.Serializable]
public class TreasureDropConfig
{
    public Treasure treasure;      // 可抽取的宝物
    public float probability;      // 抽取概率 (0.0 - 1.0)
}
```

### 2. **概率计算流程**
```
获取地块宝物抽取配置
    ↓
应用幸运值加成（根据宝物品级）
    ↓
概率重新平衡（确保总和为1.0）
    ↓
随机选择宝物
    ↓
创建宝物实例并分配位置
```

### 3. **幸运值加成系统**
幸运值会根据宝物品级提供不同的加成倍数：
- 凡品：0.5x
- 中品：1.0x（标准）
- 仙品：2.0x
- 先天：3.0x
- 至宝：4.0x

## 兼容性说明

### 1. **废弃的方法**
以下方法已标记为废弃：
- `GetLandProbabilities()` - 返回空概率
- `TreasureDatabase.GetLandProbabilities()` - 返回空概率

### 2. **新的接口**
使用以下新方法：
- `GameConfigManager.GetLandTreasureDrops(grade)`
- `TreasureDatabase.GetLandTreasureDrops(grade)`

## 使用示例

### 1. **配置D级地块**
```
Treasure Count: 3
Treasure 1: 铁剑 (凡品), Probability: 0.6
Treasure 2: 铜盾 (下品), Probability: 0.3
Treasure 3: 银戒指 (中品), Probability: 0.1
```

### 2. **配置SSS级地块**
```
Treasure Count: 5
Treasure 1: 神剑 (仙品), Probability: 0.05
Treasure 2: 圣盾 (完美), Probability: 0.03
Treasure 3: 天戒 (先天), Probability: 0.015
Treasure 4: 混沌珠 (至宝), Probability: 0.005
Treasure 5: 普通宝石 (中品), Probability: 0.9
```

## 注意事项

1. **概率总和**: 建议所有宝物概率总和不超过1.0
2. **宝物引用**: 确保所有配置的宝物预制体都存在
3. **性能考虑**: 大量宝物配置可能影响性能
4. **调试信息**: 系统会在Console中输出详细的抽取信息

## 迁移指南

### 从旧系统迁移
1. 删除旧的稀有度概率配置
2. 为每个地块配置具体的宝物列表
3. 设置每个宝物的抽取概率
4. 测试新的抽取系统

### 数据备份
建议在迁移前备份GameConfig.asset文件，以防配置错误。

## 未来扩展

系统已预留以下扩展接口：
- 宝物品级相关的参数和方法
- 幸运值加成系统
- 动态概率调整
- 宝物位置分配算法

这个新系统提供了更大的灵活性和可配置性，让每个地块都能有独特的宝物抽取体验！

