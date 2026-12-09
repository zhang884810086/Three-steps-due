# 定位仓库和 Unity 2022.3.62f3c1。验证脚本和构建脚本都用这里，避免各写一套工程路径。

function Get-SanBuQiRepositoryRoot {
    return (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
}

function Resolve-SanBuQiUnityEditor {
    param([string]$UnityEditor)
    if ($UnityEditor) {
        if (-not (Test-Path -LiteralPath $UnityEditor)) { throw "找不到 Unity 编辑器：$UnityEditor" }
        return (Resolve-Path -LiteralPath $UnityEditor).Path
    }
    $default = 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3c1\Editor\Unity.exe'
    if (Test-Path -LiteralPath $default) { return $default }
    throw '找不到 Unity 2022.3.62f3c1。请用 -UnityEditor 指定 Editor\Unity.exe。'
}

function Get-SanBuQiUnityProject {
    $project = Join-Path (Get-SanBuQiRepositoryRoot) 'Unity'
    if (-not (Test-Path -LiteralPath (Join-Path $project 'Assets'))) { throw "Unity 工程不存在：$project" }
    return $project
}
