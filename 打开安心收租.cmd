@echo off
setlocal
set "DOTNET_ROOT=%~dp0.dotnet"
start "" "%~dp0src\AnXinRent.App\bin\Debug\net10.0-windows\AnXinRent.App.exe"
endlocal
