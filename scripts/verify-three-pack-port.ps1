# Three-pack port checklist scorer. Exit 0 only at 100%.
# See work/THREE-PACK-PORT-CHECKLIST.md
$ErrorActionPreference = "Continue"
$shell = "C:\Users\glwex\Documents\GitHub\SSF2 Shell Base\Build"
$workshop = Join-Path $shell "expansions\install\ssf2-sandbox-overhaul\workshop\character"
$charRoot = Join-Path $shell "expansions\character"
$stageRoot = Join-Path $shell "expansions\stages"
$sound = Join-Path $shell "data\sound"
$mapsPath = Join-Path $shell "data\misc\mappings.json"

$pass = 0
$fail = 0
$rows = New-Object System.Collections.Generic.List[string]

function Ok([string]$id, [string]$msg) {
    $script:pass++
    $rows.Add("PASS  $id  $msg")
}
function Bad([string]$id, [string]$msg) {
    $script:fail++
    $rows.Add("FAIL  $id  $msg")
}

if (-not (Test-Path $shell)) { Write-Error "No Shell Build"; exit 2 }

$chars = @()
if (Test-Path $charRoot) { $chars = @(Get-ChildItem $charRoot -Directory) }
$stages = @()
if (Test-Path $stageRoot) { $stages = @(Get-ChildItem $stageRoot -Directory) }

# A — install presence
if ($chars.Count -ge 20) { Ok "A-chars" "character folders=$($chars.Count)" } else { Bad "A-chars" "character folders=$($chars.Count) need>=20" }
if ($stages.Count -ge 40) { Ok "A-stages" "stage folders=$($stages.Count)" } else { Bad "A-stages" "stage folders=$($stages.Count) need>=40" }

if (Test-Path $workshop) {
    $wsDirs = @(Get-ChildItem $workshop -Directory | Where-Object {
        (Get-ChildItem $_.FullName -File -EA SilentlyContinue | Where-Object { $_.Extension -match '\.(swf|ssf)$' }) 
    })
    foreach ($w in $wsDirs) {
        $dest = Join-Path $charRoot $w.Name
        if (Test-Path $dest) { Ok "A2-$($w.Name)" "workshop char installed" }
        else { Bad "A2-$($w.Name)" "workshop char missing under expansions/character" }
    }
}

