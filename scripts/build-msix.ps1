<#
.SYNOPSIS
    Builds a self-contained MSIX package for the Microsoft Store (win-x64).

.DESCRIPTION
    1. Reads the current version from src/RsyncZilla/RsyncZilla.csproj.
    2. Publishes RsyncZilla as Release win-x64 (--self-contained true) into a clean staging folder.
    3. Copies AppxManifest.xml (with synced 4-part version X.Y.Z.0) and Store visual assets.
    4. Packages everything into dist/msix/RsyncZilla-vX.Y.Z-x64.msix using Windows SDK makeappx.exe.
#>

$ErrorActionPreference = "Stop"

$repoRoot = (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
Set-Location $repoRoot

$mainCsproj = Join-Path $repoRoot "src\RsyncZilla\RsyncZilla.csproj"
$csprojContent = Get-Content $mainCsproj -Raw
if (-not ($csprojContent -match '<Version>(.*?)</Version>')) {
    Write-Error "Could not determine current version from $mainCsproj"
}
$ver3 = $matches[1].Trim()
$ver4 = if ($ver3.Split('.').Count -eq 3) { "$ver3.0" } else { $ver3 }

Write-Host "========================================================" -ForegroundColor Cyan
Write-Host "  Building Microsoft Store MSIX Package: v$ver3 ($ver4)" -ForegroundColor Cyan
Write-Host "========================================================" -ForegroundColor Cyan

# Locate makeappx.exe from Windows 10/11 SDK
$makeAppx = Get-Command makeappx.exe -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source
if (-not $makeAppx) {
    $makeAppx = Get-ChildItem "C:\Program Files (x86)\Windows Kits\10\bin" -Recurse -Filter "makeappx.exe" -ErrorAction SilentlyContinue |
        Where-Object { $_.FullName -like "*\x64\*" } |
        Sort-Object FullName -Descending |
        Select-Object -First 1 -ExpandProperty FullName
}
if (-not $makeAppx -or -not (Test-Path $makeAppx)) {
    Write-Error "Could not locate makeappx.exe. Please install the Windows 10/11 SDK."
}
Write-Host "Using makeappx.exe: $makeAppx" -ForegroundColor DarkGray

$stageDir = Join-Path $env:TEMP "rsynczilla_msix_stage"
if (Test-Path $stageDir) {
    Remove-Item $stageDir -Recurse -Force
}
New-Item -ItemType Directory -Path $stageDir -Force | Out-Null

Write-Host "`n1. Publishing self-contained win-x64 Release build..." -ForegroundColor Yellow
dotnet publish src\RsyncZilla\RsyncZilla.csproj -c Release -r win-x64 --self-contained true -o $stageDir
if ($LASTEXITCODE -ne 0) {
    Write-Error "dotnet publish failed with exit code $LASTEXITCODE"
}

# Remove PDB debug symbols from MSIX package to keep Store package clean and smaller
Get-ChildItem -Path $stageDir -Filter "*.pdb" -Recurse | Remove-Item -Force -ErrorAction SilentlyContinue

Write-Host "2. Copying AppxManifest.xml, Store Assets, and Licenses..." -ForegroundColor Yellow
Copy-Item (Join-Path $repoRoot "LICENSE") (Join-Path $stageDir "LICENSE") -Force
Copy-Item (Join-Path $repoRoot "THIRD_PARTY_LICENSES.md") (Join-Path $stageDir "THIRD_PARTY_LICENSES.md") -Force
Copy-Item (Join-Path $repoRoot "dist\RELEASE_NOTES.md") (Join-Path $stageDir "RELEASE_NOTES.md") -Force

$assetsSrc = Join-Path $repoRoot "installer\msix\Assets"
$assetsDst = Join-Path $stageDir "Assets"
Copy-Item $assetsSrc $assetsDst -Recurse -Force

$manifestSrc = Join-Path $repoRoot "installer\msix\AppxManifest.xml"
$manifestContent = Get-Content $manifestSrc -Raw
$manifestContent = [System.Text.RegularExpressions.Regex]::Replace(
    $manifestContent,
    '(?<![A-Za-z])Version="\d+\.\d+\.\d+\.\d+"',
    "Version=`"$ver4`""
)
Set-Content -Path (Join-Path $stageDir "AppxManifest.xml") -Value $manifestContent -Encoding UTF8 -NoNewline

# Generate a single unified resources.pri via makepri.exe (no split resource packages) so Windows recognizes
# altform-unplated / lightunplated taskbar icons and Partner Center validates cleanly as a single .msix
$makePri = Join-Path (Split-Path $makeAppx -Parent) "makepri.exe"
if (Test-Path $makePri) {
    Write-Host "2b. Generating unified resources.pri (unplated transparent taskbar icons)..." -ForegroundColor Yellow
    $priConfig = Join-Path $env:TEMP "rsynczilla_priconfig.xml"
    & $makePri createconfig /cf $priConfig /dq en-US /o | Out-Null
    # Remove <packaging> autoResourcePackage splits so a single resources.pri is generated for standalone .msix
    $priXml = Get-Content $priConfig -Raw
    $priXml = [System.Text.RegularExpressions.Regex]::Replace($priXml, '(?s)<packaging>.*?</packaging>', '')
    Set-Content -Path $priConfig -Value $priXml -Encoding UTF8 -NoNewline
    & $makePri new /pr $stageDir /cf $priConfig /mn (Join-Path $stageDir "AppxManifest.xml") /of (Join-Path $stageDir "resources.pri") /o | Out-Null
    Remove-Item $priConfig -Force -ErrorAction SilentlyContinue
}

$outDir = Join-Path $repoRoot "dist\msix"
New-Item -ItemType Directory -Path $outDir -Force | Out-Null
$msixPath = Join-Path $outDir "RsyncZilla-v$ver3-x64.msix"
$tempMsixPath = Join-Path $env:TEMP "RsyncZilla-v$ver3-x64.msix"

Write-Host "3. Packing MSIX with makeappx.exe..." -ForegroundColor Yellow
& $makeAppx pack /d $stageDir /p $tempMsixPath /o
if ($LASTEXITCODE -ne 0) {
    Write-Error "makeappx pack failed with exit code $LASTEXITCODE"
}

Copy-Item $tempMsixPath $msixPath -Force
Remove-Item $tempMsixPath -Force -ErrorAction SilentlyContinue
Remove-Item $stageDir -Recurse -Force -ErrorAction SilentlyContinue

$sizeMb = [Math]::Round((Get-Item $msixPath).Length / 1MB, 2)
Write-Host "`n========================================================" -ForegroundColor Green
Write-Host "  MSIX package ready for Microsoft Partner Center!" -ForegroundColor Green
Write-Host "  Output: $msixPath ($sizeMb MB)" -ForegroundColor Green
Write-Host "========================================================" -ForegroundColor Green
