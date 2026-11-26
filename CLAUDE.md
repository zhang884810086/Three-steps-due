# 三步棋 - 技术文档索引

> **三步棋** 是一个技巧驱动的单机游戏。玩家通过直线运动、拐弯、收集光点和结清债务来获得分数。项目采用模块化架构，规则核心独立于 Unity，便于验证和跨平台使用。

## 快速导航

### 🎮 玩家与开发者入门
- **[README.md](README.md)** — 项目概述、快速开始、构建说明
- **[CONTRIBUTING.md](CONTRIBUTING.md)** — 贡献指南、编码规范、提交流程
- **[CHANGELOG.md](CHANGELOG.md)** — 版本历史、功能变更、破坏性变更

### 📐 架构与设计
- **[Docs/Architecture/整体架构.md](Docs/Architecture/整体架构.md)** — 系统架构、模块依赖、分层设计
- **[Docs/Architecture/Core设计.md](Docs/Architecture/Core设计.md)** — 规则引擎设计、确定性、状态管理
- **[Docs/Architecture/模块依赖.md](Docs/Architecture/模块依赖.md)** — 完整的模块依赖图和通信约定

### 🎯 游戏设计
- **[Docs/Design/游戏规则.md](Docs/Design/游戏规则.md)** — 完整的可执行规则说明
- **[Docs/Design/地图.md](Docs/Design/地图.md)** — 正式地图库（10 张地图）
- **[Docs/Design/平衡性指标.md](Docs/Design/平衡性指标.md)** — 玩法参数、平衡性指标、调整历史

### 💻 API 文档
- **[Docs/API/规则引擎API.md](Docs/API/规则引擎API.md)** — GameEngine API、状态结构、规则接口
- **[Docs/API/会话API.md](Docs/API/会话API.md)** — GameSession、存档、回放 API
- **[Docs/API/存档格式.md](Docs/API/存档格式.md)** — JSON 存档结构、数据格式规范

### 🛠️ 开发指南
- **[Docs/Development/本地构建.md](Docs/Development/本地构建.md)** — 环境配置、编译、本地开发流程
- **[Docs/Development/测试指南.md](Docs/Development/测试指南.md)** — 单元测试、集成测试、仿真
- **[Docs/Development/调试技巧.md](Docs/Development/调试技巧.md)** — 常见问题、调试方法、性能分析

### 🚀 发行与部署
- **[Docs/Release/发行清单.md](Docs/Release/发行清单.md)** — 发行前检查、版本管理、质量保证
- **[Docs/Release/Steam指南.md](Docs/Release/Steam指南.md)** — Steam 平台特定配置、上架流程

---

## 项目结构

```
三步棋/
├── Core/                       # 规则引擎（独立子项目）
├── Unity/                      # 主工程（Unity 2022.3.62f3c1）
├── Tools/                      # 开发脚本与工具
│   ├── Platform/              # 多平台构建脚本
│   ├── Simulation/            # 仿真工具
│   └── Documentation/         # 文档生成脚本
├── Docs/                       # 技术文档
│   ├── Architecture/          # 架构设计文档
│   ├── Design/                # 游戏设计文档
│   ├── API/                   # API 文档
│   ├── Development/           # 开发指南
│   └── Release/               # 发行指南
├── Archive/                    # 历史资料与原型
├── Builds/                     # 构建产物
└── TestResults/               # 测试输出
```

---

## 核心模块

### 规则核心 (Core)
独立的 C# 程序集，禁止引用 Unity。

**关键组件**：
- `GameEngine.cs` — 唯一的规则结算入口
- `Models.cs` — 状态结构定义
- `Pcg32.cs` — 无偏随机数生成器
- `StateAudit.cs` — 状态验证与审计
- `MapValidator.cs` — 地图验证规则

**验证**：
- 31 项 EditMode 测试
- 160 局仿真验证（4 种策略）

### 应用层 (Application)
会话管理、存档、续局、回放。

**关键类**：
- `GameSession.cs` — 单局会话管理
- `MapCatalog.cs` — 地图池管理
- `Contracts.cs` — 公共接口

### 表现层 (Presentation)
UI、输入、反馈、棋盘渲染。

**关键类**：
- `GamePresenter.cs` — 游戏逻辑呈现
- `GameInput.cs` — 输入处理
- `BoardView.cs` — 棋盘渲染
- `FeedbackPlayer.cs` — 音频反馈

### 基础设施 (Infrastructure)
文件存储、内容加载、原子化操作。

**关键特性**：
- 独占锁、临时文件、校验和、备份机制
- JSON 序列化与反序列化

### 平台 (Platform)
本地和 Steam 平台适配。

---

## 常见任务

### 运行游戏
```bash
# 方式1: Unity 编辑器
Open Unity/Assets/SanBuQi/Scenes/Boot.unity → Play

# 方式2: 已构建版本
./Builds/Windows/SanBuQi.exe
```

### 运行测试
```bash
# 单元测试（EditMode）
cd Unity && dotnet test

# 仿真验证
./Tools/Simulation/Run.ps1 -Seeds 4 -Steps 2000

# 完整验证
./Tools/Verify.ps1
```

### 构建
```bash
# Windows 本地版
just build-windows

# Steam 版本
just build-steam

# 多平台
just build
```

### 文档生成
```bash
# 从 JSON 生成地图文档
./Tools/Documentation/ExportMapDocs.ps1
```

### 版本更新
```bash
# 更新版本号
just version-bump minor
```

---

## 设计原则

1. **规则独立** — Core 独立于 Unity，便于版本管理和跨平台使用
2. **确定性** — 相同输入序列产生相同结果，支持完整回放
3. **模块化** — 清晰的依赖关系，每个模块职责明确
4. **可验证** — 完整的单元测试 + 仿真验证
5. **原子化** — 文件操作具有原子性，支持异常恢复

---

## 关键文件

| 文件 | 用途 |
|------|------|
| `version.json` | 版本号管理 |
| `build-config.json` | 多平台构建配置 |
| `Justfile` | 统一命令入口 |
| `Unity/Assets/SanBuQi/Content/catalog.json` | 启用地图列表 |
| `Unity/Assets/SanBuQi/Content/Maps/map-*.json` | 地图数据 |

---

## 联系与支持

- **Bug 报告** — 查看 [漏洞记录.md](漏洞记录.md)
- **功能请求** — 见 [CONTRIBUTING.md](CONTRIBUTING.md)
- **技术问题** — 查阅 [Docs/Development/](Docs/Development/)

---

**最后更新**：2026-11-19
