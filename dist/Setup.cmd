@echo off
cd /d "%~dp0"
powershell.exe -NoProfile -WindowStyle Hidden -Command "Start-Process -FilePath '%~dp0OfficeSearchRuSetup.exe' -Wait"
exit /b %ERRORLEVEL%
