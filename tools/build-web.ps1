<#
.SYNOPSIS
  Builds the web (WebGL) version of the project in this folder. Nothing is uploaded.
  Unity must not have this folder open.

.EXAMPLE
  .\tools\build-web.ps1               Release build into C:\UnityBuilds\web
  .\tools\build-web.ps1 -Development  Readable errors in the browser console, bigger and slower
  node .\tools\serve-web.js           Then open http://localhost:8070

  More: tools/WEB_BUILD.md
#>
[CmdletBinding()]
param(
    [string]$Root = 'C:\UnityBuilds',
    [double]$MinFreeGB = 4,
    [switch]$Development
)

$ErrorActionPreference = 'Stop'
$project = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$webFolder = Join-Path $Root 'web'
# Unity names the build files after the folder, so the temporary folder is called "web" too.
$tempFolder = Join-Path $Root 'output\web'
$logFolder = Join-Path $Root 'web-logs'
$marker = 'flagbandits-web-build.txt'
$editorFolder = Join-Path $project 'Assets\Editor'
$helperFolder = Join-Path $editorFolder 'BuildPipeline'
$hadEditorFolder = Test-Path -LiteralPath $editorFolder
$hadHelperFolder = Test-Path -LiteralPath $helperFolder
$logFile = $null
$lock = $null
$allCores = $null

function Write-Step([string]$text) {
    Write-Host "[$(Get-Date -Format 'HH:mm:ss')] $text" -ForegroundColor Cyan
}

function Get-FreeGB {
    [math]::Round((Get-CimInstance Win32_PerfFormattedData_PerfOS_Memory).AvailableMBytes / 1024, 1)
}

function Assert-NotOpen {
    $lockFile = Join-Path $project 'Temp\UnityLockfile'
    if (-not (Test-Path -LiteralPath $lockFile)) { return }
    try { [IO.File]::Open($lockFile, 'Open', 'ReadWrite', 'None').Close() }
    catch { throw "Unity has $project open. Close it first." }
}

function Remove-OwnBuild([string]$folder) {
    if (-not (Test-Path -LiteralPath $folder)) { return }
    if (-not (Test-Path -LiteralPath (Join-Path $folder $marker))) {
        throw "$folder was not made by this script. Look inside, then delete or rename it."
    }
    Remove-Item -LiteralPath $folder -Recurse -Force -Confirm:$false
}

New-Item -ItemType Directory -Force -Path $Root, $logFolder, (Split-Path $tempFolder) | Out-Null

# Same lock file as the Android build: two builds at once do not fit in this PC's memory.
try { $lock = [System.IO.File]::Open((Join-Path $Root 'build.lock'), 'OpenOrCreate', 'ReadWrite', 'None') }
catch {
    Write-Host 'Another build is already running. Wait for it to finish.' -ForegroundColor Yellow
    exit 2
}

