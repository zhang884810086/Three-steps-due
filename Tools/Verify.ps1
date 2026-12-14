param(
    [string]$UnityEditor,
    [switch]$SkipBuild
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'Unity.ps1')
$projectRoot = Get-SanBuQiRepositoryRoot
$projectPath = Get-SanBuQiUnityProject
$UnityEditor = Resolve-SanBuQiUnityEditor -UnityEditor $UnityEditor
$results = Join-Path $projectRoot 'TestResults'
New-Item -ItemType Directory -Force $results | Out-Null
foreach ($platform in @('EditMode', 'PlayMode')) {
    $stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
    $report = Join-Path $results "$platform-$stamp.xml"
    $log = Join-Path $results "$platform-$stamp.log"
    $arguments = "-batchmode -nographics -projectPath `"$projectPath`" -runTests -testPlatform $platform -testResults `"$report`" -logFile `"$log`""
    $process = Start-Process -FilePath $UnityEditor -ArgumentList $arguments -WindowStyle Hidden -PassThru
    $deadline = [DateTime]::UtcNow.AddMinutes(10)
    while (!(Test-Path -LiteralPath $report) -and !$process.HasExited -and [DateTime]::UtcNow -lt $deadline) {
        Start-Sleep -Seconds 2
    }
    if (!$process.WaitForExit(10000)) {
        Stop-Process -Id $process.Id -Force
        $process.WaitForExit()
    }
    if (!(Test-Path -LiteralPath $report)) {
        $reason = "$platform 未生成测试报告，Unity 退出码 $($process.ExitCode)。"
        if (Test-Path -LiteralPath $log) { throw "$reason 请查看 $log" }
        throw "$reason 编辑器未创建日志，请检查 Unity 能否正常启动并打开 $projectPath。"
    }
    # 报告是 UTF-8。Windows PowerShell 5.1 的 Get-Content 默认按系统代码页读，中文路径会读坏。
    $testResults = New-Object System.Xml.XmlDocument
    $testResults.Load($report)
    $run = $testResults.'test-run'
    Write-Output "$platform result=$($run.result) passed=$($run.passed) failed=$($run.failed)"
    if ($run.result -ne 'Passed' -or [int]$run.failed -gt 0) { throw "$platform 测试失败。请查看 $report" }
}
if (!$SkipBuild) {
    $log = Join-Path $results 'build-verified.log'
    $arguments = "-batchmode -nographics -projectPath `"$projectPath`" -executeMethod SanBuQi.Editor.ProjectTools.BuildLocal -quit -logFile `"$log`""
    $process = Start-Process -FilePath $UnityEditor -ArgumentList $arguments -WindowStyle Hidden -PassThru
    $process.WaitForExit()
    if ($process.ExitCode -ne 0) { throw "构建失败。请查看 $log" }
    Write-Output 'Windows 构建通过。'
}
