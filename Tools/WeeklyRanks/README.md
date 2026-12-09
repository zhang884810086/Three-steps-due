# 周榜运行说明

向已有 Windows 构建添加本机试玩入口时，运行 `PackageLocal.ps1 -GameBuild <构建目录>`。在装有项目所用 Unity 编辑器的 Windows 电脑上双击「排行榜试玩.exe」，即可同时启动游戏与测试服务。

开发环境也可使用 `PlayLocal.ps1`，启动本机服务和 Windows 游戏，退出游戏后关闭服务。此模式使用单独的测试账号、签名密钥和账本。运行 `./Tools/WeeklyRanks/Run.ps1 -Test` 可验证对局重放和两种难度分别结算。

正式环境用 `Run.ps1 -BuildOnly` 编译 WeeklyServer.exe。使用 Mono 运行，两个位置参数依次为与客户端一致的 Content 目录和持久磁盘上的账本文件绝对路径。环境变量 STEAM_APP_ID、STEAM_WEB_KEY 由服务端读取。文件、密钥和备份均须保存在服务端私有目录。单实例监听 127.0.0.1:8731，通过 HTTPS 反向代理公开 /weekly。将公开 HTTPS 地址写入发行包 StreamingAssets/platform.json 的 weeklyUrl 字段，测试时可使用 SBQ_WEEKLY_URL 环境变量覆盖。

服务使用 UTC 计算北京时间周一 04:00 的周界。第一笔跨周请求会按各周冻结的成绩补齐奖励，不要求玩家在线，也无需定时任务。公开环境须使用 Steam 模式。发布前用两个真实账号检查登录、成绩入榜、截止后到账和往期账本，备份账本与同目录的 .key 文件。
