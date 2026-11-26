# Core 子项目说明

Core 是三步棋的规则引擎，是一个独立的 C# 项目，禁止引用 Unity。

## 项目信息

**项目类型**：C# 类库 (.NET 6.0+)  
**主要职责**：游戏规则计算、状态管理、验证  
**依赖约束**：无 Unity 依赖  
**测试框架**：NUnit + OpenCover  

## 目录结构

```
Core/
├── SanBuQi.Core.csproj       # 项目文件
├── src/
│   ├── GameEngine.cs         # 唯一规则结算入口
│   ├── Models.cs             # 游戏状态结构
│   ├── Pcg32.cs              # 随机数生成器
│   ├── StateAudit.cs         # 状态验证
│   ├── MapValidator.cs       # 地图验证
│   └── ... (其他模块)
├── tests/
│   ├── SanBuQi.Core.Tests.csproj
│   ├── GameEngineTests.cs
│   ├── MapValidatorTests.cs
│   └── ... (31 项测试)
├── README.md                 # 项目说明（本文件）
├── version.json              # 版本信息
└── .gitignore
```

## 快速开始

### 构建

```bash
cd Core
dotnet build

# 发布版本
dotnet build -c Release
```

### 测试

```bash
cd Core
dotnet test

# 生成覆盖率报告
dotnet test /p:CollectCoverage=true
```

### 使用

```csharp
// 引用 Core
using SanBuQi.Core;

// 创建引擎
var engine = new GameEngine();

// 初始化状态
var state = new GameState { /* ... */ };

// 执行一步
var newState = engine.ExecuteStep(state, PlayerCommand.MoveUp);
```

## API 概览

### GameEngine

```csharp
public class GameEngine
{
    public GameState ExecuteStep(GameState state, PlayerCommand command);
}
```

完整 API 文档：[Docs/API/规则引擎API.md](../../Docs/API/规则引擎API.md)

### 关键类

| 类 | 用途 |
|------|------|
| `GameEngine` | 规则结算引擎 |
| `GameState` | 游戏状态 |
| `GameMap` | 地图数据 |
| `Pcg32` | 随机数生成 |
| `StateAudit` | 状态验证 |
| `MapValidator` | 地图验证 |

## 设计原则

### 1. 纯函数式

```csharp
// ✓ 正确：无副作用，返回新对象
var newState = engine.ExecuteStep(currentState, command);

// ✗ 错误：修改输入对象
currentState.Position = newPosition;
```

### 2. 确定性

```csharp
// 同种子 → 同结果
var engine = new GameEngine();
var seed1 = new Pcg32(12345);
var seed2 = new Pcg32(12345);

// seed1 和 seed2 产生完全相同的随机序列
```

### 3. 不依赖 Unity

```csharp
// ✗ 禁止
using UnityEngine;
public Vector3 position;

// ✓ 使用 System
public Vector2Int position;
```

## 测试覆盖

### 31 项测试

- 规则结算 (12 项)
- 债务系统 (5 项)
- 随机数生成 (3 项)
- 地图验证 (4 项)
- 状态审计 (4 项)
- 回放验证 (3 项)

### 运行测试

```bash
# 所有测试
dotnet test

# 特定类别
dotnet test --filter "Category=GameEngine"

# 详细输出
dotnet test --verbosity detailed

# 覆盖率报告
dotnet test /p:CollectCoverage=true /p:CoverageFormat=opencover
```

## 版本管理

### Core 版本 vs 项目版本

Core 有独立的版本号，用于追踪规则引擎的变更：

```
Core/version.json:
{
  "major": 1,
  "minor": 0,
  "patch": 0
}

项目根目录/version.json:
{
  "major": 1,
  "minor": 0,
  "patch": 1    # 这可能包含只影响 UI 的改变
}
```

### 版本兼容性

- **MAJOR** 变更：规则逻辑改变（影响回放）
- **MINOR** 变更：新增规则（向后兼容）
- **PATCH** 变更：修复 bug（无外部影响）

## 独立使用

Core 可以独立于 Unity 使用：

```bash
# 编译为独立库
cd Core
dotnet build -c Release -o bin/Release/net6.0

# 输出: bin/Release/net6.0/SanBuQi.Core.dll

# 在其他项目中引用
dotnet add reference ../Core/SanBuQi.Core.csproj
```

### 用途

1. **仿真工具**：独立验证游戏规则
2. **AI 训练**：用于强化学习
3. **其他平台**：Mono、.NET Framework
4. **跨平台版本**：Web（WebAssembly）

## 性能

### 性能指标

| 操作 | 耗时 | 说明 |
|------|------|------|
| ExecuteStep | < 1ms | 单步计算 |
| ValidateState | < 0.1ms | 状态检查 |
| ValidateMap | ~ 1ms | 地图验证（一次性） |
| Pcg32.Next | < 0.01ms | 随机数生成 |

### 优化建议

```csharp
// 缓存验证结果
private Dictionary<int, bool> _mapCache = new();

public bool IsMapValid(GameMap map)
{
    if (_mapCache.TryGetValue(map.Id, out var result))
        return result;
    
    result = MapValidator.ValidateMap(map);
    _mapCache[map.Id] = result;
    return result;
}
```

## 开发指南

### 添加新规则

1. **编写测试**（TDD）
   ```csharp
   [Test]
   public void NewRule_WhenX_ResultsY()
   {
       // Arrange
       var state = new GameState { /* ... */ };
       
       // Act
       var result = engine.ExecuteStep(state, command);
       
       // Assert
       Assert.That(result.Property, Is.EqualTo(expected));
   }
   ```

2. **实现规则**
   ```csharp
   public void ApplyNewRule(GameState state)
   {
       // 实现规则
   }
   ```

3. **集成到 ExecuteStep**
   ```csharp
   public GameState ExecuteStep(GameState state, PlayerCommand command)
   {
       // ... 现有逻辑
       ApplyNewRule(state);
       // ...
   }
   ```

4. **验证**
   ```bash
   dotnet test
   ```

## 常见问题

### Q: 如何跨平台使用 Core？

**A**: Core 是 .NET Standard 项目，可编译为：
- .NET 6.0（默认）
- .NET Framework 4.7.2
- Mono 2021.1+

```xml
<!-- SanBuQi.Core.csproj -->
<TargetFramework>net6.0</TargetFramework>
<!-- 改为 -->
<TargetFrameworks>net6.0;net472;net6.0</TargetFrameworks>
```

### Q: 如何调试 Core？

**A**: 使用 Visual Studio 或 VS Code 调试：
```bash
# 启用调试符号
dotnet build -c Debug

# 使用调试器
dotnet test --no-build -c Debug
```

### Q: 能否使用 Core 进行网络联机？

**A**: 可以。Core 支持任何输入序列重放，适合：
- 客户端/服务器同步
- 回合制游戏验证
- AI 对战

## 链接

- [规则引擎 API](../../Docs/API/规则引擎API.md)
- [Core 设计](../../Docs/Architecture/Core设计.md)
- [模块依赖](../../Docs/Architecture/模块依赖.md)

---

**最后更新**：2026-11-19
