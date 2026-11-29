# Live Bangmaster: open Versus CSS, write pick-probe.json, expect pick-probe.result.txt OK.
# Also samples Process.Responding so roster-scale CSS stays green.
param(
    [string]$BuildRoot = "C:\Users\glwex\Documents\GitHub\SSF2 Shell Base\Build",
    [string]$RosterId = "len",
    [string]$Label = "pick",
    [int]$BootTimeoutSec = 90,
    [int]$CssWaitSec = 45,
    [int]$ProbeWaitSec = 25
)
$ErrorActionPreference = "Stop"
$exe = Join-Path $BuildRoot "SSF2.exe"
$state = Join-Path $BuildRoot "expansions\state"
$logGame = Join-Path $state "game.log"
$probeLog = Join-Path $state "expansion-pick-probe.log"
$probeReq = Join-Path $state "pick-probe.json"
$probeRes = Join-Path $state "pick-probe.result.txt"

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
if (Test-Path $probeLog) { Clear-Content $probeLog -ErrorAction SilentlyContinue }
if (Test-Path $logGame) {
    Copy-Item $logGame ($logGame + ".bak-pick-probe") -Force -ErrorAction SilentlyContinue
    Clear-Content $logGame -ErrorAction SilentlyContinue
}
Remove-Item (Join-Path $state "cmd.json") -Force -ErrorAction SilentlyContinue
Remove-Item $probeReq,$probeRes -Force -ErrorAction SilentlyContinue

@{
    writtenUtc = (Get-Date).ToUniversalTime().ToString("o")
    bootIntro = "skip"
    attractMode = $false
} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $state "boot.json") -Encoding UTF8

Write-Probe "launch $exe rosterId=$RosterId"
$proc = Start-Process -FilePath $exe -WorkingDirectory $BuildRoot -PassThru
$nrHits = 0
$samples = 0
$t0 = Get-Date
$titleAt = $null
$cssAt = $null
$probeAt = $null
$result = $null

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
        $tail = Get-Content $logGame -Tail 60 -ErrorAction SilentlyContinue | Out-String
    }
    if (-not $titleAt -and ($tail -match "TitleMenu|openscreen home|MainMenu" -or ((Get-Date) - $t0).TotalSeconds -gt 25)) {
        $titleAt = (Get-Date) - $t0
        Write-Probe ("Title t={0:N2}s Responding={1} nrHits={2}" -f $titleAt.TotalSeconds, $ok, $nrHits)
        $cmd = @{
            op = "openscreen"
            screen = "versus_css"
            cmdId = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds().ToString() + "-pick"
            writtenUtc = (Get-Date).ToUniversalTime().ToString("o")
            bootIntro = "skip"
        } | ConvertTo-Json -Compress
        Set-Content -LiteralPath (Join-Path $state "cmd.json") -Value $cmd -Encoding UTF8
        Write-Probe "cmd openscreen versus_css"
    }
    if ($titleAt -and -not $cssAt) {
        # Wait for probe watch arm (MENU_SHOW noted live CSS) so PA refresh has a menu.
        if ($tail -match "pick_ready\] probe watch arm") {
            $cssAt = (Get-Date) - $t0
            Write-Probe ("CSS probe-watch t={0:N2}s Responding={1} nrHits={2}" -f $cssAt.TotalSeconds, $ok, $nrHits)
            Start-Sleep -Milliseconds 500
            @{ id = $RosterId; writtenUtc = (Get-Date).ToUniversalTime().ToString("o") } |
                ConvertTo-Json -Compress |
                Set-Content -LiteralPath $probeReq -Encoding UTF8
            Write-Probe "wrote pick-probe.json id=$RosterId"
            $probeAt = Get-Date
        }
        elseif (((Get-Date) - $t0).TotalSeconds -gt ($titleAt.TotalSeconds + $CssWaitSec)) {
            Write-Probe "WARN no CSS log; writing probe anyway"
            $cssAt = (Get-Date) - $t0
            @{ id = $RosterId; writtenUtc = (Get-Date).ToUniversalTime().ToString("o") } |
                ConvertTo-Json -Compress |
                Set-Content -LiteralPath $probeReq -Encoding UTF8
            $probeAt = Get-Date
        }
    }
    if ($probeAt -and -not $result) {
        if (Test-Path $probeRes) {
            $tmp = @(Get-Content $probeRes)
            $joined = ($tmp -join " | ")
            # First write may be mid-decode FAIL; wait for probe-ready OK or timeout.
            if ($joined -match "via=probe-ready" -or $tmp[-1].Trim() -eq "OK") {
                $result = $tmp
                Write-Probe ("probe result: " + $joined)
                break
            }
            Write-Probe ("probe interim: " + $joined)
        }
        if (((Get-Date) - $probeAt).TotalSeconds -gt $ProbeWaitSec) {
            if (Test-Path $probeRes) {
                $result = @(Get-Content $probeRes)
                Write-Probe ("probe timeout result: " + ($result -join " | "))
            } else {
                Write-Probe "FAIL probe timeout (${ProbeWaitSec}s)"
            }
            break
        }
        $ok = Sample-Responding $proc
        $samples++
        if (-not $ok) { $nrHits++ }
    }
}

