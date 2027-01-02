# Keeps the number of open Unity editors low during a parallel run (docs/PARALLEL_RUN.md).
#   .\tools\unity-slot.ps1 take weapons      waits for a free slot
#   .\tools\unity-slot.ps1 release weapons
#   .\tools\unity-slot.ps1 list
param(
    [Parameter(Mandatory = $true)][ValidateSet('take', 'release', 'list')][string]$Action,
    [string]$Track,
    [int]$WaitSeconds = 540,
    [double]$MinFreeGB = 3,
    # The folder whose open Unity keeps the slot alive. The automatic build passes its build copy.
    [string]$Project
)

$ErrorActionPreference = 'Stop'
$slotRoot = 'C:\UnityBuilds\slots'
$slotCount = 2
$staleMinutes = 15
if (-not $Project) { $Project = Split-Path $PSScriptRoot -Parent }
New-Item -ItemType Directory -Force $slotRoot | Out-Null

function Get-Slot {
    foreach ($number in 1..$slotCount) {
        $folder = Join-Path $slotRoot $number
        if (-not (Test-Path $folder)) { continue }
        $info = Join-Path $folder 'owner.txt'
        $lines = if (Test-Path $info) { @(Get-Content $info) } else { @('?', '?') }
        [pscustomobject]@{ Number = $number; Folder = $folder; Track = $lines[0]; Project = $lines[1]; Since = (Get-Item $folder).CreationTime }
    }
}

# A slot is dead when its owner has no Unity open any more and took it a while ago.
function Remove-DeadSlot {
    $commands = @(Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | ForEach-Object { "$($_.CommandLine)".Replace('/', '\') })
    foreach ($slot in Get-Slot) {
        if (((Get-Date) - $slot.Since).TotalMinutes -lt $staleMinutes) { continue }
        if ($commands | Where-Object { $_.IndexOf($slot.Project, [StringComparison]::OrdinalIgnoreCase) -ge 0 }) { continue }
        Write-Host "Freed the slot of '$($slot.Track)': its Unity is closed."
        Remove-Item -Recurse -Force -Confirm:$false $slot.Folder
    }
}

if ($Action -eq 'list') {
    $slots = @(Get-Slot)
    if ($slots.Count -eq 0) { Write-Host 'Both slots are free.' }
    foreach ($slot in $slots) { Write-Host "Slot $($slot.Number): $($slot.Track) since $($slot.Since.ToString('HH:mm'))" }
    exit 0
}

if (-not $Track) { throw 'Name your track, for example: unity-slot.ps1 take weapons' }

if ($Action -eq 'release') {
    Get-Slot | Where-Object { $_.Track -eq $Track } | ForEach-Object { Remove-Item -Recurse -Force -Confirm:$false $_.Folder }
    Write-Host "Released: $Track"
    exit 0
}

if (Get-Slot | Where-Object { $_.Track -eq $Track }) { Write-Host "You already have a slot: $Track"; exit 0 }

$deadline = (Get-Date).AddSeconds($WaitSeconds)
while ($true) {
    Remove-DeadSlot
    $freeGB = (Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory / 1MB
    if ($freeGB -ge $MinFreeGB) {
        foreach ($number in 1..$slotCount) {
            $folder = Join-Path $slotRoot $number
            try { New-Item -ItemType Directory $folder -ErrorAction Stop | Out-Null } catch { continue } # taken by someone else
            Set-Content -Path (Join-Path $folder 'owner.txt') -Value @($Track, $project) -Encoding utf8
            Write-Host ("Slot {0} is yours: {1} ({2:N1} GB memory free)" -f $number, $Track, $freeGB)
            exit 0
        }
    }
    if ((Get-Date) -ge $deadline) {
        Write-Host ("No free slot after {0} s ({1:N1} GB memory free). Try again later." -f $WaitSeconds, $freeGB)
        exit 2
    }
    Start-Sleep -Seconds 10
}
