#!/usr/bin/env pwsh
# Steam 版本构建脚本

param(
    [switch]$Release = $false,
    [switch]$Development = $false,
    [string]$OutputPath = "Builds/Steam",
    [string]$SteamAppId = $null,
    [switch]$OpenFolder = $false
)

$ErrorActionPreference = "Stop"

function Write-Info([string]$message) {
    Write-Host "ℹ️  $message" -ForegroundColor Cyan
}

function Write-Success([string]$message) {
    Write-Host "✅ $message" -ForegroundColor Green
}

function Write-Error([string]$message) {
    Write-Host "❌ $message" -ForegroundColor Red
}

Write-Info "开始构建 Steam 版本..."

# 检查 Unity 项目
if (-not (Test-Path "Unity/Assets")) {
    Write-Error "Unity 项目不存在"
    exit 1
}

# Steam App ID
if (-not $SteamAppId) {
    $SteamAppId = $env:SANBUQI_STEAM_APP_ID
    if (-not $SteamAppId -or $SteamAppId -eq "0") {
        Write-Error "Steam App ID 未设置，请设置 SANBUQI_STEAM_APP_ID 环境变量"
        exit 1
    }
}

Write-Info "Steam App ID: $SteamAppId"

# 构建类型
$buildType = if ($Release) { "Release" } elseif ($Development) { "Development" } else { "Release" }
Write-Info "构建类型: $buildType"

# 确保输出目录存在
$OutputPath = Join-Path (Get-Location) $OutputPath
New-Item -ItemType Directory -Force -Path $OutputPath | Out-Null

# 使用 Unity 命令行构建
$BuildPath = Join-Path $OutputPath "SanBuQi.exe"
$LogPath = Join-Path (Get-Location) "TestResults/build-steam.log"
New-Item -ItemType Directory -Force -Path (Split-Path $LogPath) | Out-Null

Write-Info "构建路径: $BuildPath"
Write-Info "日志路径: $LogPath"

# 查找 Unity 编辑器
$UnityVersions = @("2022.3.62f3c1", "2022.3", "2022")
$UnityPath = $null

foreach ($version in $UnityVersions) {
    $possiblePath = "C:\Program Files\Unity\Hub\Editor\$version*\Editor\Unity.exe"
    $resolved = Resolve-Path $possiblePath -ErrorAction SilentlyContinue
    if ($resolved) {
        $UnityPath = $resolved[0].Path
        break
    }
}

if (-not $UnityPath) {
    Write-Error "找不到 Unity 编辑器"
    exit 1
}

Write-Info "Unity 编辑器: $UnityPath"

# 生成 steam_appid.txt
$steamIdFile = Join-Path $OutputPath "steam_appid.txt"
Set-Content -Path $steamIdFile -Value $SteamAppId -Encoding UTF8

Write-Info "Steam App ID 文件: $steamIdFile"

# 执行构建
Write-Info "执行构建..."

& $UnityPath `
    -projectPath (Get-Location | Select-Object -ExpandProperty Path) `
    -buildWindows64Player "$BuildPath" `
    -logFile "$LogPath" `
    -quit `
    -batchmode

if ($LASTEXITCODE -ne 0) {
    Write-Error "构建失败，检查日志: $LogPath"
    Get-Content $LogPath -Tail 50
    exit 1
}

Write-Success "构建完成！"
Write-Info "可执行文件: $BuildPath"
Write-Info "Steam App ID 文件: $steamIdFile"

if ($OpenFolder) {
    Write-Info "打开输出文件夹..."
    Invoke-Item $OutputPath
}

Write-Info "下一步："
Write-Info "1. 在 Steamworks 中创建应用配置"
Write-Info "2. 上传构建文件到 Steam"
Write-Info "3. 提交审核"

exit 0
