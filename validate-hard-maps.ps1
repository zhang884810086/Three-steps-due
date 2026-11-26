#!/usr/bin/env pwsh
# Map validation script for hard mode maps

$maps = @(
    "Assets/SanBuQi/Content/Maps/hard-maze.json",
    "Assets/SanBuQi/Content/Maps/hard-segmented.json",
    "Assets/SanBuQi/Content/Maps/hard-spiral.json"
)

function Validate-Map {
    param([string]$path)

    if (!(Test-Path $path)) {
        Write-Host "❌ File not found: $path" -ForegroundColor Red
        return $false
    }

    $map = Get-Content $path | ConvertFrom-Json

    # Check dimensions
    $height = $map.rows.Count
    $width = $map.rows[0].Length

    if ($width -ne 21 -or $height -ne 21) {
        Write-Host "❌ $($map.id): Invalid size $($width)×$($height), expected 21×21" -ForegroundColor Red
        return $false
    }

    # Find start position
    $start = $null
    for ($y = 0; $y -lt $height; $y++) {
        for ($x = 0; $x -lt $width; $x++) {
            if ($map.rows[$y][$x] -eq 'S') {
                $start = @{x = $x; y = $y}
                break
            }
        }
    }

    if (!$start) {
        Write-Host "❌ $($map.id): No start position found" -ForegroundColor Red
        return $false
    }

    if ($start.x -ne 10 -or $start.y -ne 10) {
        Write-Host "❌ $($map.id): Start position ($($start.x), $($start.y)), expected (10, 10) in 0-indexed" -ForegroundColor Red
        return $false
    }

    # Count open cells and obstacles
    $open = 0
    $obstacles = 0
    for ($y = 0; $y -lt $height; $y++) {
        for ($x = 0; $x -lt $width; $x++) {
            $cell = $map.rows[$y][$x]
            if ($cell -eq '#') { $obstacles++ }
            elseif ($cell -eq '.' -or $cell -eq 'S') { $open++ }
        }
    }

    $density = [math]::Round($obstacles / ($width * $height) * 100, 1)

    # Check longest straight line
    $longest = 0
    # Horizontal
    for ($y = 0; $y -lt $height; $y++) {
        $run = 0
        for ($x = 0; $x -lt $width; $x++) {
            if ($map.rows[$y][$x] -ne '#') {
                $run++
                $longest = [math]::Max($longest, $run)
            } else {
                $run = 0
            }
        }
    }
    # Vertical
    for ($x = 0; $x -lt $width; $x++) {
        $run = 0
        for ($y = 0; $y -lt $height; $y++) {
            if ($map.rows[$y][$x] -ne '#') {
                $run++
                $longest = [math]::Max($longest, $run)
            } else {
                $run = 0
            }
        }
    }

    Write-Host "✅ $($map.id) ($($map.name))" -ForegroundColor Green
    Write-Host "   Density: $density% | Open cells: $open | Longest line: $longest" -ForegroundColor Gray

    if ($longest -lt 7) {
        Write-Host "   ⚠️  Warning: Longest straight line is $longest, recommended >= 7" -ForegroundColor Yellow
    }

    return $true
}

Write-Host "`n🗺️  Validating Hard Mode Maps..." -ForegroundColor Cyan
$allValid = $true
foreach ($map in $maps) {
    if (!(Validate-Map $map)) {
        $allValid = $false
    }
}

if ($allValid) {
    Write-Host "`n✅ All maps validated successfully!`n" -ForegroundColor Green
} else {
    Write-Host "`n❌ Map validation failed!`n" -ForegroundColor Red
    exit 1
}
