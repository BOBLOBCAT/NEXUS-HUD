@echo off
setlocal
cd /d "%~dp0"
if exist "build\Nexus.Radial.exe" (
  start "" "%~dp0build\Nexus.Radial.exe"
  exit /b 0
)
where dotnet >nul 2>nul
if errorlevel 1 goto missing
 dotnet --list-sdks | findstr /B "10\." >nul
if errorlevel 1 goto missing
call "%~dp0COMPILAR.cmd" nopause
if errorlevel 1 (
  echo No se pudo compilar NEXUS. Revisa el error anterior.
  pause
  exit /b 1
)
start "" "%~dp0build\Nexus.Radial.exe"
exit /b 0
:missing
echo Necesitas el SDK .NET 10 de Microsoft para la primera compilacion.
echo Ejecuta INSTALAR-DOTNET.cmd y vuelve a abrir INICIAR.cmd.
pause
exit /b 1
