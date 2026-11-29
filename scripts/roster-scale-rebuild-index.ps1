# Rebuild expansions/state/roster-index.json from character folders (same as MM RosterIndexService).
param(
    [string]$BuildRoot = "C:\Users\glwex\Documents\GitHub\SSF2 Shell Base\Build"
)
$ErrorActionPreference = "Stop"
$charRoot = Join-Path $BuildRoot "expansions\character"
$state = Join-Path $BuildRoot "expansions\state"
New-Item -ItemType Directory -Force -Path $state | Out-Null
$entries = @()
Get-ChildItem $charRoot -Directory | Where-Object {
    $_.Name -notmatch '^[_.]'
} | ForEach-Object {
    $dir = $_.FullName
    $name = $_.Name
    $infoId = $null
    $display = $name
    $stamp = $false
    $infoPath = Join-Path $dir "info.json"
    if (Test-Path $infoPath) {
        try {
            $info = Get-Content $infoPath -Raw | ConvertFrom-Json
            if ($info.id) { $infoId = [string]$info.id }
            if ($info.name) { $display = [string]$info.name }
            if ($null -ne $info.selectFromHead -and "$($info.selectFromHead)" -ne "" -and "$($info.selectFromHead)" -ne "False") {
                $stamp = $true
            }
        } catch {}
    }
    $id = if ($infoId) { $infoId } else { ($name -replace '[^a-zA-Z0-9_]', '_') }
    $select = Join-Path $dir "assets\select.png"
    $charselect = Join-Path $dir "assets\charselect.png"
    if (Test-Path $select) { $stamp = $true }
    if (Test-Path (Join-Path $dir "select_from_head.ok")) { $stamp = $true }
    $fighter = @(Get-ChildItem $dir -File -ErrorAction SilentlyContinue |
        Where-Object { $_.Extension -match '\.(swf|ssf)$' }) | Select-Object -First 1
    $hasUi = (Test-Path (Join-Path $dir "assets")) -or (Test-Path (Join-Path $dir "assets.swf"))
    if (-not $hasUi -and -not $fighter) { return }
    function Rel([string]$p) {
        $full = [IO.Path]::GetFullPath($p)
        $root = [IO.Path]::GetFullPath($BuildRoot).TrimEnd('\', '/') + '\'
        if ($full.StartsWith($root, [StringComparison]::OrdinalIgnoreCase)) {
            return $full.Substring($root.Length).Replace('\', '/')
        }
        return $full.Replace('\', '/')
    }
    $entries += [ordered]@{
        Id = $id
        DisplayName = $display
        FolderRelative = Rel $dir
        SelectChipRelative = if (Test-Path $select) { Rel $select } else { "" }
        CharselectChipRelative = if (Test-Path $charselect) { Rel $charselect } else { "" }
        FighterRelative = if ($fighter) { Rel $fighter.FullName } else { "" }
        StampPresent = $stamp
        ChipBytes = if (Test-Path $select) { (Get-Item $select).Length } else { 0 }
    }
}
$dto = [ordered]@{
    Version = 1
    UpdatedAtUtc = [DateTime]::UtcNow.ToString("o")
    Entries = $entries
}
$path = Join-Path $state "roster-index.json"
($dto | ConvertTo-Json -Depth 5 -Compress) | Set-Content -LiteralPath $path -Encoding UTF8
Write-Host "[roster_index] n=$($entries.Count) stamped=$(( $entries | Where-Object { $_.StampPresent } ).Count) path=$path bytes=$((Get-Item $path).Length)"
