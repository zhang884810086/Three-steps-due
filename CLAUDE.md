# 三步棋 - 技术文档索引

> **三步棋** 是一个技巧驱动的单机游戏。玩家用四方向移动、拐弯、收集光点和结清方向队列来得分。规则在 Unity 程序集 `SanBuQi.Core` 中，源文件不引用 Unity 引擎。

开发前须遵守 [AGENTS.md](AGENTS.md) 中的防手搓规则。

## 快速导航

### 玩家与开发者入门
- **[README.md](README.md)** — 打开工程、运行和数据位置
- **[游戏规则.md](游戏规则.md)** — 当前可执行规则
- **[地图.md](地图.md)** — 由启用地图 JSON 生成的 13 张图
- **[CONTRIBUTING.md](CONTRIBUTING.md)** — 贡献约定。默认分支是 `master`
- **[CHANGELOG.md](CHANGELOG.md)** — 版本记录。`version.json` 仍是 1.0.0

### 架构与设计
- **[Docs/Architecture/制作框架.md](Docs/Architecture/制作框架.md)** — 模块归属、依赖和修改约定
- **[Docs/Architecture/整体架构.md](Docs/Architecture/整体架构.md)** — 分层和目录
- **[Docs/Architecture/Core设计.md](Docs/Architecture/Core设计.md)** — `GameEngine.Step`、确定性和难度参数
- **[Docs/Architecture/模块依赖.md](Docs/Architecture/模块依赖.md)** — 程序集依赖

### 游戏设计
- **[Docs/Design/游戏规则.md](Docs/Design/游戏规则.md)** — 与根目录规则一致的机制摘要
- **[Docs/Design/玩法审查.md](Docs/Design/玩法审查.md)** — 已记录的 160 局范围，以及它和现行仿真脚本的差别
- **[Docs/Design/平衡性指标.md](Docs/Design/平衡性指标.md)** — 三套规则的现行参数
- **[Docs/Design/排行榜制作计划.md](Docs/Design/排行榜制作计划.md)** — 排行榜方案；已落地部分以代码为准

### API
- **[Docs/API/规则引擎API.md](Docs/API/规则引擎API.md)** — `GameEngine`、`GameState`、`Rules`
- **[Docs/API/会话API.md](Docs/API/会话API.md)** — `GameSession`、回放库、排行榜
- **[Docs/API/存档格式.md](Docs/API/存档格式.md)** — 信封、账号文件和摘要范围

### 开发与发行
- **[Docs/Development/本地构建.md](Docs/Development/本地构建.md)**
- **[Docs/Development/测试指南.md](Docs/Development/测试指南.md)**
- **[Docs/Development/调试技巧.md](Docs/Development/调试技巧.md)**
- **[Docs/Production/制作与验证.md](Docs/Production/制作与验证.md)**
- **[Docs/Release/发行清单.md](Docs/Release/发行清单.md)**
- **[Docs/Release/Steam指南.md](Docs/Release/Steam指南.md)**

没有 `Docs/Design/地图.md`。地图文档在仓库根目录 `地图.md`。

---

## 项目结构

```
三步棋/
├── Core/README.md              # 说明。规则源码不在这里
├── Unity/                      # Unity 2022.3.62f3c1
│   └── Assets/SanBuQi/
│       ├── Runtime/Core/       # SanBuQi.Core
│       ├── Runtime/Application/
│       ├── Runtime/Presentation/
│       ├── Runtime/Infrastructure/
│       ├── Runtime/Platform/
│       ├── Content/            # 地图、catalog、rules 的编辑入口
│       └── Tests/
├── Tools/
│   ├── ExportMapDocs.ps1       # 生成根目录 地图.md
│   ├── Simulation/             # 仿真
│   ├── Platform/               # 平台构建脚本
│   └── WeeklyRanks/            # 周榜本机服务
├── Docs/
├── Archive/                    # 历史推演，不代表现行规则
├── 游戏规则.md
└── 地图.md
```

没有 `Tools/Documentation/`。没有 `Core/SanBuQi.Core.csproj`。

## 规则代码

入口是 `GameEngine.Step(GameState, GameCommand)`。命令是上、下、左、右和结清。`GameEngine` 是静态类。

同目录还有 `GameRules.cs`（标准、困难、极限）、`Models.cs`、`Pcg32.cs`、`StateAudit.cs`、`MapValidator.cs`。

EditMode 现有 65 项测试（含 5 个 TestCase），PlayMode 8 项。仿真脚本会跑 catalog 中的每张图；文档里的 160 局是早先十张标准图的记录，不是这次 13 张图的重跑。

## 常见任务

在 Unity Hub 中打开 `Unity`，场景 `Assets/SanBuQi/Scenes/Boot.unity`。已构建的 Windows 玩家文件是 `Builds/Windows/SanBuQi.exe`。编辑器菜单 `三步棋 → 构建 Windows 本地版` 调用 `SanBuQi.Editor.ProjectTools.BuildLocal`。`Tools/Verify.ps1` 用同一入口做测试和构建，工程路径是 `Unity/`。

```powershell
./Tools/Simulation/Run.ps1 -Seeds 4 -Steps 2000
./Tools/Verify.ps1
./Tools/ExportMapDocs.ps1
```

仿真和完整验证都需要本机的 Unity 2022.3.62f3c1。仿真还要先完成包导入。没有可供 `dotnet test` 使用的测试 csproj。

`just test` 运行 `Tools/Verify.ps1 -SkipBuild`。`just verify` 运行完整的 `Tools/Verify.ps1`（测试通过后构建 Windows 本地版）。`just build` 与 `just build-windows` 运行 `Tools/Platform/windows.ps1`，调用 `ProjectTools.BuildLocal`。`just build-steam` 调用 `ProjectTools.BuildSteam`。`just docs-generate` 运行 `Tools/ExportMapDocs.ps1`。`version-bump` 只改根目录 `version.json`，参数可以是 `major`、`minor`、`patch`、`alpha`、`beta`、`rc`。播放器版本在初始化和构建时从这份文件读取。

## 关键文件

| 文件 | 用途 |
| --- | --- |
| `version.json` | 仍为 1.0.0，构建号 20261119 |
| `Unity/Assets/SanBuQi/Content/catalog.json` | 13 个启用 ID |
| `Unity/Assets/SanBuQi/Content/rules.json` | 标准规则 |
| `Unity/Assets/SanBuQi/Runtime/Core/GameRules.cs` | 困难和极限 |
| `Unity/Assets/SanBuQi/StreamingAssets/Config/difficulties.json` | 困难模式的配置说明。菜单正文在 `UiText` |

默认 Git 分支是 `master`。

历史推演在 `Archive/Prototype`，其中的十张图和旧实验不要当成现行说明。
