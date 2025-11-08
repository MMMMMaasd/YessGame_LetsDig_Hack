# VFX特效系统使用说明

## 概述
这是一个简化的特效管理系统，用于在游戏中播放各种视觉特效，实现代码与特效的完全解耦。

## 设置步骤

### 1. 创建VFXManager
1. 在主场景中创建一个空的GameObject
2. 添加VFXManager组件
3. 在Inspector中的"特效配置"部分添加特效条目：
   - **Name**: 特效名称（如"BlockBreak"）
   - **Prefab**: 拖入对应的特效预制体

### 2. 配置特效
在VFXManager的Inspector中配置特效列表：
```
Name: BlockBreak
Prefab: VFX_Block_Bust.prefab
```

## 使用方法

### 基础播放（世界空间）
```csharp
// 在指定位置播放特效
VFXManager.Play("BlockBreak", transform.position);
```

### 带旋转的播放
```csharp
// 在指定位置和旋转角度播放特效
VFXManager.Play("BlockBreak", transform.position, Quaternion.Euler(0, 90, 0));
```

### 带缩放的播放
```csharp
// 在指定位置和缩放播放特效
VFXManager.Play("BlockBreak", transform.position, Vector3.one * 2f);
```

### UI特效播放（推荐用于UI层特效）
```csharp
// 跟随UI元素播放特效
VFXManager.PlayUI("BlockBreak", uiElement.GetComponent<RectTransform>());

// 在指定父级下播放特效
VFXManager.PlayUI("BlockBreak", canvas.transform, Vector3.zero);

// 在指定Canvas下播放特效
VFXManager.PlayUI("BlockBreak", canvas, worldPosition);
```

### 音效播放
```csharp
// 播放音效（自动与特效关联）
VFXManager.PlaySound("BlockBreak");

// 播放音效并指定音量
VFXManager.PlaySound("BlockBreak", 0.8f);
```

## 已集成的特效

### 1. 地块碎裂特效
- **名称**: BlockBreak
- **预制体**: VFX_Block_Hit.prefab
- **触发位置**: GridCell.cs第108-120行
- **触发条件**: 
  - 每揭开一层地块时播放一次
  - 地块被完全挖掘时播放一次
- **播放方式**: UI特效播放，精确跟随地块UI元素位置

## 添加新特效

### 1. 准备特效预制体
- 创建特效预制体
- 确保特效有适当的生命周期（建议3秒内自动销毁）

### 2. 在VFXManager中注册
- 在VFXManager的Inspector中添加新的VFXEntry
- 设置Name、Prefab和SoundEffect（可选）
- 在音效配置中添加对应的音效文件

### 3. 在代码中调用
```csharp
// 世界空间特效
VFXManager.Play("YourVFXName", position);

// UI特效（推荐）
VFXManager.PlayUI("YourVFXName", uiElement.GetComponent<RectTransform>());
```

## 注意事项

1. **特效名称**: 必须与VFXManager中配置的名称完全一致
2. **自动销毁**: 所有特效会在3秒后自动销毁
3. **单例模式**: VFXManager使用单例模式，确保场景中只有一个实例
4. **调试信息**: 系统会在Console中输出特效播放的调试信息
5. **UI特效**: 确保特效预制体包含RectTransform和CanvasRenderer组件
6. **音效设置**: 需要在VFXManager上添加AudioSource组件并拖入引用

## 扩展建议

后续可以轻松扩展的功能：
- 特效对象池优化
- 特效音效集成
- 特效参数配置（音量、缩放等）
- 特效分类管理
- 特效LOD控制
