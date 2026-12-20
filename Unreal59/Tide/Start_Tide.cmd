@echo off
setlocal
cd /d "%~dp0"
if not exist Content mkdir Content
if not defined UE_ROOT set "UE_ROOT=C:\Program Files\Epic Games\UE_5.9"
if not "%~1"=="" set "UE_ROOT=%~1"
set "ED=%UE_ROOT%\Engine\Binaries\Win64\UnrealEditor.exe"
set "PR=%CD%\Tide.uproject"
if not exist "%ED%" (
 echo UE 5.9 not found. Pass your engine root as the first argument.
 goto fail
)
call "%UE_ROOT%\Engine\Build\BatchFiles\Build.bat" TideEditor Win64 Development -Project="%PR%" -WaitMutex
if errorlevel 1 goto fail
if exist Saved\TideReady.txt del /q Saved\TideReady.txt
"%ED%" "%PR%" -Unattended -NoSplash -ExecutePythonScript="%CD%\Tools\BuildHarbor.py" -log
if errorlevel 1 goto fail
if not exist Saved\TideReady.txt goto fail
if not exist Content\Tide\Maps\NeoHarbor.umap goto fail
start "" "%ED%" "%PR%" /Game/Tide/Maps/NeoHarbor
exit /b 0
:fail
echo Build or import failed. See Saved\Logs\Tide.log and START_DE.md
pause
exit /b 1
