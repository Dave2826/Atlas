# Arma la carpeta Atlas-USB (en la laptop de desarrollo, con Docker y internet).
# Uso:  powershell -ExecutionPolicy Bypass -File scripts\Preparar-USB.ps1 -Destino E:\
param([Parameter(Mandatory)][string]$Destino)

$ErrorActionPreference = 'Stop'
$repo = Split-Path $PSScriptRoot -Parent
Set-Location $repo
function Assert-Ok($paso) { if ($LASTEXITCODE -ne 0) { throw "Fallo: $paso" } }

$usb = Join-Path $Destino 'Atlas-USB'
foreach ($c in 'imagenes', 'sql', 'instaladores', 'respaldos') { New-Item -ItemType Directory -Force (Join-Path $usb $c) | Out-Null }

docker compose --profile app build app
Assert-Ok 'compilar la imagen'
cmd /c 'docker image inspect postgres:18 >nul 2>&1'
if ($LASTEXITCODE -ne 0) { docker pull postgres:18; Assert-Ok 'bajar PostgreSQL' }
docker save -o (Join-Path $usb 'imagenes\atlas.tar') atlas-app:latest postgres:18
Assert-Ok 'guardar las imágenes'

# Esquema que se puede aplicar sobre una base nueva o una anterior
$ef = Join-Path $env:USERPROFILE '.dotnet\tools\dotnet-ef.exe'
& $ef migrations script --idempotent --project Atlas.csproj -o (Join-Path $usb 'sql\esquema.sql')
Assert-Ok 'generar el esquema'

# Catálogo inicial sin los productos de ejemplo, más los ajustes de la tienda
$utf8 = New-Object Text.UTF8Encoding $false
$catalogo = [IO.File]::ReadAllText((Join-Path $repo 'database\catalogo-inicial.sql'), $utf8)
$sinEjemplos = ($catalogo -split "`r?`n" | Where-Object { $_ }) -join "`n"
$sinEjemplos = ($sinEjemplos -split ";`n" | Where-Object { $_ -notmatch '"(Products|ProductSizeStocks|ProductPieces)"' }) -join ";`n"
$ajustes = [IO.File]::ReadAllText((Join-Path $repo 'database\ajustes-2026-12-26.sql'), $utf8)
[IO.File]::WriteAllText((Join-Path $usb 'sql\catalogo.sql'), "$sinEjemplos`n$ajustes", $utf8)

Copy-Item (Join-Path $repo 'deploy\usb\*') $usb -Force
Copy-Item (Join-Path $repo 'deploy\db\usuario-app.sql') $usb -Force
Set-Content (Join-Path $usb 'atlas-usb.marca') 'Atlas' -Encoding ascii
Set-Content (Join-Path $usb 'instaladores\LEEME.txt') 'Pon aquí "Docker Desktop Installer.exe" (docker.com) y el instalador .msi de WSL (github.com/microsoft/WSL/releases).' -Encoding utf8

Write-Host "Memoria lista en $usb"
if (-not (Get-ChildItem (Join-Path $usb 'instaladores') -Exclude 'LEEME.txt')) {
    Write-Host 'Falta copiar los instaladores de Docker Desktop y WSL en la carpeta instaladores.'
}
