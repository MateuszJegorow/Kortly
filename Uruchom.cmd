@echo off
setlocal
cd /d "%~dp0"
for /d %%G in ("%LOCALAPPDATA%\Microsoft\dotnet\sdk\10.*") do (
    set "DOTNET_ROOT=%LOCALAPPDATA%\Microsoft\dotnet"
    set "PATH=%LOCALAPPDATA%\Microsoft\dotnet;%PATH%"
)
echo Po uruchomieniu aplikacji otworz http://localhost:5180
echo Aby zatrzymac serwer, wcisnij Ctrl+C.
dotnet run --project Kortly --launch-profile Kortly
if errorlevel 1 (
    echo Sprawdz, czy masz zainstalowany .NET 10 SDK i czy port 5180 jest wolny.
    pause
)
