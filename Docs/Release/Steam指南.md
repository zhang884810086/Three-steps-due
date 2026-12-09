# Steam 平台指南

三步棋在 Steam 平台上架的完整指南。

## 前置条件

### Steamworks 账户
- [ ] 拥有 Steamworks 开发者账户（需支付 $100 手续费）
- [ ] 已确认公司/个人身份信息
- [ ] 有权访问 Steamworks 后台

### 应用 ID
- [ ] 获得 Steam App ID（在 Steamworks 中申请）
- [ ] 设置环境变量：`SANBUQI_STEAM_APP_ID=<your-app-id>`

### 商店资料
- [ ] 游戏名称、描述
- [ ] 宣传图片、截图
- [ ] 游戏预告片（可选）

## Steamworks 配置

### 1. 应用配置

在 Steamworks 后台 → 应用 → 应用设置：

```
基本信息:
- 应用名称：三步棋
- 应用类型：游戏
- 类别：休闲、益智
- 标签：独立游戏、单机、竞速
```

### 2. 平台和发行

```
目标平台:
- [x] Windows
- [ ] macOS（预留）
- [ ] Linux（预留）

发行日期: 2026-12-01（示例）
首次发行国家: 中国
```

### 3. 内容描述

```
描述:
三步棋是一个技巧驱动的单机游戏。玩家通过精准的直线移动、
合理的拐弯规划、智能的光点收集和适时的债务结清来获得高分。

特性:
- 13 张地图：10 张标准，3 张困难（极限共用这 3 张）
- 确定性回放系统
- 本地和云端存档
- 按键自定义
- 无微交易、无广告
```

### 4. 分级信息

```
ESRB: E (Everyone) - 无暴力、无不当内容
PEGI: 3 - 通用内容
CSB: EXEMPT - 没有需要分级的内容
```

## 构建与上传

### 生成 Steam 构建

与代码入口一致的做法：设置 `SANBUQI_STEAM_APP_ID` 后，由 Unity 调用 `SanBuQi.Editor.ProjectTools.BuildSteam`。工程目录是 `Unity/`。

`just build-steam` 运行 `Tools/Platform/steam.ps1`。该脚本把仓库根目录当作 `-projectPath`，并用 `-buildWindows64Player`，和 `BuildSteam` 不是同一条命令。它会在输出目录写 `steam_appid.txt`。

```powershell
$env:SANBUQI_STEAM_APP_ID = "实际的 App ID"
# 再在 Unity 批处理中执行 SanBuQi.Editor.ProjectTools.BuildSteam
# 约定输出目录见 build-config.json：Builds/Steam/SanBuQi.exe
```

### 使用 Steamworks 工具上传

```bash
# 1. 下载 Steamworks SDK
# https://partner.steamgames.com/

# 2. 使用 SteamPipe 上传
sdk_path=steamcmd

# Windows
${sdk_path}\steamcmd.exe `
  +login ${STEAM_USERNAME} ${STEAM_PASSWORD} `
  +run_app_build_http build_config.vdf `
  +quit

# macOS/Linux
${sdk_path}/steamcmd.sh \
  +login ${STEAM_USERNAME} ${STEAM_PASSWORD} \
  +run_app_build build_config.vdf \
  +quit
