[Version]
Class=IEXPRESS
SEDVersion=3
[Options]
PackagePurpose=InstallApp
ShowInstallProgramWindow=1
HideExtractAnimation=0
UseLongFileName=1
InsideCompressed=0
CAB_FixedIsRelative=0
CAB_ResvCodeSigning=0
RebootMode=N
InstallPrompt=%InstallPrompt%
DisplayLicense=%DisplayLicense%
FinishMessage=%FinishMessage%
TargetName=%TargetName%
FriendlyName=%FriendlyName%
AppLaunched=%AppLaunched%
PostInstallCmd=%PostInstallCmd%
AdminQuietInstCmd=%AdminQuietInstCmd%
UserQuietInstCmd=%UserQuietInstCmd%
SourceFiles=SourceFiles

[Strings]
InstallPrompt=Установить программу «Поиск в Office»?
DisplayLicense=
FinishMessage=Установка завершена. Запустите программу из меню Пуск или с рабочего стола.
TargetName=O:\Проекты VIBE\OfficeSearchRus\dist\OfficeSearchRuSetup.exe
FriendlyName=Поиск в Office — установщик
AppLaunched=OfficeSearchRuSetup.exe
PostInstallCmd=
AdminQuietInstCmd=
UserQuietInstCmd=

[SourceFiles]
SourceFiles0=O:\Проекты VIBE\OfficeSearchRus\dist\

[SourceFiles0]
%FILE0%=

[FILE0]
OfficeSearchRuPortable.exe
OfficeSearchRu.ini
OfficeSearchRu.ico
README.md
Setup.cmd
Setup.ps1
setup.ico
