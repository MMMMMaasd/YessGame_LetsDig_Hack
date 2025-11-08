# GameConfig 整合文档

## 🎯 **整合完成的功能**

### **1. 玩家初始设置**
- `initialGold` - 初始金币
- `initialStamina` - 初始体力
- `initialNetWorth` - 初始身价（负数表示欠债）
- `initialVisitorCount` - 初始访客数量

### **2. 被动收入设置**
- `passiveIncomeInterval` - 被动收入间隔（秒）
- `visitorIncomeMultiplier` - 访客收入倍数

### **3. 幸运值系统设置**
- `luckBonusThreshold1` - 第一个幸运值阈值
- `luckBonusThreshold2` - 第二个幸运值阈值
- `luckBonus1` - 第一个阈值时的概率提升
- `luckBonus2` - 第二个阈值时的概率提升

### **4. 聚宝盆设置**
- `treasureBowlInitialCapacity` - 聚宝盆初始容量
- `treasureBowlUpgradeCost` - 聚宝盆升级基础费用
- `treasureBowlCapacityIncrease` - 每级增加的容量

### **5. 展台设置**
- `showcaseCount` - 展台数量
- `pickaxeSlotCount` - 锄头格子数量
- `defaultPickaxeSlot` - 默认解锁的锄头格子索引

### **6. 初始装备设置**
- `defaultWallID` - 默认墙体ID
- `defaultWellID` - 默认井ID
- `defaultAltarID` - 默认祭坛ID
- `defaultGateID` - 默认门ID

### **7. 地块配置**
- `landGradeConfigs` - 各地块等级的详细配置
  - 价格、概率、尺寸、自定义布局等

### **8. 财神爷设置**
- `worshipSinglePrice` - 拜一次的价格
- `worshipTenPrice` - 拜十次的价格

### **9. 锄头解锁设置**
- `pickaxeSlotUnlockPrice` - 锄头格子解锁价格

## 🎮 **使用方式**

### **在Unity中配置：**
1. 双击 `Assets/Resources/Data/GameConfig.asset`
2. 在Inspector中修改各项配置
3. 保存后，游戏中的相应参数就会更新

### **配置映射关系：**

| GameConfig设置 | 影响游戏中的 |
|---------------|-------------|
| `initialGold` | 新玩家初始金币 |
| `initialStamina` | 新玩家初始体力 |
| `initialNetWorth` | 新玩家初始身价 |
| `passiveIncomeInterval` | 被动收入间隔时间 |
| `luckBonusThreshold1/2` | 幸运值系统阈值 |
| `luckBonus1/2` | 幸运值概率提升 |
| `treasureBowlInitialCapacity` | 聚宝盆初始容量 |
| `treasureBowlUpgradeCost` | 聚宝盆升级费用 |
| `showcaseCount` | 展台数量 |
| `pickaxeSlotCount` | 锄头格子数量 |
| `defaultPickaxeSlot` | 默认解锁格子 |
| `landGradeConfigs[].price` | 各地块等级价格 |
| `landGradeConfigs[].commonProb` | 各地块普通宝物概率 |
| `landGradeConfigs[].rows/cols` | 各地块尺寸 |
| `worshipSinglePrice` | 拜一次财神价格 |
| `worshipTenPrice` | 拜十次财神价格 |
| `pickaxeSlotUnlockPrice` | 锄头格子解锁价格 |

## ✅ **优势**

- **统一管理**：所有游戏配置都在一个地方
- **易于调整**：直接在Inspector中修改，无需代码
- **版本控制**：.asset文件可以加入版本控制
- **团队协作**：多个设计师可以共享配置
- **实时生效**：修改后保存，游戏中的参数立即更新

## 🔧 **已整合的文件**

1. **PlayerData.cs** - 玩家数据初始化
2. **DigManager.cs** - 被动收入间隔
3. **BuyLandUI.cs** - 地块价格获取
4. **TreasureLand.cs** - 地块尺寸和布局
5. **TreasureDatabase.cs** - 宝物概率
6. **PickaxeUpgradeUI.cs** - 锄头解锁价格
7. **DigStatusManager.cs** - 地块价格
8. **GameConfig.cs** - 配置数据结构
9. **GameConfigManager.cs** - 配置管理器

## 🎯 **配置优先级**

1. **GameConfig设置**（最高优先级）
   - 如果GameConfigManager可用，使用GameConfig中的设置

2. **默认设置**（最低优先级）
   - 如果GameConfigManager不可用，使用硬编码的默认值

现在所有游戏配置都统一在GameConfig中管理，确保数据的一致性和可维护性！ 