# B — every character
foreach ($c in $chars) {
    $name = $c.Name
    $folder = $c.FullName
    $id = $name
    $infoPath = Join-Path $folder "info.json"
    if (Test-Path $infoPath) {
        try {
            $info = Get-Content $infoPath -Raw | ConvertFrom-Json
            if ($info.id) { $id = [string]$info.id }
            if ($info.name -or $info.id) { Ok "B1-$name" "info.json" } else { Bad "B1-$name" "info missing name/id" }
        } catch { Bad "B1-$name" "info.json parse fail" }
    } else { Bad "B1-$name" "no info.json" }

    $swf = @(Get-ChildItem $folder -File -EA SilentlyContinue | Where-Object { $_.Extension -match '\.(swf|ssf)$' })
    if ($swf.Count -gt 0) { Ok "B2-$name" "fighter swf" } else { Bad "B2-$name" "no fighter swf" }

    foreach ($pair in @(
        @{ k = "B3"; rel = "assets\select.png"; min = 500 },
        @{ k = "B4"; rel = "assets\charselect.png"; min = 500 },
        @{ k = "B5"; rel = "assets\select_src.png"; min = 100 }
    )) {
        $p = Join-Path $folder $pair.rel
        if ((Test-Path $p) -and ((Get-Item $p).Length -ge $pair.min)) { Ok "$($pair.k)-$name" $pair.rel }
        else { Bad "$($pair.k)-$name" "missing/small $($pair.rel)" }
    }

    # Join-Path only takes 2 args on Windows PowerShell 5.1
    $wsAs = Join-Path (Join-Path $workshop $name) "costumes.as"
    $wsMetal = Join-Path (Join-Path $workshop $name) "metal.as"
    $cj = Join-Path $folder "costumes.json"
    if (Test-Path $wsAs) {
        if (-not (Test-Path $cj) -or ((Get-Item $cj).Length -lt 2000)) {
            Bad "B6-$name" "workshop costumes.as not ported"
        } else {
            try {
                $tok = Get-Content $cj -Raw | ConvertFrom-Json
                $list = if ($tok.costumes) { $tok.costumes } else { $tok }
                $colors = $list[0].paletteSwap.colors
                if ($colors -and $colors.Count -gt 0) { Ok "B6-$name" "palette costumes" }
                else { Bad "B6-$name" "costumes.json has no palette colors (hue?)" }
            } catch { Bad "B6-$name" "costumes.json parse fail" }
        }
    }
    if (Test-Path $wsMetal) {
        if (Test-Path $cj) {
            $raw = Get-Content $cj -Raw
            if ($raw -match '"metal"') { Ok "B7-$name" "metal present" } else { Bad "B7-$name" "metal.as not merged" }
        } else { Bad "B7-$name" "no costumes.json for metal" }
    }
    $wsPortrait = @(
        (Join-Path (Join-Path $workshop $name) "portrait.png"),
        (Join-Path (Join-Path $workshop $name) "PA.png")
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1
    if ($wsPortrait) {
        if (Test-Path (Join-Path $folder "PA.png")) { Ok "B8-$name" "PA.png" } else { Bad "B8-$name" "missing PA.png" }
    }
    $wsAnn = @(
        (Join-Path (Join-Path $workshop $name) "announcer.mp3"),
        (Join-Path (Join-Path $workshop $name) "annuncer.mp3")
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1
    if ($wsAnn) {
        if (Test-Path (Join-Path $folder "announcer.mp3")) { Ok "B9-$name" "announcer.mp3" }
        else { Bad "B9-$name" "missing announcer.mp3 at pack root" }
    }
}

# C — every stage
foreach ($s in $stages) {
    $name = $s.Name
    $folder = $s.FullName
    if (Test-Path (Join-Path $folder "info.json")) { Ok "C1-$name" "info.json" } else { Bad "C1-$name" "no info.json" }
    $swf = @(Get-ChildItem $folder -File -EA SilentlyContinue | Where-Object { $_.Extension -match '\.(swf|ssf)$' })
    if ($swf.Count -gt 0) { Ok "C2-$name" "stage swf" } else { Bad "C2-$name" "no stage swf" }
    $prev = Join-Path $folder "stagepreview.png"
    if ((Test-Path $prev) -and ((Get-Item $prev).Length -ge 1000)) { Ok "C3-$name" "stagepreview.png" }
    else { Bad "C3-$name" "missing/small stagepreview.png" }
}

# A6 — sample known bad songs if present
$maps = $null
if (Test-Path $mapsPath) {
    try { $maps = Get-Content $mapsPath -Raw | ConvertFrom-Json } catch {}
}
foreach ($id in @("bgm_fdbrawl", "bgm_cellgames", "bgm_china", "bgm_blizzardbuffalotheme")) {
    $swf = Join-Path $sound "$id.swf"
    if (-not (Test-Path $swf)) { continue }
    # Presence only here; full guid match is soft — fail if map guid empty
    $g = $null
    if ($maps -and $maps.music -and $maps.music.$id) { $g = $maps.music.$id.guid }
    if ($g) { Ok "A6-$id" "mapped" } else { Bad "A6-$id" "no mappings guid" }
}

$total = $pass + $fail
$pct = if ($total -gt 0) { [math]::Round(100.0 * $pass / $total, 1) } else { 0 }
Write-Host ""
Write-Host "=== THREE-PACK PORT CHECKLIST ==="
Write-Host ("pass={0} fail={1} total={2} score={3}%" -f $pass, $fail, $total, $pct)
Write-Host ""
$rows | Where-Object { $_ -like "FAIL*" } | ForEach-Object { Write-Host $_ }
if ($fail -eq 0) {
    Write-Host ""
    Write-Host "ALL CHECKS PASSED (100%)."
    exit 0
}
Write-Host ""
Write-Host "NOT DONE — score $pct% (need 100%)."
exit 1