```

### build_config.vdf 示例

```vdf
"AppBuild"
{
  "AppID" "YOUR_APP_ID"
  "Desc" "Build 20261120 - Initial Release"
  "BuildOutput" ".\output\"
  "ContentRoot" ".\Builds\Steam\"
  "SetLive" "preview"
  
  "Depots"
  {
    "YOUR_DEPOT_ID"
    {
      "ContentRoot" ".\Builds\Steam\"
      "FileMapping"
      {
        "localpath" "SanBuQi.exe"
        "depotpath" "SanBuQi.exe"
        "recursive" "1"
      }
    }
  }
}
```

## 发行流程

### 步骤 1: 准备审查

在 Steamworks 后台：

- [ ] 完成所有必填字段
- [ ] 上传所有必要的图片
- [ ] 设置分级信息
- [ ] 配置 DLC（如有）

### 步骤 2: 提交审核

```
应用管理 → 发行 → 提交以供审核
```

**审核清单**：
- [ ] 游戏能正常运行
- [ ] 无崩溃或严重 Bug
- [ ] 遵守 Steam 政策
- [ ] 商店页面完整

### 步骤 3: 等待批准

- **审核时间**：通常 3-10 天
- **反馈**：通过邮件接收
- **修改**：如需修改，更新后重新提交

### 步骤 4: 预上架

```
应用管理 → 发行 → 设置发行日期
```

- 选择发行日期
- 在社交媒体宣传
- 邀请媒体和 YouTuber

### 步骤 5: 正式发行

```
发行日期当天自动上架
```

## Steam 功能集成

`SteamPlatform` 实现 `IPlatformServices`。成就 id 在 `Achievements.cs`，例如 `sbq_light`、`sbq_hard`、`sbq_extreme`。游戏只解锁后台已经建好的 API Name，不会自己创建成就。`SetAchievement` 写在本机，`StoreStats` 才通知 Steam。

排行榜不是一张全球总分榜。困难和极限、每张困难地图、三块指标各自一块，名字是 `sbq_{mode}_{mapId}_{board}`。`board` 为 `score`、`steps` 或 `window`。上传用 KeepBest，只在新最佳时调用。下载当前这块榜的前 100 名。回放留在本地 `leaderboards.json`，不写进 Steam 榜的详情。

客户端没有实现 Steam Remote Storage。跨设备要靠 Steam 后台的 Auto-Cloud，同步哪些账号文件见 [制作与验证](../Production/制作与验证.md)。`SteamPlatform` 的注释写明刷新榜时不重写 Steam 云文件。

## 更新与维护

### 发布补丁

```bash
# 1. 修复 Bug 或添加功能
# 2. 更新版本号
just version-bump patch

# 3. 用 ProjectTools.BuildSteam 构建。不要把 just build-steam 当成已经核对过的入口

# 4. 使用 SteamPipe 上传
# ... (同上)
```

### 版本发布说明

在 Steamworks 中添加：

```markdown
## v1.0.1 - Bug Fixes

### Fixed
- 修复特定地图的崩溃
- 改进回放兼容性

### Improved
- 性能优化
- UI 改进

### Known Issues
- 某些旧存档可能不兼容（推荐重新开始）
```

## 营销与推广

### 社交媒体

- **Steam 社区**：创建讨论区、发布截图
- **Twitter/X**：分享游戏更新
- **Reddit**：在 r/IndieGaming 等社区推广
- **YouTube**：邀请游戏主播

### 媒体关系

- 发送新闻稿到游戏媒体
- 邀请记者试玩
- 提供免费激活码

## 监控与分析

### Steam 数据

在 Steamworks 后台查看：

- **销售数据**：销量、收入
- **玩家数据**：在线人数、游戏时长
- **评价**：玩家评分、评论

### 快速访问 URL

```
应用页面: https://steampowered.com/app/<APP_ID>
社区: https://steamcommunity.com/app/<APP_ID>
统计: https://steamspy.com/app/<APP_ID>
```

## 常见问题

### Q: 审核被拒绝怎么办？

**A**: 检查拒绝理由，修正后重新提交。常见原因：
- 存在严重 Bug
- 违反 Steam 内容政策
- 商店页面信息不完整

### Q: 如何处理玩家反馈？

**A**: 
1. 在 Steam 社区中回应
2. 记录建议和 Bug
3. 在下一个版本中修复/实现

### Q: 支持其他语言吗？

**A**: 目前仅中文。未来可添加：
- 英文
- 日文
- 韩文
- 欧洲语言

### Q: 游戏定价多少？

**A**: 建议参考类似游戏：
- 极简游戏：$0.99-4.99
- 标准独立游戏：$4.99-9.99
- 预留决策权给项目方

## 相关链接

- **Steamworks 文档**：https://partner.steamgames.com/doc
- **Steam 政策**：https://steampowered.com/about/policies/
- **SteamPipe**：https://partner.steamgames.com/doc/sdk/uploading

---

**最后更新**：2026-11-19
