# Verify that every file referenced by ApkShellext2.csproj exists on disk.
# Usage: pwsh -File tools\check-deps.ps1
$root = Split-Path -Parent $PSScriptRoot
$projDir = Join-Path $root 'ApkShellext2'
$proj = Join-Path $projDir 'ApkShellext2.csproj'

[xml]$x = Get-Content -Raw $proj
$ns = New-Object System.Xml.XmlNamespaceManager($x.NameTable)
$ns.AddNamespace('m', 'http://schemas.microsoft.com/developer/msbuild/2003')

$refs = New-Object System.Collections.Generic.List[string]
foreach ($tag in 'Compile', 'Content', 'None', 'EmbeddedResource') {
    foreach ($n in $x.SelectNodes("//m:$tag", $ns)) {
        $inc = $n.GetAttribute('Include')
        if ($inc) { $refs.Add($inc) }
    }
}

$missing = New-Object System.Collections.Generic.List[string]
foreach ($f in ($refs | Sort-Object -Unique)) {
    if ($f -match '[*?]') { continue }          # skip wildcards
    $full = Join-Path $projDir $f
    if (-not (Test-Path -LiteralPath $full)) { $missing.Add($f) }
}

if ($missing.Count -eq 0) {
    Write-Host "All referenced files are present." -ForegroundColor Green
} else {
    Write-Host ("Missing {0} referenced file(s):" -f $missing.Count) -ForegroundColor Yellow
    $missing | ForEach-Object { Write-Host ("  " + $_) }
    Write-Host ""
    Write-Host "Most live under the dependency sub-folders (SharpZipLib, PlistCS, PNGDecrush, Ionic.Zlib, QRCoder, SVG, WebP-wrapper) or the native NativeBridge DLLs. Run tools\fetch-deps.ps1 first." -ForegroundColor Yellow
}
