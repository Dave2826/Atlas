# El icono "Atlas" del escritorio.
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'comun.ps1')
try {
    Start-Motor
    Invoke-Compose up -d
    Assert-Ok 'encender Atlas'
    Wait-Atlas
    Start-Process $Direccion
}
catch {
    Write-Host "No se pudo abrir Atlas: $_" -ForegroundColor Red
    Read-Host 'Toma una foto de esta ventana y presiona Enter'
}
