<#
.SYNOPSIS
  Builds the Android APK of the newest code on GitHub, in a separate copy of the project.
  You can keep using Unity in your own project while it runs.

.EXAMPLE
  .\tools\build-android.ps1              Build the newest commit on main
  .\tools\build-android.ps1 -Force       Build it again even if that commit already has an APK
  .\tools\build-android.ps1 -Commit abc  Build one specific commit
  .\tools\build-android.ps1 -MinFreeGB 0 Skip the free memory check (the PC may get very slow)

  Plan and explanation: docs/design/ANDROID_BUILD_PIPELINE.md
#>
[CmdletBinding()]
param(
    [string]$Commit = 'origin/main',
    [string]$Root = 'C:\UnityBuilds',
    [int]$Keep = 5,
    [double]$MinFreeGB = 3,
    [switch]$Force
)

$ErrorActionPreference = 'Stop'
$workProject = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$buildCopy = Join-Path $Root 'FlagBandits'
$apkFolder = Join-Path $Root 'APKs'
$logFolder = Join-Path $apkFolder 'logs'
$marker = Join-Path $buildCopy '.git\flagbandits-build-copy'
$script:logFile = $null
$script:allCores = $null
$oldTemp = $env:TEMP
$oldTmp = $env:TMP

function Write-Step([string]$text) {
    Write-Host "[$(Get-Date -Format 'HH:mm:ss')] $text" -ForegroundColor Cyan
}

function Invoke-Git([string]$folder, [string[]]$gitArgs) {
    # Git writes normal progress to the error stream, which must not stop the script.
    $ErrorActionPreference = 'Continue'
    $output = & git -C $folder @gitArgs
    if ($LASTEXITCODE -ne 0) { throw "git $($gitArgs -join ' ') failed (code $LASTEXITCODE)" }
    return $output
}

function Show-Notification([string]$title, [string]$text) {
    try {
        [void][Windows.UI.Notifications.ToastNotificationManager, Windows.UI.Notifications, ContentType = WindowsRuntime]
        $xml = [Windows.UI.Notifications.ToastNotificationManager]::GetTemplateContent([Windows.UI.Notifications.ToastTemplateType]::ToastText02)
        $lines = $xml.GetElementsByTagName('text')
        [void]$lines.Item(0).AppendChild($xml.CreateTextNode($title))
        [void]$lines.Item(1).AppendChild($xml.CreateTextNode($text))
        $app = '{1AC14E77-02E7-4E5D-B744-2EB1AE5198B7}\WindowsPowerShell\v1.0\powershell.exe'
        [Windows.UI.Notifications.ToastNotificationManager]::CreateToastNotifier($app).Show([Windows.UI.Notifications.ToastNotification]::new($xml))
    }
    catch { Write-Host "Could not show a notification: $($_.Exception.Message)" -ForegroundColor Yellow }
}

function Test-Apk([string]$path, [datetime]$startedAt) {
    if (-not (Test-Path -LiteralPath $path)) { throw 'Unity reported success, but there is no APK.' }
    if ((Get-Item -LiteralPath $path).LastWriteTime -lt $startedAt) { throw 'The APK is older than this build.' }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [System.IO.Compression.ZipFile]::OpenRead($path)
    try {
        $names = $zip.Entries | ForEach-Object { $_.FullName }
        foreach ($needed in 'AndroidManifest.xml', 'lib/arm64-v8a/libil2cpp.so') {
            if ($names -notcontains $needed) { throw "The APK is incomplete: $needed is missing." }
        }
    }
    finally { $zip.Dispose() }
}

function Copy-ToPhone([string]$apk, [string]$unityVersion) {
    $adb = "C:\Program Files\Unity\Hub\Editor\$unityVersion\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe"
    if (-not (Test-Path -LiteralPath $adb)) { return 'adb not found, not copied to a phone' }

    $ErrorActionPreference = 'Continue'
    $lines = @(& $adb devices | Select-Object -Skip 1 | Where-Object { $_ -match '\S' })
    $ready = @($lines | Where-Object { $_ -match '^(\S+)\s+device$' } | ForEach-Object { ($_ -split '\s+')[0] })
    if ($ready.Count -eq 0) {
        if ($lines -match 'unauthorized') { return 'phone found, but allow USB debugging on its screen first' }
        return 'no phone connected'
    }
    $copied = 0
    foreach ($phone in $ready) {
        & $adb -s $phone push $apk '/sdcard/Download/' | Out-Null
        if ($LASTEXITCODE -eq 0) { $copied++ }
    }
    if ($copied -eq 0) { return 'copying to the phone failed' }
    return "copied to Downloads on $copied phone(s), tap it in File Manager to install"
}

