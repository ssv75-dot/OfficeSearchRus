# Установщик «Поиск в Office»
# Запуск: Setup.cmd или PowerShell -ExecutionPolicy Bypass -File Setup.ps1

param(
    [switch]$Uninstall
)

$ErrorActionPreference = "Stop"

$AppName = "Поиск в Office"
$AppExeName = "OfficeSearchRu.exe"
$Publisher = "OfficeSearchRu"
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$InstallDir = Join-Path $env:LOCALAPPDATA "Programs\OfficeSearchRu"
$DesktopLink = Join-Path ([Environment]::GetFolderPath("Desktop")) "$AppName.lnk"
$StartMenuDir = Join-Path ([Environment]::GetFolderPath("Programs")) $AppName
$StartMenuLink = Join-Path $StartMenuDir "$AppName.lnk"
$UninstallKey = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\OfficeSearchRu"

function Write-Info($text) { Write-Host $text -ForegroundColor Cyan }
function Write-Ok($text) { Write-Host $text -ForegroundColor Green }
function Write-Warn($text) { Write-Host $text -ForegroundColor Yellow }

function Ensure-AdminNotRequired {
    return $true
}

function Install-App {
    Write-Info "Установка $AppName..."
    Write-Info "Папка: $InstallDir"

    if (-not (Test-Path (Join-Path $ScriptDir "OfficeSearchRuPortable.exe"))) {
        throw "Не найден OfficeSearchRuPortable.exe рядом с установщиком."
    }

    if (-not (Test-Path $InstallDir)) {
        New-Item -ItemType Directory -Path $InstallDir -Force | Out-Null
    }

    Copy-Item -Path (Join-Path $ScriptDir "OfficeSearchRuPortable.exe") -Destination (Join-Path $InstallDir $AppExeName) -Force
    Copy-Item -Path (Join-Path $ScriptDir "OfficeSearchRu.ini") -Destination $InstallDir -Force -ErrorAction SilentlyContinue
    Copy-Item -Path (Join-Path $ScriptDir "OfficeSearchRu.ico") -Destination $InstallDir -Force -ErrorAction SilentlyContinue
    Copy-Item -Path (Join-Path $ScriptDir "README.md") -Destination $InstallDir -Force -ErrorAction SilentlyContinue

    $wsh = New-Object -ComObject WScript.Shell
    $iconPath = Join-Path $InstallDir "OfficeSearchRu.ico"
    if (-not (Test-Path $iconPath)) {
        $iconPath = Join-Path $InstallDir $AppExeName
    }

    if (-not (Test-Path $StartMenuDir)) {
        New-Item -ItemType Directory -Path $StartMenuDir -Force | Out-Null
    }

    $shortcut = $wsh.CreateShortcut($StartMenuLink)
    $shortcut.TargetPath = Join-Path $InstallDir $AppExeName
    $shortcut.WorkingDirectory = $InstallDir
    $shortcut.IconLocation = "$iconPath,0"
    $shortcut.Description = $AppName
    $shortcut.Save()

    $desktopShortcut = $wsh.CreateShortcut($DesktopLink)
    $desktopShortcut.TargetPath = Join-Path $InstallDir $AppExeName
    $desktopShortcut.WorkingDirectory = $InstallDir
    $desktopShortcut.IconLocation = "$iconPath,0"
    $desktopShortcut.Description = $AppName
    $desktopShortcut.Save()

    if (-not (Test-Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall")) {
        New-Item -Path "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall" -Force | Out-Null
    }

    New-Item -Path $UninstallKey -Force | Out-Null
    Set-ItemProperty -Path $UninstallKey -Name "DisplayName" -Value $AppName
    Set-ItemProperty -Path $UninstallKey -Name "DisplayVersion" -Value "1.0.0"
    Set-ItemProperty -Path $UninstallKey -Name "Publisher" -Value $Publisher
    Set-ItemProperty -Path $UninstallKey -Name "InstallLocation" -Value $InstallDir
    Set-ItemProperty -Path $UninstallKey -Name "DisplayIcon" -Value (Join-Path $InstallDir $AppExeName)
    Set-ItemProperty -Path $UninstallKey -Name "UninstallString" -Value "powershell.exe -ExecutionPolicy Bypass -File `"$InstallDir\Setup.ps1`" -Uninstall"
    Set-ItemProperty -Path $UninstallKey -Name "NoModify" -Value 1 -Type DWord
    Set-ItemProperty -Path $UninstallKey -Name "NoRepair" -Value 1 -Type DWord

    Copy-Item -Path $MyInvocation.MyCommand.Path -Destination (Join-Path $InstallDir "Setup.ps1") -Force
    Copy-Item -Path (Join-Path $ScriptDir "Setup.cmd") -Destination (Join-Path $InstallDir "Setup.cmd") -Force -ErrorAction SilentlyContinue

    Write-Ok "Установка завершена."
    Write-Ok "Ярлык на рабочем столе и в меню «Пуск» создан."
    Write-Info "Запуск: $InstallDir\$AppExeName"
}

function Uninstall-App {
    Write-Info "Удаление $AppName..."

    if (Test-Path $DesktopLink) { Remove-Item $DesktopLink -Force }
    if (Test-Path $StartMenuLink) { Remove-Item $StartMenuLink -Force }
    if (Test-Path $StartMenuDir) {
        Remove-Item $StartMenuDir -Recurse -Force -ErrorAction SilentlyContinue
    }
    if (Test-Path $InstallDir) {
        Remove-Item $InstallDir -Recurse -Force -ErrorAction SilentlyContinue
    }
    if (Test-Path $UninstallKey) {
        Remove-Item $UninstallKey -Recurse -Force
    }

    Write-Ok "Программа удалена."
}

try {
    if ($Uninstall) {
        Uninstall-App
    }
    else {
        Install-App
    }
}
catch {
    Write-Host "Ошибка: $($_.Exception.Message)" -ForegroundColor Red
    exit 1
}

if (-not $Uninstall) {
  $answer = Read-Host "Запустить программу сейчас? (Y/N)"
  if ($answer -eq "Y" -or $answer -eq "y" -or $answer -eq "Д" -or $answer -eq "д") {
      Start-Process (Join-Path $InstallDir $AppExeName)
  }
}
