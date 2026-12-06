@echo off
cd /d "%~dp0"
echo .NET SDK surumleri:
dotnet --list-sdks
echo.
dotnet restore
dotnet run
pause
