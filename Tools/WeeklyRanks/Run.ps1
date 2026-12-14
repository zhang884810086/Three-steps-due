param(
    [switch]$Local,
    [switch]$BuildOnly,
    [switch]$Test,
    [switch]$TestHttp,
    [string]$UnityEditor = 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3c1\Editor'
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$output = Join-Path $projectRoot 'TestResults\WeeklyRanks'
New-Item -ItemType Directory -Force $output | Out-Null
$mono = Join-Path $UnityEditor 'Data\MonoBleedingEdge\bin\mono.exe'
$compiler = Join-Path $UnityEditor 'Data\MonoBleedingEdge\lib\mono\4.5\csc.exe'
$netstandard = Join-Path $UnityEditor 'Data\MonoBleedingEdge\lib\mono\4.5\Facades\netstandard.dll'
$json = Join-Path $projectRoot 'Unity\Library\PackageCache\com.unity.nuget.newtonsoft-json@3.2.1\Runtime\Newtonsoft.Json.dll'
if (!(Test-Path -LiteralPath $json)) { throw '请先打开 Unity 工程并完成包导入。' }
$sources = @()
foreach ($folder in @('Core','Application','Infrastructure')) {
    $sources += Get-ChildItem -LiteralPath (Join-Path $projectRoot "Unity\Assets\SanBuQi\Runtime\$folder") -Filter '*.cs' -Recurse | Select-Object -ExpandProperty FullName
}
$executable = Join-Path $output 'WeeklyServer.exe'
& $mono $compiler /nologo /langversion:9.0 /target:exe "/out:$executable" "/reference:$json" "/reference:$netstandard" /reference:System.Net.Http.dll @sources (Join-Path $PSScriptRoot 'Server.cs') (Join-Path $PSScriptRoot 'ClientChecks.cs')
if ($LASTEXITCODE -ne 0) { throw '周榜服务编译失败。' }
Copy-Item -LiteralPath $json -Destination $output -Force
if ($BuildOnly) { return }
$ledger=if($Test -or $TestHttp){'test.json'}elseif($Local){'local-ledger.json'}else{'ledger.json'}
$rankArgs = @((Join-Path $projectRoot 'Unity/Assets/SanBuQi/Content'), (Join-Path $output $ledger))
if ($Test) { $rankArgs += '--test' }
if ($TestHttp) { $rankArgs += '--test-http' }
if ($Local) { $rankArgs += '--local' }
& $mono $executable @rankArgs
if ($LASTEXITCODE -ne 0) { throw "周榜服务退出码 $LASTEXITCODE" }
