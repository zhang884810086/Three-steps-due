#!/usr/bin/env pwsh
# 调用编辑器里的同一条本地构建：ProjectTools.BuildLocal。
# 输出固定为仓库 Builds/Windows/SanBuQi.exe。

param(
    [string]$UnityEditor,
    [switch]$OpenFolder
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot '..\Unity.ps1')

$root = Get-SanBuQiRepositoryRoot
$project = Get-SanBuQiUnityProject
$unity = Resolve-SanBuQiUnityEditor -UnityEditor $UnityEditor
$log = Join-Path $root 'TestResults\build-windows.log'
New-Item -ItemType Directory -Force -Path (Split-Path -Parent $log) | Out-Null
$output = Join-Path $root 'Builds\Windows\SanBuQi.exe'

Write-Host "Unity 工程: $project"
Write-Host "日志: $log"
& $unity -batchmode -nographics -projectPath $project -executeMethod SanBuQi.Editor.ProjectTools.BuildLocal -logFile $log -quit
if ($LASTEXITCODE -ne 0) {
    if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log -Tail 50 }
    throw "Windows 构建失败。请查看 $log"
}
if (-not (Test-Path -LiteralPath $output)) { throw "构建未生成 $output" }
Write-Host "构建完成: $output"
if ($OpenFolder) { Invoke-Item (Split-Path -Parent $output) }
