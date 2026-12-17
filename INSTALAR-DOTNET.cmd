@echo off
winget install --id Microsoft.DotNet.SDK.10 --exact --source winget
if errorlevel 1 echo Si no se ha instalado, descarga el SDK de https://dotnet.microsoft.com/download/dotnet/10.0
pause
