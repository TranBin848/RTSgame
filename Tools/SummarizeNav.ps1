[CmdletBinding()]
param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference = 'Stop'
$rows = Import-Csv -LiteralPath (Join-Path $Folder 'timings.csv')
if ($rows.Count -ne 900) {throw 'Expected 900 timings'}
$summary = foreach ($group in ($rows | Group-Object scenario,units,mode)) {
    $data = $group.Group
    if (($data.round | Sort-Object -Unique).Count -ne 30) {throw "Missing rounds in $($group.Name)"}
    $x = @($data | ForEach-Object {[double]::Parse($_.ms, [cultureinfo]::InvariantCulture)} | Sort-Object)
    $mean = ($x | Measure-Object -Average).Average
    $squared = ($x | ForEach-Object {($_ - $mean) * ($_ - $mean)} | Measure-Object -Sum).Sum
    [pscustomobject]@{
        scenario=$data[0].scenario
        units=[int]$data[0].units
        mode=$data[0].mode
        n=$x.Count
        min_ms=$x[0]
        mean_ms=[math]::Round($mean,6)
        sd_ms=[math]::Round([math]::Sqrt($squared/29),6)
        median_ms=[math]::Round(($x[14]+$x[15])/2,6)
        p95_ms=$x[28]
        max_ms=$x[29]
        over_16_67ms=@($x | Where-Object {$_ -gt 16.67}).Count
        avg_fields=($data | Measure-Object fields -Average).Average
        avg_direct=($data | Measure-Object direct -Average).Average
        avg_astar=($data | Measure-Object searches -Average).Average
        max_extra=($data | Measure-Object max_extra -Maximum).Maximum
        max_allocated_main_bytes=($data | Measure-Object allocated_main_bytes -Maximum).Maximum
    }
}
$summary | Sort-Object scenario, units, mode | Export-Csv -LiteralPath (Join-Path $Folder 'summary.csv') -NoTypeInformation -Encoding utf8
$summary | Sort-Object scenario, units, mode | Format-Table scenario,units,mode,median_ms,p95_ms,avg_fields,avg_direct,avg_astar,max_extra
