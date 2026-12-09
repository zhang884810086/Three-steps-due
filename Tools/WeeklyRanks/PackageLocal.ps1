param([Parameter(Mandatory)][string]$GameBuild)
$ErrorActionPreference='Stop'
$build=(Resolve-Path -LiteralPath $GameBuild).Path
if (!(Test-Path -LiteralPath "$build/SanBuQi.exe")) { throw '目录中找不到 Windows 游戏。' }
& "$PSScriptRoot/Run.ps1" -BuildOnly
$root=Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$service=Join-Path $build 'WeeklyService'
New-Item -ItemType Directory -Force $service | Out-Null
foreach ($name in 'WeeklyServer.exe','Newtonsoft.Json.dll') {
    Copy-Item -LiteralPath "$root/TestResults/WeeklyRanks/$name" -Destination $service -Force
}
$monoRoot='C:/Program Files/Unity/Hub/Editor/2022.3.62f3c1/Editor/Data/MonoBleedingEdge'
& "$monoRoot/bin/mono.exe" "$monoRoot/lib/mono/4.5/csc.exe" /nologo /langversion:9 /target:winexe /platform:x64 "/out:$build/排行榜试玩.exe" /reference:System.Windows.Forms.dll "$PSScriptRoot/LocalLauncher.cs"
if ($LASTEXITCODE -ne 0) { throw '启动器编译失败。' }
