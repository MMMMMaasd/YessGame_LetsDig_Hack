# SFXManager 配置指南

## 概述
SFXManager是项目中统一的音效管理系统，支持本地音效和Addressable音效的混合加载，提供了完整的音效播放、音量控制和背景音乐管理功能。

## 基础配置

### 1. 在场景中设置SFXManager

1. 在主场景中创建一个空的GameObject
2. 命名为"SFXManager"
3. 添加SFXManager组件
4. 配置音效列表

### 2. 音效配置示例

在SFXManager的Inspector中配置以下音效：

```
SFX List:
├── BlockBreak
│   ├── Load Type: Addressable
│   ├── Addressable Key: "BlockBreak"
│   ├── Volume: 1.0
│   ├── Pitch: 1.0
│   └── Category: Gameplay
│
├── ItemDiscovery
│   ├── Load Type: Local
│   ├── Clip: item_discovery.wav
│   ├── Volume: 0.8
│   ├── Pitch: 1.2
│   └── Category: Gameplay
│
├── UI_ButtonClick
│   ├── Load Type: Local
│   ├── Clip: button_click.wav
│   ├── Volume: 0.6
│   ├── Pitch: 1.0
│   └── Category: UI
│
├── TreasurePot_Click
│   ├── Load Type: Auto
│   ├── Clip: treasure_pot_click.wav
│   ├── Addressable Key: "TreasurePotClick"
│   ├── Volume: 0.8
│   ├── Pitch: 1.0
│   └── Category: UI
│
├── Coin_Drop
│   ├── Load Type: Local
│   ├── Clip: coin_drop.wav
│   ├── Volume: 0.7
│   ├── Pitch: 1.0
│   └── Category: Gameplay
│
└── BGM_MainMenu
    ├── Load Type: Addressable
    ├── Addressable Key: "MainMenuMusic"
    ├── Volume: 0.5
    ├── Pitch: 1.0
    └── Category: Music
```

## 加载类型说明

### Local（本地加载）
- **优点**：加载速度快，无网络依赖
- **缺点**：增加包体大小
- **适用**：常用的小音效文件（按钮点击、短音效等）

### Addressable（可寻址加载）
- **优点**：减少包体大小，支持热更新
- **缺点**：首次加载需要时间
- **适用**：大音效文件、背景音乐、可选音效

### Auto（自动选择）
- **逻辑**：优先使用Local，如果Local为空则使用Addressable
- **适用**：需要灵活配置的音效

## 代码使用示例

### 基础音效播放
```csharp
// 播放音效（使用默认音量和音调）
SFXManager.PlaySFX("UI_ButtonClick");

// 播放音效（指定音量）
SFXManager.PlaySFX("BlockBreak", 0.8f);

// 播放音效（指定音量和音调）
SFXManager.PlaySFX("ItemDiscovery", 0.9f, 1.2f);
```

### 背景音乐控制
```csharp
// 播放背景音乐
SFXManager.PlayMusic("BGM_MainMenu");

// 淡入切换背景音乐
SFXManager.FadeToMusic("BGM_Battle", 2f);

// 停止背景音乐
SFXManager.StopMusic(1f);
```

### 音量控制
```csharp
// 设置主音量
SFXManager.SetMasterVolume(0.8f);

// 设置音效音量
SFXManager.SetSFXVolume(0.7f);

// 设置音乐音量
SFXManager.SetMusicVolume(0.5f);
```

## UI按钮音效集成

### 方法一：使用UIButtonSFX组件
1. 在Button上添加UIButtonSFX组件
2. 设置SFX Name为"UI_ButtonClick"
3. 调整音量和音调（可选）

### 方法二：手动添加
```csharp
public class MyUI : MonoBehaviour
{
    public Button myButton;
    
    void Start()
    {
        myButton.onClick.AddListener(() => {
            SFXManager.PlaySFX("UI_ButtonClick");
        });
    }
}
```

## 特效与音效分离

### VFXManager集成
VFXManager现在只负责视觉特效，音效通过SFXManager播放：

```csharp
// 播放视觉特效和音效
VFXManager.PlayVFXOnly("BlockBreak", targetUI);
SFXManager.PlaySFX("BlockBreak");
```

### 向后兼容
VFXManager仍保留音效方法，但会重定向到SFXManager：
```csharp
VFXManager.PlaySound("BlockBreak"); // 已过时，会调用SFXManager.PlaySFX()
```

## 预加载配置

在SFXManager的预加载列表中添加常用音效：
```
Preload List:
- BlockBreak
- UI_ButtonClick
- ItemDiscovery
- TreasurePot_Click
```

## 音效分类管理

### UI音效
- UI_ButtonClick - 按钮点击
- UI_ButtonHover - 按钮悬停
- UI_PopupOpen - 弹窗打开
- UI_PopupClose - 弹窗关闭

### 游戏玩法音效
- BlockBreak - 地块碎裂
- ItemDiscovery - 物品发现
- TreasureFound - 宝物发现
- Battle_Attack - 战斗攻击

### 环境音效
- Coin_Drop - 金币掉落
- TreasurePot_Click - 聚宝盆点击

### 背景音乐
- BGM_MainMenu - 主界面音乐
- BGM_Digging - 挖掘界面音乐
- BGM_Battle - 战斗音乐

## 调试功能

### 检查音效配置
```csharp
// 检查音效是否已配置
bool hasSound = SFXManager.HasSFX("UI_ButtonClick");

// 获取所有音效名称
List<string> allSFX = SFXManager.GetAllSFXNames();

// 获取当前播放的背景音乐
string currentMusic = SFXManager.GetCurrentMusicName();
```

## 性能优化建议

1. **常用音效使用Local加载**：减少运行时加载延迟
2. **大文件使用Addressable**：减少包体大小
3. **合理设置预加载列表**：平衡内存使用和加载速度
4. **音效文件压缩**：使用适当的音频格式和压缩设置

## 故障排除

### 音效不播放
1. 检查SFXManager是否存在于场景中
2. 检查音效名称是否正确配置
3. 检查AudioSource组件是否正确设置
4. 检查音量设置是否为0

### Addressable音效加载失败
1. 检查Addressable Key是否正确
2. 检查Addressable Groups配置
3. 查看Console中的错误信息
4. 确认Addressable资源已正确构建

### 音效延迟
1. 将常用音效改为Local加载
2. 使用预加载功能
3. 检查设备性能和存储速度

## 扩展功能

### 自定义音效分类
可以在SFXCategory枚举中添加新的分类：
```csharp
public enum SFXCategory
{
    UI,
    Gameplay, 
    Ambient,
    Music,
    Voice,
    Special    // 新增分类
}
```

### 音效池化
对于频繁播放的音效，可以考虑实现音效池化来提高性能。

### 3D音效支持
可以扩展SFXManager支持3D空间音效播放。
