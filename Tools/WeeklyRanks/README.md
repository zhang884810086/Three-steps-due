# 周榜运行说明

## 单机试玩

在仓库根目录执行 `./Tools/WeeklyRanks/PackageOffline.ps1`。默认使用 `Builds/Windows-Rankings` 中已有的非 Steam Mono 版本和当前运行时代码，生成独立目录 `Builds/Rankings-Preview`。可用 `-GameBuild` 指定包含排行榜场景的基底版本，用 `-Destination` 指定新的仓库相对目录。已存在的目标目录不会覆盖。脚本同时更新棋盘配置和 `Assets/StreamingAssets/Scenery` 下的 PNG 与 JPG。若修改场景、预制件、着色器或 Resources 中的素材，需要先用 Unity 重新构建基底版本。

如需从主菜单开始试玩，执行 `./Tools/WeeklyRanks/PackageOffline.ps1 -StartAtMenu -Destination Builds/SanBuQi-Moonlight`。这个选项只改变启动场景，存档仍然隔离。绘景素材由 `Tools/Art/Moonlit.cs` 生成。若需重绘，使用 Windows 上支持 System.Drawing 的 .NET Framework 编译该文件，在仓库根目录运行生成的程序。它会替换 Scenery 中的七个同名文件。

在可写目录双击新副本里的 `SanBuQi.exe`，启动后直接进入排行榜。保留整个目录，试玩存档、周榜和设置都在旁边的 `PreviewData` 中。该版本只使用一个本机账号，按本机时间切周。它在进程内执行成绩重放和棋印结算，不监听端口、不连接 Steam，也不会提交正式成绩。正式版不定义 `SBQ_RANK_PREVIEW`。

## 验证

`./Tools/WeeklyRanks/Run.ps1 -Test` 在进程内传递 HTTP 消息，使用临时磁盘账本。两个模拟账号分别在困难和极限模式断线完成对局，重连后临时锁住账本，检查服务返回 503 时成绩仍在待传队列。重建客户端后验证补传、名次、缓存、回放和账号隔离。模拟跨周后，两榜各发放 20 和 15 棋印，共 4 笔、70 棋印。重复查询不得多发。服务端用例另查周界、同分排序、第 100 和 101 名及离线补发。

在允许本机回环连接的环境中运行 `./Tools/WeeklyRanks/Run.ps1 -TestHttp`，用 127.0.0.1 的临时端口执行同一套双账号流程。可同时指定 `-Test -TestHttp`。两种测试均不使用正式账本，不覆盖远程代理或 Steam 认证。

## 本机 HTTP 联调

向已有 Windows 构建添加本机试玩入口时，运行 `PackageLocal.ps1 -GameBuild <构建目录>`。在装有项目所用 Unity 编辑器的 Windows 电脑上双击「排行榜试玩.exe」，即可同时启动游戏与测试服务。

开发环境也可使用 `PlayLocal.ps1`，启动本机服务和 Windows 游戏，退出游戏后关闭服务。此模式使用单独的测试账号、签名密钥和账本。运行 `./Tools/WeeklyRanks/Run.ps1 -Test` 可验证对局重放和两种难度分别结算。

## 正式服务

正式环境用 `Run.ps1 -BuildOnly` 编译 WeeklyServer.exe。使用 Mono 运行，两个位置参数依次为与客户端一致的 Content 目录和持久磁盘上的账本文件绝对路径。环境变量 STEAM_APP_ID、STEAM_WEB_KEY 由服务端读取。文件、密钥和备份均须保存在服务端私有目录。单实例监听 127.0.0.1:8731，通过 HTTPS 反向代理公开 /weekly。将公开 HTTPS 地址写入发行包 StreamingAssets/platform.json 的 weeklyUrl 字段，测试时可使用 SBQ_WEEKLY_URL 环境变量覆盖。

服务使用 UTC 计算北京时间周一 04:00 的周界。第一笔跨周请求会按各周冻结的成绩补齐奖励，不要求玩家在线，也无需定时任务。公开环境须使用 Steam 模式。发布前用两个真实账号检查登录、成绩入榜、截止后到账和往期账本，备份账本与同目录的 .key 文件。
