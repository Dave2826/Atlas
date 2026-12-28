# Respaldo de la base de Docker, probado restaurandolo en una base temporal.
# Uso:  powershell -ExecutionPolicy Bypass -File scripts\Backup-Atlas.ps1
param(
    [string]$Destino = (Join-Path (Split-Path (Split-Path $PSScriptRoot -Parent) -Parent) 'Atlas-respaldos')
)

Set-Location (Split-Path $PSScriptRoot -Parent)

function Assert-Ok($paso) { if ($LASTEXITCODE -ne 0) { throw "Fallo: $paso" } }

function Get-RowCounts($base) {
    $sql = "select table_name, (xpath('/row/c/text()', query_to_xml(format('select count(*) as c from public.%I', table_name), false, true, '')))[1]::text from information_schema.tables where table_schema = 'public' order by 1"
    $filas = docker compose exec -T db psql -U postgres -d $base -X -A -t -c $sql
    Assert-Ok "contar filas en $base"
    $filas
}

$marca = Get-Date -Format 'yyyyMMdd-HHmmss'
$archivo = Join-Path $Destino "atlas-$marca.dump"
$temporal = "atlas_prueba_$($marca -replace '-', '_')"
$enContenedor = "/tmp/atlas-$marca.dump"

New-Item -ItemType Directory -Force $Destino | Out-Null

docker compose exec -T db pg_dump -U postgres -d Atlas -F c -f $enContenedor
Assert-Ok 'pg_dump'
docker compose cp "db:$enContenedor" $archivo
Assert-Ok 'copiar el respaldo'

docker compose exec -T db createdb -U postgres $temporal
Assert-Ok 'crear la base temporal'
try {
    docker compose exec -T db pg_restore -U postgres -d $temporal --no-owner --no-privileges --exit-on-error $enContenedor
    Assert-Ok 'restaurar el respaldo'

    $diferencias = Compare-Object @(Get-RowCounts 'Atlas') @(Get-RowCounts $temporal)
    if ($diferencias) { throw 'La base restaurada no tiene las mismas filas que la original' }

    Write-Host "Respaldo verificado: $archivo"
}
finally {
    docker compose exec -T db dropdb -U postgres --force $temporal
    docker compose exec -T db rm -f $enContenedor
}
