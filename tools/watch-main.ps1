<#
.SYNOPSIS
  Builds the Android APK by itself when GitHub's main gets new code. Changes that only touch documents are skipped.
  Meant to be run every 10 minutes by a Windows scheduled task. How to set that up: docs/launch/AUTO_BUILD_GUIDE.md

  GitHub also builds APKs (docs/design/GITHUB_BUILD_GUIDE.md), but only for a version tag or when started by hand.
  This script is still useful if you want an APK of every change on main without a tag, or a copy on a phone that is
  plugged into this PC. If tagged versions are enough, you don't need it.

.EXAMPLE
  .\tools\watch-main.ps1 -DryRun   Only say what it would do: no build, no Unity slot, nothing saved
  .\tools\watch-main.ps1           Check once, and build if there is new code
#>
[CmdletBinding()]
param(
    [switch]$DryRun,
    [string]$Root = 'C:\UnityBuilds',
    [int]$MaxAttempts = 3,
    # Tests replace these two with stand-ins, so that nothing is really built.
    [string]$BuildScript,
    [string]$SlotScript
)

$ErrorActionPreference = 'Stop'

# Documents cannot change the game.
function Test-DocumentOnly([string[]]$Files) {
    if (-not $Files) { return $false }
    foreach ($file in $Files) {
        if ($file -notmatch '^docs/|\.md$') { return $false }
    }
    return $true
}

function New-Decision([string]$Action, [string]$Reason, [string]$Record) {
    return [pscustomobject]@{ Action = $Action; Reason = $Reason; Record = $Record }
}

# What to do with the newest commit. It only decides, so it can be tested on its own.
#   $State    saved last time, or $null: commit, result (built, skipped, failed, retry), attempts, baseline
#   $HasApk   there is already an APK of this commit
#   $Changed  files changed since the baseline, or $null when there is nothing to compare with
#   Record    what to save without building ('' = save nothing)
function Get-BuildDecision([string]$Latest, $State, [bool]$HasApk, $Changed, [int]$MaxAttempts) {
    if ($State -and $State.commit -eq $Latest) {
        if ($State.result -ne 'retry') { return New-Decision 'skip' "this commit is already done ($($State.result))" '' }
        if ($State.attempts -ge $MaxAttempts) { return New-Decision 'skip' "gave up after $($State.attempts) tries" '' }
        return New-Decision 'build' "try $($State.attempts + 1) of $MaxAttempts" ''
    }
    if ($HasApk) { return New-Decision 'skip' 'there is already an APK of this commit' 'built' }
    if ($null -eq $Changed) { return New-Decision 'build' 'there is no earlier build to compare with' '' }
    $files = @($Changed)
    if ($files.Count -eq 0) { return New-Decision 'skip' 'no file changed since the last build' 'skipped' }
    if (Test-DocumentOnly $files) { return New-Decision 'skip' 'only documents changed' 'skipped' }
    return New-Decision 'build' "$($files.Count) changed file(s)" ''
}

# A test can load the functions above with ". .\tools\watch-main.ps1" without running the rest.
if ($MyInvocation.InvocationName -eq '.') { return }

$project = Split-Path $PSScriptRoot -Parent
if (-not $BuildScript) { $BuildScript = Join-Path $PSScriptRoot 'build-android.ps1' }
if (-not $SlotScript) { $SlotScript = Join-Path $PSScriptRoot 'unity-slot.ps1' }
$buildCopy = Join-Path $Root 'FlagBandits'
$apkFolder = Join-Path $Root 'APKs'
$statePath = Join-Path $Root 'watch-state.json'
$logPath = Join-Path $Root 'watch.log'
$slotName = 'auto-build'

# The task has no window anyone watches: git must fail instead of waiting for a password.
$env:GIT_TERMINAL_PROMPT = '0'
$env:GCM_INTERACTIVE = 'never'

function Write-Log([string]$text) {
    Write-Host $text
    if ($DryRun) { return }
    # Do not repeat the same line every 10 minutes, for example while there is no internet.
    if ((Test-Path -LiteralPath $logPath) -and "$(Get-Content -LiteralPath $logPath -Tail 1)".EndsWith("  $text")) { return }
    Add-Content -LiteralPath $logPath -Value "$(Get-Date -Format 'yyyy-MM-dd HH:mm')  $text" -Encoding utf8
    if ((Get-Item -LiteralPath $logPath).Length -gt 200KB) {
        $last = Get-Content -LiteralPath $logPath -Tail 500
        Set-Content -LiteralPath $logPath -Value $last -Encoding utf8
    }
}

function Invoke-Git([string]$folder, [string[]]$gitArgs) {
    $ErrorActionPreference = 'Continue'
    $output = & git -C $folder @gitArgs
    if ($LASTEXITCODE -ne 0) { throw "git $($gitArgs -join ' ') failed (code $LASTEXITCODE)" }
    return $output
}

function Read-State {
    if (-not (Test-Path -LiteralPath $statePath)) { return $null }
    try { return Get-Content -LiteralPath $statePath -Raw | ConvertFrom-Json }
    catch { return $null } # a half-written file is the same as no file
}

function Save-State([string]$commit, [string]$result, [int]$attempts, [string]$baseline) {
    [pscustomobject]@{ commit = $commit; result = $result; attempts = $attempts; baseline = $baseline } |
        ConvertTo-Json | Set-Content -LiteralPath $statePath -Encoding utf8
}

# The commit of the newest APK, from its file name FlagBandits_<date>_<time>_<commit>.apk.
function Get-NewestApkCommit {
    $apk = Get-ChildItem -LiteralPath $apkFolder -Filter 'FlagBandits_*.apk' -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if ($apk -and $apk.BaseName -match '_([0-9a-f]{7,40})$') { return $Matches[1] }
    return $null
}

