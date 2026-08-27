@echo off
setlocal
set "APPDATA=%~dp0tmp\appdata"
set "DOTNET_ROOT=%~dp0.dotnet"

echo [1/2] 正在生成可独立运行的安心收租...
"%DOTNET_ROOT%\dotnet.exe" publish "%~dp0src\AnXinRent.App\AnXinRent.App.csproj" -c Release -r win-x64 --self-contained true --no-restore -o "%~dp0artifacts\publish\win-x64" -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
if errorlevel 1 goto :failed

echo [2/2] 正在制作 Windows 安装程序...
"%~dp0.tools\InnoSetup\ISCC.exe" "%~dp0installer\安心收租.iss"
if errorlevel 1 goto :failed

echo.
echo 安装包已经生成到 artifacts\installer 文件夹。
pause
exit /b 0

:failed
echo.
echo 安装包生成失败，请保留此窗口内容并联系开发人员。
pause
exit /b 1
