[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$BuildDirectory,
    [Parameter(Mandatory)][string]$ZipPath
)

$ErrorActionPreference = 'Stop'
$build = (Resolve-Path -LiteralPath $BuildDirectory).Path
if (!(Test-Path -LiteralPath (Join-Path $build 'index.html') -PathType Leaf)) {
    throw "Expected a completed Unity Web build with index.html in $build."
}
$zip = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($ZipPath)
if (Test-Path -LiteralPath $zip) { throw "ZIP already exists: $zip" }
$payload = @(Get-ChildItem -LiteralPath (Join-Path $build 'Build') -File)
$patterns = @{
    LOADER = '\.loader\.js$'
    DATA = '\.data(\.gz|\.br|\.unityweb)?$'
    FRAMEWORK = '\.framework\.js(\.gz|\.br|\.unityweb)?$'
    CODE = '\.wasm(\.gz|\.br|\.unityweb)?$'
}

$html = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'ItchWeb.html') -Raw
$unityPage = Get-Content -LiteralPath (Join-Path $build 'index.html') -Raw
$identityFields = @{ COMPANY = 'companyName'; PRODUCT = 'productName'; VERSION = 'productVersion' }
foreach ($token in $identityFields.Keys) {
    $field = $identityFields[$token]
    $value = [regex]::Match($unityPage, '(?m)^\s*' + $field + ':\s*("(?:[^"\\]|\\.)*"),?\s*$')
    if (!$value.Success) { throw "Unity's index.html is missing $field. Use the Default Web template." }
    $html = $html.Replace("@@$token@@", $value.Groups[1].Value.Replace('<', '\u003c'))
}
foreach ($token in $patterns.Keys) {
    $matchesForToken = @($payload | Where-Object Name -Match $patterns[$token])
    if ($matchesForToken.Count -ne 1) { throw "Expected exactly one Unity $token file." }
    $url = 'Build/' + [Uri]::EscapeDataString($matchesForToken[0].Name)
    $html = $html.Replace("@@$token@@", ($url | ConvertTo-Json -Compress))
}

$content = foreach ($directory in 'Build', 'StreamingAssets') {
    $source = Join-Path $build $directory
    if (Test-Path -LiteralPath $source) { Get-ChildItem -LiteralPath $source -File -Recurse }
}
if ($content.Count + 1 -gt 1000 -or
    ($content | Measure-Object -Property Length -Sum).Sum + [Text.Encoding]::UTF8.GetByteCount($html) -gt 500000000) {
    throw 'Build exceeds the default itch.io HTML5 total size or file-count limit.'
}
foreach ($file in $content) {
    $entryName = [IO.Path]::GetRelativePath($build, $file.FullName)
    if ($file.Length -gt 200000000 -or $entryName.Length -gt 240) { throw "itch.io file limit: $entryName" }
}

$temporaryZip = "$zip.$([Guid]::NewGuid().ToString('N')).tmp"
try {
    $archive = [IO.Compression.ZipFile]::Open($temporaryZip, [IO.Compression.ZipArchiveMode]::Create)
    try {
        $writer = [IO.StreamWriter]::new($archive.CreateEntry('index.html').Open())
        try { $writer.Write($html) } finally { $writer.Dispose() }
        foreach ($file in $content) {
            $entryName = [IO.Path]::GetRelativePath($build, $file.FullName).Replace('\', '/')
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
                $archive, $file.FullName, $entryName, [IO.Compression.CompressionLevel]::Fastest)
        }
    } finally {
        $archive.Dispose()
    }
    [IO.File]::Move($temporaryZip, $zip)
} finally {
    [IO.File]::Delete($temporaryZip)
}
Get-Item -LiteralPath $zip | Select-Object FullName, Length
