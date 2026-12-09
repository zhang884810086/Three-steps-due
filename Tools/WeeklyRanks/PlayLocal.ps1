$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$output = Join-Path $projectRoot 'TestResults/WeeklyRanks'
$game = Join-Path $projectRoot 'Builds/Windows-Rankings/SanBuQi.exe'
$mono = 'C:/Program Files/Unity/Hub/Editor/2022.3.62f3c1/Editor/Data/MonoBleedingEdge/bin/mono.exe'
if (!(Test-Path -LiteralPath $game)) { throw '请先生成排行榜 Windows 版。' }
if (!(Test-Path -LiteralPath "$output/WeeklyServer.exe")) { & "$PSScriptRoot/Run.ps1" -BuildOnly }
$arguments = '"{0}" "{1}" "{2}" --local' -f "$output/WeeklyServer.exe","$projectRoot/Unity/Assets/SanBuQi/Content","$output/local-ledger.json"
$service = Start-Process $mono -ArgumentList $arguments -WindowStyle Hidden -PassThru
try {
    Start-Sleep -Milliseconds 750
    if ($service.HasExited) { throw '本机周榜服务启动失败，请检查 8731 端口。' }
    $env:SBQ_WEEKLY_URL='http://127.0.0.1:8731/weekly'
    $player=Start-Process $game -PassThru
    $player.WaitForExit()
} finally {
    if (!$service.HasExited) { $service.Kill(); $service.WaitForExit() }
}
