# Atlas en local con Docker

Necesitas Docker Desktop abierto.

## Primera vez

1. Copia `.env.example` como `.env`. Pon la contraseña de la base en sus dos líneas y otra distinta en
   `ATLAS_APP_PASSWORD` (el usuario limitado con el que entra la app). Usa solo letras y números.
2. Levanta la base: `docker compose up -d --wait`
3. Si la base está vacía:
   - Crea las tablas: `dotnet ef database update --project Atlas.csproj`
   - Pon en `.env` la variable `Atlas__AdminPassword` (mínimo 10 caracteres). Es la contraseña inicial de `admin`.

## Dos formas de usarlo

| Para | Comandos | Dirección |
|---|---|---|
| Programar | `docker compose up -d --wait` y `dotnet run --project Atlas.csproj --launch-profile http` | http://localhost:5256 |
| Usar Atlas | `docker compose --profile app up -d --build --wait` | http://localhost:5080 |

En la segunda forma todo corre en Docker y vuelve a arrancar solo al abrir Docker Desktop.
Después de cambiar código, repite el comando con `--build`.

Si el cambio trae una migración nueva, haz un respaldo y luego `dotnet build` y
`dotnet ef database update`.

## Catálogo de ejemplo

Con las tablas creadas, desde PowerShell:

```powershell
$OutputEncoding = [Text.UTF8Encoding]::new()
```

```powershell
Get-Content database\catalogo-inicial.sql -Raw -Encoding utf8 | docker compose exec -T db psql -U postgres -d Atlas
```

```powershell
Get-Content database\ajustes-2026-12-26.sql -Raw -Encoding utf8 | docker compose exec -T db psql -U postgres -d Atlas
```

Los roles y permisos están en las [reglas del negocio](Business/BusinessRules.md#permisos).

## Productos

- El precio de venta lo ven todos. El sugerido es costo más 30%, redondeado hacia arriba a $10, y el administrador puede cambiarlo.
- Las existencias se capturan por talla y color. Las tallas salen del tipo de producto; si no tiene, se usa Unitalla.
- Los productos no se borran, se desactivan.
- Pruebas automáticas: `dotnet test Atlas.sln` (con Docker encendido).

## Apagar

`docker compose --profile app stop` apaga todo y conserva los datos.

## Respaldos

```
powershell -ExecutionPolicy Bypass -File scripts\Backup-Atlas.ps1
```

Guarda el respaldo en la carpeta `Atlas-respaldos`, junto a la del proyecto, y lo prueba
restaurándolo en una base temporal. Los respaldos viven en la misma PC: copia alguno a otro lugar.
No se programan solos ni se borran solos.

Para restaurar un respaldo encima de la base actual, pide ayuda antes: reemplaza datos.

## Actualizar imágenes

```
docker compose pull db
docker compose --profile app build --pull
docker compose --profile app up -d --wait
```

Haz un respaldo antes.

## Cuidado

- `docker compose down -v` y borrar el volumen `atlas_atlas-db` eliminan todos los datos.
- `docker volume prune -a` y `docker system prune --volumes` pueden borrarlos si Atlas está apagado.
- El archivo `.env` tiene contraseñas y no se sube a Git.
- Los dos puertos escuchan solo en esta PC. Para publicar en internet falta HTTPS y revisar la configuración del hosting.
