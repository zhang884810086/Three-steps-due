# 三步棋

Windows / Unity 二维单机游戏。主菜单可选标准、困难、极限。每次开始或重开一局，只从该难度的地图池等概率随机选图，允许连续重复。标准池 10 张，困难和极限共用 3 张。续局和回放恢复原地图。

## 打开与运行

使用 Unity Hub 打开 `Unity` 文件夹。当前已验证编辑器为 **2022.3.62f3c1**。打开 `Assets/SanBuQi/Scenes/Boot.unity`，点击 Play。菜单提供开始游戏、继续游戏、回放库、排行榜、外观、设置和玩法说明。困难和极限的成绩进入排行榜，标准局不进入。

Windows 构建位于 `Builds/Windows/SanBuQi.exe`。编辑器菜单 `三步棋 → 构建 Windows 本地版`、`just build` 和 `Tools/Platform/windows.ps1` 都调用 `ProjectTools.BuildLocal`。首次导入后，可执行 `三步棋 → 初始化工程` 恢复构建设置、场景和内容副本。播放器版本读仓库根目录的 `version.json`。

菜单支持鼠标，也可用方向键选择、Enter 确认、Esc 返回。对局中用方向键或 WASD 移动，空格清空箭头，Esc 暂停。设置中可调整音量、反馈强度、窗口模式并重绑定主按键。方向键始终保留。一次按下产生一步。

## 工程入口

- [架构与修改约定](Docs/Architecture/制作框架.md) 说明模块归属、依赖和修改流程。
- [游戏规则](游戏规则.md) 是当前可执行规则说明。
- [玩法审查](Docs/Design/玩法审查.md) 记录兼容基线与待试玩验证的设计问题。
- [制作与验证](Docs/Production/制作与验证.md) 记录构建、测试、环境差异和发行依赖。
- [地图](地图.md) 由正式 JSON 数据生成。

## 测试与仿真

Unity Test Runner 的 EditMode 套件覆盖规则、确定性、地图池、续局、回放和存储恢复。

仿真直接编译生产 Core、Application 和 Infrastructure 的源文件，使用 Unity 自带 Mono，无需另外安装 .NET SDK。先完成 Unity 包导入，再在项目根目录执行。

```powershell
./Tools/Simulation/Run.ps1 -Seeds 4 -Steps 2000
./Tools/Verify.ps1
./Tools/ExportMapDocs.ps1
```

`Run.ps1` 可用 `-UnityEditor` 指定编辑器的 `Editor` 目录。测试及仿真输出放在 `TestResults`。

## 数据与版本控制

地图源数据在 `Unity/Assets/SanBuQi/Content`。`catalog.json` 启用 13 张。构建前校验并生成 StreamingAssets 副本。存档在 `%USERPROFILE%/AppData/LocalLow/SanBuQi/三步棋/Accounts/<账号>/`，本地账号为 `local`。账号目录里有对局、最多 30 条的回放库、成绩、本地榜和 Steam 榜缓存。设备设置单独存入 `Device`。

版本控制包含源码、配置、场景、资源、`.meta`、依赖锁和嵌入式 Steamworks.NET 包。Library、构建产物、本机工具及测试日志被忽略。历史推演保存在 `Archive/Prototype`。
