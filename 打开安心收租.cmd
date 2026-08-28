@echo off
setlocal
set "DOTNET_ROOT=%~dp0.dotnet"
set "ANXIN_EXE="
for %%F in ("%~dp0src\AnXinRent.App\bin\Debug\net10.0-windows\*.exe") do set "ANXIN_EXE=%%~fF"
if not defined ANXIN_EXE (
    echo AnXinRent has not been built. Please build the project and try again.
    pause
    exit /b 1
)
start "" "%ANXIN_EXE%"
endlocal
