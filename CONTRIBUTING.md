# 贡献指南

感谢您对三步棋的贡献！本指南帮助您快速上手项目并遵循约定。

开发前请遵守 [AGENTS.md](AGENTS.md) 中的防手搓规则。

## 快速开始

### 1. 本地环境配置

**系统要求**：
- Windows 10+（当前可玩和可构建的平台）
- Unity 2022.3.62f3c1
- PowerShell 7+（仿真、验证和地图文档脚本）
- Git

仿真使用 Unity 编辑器自带的 Mono，不要求单独安装 .NET SDK。仓库里没有可供 `dotnet test` 的 Core 工程。

**环境准备**：
```bash
# 克隆项目
git clone <repository-url>
cd 三步棋

# 安装依赖（如需要）
# macOS/Linux: brew install just (或从 https://github.com/casey/just 下载)
# Windows: choco install just (或从源码编译)

# 验证环境
just --version
dotnet --version
```

### 2. 打开项目

**Unity 编辑器**：
```bash
# 使用 Unity Hub 打开 Unity 目录
Unity Hub → Open → Unity/ 目录 → 选择编辑器 2022.3.62f3c1
```

**首次打开**：
```
编辑器菜单 → 三步棋 → 初始化工程
```

### 3. 运行测试

在 Unity 里打开 `Window → General → Test Runner`，分别运行 EditMode 和 PlayMode。当前是 65 项 EditMode（含 5 个 TestCase）、8 项 PlayMode。

装有 Unity 2022.3.62f3c1 时，在仓库根目录执行：

```powershell
./Tools/Verify.ps1 -SkipBuild
./Tools/Verify.ps1
just test
just verify
```

`just test` 就是 `Verify.ps1 -SkipBuild`。`just verify` 在测试通过后构建 Windows 本地版。

---

## 开发流程

### 分支模型

**默认分支**是 `master`。远程 `origin/HEAD` 也指向 `master`。仓库里没有 `main` 或 `develop`。

**特性分支**从 `master` 切出：

```bash
git checkout master
git checkout -b feature/功能名
```

### 提交规范

**提交信息格式**：
```
<type>: <subject>

<body>

<footer>
```

**Type 列表**：
- `feat` — 新功能
- `fix` — Bug 修复
- `docs` — 文档更新
- `style` — 代码风格（不影响逻辑）
- `refactor` — 代码重构
- `test` — 测试相关
- `chore` — 构建、依赖更新
- `perf` — 性能优化

**示例**：
```
feat: 添加排行榜系统

- 实现本地高分存储
- 支持按游戏模式筛选
- 添加排名展示 UI

Fixes #123
Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>
```

### Pull Request 流程

1. **创建分支** — 从 `master` 切出
2. **开发并测试** — 用 Unity Test Runner 或 `Tools/Verify.ps1`
3. **提交 PR** — 目标分支是 `master`
4. **代码审查** — 至少 1 个核心成员批准
5. **检查** — 规则变更需要能看出差异的测试
6. **合并** — 合回 `master`

**PR 模板**：
```markdown
## 描述
简要说明本次变更的目的和内容。

## 变更类型
- [ ] 新功能
- [ ] Bug 修复
- [ ] 文档更新
- [ ] 性能优化

## 关键变更
- 变更 1
- 变更 2

## 测试覆盖
- [ ] 单元测试已添加
- [ ] 集成测试已通过
- [ ] 仿真验证已完成

## 相关 Issue
Fixes #123
```

---

## 编码规范

### C# 代码风格

**命名约定**（与现有 Runtime 代码一致）：
- 类、接口、方法、属性和常量 → `PascalCase`，例如 `SecondRowAfter`
- 参数、本地变量和私有字段 → `camelCase`，例如 `catalog`、`secondQueue`
- 不使用下划线前缀，也不把常量写成全大写蛇形

**示例**：
```csharp
public static class GameEngine
{
    public static StepResult Step(GameState input, GameCommand command)
    {
        GameState state = input.Copy();
        // ...
        return new StepResult(state, true, "", events);
    }
}
```

### 文件组织

**单一职责** — 一个文件对应一个类/接口  
**命名** — 文件名与类名一致  
**注释** — 仅在必要时说明"为什么"，不说明"做什么"  

### 测试要求

**测试覆盖**：
- 新功能需附带单元测试
- 关键路径覆盖率 > 80%
- 所有 Bug 修复需附带回归测试

