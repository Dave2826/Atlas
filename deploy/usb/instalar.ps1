# Instala Atlas la primera vez, o lo actualiza si ya estaba. No borra información.
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'comun.ps1')
$usb = $PSScriptRoot
$env:ATLAS_USB = $usb

Start-Motor
$env:ATLAS_PUERTO = $Puerto
$nuevo = -not (Test-Path (Join-Path $Carpeta '.env'))

Write-Host 'Cargando Atlas desde la memoria...'
docker load -i (Join-Path $usb 'imagenes\atlas.tar')
Assert-Ok 'cargar las imágenes'

# Si otra persona de la PC creó antes la carpeta, podría dejar puesto su propio acceso
$yo = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value
if (Test-Path $Carpeta) {
    $dueno = (Get-Acl $Carpeta).GetOwner([Security.Principal.SecurityIdentifier]).Value
    $enlace = (Get-Item $Carpeta -Force).Attributes -band [IO.FileAttributes]::ReparsePoint
    if ($enlace -or $dueno -notin @($yo, 'S-1-5-32-544', 'S-1-5-18')) {
        throw "La carpeta $Carpeta ya existe y no la creó este usuario. Revísala antes de instalar."
    }
}
New-Item -ItemType Directory -Force $Carpeta | Out-Null
# En C:\ cualquier usuario de la PC podría cambiar los scripts o leer los respaldos:
# la carpeta queda solo para quien instala, los administradores y el sistema
icacls $Carpeta /inheritance:r /grant:r "*${yo}:(OI)(CI)F" '*S-1-5-32-544:(OI)(CI)F' '*S-1-5-18:(OI)(CI)F' | Out-Null
Assert-Ok 'proteger la carpeta'

if (-not $nuevo) {
    Write-Host 'Ya estaba instalado. Primero hago un respaldo...'
    Invoke-Compose up -d --wait db
    Assert-Ok 'encender la base'
    New-Respaldo | Out-Null
}

Copy-Item (Join-Path $usb 'docker-compose.yml'), (Join-Path $usb 'comun.ps1'), (Join-Path $usb 'abrir.ps1'),
    (Join-Path $usb 'respaldar.ps1') $Carpeta -Force

$env:Atlas__AdminPassword = $null
if ($nuevo) {
    $clave = -join ((48..57) + (65..90) + (97..122) | Get-Random -Count 24 | ForEach-Object { [char]$_ })
    if ($env:ATLAS_CLAVE_ADMIN) { $admin = $env:ATLAS_CLAVE_ADMIN }
    else {
        do {
            $uno = Read-Host 'Contraseña para el usuario admin (mínimo 10, sin comillas ni $)' -AsSecureString
            $dos = Read-Host 'Escríbela otra vez' -AsSecureString
            $admin = [Net.NetworkCredential]::new('', $uno).Password
            $bien = $admin.Length -ge 10 -and $admin -notmatch '["''$\\]' -and $admin -ceq [Net.NetworkCredential]::new('', $dos).Password
            if (-not $bien) { Write-Host 'No coinciden o no cumple. Otra vez.' }
        } until ($bien)
    }
    # La contraseña de admin solo se usa en el primer arranque y no se guarda
    $env:Atlas__AdminPassword = $admin
    Set-Content (Join-Path $Carpeta '.env') "POSTGRES_PASSWORD=$clave", "ATLAS_PUERTO=$Puerto" -Encoding ascii
}

Invoke-Compose up -d --wait db
Assert-Ok 'encender la base'
Invoke-SqlFile (Join-Path $usb 'sql\esquema.sql')
if ($nuevo) { Invoke-SqlFile (Join-Path $usb 'sql\catalogo.sql') }

Invoke-Compose up -d app
Assert-Ok 'encender Atlas'
Wait-Atlas

if ($nuevo) {
    # Se vuelve a crear el contenedor sin la contraseña
    $env:Atlas__AdminPassword = $null
    Invoke-Compose up -d --force-recreate app
    Assert-Ok 'reiniciar Atlas'
    Wait-Atlas
}

if (-not $Prueba) {
    $atajo = (New-Object -ComObject WScript.Shell).CreateShortcut((Join-Path ([Environment]::GetFolderPath('Desktop')) 'Atlas.lnk'))
    $atajo.TargetPath = 'powershell.exe'
    $atajo.Arguments = "-NoProfile -ExecutionPolicy Bypass -File `"$Carpeta\abrir.ps1`""
    $atajo.Save()

    # Respaldo diario a las 7:30 pm; si la PC estaba apagada, al volver a encender
    $accion = New-ScheduledTaskAction -Execute 'powershell.exe' -Argument "-NoProfile -WindowStyle Hidden -ExecutionPolicy Bypass -File `"$Carpeta\respaldar.ps1`""
    $hora = New-ScheduledTaskTrigger -Daily -At '19:30'
    $opciones = New-ScheduledTaskSettingsSet -StartWhenAvailable -AllowStartIfOnBatteries
    Register-ScheduledTask -TaskName 'Atlas respaldo' -Action $accion -Trigger $hora -Settings $opciones -Force | Out-Null
}

Write-Host ''
Write-Host "Listo. Atlas está en $Direccion"
