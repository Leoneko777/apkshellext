# Fetch the third-party dependency sources required to build ApkShellExtMerged.
# Requirements: Git for Windows + internet access.
# Usage:  pwsh -File tools\fetch-deps.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot   # -> ...\ApkShellExtMerged

if (-not (Get-Command git -ErrorAction SilentlyContinue)) {
    Write-Host "ERROR: git was not found. Install Git for Windows (https://git-scm.com/download/win) or use the browser-download table in BUILDING.md." -ForegroundColor Red
    exit 1
}

# Pinned to the exact commits the original ApkShellext2 project used.
$deps = @(
    @{ Name = 'SharpZipLib';  Url = 'https://github.com/kkguo/SharpZipLib.git';        Sha = '369e1b70d4244f95f1f85c36a124c199fd1cc9a1' },
    @{ Name = 'PlistCS';      Url = 'https://github.com/kkguo/PlistCS.git';            Sha = '0fc69e74c4e12fa9734ec830af5d615337749fa3' },
    @{ Name = 'PNGDecrush';   Url = 'https://github.com/kkguo/PNGDecrush.git';         Sha = '121c0c2d6ee520d48aa8192d0edd2bfe212c5c77' },
    @{ Name = 'Ionic.Zlib';   Url = 'https://github.com/kkguo/Ionic.Zlib.git';         Sha = 'd3bd5fe48b658e218106bab71b34b92b33978116' },
    @{ Name = 'QRCoder';      Url = 'https://github.com/codebude/QRCoder.git';         Sha = 'c102839a1c7550ef865c4023156f457fe2ef6394' },
    @{ Name = 'SVG';          Url = 'https://github.com/vvvv/SVG.git';                 Sha = 'abbd7f0dfe8b44efe86c5ac08a310d87f14fabaf' },
    @{ Name = 'WebP-wrapper'; Url = 'https://github.com/JosePineiro/WebP-wrapper.git'; Sha = '01743dfe2f9e50bb1f2080234cdcc69fdd93c357' }
)

foreach ($d in $deps) {
    $target = Join-Path $root ('ApkShellext2\' + $d.Name)
    $hasFiles = (Test-Path $target) -and (Get-ChildItem $target -Recurse -File -ErrorAction SilentlyContinue | Select-Object -First 1)
    if ($hasFiles) {
        Write-Host ("[skip]  {0} already present" -f $d.Name) -ForegroundColor DarkGray
        continue
    }
    if (Test-Path $target) { Remove-Item $target -Recurse -Force }
    Write-Host ("[clone] {0}  <-  {1} @ {2}" -f $d.Name, $d.Url, $d.Sha) -ForegroundColor Cyan
    git clone $d.Url $target
    git -C $target checkout $d.Sha
    Remove-Item (Join-Path $target '.git') -Recurse -Force -ErrorAction SilentlyContinue
}

# SharpShell is already vendored inside this project. Only fetch it if it is empty.
$ss = Join-Path $root 'ApkShellext2\SharpShell'
$ssHasFiles = (Test-Path $ss) -and (Get-ChildItem $ss -Recurse -File -ErrorAction SilentlyContinue | Select-Object -First 1)
if (-not $ssHasFiles) {
    Write-Host "[clone] SharpShell <- https://github.com/kkguo/sharpshell.git" -ForegroundColor Cyan
    git clone 'https://github.com/kkguo/sharpshell.git' $ss
    git -C $ss checkout 3885e0e6549ae018bc40dd469b61e7a00cba3dad
    Remove-Item (Join-Path $ss '.git') -Recurse -Force -ErrorAction SilentlyContinue
} else {
    Write-Host "[skip]  SharpShell already vendored" -ForegroundColor DarkGray
}

Write-Host ""
Write-Host "Dependency sources are in place. Next: run  tools\check-deps.ps1  to verify every referenced file exists." -ForegroundColor Green