try {
    $startedAt = Get-Date
    Assert-NotOpen

    $photon = Join-Path $project 'Assets\Photon\Fusion\Resources\PhotonAppSettings.asset'
    if (-not (Test-Path -LiteralPath $photon)) { throw "Missing $photon. Set the Photon App ID in Fusion Hub first." }
    $versionName = [regex]::Match([IO.File]::ReadAllText($photon), '(?m)^\s*AppVersion:[ \t]*(\S*)').Groups[1].Value
    if ($versionName -like 'dev-*') {
        Write-Host "Note: the Photon version name is '$versionName' (a parallel run). This build only meets builds with the same name." -ForegroundColor Yellow
    }

    $free = Get-FreeGB
    if ($free -lt $MinFreeGB) { throw "Only $free GB of memory is free, the build needs about $MinFreeGB GB. Close Chrome, VS Code or Unity and try again." }

    $short = (& git -C $project rev-parse --short=7 HEAD).Trim()
    if (& git -C $project status --porcelain) { $short = "$short+changes" }

    New-Item -ItemType Directory -Force -Path $helperFolder | Out-Null
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'WebBuild.cs') -Destination $helperFolder -Force

    Remove-Item -LiteralPath $tempFolder -Recurse -Force -Confirm:$false -ErrorAction SilentlyContinue

    $unity = Join-Path $env:LOCALAPPDATA 'Unity\bin\unity.exe'
    if (-not (Test-Path -LiteralPath $unity)) { throw "Unity CLI not found at $unity" }
    $logFile = Join-Path $logFolder "web_$(Get-Date -Format 'yyyy-MM-dd_HHmm')_$short.log"
    $extra = "-gameCommit $short"
    if ($Development) { $extra += ' -gameDevelopment' }

    # The build shares the PC with other work: half the processor cores, below normal priority.
    $me = Get-Process -Id $PID
    $allCores = $me.ProcessorAffinity
    $me.PriorityClass = 'BelowNormal'
    $me.ProcessorAffinity = [IntPtr][int64]([math]::Pow(2, [math]::Max(1, [math]::Floor([Environment]::ProcessorCount / 2))) - 1)

    Write-Step "Building $short (free memory $free GB). The first web build takes a long time. Log: $logFile"
    & $unity build $project --target WebGL --execute-method WebBuild.Run --output $tempFolder `
        --args $extra --log-file $logFile `
        --no-tail --allow-dirty-build --no-provenance --non-interactive --no-banner | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Unity could not build the web version (code $LASTEXITCODE)." }

    $files = @(Get-ChildItem -LiteralPath (Join-Path $tempFolder 'Build') -File)
    foreach ($needed in '*.loader.js', '*.framework.js*', '*.data*', '*.wasm*') {
        if (-not ($files | Where-Object { $_.Name -like $needed })) { throw "The build is incomplete: $needed is missing." }
    }
    if (-not (Test-Path -LiteralPath (Join-Path $tempFolder 'index.html'))) { throw 'The build is incomplete: index.html is missing.' }
    Set-Content -LiteralPath (Join-Path $tempFolder $marker) -Value "Made by tools/build-web.ps1 from $short" -Encoding utf8

    # The previous build stays until this one has passed its checks.
    Remove-OwnBuild $webFolder
    Move-Item -LiteralPath $tempFolder -Destination $webFolder

    $all = @(Get-ChildItem -LiteralPath $webFolder -Recurse -File | Where-Object { $_.Name -ne $marker })
    Write-Host ''
    Write-Host ("Web build ready in {0:N1} min" -f ((Get-Date) - $startedAt).TotalMinutes) -ForegroundColor Green
    foreach ($file in Get-ChildItem -LiteralPath (Join-Path $webFolder 'Build') -File | Sort-Object Length -Descending) {
        Write-Host ("  {0,8:N2} MB  {1}" -f ($file.Length / 1MB), $file.Name)
    }
    Write-Host ("  {0,8:N2} MB  total download ({1} files)" -f (($all | Measure-Object Length -Sum).Sum / 1MB), $all.Count)
    Write-Host "  Folder: $webFolder"
    Write-Host '  Try it: node .\tools\serve-web.js'
    exit 0
}
catch {
    Write-Host ''
    Write-Host "BUILD FAILED: $($_.Exception.Message)" -ForegroundColor Red
    if ($logFile -and (Test-Path -LiteralPath $logFile)) {
        Select-String -LiteralPath $logFile -Pattern 'error CS\d+', 'BuildFailedException', 'OutOfMemory', 'out of memory', 'wasm-ld: error', 'emcc: error', 'Could not allocate memory' |
            Select-Object -ExpandProperty Line -Unique | Select-Object -First 8 | ForEach-Object { Write-Host "  $_" }
        Write-Host "  Full log: $logFile"
    }
    Write-Host "  Free memory now: $(Get-FreeGB) GB"
    exit 1
}
finally {
    if ($allCores) {
        $me = Get-Process -Id $PID
        $me.PriorityClass = 'Normal'
        $me.ProcessorAffinity = $allCores
    }
    # Take the build helper out again, with the .meta files Unity made for it.
    if (-not $hadHelperFolder) {
        Remove-Item -LiteralPath $helperFolder, "$helperFolder.meta" -Recurse -Force -Confirm:$false -ErrorAction SilentlyContinue
    }
    if (-not $hadEditorFolder) {
        Remove-Item -LiteralPath $editorFolder, "$editorFolder.meta" -Recurse -Force -Confirm:$false -ErrorAction SilentlyContinue
    }
    if ($lock) { $lock.Dispose() }
}
