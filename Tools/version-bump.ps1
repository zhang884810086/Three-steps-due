#!/usr/bin/env pwsh
# 版本更新脚本

param(
    [ValidateSet("major", "minor", "patch", "alpha", "beta", "rc")]
    [string]$Level = "patch",
    [switch]$DryRun = $false
)

$ErrorActionPreference = "Stop"

function Write-Info([string]$message) {
    Write-Host "ℹ️  $message" -ForegroundColor Cyan
}

function Write-Success([string]$message) {
    Write-Host "✅ $message" -ForegroundColor Green
}

function Write-Warning([string]$message) {
    Write-Host "⚠️  $message" -ForegroundColor Yellow
}

function Write-Error([string]$message) {
    Write-Host "❌ $message" -ForegroundColor Red
}

# 读取当前版本
Write-Info "读取当前版本..."
$versionPath = "version.json"

if (-not (Test-Path $versionPath)) {
    Write-Error "版本文件不存在: $versionPath"
    exit 1
}

$currentVersion = Get-Content $versionPath | ConvertFrom-Json

$major = $currentVersion.major
$minor = $currentVersion.minor
$patch = $currentVersion.patch
$label = $currentVersion.label

Write-Info "当前版本: $major.$minor.$patch-$label"

# 计算新版本
switch ($Level) {
    "major" {
        $major += 1
        $minor = 0
        $patch = 0
        $label = "release"
    }
    "minor" {
        $minor += 1
        $patch = 0
        $label = "release"
    }
    "patch" {
        $patch += 1
        $label = "release"
    }
    "alpha" {
        # alpha1 → alpha2 或 release → alpha1
        if ($label.StartsWith("alpha")) {
            $alphaNum = [int]$label.Substring(5)
            $label = "alpha$($alphaNum + 1)"
        } else {
            $label = "alpha1"
        }
    }
    "beta" {
        if ($label.StartsWith("beta")) {
            $betaNum = [int]$label.Substring(4)
            $label = "beta$($betaNum + 1)"
        } else {
            $label = "beta1"
        }
    }
    "rc" {
        if ($label.StartsWith("rc")) {
            $rcNum = [int]$label.Substring(2)
            $label = "rc$($rcNum + 1)"
        } else {
            $label = "rc1"
        }
    }
}

$newVersion = "$major.$minor.$patch"
Write-Success "新版本: $newVersion-$label"

# 生成新的 version.json
$build = Get-Date -Format "yyyyMMdd"
$buildTime = Get-Date -Format "o"

$newVersionData = @{
    major = $major
    minor = $minor
    patch = $patch
    build = [int]$build
    label = $label
    buildTime = $buildTime
    description = "三步棋 v$newVersion-$label"
}

$newVersionJson = $newVersionData | ConvertTo-Json

if ($DryRun) {
    Write-Warning "DRY RUN 模式（不会实际修改文件）"
    Write-Info "新的 version.json:"
    Write-Host $newVersionJson -ForegroundColor Gray
} else {
    # 保存新版本
    Write-Info "保存新版本..."
    $newVersionJson | Out-File -FilePath $versionPath -Encoding UTF8

    # 更新 CHANGELOG.md
    Write-Info "更新 CHANGELOG.md..."
    $changelogPath = "CHANGELOG.md"

    if (Test-Path $changelogPath) {
        $date = Get-Date -Format "yyyy-MM-dd"
        $changelog = Get-Content $changelogPath -Raw

        $newEntry = @"
## [$newVersion] - $date

### 新增
-

### 改进
-

### 修复
-

---

"@

        $newChangelog = $newEntry + $changelog
        $newChangelog | Out-File -FilePath $changelogPath -Encoding UTF8 -NoNewline
        Write-Success "CHANGELOG.md 已更新"
    }

    # Git 操作提示
    Write-Success "版本已更新！"
    Write-Info ""
    Write-Info "下一步（建议）："
    Write-Info "1. git add version.json CHANGELOG.md"
    Write-Info "2. git commit -m 'chore: bump version to $newVersion-$label'"
    Write-Info "3. git tag -a v$newVersion -m 'Release version $newVersion-$label'"
    Write-Info "4. git push origin --tags"
}

exit 0
