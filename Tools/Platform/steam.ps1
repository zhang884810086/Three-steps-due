#!/usr/bin/env pwsh
# 调用编辑器里的同一条 Steam 构建：ProjectTools.BuildSteam。
# 它会在构建期间把 StreamingAssets/platform.json 写成 steam=true 和 App ID，构建结束后再恢复工程里的原文件。

param(
    [string]$UnityEditor,
    [string]$SteamAppId,
    [switch]$OpenFolder
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\Unity.ps1')

if ($SteamAppId) { $env:SANBUQI_STEAM_APP_ID = $SteamAppId }
if (-not $env:SANBUQI_STEAM_APP_ID -or $env:SANBUQI_STEAM_APP_ID -eq '0') {
    throw '设置 SANBUQI_STEAM_APP_ID，或传入 -SteamAppId 后才能生成 Steam 构建。'
}

$root = Get-SanBuQiRepositoryRoot
$project = Get-SanBuQiUnityProject
$unity = Resolve-SanBuQiUnityEditor -UnityEditor $UnityEditor
$log = Join-Path $root 'TestResults\build-steam.log'
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $log) | Out-Null
$outputDir = Join-Path $root 'Builds\Steam'
$output = Join-Path $outputDir 'SanBuQi.exe'

Write-Host "Unity 工程: $project"
Write-Host "日志: $log"
& $unity -batchmode -nographics -projectPath $project -executeMethod SanBuQi.Editor.ProjectTools.BuildSteam -logFile $log -quit
if ($LASTEXITCODE -ne 0) {
    if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log -Tail 50 }
    throw "Steam 构建失败。请查看 $log"
}
if (-not (Test-Path -LiteralPath $output)) { throw "构建未生成 $output" }
Set-Content -LiteralPath (Join-Path $outputDir 'steam_appid.txt') -Value $env:SANBUQI_STEAM_APP_ID -Encoding ascii
Write-Host "构建完成: $output"
if ($OpenFolder) { Invoke-Item $outputDir }