# The build runs next to your open Unity editor, so it only gets half the processor cores and gives way to
# everything else.
function Set-Gentle([bool]$gentle) {
    $me = Get-Process -Id $PID
    $half = [int64]([math]::Pow(2, [math]::Max(1, [math]::Floor([Environment]::ProcessorCount / 2))) - 1)
    if ($gentle) {
        $script:allCores = $me.ProcessorAffinity
        $me.PriorityClass = 'BelowNormal'
        $me.ProcessorAffinity = [IntPtr]$half
    }
    elseif ($script:allCores) {
        $me.PriorityClass = 'Normal'
        $me.ProcessorAffinity = $script:allCores
    }
}

function Assert-FreeMemory {
    $free = [math]::Round((Get-CimInstance Win32_PerfFormattedData_PerfOS_Memory).AvailableMBytes / 1024, 1)
    if ($free -ge $MinFreeGB) { return }
    throw "Only $free GB of memory is free, the build needs about $MinFreeGB GB. Close Chrome, VS Code or Unity and try again."
}

function Remove-OldApks {
    $old = Get-ChildItem -LiteralPath $apkFolder -Filter 'FlagBandits_*.apk' | Sort-Object LastWriteTime -Descending | Select-Object -Skip $Keep
    $old | Remove-Item -Confirm:$false
    Get-ChildItem -LiteralPath $logFolder -Filter 'FlagBandits_*.log' | Sort-Object LastWriteTime -Descending |
        Select-Object -Skip ($Keep * 2) | Remove-Item -Confirm:$false
}

New-Item -ItemType Directory -Force -Path $apkFolder, $logFolder | Out-Null

# 1. Lock. Windows frees it by itself if the script crashes or is closed.
try { $lock = [System.IO.File]::Open((Join-Path $Root 'build.lock'), 'OpenOrCreate', 'ReadWrite', 'None') }
catch {
    Write-Host 'Another build is already running. Wait for it to finish.' -ForegroundColor Yellow
    exit 2
}

