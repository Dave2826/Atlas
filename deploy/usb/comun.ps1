# Lo que comparten instalar, respaldar, restaurar y abrir.
# Dentro del perfil de quien instala: otros usuarios de la PC no pueden leerla ni cambiarla
$Carpeta = if ($env:ATLAS_CARPETA) { $env:ATLAS_CARPETA } else { Join-Path $env:LOCALAPPDATA 'Atlas' }
$Proyecto = if ($env:ATLAS_PROYECTO) { $env:ATLAS_PROYECTO } else { 'atlas' }
$Puerto = if ($env:ATLAS_PUERTO) { $env:ATLAS_PUERTO } else { '5080' }
$Prueba = [bool]$env:ATLAS_PRUEBA
$Direccion = "http://localhost:$Puerto"

# Clave al azar con el generador seguro de Windows
function New-Clave {
    $letras = [char[]]((48..57) + (65..90) + (97..122))
    $bytes = New-Object byte[] 32
    [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
    -join ($bytes | ForEach-Object { $letras[$_ % $letras.Length] })
}

function Assert-Ok($paso) { if ($LASTEXITCODE -ne 0) { throw "Fallo: $paso" } }

function Invoke-Compose {
    docker compose --project-name $Proyecto --project-directory $Carpeta -f (Join-Path $Carpeta 'docker-compose.yml') @args
}

# Con cmd, para que un Docker apagado no detenga el script antes de encenderlo
function Test-Motor { cmd /c 'docker version >nul 2>&1'; $LASTEXITCODE -eq 0 }

# Abre Docker Desktop si hace falta y espera a que responda
function Start-Motor {
    if (Test-Motor) { return }

    $exe = Join-Path $env:ProgramFiles 'Docker\Docker\Docker Desktop.exe'
    if (-not (Test-Path $exe)) { throw 'No encuentro Docker Desktop. Instálalo primero (ver LEEME).' }

    Write-Host 'Encendiendo Docker, puede tardar unos minutos...'
    Start-Process $exe
    foreach ($i in 1..60) {
        Start-Sleep -Seconds 5
        if (Test-Motor) { return }
    }
    throw 'Docker no encendió. Ábrelo a mano y vuelve a intentar.'
}

function Wait-Atlas {
    foreach ($i in 1..60) {
        try {
            Invoke-WebRequest "$Direccion/Auth/Login" -UseBasicParsing -TimeoutSec 5 | Out-Null
            return
        }
        catch { Start-Sleep -Seconds 3 }
    }
    throw "Atlas no respondió en $Direccion"
}

# Carpetas "Atlas-USB" en las memorias conectadas
function Get-Usb {
    if ($env:ATLAS_USB) { return @($env:ATLAS_USB) }
    Get-PSDrive -PSProvider FileSystem |
        ForEach-Object { Join-Path $_.Root 'Atlas-USB' } |
        Where-Object { Test-Path (Join-Path $_ 'atlas-usb.marca') }
}

function Invoke-SqlFile($archivo) {
    Invoke-Compose cp $archivo 'db:/tmp/atlas.sql'
    Assert-Ok "copiar $archivo"
    Invoke-Compose exec -T db psql -q -U postgres -d Atlas -v ON_ERROR_STOP=1 -f /tmp/atlas.sql
    Assert-Ok "aplicar $(Split-Path $archivo -Leaf)"
}

# Respaldo comprobado: se restaura en una base temporal antes de darlo por bueno
function New-Respaldo {
    $marca = Get-Date -Format 'yyyyMMdd-HHmmss'
    $destino = Join-Path $Carpeta 'respaldos'
    $archivo = Join-Path $destino "atlas-$marca.dump"
    $dentro = "/tmp/atlas-$marca.dump"
    $temporal = "prueba_$($marca -replace '-', '_')"
    New-Item -ItemType Directory -Force $destino | Out-Null

    Invoke-Compose exec -T db pg_dump -U postgres -d Atlas -F c -f $dentro | Out-Host
    Assert-Ok 'crear el respaldo'
    Invoke-Compose exec -T db createdb -U postgres $temporal | Out-Host
    Assert-Ok 'crear la base de prueba'
    try {
        Invoke-Compose exec -T db pg_restore -U postgres -d $temporal --no-owner --no-privileges --exit-on-error $dentro | Out-Host
        Assert-Ok 'comprobar el respaldo'
        Invoke-Compose cp "db:$dentro" $archivo | Out-Host
        Assert-Ok 'sacar el respaldo'
    }
    finally {
        Invoke-Compose exec -T db dropdb -U postgres --force $temporal | Out-Host
        Invoke-Compose exec -T db rm -f $dentro | Out-Host
    }

    foreach ($usb in Get-Usb) {
        $copia = Join-Path $usb 'respaldos'
        New-Item -ItemType Directory -Force $copia | Out-Null
        Copy-Item $archivo $copia
        Write-Host "Copiado a la memoria: $copia"
        Remove-Viejos $copia
    }
    Remove-Viejos $destino
    $archivo
}

# Se quedan los 30 más nuevos
function Remove-Viejos($donde) {
    Get-ChildItem $donde -Filter 'atlas-*.dump' | Sort-Object Name -Descending |
        Select-Object -Skip 30 | Remove-Item -Force
}
