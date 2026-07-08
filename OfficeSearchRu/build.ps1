$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectRoot = Split-Path $root -Parent
$csc = "${env:WINDIR}\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    $csc = "${env:WINDIR}\Microsoft.NET\Framework\v4.0.30319\csc.exe"
}

$iconPath = Join-Path $root "Assets\app.ico"
if (-not (Test-Path $iconPath)) {
    throw "Icon file not found: $iconPath"
}

$buildIcon = Join-Path $env:TEMP "OfficeSearchRu_build.ico"
Copy-Item -Path $iconPath -Destination $buildIcon -Force

$refs = @(
    "System.dll",
    "System.Core.dll",
    "System.Windows.Forms.dll",
    "System.Drawing.dll",
    "System.Xml.dll",
    "System.IO.Compression.dll",
    "System.IO.Compression.FileSystem.dll"
)

$refArgs = $refs | ForEach-Object { "/reference:$_" }

$sources = Get-ChildItem -Path $root -Recurse -Filter "*.cs" |
    Where-Object { $_.Name -ne "TestRunner.cs" -and $_.Name -ne "SearchSmokeTest.cs" } |
    ForEach-Object { $_.FullName }

$distDir = Join-Path $projectRoot "dist"
if (-not (Test-Path $distDir)) {
    New-Item -ItemType Directory -Path $distDir | Out-Null
}

$portableExe = Join-Path $distDir "OfficeSearchRuPortable.exe"

& $csc /target:winexe /platform:anycpu /optimize+ /out:$portableExe /win32icon:$buildIcon `
    $refArgs `
    $sources

if ($LASTEXITCODE -ne 0) {
    throw "Build failed"
}

Copy-Item -Path (Join-Path $root "OfficeSearchRu.ini") -Destination $distDir -Force
Copy-Item -Path $iconPath -Destination (Join-Path $distDir "OfficeSearchRu.ico") -Force
Copy-Item -Path (Join-Path $projectRoot "README.md") -Destination $distDir -Force -ErrorAction SilentlyContinue
Copy-Item -Path (Join-Path $projectRoot "installer\Setup.ps1") -Destination $distDir -Force
Copy-Item -Path (Join-Path $projectRoot "installer\Setup.cmd") -Destination $distDir -Force

$setupIcon = Join-Path $projectRoot "installer\setup.ico"
if (Test-Path $setupIcon) {
    Copy-Item -Path $setupIcon -Destination $distDir -Force
}

$legacyExe = Join-Path $projectRoot "bin\OfficeSearchRu.exe"
if (Test-Path $legacyExe) {
    Remove-Item $legacyExe -Force -ErrorAction SilentlyContinue
}

Write-Host "Built: $portableExe"
Write-Host "Dist: $distDir"

$setupLauncher = Join-Path $projectRoot "installer\SetupLauncher.cs"
$setupExe = Join-Path $distDir "OfficeSearchRuSetup.exe"
if (Test-Path $setupLauncher) {
    & $csc /target:winexe /platform:anycpu /optimize+ /out:$setupExe /win32icon:$buildIcon `
        /reference:System.dll,System.Windows.Forms.dll,System.Drawing.dll `
        $setupLauncher
    if ($LASTEXITCODE -ne 0) {
        throw "Setup launcher build failed"
    }
    Write-Host "Built: $setupExe"
}

Copy-Item -Path (Join-Path $projectRoot "README.md") -Destination (Join-Path $distDir "READMY.md") -Force -ErrorAction SilentlyContinue