Get-Process SSF2 -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500

$gameTail = @()
if (Test-Path $logGame) {
    $gameTail = Select-String -Path $logGame -Pattern "pick_ready|announcer\] (alias|play|fallback)|folder UI HIT|roster_index\] applied" |
        ForEach-Object { $_.Line } |
        Select-Object -Last 40
    $gameTail | ForEach-Object { Write-Probe "game $_" }
}

$last = if ($result) { $result[-1].Trim() } else { "MISSING" }
$paintOk = $false
$annOk = $false
$marioStorm = 0
if (Test-Path $logGame) {
    $paintOk = [bool](Select-String -Path $logGame -Pattern ("pick_ready\] pa_paint id=" + [regex]::Escape($RosterId) + ".*surface=folder") -Quiet)
    $annOk = [bool](Select-String -Path $logGame -Pattern ("announcer\] (play name=taunt_" + [regex]::Escape($RosterId) + "|alias id=" + [regex]::Escape($RosterId) + ")") -Quiet)
    $hudOk = [bool](Select-String -Path $logGame -Pattern ("pick_ready\] hud id=" + [regex]::Escape($RosterId) + ".*series=(?!null|smash_symbol)\S+") -Quiet)
    if (-not $hudOk -and $result) {
        $hudOk = [bool](($result -join " ") -match "hud=1")
    }
    $costumeOk = [bool](Select-String -Path $logGame -Pattern ("pick_ready\] pa_paint id=" + [regex]::Escape($RosterId) + ".*via=costume") -Quiet)
    if (-not $costumeOk -and $result) {
        $costumeOk = [bool](($result -join " ") -match "costume=1")
    }
    $marioStorm = @(Select-String -Path $logGame -Pattern "pick_ready\] id=mario").Count
}
$pass = ($last -eq "OK") -and $paintOk -and $annOk -and $hudOk -and $costumeOk -and ($nrHits -eq 0) -and ($marioStorm -eq 0)
Write-Probe ("Responding samples={0} nrHits={1} result={2} paintFolder={3} ann={4} hud={5} costumePaint={6} marioStorm={7}" -f $samples, $nrHits, $last, $paintOk, $annOk, $hudOk, $costumeOk, $marioStorm)
if ($pass) {
    Write-Probe "PASS pack charselect PA + HUD name/series + costume folder PA + announcer + Responding"
    exit 0
}
Write-Probe "FAIL last=$last nrHits=$nrHits paintFolder=$paintOk ann=$annOk hud=$hudOk costumePaint=$costumeOk marioStorm=$marioStorm"
exit 1
