$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$contentRoot = Join-Path $projectRoot 'Unity\Assets\SanBuQi\Content'
$catalog = Get-Content -LiteralPath (Join-Path $contentRoot 'catalog.json') -Raw | ConvertFrom-Json
$lines = [System.Collections.Generic.List[string]]::new()
$lines.Add('# 地图')
$lines.Add('')
$lines.Add('由 Tools/ExportMapDocs.ps1 从正式 JSON 数据生成。每次新局从启用地图中等概率随机选择，允许连续重复；续局和回放恢复原地图。')
$lines.Add('')
$lines.Add('内场 21×21，外圈由程序补墙。S 为 (11,11) 起点，# 为障碍，. 为空地。地图源数据在 Unity/Assets/SanBuQi/Content/Maps，启用列表在 Content/catalog.json。')
foreach ($id in $catalog.enabledMapIds) {
    $map = Get-Content -LiteralPath (Join-Path $contentRoot "Maps\$id.json") -Raw | ConvertFrom-Json
    $lines.Add('')
    $lines.Add("## $($map.name)")
    $lines.Add('')
    $lines.Add("$($map.id) · 内容版本 $($map.version)")
    $lines.Add('')
    $lines.Add('```text')
    foreach ($row in $map.rows) { $lines.Add($row) }
    $lines.Add('```')
}
[IO.File]::WriteAllLines((Join-Path $projectRoot '地图.md'), $lines, [Text.UTF8Encoding]::new($false))
