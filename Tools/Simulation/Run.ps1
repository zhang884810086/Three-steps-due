param(
    [int]$Seeds = 8,
    [int]$Steps = 2000,
    [ValidateSet('map', 'standard', 'hard', 'extreme')]
    [string]$Difficulty = 'map',
    [string]$UnityEditor = 'C:\Program Files\Unity\Hub\Editor\2022.3.62f3c1\Editor'
)
$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$output = Join-Path $projectRoot 'TestResults\Simulation'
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
$executable = Join-Path $output 'Simulation.exe'
& $mono $compiler /nologo /langversion:9.0 /target:exe "/out:$executable" "/reference:$json" "/reference:$netstandard" /reference:System.Net.Http.dll @sources (Join-Path $PSScriptRoot 'Program.cs')
if ($LASTEXITCODE -ne 0) { throw '仿真编译失败。' }
Copy-Item -LiteralPath $json -Destination $output -Force
& $mono $executable (Join-Path $projectRoot 'Unity\Assets\SanBuQi\Content') $Seeds $Steps $Difficulty
if ($LASTEXITCODE -ne 0) { throw '仿真验证失败。' }
