# Prepares a worktree for Unity during a parallel run (docs/PARALLEL_RUN.md). Run it once, inside the worktree,
# before its first Unity start:   .\tools\setup-worktree.ps1 weapons
param([Parameter(Mandatory = $true)][ValidatePattern('^[a-z0-9-]+$')][string]$Track)

$ErrorActionPreference = 'Stop'
$here = Split-Path $PSScriptRoot -Parent
$gitDir = (& git -C $here rev-parse --path-format=absolute --git-common-dir).Trim()
$main = (Split-Path $gitDir -Parent).Replace('/', '\')
if ($here.TrimEnd('\') -eq $main.TrimEnd('\')) { throw 'This is the main folder. Run it inside a worktree.' }

# 1. Photon settings are gitignored. The version name keeps the online rooms of the tracks apart.
$photon = 'Assets\Photon\Fusion\Resources\PhotonAppSettings.asset'
foreach ($file in $photon, "$photon.meta") {
    Copy-Item -LiteralPath (Join-Path $main $file) -Destination (Join-Path $here $file) -Force
}
$target = Join-Path $here $photon
$text = [IO.File]::ReadAllText($target)
$changed = [regex]::Replace($text, '(?m)^(\s*AppVersion:)[^\r\n]*', "`$1 dev-$Track")
if ($changed -eq $text -and $text -notmatch "AppVersion: dev-$Track") { throw 'AppVersion not found in the Photon settings.' }
[IO.File]::WriteAllText($target, $changed)
Write-Host "Photon settings copied, version name: dev-$Track"

# 2. The imported files save a long first import. They can only be copied while Unity is closed in the main folder.
$library = Join-Path $here 'Library'
if (Test-Path (Join-Path $library 'ArtifactDB')) { Write-Host 'Library is already here.'; exit 0 }
if (Test-Path (Join-Path $main 'Temp\UnityLockfile')) {
    try { [IO.File]::Open((Join-Path $main 'Temp\UnityLockfile'), 'Open', 'ReadWrite', 'None').Close() }
    catch { Write-Host 'Unity is open in the main folder, so nothing was copied. The first start will import everything.'; exit 0 }
}
$timer = [Diagnostics.Stopwatch]::StartNew()
& robocopy (Join-Path $main 'Library') $library /E /MT:8 /R:1 /W:1 /XD Bee BurstCache /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw "Copying the Library failed (robocopy $LASTEXITCODE)." }
Write-Host ("Library copied in {0:N0} s." -f $timer.Elapsed.TotalSeconds)
exit 0