**测试命名**：
```csharp
[Test]
public void StraightLineFreezesDebt()
{
    GameState state = GameEngine.CreateGame(map, new Rules(), 1);
    StepResult result = GameEngine.Step(state, GameCommand.Right);
    Assert.IsTrue(result.Accepted);
}
```

---

## 版本管理

### 版本号方案

遵循 Semantic Versioning：`MAJOR.MINOR.PATCH[-LABEL]`

- `MAJOR` — 破坏性变更
- `MINOR` — 新功能（向后兼容）
- `PATCH` — Bug 修复（向后兼容）
- `LABEL` — alpha/beta/rc 等预发行标记

**示例**：
- `1.0.0` — 正式发行
- `1.0.1` — 小 Bug 修复
- `1.1.0` — 新功能
- `2.0.0` — 大版本升级
- `1.1.0-beta1` — 测试版本

### 版本更新流程

```bash
# 查看当前版本
cat version.json

# 更新版本
just version-bump patch     # 1.0.0 → 1.0.1
just version-bump minor     # 1.0.0 → 1.1.0
just version-bump major     # 1.0.0 → 2.0.0

# 添加预发行标记
just version-bump beta      # 1.0.0 → 1.0.0-beta1
```

---

## 文档

### 文档位置

- **架构** — `Docs/Architecture/`
- **游戏设计** — `Docs/Design/`
- **API** — `Docs/API/`
- **开发指南** — `Docs/Development/`
- **发行指南** — `Docs/Release/`

### 文档规范

**Markdown 格式**：
- 标题层级清晰（# → ##）
- 代码块指定语言（```csharp）
- 链接使用相对路径
- 图表使用 Mermaid 或 ASCII

**示例**：
```markdown
## 游戏状态

游戏通过状态机管理不同阶段。

```mermaid
stateDiagram-v2
    [*] --> Menu
    Menu --> Playing
    Playing --> GameOver
    GameOver --> Menu
```

### 更新指南

**何时更新文档**：
- ✓ 功能设计变更
- ✓ API 签名变更
- ✓ 架构调整
- ✓ 新增的重要特性

**何时无需更新**：
- ✗ 内部变量重命名（无外部影响）
- ✗ 简单的性能优化
- ✗ 依赖库升级（无 API 变化）

---

## 常见问题

### Q: 如何调试规则引擎？

**A**: 查看 [Docs/Development/调试技巧.md](Docs/Development/调试技巧.md)

### Q: 如何添加新地图？

**A**: 
1. 在 `Unity/Assets/SanBuQi/Content/Maps/` 增加 JSON，或用编辑器菜单里的内部地图编辑器
2. 正式图须通过 `MapValidator`：21×21、唯一起点 (11,11)、空地连通、至少七格直线
3. 把 id 写入 `catalog.json`。标准图不要写 `difficulty`，困难图写 `"hard"`
4. 运行 `./Tools/ExportMapDocs.ps1` 或 `just docs-generate` 更新根目录 `地图.md`

### Q: 如何跨平台测试？

**A**: 
已核对的 Windows 构建是编辑器菜单 `三步棋 → 构建 Windows 本地版`，以及 `Tools/Verify.ps1` 里的 `SanBuQi.Editor.ProjectTools.BuildLocal`。工程目录是 `Unity/`。

`just build-windows` 调用的 `Tools/Platform/windows.ps1` 把仓库根目录当作 Unity 工程。Steam 构建要先设置 `SANBUQI_STEAM_APP_ID`，再走 `ProjectTools.BuildSteam`。`build-config.json` 里的 macOS 和 Linux 仍是未启用的预留项。

### Q: 如何报告 Bug？

**A**: 
1. 检查 [漏洞记录.md](漏洞记录.md) 是否已知
2. 在 GitHub Issues 中创建 Bug 报告
3. 包含复现步骤、期望行为和实际行为

---

## 审查标准

PR 合并前需满足：

- [ ] **代码质量** — 遵循编码规范
- [ ] **测试覆盖** — 新代码有测试
- [ ] **文档更新** — 相关文档已更新
- [ ] **CI 通过** — 所有自动检查通过
- [ ] **向后兼容** — 无破坏性变更（非 MAJOR 版本）

---

## 资源

- **项目主页** — [README.md](README.md)
- **技术索引** — [CLAUDE.md](CLAUDE.md)
- **变更日志** — [CHANGELOG.md](CHANGELOG.md)
- **API 文档** — [Docs/API/](Docs/API/)
- **开发指南** — [Docs/Development/](Docs/Development/)

---

## 行为准则

本项目遵循 Contributor Covenant 行为准则。参与贡献即表示您同意遵守本准则。

---

感谢您的贡献！
