# Build synthetic N-pack CSS fixture for live Shell (chips + index + pages).
# Does not open fighter SWFs. Puts packs under Build/expansions/character/scaleXXXX.
param(
    [string]$BuildRoot = "C:\Users\glwex\Documents\GitHub\SSF2 Shell Base\Build",
    [int]$N = 1000,
    [int]$Cols = 14,
    [switch]$Remove
)
$ErrorActionPreference = "Stop"
$charRoot = Join-Path $BuildRoot "expansions\character"
$state = Join-Path $BuildRoot "expansions\state"
New-Item -ItemType Directory -Force -Path $state | Out-Null

if ($Remove) {
    Get-ChildItem $charRoot -Directory -Filter "scale*" -ErrorAction SilentlyContinue | Remove-Item -Recurse -Force
    Remove-Item (Join-Path $state "roster-scale-pages.json") -Force -ErrorAction SilentlyContinue
    Write-Host "[roster_scale] removed scale packs + pages"
    exit 0
}

# Tiny valid 1x1 PNG (or clone a real select.png if present)
$pngBytes = [Convert]::FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==")
$donor = Get-ChildItem $charRoot -Recurse -Filter "select.png" -ErrorAction SilentlyContinue |
    Where-Object { $_.FullName -notmatch '\\scale\d+' } |
    Select-Object -First 1
if ($donor) {
    $pngBytes = [IO.File]::ReadAllBytes($donor.FullName)
    Write-Host "[roster_scale] donor chip $($donor.FullName) bytes=$($pngBytes.Length)"
}

$sw = [Diagnostics.Stopwatch]::StartNew()
for ($i = 0; $i -lt $N; $i++) {
    $id = "scale{0:D4}" -f $i
    $dir = Join-Path $charRoot $id
    $assets = Join-Path $dir "assets"
    New-Item -ItemType Directory -Force -Path $assets | Out-Null
    $select = Join-Path $assets "select.png"
    $charselect = Join-Path $assets "charselect.png"
    if (-not (Test-Path $select)) { [IO.File]::WriteAllBytes($select, $pngBytes) }
    if (-not (Test-Path $charselect)) { [IO.File]::WriteAllBytes($charselect, $pngBytes) }
    $info = @{
        id = $id
        name = "Scale $i"
        type = "Character"
        enabled = $true
        selectFromHead = "fixture"
    } | ConvertTo-Json -Compress
    Set-Content -LiteralPath (Join-Path $dir "info.json") -Value $info -Encoding UTF8
}
$sw.Stop()
Write-Host "[roster_scale] packs n=$N ms=$($sw.ElapsedMilliseconds)"

# Page book: rows of $Cols, ~4 rows per page (~56), enough pages for N (MAX_PAGES=99)
$perPage = $Cols * 4
$pages = @()
$ids = 0..($N - 1) | ForEach-Object { "scale{0:D4}" -f $_ }
for ($p = 0; $p -lt $ids.Count; $p += $perPage) {
    $chunk = $ids[$p..([Math]::Min($p + $perPage - 1, $ids.Count - 1))]
    $rows = @()
    for ($r = 0; $r -lt $chunk.Count; $r += $Cols) {
        $row = @($chunk[$r..([Math]::Min($r + $Cols - 1, $chunk.Count - 1))])
        $rows += , $row
    }
    $pages += , $rows
}
$pagesObj = @{ pages = $pages; page = 0; n = $N }
$pagesPath = Join-Path $state "roster-scale-pages.json"
$pagesObj | ConvertTo-Json -Depth 6 -Compress | Set-Content -LiteralPath $pagesPath -Encoding UTF8
Write-Host "[roster_scale] pages=$($pages.Count) perPage=$perPage path=$pagesPath"
Write-Host "[roster_scale] next: rebuild roster-index via EnsureIndex / soft_extract / probe script"
