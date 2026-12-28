# Regresa la información de un respaldo. Reemplaza lo que hay ahora.
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'comun.ps1')
$env:ATLAS_USB = $PSScriptRoot

if (-not (Test-Path (Join-Path $Carpeta '.env'))) { throw 'Primero instala Atlas (1-Instalar) y después restaura.' }

$lista = @((Join-Path $Carpeta 'respaldos'), (Join-Path $PSScriptRoot 'respaldos')) |
    Where-Object { Test-Path $_ } |
    ForEach-Object { Get-ChildItem $_ -Filter 'atlas-*.dump' } |
    Sort-Object Name -Descending | Group-Object Name | ForEach-Object { $_.Group[0] } | Select-Object -First 10
if (-not $lista) { throw 'No encontré respaldos.' }
$lista = @($lista)

if ($env:ATLAS_RESPALDO) { $elegido = Get-Item $env:ATLAS_RESPALDO }
else {
    for ($i = 0; $i -lt $lista.Count; $i++) {
        $fecha = [datetime]::ParseExact($lista[$i].BaseName.Substring(6), 'yyyyMMdd-HHmmss', $null)
        Write-Host "$($i + 1). $($fecha.ToString('dd/MM/yyyy HH:mm'))"
    }
    $numero = [int](Read-Host 'Número del respaldo (1 es el más nuevo)')
    if ($numero -lt 1 -or $numero -gt $lista.Count) { throw 'Ese número no está en la lista.' }
    $elegido = $lista[$numero - 1]
    if ((Read-Host 'Se reemplaza la información actual. Escribe RESTAURAR para seguir') -cne 'RESTAURAR') {
        Write-Host 'No se cambió nada.'
        return
    }
}

Start-Motor
Invoke-Compose up -d --wait db
Assert-Ok 'encender la base'

# El elegido se copia antes, para que la limpieza de respaldos viejos no lo quite
$copia = Join-Path $env:TEMP $elegido.Name
Copy-Item $elegido.FullName $copia -Force
Write-Host 'Guardo primero un respaldo de como está ahora...'
New-Respaldo | Out-Null

Invoke-Compose cp $copia 'db:/tmp/restaurar.dump'
Assert-Ok 'copiar el respaldo'

# Se prueba en una base nueva; la actual solo se cambia si todo salió bien
Invoke-Compose exec -T db dropdb -U postgres --if-exists --force atlas_nueva
Invoke-Compose exec -T db createdb -U postgres atlas_nueva
Assert-Ok 'crear la base'
Invoke-Compose exec -T db pg_restore -U postgres -d atlas_nueva --no-owner --no-privileges --exit-on-error /tmp/restaurar.dump
Assert-Ok 'leer el respaldo (no se cambió nada)'

Invoke-Compose stop app
Invoke-Compose exec -T db dropdb -U postgres --force Atlas
Assert-Ok 'quitar la base anterior'
Invoke-Compose exec -T db psql -q -U postgres -d postgres -c 'ALTER DATABASE atlas_nueva RENAME TO \"Atlas\"'
Assert-Ok 'poner la base restaurada'
Invoke-SqlFile (Join-Path $PSScriptRoot 'sql\esquema.sql')
Invoke-Compose up -d app
Assert-Ok 'encender Atlas'
Wait-Atlas
Remove-Item $copia

Write-Host "Restaurado. Atlas está en $Direccion"
