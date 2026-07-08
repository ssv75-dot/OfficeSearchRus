$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectRoot = Split-Path $root -Parent
$csc = "${env:WINDIR}\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path $csc)) {
    $csc = "${env:WINDIR}\Microsoft.NET\Framework\v4.0.30319\csc.exe"
}

$iconPath = Join-Path $root "Assets\app.ico"
$iconSource = Join-Path $root "Assets\app_icon_source.png"
if (-not (Test-Path $iconSource)) {
    throw "Icon source file not found: $iconSource"
}

function Write-MultiSizeIcon {
    param(
        [string]$PngPath,
        [string]$IcoPath,
        [int[]]$Sizes = @(16, 20, 24, 32, 40, 48, 64, 96, 128, 256)
    )

    Add-Type -AssemblyName System.Drawing
    $source = [System.Drawing.Bitmap]::FromFile($PngPath)
    $memStream = New-Object System.IO.MemoryStream
    $writer = New-Object System.IO.BinaryWriter($memStream)

    $writer.Write([int16]0)
    $writer.Write([int16]1)
    $writer.Write([int16]$Sizes.Count)

    $offset = 6 + (16 * $Sizes.Count)
    $imageData = New-Object System.Collections.Generic.List[byte[]]

    foreach ($size in $Sizes) {
        $scaled = Get-ScaledBitmap -Source $source -TargetSize $size
        $pngStream = New-Object System.IO.MemoryStream
        $scaled.Save($pngStream, [System.Drawing.Imaging.ImageFormat]::Png)
        $pngBytes = $pngStream.ToArray()
        $pngStream.Dispose()
        $scaled.Dispose()

        $widthByte = if ($size -ge 256) { [byte]0 } else { [byte]$size }
        $writer.Write($widthByte)
        $writer.Write($widthByte)
        $writer.Write([byte]0)
        $writer.Write([byte]0)
        $writer.Write([int16]1)
        $writer.Write([int16]32)
        $writer.Write([int32]$pngBytes.Length)
        $writer.Write([int32]$offset)
        $offset += $pngBytes.Length
        [void]$imageData.Add($pngBytes)
    }

    foreach ($data in $imageData) {
        $writer.Write($data)
    }

    $writer.Flush()
    [System.IO.File]::WriteAllBytes($IcoPath, $memStream.ToArray())
    $writer.Close()
    $memStream.Close()
    $source.Dispose()
}

function Get-ScaledBitmap {
    param(
        [System.Drawing.Bitmap]$Source,
        [int]$TargetSize
    )

    $current = $Source
    $currentSize = [Math]::Min($Source.Width, $Source.Height)

    while ($currentSize / 2 -ge $TargetSize) {
        $nextSize = [int]($currentSize / 2)
        $next = New-Object System.Drawing.Bitmap $nextSize, $nextSize
        $graphics = [System.Drawing.Graphics]::FromImage($next)
        $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
        $graphics.DrawImage($current, 0, 0, $nextSize, $nextSize)
        $graphics.Dispose()
        if ($current -ne $Source) { $current.Dispose() }
        $current = $next
        $currentSize = $nextSize
    }

    if ($currentSize -eq $TargetSize) {
        return $current
    }

    $result = New-Object System.Drawing.Bitmap $TargetSize, $TargetSize
    $finalGraphics = [System.Drawing.Graphics]::FromImage($result)
    $finalGraphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
    $finalGraphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $finalGraphics.CompositingQuality = [System.Drawing.Drawing2D.CompositingQuality]::HighQuality
    $finalGraphics.DrawImage($current, 0, 0, $TargetSize, $TargetSize)
    $finalGraphics.Dispose()
    if ($current -ne $Source) { $current.Dispose() }
    return $result
}

Write-MultiSizeIcon -PngPath $iconSource -IcoPath $iconPath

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
$setupPs1 = Join-Path $projectRoot "installer\Setup.ps1"
$setupPs1Dist = Join-Path $distDir "Setup.ps1"
$setupContent = [System.IO.File]::ReadAllText($setupPs1)
[System.IO.File]::WriteAllText($setupPs1Dist, $setupContent, (New-Object System.Text.UTF8Encoding $true))
Copy-Item -Path (Join-Path $projectRoot "installer\Setup.cmd") -Destination $distDir -Force

$setupIcon = Join-Path $distDir "setup.ico"
Copy-Item -Path $iconPath -Destination $setupIcon -Force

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
