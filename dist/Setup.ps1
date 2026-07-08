# Обёртка для GUI-установщика OfficeSearchRuSetup.exe
# Сохранена для совместимости со старыми сценариями удаления.

param(
    [switch]$Uninstall
)

$ErrorActionPreference = "Stop"

$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$SetupExe = Join-Path $ScriptDir "OfficeSearchRuSetup.exe"

if (-not (Test-Path $SetupExe)) {
    Add-Type -AssemblyName System.Windows.Forms
    [System.Windows.Forms.MessageBox]::Show(
        "Не найден файл OfficeSearchRuSetup.exe рядом с установщиком.",
        "Поиск в Office — установка",
        [System.Windows.Forms.MessageBoxButtons]::OK,
        [System.Windows.Forms.MessageBoxIcon]::Error
    ) | Out-Null
    exit 1
}

$arguments = @()
if ($Uninstall) {
    $arguments += "-Uninstall"
}

$process = Start-Process -FilePath $SetupExe -ArgumentList $arguments -Wait -PassThru
exit $process.ExitCode