# Files changed between two commits in the build copy, or $null if it cannot tell.
function Get-ChangedFiles([string]$from, [string]$to) {
    if (-not $from -or -not (Test-Path -LiteralPath (Join-Path $buildCopy '.git'))) { return $null }
    $ErrorActionPreference = 'Continue'
    # --no-renames: a script moved into docs/ must still count as a change of the game.
    $files = & git -C $buildCopy diff --name-only --no-renames $from $to 2>$null
    if ($LASTEXITCODE -ne 0) { return $null }
    return , @($files) # the comma keeps an empty list from turning into $null
}

$lock = $null
try {
    New-Item -ItemType Directory -Force -Path $Root | Out-Null

    if (-not $DryRun) {
        # Only the main project folder has the right Photon settings. A worktree copy has its own version name,
        # and its APK could not meet other players.
        $photon = Join-Path $project 'Assets\Photon\Fusion\Resources\PhotonAppSettings.asset'
        if (-not (Test-Path -LiteralPath $photon) -or (Select-String -LiteralPath $photon -Pattern 'AppVersion:\s*dev-' -Quiet)) {
            throw "Run this from the main project folder. $project has no Photon settings of its own."
        }
        # Never twice at once. Windows frees the lock even if the script is killed.
        try { $lock = [System.IO.File]::Open((Join-Path $Root 'watch.lock'), 'OpenOrCreate', 'ReadWrite', 'None') }
        catch { Write-Host 'Another check is already running.'; exit 0 }
    }

    # The newest commit on main. The build copy is nobody's workspace, so fetching there is safe.
    # Before the first build there is no build copy, and asking GitHub changes nothing in the project.
    if (Test-Path -LiteralPath (Join-Path $buildCopy '.git')) {
        Invoke-Git $buildCopy @('fetch', '--quiet', '--prune', 'origin') | Out-Null
        $latest = "$(Invoke-Git $buildCopy @('rev-parse', '--verify', 'origin/main^{commit}'))"
    }
    else {
        $latest = ("$(Invoke-Git $project @('ls-remote', 'origin', 'refs/heads/main'))" -split '\s+')[0]
        if (-not $latest) { throw 'GitHub has no main branch.' }
    }
    $short = $latest.Substring(0, 7)

    $state = Read-State
    $baseline = if ($state -and $state.baseline) { $state.baseline } else { Get-NewestApkCommit }
    $hasApk = [bool](Get-ChildItem -LiteralPath $apkFolder -Filter "FlagBandits_*_$short.apk" -ErrorAction SilentlyContinue)
    $changed = Get-ChangedFiles $baseline $latest
    $decision = Get-BuildDecision $latest $state $hasApk $changed $MaxAttempts

    if ($DryRun) {
        $from = if ($baseline) { "$baseline".Substring(0, 7) } else { 'nothing' }
        Write-Host "DRY RUN: newest main is $short, compared with $from"
        Write-Host "DRY RUN: would $($decision.Action.ToUpper()) - $($decision.Reason)"
        foreach ($file in @($changed) | Where-Object { $_ } | Select-Object -First 15) { Write-Host "           $file" }
        exit 0
    }

    if ($decision.Action -eq 'skip') {
        if ($decision.Record) {
            Save-State $latest $decision.Record 0 $latest
            Write-Log "$short skipped: $($decision.Reason)"
        }
        exit 0
    }

    # One of the two Unity slots (docs/PARALLEL_RUN.md). The slot is tied to the build copy, so that it is not
    # taken away while Unity is building there.
    & $SlotScript take $slotName -WaitSeconds 0 -Project $buildCopy
    if ($LASTEXITCODE -ne 0) {
        Write-Log "$short waits: no free Unity slot or not enough memory"
        exit 0
    }

    try {
        Write-Log "$short building: $($decision.Reason)"
        $startedAt = Get-Date
        $ErrorActionPreference = 'Continue'
        $output = & powershell.exe -NoProfile -ExecutionPolicy Bypass -File $BuildScript -Commit $latest -Root $Root 2>&1 |
            ForEach-Object { "$_" }
        $code = $LASTEXITCODE
        $ErrorActionPreference = 'Stop'
        $output | Set-Content -LiteralPath (Join-Path $Root 'watch-last-build.txt') -Encoding utf8

        if ($code -eq 0) {
            Save-State $latest 'built' 0 $latest
            Write-Log "$short built"
        }
        elseif ($code -eq 2) {
            Write-Log "$short waits: another build is running"
        }
        else {
            # Unity writes a log only once it runs. With a log, the same code would fail again, so wait for a new
            # commit. Without one (no memory, no network...) try again later.
            $unityRan = Get-ChildItem -LiteralPath (Join-Path $apkFolder 'logs') -Filter "FlagBandits_*_$short.log" -ErrorAction SilentlyContinue |
                Where-Object { $_.LastWriteTime -ge $startedAt }
            if ($unityRan) {
                Save-State $latest 'failed' 0 $latest
                Write-Log "$short BUILD FAILED, see $($unityRan[0].FullName)"
            }
            else {
                $attempts = if ($state -and $state.commit -eq $latest) { $state.attempts + 1 } else { 1 }
                Save-State $latest 'retry' $attempts $baseline
                Write-Log "$short did not build (try $attempts of $MaxAttempts), see $Root\watch-last-build.txt"
            }
        }
    }
    finally {
        & $SlotScript release $slotName
    }
    exit 0
}
catch {
    Write-Log "Could not check: $($_.Exception.Message)"
    exit 1
}
finally {
    if ($lock) { $lock.Dispose() }
}
