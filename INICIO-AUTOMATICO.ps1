param([switch]$Remove)
$ErrorActionPreference = 'Stop'
$startup = [Environment]::GetFolderPath('Startup')
$link = Join-Path $startup 'Nexus Radial.lnk'
if ($Remove) { Remove-Item -LiteralPath $link -ErrorAction SilentlyContinue; Write-Host 'Inicio automatico desactivado.'; exit }
$exe = Join-Path $PSScriptRoot 'build\Nexus.Radial.exe'
if (-not (Test-Path -LiteralPath $exe)) { throw 'Primero ejecuta INICIAR.cmd para compilar.' }
$shell = New-Object -ComObject WScript.Shell
$shortcut = $shell.CreateShortcut($link)
$shortcut.TargetPath = $exe
$shortcut.WorkingDirectory = Split-Path $exe
$shortcut.Description = 'NEXUS Radial - lanzador de aplicaciones'
$shortcut.Save()
Write-Host 'Inicio automatico activado. No muevas la carpeta del programa.'
