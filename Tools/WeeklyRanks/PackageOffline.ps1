param(
    [string]$GameBuild = 'Builds/Windows-Rankings',
    [switch]$StartAtMenu,
    [string]$Destination = 'Builds/Rankings-Preview',
    [string]$UnityEditor = 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3c1\Editor'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$source = (Resolve-Path -LiteralPath $GameBuild).Path
$target = [IO.Path]::GetFullPath((Join-Path $root $Destination))
if (Test-Path -LiteralPath $target) { throw "目标已存在，请指定新的相对目录 -Destination。$target" }
$managed = Join-Path $source 'SanBuQi_Data/Managed'
$platform = Get-Content -Raw -LiteralPath "$source/SanBuQi_Data/StreamingAssets/platform.json" | ConvertFrom-Json
if ($platform.steam -or !(Test-Path "$managed/SanBuQi.Bootstrap.dll") -or !(Test-Path "$source/SanBuQi_Data/level4")) {
    throw '需要含 Ranks 场景的非 Steam Windows Mono 构建。'
}
$symbols = 'SBQ_RANK_PREVIEW,UNITY_STANDALONE_WIN'
if ($StartAtMenu) { $symbols += ',SBQ_MENU_PREVIEW' }
$work = Join-Path $root ("TestResults/OfflinePreview-" + [Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $work | Out-Null
$references = Get-ChildItem -LiteralPath $managed -Filter '*.dll' | Where-Object { $_.Name -notlike 'SanBuQi.*' } | ForEach-Object { "/reference:`"$($_.FullName)`"" }
foreach ($layer in 'Core','Application','Infrastructure','Platform','Presentation','Bootstrap') {
    $out = Join-Path $work "SanBuQi.$layer.dll"
    $options = @('/nologo','/nostdlib','/langversion:9','/nowarn:0649','/optimize+','/target:library',"/define:$symbols","/out:`"$out`"") + $references
    $options += Get-ChildItem -LiteralPath "$root/Unity/Assets/SanBuQi/Runtime/$layer" -Filter '*.cs' | ForEach-Object { '"'+$_.FullName+'"' }
    if ($layer -eq 'Bootstrap') { $options += @("`"$PSScriptRoot/Server.cs`"","`"$PSScriptRoot/OfflinePreview.cs`"") }
    $rsp = "$work/$layer.rsp"
    Set-Content -LiteralPath $rsp -Value $options -Encoding UTF8
    & "$UnityEditor/Data/NetCoreRuntime/dotnet.exe" "$UnityEditor/Data/DotNetSdkRoslyn/csc.dll" /noconfig "@$rsp"
    if ($LASTEXITCODE) { throw "编译失败 $layer" }
    $references += "/reference:`"$out`""
}
New-Item -ItemType Directory -Path $target | Out-Null
foreach ($item in 'SanBuQi.exe','UnityPlayer.dll','UnityCrashHandler64.exe','SanBuQi_Data','MonoBleedingEdge') {
    Copy-Item -LiteralPath (Join-Path $source $item) -Destination $target -Recurse
}
Copy-Item -Path "$work/SanBuQi.*.dll" -Destination "$target/SanBuQi_Data/Managed" -Force
$content = "$root/Unity/Assets/SanBuQi/Content"
$stream = "$target/SanBuQi_Data/StreamingAssets/Content"
$scenery = "$target/SanBuQi_Data/StreamingAssets/Scenery"
$config = "$target/SanBuQi_Data/StreamingAssets/Config"
New-Item -ItemType Directory -Path $config -Force | Out-Null
Copy-Item -Path "$root/Unity/Assets/SanBuQi/StreamingAssets/Config/ui-theme-*.json" -Destination $config -Force
New-Item -ItemType Directory -Path $scenery -Force | Out-Null
Get-ChildItem -LiteralPath "$root/Unity/Assets/StreamingAssets/Scenery" -File |
    Where-Object { $_.Extension -in '.jpg','.png' } | Copy-Item -Destination $scenery -Force
Copy-Item -LiteralPath "$content/rules.json","$content/catalog.json" -Destination $stream -Force
foreach ($map in (Get-Content "$content/catalog.json" -Raw | ConvertFrom-Json).enabledMapIds) {
    Copy-Item -LiteralPath "$content/Maps/$map.json" -Destination "$stream/Maps" -Force
}
Write-Output "本机周榜试玩副本已生成 $target/SanBuQi.exe"
