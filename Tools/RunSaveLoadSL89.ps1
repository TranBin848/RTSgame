param(
    [int[]] $Seeds = @(1, 0, 1543),
    [switch] $SkipTimeline,
    [switch] $UiOnly
)

$ErrorActionPreference = 'Stop'
$sl89Root = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$sl89Build = Get-Content -LiteralPath (Join-Path $sl89Root 'Outputs/SaveLoad/SL89/Build.json') -Raw | ConvertFrom-Json
if ($sl89Build.result -ne 'Succeeded' -or $sl89Build.development) { throw 'A non-Development validation build is required.' }
$sl89Executable = (Resolve-Path -LiteralPath $sl89Build.output).Path
$sl89Batch = Join-Path $sl89Root ('Outputs/SaveLoad/SL89/Run-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
New-Item -ItemType Directory -Path $sl89Batch | Out-Null

function Invoke-Sl89Player([string] $Mode, [int] $Seed, [string] $Folder) {
    New-Item -ItemType Directory -Path $Folder -Force | Out-Null
    $log = Join-Path $Folder "$Mode.log"
    $start = [Diagnostics.ProcessStartInfo]::new($sl89Executable)
    $start.WorkingDirectory = $sl89Root
    $start.UseShellExecute = $false
    foreach ($argument in @('-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-force-d3d11','--sl89',$Mode,$Folder,"$Seed",'-logFile',$log)) {
        $start.ArgumentList.Add($argument)
    }
    $player = [Diagnostics.Process]::Start($start)
    try {
        if ($Mode -eq 'interrupt') {
            $ready = Join-Path $Folder 'interrupt.json'
            $deadline = [DateTime]::UtcNow.AddSeconds(90)
            do {
                Start-Sleep -Milliseconds 100
                $armed = if (Test-Path -LiteralPath $ready) {
                    try { Get-Content -LiteralPath $ready -Raw | ConvertFrom-Json } catch { $null }
                }
            } until ($armed -or $player.HasExited -or [DateTime]::UtcNow -ge $deadline)
            if ($player.HasExited -or $armed.pid -ne $player.Id -or $armed.stage -ne 'TempFlushed') {
                if (-not $player.HasExited) { $player.Kill() }
                throw "Interrupt marker was not reached by the running writer. Log $log"
            }
            $player.Kill()
            if (-not $player.WaitForExit(5000)) { throw "Interrupted process did not exit. Log $log" }
            return $armed
        }
        if (-not $player.WaitForExit(120000)) {
            $player.Kill()
            throw "$Mode seed $Seed timed out. Log $log"
        }
        if ($player.ExitCode -ne 0) {
            $details = Join-Path $Folder "$Mode-error.json"
            if (Test-Path -LiteralPath $details) { Write-Host (Get-Content -LiteralPath $details -Raw) }
            throw "$Mode seed $Seed failed with exit $($player.ExitCode). Log $log"
        }
        Get-Content -LiteralPath (Join-Path $Folder "$Mode.json") -Raw | ConvertFrom-Json
    }
    finally { $player.Dispose() }
}

function Get-Sl89Distributions($Rows, [string[]] $Fields) {
    $result = [ordered]@{}
    foreach ($field in $Fields) {
        $values = @($Rows | ForEach-Object { [double] $_.$field } | Sort-Object)
        $size = $values.Count
        if ($size -eq 0) { continue }
        $middle = [int] [Math]::Floor($size / 2)
        $median = if ($size % 2) { $values[$middle] } else { ($values[$middle - 1] + $values[$middle]) / 2 }
        $rank95 = [int] [Math]::Ceiling(.95 * $size) - 1
        $result[$field] = @{ median = [Math]::Round($median, 3); p95 = [Math]::Round($values[$rank95], 3); max = [Math]::Round($values[-1], 3) }
    }
    $result
}

$sl89Results = if (-not $UiOnly) { foreach ($seed in $Seeds) {
    $folder = Join-Path $sl89Batch "Seed-$seed"
    $writer = Invoke-Sl89Player -Mode write -Seed $seed -Folder $folder
    $interruption = if ($seed -eq 1) { Invoke-Sl89Player -Mode interrupt -Seed $seed -Folder $folder }
    $reader = Invoke-Sl89Player -Mode read -Seed $seed -Folder $folder
    if (-not $writer.passed -or -not $reader.passed -or $writer.pid -eq $reader.pid -or $reader.requestedSeed -ne $seed) {
        throw "Independent writer and reader verification failed for seed $seed."
    }
    if ($seed -eq 1) {
        $metrics = foreach ($active in @($false, $true)) {
            $writes = @($writer.measurements | Where-Object active -eq $active)
            $reads = @($reader.measurements | Where-Object active -eq $active)
            [ordered]@{
                active = $active
                writeSamples = $writes.Count
                loadSamples = $reads.Count
                focusedWrites = @($writes | Where-Object focused).Count
                focusedReads = @($reads | Where-Object focused).Count
                write = Get-Sl89Distributions $writes @('captureMs','encodeMs','storageWriteMs','flushMs','commitMs','bytes')
                load = Get-Sl89Distributions $reads @('readMs','decodeAndScheduleMs','hydrateAndSceneMs','loadApiMs',
                     'SavedMapMilliseconds','RestoreEntitiesMilliseconds','RestoreCachesMilliseconds')
                lifetime = @($reads | Select-Object cycle,entities,materials,unityAllocatedBytes,managedUsedBytes)
            }
        }
        @($metrics) | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath (Join-Path $sl89Batch 'Measurements.json') -Encoding utf8
    }
    Write-Host "Seed $seed passed with writer PID $($writer.pid) and reader PID $($reader.pid)."
    [ordered]@{ requestedSeed = $seed; actualSeed = $reader.seed; writerPid = $writer.pid; readerPid = $reader.pid; readCycles = $reader.measurements.Count; interruption = $interruption }
} }

$sl89TimelineResult = if (-not $SkipTimeline -and -not $UiOnly) { Invoke-Sl89Player -Mode timeline -Seed 1 -Folder (Join-Path $sl89Batch 'Timeline') }
$uiFolder = Join-Path $sl89Batch 'UI'
$uiWriter = Invoke-Sl89Player -Mode ui-write -Seed 1 -Folder $uiFolder
$uiReader = Invoke-Sl89Player -Mode ui-read -Seed 1 -Folder $uiFolder
if (-not $uiWriter.passed -or -not $uiReader.passed -or $uiWriter.pid -eq $uiReader.pid) { throw 'Cold-process UI gate failed.' }
$sl89Hash = (Get-FileHash -Algorithm SHA256 -LiteralPath $sl89Executable).Hash.ToLowerInvariant()
$managedDll = Join-Path (Split-Path -Parent $sl89Executable) 'RTSgame2026_Data/Managed/Assembly-CSharp.dll'
$sl89AssemblyHash = (Get-FileHash -Algorithm SHA256 -LiteralPath $managedDll).Hash.ToLowerInvariant()
[ordered]@{ executableSha256 = $sl89Hash; gameplayAssemblySha256 = $sl89AssemblyHash; runs = @($sl89Results); timeline = $sl89TimelineResult;
    ui = @{ writerPid = $uiWriter.pid; readerPid = $uiReader.pid; backup = $uiReader.backupNotice; continueMs = $uiReader.continueMs } } |
    ConvertTo-Json -Depth 12 | Set-Content -LiteralPath (Join-Path $sl89Batch 'Summary.json') -Encoding utf8
Write-Output $sl89Batch
