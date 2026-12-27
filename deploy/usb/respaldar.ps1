# Respalda la información y la copia a la memoria si está conectada.
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'comun.ps1')
# Si se corre desde la memoria, se copia a esa misma
if (Test-Path (Join-Path $PSScriptRoot 'atlas-usb.marca')) { $env:ATLAS_USB = $PSScriptRoot }
$registro = Join-Path $Carpeta 'respaldos\registro.txt'
New-Item -ItemType Directory -Force (Split-Path $registro) | Out-Null

try {
    Start-Motor
    Invoke-Compose up -d --wait db
    Assert-Ok 'encender la base'
    $archivo = New-Respaldo
    $enUsb = if (Get-Usb) { 'también en la memoria' } else { 'SIN memoria conectada' }
    Add-Content $registro "$(Get-Date -Format 'yyyy-MM-dd HH:mm') bien, $enUsb" -Encoding utf8
    Write-Host "Respaldo comprobado: $archivo ($enUsb)"
}
catch {
    Add-Content $registro "$(Get-Date -Format 'yyyy-MM-dd HH:mm') FALLÓ: $_" -Encoding utf8
    throw
}
