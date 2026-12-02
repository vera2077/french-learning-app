@echo off
setlocal
set "APP=%~dp0FrenchLearningApp.exe"
if not exist "%APP%" set "APP=%~dp0FrenchLearningApp-portable\FrenchLearningApp.exe"
if not exist "%APP%" set "APP=%~dp0release\FrenchLearningApp-portable\FrenchLearningApp.exe"
if not exist "%APP%" (
    echo Could not find FrenchLearningApp.exe.
    echo Keep this file in the app folder or in the folder that contains "FrenchLearningApp-portable".
    pause
    exit /b 1
)
for %%I in ("%APP%") do set "APPDIR=%%~dpI"
set "FLA_EXE=%APP%"
set "FLA_DIR=%APPDIR%"
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -Command "$exe=$env:FLA_EXE; $dir=$env:FLA_DIR; $desktop=[Environment]::GetFolderPath('Desktop'); $link=Join-Path $desktop 'French Learning.lnk'; $shell=New-Object -ComObject WScript.Shell; $sc=$shell.CreateShortcut($link); $sc.TargetPath=$exe; $sc.WorkingDirectory=$dir; $sc.IconLocation=($exe + ',0'); $sc.Description='French Learning'; $sc.Save(); Write-Host ('Created: ' + $link)"
if errorlevel 1 (
    echo Could not create the desktop shortcut.
    pause
    exit /b 1
)
echo.
echo Desktop shortcut "French Learning" created.
pause
