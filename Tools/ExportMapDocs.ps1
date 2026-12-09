$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$contentRoot = Join-Path $projectRoot 'Unity\Assets\SanBuQi\Content'
$catalog = Get-Content -LiteralPath (Join-Path $contentRoot 'catalog.json') -Raw | ConvertFrom-Json
$lines = [System.Collections.Generic.List[string]]::new()
$standard = [System.Collections.Generic.List[string]]::new()
$hard = [System.Collections.Generic.List[string]]::new()
$sections = [System.Collections.Generic.List[string]]::new()
foreach ($id in $catalog.enabledMapIds) {
    $map = Get-Content -LiteralPath (Join-Path $contentRoot "Maps\$id.json") -Raw | ConvertFrom-Json
    $pool = if ([string]::IsNullOrWhiteSpace($map.difficulty)) { 'standard' } else { $map.difficulty }
    if ($pool -eq 'hard') { $hard.Add($map.id) } else { $standard.Add($map.id) }
    $label = if ([string]::IsNullOrWhiteSpace($map.difficulty)) { 'standard（JSON 未写 difficulty，按标准池）' } else { $map.difficulty }
    $block = [System.Collections.Generic.List[string]]::new()
    $block.Add("## $($map.name)")
    $block.Add('')
    $block.Add("$($map.id) · 内容版本 $($map.version) · 难度 $label")
    $block.Add('')
    $block.Add('```text')
    foreach ($row in $map.rows) { $block.Add($row) }
    $block.Add('```')
    $sections.Add(($block -join "`n"))
}
$lines.Add('# 地图')
$lines.Add('')
$lines.Add('由 Tools/ExportMapDocs.ps1 从 Unity/Assets/SanBuQi/Content/catalog.json 的启用顺序和各地图 JSON 生成。每次新局在对应难度的地图池里等概率随机一张，允许连续重复。标准局只抽 difficulty 为空或 standard 的图；困难和极限只抽 difficulty 为 hard 的图。续局和回放恢复该局记录里的地图，不重新抽。')
$lines.Add('')
$lines.Add('JSON 是内场 21×21，坐标从 1 起，第一行是 y=1（上方），最左是 x=1。外圈墙由程序补上。起点 S 为 (11,11)。')
$lines.Add('')
$lines.Add('| 字符 | 含义 |')
$lines.Add('| --- | --- |')
$lines.Add('| `.` | 空地 |')
$lines.Add('| `#` | 障碍 |')
$lines.Add('| `S` | 起点 |')
$lines.Add('| `~` | 滑格。下面画的是编写位置；开局会按原数量重抽到其他 `.` 上，S、o、x 和障碍留在原处 |')
$lines.Add('| `o` | 菱形真提示。顺着当前第一排箭头走进去才收集，收集后变成 `.` |')
$lines.Add('| `x` | 菱形假提示。画出的箭头故意不等于真箭头，顺着画出的方向走进去才收集 |')
$lines.Add('')
$lines.Add("启用 $($catalog.enabledMapIds.Count) 张。标准池：$($standard -join '、')。困难池：$($hard -join '、')，极限模式共用困难池。源数据在 Unity/Assets/SanBuQi/Content/Maps。")
$lines.Add('')
$lines.Add(($sections -join "`n`n"))
[IO.File]::WriteAllLines((Join-Path $projectRoot '地图.md'), $lines, [Text.UTF8Encoding]::new($false))
