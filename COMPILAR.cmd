@echo off
setlocal
cd /d "%~dp0"
echo Compilando NEXUS Radial...
dotnet publish "src\Nexus.Radial.csproj" -c Release -r win-x64 --self-contained false -o "%~dp0build"
if errorlevel 1 (
  if /I not "%~1"=="nopause" pause
  exit /b 1
)
echo Compilacion completada: build\Nexus.Radial.exe
if /I not "%~1"=="nopause" pause
exit /b 0
