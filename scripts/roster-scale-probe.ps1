# Launch Shell Build and sample Process.Responding through Title → Versus CSS.
# Writes proof lines to expansions/state/roster-scale-probe.log
param(
    [string]$BuildRoot = "C:\Users\glwex\Documents\GitHub\SSF2 Shell Base\Build",
    [string]$Label = "real",
    [int]$BootTimeoutSec = 90,
    [int]$CssWaitSec = 45
)
$ErrorActionPreference = "Stop"
$exe = Join-Path $BuildRoot "SSF2.exe"
$state = Join-Path $BuildRoot "expansions\state"
$logGame = Join-Path $state "game.log"
$probeLog = Join-Path $state "roster-scale-probe.log"
$mm = $state  # cmd.json / bridge files live in expansions/state

function Write-Probe([string]$msg) {
    $line = "[{0}] [{1}] {2}" -f (Get-Date -Format "HH:mm:ss.fff"), $Label, $msg
    Add-Content -LiteralPath $probeLog -Value $line
    Write-Host $line
}

function Sample-Responding([System.Diagnostics.Process]$p) {
    try {
        $p.Refresh()
        return [bool]$p.Responding
    } catch { return $false }
}

Get-Process SSF2,adl -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Seconds 1
if (Test-Path $logGame) {
    Copy-Item $logGame ($logGame + ".bak-probe") -Force -ErrorAction SilentlyContinue
    Clear-Content $logGame -ErrorAction SilentlyContinue
}
Remove-Item (Join-Path $mm "cmd.json") -Force -ErrorAction SilentlyContinue
# Skip intro for faster CSS
$boot = Join-Path $state "boot.json"
@{
    writtenUtc = (Get-Date).ToUniversalTime().ToString("o")
    bootIntro = "skip"
    attractMode = $false
} | ConvertTo-Json | Set-Content -LiteralPath $boot -Encoding UTF8

Write-Probe "launch $exe"
$proc = Start-Process -FilePath $exe -WorkingDirectory $BuildRoot -PassThru
$nrHits = 0
$samples = 0
$t0 = Get-Date
$titleAt = $null
$cssAt = $null
$disclaimerAt = $null

while (((Get-Date) - $t0).TotalSeconds -lt $BootTimeoutSec) {
    Start-Sleep -Milliseconds 250
    if ($proc.HasExited) {
        Write-Probe "FAIL process exited code=$($proc.ExitCode)"
        exit 2
    }
    $ok = Sample-Responding $proc
    $samples++
    if (-not $ok) { $nrHits++ }
    $tail = ""
    if (Test-Path $logGame) {
        $tail = Get-Content $logGame -Tail 40 -ErrorAction SilentlyContinue | Out-String
    }
    if (-not $disclaimerAt -and $tail -match "Disclaimer|css\.loadFinish|finish cbs") {
        $disclaimerAt = (Get-Date) - $t0
        Write-Probe ("Disclaimer-ish Responding={0} t={1:N2}s nrHits={2}" -f $ok, $disclaimerAt.TotalSeconds, $nrHits)
    }
    if (-not $titleAt -and ($tail -match "TitleMenu|openscreen home|MainMenu" -or ((Get-Date) - $t0).TotalSeconds -gt 25)) {
        $titleAt = (Get-Date) - $t0
        Write-Probe ("Title window t={0:N2}s Responding={1} nrHits={2}" -f $titleAt.TotalSeconds, $ok, $nrHits)
        # Open Versus CSS via stream cmd
        $cmd = @{
            op = "openscreen"
            screen = "versus_css"
            cmdId = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds().ToString() + "-probe"
            writtenUtc = (Get-Date).ToUniversalTime().ToString("o")
            bootIntro = "skip"
        } | ConvertTo-Json -Compress
        $cmdPath = Join-Path $mm "cmd.json"
        Set-Content -LiteralPath $cmdPath -Value $cmd -Encoding UTF8
        Write-Probe "cmd openscreen versus_css"
    }
    if ($titleAt -and -not $cssAt) {
        if ($tail -match "css_editor\] show|css warm budget|css warm sync|applySaved fixture|defer-icons via=roster-scale|VSMenu") {
            $cssAt = (Get-Date) - $t0
            Write-Probe ("CSS signal t={0:N2}s Responding={1} nrHits={2}" -f $cssAt.TotalSeconds, $ok, $nrHits)
            # Keep sampling a bit after CSS
            $cssDeadline = (Get-Date).AddSeconds([Math]::Min($CssWaitSec, 20))
            while ((Get-Date) -lt $cssDeadline) {
                Start-Sleep -Milliseconds 250
                $ok = Sample-Responding $proc
                $samples++
                if (-not $ok) { $nrHits++ }
            }
            break
        }
        if (((Get-Date) - $t0).TotalSeconds -gt ($titleAt.TotalSeconds + $CssWaitSec)) {
            Write-Probe "WARN no CSS log signal; sampling anyway"
            break
        }
    }
}

$okFinal = Sample-Responding $proc
# Grep game.log for proof lines
$idx = ""
$warm = ""
$apply = ""
$hash = ""
if (Test-Path $logGame) {
    $all = Get-Content $logGame -ErrorAction SilentlyContinue
    $idx = ($all | Select-String -Pattern "roster_index" | Select-Object -Last 5) -join " | "
    $warm = ($all | Select-String -Pattern "css warm" | Select-Object -Last 5) -join " | "
    $apply = ($all | Select-String -Pattern "applySaved|fixture pages" | Select-Object -Last 5) -join " | "
    $hash = ($all | Select-String -Pattern "css_editor\] show|hash=" | Select-Object -Last 5) -join " | "
}
Write-Probe ("DONE Responding={0} nrHits={1}/{2} samples idx=[{3}]" -f $okFinal, $nrHits, $samples, $idx)
Write-Probe ("warm=[{0}]" -f $warm)
Write-Probe ("apply=[{0}]" -f $apply)
Write-Probe ("hash=[{0}]" -f $hash)
if ($nrHits -gt 0) {
    Write-Probe "FAIL nrHits>0"
    exit 1
}
Write-Probe "PASS Responding always true"
exit 0