try {
    $startedAt = Get-Date

    # 2. The build copy. It gets reset to match GitHub, so never touch a folder this script did not create.
    if (-not (Test-Path -LiteralPath $buildCopy)) {
        Write-Step 'First run: downloading a second copy of the project'
        $url = Invoke-Git $workProject @('remote', 'get-url', 'origin')
        Invoke-Git $Root @('clone', '--quiet', $url, 'FlagBandits') | Out-Null
        Set-Content -LiteralPath $marker -Value 'Made by tools/build-android.ps1. Do not work in this folder.' -Encoding utf8
    }
    if (-not (Test-Path -LiteralPath $marker)) {
        throw "$buildCopy was not made by this script (or its first download was interrupted). Look inside, then delete or rename it."
    }

    Write-Step 'Getting the newest code from GitHub'
    Invoke-Git $buildCopy @('fetch', '--quiet', '--prune', 'origin') | Out-Null
    $sha = Invoke-Git $buildCopy @('rev-parse', '--verify', "$Commit^{commit}")
    $short = Invoke-Git $buildCopy @('rev-parse', '--short=7', $sha)
    $versionCode = Invoke-Git $buildCopy @('rev-list', '--count', $sha)
    $subject = Invoke-Git $buildCopy @('log', '-1', '--format=%s', $sha)
    Write-Host "           Commit $short : $subject"

    $existing = Get-ChildItem -LiteralPath $apkFolder -Filter "FlagBandits_*_$short.apk" |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1
    if ($existing -and -not $Force) {
        Write-Host "Already built: $($existing.FullName)" -ForegroundColor Green
        Write-Host "Phone: $(Copy-ToPhone $existing.FullName ((Get-Content (Join-Path $buildCopy 'ProjectSettings\ProjectVersion.txt') -TotalCount 1) -replace '^.*:\s*', ''))"
        exit 0
    }

    $name = "FlagBandits_$(Get-Date -Format 'yyyy-MM-dd_HHmm')_$short"
    $script:logFile = Join-Path $logFolder "$name.log"

    Assert-FreeMemory

    # 3. Match that commit exactly. Ignored files stay, so Unity's Library cache is kept and builds are faster.
    Invoke-Git $buildCopy @('reset', '--quiet', '--hard', $sha) | Out-Null
    Invoke-Git $buildCopy @('clean', '--quiet', '-fd') | Out-Null
    Invoke-Git $buildCopy @('lfs', 'pull') | Out-Null

    # 4. Files that are not on GitHub: the private Photon settings and the build helper.
    $photon = 'Assets\Photon\Fusion\Resources\PhotonAppSettings.asset'
    foreach ($file in $photon, "$photon.meta") {
        $source = Join-Path $workProject $file
        if (-not (Test-Path -LiteralPath $source)) { throw "Missing $source. Set the Photon App ID in Fusion Hub first." }
        Copy-Item -LiteralPath $source -Destination (Join-Path $buildCopy $file) -Force
    }
    $helperFolder = Join-Path $buildCopy 'Assets\Editor\BuildPipeline'
    New-Item -ItemType Directory -Force -Path $helperFolder | Out-Null
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'AndroidBuild.cs') -Destination $helperFolder -Force

    # 5. Build. The old APKs stay untouched until this one has passed its checks.
    Write-Step 'Unity is building in the background. The first time can take half an hour, later about 10 minutes.'
    $unity = Join-Path $env:LOCALAPPDATA 'Unity\bin\unity.exe'
    if (-not (Test-Path -LiteralPath $unity)) { throw "Unity CLI not found at $unity" }
    $tempApk = Join-Path $Root 'output\FlagBandits.apk'
    if (Test-Path -LiteralPath $tempApk) { Remove-Item -LiteralPath $tempApk -Confirm:$false }
    # Gradle's Java opens a local connection through a file in the temp folder. Windows refuses that in the normal
    # temp folder when this runs inside some apps ("Unable to establish loopback connection").
    $tempFolder = Join-Path $Root 'temp'
    New-Item -ItemType Directory -Force -Path $tempFolder | Out-Null
    $env:TEMP = $tempFolder
    $env:TMP = $tempFolder
    Set-Gentle $true
    & $unity build $buildCopy --target Android --execute-method AndroidBuild.Run --output $tempApk `
        --args "-gameCommit $short -gameVersionCode $versionCode" --log-file $script:logFile `
        --no-tail --allow-dirty-build --no-provenance --non-interactive --no-banner | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Unity could not build the APK (code $LASTEXITCODE)." }

    # 6. Check, 7. deliver.
    Test-Apk $tempApk $startedAt
    $apk = Join-Path $apkFolder "$name.apk"
    Move-Item -LiteralPath $tempApk -Destination $apk
    $unityVersion = (Get-Content (Join-Path $buildCopy 'ProjectSettings\ProjectVersion.txt') -TotalCount 1) -replace '^.*:\s*', ''
    $phone = Copy-ToPhone $apk $unityVersion
    Remove-OldApks

    # 8. Report.
    $minutes = [math]::Round(((Get-Date) - $startedAt).TotalMinutes, 1)
    $size = [math]::Round((Get-Item -LiteralPath $apk).Length / 1MB, 1)
    Write-Host ''
    Write-Host "APK ready in $minutes min ($size MB)" -ForegroundColor Green
    Write-Host "  File:  $apk"
    Write-Host "  Phone: $phone"
    Show-Notification 'Flag Bandits: APK ready' "$short - $phone"
    exit 0
}
catch {
    Write-Host ''
    Write-Host "BUILD FAILED: $($_.Exception.Message)" -ForegroundColor Red
    if ($script:logFile -and (Test-Path -LiteralPath $script:logFile)) {
        Select-String -LiteralPath $script:logFile -Pattern 'error CS\d+', 'BuildFailedException', '^Execution failed for task', '^java\.\S+(Exception|Error)' |
            Select-Object -ExpandProperty Line -Unique | Select-Object -First 8 | ForEach-Object { Write-Host "  $_" }
        Write-Host "  Full log: $script:logFile"
    }
    Write-Host '  Your older APKs are still there.'
    Show-Notification 'Flag Bandits: build failed' $_.Exception.Message
    exit 1
}
finally {
    Set-Gentle $false
    $env:TEMP = $oldTemp
    $env:TMP = $oldTmp
    $lock.Dispose()
}
